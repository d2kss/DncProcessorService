// Create Blob Container in Azurite using C#
// Run this with: dotnet script scripts/create-container.cs

using Azure.Storage.Blobs;

var connectionString = "UseDevelopmentStorage=true";
var containerName = "dnc-data";

Console.WriteLine("=== Creating Blob Container ===");
Console.WriteLine();

try
{
    var blobServiceClient = new BlobServiceClient(connectionString);
    var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
    
    var exists = await containerClient.ExistsAsync();
    
    if (exists.Value)
    {
        Console.WriteLine($"✓ Container '{containerName}' already exists");
    }
    else
    {
        await containerClient.CreateIfNotExistsAsync();
        Console.WriteLine($"✓ Container '{containerName}' created successfully!");
    }
    
    Console.WriteLine();
    Console.WriteLine("Container Details:");
    Console.WriteLine($"  Name: {containerName}");
    Console.WriteLine();
}
catch (Exception ex)
{
    Console.WriteLine($"✗ Error: {ex.Message}");
    Environment.Exit(1);
}
