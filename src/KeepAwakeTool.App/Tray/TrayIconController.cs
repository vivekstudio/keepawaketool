using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Threading;
using KeepAwakeTool.App.Panel;
using KeepAwakeTool.App.Views;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Config;
using KeepAwakeTool.Core.Diagnostics;
using KeepAwakeTool.Core.Platform;
using KeepAwakeTool.Core.Scheduling;
using Microsoft.Extensions.DependencyInjection;

namespace KeepAwakeTool.App.Tray;

/// <summary>
/// Owns the tray icon. Left-click opens the quick panel; right-click shows a short menu.
/// </summary>
public sealed class TrayIconController : ITrayPanelActions
{
    // A click on the tray icon first deactivates (hides) the open panel. Without this guard
    // the same click would immediately show it again.
    private static readonly TimeSpan ReopenGuard = TimeSpan.FromMilliseconds(300);

    private readonly IServiceProvider _sp;
    private TrayIcon? _tray;
    private SettingsWindow? _settingsWindow;
    private FirstRunWindow? _firstRunWindow;
    private TrayPanelWindow? _panel;
    private TrayPanelViewModel? _panelVm;
    private NativeMenuItem? _onItem;
    private NativeMenuItem? _pauseItem;
    private bool _remote;
    private DispatcherTimer? _tooltipTimer;
    private bool _flashing;
    private bool _lightTaskbar = true;
    private bool _canInject = true;
    // Set at Quit. Work posted to the UI thread before Quit can still run after it, and the
    // native tray icon is gone by then, so every icon and tooltip update checks this first.
    private bool _shutDown;

    public TrayIconController(IServiceProvider sp) => _sp = sp;

    private Scheduler Scheduler => _sp.GetRequiredService<Scheduler>();
    private AppConfig Config => _sp.GetRequiredService<Func<AppConfig>>()();
    private IPermissionGate Gate => _sp.GetRequiredService<IPermissionGate>();

    /// <param name="startKeepingAwake">False on first run, so nothing happens until the user chooses.</param>
    public void Initialize(bool startKeepingAwake = true)
    {
        var scheduler = Scheduler;
        scheduler.StateChanged += (_, _) => Dispatcher.UIThread.Post(OnStateChanged);

        _remote = _sp.GetRequiredService<ISessionInfo>().IsRemoteSession;
        if (_remote)
            _sp.GetRequiredService<FileLogger>().Log("INFO", "Remote session detected; display-off is not meaningful over RDP");

        _lightTaskbar = TaskbarTheme.IsLight();
#if WINDOWS
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
#else
        if (Application.Current?.PlatformSettings is { } ps) ps.ColorValuesChanged += OnColorValuesChanged;
#endif
        _canInject = Gate.CanInjectInput;

        _tray = new TrayIcon
        {
            ToolTipText = "KeepAwake",
            IsVisible = true,
            Menu = BuildMenu()
        };
        // A template icon takes the menu bar's own colour, so it stays visible on any wallpaper.
        if (PlatformText.IsMac) MacOSProperties.SetIsTemplateIcon(_tray, true);
        _tray.Clicked += (_, _) => Dispatcher.UIThread.Post(TogglePanel);
        TrayIcon.SetIcons(Application.Current!, new TrayIcons { _tray });

        _panelVm = new TrayPanelViewModel(this, Snapshot);
        _panel = new TrayPanelWindow(_panelVm);

        OnStateChanged();

        _tooltipTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _tooltipTimer.Tick += (_, _) => OnTick();
        _tooltipTimer.Start();

        _sp.GetRequiredService<ActivityEngine>().Injected +=
            () => Dispatcher.UIThread.Post(FlashHeartbeat);

        if (startKeepingAwake) scheduler.Start();
    }

    public void Shutdown()
    {
#if WINDOWS
        Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
#else
        if (Application.Current?.PlatformSettings is { } ps) ps.ColorValuesChanged -= OnColorValuesChanged;
#endif
        _shutDown = true;
        _tooltipTimer?.Stop();
        _panel?.HidePanel();
        if (_tray is not null)
        {
            // Avalonia may already have released the native icon during shutdown.
            try
            {
                _tray.IsVisible = false;
                _tray.Dispose();
            }
            catch (ObjectDisposedException) { }
            _tray = null;
        }
    }

    /// <summary>One consistent snapshot of everything the panel shows.</summary>
    public PanelInputs Snapshot()
    {
        var s = Scheduler;
        var engine = _sp.GetRequiredService<ActivityEngine>();
        return new PanelInputs(
            s.State,
            s.PauseReason,
            Config,
            _sp.GetRequiredService<IIdleMonitor>().TimeSinceLastUserInput(),
            _sp.GetRequiredService<IClock>().LocalNow,
            s.ActiveTimer,
            s.TimerStartedAt,
            s.StopAt,
            engine.LastBlockedAt,
            s.IsWithinWorkingHours,
            _sp.GetRequiredService<ISystemConditions>().Battery,
            _canInject);
    }

    private NativeMenu BuildMenu()
    {
        var menu = new NativeMenu();
        var open = new NativeMenuItem("Open KeepAwake");
        open.Click += (_, _) => Dispatcher.UIThread.Post(ShowPanel);
        menu.Add(open);
        menu.Add(new NativeMenuItemSeparator());
        _onItem = new NativeMenuItem("Turn off");
        _onItem.Click += (_, _) => Dispatcher.UIThread.Post(() => SetOn(Scheduler.State == EngineState.Stopped));
        menu.Add(_onItem);
        _pauseItem = new NativeMenuItem("Pause");
        _pauseItem.Click += (_, _) => Dispatcher.UIThread.Post(() => Scheduler.TogglePause());
        menu.Add(_pauseItem);
        menu.Add(new NativeMenuItemSeparator());
        var settings = new NativeMenuItem("Settings…");
        settings.Click += (_, _) => Dispatcher.UIThread.Post(OpenSettings);
        menu.Add(settings);
        var quit = new NativeMenuItem("Quit");
        quit.Click += (_, _) => Dispatcher.UIThread.Post(Quit);
        menu.Add(quit);
        return menu;
    }

    // ---- ITrayPanelActions ----

    public void SetOn(bool on)
    {
        if (on) Scheduler.TurnOn(Scheduler.ActiveTimer ?? QuickTimer.NoLimit);
        else Scheduler.Stop();
    }

    public void SetMode(KeepAwakeMode mode)
    {
        var cfg = Config;
        var power = KeepAwakeModes.Apply(cfg.Power, mode);
        if (power == cfg.Power) return;
        var next = cfg with { Power = power };
        _sp.GetRequiredService<ConfigurationStore>().Save(next);
        Scheduler.ApplyConfig(next);
    }

    public void PickTimer(QuickTimer timer) => Scheduler.TurnOn(timer);

    public void OpenSettings()
    {
        _panel?.HidePanel();
        ShowSettings();
    }

    public void Quit()
    {
        _panel?.HidePanel();
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
    }

    // ---- Windows ----

    public void ShowSettings(string? page = null)
    {
        if (_settingsWindow is null || !_settingsWindow.IsVisible)
        {
            _settingsWindow = new SettingsWindow(_sp, page);
            _settingsWindow.Show();
        }
        else
        {
            if (page is not null) _settingsWindow.ShowPage(page);
            _settingsWindow.Activate();
        }
    }

    public void ShowFirstRun()
    {
        if (_firstRunWindow is { IsVisible: true })
        {
            _firstRunWindow.Activate();
            return;
        }
        _firstRunWindow = new FirstRunWindow(_sp, this);
        _firstRunWindow.Show();
    }

    public void ShowPanel() => _panel?.ShowPanel();

    private void TogglePanel()
    {
        if (_panel is null) return;
        if (_panel.IsVisible) { _panel.HidePanel(); return; }
        if (DateTime.UtcNow - _panel.LastHiddenUtc < ReopenGuard) return;
        _panel.ShowPanel();
    }

    // ---- Icon and tooltip ----

    private void OnStateChanged()
    {
        if (_shutDown) return;
        UpdateIcon();
        var state = Scheduler.State;
        if (_onItem is not null) _onItem.Header = state == EngineState.Stopped ? "Turn on" : "Turn off";
        if (_pauseItem is not null)
        {
            _pauseItem.Header = state == EngineState.Paused && Scheduler.PauseReason == PauseReason.User ? "Resume" : "Pause";
            _pauseItem.IsEnabled = state != EngineState.Stopped;
        }
        _panelVm?.Refresh();
    }

    private void OnTick()
    {
        if (_shutDown) return;
        // macOS: Accessibility can be granted or revoked at any time, with no event for it.
        var can = Gate.CanInjectInput;
        if (can != _canInject)
        {
            _canInject = can;
            UpdateIcon();
            _panelVm?.Refresh();
            return;
        }
        RefreshTooltip();
    }

#if WINDOWS
    private void OnUserPreferenceChanged(object? sender, Microsoft.Win32.UserPreferenceChangedEventArgs e) =>
        Dispatcher.UIThread.Post(RecheckBarTheme);
#else
    private void OnColorValuesChanged(object? sender, PlatformColorValues e) =>
        Dispatcher.UIThread.Post(RecheckBarTheme);
#endif

    private void RecheckBarTheme()
    {
        if (_shutDown) return;
        var light = TaskbarTheme.IsLight();
        if (light == _lightTaskbar) return;
        _lightTaskbar = light;
        UpdateIcon();
    }

    public static string IconAsset(EngineState state, bool lightTaskbar)
    {
        var name = state switch
        {
            EngineState.Running => "running",
            EngineState.Paused => "paused",
            EngineState.PowerSave => "powersave",
            _ => "stopped"
        };
        return TrayAsset(name, lightTaskbar);
    }

    /// <summary>
    /// Windows takes a multi-size coloured .ico picked for a light or dark taskbar. The macOS
    /// menu bar takes a black template PNG that macOS draws white or black to match the bar.
    /// </summary>
    public static string TrayAsset(string name, bool light, bool mac) => mac
        ? $"avares://KeepAwakeTool/Tray/Assets/tray-{name}-mac.png"
        : $"avares://KeepAwakeTool/Tray/Assets/tray-{name}-{(light ? "light" : "dark")}.ico";

    private static string TrayAsset(string name, bool light) => TrayAsset(name, light, PlatformText.IsMac);

    private void SetIcon(string asset)
    {
        if (_tray is null || _shutDown) return;
        using var stream = AssetLoader.Open(new Uri(asset));
        _tray.Icon = new WindowIcon(stream);
    }

    private void UpdateIcon()
    {
        if (_tray is null) return;
        // Without input permission (macOS Accessibility) nothing can be nudged, so show gray.
        SetIcon(IconAsset(_canInject ? Scheduler.State : EngineState.Stopped, _lightTaskbar));
        RefreshTooltip();
    }

    private void RefreshTooltip()
    {
        if (_tray is null || _shutDown) return;
        var view = PanelView.Build(Snapshot());
        var tip = $"KeepAwake: {view.StatusLabel}";
        if (view.Subtitle.Length > 0) tip += $" · {view.Subtitle}";
        if (!_canInject) tip += " · Accessibility permission needed";
        if (_remote) tip += " · Remote session";
        // Windows cuts tray tooltips at 127 characters.
        _tray.ToolTipText = tip.Length > 120 ? tip[..120] : tip;
    }

    private async void FlashHeartbeat()
    {
        if (_tray is null || _flashing || _shutDown) return;
        if (!Config.Ui.ShowHeartbeatAnimation || !_canInject) return;
        _flashing = true;
        try
        {
            SetIcon(TrayAsset("heartbeat", _lightTaskbar));
            await Task.Delay(160);
            UpdateIcon();
        }
        finally { _flashing = false; }
    }
}
