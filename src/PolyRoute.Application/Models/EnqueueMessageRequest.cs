using PolyRoute.Domain.Enums;

namespace PolyRoute.Application.Models;

public sealed class EnqueueMessageRequest
{
    public required MessageChannel Channel { get; init; }

    public string? ExternalId { get; init; }

    public required string SenderId { get; init; }

    public string? SenderName { get; init; }

    public required string Text { get; init; }
}
