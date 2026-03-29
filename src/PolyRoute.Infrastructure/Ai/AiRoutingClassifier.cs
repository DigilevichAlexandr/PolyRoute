using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PolyRoute.Application.Abstractions;
using PolyRoute.Application.Models;
using PolyRoute.Infrastructure.Options;

namespace PolyRoute.Infrastructure.Ai;

public sealed class AiRoutingClassifier : IAiClassifier
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly AiOptions _options;
    private readonly ILogger<AiRoutingClassifier> _logger;

    public AiRoutingClassifier(
        IHttpClientFactory httpFactory,
        IOptions<AiOptions> options,
        ILogger<AiRoutingClassifier> logger)
    {
        _httpFactory = httpFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ClassificationResult> ClassifyAsync(string messageText, CancellationToken cancellationToken = default)
    {
        var prompt = ClassificationPrompt.Build(messageText);
        var provider = _options.Provider.Trim();
        return provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase)
            ? await CallOpenAiAsync(prompt, cancellationToken)
            : await CallOllamaAsync(prompt, cancellationToken);
    }

    private async Task<ClassificationResult> CallOpenAiAsync(string prompt, CancellationToken cancellationToken)
    {
        var client = _httpFactory.CreateClient("openai");
        var body = new Dictionary<string, object?>
        {
            ["model"] = _options.OpenAi.Model,
            ["messages"] = new object[]
            {
                new Dictionary<string, string> { ["role"] = "user", ["content"] = prompt }
            },
            ["response_format"] = new Dictionary<string, string> { ["type"] = "json_object" }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = JsonContent.Create(body, options: new JsonSerializerOptions { PropertyNamingPolicy = null })
        };

        using var response = await client.SendAsync(request, cancellationToken);
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"OpenAI HTTP {(int)response.StatusCode}: {raw}");

        using var doc = JsonDocument.Parse(raw);
        var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        if (string.IsNullOrWhiteSpace(content))
            throw new InvalidOperationException("Пустой ответ OpenAI.");

        _logger.LogDebug("OpenAI raw: {Snippet}", content.Length > 500 ? content[..500] : content);
        return ClassificationJsonParser.Parse(content);
    }

    private async Task<ClassificationResult> CallOllamaAsync(string prompt, CancellationToken cancellationToken)
    {
        var client = _httpFactory.CreateClient("ollama");
        var body = new Dictionary<string, object?>
        {
            ["model"] = _options.Ollama.Model,
            ["stream"] = false,
            ["format"] = "json",
            ["messages"] = new object[]
            {
                new Dictionary<string, string> { ["role"] = "user", ["content"] = prompt }
            }
        };

        using var response = await client.PostAsJsonAsync("api/chat", body, cancellationToken);
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Ollama HTTP {(int)response.StatusCode}: {raw}");

        using var doc = JsonDocument.Parse(raw);
        var content = doc.RootElement.GetProperty("message").GetProperty("content").GetString()
            ?? throw new InvalidOperationException("Ollama: пустой content.");

        _logger.LogDebug("Ollama raw: {Snippet}", content.Length > 500 ? content[..500] : content);
        return ClassificationJsonParser.Parse(content);
    }
}
