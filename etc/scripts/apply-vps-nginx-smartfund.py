#!/usr/bin/env python3
"""Deploy docs/deploys/nginx-smartfund-https.conf to the frontend/gateway VPS."""

from __future__ import annotations

import os
import sys
from pathlib import Path

import paramiko

REPO_ROOT = Path(__file__).resolve().parents[2]
CONF_SOURCE = REPO_ROOT / "docs" / "deploys" / "nginx-smartfund-https.conf"
REMOTE_PATH = "/etc/nginx/sites-available/smartfund.ddns.net"

HOST = os.environ.get("VPS_HOST", "152.42.254.211")
USER = os.environ.get("VPS_USER", "root")
PASSWORD = os.environ.get("VPS_PASSWORD", "")


def main() -> int:
    if not PASSWORD:
        print("Set VPS_PASSWORD before running.", file=sys.stderr)
        return 1
    if not CONF_SOURCE.is_file():
        print(f"Missing config: {CONF_SOURCE}", file=sys.stderr)
        return 1

    content = CONF_SOURCE.read_text(encoding="utf-8")
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    print(f"Connecting to {USER}@{HOST} ...")
    client.connect(HOST, username=USER, password=PASSWORD, timeout=20, allow_agent=False, look_for_keys=False)

    backup_cmd = f"cp -a {REMOTE_PATH} {REMOTE_PATH}.bak.$(date +%Y%m%d%H%M%S) 2>/dev/null || true"
    _, stdout, _ = client.exec_command(backup_cmd, timeout=20)
    stdout.channel.recv_exit_status()
    print("Backed up existing nginx site config (if present).")

    sftp = client.open_sftp()
    with sftp.file(REMOTE_PATH, "w") as remote:
        remote.write(content)
    sftp.close()
    print(f"Uploaded {CONF_SOURCE.name} -> {REMOTE_PATH}")

    for cmd in [
        "nginx -t",
        "systemctl reload nginx",
        "curl -sS -o /dev/null -w 'HTTPS health via nginx HTTP %{http_code}\\n' -X POST https://smartfund.ddns.net/api/ekyc/registration/session -H 'Accept: application/json' -H 'Content-Type: application/json' -d '{}' -k",
    ]:
        print(f"\n$ {cmd}")
        _, stdout, stderr = client.exec_command(cmd, timeout=30)
        out = stdout.read().decode("utf-8", errors="replace")
        err = stderr.read().decode("utf-8", errors="replace")
        code = stdout.channel.recv_exit_status()
        if out.strip():
            print(out.rstrip())
        if err.strip():
            print(err.rstrip())
        print(f"[exit {code}]")
        if code != 0:
            client.close()
            return code

    client.close()
    print("\nNginx reload completed.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
