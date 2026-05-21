[CmdletBinding()]
param(
    [string]$Container = "sfms-postgres",
    [string]$User = "sfms",
    [string]$OutputDir = (Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) "backups")
)

$ErrorActionPreference = "Stop"

$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
$dumpName = "sfms_pg_dumpall_$stamp.sql"
$containerDump = "/tmp/$dumpName"

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

Write-Host "Listing databases..."
docker exec $Container psql -U $User -d postgres -c "\l"

Write-Host "Running pg_dumpall..."
docker exec $Container pg_dumpall -U $User -f $containerDump
if ($LASTEXITCODE -ne 0) {
    throw "pg_dumpall failed with exit code $LASTEXITCODE"
}

$localPath = Join-Path $OutputDir $dumpName
docker cp "${Container}:${containerDump}" $localPath
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $localPath)) {
    throw "docker cp failed or dump file was not created"
}

Write-Host "Backup saved: $localPath"
Get-Item $localPath | Format-List Name, Length, LastWriteTime
