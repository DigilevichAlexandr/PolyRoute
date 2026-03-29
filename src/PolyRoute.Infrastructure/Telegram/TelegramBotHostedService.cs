using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PolyRoute.Application.Abstractions;
using PolyRoute.Application.Models;
using PolyRoute.Domain.Enums;
using PolyRoute.Infrastructure.Options;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace PolyRoute.Infrastructure.Telegram;

public sealed class TelegramBotHostedService : BackgroundService
{
    private readonly IOptionsMonitor<TelegramOptions> _options;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TelegramBotHostedService> _logger;

    public TelegramBotHostedService(
        IOptionsMonitor<TelegramOptions> options,
        IServiceScopeFactory scopeFactory,
        ILogger<TelegramBotHostedService> logger)
    {
        _options = options;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var o = _options.CurrentValue;
        if (!o.Enabled || string.IsNullOrWhiteSpace(o.BotToken))
        {
            _logger.LogInformation("Telegram отключён: Telegram:Enabled=false или пустой BotToken.");
            return;
        }

        var bot = new TelegramBotClient(o.BotToken);
        var receiverOptions = new ReceiverOptions { AllowedUpdates = [UpdateType.Message] };
        bot.StartReceiving(HandleUpdateAsync, HandlePollingErrorAsync, receiverOptions, stoppingToken);
        _logger.LogInformation("Telegram long polling запущен.");

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // остановка хоста
        }
    }

    private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
    {
        if (update.Message is not { } message || message.Text is not { } text)
            return;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var ingest = scope.ServiceProvider.GetRequiredService<IIncomingMessageIngestService>();

        try
        {
            var req = new EnqueueMessageRequest
            {
                Channel = MessageChannel.Telegram,
                ExternalId = message.MessageId.ToString(),
                SenderId = message.From?.Id.ToString() ?? "unknown",
                SenderName = $"{message.From?.FirstName} {message.From?.LastName}".Trim(),
                Text = text
            };
            var id = await ingest.EnqueueAsync(req, cancellationToken);
            await botClient.SendMessage(
                message.Chat.Id,
                $"Заявка принята (id {id}). Обрабатываем…",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при приёме Telegram-сообщения");
        }
    }

    private Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Ошибка long polling Telegram");
        return Task.CompletedTask;
    }
}
