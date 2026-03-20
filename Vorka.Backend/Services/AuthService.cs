using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Vorka.Backend.Data;
using Vorka.Shared.DTOs;
using Vorka.Shared.Enums;
using Vorka.Shared.Models;

namespace Vorka.Backend.Services;

/// <summary>
/// Сервис аутентификации: регистрация, вход, JWT-токены
/// </summary>
public class AuthService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    /// <summary>
    /// Регистрация нового пользователя (с опциональным созданием компании)
    /// </summary>
    public async Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request)
    {
        if (await _db.Users.AnyAsync(u => u.Email == request.Email))
            return ApiResponse<AuthResponse>.Error("Пользователь с таким email уже существует");

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = string.IsNullOrEmpty(request.CompanyName) ? UserRole.Employee : UserRole.Owner
        };

        // Создаём компанию, если указана
        if (!string.IsNullOrEmpty(request.CompanyName))
        {
            var company = new Company
            {
                Name = request.CompanyName,
                OwnerUserId = user.Email,
                FoundationDate = DateTime.UtcNow
            };
            _db.Companies.Add(company);
            await _db.SaveChangesAsync();

            user.CompanyId = company.Id;
            company.OwnerUserId = user.Id.ToString();
        }

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var tokens = GenerateTokens(user);
        return ApiResponse<AuthResponse>.Ok(tokens);
    }

    /// <summary>
    /// Вход по email + пароль
    /// </summary>
    public async Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request)
    {
        var user = await _db.Users
            .Include(u => u.Company)
            .Include(u => u.Team)
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return ApiResponse<AuthResponse>.Error("Неверный email или пароль");

        if (!user.IsActive)
            return ApiResponse<AuthResponse>.Error("Аккаунт деактивирован");

        var tokens = GenerateTokens(user);
        return ApiResponse<AuthResponse>.Ok(tokens);
    }

    /// <summary>
    /// Обновление Access-токена по Refresh-токену
    /// </summary>
    public async Task<ApiResponse<AuthResponse>> RefreshAsync(RefreshTokenRequest request)
    {
        var principal = ValidateToken(request.RefreshToken);
        if (principal == null)
            return ApiResponse<AuthResponse>.Error("Невалидный refresh-токен");

        var userId = int.Parse(principal.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var user = await _db.Users
            .Include(u => u.Company)
            .Include(u => u.Team)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null || !user.IsActive)
            return ApiResponse<AuthResponse>.Error("Пользователь не найден");

        return ApiResponse<AuthResponse>.Ok(GenerateTokens(user));
    }

    private AuthResponse GenerateTokens(User user)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Secret"] ?? "VorkaDefaultSecretKey_ChangeInProduction_2026!"));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiry = DateTime.UtcNow.AddHours(2);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("CompanyId", user.CompanyId?.ToString() ?? "")
        };

        var accessToken = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "Vorka",
            audience: _config["Jwt:Audience"] ?? "VorkaApp",
            claims: claims,
            expires: expiry,
            signingCredentials: creds);

        var refreshExpiry = DateTime.UtcNow.AddDays(30);
        var refreshClaims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new("token_type", "refresh")
        };
        var refreshToken = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "Vorka",
            audience: _config["Jwt:Audience"] ?? "VorkaApp",
            claims: refreshClaims,
            expires: refreshExpiry,
            signingCredentials: creds);

        var handler = new JwtSecurityTokenHandler();

        return new AuthResponse
        {
            AccessToken = handler.WriteToken(accessToken),
            RefreshToken = handler.WriteToken(refreshToken),
            ExpiresAt = expiry,
            User = new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                Specialization = user.Specialization,
                ProfilePictureUrl = user.ProfilePictureUrl,
                Role = user.Role,
                Rating = user.Rating,
                Experience = user.Experience,
                CompanyId = user.CompanyId,
                CompanyName = user.Company?.Name,
                TeamId = user.TeamId,
                TeamName = user.Team?.Name,
                Age = user.Age
            }
        };
    }

    private ClaimsPrincipal? ValidateToken(string token)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(
                _config["Jwt:Secret"] ?? "VorkaDefaultSecretKey_ChangeInProduction_2026!");
            return handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _config["Jwt:Issuer"] ?? "Vorka",
                ValidateAudience = true,
                ValidAudience = _config["Jwt:Audience"] ?? "VorkaApp",
                ValidateLifetime = true
            }, out _);
        }
        catch
        {
            return null;
        }
    }
}
