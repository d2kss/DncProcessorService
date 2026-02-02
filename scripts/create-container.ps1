# Create Blob Container in Azurite
# This script creates the 'dnc-data' container required for the DNC Processor Service

param(
    [string]$ContainerName = "dnc-data",
    [string]$ConnectionString = "UseDevelopmentStorage=true"
)

Write-Host "=== Creating Blob Container ===" -ForegroundColor Cyan
Write-Host ""

# Check if Azurite is running
$azuriteProcess = Get-Process -Name "azurite" -ErrorAction SilentlyContinue
if (-not $azuriteProcess) {
    Write-Host "✗ Azurite is not running!" -ForegroundColor Red
    Write-Host "Please start Azurite first: .\scripts\start-azurite.ps1" -ForegroundColor Yellow
    Write-Host ""
    exit 1
}

Write-Host "Azurite is running ✓" -ForegroundColor Green
Write-Host ""

# Try using Azure PowerShell module
try {
    Write-Host "Attempting to create container using Azure PowerShell..." -ForegroundColor Yellow
    
    # Check if Az.Storage module is installed
    $storageModule = Get-Module -ListAvailable -Name Az.Storage
    if (-not $storageModule) {
        Write-Host "Az.Storage module not found. Installing..." -ForegroundColor Yellow
        Install-Module -Name Az.Storage -Force -Scope CurrentUser -AllowClobber -SkipPublisherCheck
    }
    
    Import-Module Az.Storage -Force -ErrorAction Stop
    
    # Connect to Azurite
    Write-Host "Connecting to Azurite..." -ForegroundColor Yellow
    $ctx = New-AzStorageContext -Local -ErrorAction Stop
    
    # Check if container already exists
    $existingContainer = Get-AzStorageContainer -Name $ContainerName -Context $ctx -ErrorAction SilentlyContinue
    
    if ($existingContainer) {
        Write-Host "✓ Container '$ContainerName' already exists" -ForegroundColor Green
    } else {
        # Create container
        Write-Host "Creating container '$ContainerName'..." -ForegroundColor Yellow
        $container = New-AzStorageContainer -Name $ContainerName -Context $ctx -Permission Blob -ErrorAction Stop
        Write-Host "✓ Container '$ContainerName' created successfully!" -ForegroundColor Green
    }
    
    Write-Host ""
    Write-Host "Container Details:" -ForegroundColor Cyan
    Write-Host "  Name: $ContainerName" -ForegroundColor Gray
    Write-Host "  Permission: Blob" -ForegroundColor Gray
    Write-Host ""
    
} catch {
    Write-Host "✗ Failed to create container using Azure PowerShell" -ForegroundColor Red
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    Write-Host "Alternative methods:" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "1. Using Azure CLI:" -ForegroundColor Cyan
    Write-Host "   az storage container create --name $ContainerName --connection-string `"$ConnectionString`"" -ForegroundColor White
    Write-Host ""
    Write-Host "2. Using Azure Storage Explorer:" -ForegroundColor Cyan
    Write-Host "   - Download: https://azure.microsoft.com/features/storage-explorer/" -ForegroundColor White
    Write-Host "   - Connect to Local Emulator" -ForegroundColor White
    Write-Host "   - Create container '$ContainerName'" -ForegroundColor White
    Write-Host ""
    Write-Host "3. Using C# code:" -ForegroundColor Cyan
    Write-Host "   See scripts/create-container.cs" -ForegroundColor White
    Write-Host ""
    exit 1
}
