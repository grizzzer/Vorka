using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vorka.Backend.Data;
using Vorka.Backend.Services;
using Vorka.Shared.DTOs;
using Vorka.Shared.Enums;
using Vorka.Shared.Models;

namespace Vorka.Backend.Controllers;

/// <summary>
/// CRUD-контроллер задач с фильтрацией по компании и правам доступа
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly LeaderboardService _leaderboard;

    public TasksController(AppDbContext db, LeaderboardService leaderboard)
    {
        _db = db;
        _leaderboard = leaderboard;
    }

    private int UserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    private int? CompanyId
    {
        get
        {
            var val = User.FindFirst("CompanyId")?.Value;
            return string.IsNullOrEmpty(val) ? null : int.Parse(val);
        }
    }

    /// <summary>
    /// Получить список задач (с фильтрацией, пагинацией, сортировкой)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetTasks(
        [FromQuery] int? projectId,
        [FromQuery] int? teamId,
        [FromQuery] int? assignedToId,
        [FromQuery] VorkaTaskStatus? status,
        [FromQuery] string? sortBy = "created",
        [FromQuery] bool desc = true,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var query = _db.Tasks
            .Include(t => t.Project)
            .Include(t => t.AssignedTo)
            .Include(t => t.Team)
            .AsQueryable();

        // Фильтрация по компании
        if (CompanyId.HasValue)
            query = query.Where(t => t.Project!.CompanyId == CompanyId.Value);

        // Фильтры
        if (projectId.HasValue) query = query.Where(t => t.ProjectId == projectId.Value);
        if (teamId.HasValue) query = query.Where(t => t.TeamId == teamId.Value);
        if (assignedToId.HasValue) query = query.Where(t => t.AssignedToId == assignedToId.Value);
        if (status.HasValue) query = query.Where(t => t.Status == status.Value);

        // Сортировка
        query = sortBy?.ToLower() switch
        {
            "deadline" => desc ? query.OrderByDescending(t => t.Deadline) : query.OrderBy(t => t.Deadline),
            "points" => desc ? query.OrderByDescending(t => t.Points) : query.OrderBy(t => t.Points),
            "priority" => desc ? query.OrderByDescending(t => t.Priority) : query.OrderBy(t => t.Priority),
            "progress" => desc ? query.OrderByDescending(t => t.ProgressPercent) : query.OrderBy(t => t.ProgressPercent),
            _ => desc ? query.OrderByDescending(t => t.CreatedAt) : query.OrderBy(t => t.CreatedAt)
        };

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TaskDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Difficulty = t.Difficulty,
                Status = t.Status,
                Points = t.Points,
                ProgressPercent = t.ProgressPercent,
                Priority = t.Priority,
                Recurrence = t.Recurrence,
                StartDate = t.StartDate,
                Deadline = t.Deadline,
                CompletedAt = t.CompletedAt,
                ProjectId = t.ProjectId,
                ProjectName = t.Project!.Name,
                AssignedToId = t.AssignedToId,
                AssignedToName = t.AssignedTo != null ? t.AssignedTo.FullName : null,
                TeamId = t.TeamId,
                TeamName = t.Team != null ? t.Team.Name : null,
                ParentTaskId = t.ParentTaskId,
                SubTasksCount = t.SubTasks.Count,
                CommentsCount = t.Comments.Count,
                AttachmentsCount = t.Attachments.Count,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync();

        return Ok(ApiResponse<PagedResult<TaskDto>>.Ok(new PagedResult<TaskDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        }));
    }

    /// <summary>
    /// Получить задачу по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetTask(int id)
    {
        var task = await _db.Tasks
            .Include(t => t.Project)
            .Include(t => t.AssignedTo)
            .Include(t => t.Team)
            .Include(t => t.SubTasks)
            .Include(t => t.Comments).ThenInclude(c => c.Author)
            .Include(t => t.Attachments)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null) return NotFound(ApiResponse<TaskDto>.Error("Задача не найдена"));

        return Ok(ApiResponse<TaskDto>.Ok(MapTask(task)));
    }

    /// <summary>
    /// Создать новую задачу
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateTask([FromBody] CreateTaskRequest request)
    {
        var task = new VorkaTask
        {
            Title = request.Title,
            Description = request.Description,
            Difficulty = request.Difficulty,
            Points = request.Points,
            Priority = request.Priority,
            Recurrence = request.Recurrence,
            StartDate = request.StartDate,
            Deadline = request.Deadline,
            ProjectId = request.ProjectId,
            AssignedToId = request.AssignedToId,
            TeamId = request.TeamId,
            ParentTaskId = request.ParentTaskId,
            PenaltyPoints = request.PenaltyPoints,
            CreatedById = UserId,
            Status = VorkaTaskStatus.Created
        };

        _db.Tasks.Add(task);
        await _db.SaveChangesAsync();

        // Уведомление исполнителю
        if (task.AssignedToId.HasValue)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = task.AssignedToId.Value,
                Title = "Новая задача",
                Message = $"Вам назначена задача: {task.Title}"
            });
            await _db.SaveChangesAsync();
        }

        return CreatedAtAction(nameof(GetTask), new { id = task.Id },
            ApiResponse<TaskDto>.Ok(MapTask(task)));
    }

    /// <summary>
    /// Обновить задачу
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTask(int id, [FromBody] UpdateTaskRequest request)
    {
        var task = await _db.Tasks.FindAsync(id);
        if (task == null) return NotFound(ApiResponse<TaskDto>.Error("Задача не найдена"));

        if (request.Title != null) task.Title = request.Title;
        if (request.Description != null) task.Description = request.Description;
        if (request.Difficulty.HasValue) task.Difficulty = request.Difficulty.Value;
        if (request.Status.HasValue)
        {
            task.Status = request.Status.Value;
            if (request.Status == VorkaTaskStatus.Completed)
            {
                task.CompletedAt = DateTime.UtcNow;
                task.ProgressPercent = 100;
                // Пересчёт рейтинга исполнителя
                if (task.AssignedToId.HasValue)
                    await _leaderboard.RecalculateUserRatingAsync(task.AssignedToId.Value);
            }
        }
        if (request.ProgressPercent.HasValue) task.ProgressPercent = request.ProgressPercent.Value;
        if (request.Priority.HasValue) task.Priority = request.Priority.Value;
        if (request.Deadline.HasValue) task.Deadline = request.Deadline.Value;
        if (request.AssignedToId.HasValue) task.AssignedToId = request.AssignedToId.Value;
        if (request.TeamId.HasValue) task.TeamId = request.TeamId.Value;

        task.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<TaskDto>.Ok(MapTask(task)));
    }

    /// <summary>
    /// Удалить задачу
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTask(int id)
    {
        var task = await _db.Tasks.FindAsync(id);
        if (task == null) return NotFound(ApiResponse<string>.Error("Задача не найдена"));

        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<string>.Ok("Задача удалена"));
    }

    private static TaskDto MapTask(VorkaTask t) => new()
    {
        Id = t.Id,
        Title = t.Title,
        Description = t.Description,
        Difficulty = t.Difficulty,
        Status = t.Status,
        Points = t.Points,
        ProgressPercent = t.ProgressPercent,
        Priority = t.Priority,
        Recurrence = t.Recurrence,
        StartDate = t.StartDate,
        Deadline = t.Deadline,
        CompletedAt = t.CompletedAt,
        ProjectId = t.ProjectId,
        ProjectName = t.Project?.Name,
        AssignedToId = t.AssignedToId,
        AssignedToName = t.AssignedTo?.FullName,
        TeamId = t.TeamId,
        TeamName = t.Team?.Name,
        ParentTaskId = t.ParentTaskId,
        SubTasksCount = t.SubTasks?.Count ?? 0,
        CommentsCount = t.Comments?.Count ?? 0,
        AttachmentsCount = t.Attachments?.Count ?? 0,
        CreatedAt = t.CreatedAt
    };
}
