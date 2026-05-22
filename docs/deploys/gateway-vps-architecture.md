# Gateway VPS — Deploy Architecture

Production API entry for SFMS is the **YARP API Gateway** on the gateway/frontend VPS, orchestrated by [`docker-compose.gateway.yml`](../../docker-compose.gateway.yml). The compose file is intentionally minimal: one service (`api-gateway`) that reverse-proxies to backends on **three hosts** (gateway VPS, Investor Management VPS, developer machine via ngrok).

**Related docs**

| Document | Scope |
|----------|--------|
| [Investor Management VPS migration](./investor_management_vps_migration.md) | Postgres, Redis, RabbitMQ, .NET IM stack on `157.245.48.34` |
| [Local AI + ngrok architecture](./local-ai-ngrok-architecture.md) | Sub-gateway, nginx, ngrok on dev machine |
| [Docker deploy guide](./docker_deploy.md) | Full local multi-compose stack |

---

## 1. Topology

Public DNS **`smartfund.ddns.net`** resolves to the **gateway/frontend VPS** (`152.42.254.211`). Browser and mobile clients use a single API base URL; the gateway fans out by YARP route/cluster.

```mermaid
flowchart TB
  subgraph users [Clients]
    Browser["Browser / Next.js\n:3000"]
  end

  subgraph vps1 ["VPS1 — Gateway / Frontend / Edge services\n152.42.254.211"]
    FE["sfms-frontend :3000"]
    GW["sfms-api-gateway :5000\n→ container :8080"]
    ACC["accounting-service :5008"]
    NEWS["news-crawler :8007"]
  end

  subgraph vps2 ["VPS2 — Investor Management\n157.245.48.34"]
    ID["identity :44301"]
    PROF["investor-profile :44302"]
    PAY["payment :5007"]
    OTHER["audit, compliance, trading,\nmarket-data, ETL, …"]
    DB[("Postgres / Redis / RabbitMQ")]
  end

  subgraph local ["Developer machine — Local AI tunnel"]
    Ngrok["ngrok HTTPS"]
    SubGW["sub-gateway + nginx"]
    AI["Sentiment, RAG, Predictive,\nPrice forecast, Ekyc"]
  end

  Browser --> FE
  Browser --> GW
  FE -->|"INTERNAL_* → Docker network"| GW
  GW --> ID & PROF & PAY & OTHER
  GW --> ACC & NEWS
  GW --> Ngrok
  Ngrok --> SubGW --> AI
  AI -.->|DB / cache / queue| DB
  PAY -.->|"server-to-server"| GW
```

### Host roles

| Host | IP (example) | Runs |
|------|----------------|------|
| **Gateway VPS** | `152.42.254.211` | `api-gateway` (`docker-compose.gateway.yml`), frontend (`smartfund-frontend/docker-compose.frontend.yml`), accounting, news crawler |
| **IM VPS** | `157.245.48.34` | Investor Management stack ([`modules/InvestorManagement/docker-compose.yml`](../../modules/InvestorManagement/docker-compose.yml) + `docker-compose.vps.yml`) |
| **Local** | Dev PC | AI + Ekyc containers, [`docker-compose.local-ai-tunnel.yml`](../../docker-compose.local-ai-tunnel.yml) (ngrok → sub-gateway) |

---

## 2. `docker-compose.gateway.yml` on the VPS

### Layout on server

Deploy directory (convention):

```text
/root/sfms-gateway/
├── docker-compose.gateway.yml   # from repo root
├── .env                         # from env.gateway.example
└── gateway/
    └── appsettings.json         # YARP routes (mounted read-only)
```

### Service definition

| Property | Value |
|----------|--------|
| Compose project | `sfms-gateway` |
| Image | `chuhuy/sfms:api-gateway` (`pull_policy: always`) |
| Container | `sfms-api-gateway` |
| Host port | `5000` → container `8080` |
| Network | `sfms-network` (created here if absent; frontend joins as `external: true`) |
| Config mount | `./gateway/appsettings.json:/app/appsettings.json:ro` |

**Routes** live in `gateway/appsettings.json`. **Upstream addresses** for production are overridden by environment variables in the compose file (YARP `ReverseProxy__Clusters__*` and `ServiceAddresses__*`).

### Why env overrides matter

`appsettings.json` defaults assume Docker service names on a single host (`sfms-identity-service:8080`, etc.). On VPS, clusters must point at:

- `http://<IM_VPS_HOST>:<port>/` for Investor Management
- `LOCAL_AI_TUNNEL_URL` for AI/Ekyc (ngrok)
- `ACCOUNTING_SERVICE_BASE_URL` / `NEWS_CRAWLER_API_BASE_URL` for services on gateway VPS

Compose env vars use ASP.NET Core’s `__` nesting and take precedence over the mounted JSON defaults.

---

## 3. Upstream routing

### Investor Management (remote VPS)

All clusters below use `IM_VPS_HOST` (default `157.245.48.34`). Gateway reaches these over the public/private network on **published host ports** (not Docker DNS names on VPS2).

| Cluster | Upstream | Host port |
|---------|----------|-----------|
| `identity-service` | `http://{IM_VPS_HOST}:44301/` | 44301 |
| `investor-profile-service` | `http://{IM_VPS_HOST}:44302/` | 44302 |
| `compliance-service` | `:5004` | 5004 |
| `audit-service` | `:5005` | 5005 |
| `payment-service` | `:5007` | 5007 |
| `trading-service` | `:5010` | 5010 |
| `fund-balance-service` | `:5191` | 5191 |
| `notification-service` | `:5201` | 5201 |
| `market-data-service` | `:5200` | 5200 |
| `etl-pipeline-service` | `LOCAL_AI_TUNNEL_URL` (local dev, port 5202) | — |

**PaymentService** on IM VPS may call the gateway for internal investor APIs; the gateway then routes `investor-profile` back to `IM_VPS_HOST:44302`.

### Same gateway VPS (edge)

| Cluster | Env var | Default upstream |
|---------|---------|------------------|
| `accounting-service` | `ACCOUNTING_SERVICE_BASE_URL` | `http://smartfund.ddns.net:5008` |
| `news-crawler-service` | `NEWS_CRAWLER_API_BASE_URL` | `http://smartfund.ddns.net:8007` |

Ensure accounting and news crawler composes are running on `152.42.254.211` and ports are open in the firewall.

### Local AI + Ekyc (ngrok tunnel)

| Cluster | Env var | Notes |
|---------|---------|--------|
| `ekyc-service` | `LOCAL_AI_TUNNEL_URL` | HTTPS ngrok base URL, **no trailing slash** |
| `sentiment-analysis-service` | same | Gateway adds `ngrok-skip-browser-warning: true` when cluster address contains `ngrok` |
| `predictive-analytics-service` | same | |
| `price-forecasting-service` | same | |
| `financial-rag-service` | same | |

Tunnel stack: see [local-ai-ngrok-architecture.md](./local-ai-ngrok-architecture.md). When ngrok restarts, update `.env` on the gateway VPS and recreate `api-gateway`.

---

## 4. Authentication and OIDC

### Public authority = gateway URL

| Setting | Source | Production example |
|---------|--------|---------------------|
| `GATEWAY_PUBLIC_URL` | `.env` | `http://smartfund.ddns.net:5000` |
| `Jwt__Authority` | `GATEWAY_PUBLIC_URL` | Same — JWT validation issuer |
| Browser OIDC | Frontend `NEXT_PUBLIC_AUTH_AUTHORITY` | Same URL (baked at image build) |

The gateway proxies OpenIddict endpoints to Identity on IM VPS:

- `/connect/*` → identity cluster
- `/.well-known/*` → identity cluster

Browsers discover OIDC metadata at **`GATEWAY_PUBLIC_URL`**, while tokens are issued by Identity behind the proxy. `Program.cs` builds multiple valid issuer variants (public URL, localhost, `sfms-api-gateway:8080`) so tokens remain valid across browser, container, and dev scenarios.

### Frontend server-side auth (Docker)

Next.js on VPS uses **internal** URLs on `sfms-network` to avoid DNS hairpin when calling the public hostname from inside a container:

```env
INTERNAL_AUTH_AUTHORITY=http://sfms-api-gateway:8080
INTERNAL_API_URL=http://sfms-api-gateway:8080
```

Public authorize URL stays on `smartfund.ddns.net:5000`; token/userinfo use internal gateway. See [`smartfund-frontend/.env.prod.example`](../../smartfund-frontend/.env.prod.example).

### CORS

`Cors__AllowedOrigins` in compose includes localhost, VPS IP, and `smartfund.ddns.net` for ports `3000` and `5000`. Override with `CORS_ALLOWED_ORIGINS` in `.env` if you add new frontends.

---

## 5. Environment variables

Copy [`env.gateway.example`](../../env.gateway.example) to `/root/sfms-gateway/.env` on the gateway VPS.

| Variable | Required | Description |
|----------|----------|-------------|
| `IM_VPS_HOST` | No (default `157.245.48.34`) | Investor Management VPS IP or hostname |
| `GATEWAY_PUBLIC_URL` | Recommended | Public gateway base URL (OIDC + JWT issuer) |
| `FRONTEND_URL` | Optional | Documented for ops; used in broader deploy docs |
| `CORS_ALLOWED_ORIGINS` | Optional | Comma-separated override |
| `ACCOUNTING_SERVICE_BASE_URL` | If accounting not on default host | Accounting upstream |
| `NEWS_CRAWLER_API_BASE_URL` | If crawler not on default host | News crawler upstream |
| `LOCAL_AI_TUNNEL_URL` | When using local AI | Current ngrok HTTPS origin (no trailing `/`) |

Example `.env`:

```env
IM_VPS_HOST=157.245.48.34
GATEWAY_PUBLIC_URL=http://smartfund.ddns.net:5000
FRONTEND_URL=http://smartfund.ddns.net:3000
ACCOUNTING_SERVICE_BASE_URL=http://smartfund.ddns.net:5008
NEWS_CRAWLER_API_BASE_URL=http://smartfund.ddns.net:8007
LOCAL_AI_TUNNEL_URL=https://YOUR-SUBDOMAIN.ngrok-free.dev
```

---

## 6. Deploy and update

### First-time setup (gateway VPS)

```bash
sudo apt update && sudo apt install -y docker.io docker-compose-plugin
sudo mkdir -p /root/sfms-gateway/gateway
# Copy docker-compose.gateway.yml, env.gateway.example, gateway/appsettings.json from repo
cd /root/sfms-gateway
cp env.gateway.example .env
# Edit .env (IM_VPS_HOST, LOCAL_AI_TUNNEL_URL, …)
docker compose -f docker-compose.gateway.yml pull api-gateway
docker compose -f docker-compose.gateway.yml up -d --no-build
```

Image is **pulled from Docker Hub**, not built on the VPS (`--no-build`). Build and push from dev machine via `etc/scripts/push-sfms-images.ps1` (or gateway-specific publish flow).

### Routine update (image or env)

```bash
cd /root/sfms-gateway
docker compose -f docker-compose.gateway.yml pull api-gateway
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway
```

After changing only `gateway/appsettings.json`, recreate without pull:

```bash
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway
```

### Sync from Windows (repo)

| Script | Purpose |
|--------|---------|
| [`etc/scripts/sync-gateway-ngrok-vps.sh`](../../etc/scripts/sync-gateway-ngrok-vps.sh) | SCP compose + env template; set `LOCAL_AI_TUNNEL_URL`; pull + recreate |
| [`etc/scripts/_vps_deploy_gateway.py`](../../etc/scripts/_vps_deploy_gateway.py) | Upload `appsettings.json` + compose; recreate; smoke RAG routes |
| [`etc/scripts/test-gateway-ngrok.sh`](../../etc/scripts/test-gateway-ngrok.sh) | SSH: sentiment health via gateway → ngrok |
| [`etc/scripts/verify-gateway-vps.sh`](../../etc/scripts/verify-gateway-vps.sh) | SSH: container status, cluster env, `/health` |

Environment overrides for scripts:

```bash
export GATEWAY_HOST=152.42.254.211
export GATEWAY_PASS='your-ssh-password'
export LOCAL_AI_TUNNEL_URL='https://YOUR.ngrok-free.dev'
./etc/scripts/sync-gateway-ngrok-vps.sh
```

### After IM VPS migration

When Investor Management moves or is restored on `157.245.48.34`, set `IM_VPS_HOST` and recreate the gateway. Details: [investor_management_vps_migration.md §7](./investor_management_vps_migration.md#7-phase-f--wire-external-api-gateway).

### After ngrok URL change

1. Read tunnel URL: `curl http://127.0.0.1:4040/api/tunnels` (on dev machine).
2. Update `/root/sfms-gateway/.env` → `LOCAL_AI_TUNNEL_URL`.
3. Recreate `api-gateway` (or run `sync-gateway-ngrok-vps.sh`).

---

## 7. Request flows

### Browser API call

```text
Browser → http://smartfund.ddns.net:5000/api/...
       → sfms-api-gateway (JWT + rate limit + CORS)
       → YARP cluster (IM VPS | ngrok | local accounting)
```

Authenticated requests: gateway validates JWT (`Jwt__Authority`), then forwards with `X-User-Id` / `X-User-Roles` for Python services.

### Login (OIDC via gateway)

```text
Browser → smartfund.ddns.net:5000/connect/authorize
       → gateway → IM identity :44301
Callback → smartfund.ddns.net:3000/api/auth/callback/...
Token (server) → http://sfms-api-gateway:8080/connect/token (from frontend container)
```

### AI route via ngrok

```text
Browser → gateway :5000/api/sentiment/v1/...
       → LOCAL_AI_TUNNEL_URL (HTTPS)
       → ngrok → nginx :5079 → sub-gateway → local container
```

Gateway injects `ngrok-skip-browser-warning: true` on proxied requests when the cluster address contains `ngrok`.

---

## 8. Verification

On gateway VPS:

```bash
# Container
docker ps --filter name=sfms-api-gateway

# Effective upstream (example: sentiment → ngrok)
docker exec sfms-api-gateway printenv \
  ReverseProxy__Clusters__sentiment-analysis-service-cluster__Destinations__sentiment-analysis-service__Address

# Gateway health
curl -sS -o /dev/null -w 'HTTP %{http_code}\n' http://127.0.0.1:5000/health

# IM via gateway (identity discovery)
curl -sS http://127.0.0.1:5000/.well-known/openid-configuration | head

# AI via tunnel (replace ngrok URL if testing direct)
curl -sS -H 'ngrok-skip-browser-warning: true' \
  http://127.0.0.1:5000/api/sentiment/v1/public/health
```

From workstation (public):

```bash
curl http://smartfund.ddns.net:5000/health
curl http://smartfund.ddns.net:5000/.well-known/openid-configuration
```

Frontend smoke: open `http://smartfund.ddns.net:3000`, sign in, open an admin page that calls accounting or RAG.

---

## 9. Firewall and ports (gateway VPS)

| Port | Service |
|------|---------|
| 3000 | Next.js frontend |
| 5000 | API gateway (public API + OIDC proxy) |
| 5008 | Accounting (upstream for gateway) |
| 8007 | News crawler (upstream for gateway) |

IM VPS must allow **inbound TCP** from gateway VPS to `44301`, `44302`, `5004`–`5010`, `5191`, `5200`–`5202` (and any other published IM ports you route).

---

## 10. Troubleshooting

| Symptom | Likely cause | Action |
|---------|----------------|--------|
| 502 on `/api/identity/*` | IM down or firewall | Check `curl http://$IM_VPS_HOST:44301/health`; open VPS2 ports |
| OIDC redirect mismatch | Redirect URIs still local | Run IM SQL fix script (see IM migration doc) |
| 502 on AI routes | ngrok stopped or wrong `LOCAL_AI_TUNNEL_URL` | Restart tunnel; `sync-gateway-ngrok-vps.sh` |
| ngrok interstitial HTML | Missing skip header | Gateway adds header automatically for ngrok clusters; verify cluster address contains `ngrok` |
| JWT invalid issuer | `GATEWAY_PUBLIC_URL` ≠ browser authority | Align `.env`, frontend build `NEXT_PUBLIC_AUTH_AUTHORITY`, recreate gateway |
| NextAuth token error in frontend container | Hairpin to public DNS | Set `INTERNAL_AUTH_AUTHORITY` / `INTERNAL_API_URL` to `http://sfms-api-gateway:8080` |
| CORS error from new origin | Origin not listed | Extend `CORS_ALLOWED_ORIGINS` in `.env` |

Logs:

```bash
docker logs sfms-api-gateway --tail 100
```

YARP debug categories are enabled in mounted `appsettings.json` (`Yarp`, `Yarp.ReverseProxy`).

---

## 11. File reference

| Path | Role |
|------|------|
| [`docker-compose.gateway.yml`](../../docker-compose.gateway.yml) | VPS gateway compose |
| [`env.gateway.example`](../../env.gateway.example) | `.env` template |
| [`gateway/appsettings.json`](../../gateway/appsettings.json) | YARP routes, rate limits, default cluster names |
| [`gateway/Program.cs`](../../gateway/Program.cs) | JWT issuers, ngrok transform, user headers |
| [`smartfund-frontend/docker-compose.frontend.yml`](../../smartfund-frontend/docker-compose.frontend.yml) | Frontend on same VPS / network |
| [`docs/deploys/local-ai-ngrok-architecture.md`](./local-ai-ngrok-architecture.md) | Local tunnel side |
| [`docs/deploys/investor_management_vps_migration.md`](./investor_management_vps_migration.md) | IM VPS side |
