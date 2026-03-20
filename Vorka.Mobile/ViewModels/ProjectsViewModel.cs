using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Models;
using Vorka.Mobile.Services;
using Vorka.Shared.DTOs;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

public partial class ProjectsViewModel : BaseViewModel
{
    private readonly ApiService _api;
    private readonly LocalDbService _localDb;
    private readonly SettingsService _settings;

    public ProjectsViewModel(ApiService api, LocalDbService localDb, SettingsService settings)
    {
        _api = api;
        _localDb = localDb;
        _settings = settings;
    }

    public ObservableCollection<ProjectDto> Projects { get; } = new();

    [ObservableProperty] private bool _isRefreshing;
    [ObservableProperty] private bool _canCreateProjects;

    [RelayCommand]
    private async Task LoadProjectsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var user = await _localDb.GetCurrentUserAsync();
            var role = user != null ? (UserRole)user.Role : UserRole.Employee;
            CanCreateProjects = role >= UserRole.Manager;

            Projects.Clear();
            if (_settings.ConnectionMode == ConnectionMode.Online)
            {
                var result = await _api.GetProjectsAsync();
                if (result?.Success == true && result.Data != null)
                    foreach (var p in result.Data) Projects.Add(p);
            }
            else
            {
                // Менеджер+ видит все проекты компании, остальные — свои
                List<LocalProject> localProjects;
                if (role >= UserRole.Manager && user?.CompanyId > 0)
                    localProjects = await _localDb.GetProjectsAsync(companyId: user!.CompanyId);
                else
                    localProjects = await _localDb.GetProjectsAsync(user?.Email);
                foreach (var p in localProjects)
                {
                    // Обновляем статистику проекта
                    await _localDb.UpdateProjectStatsAsync(p.Id);

                    var tasks = await _localDb.GetTasksByProjectAsync(p.Id);
                    Projects.Add(new ProjectDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Description = p.Description,
                        Deadline = p.Deadline,
                        Status = (VorkaTaskStatus)p.Status,
                        ProgressPercent = p.ProgressPercent,
                        TasksCount = tasks.Count,
                        CompletedTasksCount = tasks.Count(t => t.Status == (int)VorkaTaskStatus.Completed),
                        CreatedAt = p.CreatedAt
                    });
                }
            }
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally { IsBusy = false; IsRefreshing = false; }
    }

    [RelayCommand]
    private async Task NavigateToCreateProjectAsync()
    {
        await Shell.Current.GoToAsync("createproject");
    }

    [RelayCommand]
    private async Task NavigateToProjectDetailAsync(ProjectDto project)
    {
        if (project == null) return;
        await Shell.Current.GoToAsync($"projectdetail?projectId={project.Id}");
    }
}
