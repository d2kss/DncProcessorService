# Upload Test File to Azurite Blob Container
# This script uploads a sample DNC file to test the Azure Function

param(
    [string]$ContainerName = "dnc-data",
    [string]$FileName = "test-state-dnc.txt",
    [string]$FilePath = "",
    [string]$ConnectionString = "UseDevelopmentStorage=true"
)

Write-Host "=== Uploading Test File ===" -ForegroundColor Cyan
Write-Host ""

# Check if Azurite is running
$azuriteProcess = Get-Process -Name "azurite" -ErrorAction SilentlyContinue
if (-not $azuriteProcess) {
    Write-Host "✗ Azurite is not running!" -ForegroundColor Red
    Write-Host "Please start Azurite first: .\scripts\start-azurite.ps1" -ForegroundColor Yellow
    Write-Host ""
    exit 1
}

# Determine file path
if ([string]::IsNullOrWhiteSpace($FilePath)) {
    $sampleFile = Join-Path $PSScriptRoot "..\sample-data\state-dnc-sample.txt"
    if (Test-Path $sampleFile) {
        $FilePath = $sampleFile
    } else {
        Write-Host "✗ No file specified and sample file not found" -ForegroundColor Red
        Write-Host "Please specify a file: .\scripts\upload-test-file.ps1 -FilePath 'path\to\file.txt'" -ForegroundColor Yellow
        Write-Host ""
        exit 1
    }
}

if (-not (Test-Path $FilePath)) {
    Write-Host "✗ File not found: $FilePath" -ForegroundColor Red
    Write-Host ""
    exit 1
}

Write-Host "File: $FilePath" -ForegroundColor Gray
Write-Host "Container: $ContainerName" -ForegroundColor Gray
Write-Host "Blob Name: $FileName" -ForegroundColor Gray
Write-Host ""

# Try using Azure PowerShell
try {
    Import-Module Az.Storage -Force -ErrorAction Stop
    
    Write-Host "Uploading file..." -ForegroundColor Yellow
    $ctx = New-AzStorageContext -Local -ErrorAction Stop
    
    $blob = Set-AzStorageBlobContent -File $FilePath `
        -Container $ContainerName `
        -Blob $FileName `
        -Context $ctx `
        -Force `
        -ErrorAction Stop
    
    Write-Host "✓ File uploaded successfully!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Blob Details:" -ForegroundColor Cyan
    Write-Host "  Container: $ContainerName" -ForegroundColor Gray
    Write-Host "  Blob Name: $FileName" -ForegroundColor Gray
    Write-Host "  Size: $($blob.Length) bytes" -ForegroundColor Gray
    Write-Host ""
    Write-Host "The Azure Function should trigger automatically!" -ForegroundColor Yellow
    Write-Host ""
    
} catch {
    Write-Host "✗ Failed to upload file using Azure PowerShell" -ForegroundColor Red
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    Write-Host "Alternative: Use Azure Storage Explorer or Azure CLI:" -ForegroundColor Yellow
    Write-Host "  az storage blob upload --container-name $ContainerName --name $FileName --file `"$FilePath`" --connection-string `"$ConnectionString`"" -ForegroundColor White
    Write-Host ""
    exit 1
}
