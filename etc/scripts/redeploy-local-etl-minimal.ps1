<#
.SYNOPSIS
  Local deploy: ETL + Sentiment + ngrok tunnel only (stops other AI containers to save RAM).

.EXAMPLE
  .\etc\scripts\redeploy-local-etl-minimal.ps1 -Build
#>
[CmdletBinding()]
param([switch]$Build, [switch]$StartTunnel)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
$aiRoot = Join-Path $repoRoot "modules/AIIntelligence"
$infraExample = Join-Path $repoRoot "env.local-ai-services.example"

$stopContainers = @(
    "sfms-financial-rag-service",
    "sfms-rag-worker",
    "sfms-embedding-api",
    "sfms-price-forecasting-service",
    "sfms-predictive-analytics-service",
    "sfms-ekyc-service"
)

Write-Host "=== Stopping memory-heavy AI containers ===" -ForegroundColor Cyan
foreach ($name in $stopContainers) {
    cmd /c "docker stop $name 2>nul"
    cmd /c "docker rm $name 2>nul"
}

docker network inspect sfms-network 2>$null | Out-Null
if ($LASTEXITCODE -ne 0) {
    docker network create sfms-network | Out-Null
}

function Ensure-Env($dir) {
    $dest = Join-Path $dir ".env"
    if (-not (Test-Path $dest) -and (Test-Path $infraExample)) {
        Copy-Item $infraExample $dest
        Write-Host "Created $dest"
    }
}

function Invoke-Compose {
    param([string[]]$BaseArgs)
    if ($Build) {
        & docker @BaseArgs --build
    } else {
        & docker @BaseArgs
    }
    if ($LASTEXITCODE -ne 0) { throw "docker failed: $($BaseArgs -join ' ')" }
}

Write-Host "=== ETL pipeline (local) ===" -ForegroundColor Cyan
$etlDir = Join-Path $aiRoot "services/ETLPipelineService"
Ensure-Env $etlDir
Push-Location $etlDir
Invoke-Compose @("compose", "-f", "docker-compose.local.yml", "up", "-d")
Pop-Location

Write-Host "=== Sentiment API (for admin + tunnel) ===" -ForegroundColor Cyan
$sentDir = Join-Path $aiRoot "services/SentimentAnalysisService"
Ensure-Env $sentDir
Push-Location $sentDir
Invoke-Compose @("compose", "up", "-d")
Pop-Location

if ($StartTunnel) {
    Write-Host "=== Sub-gateway + nginx + ngrok ===" -ForegroundColor Cyan
    $tunnelEnv = Join-Path $repoRoot ".env.local-ai-tunnel"
    if (-not (Test-Path $tunnelEnv)) {
        Copy-Item (Join-Path $repoRoot "env.local-ai-tunnel.example") $tunnelEnv
        Write-Host "Created .env.local-ai-tunnel - set NGROK_AUTHTOKEN before tunnel works."
    }
    Push-Location $repoRoot
    Invoke-Compose @(
        "compose", "--env-file", ".env.local-ai-tunnel",
        "-f", "docker-compose.local-ai-tunnel.yml",
        "--profile", "tunnel", "up", "-d"
    )
    Pop-Location
}

Write-Host ""
Write-Host "Running:" -ForegroundColor Green
docker ps --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}" | Select-String -Pattern "etl|sentiment|sub-gateway|nginx|ngrok"

Write-Host ""
Write-Host "Next: .\etc\scripts\redeploy-local-etl-minimal.ps1 -StartTunnel" -ForegroundColor Yellow
Write-Host 'Then set LOCAL_AI_TUNNEL_URL on gateway VPS from ngrok API (port 4040)' -ForegroundColor Yellow
