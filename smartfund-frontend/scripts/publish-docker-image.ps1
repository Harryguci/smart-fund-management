# Build frontend image locally (.env.prod -> NEXT_PUBLIC_* at build time) and push to registry.
# Usage: .\scripts\publish-docker-image.ps1 [-Tag frontend] [-NoPush]

param(
    [string]$Image = "chuhuy/sfms:frontend",
    [switch]$NoPush
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot

if (-not (Test-Path "$Root\.env.prod")) {
    Write-Error "Missing $Root\.env.prod — copy .env.prod.example to .env.prod and edit it first."
}

Push-Location $Root
try {
    Write-Host "Building $Image (NEXT_PUBLIC_* from .env.prod)..." -ForegroundColor Cyan
    docker build -t $Image -f Dockerfile .

    if (-not $NoPush) {
        Write-Host "Pushing $Image..." -ForegroundColor Cyan
        docker push $Image
    }

    Write-Host "Done. On VPS: docker compose -f docker-compose.frontend.yml pull && docker compose -f docker-compose.frontend.yml up -d" -ForegroundColor Green
}
finally {
    Pop-Location
}
