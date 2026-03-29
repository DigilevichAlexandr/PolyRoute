using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PolyRoute.Application.Abstractions;
using PolyRoute.Application.Options;
using PolyRoute.Domain.Entities;
using PolyRoute.Infrastructure.Persistence;

namespace PolyRoute.Infrastructure.Bitrix;

public sealed class Bitrix24Client : IBitrix24Client
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly IOptions<BitrixProcessingOptions> _options;
    private readonly AppDbContext _db;
    private readonly ILogger<Bitrix24Client> _logger;

    public Bitrix24Client(
        IHttpClientFactory httpFactory,
        IOptions<BitrixProcessingOptions> options,
        AppDbContext db,
        ILogger<Bitrix24Client> logger)
    {
        _httpFactory = httpFactory;
        _options = options;
        _db = db;
        _logger = logger;
    }

    public async Task<int> CreateLeadAsync(
        string title,
        string description,
        int assignedByUserId,
        string sourceId,
        Guid incomingMessageId,
        CancellationToken cancellationToken = default)
    {
        var o = _options.Value;
        if (o.DryRun)
        {
            _logger.LogWarning("Bitrix24 DryRun: лид не отправляется, используется тестовый ID.");
            await WriteLogAsync(incomingMessageId, "crm.lead.add", true, "dry-run", "900001", cancellationToken);
            return 900001;
        }

        if (string.IsNullOrWhiteSpace(o.WebhookUrl))
            throw new InvalidOperationException("Задайте Bitrix24:WebhookUrl или включите Bitrix24:DryRun.");

        var url = $"{o.WebhookUrl.TrimEnd('/')}/crm.lead.add.json";
        var fields = new Dictionary<string, object?>
        {
            ["TITLE"] = title,
            ["COMMENTS"] = description,
            ["ASSIGNED_BY_ID"] = assignedByUserId,
            ["SOURCE_ID"] = sourceId
        };
        var body = new Dictionary<string, object?> { ["fields"] = fields };

        var client = _httpFactory.CreateClient("bitrix");
        using var response = await client.PostAsJsonAsync(url, body, cancellationToken);
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        await WriteLogAsync(incomingMessageId, "crm.lead.add", response.IsSuccessStatusCode, Truncate(JsonSerializer.Serialize(body), 2000), Truncate(raw, 2000), cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Битрикс24 crm.lead.add: HTTP {(int)response.StatusCode} {raw}");

        using var doc = JsonDocument.Parse(raw);
        if (doc.RootElement.TryGetProperty("error", out var err))
        {
            var desc = doc.RootElement.TryGetProperty("error_description", out var ed) ? ed.GetString() : null;
            throw new InvalidOperationException($"Битрикс24: {err.GetString()} — {desc}");
        }

        return doc.RootElement.GetProperty("result").GetInt32();
    }

    public async Task AddLeadCommentAsync(int leadId, string comment, Guid incomingMessageId, CancellationToken cancellationToken = default)
    {
        var o = _options.Value;
        if (o.DryRun)
        {
            _logger.LogWarning("Bitrix24 DryRun: комментарий к лиду {LeadId} не отправляется.", leadId);
            await WriteLogAsync(incomingMessageId, "crm.timeline.comment.add", true, "dry-run", "skipped", cancellationToken);
            return;
        }

        var url = $"{o.WebhookUrl!.TrimEnd('/')}/crm.timeline.comment.add.json";
        var fields = new Dictionary<string, object?>
        {
            ["ENTITY_ID"] = leadId,
            ["ENTITY_TYPE_ID"] = 1,
            ["COMMENT"] = comment
        };
        var body = new Dictionary<string, object?> { ["fields"] = fields };

        var client = _httpFactory.CreateClient("bitrix");
        using var response = await client.PostAsJsonAsync(url, body, cancellationToken);
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        await WriteLogAsync(incomingMessageId, "crm.timeline.comment.add", response.IsSuccessStatusCode, Truncate(JsonSerializer.Serialize(body), 2000), Truncate(raw, 2000), cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Битрикс24 crm.timeline.comment.add: HTTP {(int)response.StatusCode} {raw}");

        using var doc = JsonDocument.Parse(raw);
        if (doc.RootElement.TryGetProperty("error", out var err))
        {
            var desc = doc.RootElement.TryGetProperty("error_description", out var ed) ? ed.GetString() : null;
            throw new InvalidOperationException($"Битрикс24: {err.GetString()} — {desc}");
        }
    }

    private async Task WriteLogAsync(
        Guid incomingMessageId,
        string operation,
        bool success,
        string? request,
        string? response,
        CancellationToken cancellationToken)
    {
        _db.BitrixSyncLogs.Add(new BitrixSyncLog
        {
            Id = Guid.NewGuid(),
            IncomingMessageId = incomingMessageId,
            Operation = operation,
            Success = success,
            RequestSummary = request,
            ResponseSummary = response,
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static string? Truncate(string? s, int max)
    {
        if (s is null || s.Length <= max)
            return s;
        return s[..max] + "…";
    }
}
