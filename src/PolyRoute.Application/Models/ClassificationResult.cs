namespace PolyRoute.Application.Models;

/// <summary>Результат AI-роутинга (JSON-поля из промпта).</summary>
public sealed class ClassificationResult
{
    public required string Category { get; init; }

    public required string Urgency { get; init; }

    /// <summary>operational_print | wide_format | post_print</summary>
    public required string AssignedManager { get; init; }

    public string RawJson { get; init; } = string.Empty;
}
