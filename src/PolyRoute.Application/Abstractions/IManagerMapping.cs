namespace PolyRoute.Application.Abstractions;

public interface IManagerMapping
{
    /// <summary>Возвращает ID пользователя Битрикс24 по ключу менеджера из AI.</summary>
    int ResolveBitrixUserId(string? assignedManagerKey);
}
