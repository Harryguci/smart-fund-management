#!/usr/bin/env python3
"""Deploy gateway appsettings + compose to VPS and recreate api-gateway."""

from pathlib import Path

import paramiko

HOST = "152.42.254.211"
USER = "root"
PASSWORD = "ngoc2806Anh"
REPO = Path(__file__).resolve().parents[2]

FILES = [
    (REPO / "gateway" / "appsettings.json", "/root/sfms-gateway/gateway/appsettings.json"),
    (REPO / "docker-compose.gateway.yml", "/root/sfms-gateway/docker-compose.gateway.yml"),
]

REMOTE = """
set -e
cd /root/sfms-gateway
mkdir -p gateway
test -f gateway/appsettings.json
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway
sleep 4
echo "RAG cluster:"
docker exec sfms-api-gateway printenv ReverseProxy__Clusters__financial-rag-service-cluster__Destinations__financial-rag-service__Address
echo "Tests:"
curl -sS -o /dev/null -w 'face-login route %{http_code}\n' -X POST -H 'Content-Type: application/json' -d '{"assertion":"invalid"}' http://127.0.0.1:5000/api/public/account/face-login
curl -sS -o /dev/null -w 'gateway rag public %{http_code}\n' -H 'ngrok-skip-browser-warning: true' http://127.0.0.1:5000/api/rag/v1/public/stats
curl -sS -o /dev/null -w 'gateway rag admin noauth %{http_code}\n' http://127.0.0.1:5000/api/rag/v1/funds/TEST/documents
"""


def main() -> None:
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASSWORD, timeout=60, banner_timeout=60)
    client.exec_command("mkdir -p /root/sfms-gateway/gateway")[1].read()
    sftp = client.open_sftp()
    for local, remote in FILES:
        sftp.put(str(local), remote)
    sftp.close()
    _, stdout, stderr = client.exec_command(REMOTE, timeout=120)
    print(stdout.read().decode(errors="replace"))
    err = stderr.read().decode(errors="replace")
    if err.strip():
        print("STDERR:", err)
    client.close()


if __name__ == "__main__":
    main()
