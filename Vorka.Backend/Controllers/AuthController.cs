using Microsoft.AspNetCore.Mvc;
using Vorka.Backend.Services;
using Vorka.Shared.DTOs;

namespace Vorka.Backend.Controllers;

/// <summary>
/// Контроллер аутентификации: регистрация, вход, обновление токенов
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService) => _authService = authService;

    /// <summary>
    /// Регистрация нового пользователя (опционально с созданием компании)
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var result = await _authService.RegisterAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Вход по email и паролю
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);
        return result.Success ? Ok(result) : Unauthorized(result);
    }

    /// <summary>
    /// Обновление access-токена по refresh-токену
    /// </summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        var result = await _authService.RefreshAsync(request);
        return result.Success ? Ok(result) : Unauthorized(result);
    }
}
