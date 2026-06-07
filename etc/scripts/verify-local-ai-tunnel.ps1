<#
.SYNOPSIS
  Verify ngrok tunnel and gateway sentiment routing.

.EXAMPLE
  .\etc\scripts\verify-local-ai-tunnel.ps1
  .\etc\scripts\verify-local-ai-tunnel.ps1 -GatewayUrl http://smartfund.ddns.net:5000
#>
[CmdletBinding()]
param(
    [string]$GatewayUrl = "http://smartfund.ddns.net:5000",
    [string]$NgrokApi = "http://127.0.0.1:4040/api/tunnels"
)

$ErrorActionPreference = "Continue"

function Test-Url {
    param(
        [string]$Label,
        [string]$Url,
        [string]$Method = "GET"
    )
    try {
        $r = Invoke-WebRequest -Uri $Url -Method $Method -UseBasicParsing -TimeoutSec 20
        Write-Host "[OK] $Label -> $($r.StatusCode)" -ForegroundColor Green
        return $true
    }
    catch {
        $code = $_.Exception.Response.StatusCode.value__
        Write-Host "[FAIL] $Label -> HTTP $code ($Url)" -ForegroundColor Red
        return $false
    }
}

Write-Host "=== Local containers ===" -ForegroundColor Cyan
docker ps --format "table {{.Names}}\t{{.Status}}" 2>$null | Select-String -Pattern "sentiment|sub-gateway|ngrok|nginx|etl"

Write-Host "`n=== Native eKYC process ===" -ForegroundColor Cyan
try {
    $ekycProc = Get-CimInstance Win32_Process -Filter "Name = 'dotnet.exe'" 2>$null |
        Where-Object { $_.CommandLine -like "*EkycService.HttpApi.Host.csproj*" }
    if ($ekycProc) {
        Write-Host "Native eKYC is running." -ForegroundColor Green
        $ekycProc | Select-Object ProcessId, CommandLine | Format-Table -AutoSize
    }
    else {
        Write-Host "Native eKYC is not running. Start it with .\etc\scripts\start-local-ekyc-native.ps1" -ForegroundColor Yellow
    }
}
catch {
    Write-Host "Could not inspect native eKYC process list in this shell." -ForegroundColor Yellow
}

Write-Host "`n=== Ngrok tunnel ===" -ForegroundColor Cyan
try {
    $tunnels = Invoke-RestMethod -Uri $NgrokApi -TimeoutSec 5
    $https = $tunnels.tunnels | Where-Object { $_.public_url -like "https://*" } | Select-Object -First 1
    if ($https) {
        Write-Host "Tunnel URL: $($https.public_url)" -ForegroundColor Green
        Write-Host "Set on gateway VPS .env: LOCAL_AI_TUNNEL_URL=$($https.public_url)"
        Test-Url "Tunnel /health" "$($https.public_url)/health"
        Test-Url "Tunnel eKYC session" "$($https.public_url)/api/ekyc/registration/session" "POST"
        Test-Url "Tunnel sentiment public" "$($https.public_url)/api/sentiment/v1/public/ticker/FPT?lookback_hours=24&limit=5"
        Test-Url "Tunnel predictive analysis" "$($https.public_url)/api/predictive/api/v1/analysis/FPT"
    }
    else {
        Write-Host "No HTTPS tunnel. Run:" -ForegroundColor Yellow
        Write-Host "  docker compose --env-file .env.local-ai-tunnel -f docker-compose.local-ai-tunnel.yml --profile tunnel up -d"
    }
}
catch {
    Write-Host "Ngrok API not reachable at $NgrokApi (tunnel not running?)" -ForegroundColor Yellow
}

Write-Host "`n=== Direct local sentiment (:8000) ===" -ForegroundColor Cyan
Test-Url "Local sentiment" "http://localhost:8000/api/v1/sentiment/public/ticker/FPT?lookback_hours=24&limit=5"

Write-Host "`n=== Direct native eKYC (:5130) ===" -ForegroundColor Cyan
Test-Url "Local eKYC health" "http://localhost:5130/health-status"

Write-Host "`n=== Gateway ($GatewayUrl) ===" -ForegroundColor Cyan
$gwOk = Test-Url "Gateway news" "$GatewayUrl/api/news/v1/articles?ticker=FPT&limit=3"
$sentOk = Test-Url "Gateway sentiment public" "$GatewayUrl/api/sentiment/v1/public/ticker/FPT?lookback_hours=24&limit=5"
$ekycOk = Test-Url "Gateway eKYC session" "$GatewayUrl/api/ekyc/registration/session" "POST"
if (-not $sentOk) {
    Write-Host "`n404 on gateway sentiment usually means:" -ForegroundColor Yellow
    Write-Host "  1) LOCAL_AI_TUNNEL_URL on VPS is stale — update from ngrok :4040 and recreate api-gateway"
    Write-Host "  2) Local tunnel stack not running (sub-gateway + nginx + ngrok)"
    Write-Host "  3) sfms-sentiment-api not on sfms-network"
}

if (-not $ekycOk) {
    Write-Host "`neKYC failures usually mean:" -ForegroundColor Yellow
    Write-Host "  1) Native EkycService is not running on localhost:5130"
    Write-Host "  2) EKYC_UPSTREAM in .env.local-ai-tunnel is wrong"
    Write-Host "  3) LOCAL_AI_TUNNEL_URL on VPS is stale — recreate api-gateway after updating it"
}

if (-not $gwOk) { exit 1 }
if (-not $sentOk) { exit 2 }
if (-not $ekycOk) { exit 3 }
exit 0
