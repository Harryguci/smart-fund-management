<#
.SYNOPSIS
  Copy Investor Management deploy files to VPS (no git clone, no source code).

.DESCRIPTION
  Uploads only docker-compose manifests, RabbitMQ config, SQL helpers, and deploy script.
  Application images are pulled from Docker Hub on the VPS.

.EXAMPLE
  .\etc\scripts\sync-im-deploy-to-vps.ps1 -RemoteHost 157.245.48.34
#>
[CmdletBinding()]
param(
    [string]$RemoteUser = "root",
    [string]$RemoteHost = "157.245.48.34",
    [string]$RemoteDeployDir = "/root/sfms-im",
    [switch]$CopyEnvIfMissing
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
$imRoot = Join-Path $repoRoot "modules/InvestorManagement"

# env.vps.example (no leading dot) is uploaded; copied from .env.vps.example so scp * includes it.
$requiredFiles = @(
    @{ Source = "docker-compose.yml"; Dest = "docker-compose.yml" },
    @{ Source = "docker-compose.vps.yml"; Dest = "docker-compose.vps.yml" },
    @{ Source = "docker-compose.restore.yml"; Dest = "docker-compose.restore.yml" },
    @{ Source = ".env.vps.example"; Dest = "env.vps.example" },
    @{ Source = "infrastructure/config/rabbitmq.conf"; Dest = "infrastructure/config/rabbitmq.conf" },
    @{ Source = "infrastructure/scripts/fix-investor-portal-redirect-uris-vps.sql"; Dest = "infrastructure/scripts/fix-investor-portal-redirect-uris-vps.sql" }
)

$stagingRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("sfms-im-deploy-" + [Guid]::NewGuid().ToString("N"))
$stagingIm = Join-Path $stagingRoot "sfms-im"

function Invoke-RemoteSh {
    param([Parameter(Mandatory = $true)][string]$Command)
    & ssh "${RemoteUser}@${RemoteHost}" $Command
    if ($LASTEXITCODE -ne 0) {
        throw "ssh failed ($LASTEXITCODE): $Command"
    }
}

function Copy-FileWithLf {
    param([string]$SourcePath, [string]$DestPath)
    $bytes = [System.IO.File]::ReadAllBytes($SourcePath)
    $text = [System.Text.Encoding]::UTF8.GetString($bytes)
    $text = $text -replace "`r`n", "`n" -replace "`r", "`n"
    $utf8NoBom = New-Object System.Text.UTF8Encoding $false
    [System.IO.File]::WriteAllText($DestPath, $text, $utf8NoBom)
}

try {
    New-Item -ItemType Directory -Force -Path $stagingIm | Out-Null
    New-Item -ItemType Directory -Force -Path (Join-Path $stagingIm "infrastructure/config") | Out-Null
    New-Item -ItemType Directory -Force -Path (Join-Path $stagingIm "infrastructure/scripts") | Out-Null
    New-Item -ItemType Directory -Force -Path (Join-Path $stagingIm "scripts") | Out-Null

    foreach ($entry in $requiredFiles) {
        $src = Join-Path $imRoot $entry.Source
        if (-not (Test-Path $src)) {
            throw "Missing required file: $src"
        }
        $dest = Join-Path $stagingIm $entry.Dest
        $destDir = Split-Path $dest -Parent
        if (-not (Test-Path $destDir)) {
            New-Item -ItemType Directory -Force -Path $destDir | Out-Null
        }
        Copy-Item -Path $src -Destination $dest -Force
    }

    $deploySh = Join-Path $repoRoot "etc/scripts/deploy-im-vps.sh"
    Copy-FileWithLf -SourcePath $deploySh -DestPath (Join-Path $stagingIm "scripts/deploy-im-vps.sh")

    @(
        "# SFMS IM deploy bundle — $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')",
        "# Remote: ${RemoteUser}@${RemoteHost}:${RemoteDeployDir}",
        ""
    ) + ($requiredFiles | ForEach-Object { $_.Dest }) + @("scripts/deploy-im-vps.sh") |
        Set-Content -Path (Join-Path $stagingIm "DEPLOY_MANIFEST.txt") -Encoding utf8

    Write-Host "Staging bundle at $stagingIm" -ForegroundColor Cyan
    Get-ChildItem -Path $stagingIm -Recurse -File -Force | ForEach-Object {
        $rel = $_.FullName.Substring($stagingIm.Length + 1)
        Write-Host "  $rel"
    }

    Write-Host "Creating remote directory ${RemoteDeployDir} ..." -ForegroundColor Cyan
    Invoke-RemoteSh "mkdir -p '$RemoteDeployDir'"

    Write-Host "Uploading deploy bundle (scp) ..." -ForegroundColor Cyan
    Push-Location $stagingIm
    try {
        # Include dotfiles: use -Force; also ship env.vps.example without a leading dot.
        $items = Get-ChildItem -Force | Where-Object { $_.Name -ne "." -and $_.Name -ne ".." }
        foreach ($item in $items) {
            & scp -r $item.FullName "${RemoteUser}@${RemoteHost}:${RemoteDeployDir}/"
            if ($LASTEXITCODE -ne 0) {
                throw "scp failed for $($item.Name) with exit code $LASTEXITCODE"
            }
        }
    }
    finally {
        Pop-Location
    }

    Invoke-RemoteSh "sed -i 's/\r$//' '${RemoteDeployDir}/scripts/deploy-im-vps.sh' 2>/dev/null || sed -i '' 's/\r$//' '${RemoteDeployDir}/scripts/deploy-im-vps.sh' 2>/dev/null || true"
    Invoke-RemoteSh "chmod +x '${RemoteDeployDir}/scripts/deploy-im-vps.sh'"

    if ($CopyEnvIfMissing) {
        Invoke-RemoteSh "test -f '${RemoteDeployDir}/.env' || cp '${RemoteDeployDir}/env.vps.example' '${RemoteDeployDir}/.env'"
        Invoke-RemoteSh "test -f '${RemoteDeployDir}/.env.vps.example' || cp '${RemoteDeployDir}/env.vps.example' '${RemoteDeployDir}/.env.vps.example'"
    }

    Write-Host "Verifying remote files ..." -ForegroundColor Cyan
    Invoke-RemoteSh "ls -la '${RemoteDeployDir}' && ls -la '${RemoteDeployDir}/scripts'"

    Write-Host ""
    Write-Host "Done. On VPS:" -ForegroundColor Green
    Write-Host "  cd $RemoteDeployDir"
    Write-Host "  test -f .env || cp env.vps.example .env"
    Write-Host "  ./scripts/deploy-im-vps.sh /root/backups/sfms_pg_dumpall_*.sql"
}
finally {
    if (Test-Path $stagingRoot) {
        Remove-Item -Path $stagingRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
}
