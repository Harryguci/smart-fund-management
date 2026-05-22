#!/usr/bin/env python3
"""Diagnose news crawler 502 via gateway VPS (152.42.254.211)."""

import sys

import paramiko

HOST = "152.42.254.211"
USER = "root"
PASSWORD = "ngoc2806Anh"

REMOTE = r"""
set -euo pipefail
echo "=== News crawler containers ==="
docker ps -a --format 'table {{.Names}}\t{{.Status}}\t{{.Ports}}' | grep -iE 'news|crawler|8007' || echo "(none)"

echo ""
echo "=== Port 8007 listeners on host ==="
ss -tlnp | grep ':8007' || netstat -tlnp 2>/dev/null | grep ':8007' || echo "nothing on 8007"

echo ""
echo "=== Gateway .env (news-related) ==="
grep -E 'NEWS_CRAWLER|ACCOUNTING' /root/sfms-gateway/.env 2>/dev/null || echo "no .env or no keys"

echo ""
echo "=== Gateway effective YARP news cluster ==="
docker exec sfms-api-gateway printenv \
  ReverseProxy__Clusters__news-crawler-service-cluster__Destinations__news-crawler-service__Address \
  ServiceAddresses__NewsCrawlerService 2>/dev/null || true

echo ""
echo "=== curl news paths ==="
for url in \
  'http://127.0.0.1:8007/health' \
  'http://127.0.0.1:8007/api/v1/articles?limit=1&offset=0' \
  'http://152.42.254.211:8007/health' \
  'http://127.0.0.1:5000/api/news/v1/articles?limit=1&offset=0' \
  'http://smartfund.ddns.net:5000/api/news/v1/articles?limit=1&offset=0'; do
  code=$(curl -sS -m 12 -o /tmp/news-test.out -w '%{http_code}' "$url" 2>/dev/null || echo '000')
  echo "$url -> HTTP $code"
  head -c 120 /tmp/news-test.out 2>/dev/null; echo ""
done

echo ""
echo "=== From inside gateway container ==="
docker exec sfms-api-gateway sh -c '
for url in http://127.0.0.1:8007/health http://152.42.254.211:8007/health http://smartfund.ddns.net:8007/health http://sfms-news-crawler-service:8007/health http://news-crawler-service:8007/health; do
  c=$(curl -sS -m 8 -o /dev/null -w "%{http_code}" "$url" 2>/dev/null || echo 000)
  echo "$url -> $c"
done
' 2>/dev/null || true

echo ""
echo "=== Recent gateway errors (news) ==="
docker logs sfms-api-gateway --tail 80 2>&1 | grep -iE 'news|8007|502|error|refused' | tail -25 || true
"""


def main() -> None:
    c = paramiko.SSHClient()
    c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    c.connect(HOST, username=USER, password=PASSWORD, timeout=60, banner_timeout=60)
    _, stdout, stderr = c.exec_command(REMOTE, timeout=120)
    out = stdout.read().decode("utf-8", errors="replace")
    err = stderr.read().decode("utf-8", errors="replace")
    print(out)
    if err.strip():
        print("STDERR:", err, file=sys.stderr)
    c.close()


if __name__ == "__main__":
    main()
