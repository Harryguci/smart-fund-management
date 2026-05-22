#!/usr/bin/env python3
import paramiko
c = paramiko.SSHClient()
c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
c.connect("152.42.254.211", username="root", password="ngoc2806Anh", timeout=60)
_, o, _ = c.exec_command(r"""
cd /root/smartfund-frontend
grep NEXTAUTH_DEBUG .env.prod || echo NEXTAUTH_DEBUG=true >> .env.prod
sed -i 's/NEXTAUTH_DEBUG=.*/NEXTAUTH_DEBUG=true/' .env.prod
docker compose -f docker-compose.frontend.yml up -d --force-recreate sfms-frontend
sleep 4
curl -sS "http://127.0.0.1:3000/api/auth/signin/abp?callbackUrl=%2Fdashboard" -o /dev/null
sleep 1
docker logs sfms-frontend --tail 30 2>&1
""", timeout=90)
import sys
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
print(o.read().decode())
c.close()
