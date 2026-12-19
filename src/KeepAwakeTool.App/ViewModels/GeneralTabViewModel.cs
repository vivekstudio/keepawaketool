using KeepAwakeTool.Core.Config;

namespace KeepAwakeTool.App.ViewModels;

public sealed class GeneralTabViewModel : SettingsSection
{
    public static readonly string[] ThemeValues = { "System", "Light", "Dark" };

    private bool _autoStartOnLogin;
    public bool AutoStartOnLogin { get => _autoStartOnLogin; set => Set(ref _autoStartOnLogin, value); }

    private bool _startMinimizedToTray;
    public bool StartMinimizedToTray { get => _startMinimizedToTray; set => Set(ref _startMinimizedToTray, value); }

    private string _theme = "System";
    public string Theme
    {
        get => _theme;
        set
        {
            if (Set(ref _theme, value)) OnPropertyChanged(nameof(ThemeIndex));
        }
    }

    public string[] Themes { get; } = { KeepAwakeTool.App.Panel.PlatformText.IsMac ? "Match macOS" : "Match Windows", "Light", "Dark" };

    public int ThemeIndex
    {
        get => System.Math.Max(0, System.Array.IndexOf(ThemeValues, Theme));
        set { if (value >= 0 && value < ThemeValues.Length) Theme = ThemeValues[value]; }
    }

    private bool _showHeartbeat;
    public bool ShowHeartbeatAnimation { get => _showHeartbeat; set => Set(ref _showHeartbeat, value); }

    public GeneralTabViewModel(AppConfig cfg) => Load(cfg);

    protected override void LoadCore(AppConfig cfg)
    {
        AutoStartOnLogin = cfg.Startup.AutoStartOnLogin;
        StartMinimizedToTray = cfg.Startup.StartMinimizedToTray;
        Theme = cfg.Ui.Theme;
        ShowHeartbeatAnimation = cfg.Ui.ShowHeartbeatAnimation;
    }

    public override AppConfig ApplyTo(AppConfig current) => current with
    {
        Startup = current.Startup with
        {
            AutoStartOnLogin = AutoStartOnLogin,
            StartMinimizedToTray = StartMinimizedToTray
        },
        Ui = current.Ui with { Theme = Theme, ShowHeartbeatAnimation = ShowHeartbeatAnimation }
    };
}
