param(
    [string]$LocalContainer = "sfms-postgres",
    [string]$LocalDb = "sfms_fund_balance",
      [string]$LocalDbUser = "sfms",
      [string]$LocalOutputDir = "C:\Users\87xua\source\repos\Finace\SmartFund",
      [string]$RemoteUser = "root",
      [string]$RemoteHost = "152.42.254.211",
      [string]$RemotePath = "/root/accounting-nav-data.sql"
  )

$ErrorActionPreference = "Stop"

$dumpFileName = "accounting-nav-data.sql"
$localDumpPath = Join-Path $LocalOutputDir $dumpFileName
$containerDumpPath = "/tmp/$dumpFileName"

if (Test-Path $localDumpPath) {
    Remove-Item $localDumpPath -Force
}

Write-Host "Exporting selected tables from local Postgres..." -ForegroundColor Cyan
docker exec $LocalContainer pg_dump `
    -U $LocalDbUser `
    -d $LocalDb `
    --data-only `
    --inserts `
    '-t' 'fund_balance.fund_admin_summaries' `
    '-t' 'fund_balance.nav_calculation_runs' `
    '-t' 'accounting."Funds"' `
    '-t' 'accounting."FundShareClasses"' `
    '-f' $containerDumpPath

if ($LASTEXITCODE -ne 0) {
    throw "pg_dump failed with exit code $LASTEXITCODE"
}

Write-Host "Copying dump from container to local file..." -ForegroundColor Cyan
docker cp "${LocalContainer}:${containerDumpPath}" $localDumpPath

if ($LASTEXITCODE -ne 0 -or -not (Test-Path $localDumpPath)) {
    throw "docker cp failed or dump file was not created"
}

Write-Host "Uploading dump to VPS..." -ForegroundColor Cyan
scp $localDumpPath "${RemoteUser}@${RemoteHost}:${RemotePath}"

if ($LASTEXITCODE -ne 0) {
    throw "scp failed with exit code $LASTEXITCODE"
}

Write-Host "Done." -ForegroundColor Green
Write-Host "Local dump: $localDumpPath"
Write-Host "Remote dump: $RemotePath"
