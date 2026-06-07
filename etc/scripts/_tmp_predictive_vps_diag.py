#!/usr/bin/env python3
"""Temporary VPS diagnostic for PredictiveAnalyticsService routing."""

from __future__ import annotations

import paramiko

HOST = "152.42.254.211"
USER = "root"
PASSWORD = "ngoc2806Anh"


def run(client: paramiko.SSHClient, cmd: str, timeout: int = 120) -> tuple[str, str, int]:
    stdin, stdout, stderr = client.exec_command(cmd, timeout=timeout)
    exit_status = stdout.channel.recv_exit_status()
    out = stdout.read().decode("utf-8", "replace")
    err = stderr.read().decode("utf-8", "replace")
    return out, err, exit_status


def main() -> None:
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASSWORD, timeout=60, banner_timeout=60)

    commands = [
        (
            "PREDICTIVE_UPSTREAM",
            "docker exec sfms-api-gateway printenv ReverseProxy__Clusters__predictive-analytics-service-cluster__Destinations__predictive-analytics-service__Address",
        ),
        (
            "NGROK_HEALTH",
            "curl -sS -m 15 -o /dev/stdout -w '\\nHTTP=%{http_code}\\n' https://delectably-primaeval-maxwell.ngrok-free.dev/health",
        ),
        (
            "PUBLIC_TRIGGER",
            "curl -sS -m 30 -o /dev/stdout -w '\\nHTTP=%{http_code}\\n' "
            "-X POST -H 'Content-Type: application/json' "
            "-H 'Authorization: Bearer invalid' "
            "-d '{\"symbols\":[\"FPT\"],\"force_regenerate\":false}' "
            "http://127.0.0.1:5000/api/predictive/api/v1/analysis/trigger",
        ),
        (
            "GATEWAY_LOGS",
            "docker logs sfms-api-gateway --since 20m 2>&1 | grep -iE 'predictive|ngrok|analysis/trigger|502|504|499' | tail -80",
        ),
    ]

    for label, cmd in commands:
        print(f"### {label}")
        out, err, status = run(client, cmd)
        if out:
            print(out.rstrip())
        if err.strip():
            print("STDERR:")
            print(err.rstrip())
        print(f"EXIT={status}")
        print()

    client.close()


if __name__ == "__main__":
    main()
