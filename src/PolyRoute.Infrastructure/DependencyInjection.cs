using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PolyRoute.Application.Abstractions;
using PolyRoute.Application.Options;
using PolyRoute.Application.Services;
using PolyRoute.Infrastructure.Ai;
using PolyRoute.Infrastructure.Bitrix;
using PolyRoute.Infrastructure.Mapping;
using PolyRoute.Infrastructure.Options;
using PolyRoute.Infrastructure.Persistence;
using PolyRoute.Infrastructure.Telegram;

namespace PolyRoute.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPolyRouteInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AiOptions>(configuration.GetSection(AiOptions.SectionName));
        services.Configure<TelegramOptions>(configuration.GetSection(TelegramOptions.SectionName));
        services.Configure<ManagerMappingOptions>(configuration.GetSection(ManagerMappingOptions.SectionName));
        services.Configure<BitrixProcessingOptions>(configuration.GetSection(BitrixProcessingOptions.SectionName));

        var connectionString = configuration.GetConnectionString("Default")
            ?? "Data Source=Data/polyroute.db";

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddHttpClient("openai", (sp, client) =>
        {
            var ai = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AiOptions>>().Value.OpenAi;
            client.BaseAddress = new Uri($"{ai.BaseUrl.TrimEnd('/')}/");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ai.ApiKey);
            client.Timeout = TimeSpan.FromMinutes(2);
        });

        services.AddHttpClient("ollama", (sp, client) =>
        {
            var o = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AiOptions>>().Value.Ollama;
            client.BaseAddress = new Uri($"{o.BaseUrl.TrimEnd('/')}/");
            client.Timeout = TimeSpan.FromMinutes(5);
        });

        services.AddHttpClient("bitrix", client =>
        {
            client.Timeout = TimeSpan.FromMinutes(2);
        });

        services.AddScoped<IIncomingMessageRepository, IncomingMessageRepository>();
        services.AddSingleton<IAiClassifier, AiRoutingClassifier>();
        services.AddScoped<IBitrix24Client, Bitrix24Client>();
        services.AddSingleton<IManagerMapping, ManagerMapping>();
        services.AddScoped<IIncomingMessageIngestService, IncomingMessageIngestService>();
        services.AddScoped<IMessageQueueProcessor, MessageQueueProcessor>();

        services.AddHostedService<TelegramBotHostedService>();

        return services;
    }
}
