using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DncProcessorService.Models;

namespace DncProcessorService.Services;

public interface IBlobStorageService
{
    Task<List<DncRecord>> ParseBlobFileAsync(Stream blobStream, string fileName, CancellationToken cancellationToken = default);
}
