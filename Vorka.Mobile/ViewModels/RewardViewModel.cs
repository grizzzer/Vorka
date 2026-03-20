using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Models;
using Vorka.Mobile.Services;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

[QueryProperty(nameof(ProjectId), "projectId")]
[QueryProperty(nameof(CompanyScope), "companyScope")]
public partial class RewardViewModel : BaseViewModel
{
    private readonly LocalDbService _localDb;

    public RewardViewModel(LocalDbService localDb) { _localDb = localDb; }

    [ObservableProperty] private int _projectId;
    [ObservableProperty] private string _companyScope = string.Empty; // "true" if company-wide
    [ObservableProperty] private bool _canManage;
    [ObservableProperty] private bool _showCreateForm;
    [ObservableProperty] private bool _showGrantForm;
    [ObservableProperty] private string _scopeTitle = "Награды";

    // Create form
    [ObservableProperty] private string _newRewardName = string.Empty;
    [ObservableProperty] private string _newRewardDescription = string.Empty;
    [ObservableProperty] private int _newBonusPoints = 10;
    [ObservableProperty] private int _newBonusExperience = 5;
    [ObservableProperty] private int _selectedConditionType;

    // Grant form
    [ObservableProperty] private int _selectedRewardIndex = -1;
    [ObservableProperty] private int _selectedMemberIndex = -1;

    public ObservableCollection<LocalReward> Rewards { get; } = new();
    public ObservableCollection<LocalUserReward> RecentGrants { get; } = new();
    public ObservableCollection<string> RewardNames { get; } = new();
    public ObservableCollection<string> MemberNames { get; } = new();

    private List<LocalReward> _rewardsList = new();
    private List<LocalUser> _members = new();

    public List<string> ConditionOptions { get; } = new()
    { "Ручное назначение", "Топ в рейтинге", "Порог метрики", "Завершение задач" };

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var user = await _localDb.GetCurrentUserAsync();
            if (user == null) return;

            var role = (UserRole)user.Role;
            CanManage = role >= UserRole.Manager;

            bool isCompanyWide = CompanyScope == "true";

            if (isCompanyWide)
            {
                ScopeTitle = "Награды компании";
                _rewardsList = user.CompanyId > 0
                    ? await _localDb.GetRewardsAsync(companyId: user.CompanyId)
                    : new();
            }
            else if (ProjectId > 0)
            {
                var project = await _localDb.GetProjectAsync(ProjectId);
                ScopeTitle = $"Награды: {project?.Name ?? "Проект"}";
                _rewardsList = await _localDb.GetRewardsAsync(projectId: ProjectId);
            }
            else
            {
                ScopeTitle = "Все награды";
                _rewardsList = user.CompanyId > 0
                    ? await _localDb.GetRewardsAsync(companyId: user.CompanyId)
                    : new();
            }

            Rewards.Clear();
            RewardNames.Clear();
            foreach (var r in _rewardsList)
            {
                Rewards.Add(r);
                RewardNames.Add(r.Name);
            }

            // Load members for granting
            if (user.CompanyId > 0)
            {
                _members = await _localDb.GetUsersInCompanyAsync(user.CompanyId!.Value);
                MemberNames.Clear();
                foreach (var m in _members) MemberNames.Add(m.FullName);
            }

            // Recent grants
            RecentGrants.Clear();
            if (user.CompanyId > 0)
            {
                var allMembers = await _localDb.GetUsersInCompanyAsync(user.CompanyId!.Value);
                foreach (var m in allMembers)
                {
                    var grants = await _localDb.GetUserRewardsAsync(m.Email);
                    foreach (var g in grants.Take(3)) RecentGrants.Add(g);
                }
            }
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task CreateRewardAsync()
    {
        if (string.IsNullOrWhiteSpace(NewRewardName)) { SetError("Введите название награды"); return; }

        var user = await _localDb.GetCurrentUserAsync();
        if (user == null) return;

        var reward = new LocalReward
        {
            Name = NewRewardName,
            Description = string.IsNullOrWhiteSpace(NewRewardDescription) ? null : NewRewardDescription,
            BonusPoints = NewBonusPoints,
            BonusExperience = NewBonusExperience,
            ConditionType = SelectedConditionType,
            ProjectId = ProjectId > 0 ? ProjectId : null,
            ProjectName = null,
            CompanyId = user.CompanyId,
            CreatedByEmail = user.Email
        };

        if (ProjectId > 0)
        {
            var project = await _localDb.GetProjectAsync(ProjectId);
            reward.ProjectName = project?.Name;
        }

        await _localDb.SaveRewardAsync(reward);
        NewRewardName = string.Empty;
        NewRewardDescription = string.Empty;
        NewBonusPoints = 10;
        NewBonusExperience = 5;
        ShowCreateForm = false;
        ClearError();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task GrantRewardAsync()
    {
        if (SelectedRewardIndex < 0 || SelectedRewardIndex >= _rewardsList.Count)
        { SetError("Выберите награду"); return; }
        if (SelectedMemberIndex < 0 || SelectedMemberIndex >= _members.Count)
        { SetError("Выберите сотрудника"); return; }

        var user = await _localDb.GetCurrentUserAsync();
        if (user == null) return;

        var reward = _rewardsList[SelectedRewardIndex];
        var member = _members[SelectedMemberIndex];

        await _localDb.GrantRewardAsync(reward.Id, member.Email, member.FullName, user.Email);

        ShowGrantForm = false;
        ClearError();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteRewardAsync(LocalReward reward)
    {
        bool confirm = await Shell.Current.DisplayAlert("Удаление", $"Удалить награду \"{reward.Name}\"?", "Да", "Нет");
        if (!confirm) return;
        await _localDb.DeleteRewardAsync(reward.Id);
        await LoadAsync();
    }

    [RelayCommand]
    private void ToggleCreateForm() => ShowCreateForm = !ShowCreateForm;

    [RelayCommand]
    private void ToggleGrantForm() => ShowGrantForm = !ShowGrantForm;
}
