#!/usr/bin/env bash
set -eu

GATEWAY_HOST="${GATEWAY_HOST:-152.42.254.211}"
GATEWAY_USER="${GATEWAY_USER:-root}"
GATEWAY_PASS="${GATEWAY_PASS:-ngoc2806Anh}"
REPO_ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
NGROK_URL="${LOCAL_AI_TUNNEL_URL:-https://delectably-primaeval-maxwell.ngrok-free.dev}"

export SSHPASS="$GATEWAY_PASS"
SSH=(sshpass -e ssh -o StrictHostKeyChecking=no "${GATEWAY_USER}@${GATEWAY_HOST}")
SCP=(sshpass -e scp -o StrictHostKeyChecking=no)

"${SCP[@]}" "${REPO_ROOT}/docker-compose.gateway.yml" "${GATEWAY_USER}@${GATEWAY_HOST}:/root/sfms-gateway/docker-compose.gateway.yml"
"${SCP[@]}" "${REPO_ROOT}/env.gateway.example" "${GATEWAY_USER}@${GATEWAY_HOST}:/root/sfms-gateway/env.gateway.example"

"${SSH[@]}" bash -s <<REMOTE
set -e
cd /root/sfms-gateway
touch .env
if grep -q '^LOCAL_AI_TUNNEL_URL=' .env 2>/dev/null; then
  sed -i "s|^LOCAL_AI_TUNNEL_URL=.*|LOCAL_AI_TUNNEL_URL=${NGROK_URL}|" .env
else
  echo "LOCAL_AI_TUNNEL_URL=${NGROK_URL}" >> .env
fi
grep LOCAL_AI_TUNNEL_URL .env
docker compose -f docker-compose.gateway.yml pull api-gateway
docker compose -f docker-compose.gateway.yml up -d --no-build --force-recreate api-gateway
sleep 3
docker inspect sfms-api-gateway --format '{{index .Config.Labels "com.docker.compose.service"}}' 2>/dev/null || true
docker exec sfms-api-gateway printenv ReverseProxy__Clusters__sentiment-analysis-service-cluster__Destinations__sentiment-analysis-service__Address 2>/dev/null || true
REMOTE

echo "Done. Gateway recreated on ${GATEWAY_HOST}"
