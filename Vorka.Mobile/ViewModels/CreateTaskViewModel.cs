using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Models;
using Vorka.Mobile.Services;
using Vorka.Shared.DTOs;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

[QueryProperty(nameof(PreselectedProjectId), "projectId")]
public partial class CreateTaskViewModel : BaseViewModel
{
    private readonly ApiService _api;
    private readonly LocalDbService _localDb;
    private readonly SettingsService _settings;

    public CreateTaskViewModel(ApiService api, LocalDbService localDb, SettingsService settings)
    {
        _api = api;
        _localDb = localDb;
        _settings = settings;
    }

    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private int _selectedDifficulty = 2;
    [ObservableProperty] private int _points = 10;
    [ObservableProperty] private int _priority = 0;
    [ObservableProperty] private DateTime _deadline = DateTime.Now.AddDays(7);
    [ObservableProperty] private int _selectedRecurrence = 0;
    [ObservableProperty] private int _selectedProjectIndex = -1;
    [ObservableProperty] private int _penaltyPoints;
    [ObservableProperty] private int _preselectedProjectId;

    public ObservableCollection<string> ProjectNames { get; } = new();
    private List<LocalProject> _projects = new();

    public List<string> DifficultyOptions { get; } = new()
    {
        "Тривиальная", "Лёгкая", "Средняя", "Сложная", "Критическая"
    };

    public List<string> RecurrenceOptions { get; } = new()
    {
        "Одноразовая", "Ежедневная", "Еженедельная", "Раз в 2 недели", "Ежемесячная", "Ежеквартальная", "Ежегодная"
    };

    [RelayCommand]
    private async Task LoadProjectsAsync()
    {
        var user = await _localDb.GetCurrentUserAsync();
        _projects = await _localDb.GetProjectsAsync(user?.Email);
        ProjectNames.Clear();
        ProjectNames.Add("Без проекта");
        foreach (var p in _projects)
            ProjectNames.Add(p.Name);
        SelectedProjectIndex = 0;

        // Preselect project if navigated from project detail
        if (PreselectedProjectId > 0)
        {
            var idx = _projects.FindIndex(p => p.Id == PreselectedProjectId);
            if (idx >= 0) SelectedProjectIndex = idx + 1;
        }
    }

    [RelayCommand]
    private async Task CreateAsync()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            SetError("Введите название задачи");
            return;
        }

        IsBusy = true;
        ClearError();

        try
        {
            if (_settings.ConnectionMode == ConnectionMode.Online)
            {
                var result = await _api.CreateTaskAsync(new CreateTaskRequest
                {
                    Title = Title,
                    Description = Description,
                    Difficulty = (DifficultyLevel)SelectedDifficulty,
                    Points = Points,
                    Priority = Priority,
                    Deadline = Deadline.ToUniversalTime(),
                    Recurrence = (TaskRecurrence)SelectedRecurrence,
                    ProjectId = SelectedProjectIndex > 0 ? _projects[SelectedProjectIndex - 1].ServerId ?? 1 : 1,
                    PenaltyPoints = PenaltyPoints > 0 ? PenaltyPoints : null
                });

                if (result?.Success != true)
                {
                    SetError(result?.Message ?? "Ошибка создания");
                    return;
                }
            }
            else
            {
                var user = await _localDb.GetCurrentUserAsync();
                int? projectId = SelectedProjectIndex > 0 ? _projects[SelectedProjectIndex - 1].Id : null;
                string? projectName = SelectedProjectIndex > 0 ? _projects[SelectedProjectIndex - 1].Name : null;

                var task = new LocalTask
                {
                    Title = Title,
                    Description = Description,
                    Difficulty = SelectedDifficulty,
                    Points = Points,
                    Priority = Priority,
                    Deadline = Deadline.ToUniversalTime(),
                    Recurrence = SelectedRecurrence,
                    Status = 0,
                    ProjectId = projectId,
                    ProjectName = projectName,
                    AssignedToName = user?.FullName,
                    OwnerEmail = user?.Email ?? string.Empty,
                    CompanyId = user?.CompanyId,
                    DepartmentId = user?.DepartmentId,
                    DepartmentName = user?.DepartmentName,
                    PenaltyPoints = PenaltyPoints > 0 ? PenaltyPoints : null
                };

                await _localDb.SaveTaskAsync(task);

                await _localDb.AddPendingOperationAsync(new PendingOperation
                {
                    OperationType = "CREATE",
                    EntityType = "Task",
                    DataJson = System.Text.Json.JsonSerializer.Serialize(new { Title, Description })
                });
            }

            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally { IsBusy = false; }
    }
}
