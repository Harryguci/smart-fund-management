# Standalone VPS deployment (Financial RAG)

Use this path when **FinancialRAGService** runs on its **own Linux VPS**, without the rest of the SmartFund Docker stack or the external `sfms-network` bridge.

## 1. Choose a compose target

| File | Use case |
|------|----------|
| [`docker-compose.standalone.yml`](../docker-compose.standalone.yml) | Single machine: TEI (`embedding-api`) + API + Celery worker + **optional** Postgres/Redis/Rabbit (`--profile with-infra`). |
| [`docker-compose.yml`](../docker-compose.yml) | Local dev next to other services using **`sfms-network` (external)** — not ideal for a clean VPS. |
| [`docker-compose.api.yml`](../docker-compose.api.yml) + [`docker-compose.gpu.yml`](../docker-compose.gpu.yml) | Two machines (API vs GPU worker/TEI). See [DEPLOYMENT-DISTRIBUTED.md](DEPLOYMENT-DISTRIBUTED.md). |

## 2. All-in-one on one VPS (bundled infra)

```bash
cd modules/AIIntelligence/services/FinancialRAGService
cp .env.standalone.example .env
# Edit .env: set GEMINI_API_KEY, POSTGRES_PASSWORD, REDIS_PASSWORD, RABBITMQ_PASSWORD, and any gateway URLs.

docker compose -f docker-compose.standalone.yml --profile with-infra up -d
```

The bundled Postgres image creates **`sfms_rag`** and **`SmartFund_ETL`** with the **`vector`** extension (`docker/postgres/standalone-init.sh`). You must still run **Alembic** against `sfms_rag` and, if you use ETL tables on this host, run **ETLPipelineService** `--migrate` for `SmartFund_ETL` schema (`ai.*` tables).

Published ports (defaults; override in `.env`):

| Port | Service |
|------|---------|
| 8001 | `financial-rag-api` |
| 8003 | `embedding-api` (TEI) |
| 5433 | Postgres |
| 63790 | Redis |
| 56730 | RabbitMQ |

## 3. Bring-your-own database and queue

Omit `--profile with-infra` and set in `.env`:

- `DATABASE_URL` — `sfms_rag` (pgvector).
- `ETL_DATABASE_URL` — optional; same cluster or different host (`SmartFund_ETL`).
- `CELERY_BROKER_URL` / `CELERY_RESULT_BACKEND` — Redis.
- `RABBITMQ_URL` — if you publish query events.

**Do not** use default hostnames `postgres`, `redis`, or `rabbitmq` in URLs unless those services exist on the Docker network.

## 4. Health checks and load balancers

| Endpoint | Meaning |
|----------|---------|
| `GET /health` | Liveness; API may start before TEI/DB are ready. |
| `GET /health/ready` | Readiness; checks configuration and (for self-hosted embeddings) a successful embedding probe to TEI. |

Point load balancers and orchestrators at **`/health/ready`** for traffic. Startup can wait up to **`AI_STARTUP_MAX_WAIT_SECONDS`** (default 180) for TEI after a cold model download.

## 5. Security

- Prefer **TLS** on **`443`** via Nginx, Caddy, or Traefik; do not expose **8001** to the public internet without authentication.
- Restrict **TEI (8003)** to the app server IP (same as [DEPLOYMENT-DISTRIBUTED.md](DEPLOYMENT-DISTRIBUTED.md)).
- Use strong passwords for Postgres, Redis, and RabbitMQ; URL-encode special characters in `CELERY_BROKER_URL`.
- Set **`RAG_INTERNAL_SERVICE_KEY`** if workers pull PDFs from a remote API host.

## 6. Related docs

- Split GPU/API hosts: [DEPLOYMENT-DISTRIBUTED.md](DEPLOYMENT-DISTRIBUTED.md)
- Repository root Docker overview: `docs/deploys/docker_deploy.md`
