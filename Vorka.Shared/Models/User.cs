using Vorka.Shared.Enums;

namespace Vorka.Shared.Models;

/// <summary>
/// Пользователь системы (сотрудник компании)
/// </summary>
public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Specialization { get; set; }
    public string? Description { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public DateTime? Birthday { get; set; }
    public string? WorkSchedule { get; set; }
    public UserRole Role { get; set; } = UserRole.Employee;
    public int Rating { get; set; } = 0;
    public int Experience { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Внешние ключи
    public int? CompanyId { get; set; }
    public Company? Company { get; set; }
    public int? TeamId { get; set; }
    public Team? Team { get; set; }

    // Навигационные свойства
    public List<VorkaTask> AssignedTasks { get; set; } = new();
    public List<TimeTrack> TimeTracks { get; set; } = new();
    public List<TaskComment> Comments { get; set; } = new();

    /// <summary>Вычисляемый возраст</summary>
    public int? Age => Birthday.HasValue
        ? (int)((DateTime.UtcNow - Birthday.Value).TotalDays / 365.25)
        : null;
}
