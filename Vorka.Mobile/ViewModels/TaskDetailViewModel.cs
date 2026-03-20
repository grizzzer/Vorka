using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Models;
using Vorka.Mobile.Services;
using Vorka.Shared.DTOs;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

/// <summary>
/// ViewModel для детальной страницы задачи: просмотр, изменение статуса, таймер
/// </summary>
[QueryProperty(nameof(TaskId), "taskId")]
public partial class TaskDetailViewModel : BaseViewModel
{
    private readonly ApiService _api;
    private readonly LocalDbService _localDb;
    private readonly SettingsService _settings;

    public TaskDetailViewModel(ApiService api, LocalDbService localDb, SettingsService settings)
    {
        _api = api;
        _localDb = localDb;
        _settings = settings;
    }

    [ObservableProperty] private int _taskId;
    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string? _description;
    [ObservableProperty] private string _statusText = string.Empty;
    [ObservableProperty] private string _difficultyText = string.Empty;
    [ObservableProperty] private int _progressPercent;
    [ObservableProperty] private int _points;
    [ObservableProperty] private string? _deadline;
    [ObservableProperty] private string? _assignedTo;
    [ObservableProperty] private string? _teamName;
    [ObservableProperty] private string? _projectName;
    [ObservableProperty] private bool _isTimerRunning;
    [ObservableProperty] private string _timerText = "00:00:00";

    private DateTime _timerStart;
    private IDispatcherTimer? _timer;

    partial void OnTaskIdChanged(int value) => _ = LoadTaskAsync();

    [RelayCommand]
    private async Task LoadTaskAsync()
    {
        if (TaskId == 0) return;
        IsBusy = true;

        try
        {
            if (_settings.ConnectionMode == ConnectionMode.Online)
            {
                var result = await _api.GetTaskAsync(TaskId);
                if (result?.Success == true && result.Data != null)
                    MapDto(result.Data);
            }
            else
            {
                var local = await _localDb.GetTaskAsync(TaskId);
                if (local != null) MapLocal(local);
            }
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally { IsBusy = false; }
    }

    private void MapDto(TaskDto t)
    {
        Title = t.Title;
        Description = t.Description;
        StatusText = t.Status.ToString();
        DifficultyText = t.Difficulty.ToString();
        ProgressPercent = t.ProgressPercent;
        Points = t.Points;
        Deadline = t.Deadline?.ToString("dd.MM.yyyy HH:mm");
        AssignedTo = t.AssignedToName;
        TeamName = t.TeamName;
        ProjectName = t.ProjectName;
    }

    private void MapLocal(LocalTask t)
    {
        Title = t.Title;
        Description = t.Description;
        StatusText = ((VorkaTaskStatus)t.Status).ToString();
        DifficultyText = ((DifficultyLevel)t.Difficulty).ToString();
        ProgressPercent = t.ProgressPercent;
        Points = t.Points;
        Deadline = t.Deadline?.ToString("dd.MM.yyyy HH:mm");
        AssignedTo = t.AssignedToName;
        TeamName = t.TeamName;
        ProjectName = t.ProjectName;
    }

    [RelayCommand]
    private async Task ToggleTimerAsync()
    {
        if (IsTimerRunning)
        {
            // Остановить
            _timer?.Stop();
            IsTimerRunning = false;

            if (_settings.ConnectionMode == ConnectionMode.Online)
                await _api.StopTimerAsync();
        }
        else
        {
            // Запустить
            _timerStart = DateTime.UtcNow;
            IsTimerRunning = true;

            if (_settings.ConnectionMode == ConnectionMode.Online)
                await _api.StartTimerAsync(TaskId);

            _timer = Application.Current?.Dispatcher.CreateTimer();
            if (_timer != null)
            {
                _timer.Interval = TimeSpan.FromSeconds(1);
                _timer.Tick += (s, e) =>
                {
                    var elapsed = DateTime.UtcNow - _timerStart;
                    TimerText = elapsed.ToString(@"hh\:mm\:ss");
                };
                _timer.Start();
            }
        }
    }

    [RelayCommand]
    private async Task UpdateStatusAsync(string newStatus)
    {
        if (Enum.TryParse<VorkaTaskStatus>(newStatus, out var status))
        {
            if (_settings.ConnectionMode == ConnectionMode.Online)
            {
                await _api.UpdateTaskAsync(TaskId, new UpdateTaskRequest { Status = status });
            }
            else
            {
                var local = await _localDb.GetTaskAsync(TaskId);
                if (local != null)
                {
                    local.Status = (int)status;
                    local.UpdatedAt = DateTime.UtcNow;
                    if (status == VorkaTaskStatus.Completed)
                    {
                        local.CompletedAt = DateTime.UtcNow;
                        local.ProgressPercent = 100;
                    }
                    await _localDb.SaveTaskAsync(local);
                }
            }
            StatusText = status.ToString();
        }
    }

    [RelayCommand]
    private async Task UpdateProgressAsync(double value)
    {
        ProgressPercent = (int)value;
        if (_settings.ConnectionMode == ConnectionMode.Online)
        {
            await _api.UpdateTaskAsync(TaskId, new UpdateTaskRequest { ProgressPercent = ProgressPercent });
        }
        else
        {
            var local = await _localDb.GetTaskAsync(TaskId);
            if (local != null)
            {
                local.ProgressPercent = ProgressPercent;
                await _localDb.SaveTaskAsync(local);
            }
        }
    }
}
