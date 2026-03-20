namespace Vorka.Shared.Enums;

/// <summary>
/// Тарифные планы для компаний
/// </summary>
public enum PlanType
{
    /// <summary>Бесплатный — до 4 человек, базовый функционал</summary>
    Free = 0,

    /// <summary>Профессиональный — от 5 человек, аналитика, чат, AI-помощник</summary>
    Professional = 1,

    /// <summary>Корпоративный — для крупных компаний, полный доступ</summary>
    Enterprise = 2
}
