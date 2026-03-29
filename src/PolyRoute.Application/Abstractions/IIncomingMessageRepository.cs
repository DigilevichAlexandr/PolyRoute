using PolyRoute.Domain.Entities;

namespace PolyRoute.Application.Abstractions;

public interface IIncomingMessageRepository
{
    Task<IncomingMessage> AddAsync(IncomingMessage message, CancellationToken cancellationToken = default);

    Task<IncomingMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IncomingMessage>> GetPendingForProcessingAsync(int take, CancellationToken cancellationToken = default);

    Task UpdateAsync(IncomingMessage message, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
