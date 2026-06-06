#!/usr/bin/env python3
"""Upload IM compose env fix and recreate identity-service with Ekyc gateway URL."""

from __future__ import annotations

import os
import sys
from pathlib import Path

import paramiko

REPO_ROOT = Path(__file__).resolve().parents[2]
IM_ROOT = REPO_ROOT / "modules" / "InvestorManagement"

HOST = os.environ.get("IM_VPS_HOST", "157.245.48.34")
USER = os.environ.get("VPS_USER", "root")
PASSWORD = os.environ.get("VPS_PASSWORD", "")
REMOTE_DIR = os.environ.get("IM_DEPLOY_DIR", "/root/sfms-im")
EKYC_URL = os.environ.get("EKYC_SERVICE_BASE_URL", "http://smartfund.ddns.net:5000")

UPLOAD_FILES = [
    IM_ROOT / "docker-compose.yml",
    IM_ROOT / "docker-compose.vps.yml",
    IM_ROOT / ".env.vps.example",
]


def run(client: paramiko.SSHClient, cmd: str, timeout: int = 120) -> tuple[int, str]:
    print(f"\n$ {cmd}")
    _, stdout, stderr = client.exec_command(cmd, timeout=timeout)
    out = stdout.read().decode("utf-8", errors="replace")
    err = stderr.read().decode("utf-8", errors="replace")
    code = stdout.channel.recv_exit_status()
    text = (out + err).strip()
    if text:
        print(text)
    print(f"[exit {code}]")
    return code, text


def main() -> int:
    if not PASSWORD:
        print("Set VPS_PASSWORD", file=sys.stderr)
        return 1

    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASSWORD, timeout=20, allow_agent=False, look_for_keys=False)

    sftp = client.open_sftp()
    try:
        for local_path in UPLOAD_FILES:
            if not local_path.is_file():
                print(f"Missing: {local_path}", file=sys.stderr)
                return 1
            remote_name = local_path.name
            remote_path = f"{REMOTE_DIR}/{remote_name}"
            print(f"Upload {local_path.name} -> {remote_path}")
            sftp.put(str(local_path), remote_path)
        sftp.put(str(IM_ROOT / ".env.vps.example"), f"{REMOTE_DIR}/env.vps.example")
    finally:
        sftp.close()

    code, _ = run(client, f"mkdir -p {REMOTE_DIR}")
    if code != 0:
        client.close()
        return code

    run(
        client,
        f"test -f {REMOTE_DIR}/.env || cp {REMOTE_DIR}/env.vps.example {REMOTE_DIR}/.env",
    )
    run(
        client,
        f"grep -q '^EKYC_SERVICE_BASE_URL=' {REMOTE_DIR}/.env "
        f"&& sed -i 's|^EKYC_SERVICE_BASE_URL=.*|EKYC_SERVICE_BASE_URL={EKYC_URL}|' {REMOTE_DIR}/.env "
        f"|| echo 'EKYC_SERVICE_BASE_URL={EKYC_URL}' >> {REMOTE_DIR}/.env",
    )

    code, _ = run(
        client,
        f"cd {REMOTE_DIR} && docker compose -f docker-compose.yml -f docker-compose.vps.yml pull identity-service",
        timeout=300,
    )
    if code != 0:
        client.close()
        return code

    code, _ = run(
        client,
        f"cd {REMOTE_DIR} && docker compose -f docker-compose.yml -f docker-compose.vps.yml up -d --no-build --force-recreate identity-service",
        timeout=180,
    )
    if code != 0:
        client.close()
        return code

    run(
        client,
        f"docker exec sfms-identity-service printenv RemoteServices__Ekyc__BaseUrl",
    )
    run(client, "sleep 20")
    run(
        client,
        "curl -sS -o /dev/null -w 'identity openid HTTP %{http_code}\\n' http://127.0.0.1:44301/.well-known/openid-configuration",
    )
    run(
        client,
        "curl -sS -o /dev/null -w 'internal user lookup HTTP %{http_code}\\n' "
        "-H 'X-Internal-Api-Key: REDACTED_INTERNAL_API_KEY' "
        "http://127.0.0.1:44301/api/internal/users/by-username/chuhuy1",
    )

    client.close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
