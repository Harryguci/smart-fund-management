#!/usr/bin/env python3
import paramiko

c = paramiko.SSHClient()
c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
c.connect("152.42.254.211", username="root", password="ngoc2806Anh", timeout=60)
_, o, _ = c.exec_command(
    "curl -sS -m 15 -o /dev/null -w '%{http_code}' "
    "'http://127.0.0.1:5000/api/news/v1/articles?limit=1&offset=0'",
    timeout=30,
)
code = o.read().decode("ascii", errors="replace").strip()
print(f"gateway /api/news/v1/articles -> HTTP {code}")
c.close()
