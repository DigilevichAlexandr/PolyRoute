using System.Reflection;

namespace PolyRoute.Infrastructure.Ai;

internal static class ClassificationPrompt
{
    private static readonly Lazy<string> Template = new(Load);

    private static string Load()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var name = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("classification.txt", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("Не найден встроенный промпт classification.txt");
        using var stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Не удалось открыть ресурс {name}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public static string Build(string messageText)
    {
        return Template.Value.Replace("{{MESSAGE}}", messageText, StringComparison.Ordinal);
    }
}
