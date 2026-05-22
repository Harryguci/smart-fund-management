#!/usr/bin/env python3
import time
import paramiko

client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect("152.42.254.211", username="root", password="ngoc2806Anh", timeout=90)
time.sleep(10)
_, stdout, _ = client.exec_command(
    "curl -sS -o /dev/null -w 'frontend: %{http_code}\\n' http://127.0.0.1:3000/; "
    "docker inspect sfms-frontend --format 'image={{.Image}} status={{.State.Status}}'"
)
print(stdout.read().decode())
client.close()
