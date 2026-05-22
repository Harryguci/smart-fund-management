#!/usr/bin/env python3
"""Pull and restart frontend on gateway VPS (/app/smartfund/frontend)."""

from __future__ import annotations

import sys
from pathlib import Path

import paramiko

REPO = Path(__file__).resolve().parents[2]
HOST = "152.42.254.211"
USER = "root"
PASSWORD = "ngoc2806Anh"

ENV_PROD = r"""# VPS runtime — gateway :5000 for OAuth (never ngrok)
NEXTAUTH_URL=http://smartfund.ddns.net:3000
NEXTAUTH_SECRET=0977299721086178
NEXT_PUBLIC_AUTH_AUTHORITY=http://smartfund.ddns.net:5000
NEXT_PUBLIC_API_URL=http://smartfund.ddns.net:5000
NEXT_PUBLIC_CLIENT_ID=InvestorPortal_App
INTERNAL_AUTH_AUTHORITY=http://sfms-api-gateway:8080
INTERNAL_API_URL=http://sfms-api-gateway:8080
AUTH_CLIENT_SECRET=1q2w3e*
AUTH_ACCEPT_SELF_SIGNED_CERTS=false
NEXTAUTH_DEBUG=false
"""

REMOTE = r"""
set -e
cd /app/smartfund/frontend
test -f .env.prod || { echo 'Missing .env.prod'; exit 1; }
docker network inspect sfms-network >/dev/null 2>&1 || docker network create sfms-network
docker compose -f docker-compose.frontend.yml pull
docker compose -f docker-compose.frontend.yml up -d --no-build --force-recreate

echo ""
echo "=== Containers ==="
docker ps --format 'table {{.Names}}\t{{.Status}}\t{{.Ports}}' | grep -i sfms-frontend || true

echo ""
echo "=== Smoke ==="
curl -sS -o /dev/null -w 'frontend: %{http_code}\n' http://127.0.0.1:3000/ || true
"""


def main() -> None:
    local = REPO / "smartfund-frontend" / "docker-compose.frontend.yml"
    remote = "/app/smartfund/frontend/docker-compose.frontend.yml"

    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    print(f"Connecting to {HOST}...")
    client.connect(HOST, username=USER, password=PASSWORD, timeout=90, banner_timeout=90)

    client.exec_command("mkdir -p /app/smartfund/frontend")[1].read()
    sftp = client.open_sftp()
    sftp.put(str(local), remote)
    print(f"Uploaded {local.name} -> {remote}")

    env_remote = "/app/smartfund/frontend/.env.prod"
    with sftp.file(env_remote, "w") as f:
        f.write(ENV_PROD)
    print(f"Wrote {env_remote} (gateway auth URLs)")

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
    print("Frontend deploy finished.")


if __name__ == "__main__":
    main()
