using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vorka.Backend.Data;
using Vorka.Shared.DTOs;
using Vorka.Shared.Models;

namespace Vorka.Backend.Controllers;

/// <summary>
/// Учёт рабочего времени: старт/стоп таймера, статистика
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TimeTrackController : ControllerBase
{
    private readonly AppDbContext _db;

    public TimeTrackController(AppDbContext db) => _db = db;

    private int UserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    /// <summary>
    /// Начать таймер для задачи
    /// </summary>
    [HttpPost("start/{taskId}")]
    public async Task<IActionResult> Start(int taskId)
    {
        // Проверяем, нет ли уже запущенного таймера
        var active = await _db.TimeTracks
            .FirstOrDefaultAsync(t => t.UserId == UserId && t.EndTime == null);

        if (active != null)
            return BadRequest(ApiResponse<string>.Error(
                "У вас уже есть запущенный таймер. Остановите его перед началом нового."));

        var track = new TimeTrack
        {
            UserId = UserId,
            TaskId = taskId,
            StartTime = DateTime.UtcNow
        };

        _db.TimeTracks.Add(track);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { track.Id, track.StartTime }));
    }

    /// <summary>
    /// Остановить активный таймер
    /// </summary>
    [HttpPost("stop")]
    public async Task<IActionResult> Stop()
    {
        var active = await _db.TimeTracks
            .FirstOrDefaultAsync(t => t.UserId == UserId && t.EndTime == null);

        if (active == null)
            return NotFound(ApiResponse<string>.Error("Нет активного таймера"));

        active.EndTime = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new
        {
            active.Id,
            active.StartTime,
            active.EndTime,
            DurationMinutes = active.DurationMinutes
        }));
    }

    /// <summary>
    /// Статистика по времени за период
    /// </summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int? userId)
    {
        var targetUserId = userId ?? UserId;
        var fromDate = from ?? DateTime.UtcNow.Date.AddDays(-7);
        var toDate = to ?? DateTime.UtcNow;

        var tracks = await _db.TimeTracks
            .Where(t => t.UserId == targetUserId &&
                        t.StartTime >= fromDate &&
                        t.StartTime <= toDate &&
                        t.EndTime != null)
            .Include(t => t.Task)
            .ToListAsync();

        var totalMinutes = tracks.Sum(t => t.DurationMinutes);
        var byTask = tracks
            .GroupBy(t => new { t.TaskId, t.Task?.Title })
            .Select(g => new
            {
                TaskId = g.Key.TaskId,
                TaskTitle = g.Key.Title,
                TotalMinutes = Math.Round(g.Sum(t => t.DurationMinutes), 1),
                SessionsCount = g.Count()
            })
            .OrderByDescending(x => x.TotalMinutes)
            .ToList();

        var byDay = tracks
            .GroupBy(t => t.StartTime.Date)
            .Select(g => new
            {
                Date = g.Key,
                TotalMinutes = Math.Round(g.Sum(t => t.DurationMinutes), 1)
            })
            .OrderBy(x => x.Date)
            .ToList();

        return Ok(ApiResponse<object>.Ok(new
        {
            TotalMinutes = Math.Round(totalMinutes, 1),
            TotalHours = Math.Round(totalMinutes / 60, 1),
            ByTask = byTask,
            ByDay = byDay
        }));
    }
}
