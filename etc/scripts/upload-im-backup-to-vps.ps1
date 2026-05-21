[CmdletBinding()]
param(
    [string]$RemoteUser = "root",
    [string]$RemoteHost = "157.245.48.34",
    [string]$RemotePath = "/root/backups",
    [string]$LocalBackupDir = (Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) "backups")
)

$ErrorActionPreference = "Stop"

$latest = Get-ChildItem -Path $LocalBackupDir -Filter "sfms_pg_dumpall_*.sql" |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if (-not $latest) {
    throw "No sfms_pg_dumpall_*.sql found in $LocalBackupDir. Run backup-im-postgres.ps1 first."
}

Write-Host "Uploading $($latest.Name) ($([math]::Round($latest.Length / 1MB, 2)) MB) to ${RemoteUser}@${RemoteHost}:${RemotePath}/"
ssh "${RemoteUser}@${RemoteHost}" "mkdir -p $RemotePath"
scp $latest.FullName "${RemoteUser}@${RemoteHost}:${RemotePath}/$($latest.Name)"

Write-Host "Done. On VPS restore with:"
Write-Host "  docker cp ${RemotePath}/$($latest.Name) sfms-postgres:/tmp/restore.sql"
Write-Host "  docker exec sfms-postgres psql -U sfms -d postgres -f /tmp/restore.sql"
