#!/usr/bin/env python3
"""Diagnose /admin load failures on VPS."""
import json
import paramiko
import sys

HOST = "152.42.254.211"
USER = "root"
PASSWORD = "ngoc2806Anh"

SCRIPT = r"""
set -e
echo "=== containers ==="
docker ps --format '{{.Names}}\t{{.Status}}' | grep -E 'sfms-(frontend|api-gateway)' || true

echo ""
echo "=== frontend recent errors ==="
docker logs sfms-frontend --tail 120 2>&1 | grep -iE 'error|fail|exception|admin|api/|401|403|500|timeout|ECONN|fetch' | tail -40 || true

echo ""
echo "=== gateway recent errors ==="
docker logs sfms-api-gateway --tail 80 2>&1 | grep -iE 'error|fail|admin|audit|compliance|fund|market|500|502|503|timeout' | tail -30 || true

echo ""
echo "=== admin API via gateway (no auth) ==="
paths=(
  "/api/admin/funds/summary"
  "/api/admin/funds/dashboard/chart?months=6"
  "/api/audit/stream"
  "/api/admin/compliance/breaches"
  "/api/market-data/v1/alerts/events?limit=5"
)
for p in "${paths[@]}"; do
  code=$(curl -sS -o /tmp/body.txt -w "%{http_code}" --connect-timeout 15 "http://127.0.0.1:5000$p" || echo "000")
  body=$(head -c 200 /tmp/body.txt 2>/dev/null | tr '\n' ' ')
  echo "  $p -> HTTP $code ${body}"
done

echo ""
echo "=== IM VPS reachability from gateway host ==="
IM=157.245.48.34
for spec in "5191:/api/admin/funds/summary" "5005:/api/audit/stream" "5004:/api/admin/compliance/breaches" "5200:/api/v1/alerts/events?limit=5" "5200:/api/market-data/v1/alerts/events?limit=5"; do
  port="${spec%%:*}"
  path="${spec#*:}"
  code=$(curl -sS -o /tmp/body.txt -w "%{http_code}" --connect-timeout 10 "http://$IM:$port$path" 2>/dev/null || echo "000")
  body=$(head -c 120 /tmp/body.txt 2>/dev/null | tr '\n' ' ')
  echo "  IM:$port $path -> HTTP $code ${body}"
done

echo ""
echo "=== OIDC token (password grant) for authenticated probe ==="
TOKEN=$(curl -sS --connect-timeout 15 -X POST "http://127.0.0.1:5000/connect/token" \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "grant_type=password&username=admin&password=1q2w3E*&client_id=InvestorPortal_App&client_secret=1q2w3e*&scope=openid profile email phone roles offline_access SmartFundManagementSystemApplication" \
  | python3 -c "import sys,json; d=json.load(sys.stdin); print(d.get('access_token',''))" 2>/dev/null || true)
if [ -z "$TOKEN" ]; then
  echo "  token: FAILED (cannot test authed APIs)"
else
  echo "  token: ok (${#TOKEN} chars)"
  for p in "${paths[@]}"; do
    code=$(curl -sS -o /tmp/body.txt -w "%{http_code}" --connect-timeout 30 \
      -H "Authorization: Bearer $TOKEN" "http://127.0.0.1:5000$p" || echo "000")
    body=$(head -c 180 /tmp/body.txt 2>/dev/null | tr '\n' ' ')
    echo "  authed $p -> HTTP $code ${body}"
  done
fi
"""

def main():
    c = paramiko.SSHClient()
    c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    c.connect(HOST, username=USER, password=PASSWORD, timeout=60)
    _, o, e = c.exec_command(SCRIPT, timeout=180)
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    print(o.read().decode())
    err = e.read().decode()
    if err.strip():
        print("STDERR:", err, file=sys.stderr)
    c.close()

if __name__ == "__main__":
    main()
