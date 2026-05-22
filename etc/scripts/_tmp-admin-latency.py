#!/usr/bin/env python3
"""Measure /admin SSR API latency on gateway VPS."""
import paramiko
import sys

HOST = "152.42.254.211"
USER = "root"
PASSWORD = "ngoc2806Anh"

SCRIPT = r"""
set -e
GW_HOST=http://127.0.0.1:5000
GW_DOCKER=http://sfms-api-gateway:8080
PUB=http://smartfund.ddns.net:5000
FE=http://127.0.0.1:3000

time_curl() {
  curl -sS -o /dev/null -w "%{time_total}|%{http_code}" --connect-timeout 10 "$1" 2>/dev/null || echo "fail|000"
}

echo "=== frontend env (API) ==="
docker exec sfms-frontend printenv INTERNAL_API_URL NEXT_PUBLIC_API_URL 2>/dev/null || true

echo ""
echo "=== page TTFB (no auth cookie — may redirect) ==="
for path in /admin /dashboard; do
  curl -sS -o /dev/null -w "  $path: %{time_total}s HTTP %{http_code}\n" "$FE$path"
done

echo ""
echo "=== gateway :5000 (host, no auth) ==="
paths=(
  "/api/admin/funds/summary"
  "/api/admin/funds/dashboard/chart?months=6"
  "/api/audit/stream"
  "/api/admin/compliance/breaches"
  "/api/market-data/v1/alerts/events?limit=5"
)
for p in "${paths[@]}"; do
  r=$(time_curl "$GW_HOST$p")
  t="${r%%|*}"; code="${r##*|}"
  echo "  host $p -> ${t}s HTTP $code"
done

echo ""
echo "=== from frontend container (SSR path) ==="
for p in "${paths[@]}"; do
  r=$(docker run --rm --network sfms-network curlimages/curl:8.5.0 -sS -o /dev/null -w "%{time_total}|%{http_code}" --connect-timeout 10 "$GW_DOCKER$p" 2>/dev/null || echo "fail|000")
  t="${r%%|*}"; code="${r##*|}"
  echo "  docker $p -> ${t}s HTTP $code"
done

echo ""
echo "=== hairpin vs internal (frontend network) ==="
for target in "$PUB" "$GW_DOCKER"; do
  r=$(docker run --rm --network sfms-network curlimages/curl:8.5.0 -sS -o /dev/null -w "%{time_total}|%{http_code}" --connect-timeout 10 "$target/api/admin/funds/summary" 2>/dev/null || echo "fail|000")
  echo "  $target/api/admin/funds/summary -> ${r}"
done

echo ""
echo "=== direct backends (bypass gateway) ==="
direct=(
  "http://sfms-fund-management-service:8080/api/admin/funds/summary"
  "http://sfms-audit-service:8080/api/audit/stream"
  "http://sfms-compliance-service:8080/api/admin/compliance/breaches"
  "http://sfms-market-data-service:8080/api/market-data/v1/alerts/events?limit=5"
)
for url in "${direct[@]}"; do
  r=$(docker run --rm --network sfms-network curlimages/curl:8.5.0 -sS -o /dev/null -w "%{time_total}|%{http_code}" --connect-timeout 10 "$url" 2>/dev/null || echo "fail|000")
  echo "  $url -> ${r}"
done

echo ""
echo "=== gateway -> IM VPS (cross-host upstream) ==="
IM=157.245.48.34
im_paths=(
  "5191|/api/admin/funds/summary"
  "5191|/api/admin/funds/dashboard/chart?months=6"
  "5005|/api/audit/stream"
  "5004|/api/admin/compliance/breaches"
  "5200|/api/market-data/v1/alerts/events?limit=5"
)
for item in "${im_paths[@]}"; do
  port="${item%%|*}"
  path="${item##*|}"
  r=$(time_curl "http://$IM:$port$path")
  echo "  IM:$port $path -> ${r}"
done

echo ""
echo "=== recent frontend slow logs ==="
docker logs sfms-frontend --tail 80 2>&1 | grep -iE '\[api\]|fetch failed|timeout|admin' | tail -20 || true
"""

def main():
    c = paramiko.SSHClient()
    c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    c.connect(HOST, username=USER, password=PASSWORD, timeout=60)
    _, o, e = c.exec_command(SCRIPT, timeout=120)
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    print(o.read().decode())
    err = e.read().decode()
    if err:
        print("STDERR:", err, file=sys.stderr)
    c.close()

if __name__ == "__main__":
    main()
