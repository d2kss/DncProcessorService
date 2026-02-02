# Complete Local Setup Script for DNC Processor Service
# This script sets up everything needed for local development with Azurite

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  DNC Processor Service - Local Setup  " -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Step 1: Check prerequisites
Write-Host "[1/4] Checking prerequisites..." -ForegroundColor Yellow

# Check .NET SDK
try {
    $dotnetVersion = dotnet --version
    Write-Host "  ✓ .NET SDK: $dotnetVersion" -ForegroundColor Green
} catch {
    Write-Host "  ✗ .NET SDK not found!" -ForegroundColor Red
    Write-Host "    Please install .NET SDK from https://dotnet.microsoft.com/download" -ForegroundColor Yellow
    exit 1
}

# Check Azure Functions Core Tools
try {
    $funcVersion = func --version
    Write-Host "  ✓ Azure Functions Core Tools: $funcVersion" -ForegroundColor Green
} catch {
    Write-Host "  ✗ Azure Functions Core Tools not found!" -ForegroundColor Red
    Write-Host "    Install with: npm install -g azure-functions-core-tools@4" -ForegroundColor Yellow
    exit 1
}

# Check Azurite
$azuritePath = Get-Command azurite -ErrorAction SilentlyContinue
if ($azuritePath) {
    Write-Host "  ✓ Azurite: Installed" -ForegroundColor Green
} else {
    Write-Host "  ⚠ Azurite not found" -ForegroundColor Yellow
    Write-Host "    Installing Azurite..." -ForegroundColor Yellow
    try {
        npm install -g azurite
        Write-Host "  ✓ Azurite installed" -ForegroundColor Green
    } catch {
        Write-Host "  ✗ Failed to install Azurite" -ForegroundColor Red
        Write-Host "    Please install manually: npm install -g azurite" -ForegroundColor Yellow
        exit 1
    }
}

Write-Host ""

# Step 2: Start Azurite
Write-Host "[2/4] Starting Azurite..." -ForegroundColor Yellow
& "$PSScriptRoot\start-azurite.ps1"
if ($LASTEXITCODE -ne 0 -and $LASTEXITCODE -ne $null) {
    Write-Host "  ⚠ Azurite may not have started. Continuing anyway..." -ForegroundColor Yellow
}
Write-Host ""

# Step 3: Create blob container
Write-Host "[3/4] Creating blob container..." -ForegroundColor Yellow
& "$PSScriptRoot\create-container.ps1"
if ($LASTEXITCODE -ne 0 -and $LASTEXITCODE -ne $null) {
    Write-Host "  ⚠ Container creation may have failed. You can create it manually." -ForegroundColor Yellow
}
Write-Host ""

# Step 4: Verify configuration
Write-Host "[4/4] Verifying configuration..." -ForegroundColor Yellow

$settingsFile = Join-Path $PSScriptRoot "..\local.settings.json"
if (Test-Path $settingsFile) {
    $settings = Get-Content $settingsFile | ConvertFrom-Json
    $azureWebJobsStorage = $settings.Values.AzureWebJobsStorage
    $blobContainerName = $settings.Values.BlobContainerName
    
    if ($azureWebJobsStorage -eq "UseDevelopmentStorage=true") {
        Write-Host "  ✓ AzureWebJobsStorage configured for Azurite" -ForegroundColor Green
    } else {
        Write-Host "  ⚠ AzureWebJobsStorage: $azureWebJobsStorage" -ForegroundColor Yellow
        Write-Host "    Should be 'UseDevelopmentStorage=true' for Azurite" -ForegroundColor Yellow
    }
    
    if ($blobContainerName) {
        Write-Host "  ✓ BlobContainerName: $blobContainerName" -ForegroundColor Green
    } else {
        Write-Host "  ✗ BlobContainerName not set!" -ForegroundColor Red
    }
} else {
    Write-Host "  ⚠ local.settings.json not found" -ForegroundColor Yellow
}

Write-Host ""

# Summary
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Setup Complete!                      " -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "1. Restore dependencies: dotnet restore" -ForegroundColor White
Write-Host "2. Start the function: func start" -ForegroundColor White
Write-Host "3. Upload test files to the '$blobContainerName' container" -ForegroundColor White
Write-Host ""
Write-Host "Useful commands:" -ForegroundColor Cyan
Write-Host "  Start Azurite:    .\scripts\start-azurite.ps1" -ForegroundColor Gray
Write-Host "  Stop Azurite:     .\scripts\stop-azurite.ps1" -ForegroundColor Gray
Write-Host "  Create container: .\scripts\create-container.ps1" -ForegroundColor Gray
Write-Host ""
