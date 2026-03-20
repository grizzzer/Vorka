namespace Vorka.Shared.Models;

/// <summary>
/// Приглашение в компанию по токену/ссылке
/// </summary>
public class Invitation
{
    public int Id { get; set; }
    public string Token { get; set; } = Guid.NewGuid().ToString("N");
    public string Email { get; set; } = string.Empty;
    public bool IsUsed { get; set; } = false;

    public int CompanyId { get; set; }
    public Company? Company { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddDays(7);
}
