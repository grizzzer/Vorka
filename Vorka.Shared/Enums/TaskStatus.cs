namespace Vorka.Shared.Enums;

/// <summary>
/// Статусы жизненного цикла задачи
/// </summary>
public enum VorkaTaskStatus
{
    /// <summary>Создана, но ещё не взята в работу</summary>
    Created = 0,

    /// <summary>Ожидает одобрения менеджера</summary>
    PendingApproval = 1,

    /// <summary>Активно выполняется</summary>
    InProgress = 2,

    /// <summary>На паузе</summary>
    Paused = 3,

    /// <summary>Отправлена на проверку</summary>
    UnderReview = 4,

    /// <summary>Требует доработки</summary>
    NeedsRevision = 5,

    /// <summary>Выполнена успешно</summary>
    Completed = 6,

    /// <summary>Отменена</summary>
    Cancelled = 7,

    /// <summary>Просрочена</summary>
    Overdue = 8
}
