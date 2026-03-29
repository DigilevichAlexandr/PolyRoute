namespace PolyRoute.Application.Abstractions;

public interface IMessageQueueProcessor
{
    /// <summary>Обрабатывает очередь: классификация и синхронизация с Битрикс24.</summary>
    Task ProcessBatchAsync(CancellationToken cancellationToken = default);
}
