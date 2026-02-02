# Local Development Setup Guide

This guide will help you set up a complete local development environment for the DNC Processor Service using Azurite.

## Prerequisites

Before starting, ensure you have installed:

1. **.NET 8.0 SDK** - [Download](https://dotnet.microsoft.com/download/dotnet/8.0)
2. **Azure Functions Core Tools v4** - Install with: `npm install -g azure-functions-core-tools@4`
3. **Node.js** (for npm) - [Download](https://nodejs.org/)
4. **Azurite** - Will be installed automatically by the setup script, or install manually:
   ```bash
   npm install -g azurite
   ```

## Quick Start

### Option 1: Automated Setup (Recommended)

Run the complete setup script:

```powershell
cd DncProcessorService
.\scripts\setup-local.ps1
```

This script will:
- ✓ Check prerequisites
- ✓ Install Azurite if needed
- ✓ Start Azurite
- ✓ Create the blob container
- ✓ Verify configuration

### Option 2: Manual Setup

#### Step 1: Start Azurite

```powershell
.\scripts\start-azurite.ps1
```

Or manually:
```bash
azurite --silent --location c:\azurite --debug c:\azurite\debug.log
```

#### Step 2: Create Blob Container

```powershell
.\scripts\create-container.ps1
```

Or using Azure CLI:
```bash
az storage container create --name dnc-data --connection-string "UseDevelopmentStorage=true"
```

#### Step 3: Verify Configuration

Check that `local.settings.json` has:
```json
{
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "BlobContainerName": "dnc-data"
  }
}
```

#### Step 4: Restore and Run

```bash
dotnet restore
func start
```

## Available Scripts

All scripts are located in the `scripts/` folder:

| Script | Description |
|--------|-------------|
| `setup-local.ps1` | Complete automated setup |
| `start-azurite.ps1` | Start Azurite emulator |
| `stop-azurite.ps1` | Stop Azurite emulator |
| `create-container.ps1` | Create blob container |
| `upload-test-file.ps1` | Upload test file to trigger function |

## Testing the Setup

### 1. Start the Function

```bash
cd DncProcessorService
func start
```

You should see output like:
```
Functions:
    ProcessDncBlob: blobTrigger
```

### 2. Upload a Test File

```powershell
.\scripts\upload-test-file.ps1
```

Or manually using Azure Storage Explorer:
1. Connect to Local Emulator
2. Navigate to `dnc-data` container
3. Upload a CSV/TXT file with pipe-separated values

### 3. Verify Function Triggered

Check the function logs - you should see:
```
[2026-02-02T...] Executing 'Functions.ProcessDncBlob' (Reason='New blob detected...')
[2026-02-02T...] Blob trigger function processed blob: test-state-dnc.txt
[2026-02-02T...] Parsing file test-state-dnc.txt...
[2026-02-02T...] Parsed X records from test-state-dnc.txt
```

## Azurite Endpoints

When Azurite is running, it provides:

- **Blob Service**: `http://127.0.0.1:10000`
- **Queue Service**: `http://127.0.0.1:10001`
- **Table Service**: `http://127.0.0.1:10002`

## Configuration Files

### local.settings.json

This file contains local development settings. Key settings:

- `AzureWebJobsStorage`: Set to `"UseDevelopmentStorage=true"` for Azurite
- `BlobContainerName`: Container name to monitor (default: `"dnc-data"`)
- `EventHubNamespaceEndpoint`: Event Hub endpoint (required for publishing)
- `EventHubAllowedEventTypes`: Comma-separated event types to publish

**Note**: `local.settings.json` is gitignored and should not be committed.

## Troubleshooting

### Azurite Not Starting

**Problem**: Azurite fails to start

**Solutions**:
1. Check if ports 10000, 10001, 10002 are in use:
   ```powershell
   netstat -ano | findstr "10000 10001 10002"
   ```
2. Use different ports:
   ```powershell
   .\scripts\start-azurite.ps1 -BlobPort 10010 -QueuePort 10011 -TablePort 10012
   ```
3. Check Azurite debug log: `c:\azurite\debug.log`

### Container Not Found

**Problem**: Function shows "Container not found" error

**Solutions**:
1. Verify container exists:
   ```powershell
   .\scripts\create-container.ps1
   ```
2. Check container name matches `BlobContainerName` in `local.settings.json`
3. Use Azure Storage Explorer to verify container exists

### Function Not Triggering

**Problem**: Uploading files doesn't trigger the function

**Solutions**:
1. Verify Azurite is running: `Get-Process azurite`
2. Check `AzureWebJobsStorage` is set to `"UseDevelopmentStorage=true"`
3. Verify container name matches exactly (case-sensitive)
4. Check function logs for errors
5. Ensure file extension is `.csv` or `.txt`

### Connection String Issues

**Problem**: "Unable to find matching constructor" error

**Solutions**:
1. Ensure `AzureWebJobsStorage` is exactly `"UseDevelopmentStorage=true"`
2. Don't set `BlobStorageEndpoint` or `BlobStorageSharedAccessKey` when using Azurite
3. Restart the function after changing settings

## Using Azure Storage Explorer

Azure Storage Explorer is a great tool for managing Azurite:

1. **Download**: [Azure Storage Explorer](https://azure.microsoft.com/features/storage-explorer/)

2. **Connect to Azurite**:
   - Click "Add Account"
   - Select "Attach to a local emulator"
   - Use default ports (10000, 10001, 10002)

3. **Create Container**:
   - Right-click "Blob Containers"
   - Select "Create Blob Container"
   - Name it `dnc-data`

4. **Upload Files**:
   - Navigate to `dnc-data` container
   - Click "Upload"
   - Select your CSV/TXT file

## Next Steps

Once local setup is complete:

1. ✅ Test with sample files
2. ✅ Verify Event Hub publishing (if configured)
3. ✅ Check logs for any errors
4. ✅ Develop and test your changes locally
5. ✅ Deploy to Azure when ready

## Additional Resources

- [Azurite Documentation](https://github.com/Azure/Azurite)
- [Azure Functions Local Development](https://docs.microsoft.com/azure/azure-functions/functions-develop-local)
- [Azure Storage Explorer](https://azure.microsoft.com/features/storage-explorer/)
