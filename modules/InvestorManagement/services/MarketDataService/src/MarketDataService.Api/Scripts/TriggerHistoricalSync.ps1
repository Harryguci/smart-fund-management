param (
    [Parameter(Mandatory=$true)]
    [string]$Symbol,
    [Parameter(Mandatory=$false)]
    [int]$Years = 1,
    [Parameter(Mandatory=$false)]
    [string]$BaseUrl = "http://localhost:5200",
    [Parameter(Mandatory=$false)]
    [string]$Token = ""
)

# Use explicit concatenation to avoid interpolation issues with "?"
$url = $BaseUrl + "/api/v1/eod/sync/" + $Symbol + "?years=" + $Years

$headers = @{ "Content-Type" = "application/json" }
if (-not [string]::IsNullOrWhiteSpace($Token)) {
    $headers.Add("Authorization", "Bearer $Token")
}

Write-Host "Triggering historical sync for $Symbol ($Years years)..." -ForegroundColor Cyan
Write-Host "URL: $url" -ForegroundColor Gray

try {
    $response = Invoke-RestMethod -Uri $url -Method Post -Headers $headers
    Write-Host "Successfully triggered sync!" -ForegroundColor Green
    Write-Host "Bars Upserted: $($response.barsUpserted)"
} catch {
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
}
