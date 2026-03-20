using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Models;
using Vorka.Mobile.Services;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

public partial class CompanyViewModel : BaseViewModel
{
    private readonly LocalDbService _localDb;

    public CompanyViewModel(LocalDbService localDb) { _localDb = localDb; }

    [ObservableProperty] private string _companyName = string.Empty;
    [ObservableProperty] private string? _companyDescription;
    [ObservableProperty] private int _memberCount;
    [ObservableProperty] private bool _hasCompany;
    [ObservableProperty] private bool _isFounder; // Director/Owner
    [ObservableProperty] private string _joinMessage = string.Empty;
    [ObservableProperty] private string _newCompanyName = string.Empty;

    // For users without company — list of companies to join
    public ObservableCollection<LocalCompany> AvailableCompanies { get; } = new();
    [ObservableProperty] private int _selectedCompanyIndex = -1;

    public ObservableCollection<LocalUser> Members { get; } = new();
    public ObservableCollection<LocalJoinRequest> PendingRequests { get; } = new();
    public ObservableCollection<LocalJoinRequest> MyRequests { get; } = new();

    private int? _companyId;

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var user = await _localDb.GetCurrentUserAsync();
            if (user == null) return;

            HasCompany = user.CompanyId.HasValue && user.CompanyId > 0;
            _companyId = user.CompanyId;

            if (HasCompany)
            {
                var company = await _localDb.GetCompanyAsync(user.CompanyId!.Value);
                CompanyName = company?.Name ?? user.CompanyName ?? "Компания";
                CompanyDescription = company?.Description;

                var role = (UserRole)user.Role;
                IsFounder = role >= UserRole.Director;

                // Load members
                Members.Clear();
                var members = await _localDb.GetUsersInCompanyAsync(user.CompanyId!.Value);
                MemberCount = members.Count;
                foreach (var m in members) Members.Add(m);

                // Load pending requests (for founders)
                PendingRequests.Clear();
                if (IsFounder)
                {
                    var requests = await _localDb.GetPendingRequestsForCompanyAsync(user.CompanyId!.Value);
                    foreach (var r in requests) PendingRequests.Add(r);
                }
            }
            else
            {
                // Load available companies and user's own requests
                AvailableCompanies.Clear();
                var companies = await _localDb.GetAllCompaniesAsync();
                foreach (var c in companies) AvailableCompanies.Add(c);

                MyRequests.Clear();
                var myReqs = await _localDb.GetRequestsByEmailAsync(user.Email);
                foreach (var r in myReqs) MyRequests.Add(r);
            }
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task CreateCompanyAsync()
    {
        if (string.IsNullOrWhiteSpace(NewCompanyName))
        { SetError("Введите название компании"); return; }

        var user = await _localDb.GetCurrentUserAsync();
        if (user == null) return;

        var companyId = await _localDb.SaveCompanyAsync(new LocalCompany
        { Name = NewCompanyName, FounderEmail = user.Email });

        user.CompanyId = companyId;
        user.CompanyName = NewCompanyName;
        user.Role = (int)UserRole.Owner;
        await _localDb.UpdateUserProfileAsync(user);

        NewCompanyName = string.Empty;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task SubmitJoinRequestAsync()
    {
        if (SelectedCompanyIndex < 0 || SelectedCompanyIndex >= AvailableCompanies.Count)
        { SetError("Выберите компанию"); return; }

        var user = await _localDb.GetCurrentUserAsync();
        if (user == null) return;

        var company = AvailableCompanies[SelectedCompanyIndex];

        // Check if already applied
        var existing = await _localDb.GetRequestsByEmailAsync(user.Email);
        if (existing.Any(r => r.CompanyId == company.Id && r.Status == 0))
        { SetError("Заявка уже подана"); return; }

        await _localDb.SaveJoinRequestAsync(new LocalJoinRequest
        {
            CompanyId = company.Id,
            CompanyName = company.Name,
            ApplicantEmail = user.Email,
            ApplicantName = user.FullName,
            Message = string.IsNullOrWhiteSpace(JoinMessage) ? null : JoinMessage
        });

        JoinMessage = string.Empty;
        ClearError();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task AcceptRequestAsync(LocalJoinRequest request)
    {
        request.Status = 1; // Accepted
        await _localDb.SaveJoinRequestAsync(request);

        var user = await _localDb.GetCurrentUserAsync();
        var company = user?.CompanyId != null ? await _localDb.GetCompanyAsync(user.CompanyId.Value) : null;

        await _localDb.AcceptUserToCompanyAsync(
            request.ApplicantEmail,
            request.CompanyId,
            company?.Name ?? CompanyName);

        await LoadAsync();
    }

    [RelayCommand]
    private async Task RejectRequestAsync(LocalJoinRequest request)
    {
        request.Status = 2; // Rejected
        await _localDb.SaveJoinRequestAsync(request);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ManageMemberAsync(LocalUser member)
    {
        var user = await _localDb.GetCurrentUserAsync();
        if (user == null || (UserRole)user.Role < UserRole.Director) return;

        // Can't manage yourself or owners
        if (member.Email == user.Email) return;
        if ((UserRole)member.Role == UserRole.Owner) return;

        var roleNames = new[] { "Гость", "Сотрудник", "Тимлид", "Менеджер", "Директор" };
        var currentRoleName = member.Role >= 0 && member.Role < roleNames.Length ? roleNames[member.Role] : "—";
        var teamInfo = !string.IsNullOrEmpty(member.TeamName) ? $" | {member.TeamName}" : "";
        var deptInfo = !string.IsNullOrEmpty(member.DepartmentName) ? $" | {member.DepartmentName}" : "";

        var result = await Shell.Current.DisplayActionSheet(
            $"{member.FullName} ({currentRoleName}{deptInfo}{teamInfo})",
            "Закрыть", null,
            "Изменить роль",
            "Перевести в команду",
            "Убрать из команды",
            "Уволить из компании");

        if (string.IsNullOrEmpty(result) || result == "Закрыть") return;

        switch (result)
        {
            case "Изменить роль":
                await ChangeRoleForMemberAsync(member);
                break;
            case "Перевести в команду":
                await TransferMemberToTeamAsync(member);
                break;
            case "Убрать из команды":
                await RemoveMemberFromTeamAsync(member);
                break;
            case "Уволить из компании":
                await FireMemberAsync(member);
                break;
        }
    }

    private async Task ChangeRoleForMemberAsync(LocalUser member)
    {
        var result = await Shell.Current.DisplayActionSheet(
            "Назначить роль", "Отмена", null,
            "Гость", "Сотрудник", "Тимлид", "Менеджер", "Директор");

        if (string.IsNullOrEmpty(result) || result == "Отмена") return;

        var newRole = result switch
        {
            "Гость" => UserRole.Guest,
            "Сотрудник" => UserRole.Employee,
            "Тимлид" => UserRole.TeamLead,
            "Менеджер" => UserRole.Manager,
            "Директор" => UserRole.Director,
            _ => (UserRole)member.Role
        };

        if ((int)newRole == member.Role) return;

        await _localDb.ChangeUserRoleAsync(member.Email, (int)newRole);
        member.Role = (int)newRole;
        RefreshMember(member);
    }

    private async Task TransferMemberToTeamAsync(LocalUser member)
    {
        var teams = await _localDb.GetTeamsAsync(_companyId);
        if (teams.Count == 0)
        {
            await Shell.Current.DisplayAlert("Нет команд", "Сначала создайте команды в разделе 'Команды и отделы'", "OK");
            return;
        }

        var teamNames = teams.Select(t =>
        {
            var dept = !string.IsNullOrEmpty(t.DepartmentName) ? $" ({t.DepartmentName})" : "";
            return $"{t.Name}{dept}";
        }).ToArray();

        var selected = await Shell.Current.DisplayActionSheet("Выберите команду", "Отмена", null, teamNames);
        if (string.IsNullOrEmpty(selected) || selected == "Отмена") return;

        var idx = Array.IndexOf(teamNames, selected);
        if (idx < 0) return;

        var team = teams[idx];
        await _localDb.AssignUserToTeamAsync(member.Email, team.Id, team.Name);

        // Auto-assign department from team
        if (team.DepartmentId.HasValue)
        {
            var depts = await _localDb.GetDepartmentsAsync(_companyId);
            var dept = depts.FirstOrDefault(d => d.Id == team.DepartmentId.Value);
            if (dept != null)
                await _localDb.AssignUserToDepartmentAsync(member.Email, dept.Id, dept.Name);
        }

        await LoadAsync();
    }

    private async Task RemoveMemberFromTeamAsync(LocalUser member)
    {
        if (member.TeamId == null)
        {
            await Shell.Current.DisplayAlert("Информация", "Сотрудник не состоит в команде", "OK");
            return;
        }
        await _localDb.RemoveUserFromTeamAsync(member.Email);
        await _localDb.ClearUserDepartmentAsync(member.Email);
        await LoadAsync();
    }

    private async Task FireMemberAsync(LocalUser member)
    {
        bool confirm = await Shell.Current.DisplayAlert(
            "Увольнение",
            $"Уволить {member.FullName} из компании? Это действие нельзя отменить.",
            "Уволить", "Отмена");
        if (!confirm) return;

        await _localDb.FireUserFromCompanyAsync(member.Email);
        Members.Remove(member);
        MemberCount = Members.Count;
    }

    private void RefreshMember(LocalUser member)
    {
        var idx = Members.IndexOf(member);
        if (idx >= 0)
        {
            Members.RemoveAt(idx);
            Members.Insert(idx, member);
        }
    }

    [RelayCommand]
    private async Task OpenTeamsAsync()
    {
        await Shell.Current.GoToAsync("teams");
    }

    [RelayCommand]
    private async Task OpenRewardsAsync()
    {
        await Shell.Current.GoToAsync("rewards?companyScope=true");
    }
}
