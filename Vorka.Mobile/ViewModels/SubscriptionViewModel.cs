using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Services;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

public partial class SubscriptionViewModel : BaseViewModel
{
    private readonly LocalDbService _localDb;

    public SubscriptionViewModel(LocalDbService localDb)
    {
        _localDb = localDb;
    }

    [ObservableProperty] private int _currentPlan;
    [ObservableProperty] private string _currentPlanName = string.Empty;
    [ObservableProperty] private bool _isFree;
    [ObservableProperty] private bool _isProfessional;
    [ObservableProperty] private bool _isEnterprise;

    [RelayCommand]
    private async Task LoadAsync()
    {
        var user = await _localDb.GetCurrentUserAsync();
        if (user != null)
        {
            CurrentPlan = user.PlanType;
            IsFree = user.PlanType == 0;
            IsProfessional = user.PlanType == 1;
            IsEnterprise = user.PlanType == 2;
            CurrentPlanName = ((PlanType)user.PlanType) switch
            {
                PlanType.Professional => "Профессиональный",
                PlanType.Enterprise => "Корпоративный",
                _ => "Начальный"
            };
        }
    }

    [RelayCommand]
    private async Task SelectPlanAsync(string planStr)
    {
        if (!int.TryParse(planStr, out var plan)) return;

        var user = await _localDb.GetCurrentUserAsync();
        if (user != null)
        {
            user.PlanType = plan;
            await _localDb.SaveUserAsync(user);
            await LoadAsync();
            await Application.Current!.Windows[0].Page!.DisplayAlert(
                "Подписка",
                $"Тариф изменён на: {CurrentPlanName}",
                "OK");
        }
    }
}
