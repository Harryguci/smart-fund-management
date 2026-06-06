#!/usr/bin/env python3
from __future__ import annotations

import os
import sys

import paramiko

HOST = "152.42.254.211"
USER = "root"
PASSWORD = os.environ.get("VPS_PASSWORD", "")


def run(client: paramiko.SSHClient, cmd: str, timeout: int = 45) -> None:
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


def main() -> int:
    if not PASSWORD:
        print("Set VPS_PASSWORD", file=sys.stderr)
        return 1

    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASSWORD, timeout=20, allow_agent=False, look_for_keys=False)

    run(
        client,
        r"""bash -lc 'SESSION=$(curl -sS -X POST http://127.0.0.1:5000/api/ekyc/registration/session -H "Accept: application/json" -H "Content-Length: 0" | sed -n "s/.*\"id\":\"\([^\"]*\)\".*/\1/p"); echo Session=$SESSION; printf iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg== | base64 -d > /tmp/test-id.png; curl -sS -X POST "http://127.0.0.1:5000/api/ekyc/registration/session/${SESSION}/document" -F "document=@/tmp/test-id.png;type=image/png" -w "\nHTTP %{http_code}\n"'""",
    )

    run(
        client,
        "curl -sS -H 'ngrok-skip-browser-warning: true' -o /dev/null -w 'ngrok /health HTTP %{http_code}\\n' https://delectably-primaeval-maxwell.ngrok-free.dev/health",
    )

    run(
        client,
        "curl -sS -H 'ngrok-skip-browser-warning: true' -o /dev/null -w 'ngrok ekyc session HTTP %{http_code}\\n' -X POST https://delectably-primaeval-maxwell.ngrok-free.dev/api/ekyc/registration/session -H 'Accept: application/json' -H 'Content-Length: 0'",
    )

    run(client, "docker logs sfms-api-gateway 2>&1 | grep 'ekyc/registration' | tail -15")

    run(client, "sed -n '55,75p' /etc/nginx/sites-available/smartfund.ddns.net")

    client.close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
