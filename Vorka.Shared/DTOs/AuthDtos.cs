using Vorka.Shared.Enums;

namespace Vorka.Shared.DTOs;

// ===== Аутентификация =====

public class RegisterRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
}

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserDto User { get; set; } = null!;
}

public class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

// ===== Пользователь =====

public class UserDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; }  = string.Empty;
    public string? Phone { get; set; }
    public string? Specialization { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public UserRole Role { get; set; }
    public int Rating { get; set; }
    public int Experience { get; set; }
    public int? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public int? TeamId { get; set; }
    public string? TeamName { get; set; }
    public int? Age { get; set; }
}

public class UpdateProfileRequest
{
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? Specialization { get; set; }
    public string? Description { get; set; }
    public string? Address { get; set; }
    public string? WorkSchedule { get; set; }
    public DateTime? Birthday { get; set; }
}

// ===== Задачи =====

public class TaskDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public VorkaTaskStatus Status { get; set; }
    public int Points { get; set; }
    public int ProgressPercent { get; set; }
    public int Priority { get; set; }
    public TaskRecurrence Recurrence { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? Deadline { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public int? AssignedToId { get; set; }
    public string? AssignedToName { get; set; }
    public int? TeamId { get; set; }
    public string? TeamName { get; set; }
    public int? ParentTaskId { get; set; }
    public int SubTasksCount { get; set; }
    public int CommentsCount { get; set; }
    public int AttachmentsCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateTaskRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Medium;
    public int Points { get; set; } = 10;
    public int Priority { get; set; } = 0;
    public TaskRecurrence Recurrence { get; set; } = TaskRecurrence.Once;
    public DateTime? StartDate { get; set; }
    public DateTime? Deadline { get; set; }
    public int ProjectId { get; set; }
    public int? AssignedToId { get; set; }
    public int? TeamId { get; set; }
    public int? ParentTaskId { get; set; }
    public int? PenaltyPoints { get; set; }
}

public class UpdateTaskRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public DifficultyLevel? Difficulty { get; set; }
    public VorkaTaskStatus? Status { get; set; }
    public int? ProgressPercent { get; set; }
    public int? Priority { get; set; }
    public DateTime? Deadline { get; set; }
    public int? AssignedToId { get; set; }
    public int? TeamId { get; set; }
}

// ===== Проекты =====

public class ProjectDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? Deadline { get; set; }
    public VorkaTaskStatus Status { get; set; }
    public int ProgressPercent { get; set; }
    public int TasksCount { get; set; }
    public int CompletedTasksCount { get; set; }
    public string? ManagerName { get; set; }
    public TimeSpan? EstimatedTimeRemaining { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateProjectRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? Deadline { get; set; }
    public int? ManagerId { get; set; }
}

// ===== Команды =====

public class TeamDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? LeaderId { get; set; }
    public string? LeaderName { get; set; }
    public int MembersCount { get; set; }
    public int ActiveTasksCount { get; set; }
}

public class CreateTeamRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? LeaderId { get; set; }
}

// ===== Рейтинг =====

public class LeaderboardEntryDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? ProfilePictureUrl { get; set; }
    public int Rating { get; set; }
    public int Experience { get; set; }
    public int CompletedTasks { get; set; }
    public int Position { get; set; }
}

// ===== Синхронизация =====

public class SyncPushRequest
{
    public string DeviceId { get; set; } = string.Empty;
    public DateTime LastSyncTime { get; set; }
    public List<SyncOperationDto> Operations { get; set; } = new();
}

public class SyncOperationDto
{
    public string Id { get; set; } = string.Empty;
    public string OperationType { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string DataJson { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class SyncPullResponse
{
    public DateTime ServerTime { get; set; } = DateTime.UtcNow;
    public List<SyncOperationDto> Operations { get; set; } = new();
    public int ConflictsCount { get; set; }
}

// ===== Общие =====

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }

    public static ApiResponse<T> Ok(T data, string? message = null) =>
        new() { Success = true, Data = data, Message = message };

    public static ApiResponse<T> Error(string message) =>
        new() { Success = false, Message = message };
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
