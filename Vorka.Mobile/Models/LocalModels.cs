using SQLite;

namespace Vorka.Mobile.Models;

[Table("Tasks")]
public class LocalTask
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int? ServerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Difficulty { get; set; }
    public int Status { get; set; }
    public int Points { get; set; } = 10;
    public int ProgressPercent { get; set; }
    public int Priority { get; set; }
    public int Recurrence { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? Deadline { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int? ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public int? AssignedToId { get; set; }
    public string? AssignedToName { get; set; }
    public int? TeamId { get; set; }
    public string? TeamName { get; set; }
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int? CompanyId { get; set; }
    public int? ParentTaskId { get; set; }
    public int? PenaltyPoints { get; set; }
    public string OwnerEmail { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

[Table("Projects")]
public class LocalProject
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int? ServerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? Deadline { get; set; }
    public int Status { get; set; }
    public int ProgressPercent { get; set; }
    public int TasksCount { get; set; }
    public int CompletedTasksCount { get; set; }
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int? CompanyId { get; set; }
    public string OwnerEmail { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("Users")]
public class LocalUser
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int? ServerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Specialization { get; set; }
    public string? Description { get; set; }
    public string? WorkSchedule { get; set; }
    public string? AvatarPath { get; set; }
    public int Role { get; set; }
    public int Rating { get; set; }
    public int Experience { get; set; }
    public int? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public int? TeamId { get; set; }
    public string? TeamName { get; set; }
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int PlanType { get; set; }
    public bool IsLoggedIn { get; set; } = true;
}

[Table("Teams")]
public class LocalTeam
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int? ServerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int MembersCount { get; set; }
    public int? LeaderId { get; set; }
    public string? LeaderName { get; set; }
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int? CompanyId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("Departments")]
public class LocalDepartment
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int? ServerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? ManagerId { get; set; }
    public string? ManagerName { get; set; }
    public int? CompanyId { get; set; }
    public string OwnerEmail { get; set; } = string.Empty;
}

[Table("Companies")]
public class LocalCompany
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int? ServerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FounderEmail { get; set; } = string.Empty;
    public int PlanType { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("JoinRequests")]
public class LocalJoinRequest
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string ApplicantEmail { get; set; } = string.Empty;
    public string ApplicantName { get; set; } = string.Empty;
    public string? Message { get; set; }
    public int Status { get; set; } // 0=Pending, 1=Accepted, 2=Rejected
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("Rewards")]
public class LocalReward
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int BonusPoints { get; set; }
    public int? BonusExperience { get; set; }
    public int ConditionType { get; set; } // 0=ManualGrant, 1=TopPosition, 2=MetricThreshold, 3=TaskCompletion
    public int? ConditionValue { get; set; } // e.g. top N, or threshold value
    public int? ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public int? CompanyId { get; set; }
    public string CreatedByEmail { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("UserRewards")]
public class LocalUserReward
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int RewardId { get; set; }
    public string RewardName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public int PointsGranted { get; set; }
    public int ExperienceGranted { get; set; }
    public string? GrantedByEmail { get; set; }
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
}

[Table("SubTasks")]
public class LocalSubTask
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("TimeTracks")]
public class LocalTimeTrack
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int TaskId { get; set; }
    public string TaskTitle { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public bool IsRunning { get; set; }
}

[Table("TaskComments")]
public class LocalTaskComment
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int TaskId { get; set; }
    public string AuthorEmail { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsReport { get; set; }
    public string? AttachmentPath { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("PendingOperation")]
public class PendingOperation
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string OperationId { get; set; } = Guid.NewGuid().ToString();
    public string OperationType { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string DataJson { get; set; } = string.Empty;
    public bool IsSynced { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
