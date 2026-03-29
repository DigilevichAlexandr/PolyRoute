using Microsoft.EntityFrameworkCore;
using PolyRoute.Application.Abstractions;
using PolyRoute.Domain.Entities;
using PolyRoute.Domain.Enums;

namespace PolyRoute.Infrastructure.Persistence;

public sealed class IncomingMessageRepository : IIncomingMessageRepository
{
    private readonly AppDbContext _db;

    public IncomingMessageRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IncomingMessage> AddAsync(IncomingMessage message, CancellationToken cancellationToken = default)
    {
        await _db.IncomingMessages.AddAsync(message, cancellationToken);
        return message;
    }

    public Task<IncomingMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _db.IncomingMessages.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<IncomingMessage>> GetPendingForProcessingAsync(int take, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _db.IncomingMessages
            .Where(m =>
                m.State == MessageProcessingState.Pending
                || (m.State == MessageProcessingState.AwaitingBitrix
                    && (m.NextRetryAtUtc == null || m.NextRetryAtUtc <= now)))
            .OrderBy(m => m.ReceivedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task UpdateAsync(IncomingMessage message, CancellationToken cancellationToken = default)
    {
        _db.IncomingMessages.Update(message);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _db.SaveChangesAsync(cancellationToken);
    }
}
