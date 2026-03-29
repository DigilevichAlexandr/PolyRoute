using PolyRoute.Application.Abstractions;
using PolyRoute.Application.Models;
using PolyRoute.Domain.Entities;
using PolyRoute.Domain.Enums;

namespace PolyRoute.Application.Services;

public sealed class IncomingMessageIngestService : IIncomingMessageIngestService
{
    private readonly IIncomingMessageRepository _repository;

    public IncomingMessageIngestService(IIncomingMessageRepository repository)
    {
        _repository = repository;
    }

    public async Task<Guid> EnqueueAsync(EnqueueMessageRequest request, CancellationToken cancellationToken = default)
    {
        var message = new IncomingMessage
        {
            Id = Guid.NewGuid(),
            Channel = request.Channel,
            ExternalId = request.ExternalId,
            SenderId = request.SenderId,
            SenderName = request.SenderName,
            RawText = request.Text,
            ReceivedAtUtc = DateTime.UtcNow,
            State = MessageProcessingState.Pending
        };

        await _repository.AddAsync(message, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        return message.Id;
    }
}
