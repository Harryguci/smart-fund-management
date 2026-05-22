#!/usr/bin/env bash
set -eu
export SSHPASS="${GATEWAY_PASS:-ngoc2806Anh}"
HOST="${GATEWAY_HOST:-152.42.254.211}"

sshpass -e ssh -o StrictHostKeyChecking=no "root@${HOST}" bash <<'REMOTE'
set -e
echo "=== Docker containers ==="
docker ps --format 'table {{.Names}}\t{{.Status}}\t{{.Ports}}' | head -25

echo ""
echo "=== Gateway env (JWT + tunnel) ==="
docker exec sfms-api-gateway printenv 2>/dev/null | grep -E 'Jwt__|LOCAL_AI|GATEWAY_PUBLIC|Cors__' | sort || echo "gateway container missing"

echo ""
echo "=== Frontend env (auth + api) ==="
docker exec sfms-frontend printenv 2>/dev/null | grep -E 'NEXT_PUBLIC_AUTH|NEXT_PUBLIC_API|INTERNAL_' | sort || echo "frontend container missing"

echo ""
echo "=== Gateway .env file ==="
cat /root/sfms-gateway/.env 2>/dev/null | grep -v -E 'PASSWORD|SECRET|TOKEN' || echo "no .env"

echo ""
echo "=== Frontend .env.prod ==="
cat /root/smartfund-frontend/.env.prod 2>/dev/null | grep -E 'AUTH|API' || cat /root/sfms-frontend/.env.prod 2>/dev/null | grep -E 'AUTH|API' || echo "no frontend env"

echo ""
echo "=== Health checks ==="
curl -sS -o /dev/null -w 'gateway /health -> %{http_code}\n' http://127.0.0.1:5000/health || true
TUNNEL=$(docker exec sfms-api-gateway printenv LOCAL_AI_TUNNEL_URL 2>/dev/null || true)
echo "LOCAL_AI_TUNNEL_URL=${TUNNEL:-unset}"
if [ -n "${TUNNEL:-}" ]; then
  curl -sS -o /dev/null -w 'tunnel /health -> %{http_code}\n' -H 'ngrok-skip-browser-warning: true' "${TUNNEL}/health" || true
  curl -sS -o /dev/null -w 'tunnel rag public stats -> %{http_code}\n' -H 'ngrok-skip-browser-warning: true' "${TUNNEL}/api/rag/v1/public/stats" || true
fi

echo ""
echo "=== OIDC issuer ==="
curl -sS http://127.0.0.1:5000/.well-known/openid-configuration | head -c 400
echo ""

echo ""
echo "=== Recent gateway logs (rag/auth) ==="
docker logs sfms-api-gateway --tail 30 2>&1 | grep -iE 'rag|401|auth|Bearer|invalid' || docker logs sfms-api-gateway --tail 15 2>&1
REMOTE
