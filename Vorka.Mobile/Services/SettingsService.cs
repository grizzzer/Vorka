using Vorka.Shared.Enums;

namespace Vorka.Mobile.Services;

/// <summary>
/// Сервис настроек приложения: тема, режим подключения, URL сервера
/// </summary>
public class SettingsService
{
    private const string ThemeKey = "app_theme";
    private const string ConnectionModeKey = "connection_mode";
    private const string ServerUrlKey = "server_url";
    private const string DeviceIdKey = "device_id";

    /// <summary>
    /// Тема приложения: System / Light / Dark
    /// </summary>
    public AppTheme Theme
    {
        get
        {
            var val = Preferences.Get(ThemeKey, "System");
            return val switch
            {
                "Light" => AppTheme.Light,
                "Dark" => AppTheme.Dark,
                _ => AppTheme.Unspecified
            };
        }
        set
        {
            var str = value switch
            {
                AppTheme.Light => "Light",
                AppTheme.Dark => "Dark",
                _ => "System"
            };
            Preferences.Set(ThemeKey, str);
            ApplyTheme();
        }
    }

    public void ApplyTheme()
    {
        if (Application.Current == null) return;
        Application.Current.UserAppTheme = Theme;
    }

    /// <summary>
    /// Режим подключения
    /// </summary>
    public ConnectionMode ConnectionMode
    {
        get => (ConnectionMode)Preferences.Get(ConnectionModeKey, 0);
        set => Preferences.Set(ConnectionModeKey, (int)value);
    }

    /// <summary>
    /// URL сервера API
    /// </summary>
    public string ServerUrl
    {
        get => Preferences.Get(ServerUrlKey, "http://localhost:5000/");
        set => Preferences.Set(ServerUrlKey, value.TrimEnd('/') + "/");
    }

    /// <summary>
    /// Уникальный ID устройства для синхронизации
    /// </summary>
    public string DeviceId
    {
        get
        {
            var id = Preferences.Get(DeviceIdKey, "");
            if (string.IsNullOrEmpty(id))
            {
                id = Guid.NewGuid().ToString("N");
                Preferences.Set(DeviceIdKey, id);
            }
            return id;
        }
    }

    /// <summary>
    /// Тестовый оффлайн логин/пароль
    /// </summary>
    public string OfflineTestLogin => "test@vorka.local";
    public string OfflineTestPassword => "vorka2026";
}
