<#
.SYNOPSIS
  Start EkycService as a native Windows process so Luxand can use the local OS runtime.

.EXAMPLE
  .\etc\scripts\start-local-ekyc-native.ps1
  .\etc\scripts\start-local-ekyc-native.ps1 -Build
#>
[CmdletBinding()]
param(
    [switch]$Build
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
$serviceRoot = Join-Path $repoRoot "modules/InvestorManagement/services/EkycService"
$projectPath = Join-Path $serviceRoot "src/EkycService.HttpApi.Host/EkycService.HttpApi.Host.csproj"
$dbMigratorProjectPath = Join-Path $serviceRoot "src/EkycService.DbMigrator/EkycService.DbMigrator.csproj"
$dbMigratorDllPath = Join-Path $serviceRoot "src/EkycService.DbMigrator/bin/Debug/net10.0/EkycService.DbMigrator.dll"
$hostRoot = Join-Path $serviceRoot "src/EkycService.HttpApi.Host"
$wwwrootLibs = Join-Path $hostRoot "wwwroot/libs"
$identityLibs = Join-Path $repoRoot "modules/InvestorManagement/services/IdentityService/src/IdentityService.HttpApi.Host/wwwroot/libs"
$investorProfileLibs = Join-Path $repoRoot "modules/InvestorManagement/services/InvestorProfileService/src/InvestorProfileService.Web/wwwroot/libs"
$logDir = Join-Path $serviceRoot ".run"
$serilogDir = Join-Path $logDir "logs"
$stdoutLog = Join-Path $logDir "ekyc-native.stdout.log"
$stderrLog = Join-Path $logDir "ekyc-native.stderr.log"

if (-not (Test-Path $projectPath)) {
    throw "EkycService project not found: $projectPath"
}

function Ensure-WebLibs {
    if (Test-Path $wwwrootLibs) {
        return
    }

    $abpCmd = Get-Command abp -ErrorAction SilentlyContinue
    if ($abpCmd) {
        Write-Host "Running 'abp install-libs' for EkycService..." -ForegroundColor Cyan
        Push-Location $serviceRoot
        try {
            & $abpCmd.Source install-libs
            if ($LASTEXITCODE -ne 0) {
                throw "'abp install-libs' exited with code $LASTEXITCODE."
            }
        }
        finally {
            Pop-Location
        }

        if (Test-Path $wwwrootLibs) {
            return
        }
    }

    $fallback = @($identityLibs, $investorProfileLibs) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $fallback) {
        throw "Missing EkycService wwwroot/libs and no fallback source was found. Install ABP CLI and run 'abp install-libs' in $serviceRoot."
    }

    Write-Host "ABP CLI not found. Copying shared UI libs from $fallback" -ForegroundColor Yellow
    New-Item -ItemType Directory -Force -Path $wwwrootLibs | Out-Null
    Copy-Item -Path (Join-Path $fallback '*') -Destination $wwwrootLibs -Recurse -Force
}

function Invoke-DbMigrator {
    Write-Host "Building EkycService DbMigrator..." -ForegroundColor Cyan
    Push-Location (Split-Path -Parent $dbMigratorProjectPath)
    try {
        dotnet build $dbMigratorProjectPath
        if ($LASTEXITCODE -ne 0) {
            throw "EkycService DbMigrator build failed with exit code $LASTEXITCODE."
        }
    }
    finally {
        Pop-Location
    }

    if (Test-Path $dbMigratorDllPath) {
        Write-Host "Running built EkycService DbMigrator DLL..." -ForegroundColor Cyan
        $dbMigratorOutputDir = Split-Path -Parent $dbMigratorDllPath
        Push-Location $dbMigratorOutputDir
        try {
            dotnet $dbMigratorDllPath
            if ($LASTEXITCODE -ne 0) {
                throw "Built EkycService DbMigrator DLL failed with exit code $LASTEXITCODE."
            }
        }
        finally {
            Pop-Location
        }
        return
    }

    if (-not (Test-Path $dbMigratorProjectPath)) {
        throw "EkycService DbMigrator project not found: $dbMigratorProjectPath"
    }

    Write-Host "Running EkycService DbMigrator project..." -ForegroundColor Cyan
    $dbMigratorProjectDir = Split-Path -Parent $dbMigratorProjectPath
    Push-Location $dbMigratorProjectDir
    try {
        dotnet build $dbMigratorProjectPath --no-restore
        if ($LASTEXITCODE -ne 0) {
            throw "EkycService DbMigrator build failed with exit code $LASTEXITCODE."
        }

        dotnet run --project $dbMigratorProjectPath --no-launch-profile --no-build --no-restore
        if ($LASTEXITCODE -ne 0) {
            throw "EkycService DbMigrator failed with exit code $LASTEXITCODE."
        }
    }
    finally {
        Pop-Location
    }
}

Ensure-WebLibs

New-Item -ItemType Directory -Force -Path $logDir, $serilogDir | Out-Null
$env:Logging__File__Directory = $serilogDir

if ($Build) {
    Write-Host "Building EkycService..." -ForegroundColor Cyan
    dotnet build $projectPath
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build failed."
    }
}

$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://0.0.0.0:5130"
$env:App__SelfUrl = "http://localhost:5130"
$env:ConnectionStrings__Default = "Host=157.245.48.34;Port=5432;Database=sfms_ekyc;User ID=sfms;Password=changeme_postgres;Search Path=public,ekyc"
$env:Redis__Configuration = "157.245.48.34:6379,password=changeme_redis"
$env:RabbitMQ__Connections__Default__HostName = "157.245.48.34"
$env:RabbitMQ__Connections__Default__Port = "5672"
$env:RabbitMQ__Connections__Default__UserName = "sfms"
$env:RabbitMQ__Connections__Default__Password = "changeme_rabbit"
$env:RabbitMQ__Connections__Default__VirtualHost = "sfms"
$env:RabbitMQ__EventBus__ClientName = "EkycService_DbMigrator"
$env:RabbitMQ__EventBus__ExchangeName = "SFMS.InvestorManagement"
$env:AuthServer__Authority = "http://smartfund.ddns.net:5000"
$env:AuthServer__RequireHttpsMetadata = "false"
$env:GeminiOcr__BaseUrl = "https://generativelanguage.googleapis.com"
$env:GeminiOcr__Model = "gemini-2.5-flash"
if ($env:GEMINI_API_KEY -and -not $env:GeminiOcr__ApiKey) {
    $env:GeminiOcr__ApiKey = $env:GEMINI_API_KEY
}
$env:Luxand__LicenseKey = "VgIzW0M9Z54PgKEbzKV/hRCarbCQGxzD2HtU0aroQT1YKHl6pUjmTYavQu3rceP0Ftx93BeKdeWN81A1rRO8tumrTjMGfRlzB/5OKxFbUVA5gq2DgAnmRmdEoDVGIDP42hkc793j9PtfUcICcO3uvcF/sKx8r1SZESZpeRdczHQ="

if (-not $env:GeminiOcr__ApiKey) {
    Write-Warning "GeminiOcr__ApiKey is not set. Set GEMINI_API_KEY or GeminiOcr__ApiKey before uploading ID documents."
}

if (-not $env:Luxand__LicenseKey) {
    Write-Host "Luxand__LicenseKey is not set in the current shell/user environment." -ForegroundColor Yellow
    Write-Host "Set it before starting if face verification should work." -ForegroundColor Yellow
}

Invoke-DbMigrator

$existing = @()
try {
    $existing = Get-CimInstance Win32_Process -Filter "Name = 'dotnet.exe'" |
        Where-Object { $_.CommandLine -like "*EkycService.HttpApi.Host.csproj*" }
}
catch {
    Write-Host "Could not inspect existing dotnet processes; continuing with startup check." -ForegroundColor Yellow
}

if ($existing) {
    Write-Host "Restarting existing EkycService process(es)..." -ForegroundColor Yellow
    $existing | Select-Object ProcessId, CommandLine | Format-Table -AutoSize
    foreach ($procInfo in $existing) {
        try {
            Stop-Process -Id $procInfo.ProcessId -Force
        }
        catch {
            Write-Warning "Failed to stop process $($procInfo.ProcessId): $($_.Exception.Message)"
        }
    }
    Start-Sleep -Seconds 2
}

$env:RabbitMQ__EventBus__ClientName = "EkycService"

$argumentList = @(
    "run",
    "--project", $projectPath,
    "--no-launch-profile"
)

Write-Host "Starting EkycService on http://localhost:5130 ..." -ForegroundColor Cyan
$proc = Start-Process -FilePath "dotnet" `
    -ArgumentList $argumentList `
    -WorkingDirectory $hostRoot `
    -WindowStyle Hidden `
    -RedirectStandardOutput $stdoutLog `
    -RedirectStandardError $stderrLog `
    -PassThru

Start-Sleep -Seconds 4

if ($proc.HasExited) {
    Write-Host "EkycService exited immediately. Check logs:" -ForegroundColor Red
    Write-Host "  $stdoutLog"
    Write-Host "  $stderrLog"
    exit 1
}

Write-Host "EkycService started. PID: $($proc.Id)" -ForegroundColor Green
Write-Host "Logs:"
Write-Host "  Serilog (rolling): $serilogDir\ekyc-*.log"
Write-Host "  $stdoutLog"
Write-Host "  $stderrLog"
Write-Host "Tail Serilog:"
Write-Host "  Get-Content '$serilogDir\ekyc-*.log' -Wait -Tail 50"
Write-Host "Next:"
Write-Host "  1. Set GEMINI_API_KEY or GeminiOcr__ApiKey if not already set"
Write-Host "  2. Open the eKYC registration flow and upload a document"
