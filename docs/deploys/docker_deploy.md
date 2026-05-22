# SmartFund – Backend Docker Deployment Guide

This document explains how to build and deploy the **Smart Fund Management System (SFMS)** backend stack using **Docker** and **Docker Compose**.

The repository ships with multiple `docker-compose.*.yml` files (one per logical module) that share a single Docker network (`sfms-network`) and a single set of infrastructure containers (PostgreSQL, Redis, RabbitMQ). The deployment is split intentionally so each domain team can build and operate its services independently while still talking to the same shared backbone.

> **Production (split VPS):** Gateway on `152.42.254.211`, Investor Management on `157.245.48.34`, local AI via ngrok — see [gateway-vps-architecture.md](./gateway-vps-architecture.md).

---

## 1. Architecture Overview

```
                                  ┌──────────────────────────┐
                                  │   API Gateway (YARP)     │  :5000
                                  │   docker-compose.gateway │
                                  └──────────┬───────────────┘
                                             │
        ┌────────────────────────────────────┼────────────────────────────────────┐
        │                                    │                                    │
        ▼                                    ▼                                    ▼
┌───────────────────┐         ┌────────────────────────────┐          ┌────────────────────────┐
│ InvestorManagement │        │       Accounting            │          │     AIIntelligence      │
│ (.NET 10 services) │        │   (.NET 10 - Accounting)    │          │ (Python FastAPI + .NET) │
│  modules/Investor… │        │   modules/Accounting        │          │  modules/AIIntelligence │
└──────────┬─────────┘        └──────────────┬──────────────┘          └────────────┬───────────┘
           │                                 │                                       │
           └──────────────┬──────────────────┴───────────────────┬───────────────────┘
                          ▼                                      ▼
              ┌───────────────────────┐               ┌────────────────────────┐
              │  PostgreSQL (pgvector)│               │  Redis + RabbitMQ      │
              │       :5432           │               │   :6379 / :5672/:15672 │
              └───────────────────────┘               └────────────────────────┘
```

### Service inventory

| Compose file | Services | Ports (host:container) |
|---|---|---|
| `modules/InvestorManagement/docker-compose.yml` | postgres, redis, rabbitmq, identity-service, investor-profile-service, compliance-service, audit-service, fund-balance-service, payment-service, notification-service, trading-service, market-data-service, vnstock-service, etl-pipeline-service, db-migrators | `5432, 6379, 5672, 15672, 44301:8080, 44302:8080, 5004:8080, 5005:8080, 5191:8080, 5007:8080, 5201:8080, 5010:8080, 5200:8080, 5050:5050, 5202:5202` |
| `modules/Accounting/docker-compose.yml` | accounting-service | `5008:8080` |
| `docker-compose.gateway.yml` | api-gateway (YARP) | `5000:8080` |
| `modules/AIIntelligence/services/SentimentAnalysisService/docker-compose.yml` | sentiment-migrator, sentiment-api | `8000:8000` |
| `modules/AIIntelligence/services/FinancialRAGService/docker-compose.yml` | embedding-api, financial-rag-api, rag-worker | `8001:8001, 8003:80` |
| `modules/AIIntelligence/services/PredictiveAnalyticsService/docker-compose.yml` | predictive-analytics-api | `8002:8002` |
| `modules/AIIntelligence/services/PriceForecastingService/docker-compose.yml` | price-forecasting-api | `8004:8004` |
| `modules/AIIntelligence/services/NewsCrawlerService/docker-compose.yml` | news-crawler | `8007:8007` |
| `smartfund-frontend/docker-compose.frontend.yml` (optional) | sfms-frontend (Next.js) | `3000:3000` |

> The **only file that creates the shared resources** (Postgres, Redis, RabbitMQ, the `sfms-network` Docker network, and all `sfms_*` databases via `init-databases.sql`) is `modules/InvestorManagement/docker-compose.yml`. All other compose files attach to `sfms-network` as `external: true` and reuse those containers. **It must be started first.**

### Notifications in this stack

| Layer | Component | Role |
|-------|-----------|------|
| Browser / Next.js | `smartfund-frontend` | Calls `GET/POST /api/notifications/v1/*` on the API gateway |
| Edge | `api-gateway` (`docker-compose.gateway.yml`) | Proxies to `notification-service` (`:5201` host port, or IM VPS in split deploy) |
| API | `notification-service` | JWT-protected inbox + admin broadcast; Postgres `sfms_notification` |
| Events | RabbitMQ + MassTransit | Consumers on exchanges `SFMS.InvestorManagement`, `SFMS.FundBalance`, `SFMS.Payments`, `SFMS.MarketData`, `SFMS.AIIntelligence` |
| Publishers | `fund-balance-service`, `payment-service`, `investor-profile-service`, `market-data-service`, AI services | Must set `RabbitMQ__Host=sfms-rabbitmq` (not only ABP `Connections:Default`) |

Event-driven in-app alerts require both **notification-service** and **publisher** services connected to the same RabbitMQ vhost (`sfms`).

---

## 2. Prerequisites

| Tool | Version | Purpose |
|---|---|---|
| Docker Engine | 24+ | Build & run containers |
| Docker Compose | v2 (`docker compose`) | Orchestration |
| Git | any | Clone source |
| 8 GB RAM minimum | – | All backend + Postgres + RabbitMQ + Redis |
| 25 GB free disk | – | Images + volumes + pgvector data |
| Open host ports | `3000, 5000, 5004-5010, 5050, 5191, 5200-5202, 5432, 5672, 6379, 8000-8007, 15672, 44301-44302` | Avoid conflicts with local services |

Verify the toolchain:

```bash
docker --version
docker compose version
```

---

## 3. Repository Layout (Docker-relevant)

```
SmartFund/
├── docker-compose.gateway.yml                  # API Gateway compose
├── gateway/
│   └── Dockerfile                              # YARP gateway image
├── modules/
│   ├── InvestorManagement/
│   │   ├── docker-compose.yml                  # Infra + .NET services (ROOT compose)
│   │   ├── docker-compose.Development.yml      # Dev overrides
│   │   ├── infrastructure/scripts/
│   │   │   └── init-databases.sql              # Creates 12 sfms_* databases
│   │   └── services/<Name>Service/Dockerfile
│   ├── Accounting/
│   │   ├── docker-compose.yml
│   │   └── services/AccountingService/Dockerfile
│   └── AIIntelligence/
│       └── services/<Name>Service/
│           ├── Dockerfile
│           └── docker-compose.yml
└── smartfund-frontend/
    ├── Dockerfile
    └── docker-compose.frontend.yml
```

---

## 4. Environment Variables

Default credentials are baked into the compose files for **development** (matching `init-databases.sql`):

| Variable | Default | Used by |
|---|---|---|
| `POSTGRES_USER` | `sfms` | Postgres / all DB clients |
| `POSTGRES_PASSWORD` | `changeme_postgres` | Postgres / all DB clients |
| `RABBITMQ_DEFAULT_USER` | `sfms` | RabbitMQ |
| `RABBITMQ_DEFAULT_PASS` | `changeme_rabbit` | RabbitMQ |
| `RABBITMQ_DEFAULT_VHOST` | `sfms` | RabbitMQ |
| Redis password | `changeme_redis` | Redis (`--requirepass`) |
| `GEMINI_API_KEY` | _empty_ | PredictiveAnalyticsService, FinancialRAGService |
| `RAG_DATABASE_URL` | _empty_ | FinancialRAGService |
| `NEXTAUTH_DEBUG`, `NEXT_PUBLIC_*` | _empty_ | Frontend |

For AI services, create a `.env` next to each compose file:

```bash
# modules/AIIntelligence/services/PredictiveAnalyticsService/.env
GEMINI_API_KEY=your_gemini_key_here

# modules/AIIntelligence/services/FinancialRAGService/.env
GEMINI_API_KEY=your_gemini_key_here
RAG_DATABASE_URL=postgresql+psycopg2://sfms:changeme_postgres@sfms-postgres:5432/sfms_rag

# modules/AIIntelligence/services/NewsCrawlerService/.env
POSTGRES_USER=sfms
POSTGRES_PASSWORD=changeme_postgres
POSTGRES_DB=smartfund_crawler
```

> **Production note:** rotate every default credential above, store them in a secret manager (Docker secrets, AWS SSM, Vault), and never commit `.env` files.

---

## 5. Deployment Order

Services must be brought up in this order because of dependencies (network → DB → migrators → services → gateway → AI → frontend):

```
1. InvestorManagement infra (postgres, redis, rabbitmq) – creates sfms-network + all databases
2. InvestorManagement DB migrators (identity-db-migrator, investor-profile-db-migrator, etl-pipeline-db-migrator)
3. InvestorManagement application services
4. Accounting service
5. API Gateway
6. AI Intelligence services (Sentiment, Predictive, Forecasting, RAG, News Crawler)
7. Frontend (optional)
```

---

## 6. Step-by-Step Deployment

### 6.1 Clone & navigate

```bash
git clone <repository-url> SmartFund
cd SmartFund
```

### 6.2 Start shared infrastructure + create databases

This is the **mandatory first step**. It boots Postgres (pgvector), Redis and RabbitMQ, creates the `sfms-network` Docker network, and runs `init-databases.sql` to create all 12 `sfms_*` databases.

```bash
cd modules/InvestorManagement
docker compose up -d postgres redis rabbitmq
```

Verify the infrastructure is healthy:

```bash
docker compose ps
docker compose logs postgres | findstr "database system is ready"
```

Expected output:

- `sfms-postgres` → `healthy` on port `5432`
- `sfms-redis` → `healthy` on port `6379`
- `sfms-rabbitmq` → `healthy` on ports `5672` (AMQP) and `15672` (UI: http://localhost:15672, login `sfms / changeme_rabbit`)

### 6.3 Run database migrators

ABP-based services require migrators to seed schema, roles and the OpenIddict application records before the API hosts can start.

```bash
# Still inside modules/InvestorManagement
docker compose up -d identity-db-migrator investor-profile-db-migrator etl-pipeline-db-migrator
docker compose logs -f identity-db-migrator
```

Wait until each migrator container exits with status `0` (it runs migrations then terminates).

### 6.4 Start Investor Management application services

```bash
docker compose up -d \
  identity-service \
  investor-profile-service \
  compliance-service \
  audit-service \
  fund-balance-service \
  payment-service \
  notification-service \
  trading-service \
  market-data-service \
  vnstock-service \
  etl-pipeline-service
```

Or simply launch everything defined in this file:

```bash
docker compose up -d
```

### 6.5 Start Accounting service

```bash
cd ../Accounting
docker compose up -d
```

### 6.6 Start API Gateway

```bash
cd ../..   # repo root
docker compose -f docker-compose.gateway.yml up -d
```

The gateway is now reachable at **http://localhost:5000** and routes incoming requests to internal services using their container DNS names (`sfms-identity-service`, `sfms-fund-balance-service`, etc.).

### 6.7 Start AI Intelligence services

```bash
# Sentiment Analysis (FinBERT)
cd modules/AIIntelligence/services/SentimentAnalysisService
docker compose up -d

# Predictive Analytics (cash-flow forecasting)
cd ../PredictiveAnalyticsService
docker compose up -d

# Price Forecasting (ML models)
cd ../PriceForecastingService
docker compose up -d

# Financial RAG (PDF Q&A with self-hosted embeddings)
cd ../FinancialRAGService
docker compose up -d

# News Crawler
cd ../NewsCrawlerService
docker compose up -d
```

> The first launch of `FinancialRAGService` will download the `BAAI/bge-m3` embedding model (~2 GB) into the `tei-hf-cache` volume. The first launch of `SentimentAnalysisService` will download `ProsusAI/finbert`. Allow several minutes and ensure outbound internet access.

### 6.8 (Optional) Start the frontend

```bash
cd ../../../../smartfund-frontend
cp .env.example .env   # adjust NEXTAUTH_URL, gateway URL, etc.
docker compose -f docker-compose.frontend.yml up -d
```

Frontend will be served at **http://localhost:3000**.

---

## 7. One-Shot Deployment (PowerShell helper)

For convenience, the entire backend can be brought up sequentially from a PowerShell session at the repository root:

```powershell
# 1. Infrastructure + Investor Management
docker compose -f modules/InvestorManagement/docker-compose.yml up -d postgres redis rabbitmq
Start-Sleep -Seconds 15
docker compose -f modules/InvestorManagement/docker-compose.yml up -d `
  identity-db-migrator investor-profile-db-migrator etl-pipeline-db-migrator
Start-Sleep -Seconds 30
docker compose -f modules/InvestorManagement/docker-compose.yml up -d

# 2. Accounting
docker compose -f modules/Accounting/docker-compose.yml up -d

# 3. Gateway
docker compose -f docker-compose.gateway.yml up -d

# 4. AI Intelligence
docker compose -f modules/AIIntelligence/services/SentimentAnalysisService/docker-compose.yml up -d
docker compose -f modules/AIIntelligence/services/PredictiveAnalyticsService/docker-compose.yml up -d
docker compose -f modules/AIIntelligence/services/PriceForecastingService/docker-compose.yml up -d
docker compose -f modules/AIIntelligence/services/FinancialRAGService/docker-compose.yml up -d
docker compose -f modules/AIIntelligence/services/NewsCrawlerService/docker-compose.yml up -d

# 5. Frontend (optional)
docker compose -f smartfund-frontend/docker-compose.frontend.yml up -d

Write-Host "All services started. Gateway: http://localhost:5000" -ForegroundColor Green
```

Save as `deploy.ps1` at the repo root.

---

## 8. Verification & Health Checks

### Container status

```bash
docker ps --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}"
```

All containers should report `Up` and (where defined) `(healthy)`.

### Endpoint smoke tests

| Endpoint | Expected |
|---|---|
| `http://localhost:5000/health` | API Gateway health (200) |
| `http://localhost:44301/.well-known/openid-configuration` | IdentityService OIDC metadata |
| `http://localhost:44302/swagger` | InvestorProfile Swagger UI |
| `http://localhost:5191/health` | FundBalanceService |
| `http://localhost:5201/health` | NotificationService |
| `http://localhost:5000/api/notifications/v1/me` | Notification inbox via gateway (401 without JWT; 200 with valid token) |
| `http://localhost:5200/health` | MarketDataService |
| `http://localhost:5202/health` | ETL Pipeline |
| `http://localhost:8000/health` | Sentiment Analysis |
| `http://localhost:8001/health` | Financial RAG |
| `http://localhost:8002/health` | Predictive Analytics |
| `http://localhost:8004/health` | Price Forecasting |
| `http://localhost:8007/health` | News Crawler |
| `http://localhost:15672` | RabbitMQ management UI |

### Database connectivity

```bash
docker exec -it sfms-postgres psql -U sfms -d postgres -c "\l" | findstr sfms_
```

You should see all 12 `sfms_*` databases listed.

---

## 9. Common Operations

### Tail logs of a single service

```bash
docker compose -f modules/InvestorManagement/docker-compose.yml logs -f identity-service
```

### Rebuild a single image after code changes

```bash
docker compose -f modules/InvestorManagement/docker-compose.yml build --no-cache identity-service
docker compose -f modules/InvestorManagement/docker-compose.yml up -d identity-service
```

### Stop everything but keep volumes

```bash
docker compose -f docker-compose.gateway.yml down
docker compose -f modules/Accounting/docker-compose.yml down
docker compose -f modules/InvestorManagement/docker-compose.yml down
```

### Hard reset (wipes Postgres / Redis / RabbitMQ data)

```bash
docker compose -f modules/InvestorManagement/docker-compose.yml down -v
docker network rm sfms-network 2>$null
```

### Scale a stateless service horizontally

```bash
docker compose -f modules/InvestorManagement/docker-compose.yml up -d --scale fund-balance-service=3
```

> Remove the `ports:` mapping from horizontally scaled services and rely on the API Gateway / Docker's internal DNS for load balancing.

### Push images to a registry

The compose files already tag images under `chuhuy/sfms:<service-name>`. After a build:

```bash
docker compose -f modules/InvestorManagement/docker-compose.yml build
docker push chuhuy/sfms:identity-service
docker push chuhuy/sfms:investor-profile-service
# ... etc
```

Or push everything tagged `chuhuy/sfms:*`:

```bash
docker images "chuhuy/sfms:*" --format "{{.Repository}}:{{.Tag}}" | ForEach-Object { docker push $_ }
```

---

## 10. Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| `network sfms-network not found` | InvestorManagement compose was not started first | Run step 6.2 |
| `relation "AbpUsers" does not exist` | Migrators didn't run / failed | Re-run step 6.3 and check `docker compose logs identity-db-migrator` |
| IdentityService 500s on first login | OpenIddict signing certificate missing | Generate `openiddict.pfx` per repo `README.md` and mount it into the container |
| Service can't reach Postgres | Using `localhost` inside a container instead of the service DNS name | Connection strings must use `postgres` / `sfms-postgres`, **not** `localhost` |
| Port already in use | Local dev process bound to same port | Stop the local dev process or change the host-side port mapping |
| RabbitMQ "access refused" | Vhost `sfms` not created | Confirm `RABBITMQ_DEFAULT_VHOST=sfms` is set; recreate the container with `down -v` |
| In-app notifications never appear; `notification-service` logs show RabbitMQ connection to `localhost` | `notification-service` env used ABP `RabbitMQ__Connections__Default__*` only; MassTransit reads `RabbitMQ__Host` / `RabbitMQ__VirtualHost` | Ensure compose sets flat `RabbitMQ__Host=sfms-rabbitmq` (and vhost `sfms`); recreate `notification-service` and publishers (`fund-balance-service`, `payment-service`, `market-data-service`) |
| `GET /api/notifications/v1/me` returns 401 via gateway | Missing or expired JWT | Sign in through frontend; confirm gateway routes `/api/notifications/v1/*` → notification cluster (`:5201` on IM host in split-VPS deploy) |
| FinancialRAG `pgvector type "vector" does not exist` | Wrong Postgres image | Ensure `pgvector/pgvector:pg14` (default in compose), not plain `postgres:*` |
| AI services crash on first start | Hugging Face model download interrupted | Re-run `docker compose up -d` to resume cache fill |
| Out of disk space | Old images + dangling volumes | `docker system prune -af --volumes` (destructive) |

### Inspect a container interactively

```bash
docker exec -it sfms-identity-service bash
# inside the container:
curl http://localhost:8080/health
ls /app
```

### View resource usage

```bash
docker stats --no-stream
```

---

## 11. Production Considerations

The compose files ship with `ASPNETCORE_ENVIRONMENT=Development` and weak credentials, suitable for local laptops and dev/staging only. Before deploying to production:

1. **Secrets** – move every password, JWT signing key and API key into Docker secrets / Kubernetes secrets / a secret manager. Remove them from compose files.
2. **TLS termination** – place a reverse proxy (NGINX, Traefik, or an L7 cloud LB) in front of `api-gateway` and terminate HTTPS there. Set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` (already set on IdentityService).
3. **OpenIddict signing certificate** – generate a real PFX, mount it via a Docker secret, and update `appsettings.Production.json` of IdentityService.
4. **External managed services** – swap container Postgres / Redis / RabbitMQ for a managed service (RDS, ElastiCache, CloudAMQP). Update connection strings accordingly. The application code is agnostic.
5. **Resource limits** – add `deploy.resources.limits` blocks (when running under Swarm or Kubernetes) or `mem_limit` / `cpus` (compose) for each service.
6. **Logging & telemetry** – forward stdout to a central sink (Loki, ELK, Datadog) and enable OpenTelemetry exporters (already wired in code) by setting `OTEL_EXPORTER_OTLP_ENDPOINT`.
7. **Image registry** – push to a private registry (GHCR, ACR, ECR) instead of using `chuhuy/sfms` on Docker Hub.
8. **Migration strategy** – run DB migrators as **one-off jobs** in your CD pipeline rather than as long-running services. They're already designed to exit on completion.
9. **Backups** – snapshot the `postgres_data`, `rabbitmq_data` and any AI volume (`tei-hf-cache`, `rag-documents`) regularly.
10. **Orchestration** – for >1 host, migrate to Kubernetes. The Dockerfiles are already Kubernetes-ready (single port, `/health` endpoints, stateless); helm charts/Aspire manifests should be authored separately.

---

## 12. Tear-Down

Bring everything down (in reverse order) and reclaim disk:

```bash
# Frontend
docker compose -f smartfund-frontend/docker-compose.frontend.yml down

# AI Intelligence
docker compose -f modules/AIIntelligence/services/NewsCrawlerService/docker-compose.yml down
docker compose -f modules/AIIntelligence/services/FinancialRAGService/docker-compose.yml down
docker compose -f modules/AIIntelligence/services/PriceForecastingService/docker-compose.yml down
docker compose -f modules/AIIntelligence/services/PredictiveAnalyticsService/docker-compose.yml down
docker compose -f modules/AIIntelligence/services/SentimentAnalysisService/docker-compose.yml down

# Gateway, Accounting, InvestorManagement (+ infra + volumes)
docker compose -f docker-compose.gateway.yml down
docker compose -f modules/Accounting/docker-compose.yml down
docker compose -f modules/InvestorManagement/docker-compose.yml down -v

# Network
docker network rm sfms-network
```

---

## 13. Quick Reference

| Action | Command |
|---|---|
| Bring up infra only | `docker compose -f modules/InvestorManagement/docker-compose.yml up -d postgres redis rabbitmq` |
| Bring up full backend | See section 7 |
| Tail all logs | `docker compose -f <file> logs -f` |
| Rebuild + redeploy single service | `docker compose -f <file> up -d --build <service>` |
| Inspect health | `docker ps --format "table {{.Names}}\t{{.Status}}"` |
| Wipe & redeploy | `docker compose -f <file> down -v && docker compose -f <file> up -d` |

For more details on per-service architecture see [`docs/project_overview.md`](../project_overview.md) and the per-service `README.md` files under `modules/`.
