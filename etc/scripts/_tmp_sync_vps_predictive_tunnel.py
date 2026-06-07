#!/usr/bin/env python3
"""Sync the VPS gateway LOCAL_AI_TUNNEL_URL to the current ngrok tunnel and verify predictive routing."""

from __future__ import annotations

import json
import re
import sys
import urllib.request
from pathlib import Path

import paramiko

HOST = "152.42.254.211"
USER = "root"
PASSWORD = "ngoc2806Anh"

REPO = Path(__file__).resolve().parents[2]
GATEWAY_ENV_REMOTE = "/root/sfms-gateway/.env"
GATEWAY_COMPOSE_REMOTE = "/root/sfms-gateway/docker-compose.gateway.yml"


def get_current_ngrok_https_url() -> str:
    with urllib.request.urlopen("http://127.0.0.1:4040/api/tunnels", timeout=10) as resp:
        payload = json.loads(resp.read().decode("utf-8"))

    tunnels = payload.get("tunnels", [])
    for tunnel in tunnels:
        public_url = tunnel.get("public_url", "")
        if public_url.startswith("https://"):
            return public_url.rstrip("/")

    raise RuntimeError("No HTTPS ngrok tunnel found at http://127.0.0.1:4040/api/tunnels")


def connect() -> paramiko.SSHClient:
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASSWORD, timeout=60, banner_timeout=60)
    return client


def run(client: paramiko.SSHClient, cmd: str, timeout: int = 120) -> tuple[str, str, int]:
    stdin, stdout, stderr = client.exec_command(cmd, timeout=timeout)
    exit_status = stdout.channel.recv_exit_status()
    out = stdout.read().decode("utf-8", "replace")
    err = stderr.read().decode("utf-8", "replace")
    return out, err, exit_status


def update_remote_env(client: paramiko.SSHClient, tunnel_url: str) -> None:
    remote_script = f"""
set -e
cd /root/sfms-gateway
if [ ! -f .env ]; then
  cp env.gateway.example .env
fi
if grep -q '^LOCAL_AI_TUNNEL_URL=' .env 2>/dev/null; then
  sed -i 's|^LOCAL_AI_TUNNEL_URL=.*|LOCAL_AI_TUNNEL_URL={tunnel_url}|' .env
else
  echo 'LOCAL_AI_TUNNEL_URL={tunnel_url}' >> .env
fi
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway
sleep 6
echo 'LOCAL_AI_TUNNEL_URL_IN_ENV='
grep '^LOCAL_AI_TUNNEL_URL=' .env || true
echo 'PREDICTIVE_SERVICE_ADDRESS='
docker exec sfms-api-gateway printenv ServiceAddresses__PredictiveAnalyticsService || true
echo 'PREDICTIVE_ROUTE='
curl -sS -m 30 -o /dev/stdout -w '\\nHTTP=%{{http_code}}\\n' http://127.0.0.1:5000/api/predictive/api/v1/analysis/FPT
echo 'GATEWAY_LOG_TAIL='
docker logs sfms-api-gateway --since 10m 2>&1 | grep -iE 'predictive|analysis/FPT|Bad Gateway|502|Connection refused|LOCAL_AI_TUNNEL_URL' | tail -30 || true
"""

    out, err, code = run(client, remote_script, timeout=240)
    if out.strip():
        sys.stdout.buffer.write(out.encode("utf-8", "replace"))
        if not out.endswith("\n"):
          sys.stdout.buffer.write(b"\n")
    if err.strip():
        sys.stdout.buffer.write(b"STDERR:\n")
        sys.stdout.buffer.write(err.encode("utf-8", "replace"))
        if not err.endswith("\n"):
            sys.stdout.buffer.write(b"\n")
    if code != 0:
        raise RuntimeError(f"Remote gateway sync failed with exit code {code}")


def main() -> None:
    tunnel_url = get_current_ngrok_https_url()
    print(f"Current tunnel URL: {tunnel_url}")

    client = connect()
    try:
        out, err, code = run(client, "cd /root/sfms-gateway && grep '^LOCAL_AI_TUNNEL_URL=' .env 2>/dev/null || true", timeout=30)
        current_remote = out.strip()
        print(f"VPS gateway LOCAL_AI_TUNNEL_URL before sync: {current_remote or '<unset>'}")
        if current_remote.rstrip("/") != tunnel_url.rstrip("/"):
            print("Updating VPS gateway env and recreating api-gateway...")
            update_remote_env(client, tunnel_url)
        else:
            print("VPS gateway already points at the current tunnel. Recreating api-gateway anyway...")
            update_remote_env(client, tunnel_url)
    finally:
        client.close()


if __name__ == "__main__":
    main()
