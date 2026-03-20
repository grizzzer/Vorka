using Vorka.Shared.Enums;

namespace Vorka.Shared.Models;

/// <summary>
/// Компания — основная единица мультитенантности
/// </summary>
public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? ZipCode { get; set; }
    public PlanType PlanType { get; set; } = PlanType.Free;
    public DateTime FoundationDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Навигационные свойства
    public List<User> Users { get; set; } = new();
    public List<Team> Teams { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
}
