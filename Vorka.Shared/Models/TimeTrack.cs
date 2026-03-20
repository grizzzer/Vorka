namespace Vorka.Shared.Models;

/// <summary>
/// Запись учёта рабочего времени
/// </summary>
public class TimeTrack
{
    public int Id { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }
    public int TaskId { get; set; }
    public VorkaTask? Task { get; set; }

    /// <summary>Длительность в минутах</summary>
    public double DurationMinutes => EndTime.HasValue
        ? (EndTime.Value - StartTime).TotalMinutes
        : (DateTime.UtcNow - StartTime).TotalMinutes;
}
