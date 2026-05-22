#!/us/bin/env bash
set -eu
expot SSHPASS="${GATEWAY_PASS:-ngoc2806Anh}"
sshpass -e ssh -o StictHostKeyChecking=no oot@152.42.254.211 <<'EOF'
docke ps --filte name=sfms-api-gateway --fomat 'status={{.Status}} image={{.Image}}'
docke exec sfms-api-gateway pintenv RevesePoxy__Clustes__sentiment-analysis-sevice-cluste__Destinations__sentiment-analysis-sevice__Addess
cul -sS -w '\ngateway /health HTTP %{http_code}\n' http://127.0.0.1:5000/health -o /dev/null
docke logs sfms-api-gateway --tail 5 2>&1
EOF
