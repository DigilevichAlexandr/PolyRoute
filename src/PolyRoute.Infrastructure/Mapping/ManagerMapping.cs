using Microsoft.Extensions.Options;
using PolyRoute.Application.Abstractions;
using PolyRoute.Infrastructure.Options;

namespace PolyRoute.Infrastructure.Mapping;

public sealed class ManagerMapping : IManagerMapping
{
    private readonly ManagerMappingOptions _options;

    public ManagerMapping(IOptions<ManagerMappingOptions> options)
    {
        _options = options.Value;
    }

    public int ResolveBitrixUserId(string? assignedManagerKey)
    {
        var k = assignedManagerKey?.Trim().ToLowerInvariant() ?? "operational_print";
        return k switch
        {
            "wide_format" => _options.WideFormatUserId,
            "post_print" => _options.PostPrintUserId,
            _ => _options.OperationalPrintUserId
        };
    }
}
