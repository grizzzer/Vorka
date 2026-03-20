using Vorka.Mobile.Services;

namespace Vorka.Mobile;

public partial class App : Application
{
    private readonly SettingsService _settings;

    public App(SettingsService settings)
    {
        _settings = settings;
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell());

        // Apply saved theme after window is created
        try { _settings.ApplyTheme(); } catch { /* ignore on first launch */ }

        return window;
    }
}
