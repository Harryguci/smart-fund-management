#!/usr/bin/env python3
"""Deploy admin load fixes: gateway JWT + verify authenticated admin APIs."""
from pathlib import Path

import paramiko

HOST = "152.42.254.211"
USER = "root"
PASSWORD = "ngoc2806Anh"
REPO = Path(__file__).resolve().parents[2]

FILES = [
    (REPO / "gateway" / "appsettings.json", "/root/sfms-gateway/gateway/appsettings.json"),
    (REPO / "docker-compose.gateway.yml", "/root/sfms-gateway/docker-compose.gateway.yml"),
]

REMOTE = r"""
set -e
cd /root/sfms-gateway
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway
sleep 5
echo "=== JWT env ==="
docker exec sfms-api-gateway printenv | grep -E '^Jwt__' | sort

echo ""
echo "=== token ==="
TOK_JSON=$(curl -sS --connect-timeout 20 -X POST "http://127.0.0.1:5000/connect/token" \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "grant_type=password&username=admin&password=1q2w3E*&client_id=InvestorPortal_App&client_secret=1q2w3e*&scope=openid profile email phone roles offline_access SmartFundManagementSystemApplication")
echo "$TOK_JSON" | head -c 200
echo ""
TOKEN=$(echo "$TOK_JSON" | python3 -c "import sys,json; d=json.load(sys.stdin); print(d.get('access_token',''))" 2>/dev/null || true)
if [ -z "$TOKEN" ]; then
  echo "TOKEN_FAILED"
  exit 0
fi
echo "TOKEN_OK len=${#TOKEN}"

echo ""
echo "=== authed admin APIs ==="
for p in \
  "/api/admin/funds/summary" \
  "/api/admin/funds/dashboard/chart?months=6" \
  "/api/audit/stream?limit=4" \
  "/api/admin/compliance/breaches" \
  "/api/market-data/v1/alerts/events?limit=5"; do
  code=$(curl -sS -o /tmp/r.json -w "%{http_code}" --connect-timeout 25 \
    -H "Authorization: Bearer $TOKEN" "http://127.0.0.1:5000$p" || echo "000")
  body=$(head -c 100 /tmp/r.json | tr '\n' ' ')
  echo "  $p -> HTTP $code $body"
done
"""


def main() -> None:
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASSWORD, timeout=60, banner_timeout=60)
    client.exec_command("mkdir -p /root/sfms-gateway/gateway")[1].read()
    sftp = client.open_sftp()
    for local, remote in FILES:
        sftp.put(str(local), remote)
    sftp.close()
    _, stdout, stderr = client.exec_command(REMOTE, timeout=120)
    import sys

    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    print(stdout.read().decode())
    err = stderr.read().decode()
    if err.strip():
        print("STDERR:", err)
    client.close()


if __name__ == "__main__":
    main()
