using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Models;
using Vorka.Mobile.Services;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

[QueryProperty(nameof(TaskId), "taskId")]
public partial class TaskEditViewModel : BaseViewModel
{
    private readonly LocalDbService _localDb;

    public TaskEditViewModel(LocalDbService localDb) { _localDb = localDb; }

    [ObservableProperty] private int _taskId;
    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private int _selectedDifficulty;
    [ObservableProperty] private int _selectedStatus;
    [ObservableProperty] private int _points = 10;
    [ObservableProperty] private int _priority;
    [ObservableProperty] private int _progressPercent;
    [ObservableProperty] private DateTime _deadline = DateTime.Now.AddDays(7);
    [ObservableProperty] private int _selectedProjectIndex = -1;
    [ObservableProperty] private int _selectedAssigneeIndex = -1;
    [ObservableProperty] private int _selectedTeamIndex = -1;
    [ObservableProperty] private int _penaltyPoints;
    [ObservableProperty] private int _selectedRecurrence;
    [ObservableProperty] private bool _canEditAssignment;

    // SubTasks
    [ObservableProperty] private string _newSubTaskTitle = string.Empty;
    public ObservableCollection<LocalSubTask> SubTasks { get; } = new();

    // Comments
    [ObservableProperty] private string _newComment = string.Empty;
    public ObservableCollection<LocalTaskComment> Comments { get; } = new();

    // Time tracking
    [ObservableProperty] private bool _isTimerRunning;
    [ObservableProperty] private string _timerText = "00:00:00";
    [ObservableProperty] private int _totalTimeMinutes;

    public ObservableCollection<string> ProjectNames { get; } = new();
    public ObservableCollection<string> AssigneeNames { get; } = new();
    public ObservableCollection<string> TeamNames { get; } = new();
    private List<LocalProject> _projects = new();
    private List<LocalUser> _assignees = new();
    private List<LocalTeam> _teams = new();
    private LocalTask? _task;

    public List<string> DifficultyOptions { get; } = new()
    { "Тривиальная", "Лёгкая", "Средняя", "Сложная", "Критическая" };

    public List<string> StatusOptions { get; } = new()
    { "Создана", "Ожидает одобрения", "В работе", "Приостановлена", "На проверке", "Требует правок", "Завершена", "Отменена", "Просрочена" };

    public List<string> RecurrenceOptions { get; } = new()
    { "Одноразовая", "Ежедневная", "Еженедельная", "Раз в 2 недели", "Ежемесячная", "Ежеквартальная", "Ежегодная" };

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var user = await _localDb.GetCurrentUserAsync();
            if (user == null) return;

            var role = (UserRole)user.Role;
            CanEditAssignment = role >= UserRole.TeamLead;

            // Load projects for picker
            _projects = user.CompanyId > 0
                ? await _localDb.GetProjectsAsync(companyId: user.CompanyId)
                : await _localDb.GetProjectsAsync(user.Email);
            ProjectNames.Clear();
            ProjectNames.Add("Без проекта");
            foreach (var p in _projects) ProjectNames.Add(p.Name);

            // Load assignees (company members)
            if (user.CompanyId > 0)
            {
                _assignees = await _localDb.GetUsersInCompanyAsync(user.CompanyId!.Value);
                AssigneeNames.Clear();
                AssigneeNames.Add("Не назначен");
                foreach (var a in _assignees) AssigneeNames.Add(a.FullName);
            }

            // Load teams
            _teams = await _localDb.GetTeamsAsync(user.CompanyId);
            TeamNames.Clear();
            TeamNames.Add("Без команды");
            foreach (var t in _teams) TeamNames.Add(t.Name);

            // Load task data
            _task = await _localDb.GetTaskAsync(TaskId);
            if (_task != null)
            {
                Title = _task.Title;
                Description = _task.Description ?? string.Empty;
                SelectedDifficulty = _task.Difficulty;
                SelectedStatus = _task.Status;
                Points = _task.Points;
                Priority = _task.Priority;
                ProgressPercent = _task.ProgressPercent;
                Deadline = _task.Deadline?.ToLocalTime() ?? DateTime.Now.AddDays(7);
                PenaltyPoints = _task.PenaltyPoints ?? 0;
                SelectedRecurrence = _task.Recurrence;

                // Match project
                SelectedProjectIndex = 0;
                if (_task.ProjectId.HasValue)
                {
                    var idx = _projects.FindIndex(p => p.Id == _task.ProjectId.Value);
                    if (idx >= 0) SelectedProjectIndex = idx + 1;
                }

                // Match assignee
                SelectedAssigneeIndex = 0;
                if (!string.IsNullOrEmpty(_task.AssignedToName))
                {
                    var idx = _assignees.FindIndex(a => a.FullName == _task.AssignedToName);
                    if (idx >= 0) SelectedAssigneeIndex = idx + 1;
                }

                // Match team
                SelectedTeamIndex = 0;
                if (_task.TeamId.HasValue)
                {
                    var idx = _teams.FindIndex(t => t.Id == _task.TeamId.Value);
                    if (idx >= 0) SelectedTeamIndex = idx + 1;
                }

                // Load subtasks
                SubTasks.Clear();
                var subs = await _localDb.GetSubTasksAsync(_task.Id);
                foreach (var s in subs) SubTasks.Add(s);

                // Load comments
                Comments.Clear();
                var comments = await _localDb.GetTaskCommentsAsync(_task.Id);
                foreach (var c in comments) Comments.Add(c);

                // Time tracking
                var tracks = await _localDb.GetTimeTracksForTaskAsync(_task.Id);
                TotalTimeMinutes = tracks.Sum(t => t.DurationMinutes);
                var running = await _localDb.GetRunningTimeTrackAsync(user.Email);
                IsTimerRunning = running != null && running.TaskId == _task.Id;
            }
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Title)) { SetError("Введите название задачи"); return; }
        if (_task == null) return;

        _task.Title = Title;
        _task.Description = string.IsNullOrWhiteSpace(Description) ? null : Description;
        _task.Difficulty = SelectedDifficulty;
        _task.Status = SelectedStatus;
        _task.Points = Points;
        _task.Priority = Priority;
        _task.ProgressPercent = ProgressPercent;
        _task.Deadline = Deadline.ToUniversalTime();
        _task.PenaltyPoints = PenaltyPoints > 0 ? PenaltyPoints : null;
        _task.Recurrence = SelectedRecurrence;

        // Project binding
        if (SelectedProjectIndex > 0 && SelectedProjectIndex <= _projects.Count)
        {
            var proj = _projects[SelectedProjectIndex - 1];
            _task.ProjectId = proj.Id;
            _task.ProjectName = proj.Name;
        }
        else { _task.ProjectId = null; _task.ProjectName = null; }

        // Assignee
        if (SelectedAssigneeIndex > 0 && SelectedAssigneeIndex <= _assignees.Count)
        {
            var assignee = _assignees[SelectedAssigneeIndex - 1];
            _task.AssignedToId = assignee.Id;
            _task.AssignedToName = assignee.FullName;
        }

        // Team
        if (SelectedTeamIndex > 0 && SelectedTeamIndex <= _teams.Count)
        {
            var team = _teams[SelectedTeamIndex - 1];
            _task.TeamId = team.Id;
            _task.TeamName = team.Name;
        }
        else { _task.TeamId = null; _task.TeamName = null; }

        // Mark completed if status is Completed
        if (_task.Status == (int)VorkaTaskStatus.Completed && _task.CompletedAt == null)
            _task.CompletedAt = DateTime.UtcNow;

        await _localDb.SaveTaskAsync(_task);

        // Update project stats if project changed
        if (_task.ProjectId.HasValue)
            await _localDb.UpdateProjectStatsAsync(_task.ProjectId.Value);

        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task AddSubTaskAsync()
    {
        if (string.IsNullOrWhiteSpace(NewSubTaskTitle) || _task == null) return;
        var sub = new LocalSubTask
        {
            TaskId = _task.Id,
            Title = NewSubTaskTitle,
            SortOrder = SubTasks.Count
        };
        await _localDb.SaveSubTaskAsync(sub);
        SubTasks.Add(sub);
        NewSubTaskTitle = string.Empty;
    }

    [RelayCommand]
    private async Task ToggleSubTaskAsync(LocalSubTask sub)
    {
        sub.IsCompleted = !sub.IsCompleted;
        await _localDb.SaveSubTaskAsync(sub);

        // Update task progress based on subtasks
        if (_task != null && SubTasks.Count > 0)
        {
            _task.ProgressPercent = (int)(SubTasks.Count(s => s.IsCompleted) * 100.0 / SubTasks.Count);
            ProgressPercent = _task.ProgressPercent;
            await _localDb.SaveTaskAsync(_task);
        }
    }

    [RelayCommand]
    private async Task DeleteSubTaskAsync(LocalSubTask sub)
    {
        await _localDb.DeleteSubTaskAsync(sub.Id);
        SubTasks.Remove(sub);
    }

    [RelayCommand]
    private async Task AddCommentAsync()
    {
        if (string.IsNullOrWhiteSpace(NewComment) || _task == null) return;
        var user = await _localDb.GetCurrentUserAsync();
        if (user == null) return;

        var comment = new LocalTaskComment
        {
            TaskId = _task.Id,
            AuthorEmail = user.Email,
            AuthorName = user.FullName,
            Content = NewComment
        };
        await _localDb.SaveTaskCommentAsync(comment);
        Comments.Insert(0, comment);
        NewComment = string.Empty;
    }

    [RelayCommand]
    private async Task ToggleTimerAsync()
    {
        var user = await _localDb.GetCurrentUserAsync();
        if (user == null || _task == null) return;

        if (IsTimerRunning)
        {
            await _localDb.StopTimeTrackAsync(user.Email);
            IsTimerRunning = false;
            var tracks = await _localDb.GetTimeTracksForTaskAsync(_task.Id);
            TotalTimeMinutes = tracks.Sum(t => t.DurationMinutes);
        }
        else
        {
            // Stop any other running timer first
            await _localDb.StopTimeTrackAsync(user.Email);
            var track = new LocalTimeTrack
            {
                TaskId = _task.Id,
                TaskTitle = _task.Title,
                UserEmail = user.Email,
                StartTime = DateTime.UtcNow,
                IsRunning = true
            };
            await _localDb.SaveTimeTrackAsync(track);
            IsTimerRunning = true;

            // Update task status to InProgress if Created
            if (_task.Status == (int)VorkaTaskStatus.Created)
            {
                _task.Status = (int)VorkaTaskStatus.InProgress;
                _task.StartDate = DateTime.UtcNow;
                SelectedStatus = _task.Status;
                await _localDb.SaveTaskAsync(_task);
            }
        }
    }

    [RelayCommand]
    private async Task DeleteTaskAsync()
    {
        if (_task == null) return;
        bool confirm = await Shell.Current.DisplayAlert("Удаление", "Удалить задачу?", "Да", "Нет");
        if (!confirm) return;

        await _localDb.DeleteTaskAsync(_task.Id);
        await Shell.Current.GoToAsync("..");
    }
}
