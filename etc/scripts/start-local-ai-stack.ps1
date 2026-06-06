<#
.SYNOPSIS
  Start local AI + ETL Docker stacks on sfms-network (infra on IM VPS).
  EkycService is started separately as a native Windows process because Luxand is Windows-only.

.EXAMPLE
  .\etc\scripts\start-local-ai-stack.ps1
  .\etc\scripts\start-local-ekyc-native.ps1
  copy env.local-ai-tunnel.example .env.local-ai-tunnel
  docker compose --env-file .env.local-ai-tunnel -f docker-compose.local-ai-tunnel.yml --profile tunnel up -d --build
#>
[CmdletBinding()]
param(
    [switch]$Build
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
$infraExample = Join-Path $repoRoot "env.local-ai-services.example"
$aiRoot = Join-Path $repoRoot "modules/AIIntelligence"

function Ensure-Network {
    docker network inspect sfms-network 2>$null | Out-Null
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Creating docker network sfms-network..."
        docker network create sfms-network | Out-Null
    }
}

function Copy-EnvIfMissing {
    param([string]$ServiceDir)
    $dest = Join-Path $ServiceDir ".env"
    if (-not (Test-Path $dest) -and (Test-Path $infraExample)) {
        Copy-Item $infraExample $dest
        Write-Host "Created $dest from env.local-ai-services.example"
    }
}

function Invoke-ComposeUp {
    param([string]$Dir, [string]$File = "docker-compose.yml")
    Push-Location $Dir
    try {
        Copy-EnvIfMissing -ServiceDir $Dir
        $args = @("compose", "-f", $File, "up", "-d")
        if ($Build) { $args += "--build" }
        Write-Host ">> docker $($args -join ' ')  ($Dir)"
        & docker @args
        if ($LASTEXITCODE -ne 0) { throw "docker compose failed in $Dir" }
    }
    finally {
        Pop-Location
    }
}

Ensure-Network

$stacks = @(
    @{ Dir = Join-Path $aiRoot "services/SentimentAnalysisService" },
    @{ Dir = Join-Path $aiRoot "services/PredictiveAnalyticsService" },
    @{ Dir = Join-Path $aiRoot "services/PriceForecastingService" },
    @{ Dir = Join-Path $aiRoot "services/FinancialRAGService" },
    @{ Dir = Join-Path $aiRoot "services/ETLPipelineService"; File = "docker-compose.local.yml" }
)

foreach ($s in $stacks) {
    Invoke-ComposeUp -Dir $s.Dir -File ($s.File ?? "docker-compose.yml")
}

Write-Host ""
Write-Host "Local AI stacks started. Next:" -ForegroundColor Green
Write-Host "  1. .\etc\scripts\start-local-ekyc-native.ps1"
Write-Host "  2. copy env.local-ai-tunnel.example .env.local-ai-tunnel  (set NGROK_AUTHTOKEN)"
Write-Host "  3. docker compose --env-file .env.local-ai-tunnel -f docker-compose.local-ai-tunnel.yml --profile tunnel up -d --build"
Write-Host "  4. http://127.0.0.1:4040/api/tunnels  -> set LOCAL_AI_TUNNEL_URL on VPS gateway .env"
Write-Host "  5. docker compose -f docker-compose.gateway.yml up -d --force-recreate api-gateway  (on VPS)"
