#!/usr/bin/env python3
"""Diagnose ETL pipeline service crashes on IM VPS 157.245.48.34."""

import sys

import paramiko

HOST = "157.245.48.34"
USER = "root"
PASSWORD = "ngoc2806Anh"
IM_DIR = "/root/sfms-im"

REMOTE = r"""
set -uo pipefail
cd __IM_DIR__ 2>/dev/null || cd /root/sfms-im 2>/dev/null || true
COMPOSE='docker compose -f docker-compose.yml -f docker-compose.vps.yml --profile apps'

echo "=== ETL container status ==="
docker ps -a --filter name=etl --format 'table {{.Names}}\t{{.Status}}\t{{.ExitCode}}\t{{.Ports}}'

echo ""
echo "=== Restart count / OOM ==="
docker inspect sfms-etl-pipeline-service --format 'RestartCount={{.RestartCount}} OOMKilled={{.State.OOMKilled}} Status={{.State.Status}} ExitCode={{.State.ExitCode}} Error={{.State.Error}}' 2>/dev/null || echo "container missing"

echo ""
echo "=== Host memory / disk ==="
free -h | head -3
df -h / /var/lib/docker 2>/dev/null | head -5

echo ""
echo "=== dmesg OOM (last 15) ==="
dmesg -T 2>/dev/null | grep -iE 'oom|killed process|out of memory' | tail -15 || journalctl -k --no-pager 2>/dev/null | grep -i oom | tail -10 || true

echo ""
echo "=== ETL logs (last 120 lines) ==="
docker logs sfms-etl-pipeline-service --tail 120 2>&1 | tail -120

echo ""
echo "=== Postgres / deps for ETL ==="
docker ps --format '{{.Names}} {{.Status}}' | grep -iE 'postgres|redis|rabbit|fund-balance|market-data|news' || true

echo ""
echo "=== Health if up ==="
curl -sf -m 8 http://127.0.0.1:5202/health && echo " health OK" || echo " health FAIL"

echo ""
echo "=== Try start ETL ==="
$COMPOSE up -d --no-build etl-pipeline-service 2>&1 | tail -8
sleep 5
docker ps -a --filter name=sfms-etl-pipeline --format '{{.Names}} {{.Status}}'

echo ""
echo "=== Logs after start (tail 40) ==="
docker logs sfms-etl-pipeline-service --tail 40 2>&1 | tail -40
"""


def main() -> None:
    script = REMOTE.replace("__IM_DIR__", IM_DIR)
    c = paramiko.SSHClient()
    c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    c.connect(HOST, username=USER, password=PASSWORD, timeout=60, banner_timeout=60)
    _, stdout, stderr = c.exec_command(script, timeout=300)
    out = stdout.read().decode("utf-8", errors="replace")
    err = stderr.read().decode("utf-8", errors="replace")
    sys.stdout.buffer.write(out.encode("utf-8", errors="replace"))
    if err.strip():
        sys.stdout.buffer.write(b"\nSTDERR:\n")
        sys.stdout.buffer.write(err.encode("utf-8", errors="replace"))
    c.close()


if __name__ == "__main__":
    main()
