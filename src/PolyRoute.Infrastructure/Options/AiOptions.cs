namespace PolyRoute.Infrastructure.Options;

public sealed class AiOptions
{
    public const string SectionName = "Ai";

    /// <summary>OpenAI | Ollama</summary>
    public string Provider { get; set; } = "Ollama";

    public OpenAiSettings OpenAi { get; set; } = new();

    public OllamaSettings Ollama { get; set; } = new();
}

public sealed class OpenAiSettings
{
    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = "gpt-4o-mini";

    public string BaseUrl { get; set; } = "https://api.openai.com/v1/";
}

public sealed class OllamaSettings
{
    public string BaseUrl { get; set; } = "http://localhost:11434";

    public string Model { get; set; } = "llama3.2";
}
