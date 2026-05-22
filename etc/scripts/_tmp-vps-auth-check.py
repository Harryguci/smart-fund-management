#!/usr/bin/env python3
import paramiko
c = paramiko.SSHClient()
c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
c.connect("152.42.254.211", username="root", password="ngoc2806Anh", timeout=60)
script = r"""
docker logs sfms-frontend --tail 50 2>&1
echo "---"
curl -sS -D- -o /dev/null "http://127.0.0.1:3000/api/auth/signin/abp?callbackUrl=%2Fdashboard" 2>&1 | head -15
echo "---"
curl -sS "http://127.0.0.1:5000/.well-known/openid-configuration" -H "X-Forwarded-Host: smartfund.ddns.net:5000" -H "X-Forwarded-Proto: http" | python3 -c "import sys,json;d=json.load(sys.stdin);print('authorize:',d.get('authorization_endpoint'))"
"""
_, o, _ = c.exec_command(script, timeout=60)
import sys
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
print(o.read().decode())
c.close()
