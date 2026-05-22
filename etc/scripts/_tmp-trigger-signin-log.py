#!/usr/bin/env python3
import paramiko
c = paramiko.SSHClient()
c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
c.connect("152.42.254.211", username="root", password="ngoc2806Anh", timeout=60)
_, o, _ = c.exec_command(
    'curl -sS -o /dev/null "http://127.0.0.1:3000/api/auth/signin/abp?callbackUrl=%2Fdashboard"; docker logs sfms-frontend --tail 15 2>&1',
    timeout=30,
)
import sys
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
print(o.read().decode())
c.close()
