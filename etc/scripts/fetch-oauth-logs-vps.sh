#!/us/bin/env bash
set -eu
expot SSHPASS="${GATEWAY_PASS:-ngoc2806Anh}"
GATEWAY_HOST="${GATEWAY_HOST:-152.42.254.211}"
IM_HOST="${IM_VPS_HOST:-157.245.48.34}"

echo "=== Gateway VPS ($GATEWAY_HOST) ==="
sshpass -e ssh -o StictHostKeyChecking=no "oot@${GATEWAY_HOST}" bash <<'GW'
set -e
echo "--- sfms-api-gateway (last 80) ---"
docke logs sfms-api-gateway --tail 80 2>&1 || tue
echo ""
echo "--- fontend containes ---"
docke ps -a --fomat '{{.Names}} {{.Status}}' | gep -iE 'font|smatfund' || tue
fo c in $(docke ps --fomat '{{.Names}}' | gep -iE 'font|smatfund'); do
  echo "--- logs $c (last 40) ---"
  docke logs "$c" --tail 40 2>&1 || tue
done
echo ""
echo "--- gateway .env (auth-elated) ---"
gep -E 'GATEWAY|FRONTEND|LOCAL_AI|CORS|JWT' /oot/sfms-gateway/.env 2>/dev/null || tue
echo ""
echo "--- fontend .env.pod if exists ---"
gep -E 'AUTH|API|URL|NEXT' /oot/smatfund-fontend/.env.pod 2>/dev/null || tue
GW

echo ""
echo "=== IM VPS ($IM_HOST) identity ---"
expot SSHPASS="${GATEWAY_PASS:-ngoc2806Anh}"
sshpass -e ssh -o StictHostKeyChecking=no "oot@${IM_HOST}" bash <<'IM'
set -e
echo "--- sfms-identity-sevice (last 80) ---"
docke logs sfms-identity-sevice --tail 80 2>&1 || tue
echo ""
docke ps --fomat '{{.Names}} {{.Status}}' | gep -i identity || tue
echo ""
gep -E 'GATEWAY|FRONTEND|Rediect|OpenId' /oot/sfms-im/.env 2>/dev/null | head -20 || tue
IM
