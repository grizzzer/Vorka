using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorka.Mobile.Services;
using Vorka.Shared.Enums;

namespace Vorka.Mobile.ViewModels;

public partial class ProfileViewModel : BaseViewModel
{
    private readonly LocalDbService _localDb;
    private readonly SettingsService _settings;

    public ProfileViewModel(LocalDbService localDb, SettingsService settings)
    {
        _localDb = localDb;
        _settings = settings;
    }

    [ObservableProperty] private string _fullName = string.Empty;
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _role = string.Empty;
    [ObservableProperty] private string _companyName = string.Empty;
    [ObservableProperty] private string _teamName = string.Empty;
    [ObservableProperty] private string _departmentName = string.Empty;
    [ObservableProperty] private int _rating;
    [ObservableProperty] private int _experience;
    [ObservableProperty] private string _connectionModeText = string.Empty;
    [ObservableProperty] private string _planName = string.Empty;
    [ObservableProperty] private int _tasksCount;
    [ObservableProperty] private int _completedTasksCount;
    [ObservableProperty] private int _projectsCount;

    // Profile editing
    [ObservableProperty] private bool _isEditing;
    [ObservableProperty] private string _editName = string.Empty;
    [ObservableProperty] private string _phone = string.Empty;
    [ObservableProperty] private string _specialization = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private string _workSchedule = string.Empty;

    // Avatar
    [ObservableProperty] private string? _avatarPath;
    [ObservableProperty] private bool _hasAvatar;
    [ObservableProperty] private ImageSource? _avatarSource;

    [RelayCommand]
    private async Task LoadProfileAsync()
    {
        IsBusy = true;
        try
        {
            var user = await _localDb.GetCurrentUserAsync();
            if (user != null)
            {
                FullName = user.FullName;
                Email = user.Email;
                var userRole = (UserRole)user.Role;
                Role = userRole switch
                {
                    UserRole.Owner => "Владелец",
                    UserRole.Director => "Директор",
                    UserRole.Manager => "Менеджер",
                    UserRole.TeamLead => "Тимлид",
                    UserRole.Guest => "Гость",
                    _ => "Сотрудник"
                };
                CompanyName = user.CompanyName ?? "Не указана";
                TeamName = user.TeamName ?? "Не назначена";
                DepartmentName = user.DepartmentName ?? "Все отделы";
                Rating = user.Rating;
                Experience = user.Experience;
                PlanName = ((PlanType)user.PlanType) switch
                {
                    PlanType.Professional => "Профессиональный",
                    PlanType.Enterprise => "Корпоративный",
                    _ => "Начальный"
                };

                // Profile fields
                EditName = user.FullName;
                Phone = user.Phone ?? string.Empty;
                Specialization = user.Specialization ?? string.Empty;
                Description = user.Description ?? string.Empty;
                WorkSchedule = user.WorkSchedule ?? string.Empty;

                // Avatar
                AvatarPath = user.AvatarPath;
                HasAvatar = !string.IsNullOrEmpty(user.AvatarPath) && File.Exists(user.AvatarPath);
                if (HasAvatar)
                    AvatarSource = ImageSource.FromFile(user.AvatarPath!);

                // Stats
                var tasks = await _localDb.GetTasksAsync(user.Email);
                TasksCount = tasks.Count;
                CompletedTasksCount = tasks.Count(t => t.Status == (int)VorkaTaskStatus.Completed);
                var projects = await _localDb.GetProjectsAsync(user.Email);
                ProjectsCount = projects.Count;
            }
            ConnectionModeText = _settings.ConnectionMode switch
            {
                ConnectionMode.Online => "Онлайн (сервер)",
                ConnectionMode.PeerToPeer => "P2P (Wi-Fi)",
                _ => "Локальный"
            };
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void ToggleEdit() => IsEditing = !IsEditing;

    [RelayCommand]
    private async Task SaveProfileAsync()
    {
        var user = await _localDb.GetCurrentUserAsync();
        if (user == null) return;

        user.FullName = EditName;
        user.Phone = string.IsNullOrWhiteSpace(Phone) ? null : Phone;
        user.Specialization = string.IsNullOrWhiteSpace(Specialization) ? null : Specialization;
        user.Description = string.IsNullOrWhiteSpace(Description) ? null : Description;
        user.WorkSchedule = string.IsNullOrWhiteSpace(WorkSchedule) ? null : WorkSchedule;

        await _localDb.UpdateUserProfileAsync(user);
        IsEditing = false;
        await LoadProfileAsync();
    }

    [RelayCommand]
    private async Task PickAvatarAsync()
    {
        try
        {
            var result = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
            { Title = "Выберите аватар" });

            if (result == null) return;

            var user = await _localDb.GetCurrentUserAsync();
            if (user == null) return;

            var avatarDir = Path.Combine(FileSystem.AppDataDirectory, "avatars");
            Directory.CreateDirectory(avatarDir);
            var destPath = Path.Combine(avatarDir, $"avatar_{user.Id}.jpg");

            using var sourceStream = await result.OpenReadAsync();
            using var destStream = File.Create(destPath);
            await sourceStream.CopyToAsync(destStream);

            user.AvatarPath = destPath;
            await _localDb.UpdateUserProfileAsync(user);

            AvatarPath = destPath;
            HasAvatar = true;
            AvatarSource = ImageSource.FromFile(destPath);
        }
        catch (Exception ex) { SetError($"Не удалось загрузить фото: {ex.Message}"); }
    }

    [RelayCommand]
    private async Task OpenCompanyAsync()
    {
        await Shell.Current.GoToAsync("company");
    }
}
