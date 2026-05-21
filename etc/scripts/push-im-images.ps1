# Build and push Investor Management images to Docker Hub (chuhuy/sfms).
[CmdletBinding()]
param(
    [switch]$Rebuild
)

$imImages = @(
    "identity-service",
    "investor-profile-service",
    "compliance-service",
    "audit-service",
    "fund-balance-service",
    "payment-service",
    "notification-service",
    "trading-service",
    "market-data-service",
    "etl-pipeline-service",
    "vnstock-service",
    "identity-db-migrator",
    "investor-profile-db-migrator"
)

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
& (Join-Path $scriptDir "push-sfms-images.ps1") @PSBoundParameters -Only $imImages
