using Vorka.Shared.Enums;

namespace Vorka.Shared.Models;

/// <summary>
/// Проект компании — объединяет задачи
/// </summary>
public class Project
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? Deadline { get; set; }
    public VorkaTaskStatus Status { get; set; } = VorkaTaskStatus.Created;
    public int ProgressPercent { get; set; } = 0;

    // Внешние ключи
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int? ManagerId { get; set; }
    public User? Manager { get; set; }

    // Навигация
    public List<VorkaTask> Tasks { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Оценка оставшегося времени на основе текущей скорости прогресса
    /// </summary>
    public TimeSpan? EstimatedTimeRemaining
    {
        get
        {
            if (ProgressPercent <= 0 || ProgressPercent >= 100) return null;
            var elapsed = DateTime.UtcNow - CreatedAt;
            var rate = ProgressPercent / elapsed.TotalHours;
            if (rate <= 0) return null;
            var hoursRemaining = (100 - ProgressPercent) / rate;
            return TimeSpan.FromHours(hoursRemaining);
        }
    }
}
