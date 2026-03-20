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
/// Управление командами: создание, добавление участников, просмотр
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TeamsController : ControllerBase
{
    private readonly AppDbContext _db;

    public TeamsController(AppDbContext db) => _db = db;

    private int? CompanyId
    {
        get
        {
            var val = User.FindFirst("CompanyId")?.Value;
            return string.IsNullOrEmpty(val) ? null : int.Parse(val);
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetTeams()
    {
        if (!CompanyId.HasValue) return BadRequest(ApiResponse<string>.Error("Компания не найдена"));

        var teams = await _db.Teams
            .Where(t => t.CompanyId == CompanyId.Value)
            .Include(t => t.Leader)
            .Include(t => t.Members)
            .Include(t => t.Tasks)
            .Select(t => new TeamDto
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                LeaderId = t.LeaderId,
                LeaderName = t.Leader != null ? t.Leader.FullName : null,
                MembersCount = t.Members.Count,
                ActiveTasksCount = t.Tasks.Count(ta => ta.Status == VorkaTaskStatus.InProgress)
            })
            .ToListAsync();

        return Ok(ApiResponse<List<TeamDto>>.Ok(teams));
    }

    [HttpPost]
    public async Task<IActionResult> CreateTeam([FromBody] CreateTeamRequest request)
    {
        if (!CompanyId.HasValue) return BadRequest(ApiResponse<string>.Error("Компания не найдена"));

        var team = new Team
        {
            Name = request.Name,
            Description = request.Description,
            LeaderId = request.LeaderId,
            CompanyId = CompanyId.Value
        };

        _db.Teams.Add(team);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<TeamDto>.Ok(new TeamDto
        {
            Id = team.Id,
            Name = team.Name,
            Description = team.Description,
            LeaderId = team.LeaderId,
            MembersCount = 0,
            ActiveTasksCount = 0
        }));
    }

    /// <summary>
    /// Добавить пользователя в команду
    /// </summary>
    [HttpPost("{teamId}/members/{userId}")]
    public async Task<IActionResult> AddMember(int teamId, int userId)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return NotFound(ApiResponse<string>.Error("Пользователь не найден"));

        user.TeamId = teamId;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<string>.Ok("Пользователь добавлен в команду"));
    }

    /// <summary>
    /// Убрать пользователя из команды
    /// </summary>
    [HttpDelete("{teamId}/members/{userId}")]
    public async Task<IActionResult> RemoveMember(int teamId, int userId)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.TeamId == teamId);
        if (user == null) return NotFound(ApiResponse<string>.Error("Пользователь не найден в команде"));

        user.TeamId = null;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<string>.Ok("Пользователь убран из команды"));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTeam(int id)
    {
        var team = await _db.Teams.FindAsync(id);
        if (team == null) return NotFound(ApiResponse<string>.Error("Команда не найдена"));

        _db.Teams.Remove(team);
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<string>.Ok("Команда удалена"));
    }
}
