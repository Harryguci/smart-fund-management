# SmartFund | News Crawler Dashboard Build Pipeline
# This script automates the process of building the standalone Windows executable (.exe)

$ErrorActionPreference = "Stop"
$ProjectDir = Get-Location
$ServiceName = "NewsCrawlerService"
$AppTitle = "SmartFund News Dashboard"

Write-Host "--- Starting Build Pipeline for $AppTitle ---" -ForegroundColor Blue

# 1. Ensure we are in the correct directory
if ($ProjectDir -notlike "*$ServiceName*") {
    Write-Host "Warning: You might not be in the $ServiceName directory. Current: $ProjectDir" -ForegroundColor Yellow
}

# 2. Check for Poetry
if (!(Get-Command poetry -ErrorAction SilentlyContinue)) {
    Write-Host "Error: Poetry is not installed. Please install it first: https://python-poetry.org/" -ForegroundColor Red
    exit 1
}

# 3. Fix Packaging Issue (Self-healing)
Write-Host "[1/4] Ensuring environment health..." -ForegroundColor Cyan
& .\.venv\Scripts\python.exe -m pip install "packaging>=24.2" --quiet

# 4. Install/Update dependencies
Write-Host "[2/4] Syncing dependencies..." -ForegroundColor Cyan
poetry lock
poetry install

# 5. Clean previous builds
if (Test-Path "build") {
    Write-Host "[3/4] Cleaning previous build artifacts..." -ForegroundColor Cyan
    Remove-Item -Recurse -Force build
}

# 6. Execute Flet Build
Write-Host "[4/4] Executing Flet Build (Windows)..." -ForegroundColor Cyan
Write-Host "Note: This may take a few minutes as it compiles Python and Flutter components." -ForegroundColor Gray

try {
    # Execute flet.exe build windows <script> for Flet 0.25+
    & .\.venv\Scripts\flet.exe build windows app/ui/dashboard.py `
        --product "$AppTitle" `
        --description "Monitoring and history explorer for SmartFund News Crawler" `
        --copyright "Copyright (c) 2026 SmartFund Team"
    
    Write-Host "--- Build Completed Successfully! ---" -ForegroundColor Green
    
    $OutputPath = Join-Path $ProjectDir "build\windows"
    Write-Host "Executable location: $OutputPath" -ForegroundColor Yellow
    Write-Host "Tip: Make sure to copy your .env file to the output directory if you want to run it standalone." -ForegroundColor Gray

} catch {
    Write-Host "Error: Build failed. See details above." -ForegroundColor Red
    exit 1
}

Write-Host "Pipeline finished." -ForegroundColor Blue
