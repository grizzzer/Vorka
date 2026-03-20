using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Models;
using Vorka.Mobile.Services;
using Vorka.Shared.DTOs;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

public partial class CreateProjectViewModel : BaseViewModel
{
    private readonly ApiService _api;
    private readonly LocalDbService _localDb;
    private readonly SettingsService _settings;

    public CreateProjectViewModel(ApiService api, LocalDbService localDb, SettingsService settings)
    {
        _api = api;
        _localDb = localDb;
        _settings = settings;
    }

    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private DateTime _deadline = DateTime.Now.AddMonths(1);

    [RelayCommand]
    private async Task CreateAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            SetError("Введите название проекта");
            return;
        }

        IsBusy = true;
        ClearError();

        try
        {
            if (_settings.ConnectionMode == ConnectionMode.Online)
            {
                var result = await _api.CreateProjectAsync(new CreateProjectRequest
                {
                    Name = Name,
                    Description = Description,
                    Deadline = Deadline.ToUniversalTime()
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
                await _localDb.SaveProjectAsync(new LocalProject
                {
                    Name = Name,
                    Description = Description,
                    Deadline = Deadline.ToUniversalTime(),
                    Status = 0,
                    OwnerEmail = user?.Email ?? string.Empty,
                    CompanyId = user?.CompanyId,
                    DepartmentName = user?.DepartmentName
                });
            }

            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally { IsBusy = false; }
    }
}
