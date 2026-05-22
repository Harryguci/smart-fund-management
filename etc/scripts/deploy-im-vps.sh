#!/usr/bin/env bash
# Deploy Investor Management on VPS 157.245.48.34 (pull-only from Docker Hub).
set -euo pipefail

# Default layout from sync-im-deploy-to-vps.ps1 (no full repo clone on VPS).
IM_DIR="${IM_DIR:-/root/sfms-im}"
COMPOSE_FILES="-f docker-compose.yml -f docker-compose.vps.yml"
VPS_HOST="${IM_VPS_HOST:-157.245.48.34}"
BACKUP_FILE="${1:-}"

cd "$IM_DIR"

if [[ ! -f .env ]]; then
  if [[ -f env.vps.example ]]; then
    cp env.vps.example .env
  elif [[ -f .env.vps.example ]]; then
    cp .env.vps.example .env
  fi
  echo "Created .env from env template — edit secrets before production use."
fi

echo "==> Pulling images..."
docker compose $COMPOSE_FILES --profile apps pull

if [[ -n "$BACKUP_FILE" ]]; then
  echo "==> Starting Postgres (restore mode, no init script)..."
  docker compose $COMPOSE_FILES -f docker-compose.restore.yml up -d postgres
  echo "Waiting for postgres..."
  until docker exec sfms-postgres pg_isready -U sfms -d postgres >/dev/null 2>&1; do sleep 2; done
  echo "==> Restoring $BACKUP_FILE ..."
  docker cp "$BACKUP_FILE" sfms-postgres:/tmp/restore.sql
  docker exec sfms-postgres psql -U sfms -d postgres -f /tmp/restore.sql
  docker exec sfms-postgres psql -U sfms -d postgres -c '\l'
fi

echo "==> Starting infra..."
docker compose $COMPOSE_FILES up -d postgres redis rabbitmq
until docker exec sfms-postgres pg_isready -U sfms -d postgres >/dev/null 2>&1; do sleep 2; done

echo "==> Migrators (optional if DB already restored)..."
docker compose $COMPOSE_FILES --profile apps up -d --no-build \
  identity-db-migrator investor-profile-db-migrator etl-pipeline-db-migrator || true
sleep 15

echo "==> Application services..."
docker compose $COMPOSE_FILES --profile apps up -d --no-build

echo "==> Health checks on $VPS_HOST"
curl -sf "http://127.0.0.1:44301/.well-known/openid-configuration" >/dev/null && echo "identity OK"
curl -sf "http://127.0.0.1:44302/health" >/dev/null && echo "investor-profile OK"
curl -sf "http://127.0.0.1:5191/health" >/dev/null && echo "fund-balance OK"
curl -sf "http://127.0.0.1:5007/health" >/dev/null && echo "payment OK"
echo "etl: runs on dev machine via ngrok (not on IM VPS --profile apps)"

docker compose $COMPOSE_FILES --profile apps ps
