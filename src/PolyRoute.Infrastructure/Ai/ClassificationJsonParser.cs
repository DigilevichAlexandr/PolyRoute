using System.Text.Json;
using System.Text.RegularExpressions;
using PolyRoute.Application.Models;

namespace PolyRoute.Infrastructure.Ai;

internal static class ClassificationJsonParser
{
    public static ClassificationResult Parse(string raw)
    {
        var json = ExtractJsonObject(raw);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var category = root.TryGetProperty("category", out var c) ? c.GetString() ?? "other" : "other";
        var urgency = root.TryGetProperty("urgency", out var u) ? u.GetString() ?? "medium" : "medium";
        var manager = root.TryGetProperty("assigned_manager", out var m)
            ? NormalizeManager(m.GetString())
            : "operational_print";
        return new ClassificationResult
        {
            Category = category,
            Urgency = urgency,
            AssignedManager = manager,
            RawJson = json
        };
    }

    private static string ExtractJsonObject(string raw)
    {
        var trimmed = raw.Trim();
        var fence = Regex.Match(trimmed, @"```(?:json)?\s*([\s\S]*?)```", RegexOptions.IgnoreCase);
        if (fence.Success)
            trimmed = fence.Groups[1].Value.Trim();

        var start = trimmed.IndexOf('{');
        var end = trimmed.LastIndexOf('}');
        if (start < 0 || end <= start)
            throw new JsonException("В ответе модели не найден JSON-объект.");
        return trimmed[start..(end + 1)];
    }

    private static string NormalizeManager(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return "operational_print";
        var k = key.Trim().ToLowerInvariant();
        return k switch
        {
            "operational_print" or "оперативная" or "оперативная_печать" => "operational_print",
            "wide_format" or "широкоформат" or "wide" => "wide_format",
            "post_print" or "постпечать" or "отделка" => "post_print",
            _ => k.Contains("wide", StringComparison.Ordinal) ? "wide_format"
                : k.Contains("post", StringComparison.Ordinal) ? "post_print"
                : "operational_print"
        };
    }
}
