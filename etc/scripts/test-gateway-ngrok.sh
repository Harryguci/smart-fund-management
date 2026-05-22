#!/usr/bin/env bash
set -eu
export SSHPASS="${GATEWAY_PASS:-ngoc2806Anh}"
sshpass -e ssh -o StrictHostKeyChecking=no root@152.42.254.211 <<'EOF'
curl -sS -w "\nHTTP %{http_code}\n" -H "ngrok-skip-browser-warning: true" \
  http://127.0.0.1:5000/api/sentiment/v1/public/health | tail -5
EOF
