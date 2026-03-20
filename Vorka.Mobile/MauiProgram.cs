using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Vorka.Mobile.Services;
using Vorka.Mobile.ViewModels;
using Vorka.Mobile.Views;

namespace Vorka.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // === Services (Singleton) ===
        builder.Services.AddSingleton<SettingsService>();
        builder.Services.AddSingleton<LocalDbService>();
        builder.Services.AddSingleton<ApiService>();

        // === ViewModels ===
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<TasksViewModel>();
        builder.Services.AddTransient<TaskDetailViewModel>();
        builder.Services.AddTransient<CreateTaskViewModel>();
        builder.Services.AddTransient<TaskEditViewModel>();
        builder.Services.AddTransient<ProjectsViewModel>();
        builder.Services.AddTransient<CreateProjectViewModel>();
        builder.Services.AddTransient<ProjectDetailViewModel>();
        builder.Services.AddTransient<LeaderboardViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<ProfileViewModel>();
        builder.Services.AddTransient<SubscriptionViewModel>();
        builder.Services.AddTransient<CompanyViewModel>();
        builder.Services.AddTransient<TeamManagementViewModel>();
        builder.Services.AddTransient<RewardViewModel>();

        // === Pages ===
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<TasksPage>();
        builder.Services.AddTransient<TaskDetailPage>();
        builder.Services.AddTransient<CreateTaskPage>();
        builder.Services.AddTransient<TaskEditPage>();
        builder.Services.AddTransient<ProjectsPage>();
        builder.Services.AddTransient<CreateProjectPage>();
        builder.Services.AddTransient<ProjectDetailPage>();
        builder.Services.AddTransient<LeaderboardPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<ProfilePage>();
        builder.Services.AddTransient<SubscriptionPage>();
        builder.Services.AddTransient<CompanyPage>();
        builder.Services.AddTransient<TeamManagementPage>();
        builder.Services.AddTransient<RewardPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
