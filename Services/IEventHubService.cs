using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DncProcessorService.Models;

namespace DncProcessorService.Services;

public interface IEventHubService
{
    Task PublishDncEventsAsync(List<DncEventData> events, CancellationToken cancellationToken = default);
    List<string> AllowedEventTypes { get; }
}
