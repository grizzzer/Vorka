using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Services;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

public partial class SettingsViewModel : BaseViewModel
{
    private readonly SettingsService _settings;
    private readonly LocalDbService _localDb;
    private readonly ApiService _api;

    public SettingsViewModel(SettingsService settings, LocalDbService localDb, ApiService api)
    {
        _settings = settings;
        _localDb = localDb;
        _api = api;
    }

    [ObservableProperty] private int _selectedTheme;
    [ObservableProperty] private int _selectedConnectionMode;
    [ObservableProperty] private string _serverUrl = string.Empty;
    [ObservableProperty] private string _planName = string.Empty;
    [ObservableProperty] private string _roleName = string.Empty;

    public List<string> ThemeOptions { get; } = new() { "Системная", "Светлая", "Тёмная" };
    public List<string> ConnectionOptions { get; } = new() { "Онлайн (сервер)", "P2P (Wi-Fi)", "Локальный" };

    public async void Initialize()
    {
        SelectedTheme = _settings.Theme switch
        {
            AppTheme.Light => 1,
            AppTheme.Dark => 2,
            _ => 0
        };
        SelectedConnectionMode = (int)_settings.ConnectionMode;
        ServerUrl = _settings.ServerUrl;

        var user = await _localDb.GetCurrentUserAsync();
        if (user != null)
        {
            RoleName = ((UserRole)user.Role) switch
            {
                UserRole.Owner => "Владелец",
                UserRole.Director => "Директор",
                UserRole.Manager => "Менеджер",
                UserRole.TeamLead => "Тимлид",
                UserRole.Employee => "Сотрудник",
                UserRole.Guest => "Гость",
                _ => "Сотрудник"
            };
            PlanName = ((PlanType)user.PlanType) switch
            {
                PlanType.Professional => "Профессиональный",
                PlanType.Enterprise => "Корпоративный",
                _ => "Начальный (бесплатный)"
            };
        }
    }

    partial void OnSelectedThemeChanged(int value)
    {
        _settings.Theme = value switch
        {
            1 => AppTheme.Light,
            2 => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }

    partial void OnSelectedConnectionModeChanged(int value)
    {
        _settings.ConnectionMode = (ConnectionMode)value;
    }

    [RelayCommand]
    private void SaveServerUrl()
    {
        if (!string.IsNullOrWhiteSpace(ServerUrl))
        {
            _settings.ServerUrl = ServerUrl;
            _api.UpdateBaseUrl();
        }
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        // Только разлогиниваем — данные остаются на устройстве
        await _api.ClearTokensAsync();
        await _localDb.LogoutCurrentUserAsync();
        await Shell.Current.GoToAsync("//login");
    }

    [RelayCommand]
    private async Task CheckServerAsync()
    {
        IsBusy = true;
        var available = await _api.IsServerAvailableAsync();
        IsBusy = false;

        await Application.Current!.Windows[0].Page!.DisplayAlert(
            "Статус сервера",
            available ? "Сервер доступен" : "Сервер недоступен",
            "OK");
    }

    [RelayCommand]
    private async Task OpenSubscriptionAsync()
    {
        await Shell.Current.GoToAsync("subscription");
    }
}
