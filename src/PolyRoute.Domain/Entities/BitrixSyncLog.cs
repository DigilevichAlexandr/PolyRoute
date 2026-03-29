namespace PolyRoute.Domain.Entities;

public class BitrixSyncLog
{
    public Guid Id { get; set; }

    public Guid IncomingMessageId { get; set; }

    public IncomingMessage IncomingMessage { get; set; } = null!;

    public string Operation { get; set; } = string.Empty;

    public bool Success { get; set; }

    public string? RequestSummary { get; set; }

    public string? ResponseSummary { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
