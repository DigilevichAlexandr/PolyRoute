namespace PolyRoute.Application.Options;

public sealed class BitrixProcessingOptions
{
    public const string SectionName = "Bitrix24";

    /// <summary>Полный URL входящего вебхука REST (заканчивается на /).</summary>
    public string WebhookUrl { get; set; } = string.Empty;

    public int MaxRetries { get; set; } = 5;

    public int RetryDelaySeconds { get; set; } = 30;

    public int BatchSize { get; set; } = 20;

    public string LeadSourceId { get; set; } = "WEB";

    /// <summary>Если true — лиды в Битрикс24 не создаются (демо без портала).</summary>
    public bool DryRun { get; set; }
}
