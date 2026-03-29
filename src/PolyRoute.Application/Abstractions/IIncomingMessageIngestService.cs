using PolyRoute.Application.Models;

namespace PolyRoute.Application.Abstractions;

public interface IIncomingMessageIngestService
{
    Task<Guid> EnqueueAsync(EnqueueMessageRequest request, CancellationToken cancellationToken = default);
}
