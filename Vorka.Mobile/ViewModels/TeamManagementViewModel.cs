using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Models;
using Vorka.Mobile.Services;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

public partial class TeamManagementViewModel : BaseViewModel
{
    private readonly LocalDbService _localDb;

    public TeamManagementViewModel(LocalDbService localDb) { _localDb = localDb; }

    // === Departments ===
    public ObservableCollection<LocalDepartment> Departments { get; } = new();

    [ObservableProperty] private bool _canManage;
    [ObservableProperty] private string _newDepartmentName = string.Empty;
    [ObservableProperty] private bool _showDeptForm;

    // === Teams (filtered by selected department) ===
    public ObservableCollection<LocalTeam> DepartmentTeams { get; } = new();

    [ObservableProperty] private string _newTeamName = string.Empty;
    [ObservableProperty] private bool _showTeamForm;

    // === Department detail view ===
    [ObservableProperty] private LocalDepartment? _selectedDepartment;
    [ObservableProperty] private bool _showDepartmentDetail;
    [ObservableProperty] private int _departmentMembersCount;

    // === Team detail view ===
    [ObservableProperty] private LocalTeam? _selectedTeam;
    [ObservableProperty] private bool _showTeamDetail;
    public ObservableCollection<LocalUser> TeamMembers { get; } = new();
    public ObservableCollection<LocalUser> UnassignedMembers { get; } = new();

    private int? _companyId;

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var user = await _localDb.GetCurrentUserAsync();
            if (user == null || user.CompanyId == null) return;

            _companyId = user.CompanyId;
            var role = (UserRole)user.Role;
            CanManage = role >= UserRole.Manager;

            // Load departments
            Departments.Clear();
            var depts = await _localDb.GetDepartmentsAsync(_companyId);
            foreach (var d in depts)
            {
                // Count members: all users whose DepartmentId matches
                var deptTeams = await _localDb.GetTeamsByDepartmentAsync(d.Id);
                var totalMembers = 0;
                foreach (var t in deptTeams)
                {
                    var members = await _localDb.GetUsersInTeamAsync(t.Id);
                    totalMembers += members.Count;
                }
                // Store count in ManagerId temporarily? No, just show in UI via binding.
                // We'll track via a separate display property on the dept object — not ideal.
                // Better: just add to the list and let the UI show team count.
                Departments.Add(d);
            }
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally { IsBusy = false; }
    }

    // === Department CRUD ===

    [RelayCommand]
    private void ToggleDeptForm() => ShowDeptForm = !ShowDeptForm;

    [RelayCommand]
    private async Task CreateDepartmentAsync()
    {
        if (string.IsNullOrWhiteSpace(NewDepartmentName) || _companyId == null) return;
        var user = await _localDb.GetCurrentUserAsync();

        var dept = new LocalDepartment
        {
            Name = NewDepartmentName,
            CompanyId = _companyId,
            ManagerId = user?.Id,
            ManagerName = user?.FullName,
            OwnerEmail = user?.Email ?? string.Empty
        };
        await _localDb.SaveDepartmentAsync(dept);
        NewDepartmentName = string.Empty;
        ShowDeptForm = false;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteDepartmentAsync(LocalDepartment dept)
    {
        bool confirm = await Shell.Current.DisplayAlert("Удаление",
            $"Удалить отдел \"{dept.Name}\" и все его команды?", "Да", "Нет");
        if (!confirm) return;
        await _localDb.DeleteDepartmentAsync(dept.Id);
        ShowDepartmentDetail = false;
        SelectedDepartment = null;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task SelectDepartmentAsync(LocalDepartment dept)
    {
        SelectedDepartment = dept;
        ShowDepartmentDetail = true;
        ShowTeamDetail = false;
        SelectedTeam = null;

        // Load teams for this department
        DepartmentTeams.Clear();
        var teams = await _localDb.GetTeamsByDepartmentAsync(dept.Id);
        var totalMembers = 0;
        foreach (var t in teams)
        {
            var members = await _localDb.GetUsersInTeamAsync(t.Id);
            t.MembersCount = members.Count;
            totalMembers += members.Count;
            DepartmentTeams.Add(t);
        }
        DepartmentMembersCount = totalMembers;
    }

    [RelayCommand]
    private void CloseDepartmentDetail()
    {
        ShowDepartmentDetail = false;
        ShowTeamDetail = false;
        SelectedDepartment = null;
        SelectedTeam = null;
    }

    // === Team CRUD (within a department) ===

    [RelayCommand]
    private void ToggleTeamForm() => ShowTeamForm = !ShowTeamForm;

    [RelayCommand]
    private async Task CreateTeamAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTeamName) || SelectedDepartment == null || _companyId == null) return;
        var user = await _localDb.GetCurrentUserAsync();

        var team = new LocalTeam
        {
            Name = NewTeamName,
            CompanyId = _companyId,
            DepartmentId = SelectedDepartment.Id,
            DepartmentName = SelectedDepartment.Name,
            LeaderId = user?.Id,
            LeaderName = user?.FullName
        };
        await _localDb.SaveTeamAsync(team);
        NewTeamName = string.Empty;
        ShowTeamForm = false;
        await SelectDepartmentAsync(SelectedDepartment); // Refresh
    }

    [RelayCommand]
    private async Task DeleteTeamAsync(LocalTeam team)
    {
        bool confirm = await Shell.Current.DisplayAlert("Удаление",
            $"Удалить команду \"{team.Name}\"?", "Да", "Нет");
        if (!confirm) return;
        await _localDb.DeleteTeamAsync(team.Id);
        ShowTeamDetail = false;
        SelectedTeam = null;
        if (SelectedDepartment != null)
            await SelectDepartmentAsync(SelectedDepartment);
    }

    [RelayCommand]
    private async Task SelectTeamAsync(LocalTeam team)
    {
        SelectedTeam = team;
        ShowTeamDetail = true;
        TeamMembers.Clear();
        var members = await _localDb.GetUsersInTeamAsync(team.Id);
        foreach (var m in members) TeamMembers.Add(m);

        // Unassigned: company members not in any team
        UnassignedMembers.Clear();
        if (_companyId != null)
        {
            var allMembers = await _localDb.GetUsersInCompanyAsync(_companyId.Value);
            foreach (var m in allMembers.Where(m => m.TeamId == null))
                UnassignedMembers.Add(m);
        }
    }

    [RelayCommand]
    private void CloseTeamDetail()
    {
        ShowTeamDetail = false;
        SelectedTeam = null;
    }

    // === Team members ===

    [RelayCommand]
    private async Task AddMemberToTeamAsync(LocalUser member)
    {
        if (SelectedTeam == null) return;
        await _localDb.AssignUserToTeamAsync(member.Email, SelectedTeam.Id, SelectedTeam.Name);
        // AssignUserToTeamAsync auto-sets department from team
        UnassignedMembers.Remove(member);
        member.TeamId = SelectedTeam.Id;
        member.TeamName = SelectedTeam.Name;
        if (SelectedTeam.DepartmentId.HasValue && SelectedDepartment != null)
        {
            member.DepartmentId = SelectedDepartment.Id;
            member.DepartmentName = SelectedDepartment.Name;
        }
        TeamMembers.Add(member);
    }

    [RelayCommand]
    private async Task RemoveMemberFromTeamAsync(LocalUser member)
    {
        await _localDb.RemoveUserFromTeamAsync(member.Email);
        await _localDb.ClearUserDepartmentAsync(member.Email);
        TeamMembers.Remove(member);
        member.TeamId = null;
        member.TeamName = null;
        member.DepartmentId = null;
        member.DepartmentName = null;
        UnassignedMembers.Add(member);
    }
}
