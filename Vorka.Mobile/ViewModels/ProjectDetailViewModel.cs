using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Models;
using Vorka.Mobile.Services;
using Vorka.Shared.DTOs;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

[QueryProperty(nameof(ProjectId), "projectId")]
public partial class ProjectDetailViewModel : BaseViewModel
{
    private readonly LocalDbService _localDb;

    public ProjectDetailViewModel(LocalDbService localDb) { _localDb = localDb; }

    [ObservableProperty] private int _projectId;
    [ObservableProperty] private string _projectName = string.Empty;
    [ObservableProperty] private string _projectDescription = string.Empty;
    [ObservableProperty] private int _progressPercent;
    [ObservableProperty] private int _tasksCount;
    [ObservableProperty] private int _completedTasksCount;
    [ObservableProperty] private string _deadlineText = string.Empty;
    [ObservableProperty] private string _statusText = string.Empty;
    [ObservableProperty] private string _estimatedTimeText = string.Empty;
    [ObservableProperty] private bool _canManage;
    [ObservableProperty] private bool _isEditing;
    [ObservableProperty] private string _editName = string.Empty;
    [ObservableProperty] private string _editDescription = string.Empty;
    [ObservableProperty] private DateTime _editDeadline = DateTime.Now.AddMonths(1);

    public ObservableCollection<TaskDto> Tasks { get; } = new();
    public ObservableCollection<LocalReward> Rewards { get; } = new();

    private LocalProject? _project;

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var user = await _localDb.GetCurrentUserAsync();
            if (user == null) return;

            CanManage = (UserRole)user.Role >= UserRole.Manager;

            _project = await _localDb.GetProjectAsync(ProjectId);
            if (_project == null) return;

            ProjectName = _project.Name;
            ProjectDescription = _project.Description ?? string.Empty;
            EditName = _project.Name;
            EditDescription = _project.Description ?? string.Empty;
            EditDeadline = _project.Deadline?.ToLocalTime() ?? DateTime.Now.AddMonths(1);

            DeadlineText = _project.Deadline?.ToLocalTime().ToString("dd.MM.yyyy") ?? "Не установлен";
            StatusText = ((VorkaTaskStatus)_project.Status) switch
            {
                VorkaTaskStatus.Created => "Создан",
                VorkaTaskStatus.InProgress => "В работе",
                VorkaTaskStatus.Completed => "Завершён",
                _ => "Активный"
            };

            // Load tasks
            await _localDb.UpdateProjectStatsAsync(ProjectId);
            _project = await _localDb.GetProjectAsync(ProjectId);

            TasksCount = _project!.TasksCount;
            CompletedTasksCount = _project.CompletedTasksCount;
            ProgressPercent = _project.ProgressPercent;

            // Estimated time based on velocity
            if (TasksCount > 0 && CompletedTasksCount > 0 && CompletedTasksCount < TasksCount)
            {
                var daysSinceCreation = (DateTime.UtcNow - _project.CreatedAt).TotalDays;
                if (daysSinceCreation > 0)
                {
                    var velocity = CompletedTasksCount / daysSinceCreation;
                    var remaining = (TasksCount - CompletedTasksCount) / velocity;
                    EstimatedTimeText = $"~{(int)remaining} дн. до завершения";
                }
            }
            else EstimatedTimeText = string.Empty;

            Tasks.Clear();
            var tasks = await _localDb.GetTasksByProjectAsync(ProjectId);
            foreach (var t in tasks)
            {
                Tasks.Add(new TaskDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    Status = (VorkaTaskStatus)t.Status,
                    Points = t.Points,
                    ProgressPercent = t.ProgressPercent,
                    Priority = t.Priority,
                    Deadline = t.Deadline,
                    AssignedToName = t.AssignedToName,
                    TeamName = t.TeamName,
                    CreatedAt = t.CreatedAt
                });
            }

            // Load project rewards
            Rewards.Clear();
            var rewards = await _localDb.GetRewardsAsync(projectId: ProjectId);
            foreach (var r in rewards) Rewards.Add(r);
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void ToggleEdit() => IsEditing = !IsEditing;

    [RelayCommand]
    private async Task SaveProjectAsync()
    {
        if (_project == null || string.IsNullOrWhiteSpace(EditName)) return;
        _project.Name = EditName;
        _project.Description = string.IsNullOrWhiteSpace(EditDescription) ? null : EditDescription;
        _project.Deadline = EditDeadline.ToUniversalTime();
        await _localDb.SaveProjectAsync(_project);
        ProjectName = _project.Name;
        ProjectDescription = _project.Description ?? string.Empty;
        IsEditing = false;
    }

    [RelayCommand]
    private async Task NavigateToTaskAsync(TaskDto task)
    {
        if (task == null) return;
        await Shell.Current.GoToAsync($"taskedit?taskId={task.Id}");
    }

    [RelayCommand]
    private async Task CreateTaskInProjectAsync()
    {
        await Shell.Current.GoToAsync($"createtask?projectId={ProjectId}");
    }

    [RelayCommand]
    private async Task ManageRewardsAsync()
    {
        await Shell.Current.GoToAsync($"rewards?projectId={ProjectId}");
    }

    [RelayCommand]
    private async Task DeleteProjectAsync()
    {
        if (_project == null) return;
        bool confirm = await Shell.Current.DisplayAlert("Удаление", "Удалить проект и все его задачи?", "Да", "Нет");
        if (!confirm) return;

        await _localDb.DeleteProjectAsync(_project.Id);
        await Shell.Current.GoToAsync("..");
    }
}
