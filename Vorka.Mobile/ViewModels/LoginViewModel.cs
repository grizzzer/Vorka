using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Models;
using Vorka.Mobile.Services;
using Vorka.Shared.DTOs;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

public partial class LoginViewModel : BaseViewModel
{
    private readonly ApiService _api;
    private readonly SettingsService _settings;
    private readonly LocalDbService _localDb;

    public LoginViewModel(ApiService api, SettingsService settings, LocalDbService localDb)
    {
        _api = api;
        _settings = settings;
        _localDb = localDb;
    }

    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private string _fullName = string.Empty;
    [ObservableProperty] private string _companyName = string.Empty;
    [ObservableProperty] private string _serverUrl = string.Empty;
    [ObservableProperty] private bool _isRegistering;
    [ObservableProperty] private int _selectedConnectionMode;

    public void Initialize()
    {
        ServerUrl = _settings.ServerUrl;
        SelectedConnectionMode = (int)_settings.ConnectionMode;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        { SetError("Заполните email и пароль"); return; }

        IsBusy = true;
        ClearError();

        try
        {
            var mode = (ConnectionMode)SelectedConnectionMode;
            _settings.ConnectionMode = mode;

            if (mode != ConnectionMode.Online)
            {
                await OfflineLoginAsync();
                return;
            }

            if (!string.IsNullOrWhiteSpace(ServerUrl))
            { _settings.ServerUrl = ServerUrl; _api.UpdateBaseUrl(); }

            var result = await _api.LoginAsync(new LoginRequest { Email = Email, Password = Password });
            if (result?.Success == true && result.Data != null)
            {
                await _api.SaveTokensAsync(result.Data);
                await _localDb.SaveUserAsync(new LocalUser
                {
                    ServerId = result.Data.User.Id,
                    FullName = result.Data.User.FullName,
                    Email = result.Data.User.Email,
                    Role = (int)result.Data.User.Role,
                    Rating = result.Data.User.Rating,
                    Experience = result.Data.User.Experience,
                    CompanyId = result.Data.User.CompanyId,
                    CompanyName = result.Data.User.CompanyName,
                    TeamId = result.Data.User.TeamId,
                    TeamName = result.Data.User.TeamName
                });
                await Shell.Current.GoToAsync("//main");
            }
            else SetError(result?.Message ?? "Ошибка входа");
        }
        catch (Exception ex) { SetError($"Нет подключения: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password) || string.IsNullOrWhiteSpace(FullName))
        { SetError("Заполните ФИО, email и пароль"); return; }

        IsBusy = true;
        ClearError();

        try
        {
            var mode = (ConnectionMode)SelectedConnectionMode;
            if (mode != ConnectionMode.Online)
            {
                await OfflineRegisterAsync();
                return;
            }

            if (!string.IsNullOrWhiteSpace(ServerUrl))
            { _settings.ServerUrl = ServerUrl; _api.UpdateBaseUrl(); }

            var result = await _api.RegisterAsync(new RegisterRequest
            {
                FullName = FullName, Email = Email, Password = Password,
                CompanyName = string.IsNullOrWhiteSpace(CompanyName) ? null : CompanyName
            });

            if (result?.Success == true && result.Data != null)
            {
                await _api.SaveTokensAsync(result.Data);
                await _localDb.SaveUserAsync(new LocalUser
                {
                    ServerId = result.Data.User.Id, FullName = result.Data.User.FullName,
                    Email = result.Data.User.Email, Role = (int)result.Data.User.Role,
                    CompanyId = result.Data.User.CompanyId, CompanyName = result.Data.User.CompanyName
                });
                await Shell.Current.GoToAsync("//main");
            }
            else SetError(result?.Message ?? "Ошибка регистрации");
        }
        catch (Exception ex) { SetError($"Ошибка: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    private async Task OfflineRegisterAsync()
    {
        if (!string.IsNullOrWhiteSpace(CompanyName))
        {
            // Создаём компанию — пользователь становится Owner
            var company = new LocalCompany { Name = CompanyName, FounderEmail = Email };
            var companyId = await _localDb.SaveCompanyAsync(company);

            await _localDb.SaveUserAsync(new LocalUser
            {
                FullName = FullName, Email = Email,
                Role = (int)UserRole.Owner,
                CompanyId = companyId, CompanyName = CompanyName
            });
        }
        else
        {
            // Без компании — пользователь без привязки, может подать заявку
            await _localDb.SaveUserAsync(new LocalUser
            {
                FullName = FullName, Email = Email,
                Role = (int)UserRole.Employee
            });
        }

        IsBusy = false;
        await Shell.Current.GoToAsync("//main");
    }

    private async Task OfflineLoginAsync()
    {
        var existing = await _localDb.GetUserByEmailAsync(Email);
        if (existing != null)
        {
            existing.IsLoggedIn = true;
            await _localDb.SaveUserAsync(existing);
            await Shell.Current.GoToAsync("//main");
        }
        else if (Email == _settings.OfflineTestLogin && Password == _settings.OfflineTestPassword)
        {
            // Тестовый аккаунт — создаём компанию
            var companies = await _localDb.GetAllCompaniesAsync();
            var testCo = companies.FirstOrDefault(c => c.FounderEmail == Email);
            int companyId;
            if (testCo == null)
            {
                companyId = await _localDb.SaveCompanyAsync(new LocalCompany
                { Name = "Тестовая компания", FounderEmail = Email });
            }
            else companyId = testCo.Id;

            await _localDb.SaveUserAsync(new LocalUser
            {
                FullName = "Тестовый директор", Email = Email,
                Role = (int)UserRole.Director,
                CompanyId = companyId, CompanyName = "Тестовая компания",
                DepartmentName = "Все отделы"
            });
            await Shell.Current.GoToAsync("//main");
        }
        else
        {
            SetError("Аккаунт не найден. Зарегистрируйтесь.");
        }
        IsBusy = false;
    }

    [RelayCommand]
    private void ToggleMode() => IsRegistering = !IsRegistering;
}
