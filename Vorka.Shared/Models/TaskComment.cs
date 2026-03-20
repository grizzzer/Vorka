namespace Vorka.Shared.Models;

/// <summary>
/// Комментарий к задаче (текст, отчёт, заметка)
/// </summary>
public class TaskComment
{
    public int Id { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsReport { get; set; } = false;

    public int TaskId { get; set; }
    public VorkaTask? Task { get; set; }
    public int AuthorId { get; set; }
    public User? Author { get; set; }

    public List<TaskAttachment> Attachments { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
