# Local AI + Ekyc via Sub-Gateway, Nginx, and Ngrok

Three-tier deployment: **1 local machine** + **2 VPS** (gateway/frontend + IM infra).

**Gateway VPS (main YARP, OIDC, env wiring):** [gateway-vps-architecture.md](./gateway-vps-architecture.md)

## Topology

```mermaid
flowchart LR
  Browser["Browser / Frontend\nsmartfund.ddns.net:3000"]
  GW["VPS1 api-gateway\n152.42.254.211:5000"]
  IM["VPS2 IM stack\n157.245.48.34"]
  Ngrok["ngrok HTTPS"]
  Nginx["local nginx :5079"]
  SubGW["local sub-gateway :5080"]
  AI["AI + Ekyc containers\nlocal Docker"]

  Browser --> GW
  GW --> IM
  GW --> Ngrok
  Ngrok --> Nginx
  Nginx --> SubGW
  SubGW --> AI
  AI -.->|Postgres Redis RabbitMQ| IM
```

| Host | Role |
|------|------|
| **Local** | Sentiment, RAG, Predictive, Price Forecasting, Ekyc; sub-gateway; nginx; ngrok |
| **152.42.254.211** | Main `api-gateway`, frontend, accounting, news crawler |
| **157.245.48.34** | Postgres, Redis, RabbitMQ, identity, payment, market data, … |

## Local ports

| Service | Host port | Container |
|---------|-----------|-----------|
| Sentiment | 8000 | sfms-sentiment-api |
| Financial RAG | 8001 | sfms-financial-rag-service |
| Predictive | 8002 | sfms-predictive-analytics-service |
| Price forecasting | 8005 | sfms-price-forecasting-service |
| **ETL pipeline** | **5202** | sfms-etl-pipeline-service |
| Ekyc | 5011 | sfms-ekyc-service |
| Sub-gateway (internal) | — | sfms-sub-gateway:8080 |
| **Nginx (ngrok target)** | **5079** | sfms-local-ai-nginx |

## Quick start (local)

```powershell
cd C:\Users\87xua\source\repos\Finace\SmartFund

# 1) AI + ETL + Ekyc on sfms-network (DB on IM VPS)
copy env.local-ai-services.example modules\AIIntelligence\services\SentimentAnalysisService\.env
# ... or:
.\etc\scripts\start-local-ai-stack.ps1 -Build

# 2) Tunnel
copy env.local-ai-tunnel.example .env.local-ai-tunnel
# Edit NGROK_AUTHTOKEN
docker compose --env-file .env.local-ai-tunnel -f docker-compose.local-ai-tunnel.yml --profile tunnel up -d --build

# 3) Ngrok public URL
curl http://127.0.0.1:4040/api/tunnels
```

## Wire VPS main gateway

On **152.42.254.211** (`/root/sfms-gateway/.env`):

```env
LOCAL_AI_TUNNEL_URL=https://delectably-primaeval-maxwell.ngrok-free.dev
```

Redeploy gateway:

```bash
cd /root/sfms-gateway
docker compose -f docker-compose.gateway.yml pull api-gateway
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway
```

`docker-compose.gateway.yml` routes these clusters through `LOCAL_AI_TUNNEL_URL`:

- `ekyc-service`
- `sentiment-analysis-service`
- `predictive-analytics-service`
- `price-forecasting-service`
- `financial-rag-service`
- `etl-pipeline-service` (`/api/etl/*` → local ONNX pipelines; DB stays on IM VPS Postgres)

Paths match the main gateway (e.g. `/api/sentiment/v1/...`, `/api/rag/v1/...`).

## Verify

```bash
# Local nginx
curl http://127.0.0.1:5079/health

# Via ngrok (replace URL)
curl -H "ngrok-skip-browser-warning: true" https://YOUR.ngrok-free.dev/health

# From VPS gateway host — sentiment public health via tunnel
curl -H "ngrok-skip-browser-warning: true" \
  https://YOUR.ngrok-free.dev/api/sentiment/v1/public/health
```

## Timeouts (504 / 499 troubleshooting)

Long AI calls (sentiment `/explain`, predictive report/DOCX) traverse **five** hops. Every layer must allow ≥ 30 minutes or you see **504** at the browser and **499** in local tunnel nginx (client/ngrok closed when an upstream layer timed out first).

| Layer | Config | Default before fix |
|-------|--------|---------------------|
| Browser / frontend | `AI_REQUEST_TIMEOUT_MS` = 30 min | OK |
| **VPS nginx** `smartfund.ddns.net` | `proxy_read_timeout` on `location /api/` | **60s → 504** |
| VPS `api-gateway` YARP | `ActivityTimeout` per AI cluster | RAG only; sentiment default ~100s |
| Local tunnel nginx | `local-ai-tunnel/nginx/nginx.conf` | 3600s OK |
| Local `sub-gateway` YARP | `sub-gateway/appsettings.json` | RAG only; others default ~100s |

After pulling repo changes:

```bash
# VPS — reload nginx (see docs/deploys/nginx-smartfund-https.conf)
sudo nginx -t && sudo systemctl reload nginx

# VPS — recreate gateway
cd /root/sfms-gateway
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway

# Local — rebuild sub-gateway if appsettings changed
docker compose --env-file .env.local-ai-tunnel -f docker-compose.local-ai-tunnel.yml up -d --build sub-gateway
```

**HTTP 499** in `sfms-local-ai-nginx` logs is usually a *symptom*: ngrok disconnected because VPS nginx or gateway gave up waiting—not a bug in local nginx itself.

## Files

| Path | Purpose |
|------|---------|
| `sub-gateway/` | YARP reverse proxy (AI + Ekyc routes only) |
| `local-ai-tunnel/nginx/nginx.conf` | Nginx → sub-gateway + ngrok headers |
| `docker-compose.local-ai-tunnel.yml` | sub-gateway + nginx + ngrok |
| `docs/deploys/nginx-smartfund-https.conf` | VPS edge nginx (must set `/api/` proxy timeouts) |
| `modules/.../EkycService/docker-compose.local.yml` | Ekyc on local network |
| `etc/scripts/start-local-ai-stack.ps1` | Start all local AI composes |
