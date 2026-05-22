#!/usr/bin/env python3
"""Deploy gateway appsettings sentiment route fix to VPS."""

from pathlib import Path

import paramiko

REPO = Path(__file__).resolve().parents[2]
HOST = "152.42.254.211"
USER = "root"
PASSWORD = "ngoc2806Anh"

REMOTE = """
set -e
cd /root/sfms-gateway
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway
sleep 6
curl -sS -o /dev/null -w 'gw sentiment (no auth): %{http_code}\\n' \
  -H 'ngrok-skip-browser-warning: true' \
  http://127.0.0.1:5000/api/sentiment/v1/ticker/FPT
curl -sS -o /dev/null -w 'gw news: %{http_code}\\n' \
  http://127.0.0.1:5000/api/news/v1/articles?limit=1
"""


def main() -> None:
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASSWORD, timeout=90)
    client.exec_command("mkdir -p /root/sfms-gateway/gateway")[1].read()
    sftp = client.open_sftp()
    sftp.put(
        str(REPO / "gateway" / "appsettings.json"),
        "/root/sfms-gateway/gateway/appsettings.json",
    )
    sftp.close()
    print("Uploaded gateway/appsettings.json")
    _, stdout, stderr = client.exec_command(REMOTE, timeout=120)
    print(stdout.read().decode())
    err = stderr.read().decode()
    if err.strip():
        print("STDERR:", err)
    client.close()


if __name__ == "__main__":
    main()
