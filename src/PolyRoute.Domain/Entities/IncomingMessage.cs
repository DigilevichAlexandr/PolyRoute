using PolyRoute.Domain.Enums;

namespace PolyRoute.Domain.Entities;

public class IncomingMessage
{
    public Guid Id { get; set; }

    public MessageChannel Channel { get; set; }

    /// <summary>Внешний идентификатор (например, Telegram message id).</summary>
    public string? ExternalId { get; set; }

    public string SenderId { get; set; } = string.Empty;

    public string? SenderName { get; set; }

    public string RawText { get; set; } = string.Empty;

    public DateTime ReceivedAtUtc { get; set; }

    public MessageProcessingState State { get; set; }

    public string? Category { get; set; }

    public string? Urgency { get; set; }

    /// <summary>Ключ менеджера: operational_print | wide_format | post_print</summary>
    public string? AssignedManagerKey { get; set; }

    public string? ClassificationJson { get; set; }

    public int? BitrixLeadId { get; set; }

    public int RetryCount { get; set; }

    public DateTime? NextRetryAtUtc { get; set; }

    public string? LastError { get; set; }

    public ICollection<BitrixSyncLog> BitrixLogs { get; set; } = new List<BitrixSyncLog>();
}
