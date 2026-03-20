using SQLite;
using Vorka.Mobile.Models;

namespace Vorka.Mobile.Services;

public class LocalDbService
{
    private SQLiteAsyncConnection? _db;
    private readonly string _dbPath;

    public LocalDbService()
    {
        _dbPath = Path.Combine(FileSystem.AppDataDirectory, "vorka.db3");
    }

    private async Task InitAsync()
    {
        if (_db != null) return;
        _db = new SQLiteAsyncConnection(_dbPath, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create);
        await _db.CreateTableAsync<LocalTask>();
        await _db.CreateTableAsync<LocalProject>();
        await _db.CreateTableAsync<LocalUser>();
        await _db.CreateTableAsync<LocalTeam>();
        await _db.CreateTableAsync<LocalDepartment>();
        await _db.CreateTableAsync<LocalCompany>();
        await _db.CreateTableAsync<LocalJoinRequest>();
        await _db.CreateTableAsync<LocalReward>();
        await _db.CreateTableAsync<LocalUserReward>();
        await _db.CreateTableAsync<LocalSubTask>();
        await _db.CreateTableAsync<LocalTimeTrack>();
        await _db.CreateTableAsync<LocalTaskComment>();
        await _db.CreateTableAsync<PendingOperation>();
    }

    // === Companies ===

    public async Task<LocalCompany?> GetCompanyAsync(int id)
    {
        await InitAsync();
        return await _db!.Table<LocalCompany>().FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<List<LocalCompany>> GetAllCompaniesAsync()
    {
        await InitAsync();
        return await _db!.Table<LocalCompany>().ToListAsync();
    }

    public async Task<int> SaveCompanyAsync(LocalCompany company)
    {
        await InitAsync();
        if (company.Id != 0) { await _db!.UpdateAsync(company); return company.Id; }
        return await _db!.InsertAsync(company);
    }

    public async Task<List<LocalUser>> GetUsersInCompanyAsync(int companyId)
    {
        await InitAsync();
        return await _db!.Table<LocalUser>().Where(u => u.CompanyId == companyId).ToListAsync();
    }

    // === Join Requests ===

    public async Task<List<LocalJoinRequest>> GetPendingRequestsForCompanyAsync(int companyId)
    {
        await InitAsync();
        return await _db!.Table<LocalJoinRequest>()
            .Where(r => r.CompanyId == companyId && r.Status == 0)
            .OrderByDescending(r => r.CreatedAt).ToListAsync();
    }

    public async Task<List<LocalJoinRequest>> GetRequestsByEmailAsync(string email)
    {
        await InitAsync();
        return await _db!.Table<LocalJoinRequest>()
            .Where(r => r.ApplicantEmail == email)
            .OrderByDescending(r => r.CreatedAt).ToListAsync();
    }

    public async Task<int> SaveJoinRequestAsync(LocalJoinRequest req)
    {
        await InitAsync();
        if (req.Id != 0) { await _db!.UpdateAsync(req); return req.Id; }
        return await _db!.InsertAsync(req);
    }

    // === Tasks ===

    public async Task<List<LocalTask>> GetTasksAsync(string? ownerEmail = null, int? companyId = null)
    {
        await InitAsync();
        var query = _db!.Table<LocalTask>();
        if (companyId.HasValue)
            query = query.Where(t => t.CompanyId == companyId.Value);
        else if (!string.IsNullOrEmpty(ownerEmail))
            query = query.Where(t => t.OwnerEmail == ownerEmail);
        return await query.OrderByDescending(t => t.CreatedAt).ToListAsync();
    }

    public async Task<List<LocalTask>> GetTasksByProjectAsync(int projectId)
    {
        await InitAsync();
        return await _db!.Table<LocalTask>().Where(t => t.ProjectId == projectId)
            .OrderByDescending(t => t.CreatedAt).ToListAsync();
    }

    public async Task<List<LocalTask>> GetTasksByDepartmentAsync(int departmentId)
    {
        await InitAsync();
        return await _db!.Table<LocalTask>().Where(t => t.DepartmentId == departmentId)
            .OrderByDescending(t => t.CreatedAt).ToListAsync();
    }

    public async Task<List<LocalTask>> GetTasksByTeamAsync(int teamId)
    {
        await InitAsync();
        return await _db!.Table<LocalTask>().Where(t => t.TeamId == teamId)
            .OrderByDescending(t => t.CreatedAt).ToListAsync();
    }

    public async Task<LocalTask?> GetTaskAsync(int id)
    {
        await InitAsync();
        return await _db!.Table<LocalTask>().FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<int> SaveTaskAsync(LocalTask task)
    {
        await InitAsync();
        task.UpdatedAt = DateTime.UtcNow;
        if (task.Id != 0) { await _db!.UpdateAsync(task); return task.Id; }
        return await _db!.InsertAsync(task);
    }

    public async Task DeleteTaskAsync(int id)
    {
        await InitAsync();
        await _db!.DeleteAsync<LocalTask>(id);
        // Clean up subtasks, comments, time tracks
        await _db!.ExecuteAsync("DELETE FROM SubTasks WHERE TaskId = ?", id);
        await _db!.ExecuteAsync("DELETE FROM TaskComments WHERE TaskId = ?", id);
        await _db!.ExecuteAsync("DELETE FROM TimeTracks WHERE TaskId = ?", id);
    }

    // === SubTasks ===

    public async Task<List<LocalSubTask>> GetSubTasksAsync(int taskId)
    {
        await InitAsync();
        return await _db!.Table<LocalSubTask>().Where(s => s.TaskId == taskId)
            .OrderBy(s => s.SortOrder).ToListAsync();
    }

    public async Task<int> SaveSubTaskAsync(LocalSubTask sub)
    {
        await InitAsync();
        if (sub.Id != 0) { await _db!.UpdateAsync(sub); return sub.Id; }
        return await _db!.InsertAsync(sub);
    }

    public async Task DeleteSubTaskAsync(int id)
    {
        await InitAsync();
        await _db!.DeleteAsync<LocalSubTask>(id);
    }

    // === Task Comments ===

    public async Task<List<LocalTaskComment>> GetTaskCommentsAsync(int taskId)
    {
        await InitAsync();
        return await _db!.Table<LocalTaskComment>().Where(c => c.TaskId == taskId)
            .OrderByDescending(c => c.CreatedAt).ToListAsync();
    }

    public async Task<int> SaveTaskCommentAsync(LocalTaskComment comment)
    {
        await InitAsync();
        if (comment.Id != 0) { await _db!.UpdateAsync(comment); return comment.Id; }
        return await _db!.InsertAsync(comment);
    }

    // === Time Tracking ===

    public async Task<LocalTimeTrack?> GetRunningTimeTrackAsync(string userEmail)
    {
        await InitAsync();
        return await _db!.Table<LocalTimeTrack>()
            .FirstOrDefaultAsync(t => t.UserEmail == userEmail && t.IsRunning);
    }

    public async Task<List<LocalTimeTrack>> GetTimeTracksForTaskAsync(int taskId)
    {
        await InitAsync();
        return await _db!.Table<LocalTimeTrack>().Where(t => t.TaskId == taskId)
            .OrderByDescending(t => t.StartTime).ToListAsync();
    }

    public async Task<List<LocalTimeTrack>> GetTimeTracksForUserAsync(string email, DateTime? since = null)
    {
        await InitAsync();
        var query = _db!.Table<LocalTimeTrack>().Where(t => t.UserEmail == email);
        if (since.HasValue)
            query = query.Where(t => t.StartTime >= since.Value);
        return await query.OrderByDescending(t => t.StartTime).ToListAsync();
    }

    public async Task<int> SaveTimeTrackAsync(LocalTimeTrack track)
    {
        await InitAsync();
        if (track.Id != 0) { await _db!.UpdateAsync(track); return track.Id; }
        return await _db!.InsertAsync(track);
    }

    public async Task StopTimeTrackAsync(string userEmail)
    {
        await InitAsync();
        var running = await GetRunningTimeTrackAsync(userEmail);
        if (running != null)
        {
            running.EndTime = DateTime.UtcNow;
            running.IsRunning = false;
            running.DurationMinutes = (int)(running.EndTime.Value - running.StartTime).TotalMinutes;
            await _db!.UpdateAsync(running);
        }
    }

    // === Rewards ===

    public async Task<List<LocalReward>> GetRewardsAsync(int? companyId = null, int? projectId = null)
    {
        await InitAsync();
        var query = _db!.Table<LocalReward>().Where(r => r.IsActive);
        if (projectId.HasValue)
            query = query.Where(r => r.ProjectId == projectId.Value);
        else if (companyId.HasValue)
            query = query.Where(r => r.CompanyId == companyId.Value);
        return await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
    }

    public async Task<LocalReward?> GetRewardAsync(int id)
    {
        await InitAsync();
        return await _db!.Table<LocalReward>().FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<int> SaveRewardAsync(LocalReward reward)
    {
        await InitAsync();
        if (reward.Id != 0) { await _db!.UpdateAsync(reward); return reward.Id; }
        return await _db!.InsertAsync(reward);
    }

    public async Task DeleteRewardAsync(int id)
    {
        await InitAsync();
        var reward = await GetRewardAsync(id);
        if (reward != null) { reward.IsActive = false; await _db!.UpdateAsync(reward); }
    }

    public async Task<List<LocalUserReward>> GetUserRewardsAsync(string email)
    {
        await InitAsync();
        return await _db!.Table<LocalUserReward>().Where(r => r.UserEmail == email)
            .OrderByDescending(r => r.GrantedAt).ToListAsync();
    }

    public async Task GrantRewardAsync(int rewardId, string userEmail, string userName, string grantedByEmail)
    {
        await InitAsync();
        var reward = await GetRewardAsync(rewardId);
        if (reward == null) return;

        await _db!.InsertAsync(new LocalUserReward
        {
            RewardId = rewardId,
            RewardName = reward.Name,
            UserEmail = userEmail,
            UserName = userName,
            PointsGranted = reward.BonusPoints,
            ExperienceGranted = reward.BonusExperience ?? 0,
            GrantedByEmail = grantedByEmail
        });

        // Update user rating & experience
        var user = await GetUserByEmailAsync(userEmail);
        if (user != null)
        {
            user.Rating += reward.BonusPoints;
            user.Experience += reward.BonusExperience ?? 0;
            await _db!.UpdateAsync(user);
        }
    }

    // === Projects ===

    public async Task<LocalProject?> GetProjectAsync(int id)
    {
        await InitAsync();
        return await _db!.Table<LocalProject>().FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<List<LocalProject>> GetProjectsAsync(string? ownerEmail = null, int? companyId = null)
    {
        await InitAsync();
        var query = _db!.Table<LocalProject>();
        if (companyId.HasValue)
            query = query.Where(p => p.CompanyId == companyId.Value);
        else if (!string.IsNullOrEmpty(ownerEmail))
            query = query.Where(p => p.OwnerEmail == ownerEmail);
        return await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
    }

    public async Task<int> SaveProjectAsync(LocalProject project)
    {
        await InitAsync();
        if (project.Id != 0) { await _db!.UpdateAsync(project); return project.Id; }
        return await _db!.InsertAsync(project);
    }

    public async Task DeleteProjectAsync(int id)
    {
        await InitAsync();
        await _db!.DeleteAsync<LocalProject>(id);
    }

    public async Task UpdateProjectStatsAsync(int projectId)
    {
        await InitAsync();
        var project = await _db!.Table<LocalProject>().FirstOrDefaultAsync(p => p.Id == projectId);
        if (project == null) return;
        var tasks = await GetTasksByProjectAsync(projectId);
        project.TasksCount = tasks.Count;
        project.CompletedTasksCount = tasks.Count(t => t.Status == (int)Vorka.Shared.Enums.VorkaTaskStatus.Completed);
        project.ProgressPercent = tasks.Count > 0 ? (int)tasks.Average(t => t.ProgressPercent) : 0;
        await _db!.UpdateAsync(project);
    }

    // === Teams ===

    public async Task<LocalTeam?> GetTeamAsync(int id)
    {
        await InitAsync();
        return await _db!.Table<LocalTeam>().FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<List<LocalTeam>> GetTeamsAsync(int? companyId = null)
    {
        await InitAsync();
        if (companyId.HasValue)
            return await _db!.Table<LocalTeam>().Where(t => t.CompanyId == companyId.Value).ToListAsync();
        return await _db!.Table<LocalTeam>().ToListAsync();
    }

    public async Task<int> SaveTeamAsync(LocalTeam team)
    {
        await InitAsync();
        if (team.Id != 0) { await _db!.UpdateAsync(team); return team.Id; }
        return await _db!.InsertAsync(team);
    }

    public async Task DeleteTeamAsync(int id)
    {
        await InitAsync();
        await _db!.DeleteAsync<LocalTeam>(id);
        // Unassign users from deleted team
        var users = await _db!.Table<LocalUser>().Where(u => u.TeamId == id).ToListAsync();
        foreach (var u in users) { u.TeamId = null; u.TeamName = null; await _db!.UpdateAsync(u); }
    }

    public async Task<List<LocalUser>> GetUsersInTeamAsync(int teamId)
    {
        await InitAsync();
        return await _db!.Table<LocalUser>().Where(u => u.TeamId == teamId).ToListAsync();
    }

    public async Task AssignUserToTeamAsync(string email, int teamId, string teamName)
    {
        await InitAsync();
        var user = await GetUserByEmailAsync(email);
        if (user != null)
        {
            user.TeamId = teamId;
            user.TeamName = teamName;
            // Auto-assign department from team
            var team = await GetTeamAsync(teamId);
            if (team?.DepartmentId != null)
            {
                var dept = await _db!.Table<LocalDepartment>()
                    .FirstOrDefaultAsync(d => d.Id == team.DepartmentId.Value);
                if (dept != null)
                {
                    user.DepartmentId = dept.Id;
                    user.DepartmentName = dept.Name;
                }
            }
            await _db!.UpdateAsync(user);
        }
    }

    public async Task RemoveUserFromTeamAsync(string email)
    {
        await InitAsync();
        var user = await GetUserByEmailAsync(email);
        if (user != null)
        {
            user.TeamId = null;
            user.TeamName = null;
            user.DepartmentId = null;
            user.DepartmentName = null;
            await _db!.UpdateAsync(user);
        }
    }

    public async Task AssignUserToDepartmentAsync(string email, int deptId, string deptName)
    {
        await InitAsync();
        var user = await GetUserByEmailAsync(email);
        if (user != null)
        {
            user.DepartmentId = deptId;
            user.DepartmentName = deptName;
            await _db!.UpdateAsync(user);
        }
    }

    public async Task ClearUserDepartmentAsync(string email)
    {
        await InitAsync();
        var user = await GetUserByEmailAsync(email);
        if (user != null)
        {
            user.DepartmentId = null;
            user.DepartmentName = null;
            await _db!.UpdateAsync(user);
        }
    }

    public async Task FireUserFromCompanyAsync(string email)
    {
        await InitAsync();
        var user = await GetUserByEmailAsync(email);
        if (user != null)
        {
            user.CompanyId = null;
            user.CompanyName = null;
            user.TeamId = null;
            user.TeamName = null;
            user.DepartmentId = null;
            user.DepartmentName = null;
            user.Role = 0; // Guest
            await _db!.UpdateAsync(user);
        }
    }

    public async Task<List<LocalTeam>> GetTeamsByDepartmentAsync(int departmentId)
    {
        await InitAsync();
        return await _db!.Table<LocalTeam>().Where(t => t.DepartmentId == departmentId).ToListAsync();
    }

    // === Departments ===

    public async Task<List<LocalDepartment>> GetDepartmentsAsync(int? companyId = null)
    {
        await InitAsync();
        if (companyId.HasValue)
            return await _db!.Table<LocalDepartment>().Where(d => d.CompanyId == companyId.Value).ToListAsync();
        return await _db!.Table<LocalDepartment>().ToListAsync();
    }

    public async Task<int> SaveDepartmentAsync(LocalDepartment dept)
    {
        await InitAsync();
        if (dept.Id != 0) { await _db!.UpdateAsync(dept); return dept.Id; }
        return await _db!.InsertAsync(dept);
    }

    public async Task DeleteDepartmentAsync(int id)
    {
        await InitAsync();
        // Cascade: delete teams in this department and unassign their users
        var teams = await GetTeamsByDepartmentAsync(id);
        foreach (var t in teams)
            await DeleteTeamAsync(t.Id);
        // Clear department from users directly assigned
        var users = await _db!.Table<LocalUser>().Where(u => u.DepartmentId == id).ToListAsync();
        foreach (var u in users)
        {
            u.DepartmentId = null;
            u.DepartmentName = null;
            await _db!.UpdateAsync(u);
        }
        await _db!.DeleteAsync<LocalDepartment>(id);
    }

    // === Users ===

    public async Task<LocalUser?> GetCurrentUserAsync()
    {
        await InitAsync();
        return await _db!.Table<LocalUser>().FirstOrDefaultAsync(u => u.IsLoggedIn);
    }

    public async Task<LocalUser?> GetUserByEmailAsync(string email)
    {
        await InitAsync();
        return await _db!.Table<LocalUser>().FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task SaveUserAsync(LocalUser user)
    {
        await InitAsync();
        var all = await _db!.Table<LocalUser>().ToListAsync();
        foreach (var u in all) { u.IsLoggedIn = false; await _db!.UpdateAsync(u); }

        var existing = await GetUserByEmailAsync(user.Email);
        if (existing != null)
        {
            existing.IsLoggedIn = true;
            existing.FullName = user.FullName;
            existing.Role = user.Role;
            existing.Rating = user.Rating;
            existing.Experience = user.Experience;
            existing.CompanyId = user.CompanyId;
            existing.CompanyName = user.CompanyName;
            existing.TeamId = user.TeamId;
            existing.TeamName = user.TeamName;
            existing.DepartmentId = user.DepartmentId;
            existing.DepartmentName = user.DepartmentName;
            existing.PlanType = user.PlanType;
            await _db!.UpdateAsync(existing);
        }
        else
        {
            user.IsLoggedIn = true;
            await _db!.InsertAsync(user);
        }
    }

    public async Task UpdateUserProfileAsync(LocalUser user)
    {
        await InitAsync();
        await _db!.UpdateAsync(user);
    }

    public async Task ChangeUserRoleAsync(string email, int newRole)
    {
        await InitAsync();
        var user = await GetUserByEmailAsync(email);
        if (user != null) { user.Role = newRole; await _db!.UpdateAsync(user); }
    }

    public async Task AcceptUserToCompanyAsync(string email, int companyId, string companyName)
    {
        await InitAsync();
        var user = await GetUserByEmailAsync(email);
        if (user != null)
        {
            user.CompanyId = companyId;
            user.CompanyName = companyName;
            user.Role = 1; // Employee
            await _db!.UpdateAsync(user);
        }
    }

    public async Task LogoutCurrentUserAsync()
    {
        await InitAsync();
        var user = await GetCurrentUserAsync();
        if (user != null) { user.IsLoggedIn = false; await _db!.UpdateAsync(user); }
    }

    // === Pending Operations ===

    public async Task<List<PendingOperation>> GetPendingOperationsAsync()
    {
        await InitAsync();
        return await _db!.Table<PendingOperation>().Where(o => !o.IsSynced).OrderBy(o => o.CreatedAt).ToListAsync();
    }

    public async Task AddPendingOperationAsync(PendingOperation op)
    {
        await InitAsync();
        await _db!.InsertAsync(op);
    }

    public async Task MarkOperationSyncedAsync(string id)
    {
        await InitAsync();
        var op = await _db!.Table<PendingOperation>().FirstOrDefaultAsync(o => o.OperationId == id);
        if (op != null) { op.IsSynced = true; await _db!.UpdateAsync(op); }
    }

    public async Task ClearSyncedOperationsAsync()
    {
        await InitAsync();
        await _db!.ExecuteAsync("DELETE FROM PendingOperation WHERE IsSynced = 1");
    }

    public async Task ClearAllAsync()
    {
        await InitAsync();
        await _db!.DeleteAllAsync<LocalTask>();
        await _db!.DeleteAllAsync<LocalProject>();
        await _db!.DeleteAllAsync<LocalUser>();
        await _db!.DeleteAllAsync<LocalTeam>();
        await _db!.DeleteAllAsync<LocalDepartment>();
        await _db!.DeleteAllAsync<LocalCompany>();
        await _db!.DeleteAllAsync<LocalJoinRequest>();
        await _db!.DeleteAllAsync<LocalReward>();
        await _db!.DeleteAllAsync<LocalUserReward>();
        await _db!.DeleteAllAsync<LocalSubTask>();
        await _db!.DeleteAllAsync<LocalTimeTrack>();
        await _db!.DeleteAllAsync<LocalTaskComment>();
        await _db!.DeleteAllAsync<PendingOperation>();
    }
}
