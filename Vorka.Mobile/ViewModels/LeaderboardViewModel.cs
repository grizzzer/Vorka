using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Services;
using Vorka.Shared.DTOs;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

public partial class LeaderboardViewModel : BaseViewModel
{
    private readonly ApiService _api;
    private readonly SettingsService _settings;
    private readonly LocalDbService _localDb;

    public LeaderboardViewModel(ApiService api, SettingsService settings, LocalDbService localDb)
    {
        _api = api;
        _settings = settings;
        _localDb = localDb;
    }

    public ObservableCollection<LeaderboardEntryDto> Entries { get; } = new();

    [ObservableProperty] private bool _isRefreshing;

    [RelayCommand]
    private async Task LoadLeaderboardAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            Entries.Clear();

            if (_settings.ConnectionMode == ConnectionMode.Online)
            {
                var result = await _api.GetLeaderboardAsync();
                if (result?.Success == true && result.Data != null)
                    foreach (var e in result.Data) Entries.Add(e);
            }
            else
            {
                // Оффлайн — лидерборд по компании
                var user = await _localDb.GetCurrentUserAsync();
                if (user?.CompanyId > 0)
                {
                    var members = await _localDb.GetUsersInCompanyAsync(user.CompanyId!.Value);
                    var sorted = members.OrderByDescending(m => m.Rating).ThenByDescending(m => m.Experience).ToList();
                    int pos = 1;
                    foreach (var m in sorted)
                    {
                        var tasks = await _localDb.GetTasksAsync(m.Email);
                        Entries.Add(new LeaderboardEntryDto
                        {
                            Position = pos++,
                            FullName = m.FullName,
                            Rating = m.Rating,
                            Experience = m.Experience,
                            CompletedTasks = tasks.Count(t => t.Status == (int)VorkaTaskStatus.Completed)
                        });
                    }
                }
                else if (user != null)
                {
                    var tasks = await _localDb.GetTasksAsync(user.Email);
                    Entries.Add(new LeaderboardEntryDto
                    {
                        Position = 1,
                        FullName = user.FullName,
                        Rating = user.Rating,
                        Experience = user.Experience,
                        CompletedTasks = tasks.Count(t => t.Status == (int)VorkaTaskStatus.Completed)
                    });
                }
            }
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally { IsBusy = false; IsRefreshing = false; }
    }
}
