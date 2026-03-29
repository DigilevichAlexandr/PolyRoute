using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PolyRoute.Application.Abstractions;
using PolyRoute.Application.Models;
using PolyRoute.Application.Options;
using PolyRoute.Domain.Entities;
using PolyRoute.Domain.Enums;

namespace PolyRoute.Application.Services;

public sealed class MessageQueueProcessor : IMessageQueueProcessor
{
    private readonly IIncomingMessageRepository _repository;
    private readonly IAiClassifier _classifier;
    private readonly IBitrix24Client _bitrix24;
    private readonly IManagerMapping _managerMapping;
    private readonly BitrixProcessingOptions _bitrixOptions;
    private readonly ILogger<MessageQueueProcessor> _logger;

    public MessageQueueProcessor(
        IIncomingMessageRepository repository,
        IAiClassifier classifier,
        IBitrix24Client bitrix24,
        IManagerMapping managerMapping,
        IOptions<BitrixProcessingOptions> bitrixOptions,
        ILogger<MessageQueueProcessor> logger)
    {
        _repository = repository;
        _classifier = classifier;
        _bitrix24 = bitrix24;
        _managerMapping = managerMapping;
        _bitrixOptions = bitrixOptions.Value;
        _logger = logger;
    }

    public async Task ProcessBatchAsync(CancellationToken cancellationToken = default)
    {
        var batch = await _repository.GetPendingForProcessingAsync(_bitrixOptions.BatchSize, cancellationToken);
        foreach (var message in batch)
        {
            if (message.NextRetryAtUtc is { } next && next > DateTime.UtcNow)
                continue;

            try
            {
                if (message.State == MessageProcessingState.Pending)
                    await ClassifyAsync(message, cancellationToken);
                if (message.State == MessageProcessingState.AwaitingBitrix)
                    await SyncBitrixAsync(message, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка обработки сообщения {MessageId}", message.Id);
                await MarkFailedAsync(message, ex.Message, cancellationToken);
            }
        }
    }

    private async Task ClassifyAsync(IncomingMessage message, CancellationToken cancellationToken)
    {
        ClassificationResult result;
        try
        {
            result = await _classifier.ClassifyAsync(message.RawText, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI классификация не удалась для {MessageId}", message.Id);
            await MarkFailedAsync(message, $"AI: {ex.Message}", cancellationToken);
            return;
        }

        message.Category = result.Category;
        message.Urgency = result.Urgency;
        message.AssignedManagerKey = result.AssignedManager;
        message.ClassificationJson = result.RawJson;
        message.State = MessageProcessingState.AwaitingBitrix;
        message.LastError = null;
        await _repository.UpdateAsync(message, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Сообщение {MessageId} классифицировано: {Category}, срочность {Urgency}",
            message.Id, message.Category, message.Urgency);
    }

    private async Task SyncBitrixAsync(IncomingMessage message, CancellationToken cancellationToken)
    {
        var assignedId = _managerMapping.ResolveBitrixUserId(message.AssignedManagerKey);
        var title = $"[{message.Channel}] {message.Category} — {message.Urgency}";
        var description =
            $"Канал: {message.Channel}\nОтправитель: {message.SenderName ?? message.SenderId}\n" +
            $"Категория: {message.Category}\nСрочность: {message.Urgency}\nМенеджер (AI): {message.AssignedManagerKey}";

        try
        {
            var leadId = await _bitrix24.CreateLeadAsync(
                title,
                description,
                assignedId,
                _bitrixOptions.LeadSourceId,
                message.Id,
                cancellationToken);

            message.BitrixLeadId = leadId;

            var comment = $"Оригинал сообщения:\n{message.RawText}";
            await _bitrix24.AddLeadCommentAsync(leadId, comment, message.Id, cancellationToken);

            message.State = MessageProcessingState.Completed;
            message.LastError = null;
            message.RetryCount = 0;
            message.NextRetryAtUtc = null;
            await _repository.UpdateAsync(message, cancellationToken);
            await _repository.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Лид Битрикс24 {LeadId} создан для сообщения {MessageId}", leadId, message.Id);
        }
        catch (Exception ex)
        {
            await ScheduleBitrixRetryAsync(message, ex.Message, cancellationToken);
        }
    }

    private async Task ScheduleBitrixRetryAsync(IncomingMessage message, string error, CancellationToken cancellationToken)
    {
        message.RetryCount++;
        message.LastError = error;
        if (message.RetryCount >= _bitrixOptions.MaxRetries)
        {
            message.State = MessageProcessingState.Failed;
            message.NextRetryAtUtc = null;
            _logger.LogError("Битрикс24: исчерпаны попытки для сообщения {MessageId}", message.Id);
        }
        else
        {
            var delay = TimeSpan.FromSeconds(_bitrixOptions.RetryDelaySeconds * message.RetryCount);
            message.NextRetryAtUtc = DateTime.UtcNow.Add(delay);
            _logger.LogWarning("Битрикс24: повтор {Retry} для {MessageId} через {Delay}s: {Error}",
                message.RetryCount, message.Id, delay.TotalSeconds, error);
        }

        await _repository.UpdateAsync(message, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
    }

    private async Task MarkFailedAsync(IncomingMessage message, string error, CancellationToken cancellationToken)
    {
        message.State = MessageProcessingState.Failed;
        message.LastError = error;
        await _repository.UpdateAsync(message, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
    }
}
