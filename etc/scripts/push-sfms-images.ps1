[CmdletBinding()]
param(
    [string]$Repository = "chuhuy/sfms",
    [switch]$Rebuild,
    [string[]]$Only = @()
)

$ErrorActionPreference = "Stop"

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = (Resolve-Path (Join-Path $scriptRoot "../..")).Path

function New-ImageSpec {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string]$Context,
        [string]$Dockerfile = "Dockerfile"
    )

    [pscustomobject]@{
        Name       = $Name
        Tag        = "$($Repository):$Name"
        Context    = $Context
        Dockerfile = $Dockerfile
    }
}

function Test-ImageExists {
    param([Parameter(Mandatory = $true)][string]$Tag)

    & docker image inspect $Tag *> $null
    return ($LASTEXITCODE -eq 0)
}

function Build-Image {
    param([Parameter(Mandatory = $true)]$Spec)

    $context = (Resolve-Path $Spec.Context).Path
    $dockerfile = Join-Path $context $Spec.Dockerfile

    if ($Spec.Name -eq "frontend") {
        $envProd = Join-Path $context ".env.prod"
        if (-not (Test-Path $envProd)) {
            throw "Missing $envProd. Copy .env.prod.example to .env.prod and edit it before building the frontend image."
        }
    }

    Write-Host "Building $($Spec.Tag) from $context"
    & docker build -t $Spec.Tag -f $dockerfile $context

    if ($LASTEXITCODE -ne 0) {
        throw "Docker build failed for $($Spec.Tag)"
    }
}

function Push-Image {
    param([Parameter(Mandatory = $true)][string]$Tag)

    Write-Host "Pushing $Tag"
    & docker push $Tag

    if ($LASTEXITCODE -ne 0) {
        throw "Docker push failed for $Tag"
    }
}

$images = @(
    New-ImageSpec -Name "api-gateway" -Context (Join-Path $repoRoot "gateway")
    New-ImageSpec -Name "sub-gateway" -Context (Join-Path $repoRoot "sub-gateway")
    New-ImageSpec -Name "identity-service" -Context (Join-Path $repoRoot "modules/InvestorManagement/services/IdentityService")
    New-ImageSpec -Name "investor-profile-service" -Context (Join-Path $repoRoot "modules/InvestorManagement/services/InvestorProfileService")
    New-ImageSpec -Name "compliance-service" -Context (Join-Path $repoRoot "modules/InvestorManagement/services") -Dockerfile "ComplianceService/Dockerfile"
    New-ImageSpec -Name "audit-service" -Context (Join-Path $repoRoot "modules/InvestorManagement/services") -Dockerfile "AuditService/Dockerfile"
    New-ImageSpec -Name "fund-balance-service" -Context (Join-Path $repoRoot "modules/InvestorManagement/services") -Dockerfile "FundBalanceService/Dockerfile"
    New-ImageSpec -Name "payment-service" -Context (Join-Path $repoRoot "modules/InvestorManagement/services") -Dockerfile "PaymentService/Dockerfile"
    New-ImageSpec -Name "notification-service" -Context (Join-Path $repoRoot "modules/InvestorManagement/services") -Dockerfile "NotificationService/Dockerfile"
    New-ImageSpec -Name "trading-service" -Context (Join-Path $repoRoot "modules/InvestorManagement/services/TradingService")
    New-ImageSpec -Name "market-data-service" -Context (Join-Path $repoRoot "modules/InvestorManagement/services/MarketDataService")
    New-ImageSpec -Name "etl-pipeline-service" -Context (Join-Path $repoRoot "modules/AIIntelligence/services/ETLPipelineService")
    New-ImageSpec -Name "identity-db-migrator" -Context (Join-Path $repoRoot "modules/InvestorManagement/services/IdentityService") -Dockerfile "src/IdentityService.DbMigrator/Dockerfile"
    New-ImageSpec -Name "investor-profile-db-migrator" -Context (Join-Path $repoRoot "modules/InvestorManagement/services/InvestorProfileService") -Dockerfile "src/InvestorProfileService.DbMigrator/Dockerfile"
    New-ImageSpec -Name "vnstock-service" -Context (Join-Path $repoRoot "modules/InvestorManagement/services/VnStockService")
    New-ImageSpec -Name "accounting-service" -Context (Join-Path $repoRoot "modules") -Dockerfile "Accounting/services/AccountingService/Dockerfile"
    New-ImageSpec -Name "news-crawler-service" -Context (Join-Path $repoRoot "modules/AIIntelligence/services/NewsCrawlerService")
    New-ImageSpec -Name "financial-rag-api" -Context (Join-Path $repoRoot "modules/AIIntelligence/services/FinancialRAGService")
    New-ImageSpec -Name "rag-worker" -Context (Join-Path $repoRoot "modules/AIIntelligence/services/FinancialRAGService")
    New-ImageSpec -Name "price-forecasting-service" -Context (Join-Path $repoRoot "modules/AIIntelligence/services/PriceForecastingService")
    New-ImageSpec -Name "frontend" -Context (Join-Path $repoRoot "smartfund-frontend")
)

if ($Only.Count -gt 0) {
    $onlySet = [System.Collections.Generic.HashSet[string]]::new(
        [string[]]$Only,
        [StringComparer]::OrdinalIgnoreCase
    )
    $images = @($images | Where-Object { $onlySet.Contains($_.Name) })
    if ($images.Count -eq 0) {
        throw "No images matched -Only: $($Only -join ', ')"
    }
}

foreach ($image in $images) {
    if ($Rebuild -or -not (Test-ImageExists -Tag $image.Tag)) {
        Build-Image -Spec $image
    }

    Push-Image -Tag $image.Tag
}
