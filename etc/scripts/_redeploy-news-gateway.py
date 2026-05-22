#!/usr/bin/env python3
"""Pull and recreate news-crawler on gateway VPS."""

import paramiko

HOST, USER, PASS = "152.42.254.211", "root", "ngoc2806Anh"

SCRIPT = r"""
set -e
docker pull chuhuy/sfms:news-crawler-service
for name in sfms-news-crawler-service news-crawler-service; do
  if docker ps -a --format '{{.Names}}' | grep -qx "$name"; then
    img=$(docker inspect -f '{{.Config.Image}}' "$name" 2>/dev/null || echo unknown)
    echo "Recreating $name (was $img)"
    docker stop "$name" || true
    docker rm "$name" || true
  fi
done
for dir in /root/sfms-gateway /root/sfms-news /root/news-crawler /root/NewsCrawlerService; do
  if [ -d "$dir" ]; then
    cd "$dir"
    for f in docker-compose.yml docker-compose.shared.yml docker-compose.gateway.yml; do
      [ -f "$f" ] || continue
      echo "Trying compose in $dir ($f)"
      docker compose -f "$f" pull 2>/dev/null | tail -3 || true
      docker compose -f "$f" up -d --force-recreate 2>/dev/null | tail -5 || true
    done
  fi
done
docker ps --format '{{.Names}} {{.Status}} {{.Image}}' | grep -i news || true
sleep 4
curl -sS -o /dev/null -w 'changes no cursor: %{http_code}\n' 'http://127.0.0.1:8007/api/v1/articles/changes?limit=2' || true
curl -sS -o /dev/null -w 'changes with cursor: %{http_code}\n' 'http://127.0.0.1:8007/api/v1/articles/changes?limit=2&after_crawled_at=2026-05-16T10%3A41%3A00.505271Z' || true
"""


def main() -> None:
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect(HOST, username=USER, password=PASS, timeout=90)
    _, stdout, stderr = client.exec_command(SCRIPT, timeout=300)
    print(stdout.read().decode())
    err = stderr.read().decode()
    if err.strip():
        print("STDERR:", err)
    client.close()


if __name__ == "__main__":
    main()
