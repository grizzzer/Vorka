using Vorka.Shared.Enums;

namespace Vorka.Shared.Models;

/// <summary>
/// Задача — основная рабочая единица системы
/// </summary>
public class VorkaTask
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Medium;
    public VorkaTaskStatus Status { get; set; } = VorkaTaskStatus.Created;
    public int Points { get; set; } = 10;
    public int ProgressPercent { get; set; } = 0;
    public int Priority { get; set; } = 0;
    public TaskRecurrence Recurrence { get; set; } = TaskRecurrence.Once;
    public int? PenaltyPoints { get; set; }

    // Сроки
    public DateTime? StartDate { get; set; }
    public DateTime? Deadline { get; set; }
    public DateTime? CompletedAt { get; set; }

    // Внешние ключи
    public int ProjectId { get; set; }
    public Project? Project { get; set; }
    public int? AssignedToId { get; set; }
    public User? AssignedTo { get; set; }
    public int? TeamId { get; set; }
    public Team? Team { get; set; }
    public int? ParentTaskId { get; set; }
    public VorkaTask? ParentTask { get; set; }
    public int? CreatedById { get; set; }

    // Навигация
    public List<VorkaTask> SubTasks { get; set; } = new();
    public List<TaskComment> Comments { get; set; } = new();
    public List<TaskAttachment> Attachments { get; set; } = new();
    public List<TimeTrack> TimeTracks { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
