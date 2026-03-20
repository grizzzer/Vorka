using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vorka.Backend.Services;
using Vorka.Shared.DTOs;

namespace Vorka.Backend.Controllers;

/// <summary>
/// Таблица лидеров и рейтинг сотрудников
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeaderboardController : ControllerBase
{
    private readonly LeaderboardService _leaderboard;

    public LeaderboardController(LeaderboardService leaderboard) => _leaderboard = leaderboard;

    [HttpGet]
    public async Task<IActionResult> GetLeaderboard([FromQuery] int top = 50)
    {
        var companyIdStr = User.FindFirst("CompanyId")?.Value;
        if (string.IsNullOrEmpty(companyIdStr))
            return BadRequest(ApiResponse<string>.Error("Компания не найдена"));

        var entries = await _leaderboard.GetLeaderboardAsync(int.Parse(companyIdStr), top);
        return Ok(ApiResponse<List<LeaderboardEntryDto>>.Ok(entries));
    }
}
