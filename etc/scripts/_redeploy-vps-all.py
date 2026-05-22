#!/usr/bin/env python3
"""Sync configs, stop IM ETL, redeploy gateway + IM VPS."""

from __future__ import annotations

import sys
from pathlib import Path

import paramiko

REPO = Path(__file__).resolve().parents[2]
GATEWAY_HOST = "152.42.254.211"
IM_HOST = "157.245.48.34"
USER = "root"
PASSWORD = "ngoc2806Anh"

GATEWAY_FILES = [
    (REPO / "gateway" / "appsettings.json", "/root/sfms-gateway/gateway/appsettings.json"),
    (REPO / "docker-compose.gateway.yml", "/root/sfms-gateway/docker-compose.gateway.yml"),
    (REPO / "sub-gateway" / "appsettings.json", "/root/sfms-gateway/sub-gateway.appsettings.json"),
]

IM_STAGING = [
    "docker-compose.yml",
    "docker-compose.vps.yml",
    "docker-compose.restore.yml",
    "env.vps.example",
    "infrastructure/config/rabbitmq.conf",
]


def connect(host: str) -> paramiko.SSHClient:
    c = paramiko.SSHClient()
    c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    c.connect(host, username=USER, password=PASSWORD, timeout=90, banner_timeout=90)
    return c


def run(client: paramiko.SSHClient, script: str, timeout: int = 600) -> None:
    _, stdout, stderr = client.exec_command(script, timeout=timeout)
    out = stdout.read().decode(errors="replace")
    err = stderr.read().decode(errors="replace")
    if out.strip():
        print(out)
    if err.strip():
        print("STDERR:", err, file=sys.stderr)


def deploy_gateway() -> None:
    print(f"\n========== Gateway VPS {GATEWAY_HOST} ==========")
    client = connect(GATEWAY_HOST)
    client.exec_command("mkdir -p /root/sfms-gateway/gateway")[1].read()
    sftp = client.open_sftp()
    for local, remote in GATEWAY_FILES:
        if local.exists():
            sftp.put(str(local), remote)
            print(f"Uploaded {local.name} -> {remote}")
    sftp.close()

    run(
        client,
        r"""
set -e
cd /root/sfms-gateway
# Ensure news crawler reachable from gateway container
grep -q '^NEWS_CRAWLER_API_BASE_URL=' .env 2>/dev/null || echo 'NEWS_CRAWLER_API_BASE_URL=http://news-crawler-service:8007' >> .env
sed -i 's|^NEWS_CRAWLER_API_BASE_URL=.*|NEWS_CRAWLER_API_BASE_URL=http://news-crawler-service:8007|' .env 2>/dev/null || true

docker compose -f docker-compose.gateway.yml pull api-gateway 2>&1 | tail -5 || true
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway
sleep 5
echo "=== Gateway env (AI tunnel) ==="
docker exec sfms-api-gateway printenv LOCAL_AI_TUNNEL_URL 2>/dev/null || docker exec sfms-api-gateway printenv ReverseProxy__Clusters__sentiment-analysis-service-cluster__Destinations__sentiment-analysis-service__Address 2>/dev/null || true
echo "=== Health ==="
curl -sS -o /dev/null -w 'news %{http_code}\n' 'http://127.0.0.1:5000/api/news/v1/articles?limit=1' || true
curl -sS -o /dev/null -w 'sentiment public %{http_code}\n' -H 'ngrok-skip-browser-warning: true' 'http://127.0.0.1:5000/api/sentiment/v1/public/ticker/FPT?limit=5' || true
docker compose -f docker-compose.gateway.yml ps api-gateway
""",
    )
    client.close()


def deploy_im() -> None:
    print(f"\n========== IM VPS {IM_HOST} ==========")
    im_root = REPO / "modules" / "InvestorManagement"
    client = connect(IM_HOST)
    sftp = client.open_sftp()
    client.exec_command("mkdir -p /root/sfms-im/infrastructure/config /root/sfms-im/scripts")[1].read()

    for rel in IM_STAGING:
        local = im_root / rel.replace("/", "\\") if "\\" in rel else im_root / rel
        if not local.exists():
            local = im_root / rel
        remote = f"/root/sfms-im/{rel}"
        remote_dir = "/".join(remote.split("/")[:-1])
        try:
            sftp.stat(remote_dir)
        except FileNotFoundError:
            client.exec_command(f"mkdir -p {remote_dir}")[1].read()
        sftp.put(str(local), remote)
        print(f"Uploaded {rel}")

    deploy_sh = REPO / "etc" / "scripts" / "deploy-im-vps.sh"
    sftp.put(str(deploy_sh), "/root/sfms-im/scripts/deploy-im-vps.sh")
    sftp.close()

    run(
        client,
        r"""
set -e
cd /root/sfms-im
COMPOSE='docker compose -f docker-compose.yml -f docker-compose.vps.yml'

echo "=== Stop ETL on IM VPS (runs locally) ==="
docker stop sfms-etl-pipeline-service 2>/dev/null || true
docker rm sfms-etl-pipeline-service 2>/dev/null || true
docker rm sfms-etl-pipeline-db-migrator 2>/dev/null || true

chmod +x scripts/deploy-im-vps.sh
bash scripts/deploy-im-vps.sh
""",
        timeout=900,
    )
    client.close()


def main() -> None:
    deploy_gateway()
    deploy_im()
    print("\nDone. On local machine run:")
    print("  .\\etc\\scripts\\redeploy-local-etl-minimal.ps1 -Build -StartTunnel")


if __name__ == "__main__":
    main()
