namespace Vorka.Shared.Models;

/// <summary>
/// Команда внутри компании
/// </summary>
public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }

    // Внешние ключи
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int? LeaderId { get; set; }
    public User? Leader { get; set; }

    // Навигация
    public List<User> Members { get; set; } = new();
    public List<VorkaTask> Tasks { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
