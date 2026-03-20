using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Vorka.Shared.DTOs;

namespace Vorka.Mobile.Services;

/// <summary>
/// HTTP-клиент для работы с Vorka Backend API.
/// Поддерживает авторизацию по JWT, автообновление токенов.
/// </summary>
public class ApiService
{
    private HttpClient _http;
    private readonly SettingsService _settings;
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public ApiService(SettingsService settings)
    {
        _settings = settings;
        _http = CreateClient();
    }

    private HttpClient CreateClient()
    {
        var handler = new HttpClientHandler();
        // Allow self-signed certs for local dev
        handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
        var client = new HttpClient(handler);
        try { client.BaseAddress = new Uri(_settings.ServerUrl); } catch { }
        return client;
    }

    public void UpdateBaseUrl()
    {
        // BaseAddress can only be set once, so recreate the client
        _http = CreateClient();
    }

    private async Task EnsureAuthHeaderAsync()
    {
        var token = await SecureStorage.GetAsync("access_token");
        if (!string.IsNullOrEmpty(token))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    // === Auth ===

    public async Task<ApiResponse<AuthResponse>?> RegisterAsync(RegisterRequest request)
    {
        var response = await _http.PostAsJsonAsync("api/auth/register", request, _jsonOptions);
        return await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(_jsonOptions);
    }

    public async Task<ApiResponse<AuthResponse>?> LoginAsync(LoginRequest request)
    {
        var response = await _http.PostAsJsonAsync("api/auth/login", request, _jsonOptions);
        return await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(_jsonOptions);
    }

    public async Task SaveTokensAsync(AuthResponse auth)
    {
        await SecureStorage.SetAsync("access_token", auth.AccessToken);
        await SecureStorage.SetAsync("refresh_token", auth.RefreshToken);
    }

    public async Task ClearTokensAsync()
    {
        SecureStorage.Remove("access_token");
        SecureStorage.Remove("refresh_token");
    }

    // === Tasks ===

    public async Task<ApiResponse<PagedResult<TaskDto>>?> GetTasksAsync(
        int? projectId = null, int? teamId = null, int? assignedToId = null,
        string? sortBy = null, bool desc = true, int page = 1, int pageSize = 20)
    {
        await EnsureAuthHeaderAsync();
        var query = $"api/tasks?page={page}&pageSize={pageSize}&desc={desc}";
        if (projectId.HasValue) query += $"&projectId={projectId}";
        if (teamId.HasValue) query += $"&teamId={teamId}";
        if (assignedToId.HasValue) query += $"&assignedToId={assignedToId}";
        if (!string.IsNullOrEmpty(sortBy)) query += $"&sortBy={sortBy}";

        var response = await _http.GetAsync(query);
        return await response.Content.ReadFromJsonAsync<ApiResponse<PagedResult<TaskDto>>>(_jsonOptions);
    }

    public async Task<ApiResponse<TaskDto>?> GetTaskAsync(int id)
    {
        await EnsureAuthHeaderAsync();
        var response = await _http.GetAsync($"api/tasks/{id}");
        return await response.Content.ReadFromJsonAsync<ApiResponse<TaskDto>>(_jsonOptions);
    }

    public async Task<ApiResponse<TaskDto>?> CreateTaskAsync(CreateTaskRequest request)
    {
        await EnsureAuthHeaderAsync();
        var response = await _http.PostAsJsonAsync("api/tasks", request, _jsonOptions);
        return await response.Content.ReadFromJsonAsync<ApiResponse<TaskDto>>(_jsonOptions);
    }

    public async Task<ApiResponse<TaskDto>?> UpdateTaskAsync(int id, UpdateTaskRequest request)
    {
        await EnsureAuthHeaderAsync();
        var response = await _http.PutAsJsonAsync($"api/tasks/{id}", request, _jsonOptions);
        return await response.Content.ReadFromJsonAsync<ApiResponse<TaskDto>>(_jsonOptions);
    }

    // === Projects ===

    public async Task<ApiResponse<List<ProjectDto>>?> GetProjectsAsync()
    {
        await EnsureAuthHeaderAsync();
        var response = await _http.GetAsync("api/projects");
        return await response.Content.ReadFromJsonAsync<ApiResponse<List<ProjectDto>>>(_jsonOptions);
    }

    public async Task<ApiResponse<ProjectDto>?> CreateProjectAsync(CreateProjectRequest request)
    {
        await EnsureAuthHeaderAsync();
        var response = await _http.PostAsJsonAsync("api/projects", request, _jsonOptions);
        return await response.Content.ReadFromJsonAsync<ApiResponse<ProjectDto>>(_jsonOptions);
    }

    // === Teams ===

    public async Task<ApiResponse<List<TeamDto>>?> GetTeamsAsync()
    {
        await EnsureAuthHeaderAsync();
        var response = await _http.GetAsync("api/teams");
        return await response.Content.ReadFromJsonAsync<ApiResponse<List<TeamDto>>>(_jsonOptions);
    }

    // === Leaderboard ===

    public async Task<ApiResponse<List<LeaderboardEntryDto>>?> GetLeaderboardAsync(int top = 50)
    {
        await EnsureAuthHeaderAsync();
        var response = await _http.GetAsync($"api/leaderboard?top={top}");
        return await response.Content.ReadFromJsonAsync<ApiResponse<List<LeaderboardEntryDto>>>(_jsonOptions);
    }

    // === TimeTrack ===

    public async Task<ApiResponse<object>?> StartTimerAsync(int taskId)
    {
        await EnsureAuthHeaderAsync();
        var response = await _http.PostAsync($"api/timetrack/start/{taskId}", null);
        return await response.Content.ReadFromJsonAsync<ApiResponse<object>>(_jsonOptions);
    }

    public async Task<ApiResponse<object>?> StopTimerAsync()
    {
        await EnsureAuthHeaderAsync();
        var response = await _http.PostAsync("api/timetrack/stop", null);
        return await response.Content.ReadFromJsonAsync<ApiResponse<object>>(_jsonOptions);
    }

    // === Sync ===

    public async Task<ApiResponse<object>?> SyncPushAsync(SyncPushRequest request)
    {
        await EnsureAuthHeaderAsync();
        var response = await _http.PostAsJsonAsync("api/sync/push", request, _jsonOptions);
        return await response.Content.ReadFromJsonAsync<ApiResponse<object>>(_jsonOptions);
    }

    public async Task<ApiResponse<SyncPullResponse>?> SyncPullAsync(SyncPushRequest request)
    {
        await EnsureAuthHeaderAsync();
        var response = await _http.PostAsJsonAsync("api/sync/pull", request, _jsonOptions);
        return await response.Content.ReadFromJsonAsync<ApiResponse<SyncPullResponse>>(_jsonOptions);
    }

    // === Health ===

    public async Task<bool> IsServerAvailableAsync()
    {
        try
        {
            var response = await _http.GetAsync("health");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
