namespace Vorka.Shared.Models;

/// <summary>
/// Вложение к задаче или комментарию (фото, документ, аудио, видео)
/// </summary>
public class TaskAttachment
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }

    public int? TaskId { get; set; }
    public VorkaTask? Task { get; set; }
    public int? CommentId { get; set; }
    public TaskComment? Comment { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
