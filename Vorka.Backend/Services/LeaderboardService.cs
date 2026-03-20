using Microsoft.EntityFrameworkCore;
using Vorka.Backend.Data;
using Vorka.Shared.DTOs;
using Vorka.Shared.Enums;

namespace Vorka.Backend.Services;

/// <summary>
/// Сервис рейтинга и таблицы лидеров
/// Формула: (Завершённые × 10) + (Вовремя × 20) + (Качество × 30) - (Просроченные × 15)
/// </summary>
public class LeaderboardService
{
    private readonly AppDbContext _db;

    public LeaderboardService(AppDbContext db) => _db = db;

    /// <summary>
    /// Получить таблицу лидеров для компании
    /// </summary>
    public async Task<List<LeaderboardEntryDto>> GetLeaderboardAsync(int companyId, int top = 50)
    {
        var users = await _db.Users
            .Where(u => u.CompanyId == companyId && u.IsActive)
            .Include(u => u.AssignedTasks)
            .ToListAsync();

        var entries = users.Select(u =>
        {
            var completed = u.AssignedTasks.Count(t => t.Status == VorkaTaskStatus.Completed);
            var onTime = u.AssignedTasks.Count(t =>
                t.Status == VorkaTaskStatus.Completed &&
                t.CompletedAt.HasValue && t.Deadline.HasValue &&
                t.CompletedAt <= t.Deadline);
            var overdue = u.AssignedTasks.Count(t => t.Status == VorkaTaskStatus.Overdue);

            var rating = (completed * 10) + (onTime * 20) - (overdue * 15) + u.Experience;

            return new LeaderboardEntryDto
            {
                UserId = u.Id,
                FullName = u.FullName,
                ProfilePictureUrl = u.ProfilePictureUrl,
                Rating = Math.Max(0, rating),
                Experience = u.Experience,
                CompletedTasks = completed
            };
        })
        .OrderByDescending(e => e.Rating)
        .Take(top)
        .ToList();

        for (int i = 0; i < entries.Count; i++)
            entries[i].Position = i + 1;

        return entries;
    }

    /// <summary>
    /// Пересчитать рейтинг пользователя и сохранить
    /// </summary>
    public async Task RecalculateUserRatingAsync(int userId)
    {
        var user = await _db.Users
            .Include(u => u.AssignedTasks)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return;

        var completed = user.AssignedTasks.Count(t => t.Status == VorkaTaskStatus.Completed);
        var onTime = user.AssignedTasks.Count(t =>
            t.Status == VorkaTaskStatus.Completed &&
            t.CompletedAt.HasValue && t.Deadline.HasValue &&
            t.CompletedAt <= t.Deadline);
        var overdue = user.AssignedTasks.Count(t => t.Status == VorkaTaskStatus.Overdue);

        user.Rating = Math.Max(0, (completed * 10) + (onTime * 20) - (overdue * 15));
        user.Experience = completed * 10;

        await _db.SaveChangesAsync();
    }
}
