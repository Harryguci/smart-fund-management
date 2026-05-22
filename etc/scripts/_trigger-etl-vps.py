#!/usr/bin/env python3
"""Trigger ETL pipelines on IM VPS and verify SmartFund_ETL row counts."""

from __future__ import annotations

import sys
import time

import paramiko

HOST = "157.245.48.34"
USER = "root"
PASSWORD = "ngoc2806Anh"
IM_DIR = "/root/sfms-im"

REMOTE = r"""
set -euo pipefail
cd __IM_DIR__
COMPOSE='docker compose -f docker-compose.yml -f docker-compose.vps.yml --profile apps'

echo "=== ETL container status ==="
docker ps -a --filter name=etl-pipeline --format 'table {{.Names}}\t{{.Status}}\t{{.Ports}}' || true

echo ""
echo "=== Ensure ETL service is up ==="
$COMPOSE up -d --no-build etl-pipeline-service postgres redis rabbitmq 2>&1 | tail -5
sleep 3

echo ""
echo "=== ETL health (localhost) ==="
curl -sf -m 15 http://127.0.0.1:5202/health && echo " etl health OK" || echo "ETL health FAILED"

echo ""
echo "=== Run DB migrator (idempotent) ==="
$COMPOSE run --rm --no-deps etl-pipeline-db-migrator 2>&1 | tail -20 || true

echo ""
echo "=== Row counts BEFORE triggers ==="
docker exec sfms-postgres psql -U sfms -d SmartFund_ETL -t -A -c \
  "select 'fund_snapshots', count(*) from ai.fund_snapshots
   union all select 'cohort_snapshots', count(*) from ai.investor_cohort_snapshots
   union all select 'narrative_documents', count(*) from ai.narrative_documents
   union all select 'ticker_features', count(*) from ai.ticker_features;" 2>/dev/null || echo "count query failed"

trigger() {
  name="$1"
  extra="${2:-}"
  url="http://127.0.0.1:5202/api/v1/pipeline/trigger/${name}${extra}"
  echo ""
  echo "=== Trigger: $name ==="
  code=$(curl -sS -m 30 -o /tmp/etl-trigger.out -w '%{http_code}' -X POST "$url" || echo "000")
  head -c 500 /tmp/etl-trigger.out 2>/dev/null; echo ""
  echo "HTTP $code"
}

# Order: fund data first, then narratives, then market/news
trigger fund-balance '?useWatermark=false'
sleep 25
trigger investor-cohort '?useWatermark=false'
sleep 25
trigger narrative-docs '?useWatermark=false'
sleep 20
trigger market-data
sleep 20
trigger news-data
sleep 30

echo ""
echo "=== Row counts AFTER triggers ==="
docker exec sfms-postgres psql -U sfms -d SmartFund_ETL -t -A -c \
  "select 'fund_snapshots', count(*) from ai.fund_snapshots
   union all select 'cohort_snapshots', count(*) from ai.investor_cohort_snapshots
   union all select 'narrative_documents', count(*) from ai.narrative_documents
   union all select 'ticker_features', count(*) from ai.ticker_features;" 2>/dev/null

echo ""
echo "=== Sample fund_ids in fund_snapshots ==="
docker exec sfms-postgres psql -U sfms -d SmartFund_ETL -c \
  "select fund_id, tenant_id, snapshot_date, nav, aum from ai.fund_snapshots order by snapshot_date desc limit 8;" 2>/dev/null || true

echo ""
echo "=== Recent ETL logs ==="
docker logs sfms-etl-pipeline-service --tail 40 2>&1 | tail -40
"""


def main() -> None:
    script = REMOTE.replace("__IM_DIR__", IM_DIR)
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASSWORD, timeout=60, banner_timeout=60)
    _, stdout, stderr = client.exec_command(script, timeout=600)
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    out = stdout.read().decode("utf-8", errors="replace")
    err = stderr.read().decode("utf-8", errors="replace")
    print(out)
    if err.strip():
        print("STDERR:", err, file=sys.stderr)
    client.close()


if __name__ == "__main__":
    main()
