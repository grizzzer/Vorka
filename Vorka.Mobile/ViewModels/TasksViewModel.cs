using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Models;
using Vorka.Mobile.Services;
using Vorka.Shared.DTOs;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

public partial class TasksViewModel : BaseViewModel
{
    private readonly ApiService _api;
    private readonly LocalDbService _localDb;
    private readonly SettingsService _settings;

    public TasksViewModel(ApiService api, LocalDbService localDb, SettingsService settings)
    {
        _api = api;
        _localDb = localDb;
        _settings = settings;
    }

    public ObservableCollection<TaskDto> Tasks { get; } = new();

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private bool _isRefreshing;
    [ObservableProperty] private string _userRole = string.Empty;
    [ObservableProperty] private bool _canCreateTasks;

    [RelayCommand]
    private async Task LoadTasksAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ClearError();

        try
        {
            // Определяем роль текущего пользователя
            var user = await _localDb.GetCurrentUserAsync();
            if (user != null)
            {
                var role = (Vorka.Shared.Enums.UserRole)user.Role;
                UserRole = role.ToString();
                // Создавать задачи могут TeamLead, Manager, Director, Owner
                CanCreateTasks = role >= Vorka.Shared.Enums.UserRole.TeamLead;
            }

            Tasks.Clear();

            if (_settings.ConnectionMode == ConnectionMode.Online)
            {
                var result = await _api.GetTasksAsync(pageSize: 50);
                if (result?.Success == true && result.Data != null)
                {
                    foreach (var task in result.Data.Items)
                        Tasks.Add(task);
                }
            }
            else
            {
                // Оффлайн — из локальной БД, с учётом роли
                var role = user != null ? (Vorka.Shared.Enums.UserRole)user.Role : Vorka.Shared.Enums.UserRole.Employee;
                List<LocalTask> localTasks;

                if (role >= Vorka.Shared.Enums.UserRole.Director && user?.CompanyId > 0)
                    localTasks = await _localDb.GetTasksAsync(companyId: user!.CompanyId);
                else if (role >= Vorka.Shared.Enums.UserRole.Manager && user?.CompanyId > 0)
                    localTasks = await _localDb.GetTasksAsync(companyId: user!.CompanyId);
                else
                    localTasks = await _localDb.GetTasksAsync(user?.Email);
                foreach (var t in localTasks)
                {
                    // Фильтр по поисковому запросу
                    if (!string.IsNullOrEmpty(SearchQuery) &&
                        !t.Title.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase))
                        continue;

                    Tasks.Add(new TaskDto
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Description = t.Description,
                        Difficulty = (DifficultyLevel)t.Difficulty,
                        Status = (VorkaTaskStatus)t.Status,
                        Points = t.Points,
                        ProgressPercent = t.ProgressPercent,
                        Priority = t.Priority,
                        Deadline = t.Deadline,
                        ProjectName = t.ProjectName,
                        AssignedToName = t.AssignedToName ?? user?.FullName,
                        TeamName = t.TeamName,
                        CreatedAt = t.CreatedAt
                    });
                }
            }
        }
        catch (Exception ex)
        {
            SetError($"Ошибка загрузки: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
            IsRefreshing = false;
        }
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        await LoadTasksAsync();
    }

    [RelayCommand]
    private async Task NavigateToTaskDetailAsync(TaskDto task)
    {
        if (task == null) return;
        await Shell.Current.GoToAsync($"taskedit?taskId={task.Id}");
    }

    [RelayCommand]
    private async Task NavigateToCreateTaskAsync()
    {
        await Shell.Current.GoToAsync("createtask");
    }
}
