# Stop Azurite

Write-Host "=== Stopping Azurite ===" -ForegroundColor Cyan
Write-Host ""

$azuriteProcess = Get-Process -Name "azurite" -ErrorAction SilentlyContinue

if ($azuriteProcess) {
    Write-Host "Found Azurite process(es):" -ForegroundColor Yellow
    $azuriteProcess | ForEach-Object {
        Write-Host "  PID: $($_.Id)" -ForegroundColor Gray
    }
    
    Write-Host ""
    Write-Host "Stopping Azurite..." -ForegroundColor Yellow
    Stop-Process -Name "azurite" -Force -ErrorAction SilentlyContinue
    
    Start-Sleep -Seconds 1
    
    $azuriteProcess = Get-Process -Name "azurite" -ErrorAction SilentlyContinue
    if (-not $azuriteProcess) {
        Write-Host "✓ Azurite stopped successfully!" -ForegroundColor Green
    } else {
        Write-Host "✗ Failed to stop some Azurite processes" -ForegroundColor Red
    }
} else {
    Write-Host "Azurite is not running" -ForegroundColor Yellow
}

Write-Host ""
