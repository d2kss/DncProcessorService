using System;
using System.Collections.Generic;
using System.Linq;
using DncProcessorService.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// Build temporary configuration to read blob storage settings
var tempConfigBuilder = new ConfigurationBuilder()
    .AddJsonFile("local.settings.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();
var tempConfig = tempConfigBuilder.Build();

// Configure AzureWebJobsStorage connection string from Blob Storage endpoint and shared access key
// This is required for Blob triggers to work
var blobStorageEndpoint = tempConfig["Values:BlobStorageEndpoint"]
    ?? tempConfig["BlobStorageEndpoint"];

var blobStorageSharedAccessKey = tempConfig["Values:BlobStorageSharedAccessKey"]
    ?? tempConfig["BlobStorageSharedAccessKey"];

if (!string.IsNullOrEmpty(blobStorageEndpoint) && 
    !string.IsNullOrEmpty(blobStorageSharedAccessKey))
{
    // Extract account name from endpoint (e.g., https://accountname.blob.core.windows.net)
    var accountName = ExtractAccountNameFromEndpoint(blobStorageEndpoint);
    
    if (!string.IsNullOrEmpty(accountName))
    {
        // Construct connection string for Azure Functions
        // Format: DefaultEndpointsProtocol=https;AccountName=name;AccountKey=key;EndpointSuffix=core.windows.net
        var connectionString = $"DefaultEndpointsProtocol=https;AccountName={accountName};AccountKey={blobStorageSharedAccessKey};EndpointSuffix=core.windows.net";
        
        // Set AzureWebJobsStorage as environment variable (Functions runtime reads from env vars)
        Environment.SetEnvironmentVariable("AzureWebJobsStorage", connectionString);
    }
}

var hostBuilder = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureAppConfiguration((context, config) =>
    {
        config.AddJsonFile("local.settings.json", optional: true, reloadOnChange: true)
              .AddEnvironmentVariables();
    })
    .ConfigureServices((context, services) =>
    {
        var configuration = context.Configuration;

        // Register services
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        // Register Blob Storage Service
        services.AddSingleton<IBlobStorageService>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<BlobStorageService>>();
            return new BlobStorageService(logger);
        });

        // Register Event Hub Service
        var eventHubNamespaceEndpoint = configuration["Values:EventHubNamespaceEndpoint"]
            ?? configuration["EventHubNamespaceEndpoint"]
            ?? throw new InvalidOperationException("EventHubNamespaceEndpoint is not configured");

        var eventHubName = configuration["Values:EventHubName"]
            ?? configuration["EventHubName"]
            ?? throw new InvalidOperationException("EventHubName is not configured");

        var eventHubSharedAccessKeyName = configuration["Values:EventHubSharedAccessKeyName"]
            ?? configuration["EventHubSharedAccessKeyName"]
            ?? throw new InvalidOperationException("EventHubSharedAccessKeyName is not configured");

        var eventHubSharedAccessKey = configuration["Values:EventHubSharedAccessKey"]
            ?? configuration["EventHubSharedAccessKey"]
            ?? throw new InvalidOperationException("EventHubSharedAccessKey is not configured");

        // Read allowed event types filter (comma-separated list)
        var allowedEventTypesConfig = configuration["Values:EventHubAllowedEventTypes"]
            ?? configuration["EventHubAllowedEventTypes"];

        var allowedEventTypes = new List<string>();
        if (!string.IsNullOrWhiteSpace(allowedEventTypesConfig))
        {
            allowedEventTypes = allowedEventTypesConfig
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(e => e.Trim())
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .ToList();
        }

        services.AddSingleton<IEventHubService>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<EventHubService>>();
            return new EventHubService(
                eventHubNamespaceEndpoint, 
                eventHubName, 
                eventHubSharedAccessKeyName, 
                eventHubSharedAccessKey, 
                allowedEventTypes.Count > 0 ? allowedEventTypes : null,
                logger);
        });
    });

// Helper method to extract account name from blob storage endpoint
static string ExtractAccountNameFromEndpoint(string endpoint)
{
    if (string.IsNullOrEmpty(endpoint))
        return string.Empty;

    try
    {
        var uri = new Uri(endpoint);
        var host = uri.Host;
        // Extract account name from host (e.g., accountname.blob.core.windows.net)
        var parts = host.Split('.');
        return parts.Length > 0 ? parts[0] : string.Empty;
    }
    catch
    {
        return string.Empty;
    }
}

var host = hostBuilder.Build();

host.Run();
