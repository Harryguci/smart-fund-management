#!/usr/bin/env python3
"""Deploy frontend + news crawler + gateway on gateway VPS (152.42.254.211)."""

from __future__ import annotations

import sys
from pathlib import Path

import paramiko

REPO = Path(__file__).resolve().parents[2]
HOST = "152.42.254.211"
USER = "root"
PASSWORD = "ngoc2806Anh"

UPLOADS = [
    (REPO / "docker-compose.gateway.yml", "/root/sfms-gateway/docker-compose.gateway.yml"),
    (REPO / "gateway" / "appsettings.json", "/root/sfms-gateway/gateway/appsettings.json"),
    (REPO / "sub-gateway" / "appsettings.json", "/root/sfms-gateway/sub-gateway.appsettings.json"),
    (REPO / "env.gateway.example", "/root/sfms-gateway/env.gateway.example"),
    (
        REPO / "smartfund-frontend" / "docker-compose.frontend.yml",
        "/app/smartfund/frontend/docker-compose.frontend.yml",
    ),
    (
        REPO / "modules/AIIntelligence/services/NewsCrawlerService/docker-compose.yml",
        "/app/smartfund/docker-compose.yml",
    ),
]

REMOTE = r"""
set -e
export DEBIAN_FRONTEND=noninteractive

# --- Gateway (/root/sfms-gateway) ---
mkdir -p /root/sfms-gateway/gateway
cd /root/sfms-gateway
if [ ! -f .env ]; then
  cp env.gateway.example .env
fi
grep -q '^IM_VPS_HOST=' .env || echo 'IM_VPS_HOST=157.245.48.34' >> .env
sed -i 's|^IM_VPS_HOST=.*|IM_VPS_HOST=157.245.48.34|' .env
sed -i 's|^GATEWAY_PUBLIC_URL=.*|GATEWAY_PUBLIC_URL=http://smartfund.ddns.net:5000|' .env
sed -i 's|^NEWS_CRAWLER_API_BASE_URL=.*|NEWS_CRAWLER_API_BASE_URL=http://news-crawler-service:8007|' .env
grep -q '^ASPNETCORE_ENVIRONMENT=' .env || echo 'ASPNETCORE_ENVIRONMENT=Production' >> .env

docker network inspect sfms-network >/dev/null 2>&1 || docker network create sfms-network

docker compose -f docker-compose.gateway.yml pull api-gateway
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway

# --- News crawler (/app/smartfund) ---
cd /app/smartfund
docker compose pull news-crawler
docker compose up -d --no-build --force-recreate news-crawler
docker network connect sfms-network news-crawler-service 2>/dev/null || true

# --- Frontend (/app/smartfund/frontend) ---
cd /app/smartfund/frontend
if [ ! -f .env.prod ] && [ -f .env ]; then
  cp .env .env.prod
fi
test -f .env.prod || { echo 'Missing .env.prod (copy .env.prod.example)'; exit 1; }
docker network inspect sfms-network >/dev/null 2>&1 || docker network create sfms-network
docker compose -f docker-compose.frontend.yml pull
docker compose -f docker-compose.frontend.yml up -d --no-build --force-recreate

echo ""
echo "=== Containers ==="
docker ps --format 'table {{.Names}}\t{{.Status}}\t{{.Ports}}' | grep -iE 'sfms|news-crawler' || true

echo ""
echo "=== Smoke tests ==="
curl -sS -o /dev/null -w 'gateway health: %{http_code}\n' http://127.0.0.1:5000/health || true
curl -sS -o /dev/null -w 'frontend: %{http_code}\n' http://127.0.0.1:3000/ || true
curl -sS -o /dev/null -w 'news health: %{http_code}\n' http://127.0.0.1:8007/health || true
curl -sS -o /dev/null -w 'news changes+cursor: %{http_code}\n' \
  'http://127.0.0.1:8007/api/v1/articles/changes?limit=2&after_crawled_at=2026-05-16T10%3A41%3A00.505271Z' || true
curl -sS -o /dev/null -w 'gateway news proxy: %{http_code}\n' \
  'http://127.0.0.1:5000/api/news/v1/articles?limit=1' || true
docker exec sfms-api-gateway printenv NEWS_CRAWLER_API_BASE_URL ReverseProxy__Clusters__news-crawler-service-cluster__Destinations__news-crawler-service__Address 2>/dev/null || true
"""


def main() -> None:
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    print(f"Connecting to {HOST}...")
    client.connect(HOST, username=USER, password=PASSWORD, timeout=90, banner_timeout=90)

    client.exec_command("mkdir -p /root/sfms-gateway/gateway /app/smartfund/frontend")[1].read()
    sftp = client.open_sftp()
    for local, remote in UPLOADS:
        if not local.exists():
            print(f"SKIP missing {local}", file=sys.stderr)
            continue
        sftp.put(str(local), remote)
        print(f"Uploaded {local.name} -> {remote}")
    sftp.close()

    print("Running remote deploy...")
    _, stdout, stderr = client.exec_command(REMOTE, timeout=600)
    out = stdout.read().decode(errors="replace")
    err = stderr.read().decode(errors="replace")
    if out.strip():
        print(out)
    if err.strip():
        print("STDERR:", err, file=sys.stderr)
    code = stdout.channel.recv_exit_status()
    client.close()
    if code != 0:
        sys.exit(code)
    print("Deploy finished.")


if __name__ == "__main__":
    main()
