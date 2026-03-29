namespace PolyRoute.Application.Abstractions;

public interface IBitrix24Client
{
    Task<int> CreateLeadAsync(
        string title,
        string description,
        int assignedByUserId,
        string sourceId,
        Guid incomingMessageId,
        CancellationToken cancellationToken = default);

    Task AddLeadCommentAsync(int leadId, string comment, Guid incomingMessageId, CancellationToken cancellationToken = default);
}
