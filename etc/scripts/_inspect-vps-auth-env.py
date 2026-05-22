#!/usr/bin/env python3
"""Inspect auth-related env on gateway VPS."""

import paramiko

HOST = "152.42.254.211"
USER = "root"
PASSWORD = "ngoc2806Anh"

CMD = r"""
echo '=== /app/smartfund/frontend/.env.prod ==='
grep -E 'AUTH|NEXT_PUBLIC|NEXTAUTH|INTERNAL' /app/smartfund/frontend/.env.prod 2>/dev/null || echo missing

echo ''
echo '=== /root/sfms-gateway/.env ==='
grep -E 'GATEWAY|FRONTEND|LOCAL_AI|IM_VPS' /root/sfms-gateway/.env 2>/dev/null || echo missing

echo ''
echo '=== gateway openid (localhost:5000) issuer ==='
curl -sS http://127.0.0.1:5000/.well-known/openid-configuration | grep -E 'issuer|authorization_endpoint' || true

echo ''
echo '=== frontend container env (auth) ==='
docker exec sfms-frontend printenv 2>/dev/null | grep -E 'AUTH|NEXT_PUBLIC|NEXTAUTH|INTERNAL' | sort || true
"""

client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect(HOST, username=USER, password=PASSWORD, timeout=90)
_, stdout, stderr = client.exec_command(CMD, timeout=120)
print(stdout.read().decode(errors="replace"))
err = stderr.read().decode(errors="replace")
if err.strip():
    print("STDERR:", err)
client.close()
