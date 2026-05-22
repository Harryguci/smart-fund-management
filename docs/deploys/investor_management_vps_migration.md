# Investor Management — Local to VPS Migration (157.245.48.34)

Migrate the Investor Management Docker stack from local Windows to VPS **`157.245.48.34`**. Application containers **pull from Docker Hub** (`chuhuy/sfms:<service>`); Postgres data moves via **`pg_dumpall` / restore**.

**Scope:** [`modules/InvestorManagement/docker-compose.yml`](../../modules/InvestorManagement/docker-compose.yml) + `docker-compose.vps.yml`  
**Out of scope on this VPS:** API Gateway, Accounting, frontend, AI services (URLs still point at existing hosts, default `152.42.254.211`).

---

## 1. Architecture

| Role | Host |
|------|------|
| Investor Management (Postgres, Redis, RabbitMQ, .NET services) | `157.245.48.34` |
| API Gateway | `152.42.254.211:5000` (example — update if different) |
| Frontend | `152.42.254.211:3000` |
| Accounting | `152.42.254.211:5008` |
| News Crawler | `152.42.254.211:8007` |

### Published ports on VPS

| Service | Host port |
|---------|-----------|
| PostgreSQL | 5432 |
| Redis | 6379 |
| RabbitMQ AMQP / UI | 5672 / 15672 |
| identity-service | 44301 |
| investor-profile-service | 44302 |
| compliance-service | 5004 |
| audit-service | 5005 |
| payment-service | 5007 |
| trading-service | 5010 |
| vnstock-service | 5050 |
| fund-balance-service | 5191 |
| notification-service | 5201 |
| market-data-service | 5200 |
| etl-pipeline-service | 5202 |

---

## 2. Phase A — Backup local PostgreSQL (Windows)

```powershell
cd C:\Users\87xua\source\repos\Finace\SmartFund
.\etc\scripts\backup-im-postgres.ps1
```

Latest dump is stored under `backups/sfms_pg_dumpall_*.sql`. Verify databases include `SmartFund_ETL`, `smartfund_crawler`, and all `sfms_*` DBs:

```powershell
docker exec sfms-postgres psql -U sfms -d postgres -c "\l"
```

Optional: stop app containers before final cutover backup:

```powershell
cd modules\InvestorManagement
docker compose --profile apps stop
```

---

## 3. Phase B — Push images to Docker Hub (local)

```powershell
cd C:\Users\87xua\source\repos\Finace\SmartFund
docker login

# All IM images (builds only missing tags)
.\etc\scripts\push-im-images.ps1

# Or rebuild everything
.\etc\scripts\push-im-images.ps1 -Rebuild
```

Images pushed:

- `chuhuy/sfms:identity-service`, `investor-profile-service`, `compliance-service`, `audit-service`
- `fund-balance-service`, `payment-service`, `notification-service`, `trading-service`
- `market-data-service`, `etl-pipeline-service`, `vnstock-service`
- `chuhuy/sfms:identity-db-migrator`, `investor-profile-db-migrator` (ETL migrator uses `etl-pipeline-service` image)

---

## 4. Phase C — Prepare VPS (157.245.48.34)

### 4.1 Install Docker (VPS)

```bash
# Ubuntu example — git is optional; deploy files are copied from your PC
sudo apt update && sudo apt install -y docker.io docker-compose-plugin
sudo usermod -aG docker $USER
```

### 4.2 Copy deploy files from local (no git clone)

From Windows (repo root), upload only compose manifests, config, and scripts:

```powershell
cd C:\Users\87xua\source\repos\Finace\SmartFund
.\etc\scripts\sync-im-deploy-to-vps.ps1 -RemoteHost 157.245.48.34 -CopyEnvIfMissing
```

This creates **`/root/sfms-im`** on the VPS with:

| File | Purpose |
|------|---------|
| `docker-compose.yml` | Base stack definition |
| `docker-compose.vps.yml` | Linux volume, Docker Hub images, PaymentService URL |
| `docker-compose.restore.yml` | Postgres without init script (for restore) |
| `env.vps.example` | Environment template (uploaded copy of `.env.vps.example`; use `cp env.vps.example .env` on VPS) |
| `infrastructure/config/rabbitmq.conf` | RabbitMQ config mount |
| `infrastructure/scripts/fix-investor-portal-redirect-uris-vps.sql` | OpenIddict URIs |
| `scripts/deploy-im-vps.sh` | Pull + start helper |

**Not copied:** service source code, `AIIntelligence/`, or build contexts — images come from Docker Hub.

Re-run the sync script after you change compose or config locally.

On VPS, edit secrets if needed:

```bash
cd /root/sfms-im
cp env.vps.example .env   # if .env does not exist yet
nano .env
```

### 4.3 Firewall

Allow at minimum: `22`, `44301-44302`, `5004-5005`, `5007`, `5010`, `5050`, `5191`, `5200-5202`.  
Restrict `5432`, `6379`, `5672`, `15672` to admin IPs unless required publicly.

### 4.4 Upload backup

From Windows:

```powershell
.\etc\scripts\upload-im-backup-to-vps.ps1 -RemoteHost 157.245.48.34
```

Or manually:

```powershell
scp backups\sfms_pg_dumpall_*.sql root@157.245.48.34:/root/backups/
```

---

## 5. Phase D — Restore PostgreSQL on VPS

```bash
cd /root/sfms-im
mkdir -p /root/backups

# Start Postgres without init-databases.sql (empty volume)
docker compose -f docker-compose.yml -f docker-compose.vps.yml -f docker-compose.restore.yml up -d postgres

until docker exec sfms-postgres pg_isready -U sfms -d postgres; do sleep 2; done

docker cp /root/backups/sfms_pg_dumpall_YYYYMMDD_HHMMSS.sql sfms-postgres:/tmp/restore.sql
docker exec sfms-postgres psql -U sfms -d postgres -f /tmp/restore.sql

docker exec sfms-postgres psql -U sfms -d postgres -c '\l'
docker exec sfms-postgres psql -U sfms -d sfms_identity -c \
  "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog','information_schema');"
```

If restore fails with “already exists”, wipe the volume (destructive):

```bash
docker compose -f docker-compose.yml -f docker-compose.vps.yml down
docker volume rm sfms-investor-management_postgres_data
# Repeat restore steps
```

---

## 6. Phase E — Pull and start stack (VPS)

```bash
cd /root/sfms-im
chmod +x scripts/deploy-im-vps.sh

# Automated (infra + optional restore — pass backup path as first argument)
./scripts/deploy-im-vps.sh /root/backups/sfms_pg_dumpall_20260521_102724.sql

# Or manual:
docker compose -f docker-compose.yml -f docker-compose.vps.yml --profile apps pull
docker compose -f docker-compose.yml -f docker-compose.vps.yml up -d redis rabbitmq
docker compose -f docker-compose.yml -f docker-compose.vps.yml --profile apps up -d --no-build \
  identity-db-migrator investor-profile-db-migrator etl-pipeline-db-migrator
docker compose -f docker-compose.yml -f docker-compose.vps.yml --profile apps up -d --no-build
```

Confirm Hub images (not local builds):

```bash
docker compose -f docker-compose.yml -f docker-compose.vps.yml --profile apps images
```

---

## 7. Phase F — Wire external API Gateway

Gateway stays on another host; route YARP clusters to VPS host ports. Full gateway topology: [gateway-vps-architecture.md](./gateway-vps-architecture.md).

On the **gateway host** (e.g. `152.42.254.211`):

```bash
cd SmartFund
# Default IM_VPS_HOST=157.245.48.34 is set in docker-compose.gateway.yml
export IM_VPS_HOST=157.245.48.34   # override if IM moves to another host
docker compose -f docker-compose.gateway.yml pull api-gateway
docker compose -f docker-compose.gateway.yml up -d --no-build api-gateway
```

[`docker-compose.gateway.yml`](../../docker-compose.gateway.yml) routes IM clusters to `http://<IM_VPS_HOST>:<port>/` (identity `44301`, profile `44302`, payment `5007`, etc.).

### OpenIddict redirect URIs (after restore)

```bash
docker exec -i sfms-postgres psql -U sfms -d sfms_identity \
  < infrastructure/scripts/fix-investor-portal-redirect-uris-vps.sql
```

---

## 8. Troubleshooting

### `/usr/bin/env: 'bash\r': No such file or directory`

The deploy script was saved with Windows line endings. On the VPS:

```bash
sed -i 's/\r$//' /root/sfms-im/scripts/deploy-im-vps.sh
chmod +x /root/sfms-im/scripts/deploy-im-vps.sh
```

Or re-upload from Windows (repo now forces LF for `*.sh`):

```powershell
.\etc\scripts\sync-im-deploy-to-vps.ps1 -RemoteHost 157.245.48.34
```

---

## 9. Verification

```bash
# On VPS
curl -s http://127.0.0.1:44301/.well-known/openid-configuration | head
curl -s http://127.0.0.1:44302/health
curl -s http://127.0.0.1:5191/health
curl -s http://127.0.0.1:5007/health
curl -s http://127.0.0.1:5202/health
docker compose -f docker-compose.yml -f docker-compose.vps.yml --profile apps ps
```

From your machine:

```bash
curl http://157.245.48.34:44301/.well-known/openid-configuration
```

---

## 10. Cutover checklist

1. Push latest images: `.\etc\scripts\push-im-images.ps1`
2. Final local backup: `.\etc\scripts\backup-im-postgres.ps1`
3. Sync deploy files: `.\etc\scripts\sync-im-deploy-to-vps.ps1 -RemoteHost 157.245.48.34 -CopyEnvIfMissing`
4. Upload dump: `.\etc\scripts\upload-im-backup-to-vps.ps1 -RemoteHost 157.245.48.34`
5. On VPS: `cd /root/sfms-im && ./scripts/deploy-im-vps.sh /root/backups/<dump>.sql`
6. Restart gateway: `docker compose -f docker-compose.gateway.yml up -d --no-build api-gateway`
7. Smoke-test login and payment flows via frontend → gateway → VPS

### Rollback

Keep local `C:\Users\87xua\sfms_volume_backup` and dump files. Re-point gateway to local IPs and restart local compose.

---

## 11. Files added for this migration

| File | Purpose |
|------|---------|
| `modules/InvestorManagement/docker-compose.vps.yml` | Linux volume, Hub pull, PaymentService profile URL |
| `modules/InvestorManagement/docker-compose.restore.yml` | Postgres without init script for restore |
| `modules/InvestorManagement/.env.vps.example` | VPS environment template |
| `docker-compose.gateway.yml` | Gateway → IM VPS upstreams via `IM_VPS_HOST` |
| `etc/scripts/backup-im-postgres.ps1` | Local backup helper |
| `etc/scripts/push-im-images.ps1` | Push IM images to Hub |
| `etc/scripts/sync-im-deploy-to-vps.ps1` | Copy compose + config only (no source clone) |
| `etc/scripts/upload-im-backup-to-vps.ps1` | SCP dump to VPS |
| `etc/scripts/deploy-im-vps.sh` | VPS deploy script (copied to `/root/sfms-im/scripts/`) |

---

## 12. AI services → VPS Postgres

AI stacks (Sentiment, Predictive, Price Forecasting, Financial RAG) default to **IM VPS** infra when using updated `docker-compose.yml` files:

| Service | Database(s) on `157.245.48.34:5432` |
|---------|-------------------------------------|
| SentimentAnalysisService | `sfms_sentiment`, `SmartFund_ETL` |
| PredictiveAnalyticsService | `SmartFund_ETL` |
| PriceForecastingService | `price_forecasting`, `SmartFund_ETL` |
| FinancialRAGService | `sfms_rag`, `SmartFund_ETL` |

Shared template: [`modules/AIIntelligence/.env.vps-infra.example`](../../modules/AIIntelligence/.env.vps-infra.example)

```bash
# On AI host (e.g. gateway server), per service:
cp ../../.env.vps-infra.example .env   # from service directory
docker compose up -d
```

**Firewall on IM VPS:** allow the AI host IP to `5432`, `6379`, `5672`.

**Local dev override:** set `POSTGRES_HOST=sfms-postgres` or `localhost` in `.env` before `docker compose up`.

---

## 13. Production hardening

- Rotate `changeme_postgres`, Redis, RabbitMQ, and internal API keys in `.env` / compose.
- Set `ASPNETCORE_ENVIRONMENT=Production` when ready.
- Put TLS reverse proxy in front of public ports; do not expose Postgres/Redis to the internet.
- Schedule `pg_dumpall` cron on VPS.
