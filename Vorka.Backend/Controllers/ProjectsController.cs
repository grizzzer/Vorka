using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vorka.Backend.Data;
using Vorka.Shared.DTOs;
using Vorka.Shared.Enums;
using Vorka.Shared.Models;

namespace Vorka.Backend.Controllers;

/// <summary>
/// CRUD-контроллер проектов
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProjectsController(AppDbContext db) => _db = db;

    private int? CompanyId
    {
        get
        {
            var val = User.FindFirst("CompanyId")?.Value;
            return string.IsNullOrEmpty(val) ? null : int.Parse(val);
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetProjects()
    {
        if (!CompanyId.HasValue) return BadRequest(ApiResponse<string>.Error("Компания не найдена"));

        var projects = await _db.Projects
            .Where(p => p.CompanyId == CompanyId.Value)
            .Include(p => p.Manager)
            .Include(p => p.Tasks)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new ProjectDto
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Deadline = p.Deadline,
                Status = p.Status,
                ProgressPercent = p.ProgressPercent,
                TasksCount = p.Tasks.Count,
                CompletedTasksCount = p.Tasks.Count(t => t.Status == VorkaTaskStatus.Completed),
                ManagerName = p.Manager != null ? p.Manager.FullName : null,
                CreatedAt = p.CreatedAt
            })
            .ToListAsync();

        return Ok(ApiResponse<List<ProjectDto>>.Ok(projects));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetProject(int id)
    {
        var project = await _db.Projects
            .Include(p => p.Manager)
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null) return NotFound(ApiResponse<string>.Error("Проект не найден"));

        return Ok(ApiResponse<ProjectDto>.Ok(new ProjectDto
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            Deadline = project.Deadline,
            Status = project.Status,
            ProgressPercent = project.ProgressPercent,
            TasksCount = project.Tasks.Count,
            CompletedTasksCount = project.Tasks.Count(t => t.Status == VorkaTaskStatus.Completed),
            ManagerName = project.Manager?.FullName,
            EstimatedTimeRemaining = project.EstimatedTimeRemaining,
            CreatedAt = project.CreatedAt
        }));
    }

    [HttpPost]
    public async Task<IActionResult> CreateProject([FromBody] CreateProjectRequest request)
    {
        if (!CompanyId.HasValue) return BadRequest(ApiResponse<string>.Error("Компания не найдена"));

        var project = new Project
        {
            Name = request.Name,
            Description = request.Description,
            Deadline = request.Deadline,
            ManagerId = request.ManagerId,
            CompanyId = CompanyId.Value
        };

        _db.Projects.Add(project);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetProject), new { id = project.Id },
            ApiResponse<ProjectDto>.Ok(new ProjectDto
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                Deadline = project.Deadline,
                Status = project.Status,
                ProgressPercent = 0,
                TasksCount = 0,
                CompletedTasksCount = 0,
                CreatedAt = project.CreatedAt
            }));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProject(int id, [FromBody] CreateProjectRequest request)
    {
        var project = await _db.Projects.FindAsync(id);
        if (project == null) return NotFound(ApiResponse<string>.Error("Проект не найден"));

        project.Name = request.Name;
        project.Description = request.Description;
        project.Deadline = request.Deadline;
        project.ManagerId = request.ManagerId;
        project.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<string>.Ok("Проект обновлён"));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProject(int id)
    {
        var project = await _db.Projects.FindAsync(id);
        if (project == null) return NotFound(ApiResponse<string>.Error("Проект не найден"));

        _db.Projects.Remove(project);
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<string>.Ok("Проект удалён"));
    }
}
