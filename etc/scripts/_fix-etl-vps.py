#!/usr/bin/env python3
"""Fix ETL OOM on IM VPS: swap + env + restart + run fund ETL pipelines."""

import sys

import paramiko

HOST = "157.245.48.34"
USER = "root"
PASSWORD = "ngoc2806Anh"
IM_DIR = "/root/sfms-im"

REMOTE = r"""
set -uo pipefail
cd __IM_DIR__
COMPOSE='docker compose -f docker-compose.yml -f docker-compose.vps.yml --profile apps'

echo "=== Add 2G swap if missing ==="
if ! swapon --show | grep -q '/swapfile'; then
  fallocate -l 2G /swapfile 2>/dev/null || dd if=/dev/zero of=/swapfile bs=1M count=2048
  chmod 600 /swapfile
  mkswap /swapfile
  swapon /swapfile
  grep -q '/swapfile' /etc/fstab || echo '/swapfile none swap sw 0 0' >> /etc/fstab
fi
swapon --show
free -h | head -3

echo ""
echo "=== Update .env for ETL (embedding pipelines off, news on gateway VPS) ==="
touch .env
for kv in \
  'PipelineScheduling__EnableEmbeddingPipelines=false' \
  'NewsCrawler__ApiBaseUrl=http://152.42.254.211:8007'; do
  key="${kv%%=*}"
  if grep -q "^${key}=" .env; then
    sed -i "s|^${key}=.*|${kv}|" .env
  else
    echo "$kv" >> .env
  fi
done
grep -E 'PipelineScheduling|NewsCrawler__Api' .env || true

echo ""
echo "=== Pull latest ETL image (if published) ==="
$COMPOSE pull etl-pipeline-service 2>&1 | tail -5 || true

echo ""
echo "=== Restart ETL ==="
$COMPOSE up -d --no-build etl-pipeline-service 2>&1 | tail -8
sleep 8
curl -sf -m 15 http://127.0.0.1:5202/health && echo " ETL health OK" || echo " ETL health FAIL"
docker ps -a --filter name=sfms-etl-pipeline-service --format '{{.Names}} {{.Status}}'

trigger() {
  name="$1"
  qs="${2:-?useWatermark=false}"
  echo ""
  echo "=== POST trigger/$name ==="
  curl -sS -m 120 -o /tmp/etl-trig.json -w 'HTTP %{http_code}\n' -X POST \
    "http://127.0.0.1:5202/api/v1/pipeline/trigger/${name}${qs}" || true
  cat /tmp/etl-trig.json 2>/dev/null; echo ""
}

trigger fund-balance
sleep 45
trigger investor-cohort
sleep 45
trigger narrative-docs
sleep 30

echo ""
echo "=== ETL row counts ==="
docker exec sfms-postgres psql -U sfms -d SmartFund_ETL -t -A -c \
  "select 'fund_snapshots', count(*) from ai.fund_snapshots
   union all select 'cohort', count(*) from ai.investor_cohort_snapshots
   union all select 'narratives', count(*) from ai.narrative_documents;" 2>/dev/null

echo ""
echo "=== Recent ETL logs ==="
docker logs sfms-etl-pipeline-service --tail 30 2>&1 | tail -30
"""


def main() -> None:
    script = REMOTE.replace("__IM_DIR__", IM_DIR)
    c = paramiko.SSHClient()
    c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    c.connect(HOST, username=USER, password=PASSWORD, timeout=60, banner_timeout=60)
    _, stdout, stderr = c.exec_command(script, timeout=600)
    sys.stdout.buffer.write(stdout.read())
    err = stderr.read()
    if err.strip():
        sys.stdout.buffer.write(b"\nSTDERR:\n")
        sys.stdout.buffer.write(err)
    c.close()


if __name__ == "__main__":
    main()
