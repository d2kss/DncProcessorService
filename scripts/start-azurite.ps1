# Start Azurite for Local Development
# This script starts Azurite with proper configuration for DNC Processor Service

param(
    [string]$Location = "c:\azurite",
    [int]$BlobPort = 10000,
    [int]$QueuePort = 10001,
    [int]$TablePort = 10002
)

Write-Host "=== Starting Azurite ===" -ForegroundColor Cyan
Write-Host ""

# Create Azurite directory if it doesn't exist
if (-not (Test-Path $Location)) {
    Write-Host "Creating Azurite directory: $Location" -ForegroundColor Yellow
    New-Item -ItemType Directory -Path $Location -Force | Out-Null
}

# Check if Azurite is already running
$azuriteProcess = Get-Process -Name "azurite" -ErrorAction SilentlyContinue
if ($azuriteProcess) {
    Write-Host "Azurite is already running (PID: $($azuriteProcess.Id))" -ForegroundColor Yellow
    Write-Host "Stopping existing Azurite instance..." -ForegroundColor Yellow
    Stop-Process -Name "azurite" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 2
}

# Check if Azurite is installed
$azuritePath = Get-Command azurite -ErrorAction SilentlyContinue
if (-not $azuritePath) {
    Write-Host "Azurite is not installed!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Please install Azurite using one of these methods:" -ForegroundColor Yellow
    Write-Host "1. npm install -g azurite" -ForegroundColor White
    Write-Host "2. dotnet tool install -g Azurite" -ForegroundColor White
    Write-Host ""
    exit 1
}

Write-Host "Azurite found at: $($azuritePath.Source)" -ForegroundColor Green
Write-Host ""
Write-Host "Configuration:" -ForegroundColor Cyan
Write-Host "  Location: $Location" -ForegroundColor Gray
Write-Host "  Blob Port: $BlobPort" -ForegroundColor Gray
Write-Host "  Queue Port: $QueuePort" -ForegroundColor Gray
Write-Host "  Table Port: $TablePort" -ForegroundColor Gray
Write-Host ""

# Start Azurite
Write-Host "Starting Azurite..." -ForegroundColor Yellow
$debugLog = Join-Path $Location "debug.log"

Start-Process -FilePath "azurite" -ArgumentList `
    "--silent", `
    "--location", $Location, `
    "--blobPort", $BlobPort.ToString(), `
    "--queuePort", $QueuePort.ToString(), `
    "--tablePort", $TablePort.ToString(), `
    "--debug", $debugLog `
    -WindowStyle Normal

Start-Sleep -Seconds 3

# Verify Azurite is running
$azuriteProcess = Get-Process -Name "azurite" -ErrorAction SilentlyContinue
if ($azuriteProcess) {
    Write-Host "✓ Azurite started successfully!" -ForegroundColor Green
    Write-Host "  PID: $($azuriteProcess.Id)" -ForegroundColor Gray
    Write-Host ""
    Write-Host "Endpoints:" -ForegroundColor Cyan
    Write-Host "  Blob Service:   http://127.0.0.1:$BlobPort" -ForegroundColor Gray
    Write-Host "  Queue Service:  http://127.0.0.1:$QueuePort" -ForegroundColor Gray
    Write-Host "  Table Service:  http://127.0.0.1:$TablePort" -ForegroundColor Gray
    Write-Host ""
    Write-Host "Debug log: $debugLog" -ForegroundColor Gray
    Write-Host ""
    Write-Host "To stop Azurite, run: .\scripts\stop-azurite.ps1" -ForegroundColor Yellow
} else {
    Write-Host "✗ Failed to start Azurite" -ForegroundColor Red
    Write-Host "Check the debug log: $debugLog" -ForegroundColor Yellow
    exit 1
}
