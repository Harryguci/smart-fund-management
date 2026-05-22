#!/usr/bin/env python3
"""Fix news crawler upstream for gateway on 152.42.254.211."""

import sys

import paramiko

HOST = "152.42.254.211"
USER = "root"
PASSWORD = "ngoc2806Anh"
GATEWAY_DIR = "/root/sfms-gateway"
# Docker DNS name on shared sfms-network (after network connect)
NEWS_UPSTREAM = "http://news-crawler-service:8007"

REMOTE = f"""
set -euo pipefail
echo "=== Attach news crawler to sfms-network (idempotent) ==="
docker network inspect sfms-network >/dev/null 2>&1 || docker network create sfms-network
docker network connect sfms-network news-crawler-service 2>/dev/null || true

echo ""
echo "=== Update gateway .env ==="
mkdir -p {GATEWAY_DIR}
touch {GATEWAY_DIR}/.env
if grep -q '^NEWS_CRAWLER_API_BASE_URL=' {GATEWAY_DIR}/.env; then
  sed -i 's|^NEWS_CRAWLER_API_BASE_URL=.*|NEWS_CRAWLER_API_BASE_URL={NEWS_UPSTREAM}|' {GATEWAY_DIR}/.env
else
  echo 'NEWS_CRAWLER_API_BASE_URL={NEWS_UPSTREAM}' >> {GATEWAY_DIR}/.env
fi
grep NEWS_CRAWLER {GATEWAY_DIR}/.env

echo ""
echo "=== Recreate api-gateway ==="
cd {GATEWAY_DIR}
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway
sleep 4

echo ""
echo "=== Effective cluster address ==="
docker exec sfms-api-gateway printenv \
  ReverseProxy__Clusters__news-crawler-service-cluster__Destinations__news-crawler-service__Address

echo ""
echo "=== Test from gateway container ==="
docker exec sfms-api-gateway curl -sS -m 10 -o /dev/null -w 'news-crawler-service health: %{{http_code}}\\n' {NEWS_UPSTREAM}/health
docker exec sfms-api-gateway curl -sS -m 10 -o /dev/null -w 'via gateway: %{{http_code}}\\n' 'http://127.0.0.1:5000/api/news/v1/articles?limit=1&offset=0'

echo ""
echo "=== Public URL smoke ==="
curl -sS -m 15 -o /dev/null -w 'smartfund gateway news: %{{http_code}}\\n' 'http://127.0.0.1:5000/api/news/v1/articles?limit=1&offset=0'
"""


def main() -> None:
    c = paramiko.SSHClient()
    c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    c.connect(HOST, username=USER, password=PASSWORD, timeout=60, banner_timeout=60)
    _, stdout, stderr = c.exec_command(REMOTE, timeout=180)
    print(stdout.read().decode("utf-8", errors="replace"))
    err = stderr.read().decode("utf-8", errors="replace")
    if err.strip():
        print("STDERR:", err, file=sys.stderr)
    c.close()


if __name__ == "__main__":
    main()
