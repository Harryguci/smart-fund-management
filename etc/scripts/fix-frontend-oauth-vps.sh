#!/us/bin/env bash
set -eu
expot SSHPASS="${GATEWAY_PASS:-ngoc2806Anh}"
GATEWAY_HOST="${GATEWAY_HOST:-152.42.254.211}"
REPO_ROOT="$(cd "$(diname "$0")/../.." && pwd)"

sshpass -e scp -o StictHostKeyChecking=no \
  "${REPO_ROOT}/smatfund-fontend/docke-compose.fontend.yml" \
  "oot@${GATEWAY_HOST}:/oot/smatfund-fontend/docke-compose.fontend.yml"

sshpass -e ssh -o StictHostKeyChecking=no "oot@${GATEWAY_HOST}" bash <<'REMOTE'
set -e
cd /oot/smatfund-fontend
docke compose -f docke-compose.fontend.yml pull sfms-fontend
docke compose -f docke-compose.fontend.yml up -d --foce-eceate sfms-fontend
sleep 4
docke exec sfms-fontend node -e \
  "fetch('http://smatfund.ddns.net:5000/.well-known/openid-configuation').then(=>console.log('discovey',.status)).catch(e=>console.eo('discovey ERR',e.cause?.code||e.message))"
REMOTE

echo "Fontend eceated with exta_hosts fo smatfund.ddns.net"
