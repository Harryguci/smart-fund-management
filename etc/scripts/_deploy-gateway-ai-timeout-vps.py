#!/usr/bin/env python3
"""Deploy AI timeout fixes to gateway VPS: nginx /api/ timeouts + YARP ActivityTimeout."""

from __future__ import annotations

import os
import sys
from pathlib import Path

import paramiko

REPO = Path(__file__).resolve().parents[2]
HOST = os.environ.get("VPS_HOST", "152.42.254.211")
USER = os.environ.get("VPS_USER", "root")
PASSWORD = os.environ.get("VPS_PASSWORD", "ngoc2806Anh")

NGINX_LOCAL = REPO / "docs" / "deploys" / "nginx-smartfund-https.conf"
NGINX_REMOTE = "/etc/nginx/sites-available/smartfund.ddns.net"

UPLOADS = [
    (REPO / "gateway" / "appsettings.json", "/root/sfms-gateway/gateway/appsettings.json"),
    (REPO / "docker-compose.gateway.yml", "/root/sfms-gateway/docker-compose.gateway.yml"),
    (REPO / "env.gateway.example", "/root/sfms-gateway/env.gateway.example"),
]

VERIFY_ENV_KEYS = [
    "ReverseProxy__Clusters__sentiment-analysis-service-cluster__HttpRequest__ActivityTimeout",
    "ReverseProxy__Clusters__predictive-analytics-service-cluster__HttpRequest__ActivityTimeout",
    "ReverseProxy__Clusters__financial-rag-service-cluster__HttpRequest__ActivityTimeout",
    "LOCAL_AI_TUNNEL_URL",
]

REMOTE_GATEWAY = r"""
set -e
cd /root/sfms-gateway
mkdir -p gateway
test -f gateway/appsettings.json
test -f docker-compose.gateway.yml
if [ ! -f .env ]; then
  cp env.gateway.example .env
fi
grep -q '^ASPNETCORE_ENVIRONMENT=' .env || echo 'ASPNETCORE_ENVIRONMENT=Production' >> .env
docker network inspect sfms-network >/dev/null 2>&1 || docker network create sfms-network
docker compose -f docker-compose.gateway.yml pull api-gateway
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway
sleep 5
docker ps --filter name=sfms-api-gateway --format '{{.Names}} {{.Status}}'
"""


def run(client: paramiko.SSHClient, cmd: str, timeout: int = 120) -> tuple[int, str, str]:
    _, stdout, stderr = client.exec_command(cmd, timeout=timeout)
    out = stdout.read().decode("utf-8", errors="replace")
    err = stderr.read().decode("utf-8", errors="replace")
    code = stdout.channel.recv_exit_status()
    return code, out, err


def main() -> int:
    if not PASSWORD:
        print("Set VPS_PASSWORD.", file=sys.stderr)
        return 1

    for local, _ in UPLOADS:
        if not local.is_file():
            print(f"Missing file: {local}", file=sys.stderr)
            return 1
    if not NGINX_LOCAL.is_file():
        print(f"Missing nginx config: {NGINX_LOCAL}", file=sys.stderr)
        return 1

    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    print(f"Connecting to {USER}@{HOST} ...")
    client.connect(HOST, username=USER, password=PASSWORD, timeout=90, banner_timeout=90)

    client.exec_command("mkdir -p /root/sfms-gateway/gateway")[1].read()
    sftp = client.open_sftp()
    for local, remote in UPLOADS:
        sftp.put(str(local), remote)
        print(f"Uploaded {local.relative_to(REPO)} -> {remote}")
    sftp.close()

    print("\n=== Recreate api-gateway ===")
    code, out, err = run(client, REMOTE_GATEWAY, timeout=300)
    if out.strip():
        print(out.rstrip())
    if err.strip():
        print("STDERR:", err.rstrip())
    if code != 0:
        client.close()
        return code

    print("\n=== Verify gateway env (AI timeouts) ===")
    for key in VERIFY_ENV_KEYS:
        code, out, _ = run(
            client,
            f"docker exec sfms-api-gateway printenv {key} 2>/dev/null || echo '(unset)'",
            timeout=30,
        )
        value = out.strip() or "(unset)"
        print(f"  {key} = {value}")

    print("\n=== Deploy nginx (proxy_read_timeout 3600s on /api/) ===")
    run(client, f"cp -a {NGINX_REMOTE} {NGINX_REMOTE}.bak.$(date +%Y%m%d%H%M%S) 2>/dev/null || true")
    sftp = client.open_sftp()
    with sftp.file(NGINX_REMOTE, "w") as remote:
        remote.write(NGINX_LOCAL.read_text(encoding="utf-8"))
    sftp.close()
    print(f"Uploaded {NGINX_LOCAL.name} -> {NGINX_REMOTE}")

    for cmd in ("nginx -t", "systemctl reload nginx"):
        print(f"\n$ {cmd}")
        code, out, err = run(client, cmd, timeout=30)
        if out.strip():
            print(out.rstrip())
        if err.strip():
            print(err.rstrip())
        if code != 0:
            client.close()
            return code

    print("\n=== Nginx /api/ timeout check ===")
    code, out, _ = run(
        client,
        f"grep -A6 'location /api/' {NGINX_REMOTE} | grep proxy_read_timeout || true",
        timeout=15,
    )
    print(out.strip() or "(proxy_read_timeout not found — check config)")

    print("\n=== Smoke tests ===")
    for label, cmd in [
        ("gateway health", "curl -sS -o /dev/null -w '%{http_code}' http://127.0.0.1:5000/health"),
        (
            "sentiment public health via gateway",
            "curl -sS -o /dev/null -w '%{http_code}' -H 'ngrok-skip-browser-warning: true' "
            "http://127.0.0.1:5000/api/sentiment/v1/public/health",
        ),
    ]:
        code, out, err = run(client, cmd, timeout=60)
        status = out.strip() or err.strip() or str(code)
        print(f"  {label}: {status}")

    client.close()
    print("\nDeploy completed.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
