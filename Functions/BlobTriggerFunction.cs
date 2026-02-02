using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DncProcessorService.Models;
using DncProcessorService.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Storage.Blobs;
using Microsoft.Extensions.Logging;

namespace DncProcessorService.Functions;

/// <summary>
/// Azure Function triggered when files are uploaded to Blob Storage
/// Processes CSV/TXT files with pipe-separated values and publishes to Event Hub
/// </summary>
public class BlobTriggerFunction
{
    private readonly IBlobStorageService _blobStorageService;
    private readonly IEventHubService _eventHubService;
    private readonly ILogger<BlobTriggerFunction> _logger;

    public BlobTriggerFunction(
        IBlobStorageService blobStorageService,
        IEventHubService eventHubService,
        ILogger<BlobTriggerFunction> logger)
    {
        _blobStorageService = blobStorageService;
        _eventHubService = eventHubService;
        _logger = logger;
    }

    [Function("ProcessDncBlob")]
    public async Task Run(
        [BlobTrigger("%BlobContainerName%/{name}", Connection = "AzureWebJobsStorage")] 
        ReadOnlyMemory<byte> blobContent,
        string name,
        FunctionContext context)
    {
        _logger.LogInformation("Blob trigger function processed blob: {Name} ({Size} bytes)", name, blobContent.Length);

        var cancellationToken = context.CancellationToken;

        try
        {
            // Validate file extension
            if (!IsValidFileType(name))
            {
                _logger.LogWarning("Skipping file {Name} - invalid file type. Only .csv and .txt files are supported.", name);
                return;
            }

            // Convert ReadOnlyMemory<byte> to Stream for async line-by-line reading
            using var blobStream = new MemoryStream(blobContent.ToArray());

            // Parse the blob file asynchronously
            _logger.LogInformation("Parsing file {Name}...", name);
            var records = await _blobStorageService.ParseBlobFileAsync(blobStream, name, cancellationToken);

            if (records == null || records.Count == 0)
            {
                _logger.LogWarning("No records found in file {Name}", name);
                return;
            }

            _logger.LogInformation("Parsed {Count} records from {Name}", records.Count, name);

            // Convert records to event data
            var events = records.Select(record =>
            {
                var eventData = new DncEventData
                {
                    EventType = "DNC_REGISTRATION",
                    PhoneNumber = record.PhoneNumber,
                    RegistrationDate = record.RegistrationDate,
                    Source = record.Source,
                    ProcessedTimestamp = DateTime.UtcNow,
                    FileName = name
                };

                if (record is StateDncRecord stateRecord)
                {
                    eventData.StateCode = stateRecord.StateCode;
                    eventData.RegistrationType = stateRecord.RegistrationType;
                }
                else if (record is FederalDncRecord federalRecord)
                {
                    eventData.RegistrationType = federalRecord.RegistrationType;
                }

                return eventData;
            }).ToList();

            // Publish events to Event Hub
            _logger.LogInformation("Publishing {Count} events to Event Hub...", events.Count);
            await _eventHubService.PublishDncEventsAsync(events, cancellationToken);
            _logger.LogInformation("Successfully published {Count} events to Event Hub from file {Name}", events.Count, name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing blob {Name}", name);
            throw;
        }
    }

    private bool IsValidFileType(string fileName)
    {
        var extension = Path.GetExtension(fileName)?.ToLowerInvariant();
        return extension == ".csv" || extension == ".txt";
    }
}
