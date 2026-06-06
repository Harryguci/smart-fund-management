#!/usr/bin/env python3
"""One-off VPS gateway diagnostics via SSH. Credentials via env or argv — do not commit secrets."""

from __future__ import annotations

import json
import os
import sys

import paramiko


HOST = os.environ.get("VPS_HOST", "152.42.254.211")
USER = os.environ.get("VPS_USER", "root")
PASSWORD = os.environ.get("VPS_PASSWORD", "")


def run(client: paramiko.SSHClient, cmd: str, timeout: int = 30) -> tuple[int, str, str]:
    print(f"\n$ {cmd}")
    _, stdout, stderr = client.exec_command(cmd, timeout=timeout)
    out = stdout.read().decode("utf-8", errors="replace")
    err = stderr.read().decode("utf-8", errors="replace")
    code = stdout.channel.recv_exit_status()
    if out.strip():
        print(out.rstrip())
    if err.strip():
        print(err.rstrip(), file=sys.stderr)
    print(f"[exit {code}]")
    return code, out, err


def main() -> int:
    password = PASSWORD or (sys.argv[1] if len(sys.argv) > 1 else "")
    if not password:
        print("Usage: VPS_PASSWORD=... python check-vps-gateway.py", file=sys.stderr)
        return 1

    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    print(f"Connecting to {USER}@{HOST} ...")
    client.connect(HOST, username=USER, password=password, timeout=20, allow_agent=False, look_for_keys=False)

    commands = [
        "uname -a",
        "docker ps --format 'table {{.Names}}\t{{.Status}}\t{{.Ports}}' | grep -E 'sfms|NAMES' || docker ps --format 'table {{.Names}}\t{{.Status}}\t{{.Ports}}'",
        "test -f /root/sfms-gateway/.env && grep -E 'LOCAL_AI_TUNNEL_URL|GATEWAY_PUBLIC|IM_VPS|CORS' /root/sfms-gateway/.env || echo 'No /root/sfms-gateway/.env'",
        "docker exec sfms-api-gateway printenv | grep -E 'LOCAL_AI_TUNNEL|ReverseProxy__Clusters__ekyc|ServiceAddresses__Ekyc|ASPNETCORE_ENVIRONMENT' | sort",
        "curl -sS -o /dev/null -w 'gateway health HTTP %{http_code}\\n' http://127.0.0.1:5000/health",
        "curl -sS -X POST http://127.0.0.1:5000/api/ekyc/registration/session -H 'Accept: application/json' -H 'Content-Length: 0' -w '\\nHTTP %{http_code}\\n'",
        "curl -sS -X POST https://smartfund.ddns.net/api/ekyc/registration/session -H 'Accept: application/json' -H 'Content-Length: 0' -k -w '\\nHTTPS HTTP %{http_code}\\n' | tail -5",
        "docker logs sfms-api-gateway --tail 30 2>&1",
        "nginx -t 2>&1; grep -n 'location /api/' /etc/nginx/sites-enabled/smartfund.ddns.net 2>/dev/null || grep -n 'location /api/' /etc/nginx/sites-available/smartfund.ddns.net 2>/dev/null || echo 'nginx site not found'",
        "grep -E 'client_max_body_size|large_client_header|proxy_buffer' /etc/nginx/sites-available/smartfund.ddns.net 2>/dev/null || true",
    ]

    results: dict[str, object] = {"host": HOST, "checks": []}
    for cmd in commands:
        code, out, err = run(client, cmd)
        results["checks"].append({"cmd": cmd, "exit": code, "stdout_len": len(out), "stderr_len": len(err)})

    client.close()
    print("\n=== Summary JSON ===")
    print(json.dumps(results, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
