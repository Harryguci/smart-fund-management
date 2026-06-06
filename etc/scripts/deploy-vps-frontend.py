#!/usr/bin/env python3
"""Pull latest frontend image on VPS and recreate container."""

from __future__ import annotations

import os
import sys

import paramiko

HOST = os.environ.get("VPS_HOST", "152.42.254.211")
USER = os.environ.get("VPS_USER", "root")
PASSWORD = os.environ.get("VPS_PASSWORD", "")
COMPOSE_DIR = os.environ.get("VPS_FRONTEND_DIR", "/root/sfms-frontend")


def run(client: paramiko.SSHClient, cmd: str, timeout: int = 120) -> int:
    print(f"\n$ {cmd}")
    _, stdout, stderr = client.exec_command(cmd, timeout=timeout)
    out = stdout.read().decode("utf-8", errors="replace")
    err = stderr.read().decode("utf-8", errors="replace")
    code = stdout.channel.recv_exit_status()
    if out.strip():
        print(out.rstrip())
    if err.strip():
        print(err.rstrip())
    print(f"[exit {code}]")
    return code


def main() -> int:
    if not PASSWORD:
        print("Set VPS_PASSWORD", file=sys.stderr)
        return 1

    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASSWORD, timeout=20, allow_agent=False, look_for_keys=False)

    found, out, _ = client.exec_command(
        "find /root -name docker-compose.frontend.yml 2>/dev/null | head -1",
        timeout=30,
    )
    found_path = out.read().decode().strip()
    compose_dir = os.path.dirname(found_path) if found_path else COMPOSE_DIR
    print(f"Using compose dir: {compose_dir}")

    code = run(
        client,
        f"cd {compose_dir} && docker compose -f docker-compose.frontend.yml pull && docker compose -f docker-compose.frontend.yml up -d",
        timeout=180,
    )
    if code != 0:
        client.close()
        return code

    run(client, "docker ps --filter name=sfms-frontend --format 'table {{.Names}}\t{{.Image}}\t{{.Status}}'")
    run(client, "curl -sS -o /dev/null -w 'frontend HTTP %{http_code}\\n' http://127.0.0.1:3000/")

    client.close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
