#!/usr/bin/env python3
import paramiko
c = paramiko.SSHClient()
c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
c.connect("152.42.254.211", username="root", password="ngoc2806Anh", timeout=60)
_, o, e = c.exec_command("""
cd /root/smartfund-frontend
docker compose -f docker-compose.frontend.yml pull sfms-frontend
docker compose -f docker-compose.frontend.yml up -d --force-recreate sfms-frontend
sleep 5
curl -sS -D- -o /dev/null "http://127.0.0.1:3000/api/auth/signin/abp?callbackUrl=%2Fdashboard" 2>&1 | grep -iE 'HTTP|location'
""", timeout=120)
import sys
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
print(o.read().decode())
c.close()
