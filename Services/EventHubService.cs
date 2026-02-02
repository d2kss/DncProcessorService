using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Azure.Messaging.EventHubs;
using Azure.Messaging.EventHubs.Producer;
using DncProcessorService.Models;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace DncProcessorService.Services;

public class EventHubService : IEventHubService
{
    private readonly EventHubProducerClient _producerClient;
    private readonly ILogger<EventHubService> _logger;
    public List<string> AllowedEventTypes { get; }

    public EventHubService(
        string eventHubNamespaceEndpoint, 
        string eventHubName, 
        string sharedAccessKeyName, 
        string sharedAccessKey, 
        List<string>? allowedEventTypes,
        ILogger<EventHubService> logger)
    {
        // Construct connection string from endpoint and shared access key
        // Format: Endpoint=sb://namespace.servicebus.windows.net/;SharedAccessKeyName=name;SharedAccessKey=key
        // Note: EntityPath is not included since we pass eventHubName separately
        var connectionString = $"Endpoint={eventHubNamespaceEndpoint};SharedAccessKeyName={sharedAccessKeyName};SharedAccessKey={sharedAccessKey}";
        _producerClient = new EventHubProducerClient(connectionString, eventHubName);
        _logger = logger;
        
        // Set allowed event types filter - if null or empty, allow all event types
        AllowedEventTypes = allowedEventTypes ?? new List<string>();
    }

    public async Task PublishDncEventsAsync(List<DncEventData> events, CancellationToken cancellationToken = default)
    {
        if (events == null || events.Count == 0)
        {
            _logger.LogWarning("No events to publish");
            return;
        }

        // Filter events by allowed event types if filter is configured
        var filteredEvents = events;
        if (AllowedEventTypes != null && AllowedEventTypes.Count > 0)
        {
            filteredEvents = events.Where(e => AllowedEventTypes.Contains(e.EventType, StringComparer.OrdinalIgnoreCase)).ToList();
            
            if (filteredEvents.Count != events.Count)
            {
                var filteredCount = events.Count - filteredEvents.Count;
                _logger.LogInformation("Filtered out {FilteredCount} events based on event type filter. Publishing {RemainingCount} events.", 
                    filteredCount, filteredEvents.Count);
            }
        }

        if (filteredEvents.Count == 0)
        {
            _logger.LogWarning("No events to publish after filtering");
            return;
        }

        try
        {
            using var eventBatch = await _producerClient.CreateBatchAsync(cancellationToken);

            foreach (var eventData in filteredEvents)
            {
                var json = JsonConvert.SerializeObject(eventData);
                var eventBody = new EventData(Encoding.UTF8.GetBytes(json));

                // Add properties for filtering/routing
                eventBody.Properties.Add("EventType", eventData.EventType);
                eventBody.Properties.Add("Source", eventData.Source);
                if (!string.IsNullOrEmpty(eventData.StateCode))
                {
                    eventBody.Properties.Add("StateCode", eventData.StateCode);
                }
                eventBody.Properties.Add("FileName", eventData.FileName);

                if (!eventBatch.TryAdd(eventBody))
                {
                    // Batch is full, send it and create a new one
                    await _producerClient.SendAsync(eventBatch, cancellationToken);
                    using var newBatch = await _producerClient.CreateBatchAsync(cancellationToken);
                    if (!newBatch.TryAdd(eventBody))
                    {
                        _logger.LogError("Event is too large for batch: {PhoneNumber}", eventData.PhoneNumber);
                        continue;
                    }
                }
            }

            if (eventBatch.Count > 0)
            {
                await _producerClient.SendAsync(eventBatch, cancellationToken);
                _logger.LogInformation("Published {Count} events to Event Hub", eventBatch.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing events to Event Hub");
            throw;
        }
    }
}
