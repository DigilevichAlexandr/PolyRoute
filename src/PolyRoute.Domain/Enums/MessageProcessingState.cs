namespace PolyRoute.Domain.Enums;

public enum MessageProcessingState
{
    /// <summary>Сообщение принято, ожидает классификации AI.</summary>
    Pending = 0,

    /// <summary>Классификация выполнена, ожидает отправки в Битрикс24.</summary>
    AwaitingBitrix = 1,

    /// <summary>Лид создан, комментарий добавлен.</summary>
    Completed = 2,

    /// <summary>Ошибка после исчерпания попыток.</summary>
    Failed = 3
}
