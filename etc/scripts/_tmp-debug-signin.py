#!/usr/bin/env python3
import paramiko
c = paramiko.SSHClient()
c.set_missing_host_key_policy(paramiko.AutoAddPolicy())
c.connect("152.42.254.211", username="root", password="ngoc2806Anh", timeout=60)
_, o, _ = c.exec_command(r"""
docker exec sfms-frontend node -e "
const { Issuer } = require('openid-client');
const issuer = new Issuer({
  issuer: 'http://smartfund.ddns.net:5000',
  authorization_endpoint: 'http://smartfund.ddns.net:5000/connect/authorize',
  token_endpoint: 'http://sfms-api-gateway:8080/connect/token',
  userinfo_endpoint: 'http://sfms-api-gateway:8080/connect/userinfo',
});
const client = new issuer.Client({
  client_id: 'InvestorPortal_App',
  client_secret: '1q2w3e*',
  redirect_uris: ['http://smartfund.ddns.net:3000/api/auth/callback/abp'],
  token_endpoint_auth_method: 'client_secret_post',
});
const url = client.authorizationUrl({ scope: 'openid', response_type: 'code' });
console.log('OK', url.slice(0,120));
" 2>&1
curl -sS "http://127.0.0.1:3000/api/auth/signin/abp?callbackUrl=%2Fdashboard" >/dev/null
sleep 1
docker logs sfms-frontend --tail 20 2>&1
""", timeout=60)
import sys
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
print(o.read().decode())
c.close()
