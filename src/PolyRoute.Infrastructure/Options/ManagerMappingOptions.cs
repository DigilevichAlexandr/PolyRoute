namespace PolyRoute.Infrastructure.Options;

public sealed class ManagerMappingOptions
{
    public const string SectionName = "ManagerMapping";

    public int OperationalPrintUserId { get; set; } = 1;

    public int WideFormatUserId { get; set; } = 2;

    public int PostPrintUserId { get; set; } = 3;
}
