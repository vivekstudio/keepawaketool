using System;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using KeepAwakeTool.App.Notifications;
using KeepAwakeTool.App.Panel;
using KeepAwakeTool.App.Tray;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Config;
using KeepAwakeTool.Core.Scheduling;
using Microsoft.Extensions.DependencyInjection;

namespace KeepAwakeTool.App.Views;

/// <summary>
/// Welcome screen shown once. Whatever the user does here, KeepAwake ends up on,
/// because staying on is what v1 always did at launch.
/// </summary>
public partial class FirstRunWindow : Window
{
    private readonly IServiceProvider _sp;
    private readonly TrayIconController _tray;
    private readonly bool _seenBefore;
    private bool _done;

    public bool StayActive { get; set; } = true;
    public bool ScreenOff { get; set; }
    public bool PowerSave { get; set; }
    public bool StartWithWindows { get; set; } = true;

    public string StayActiveHelp => $"Teams and Slack keep showing Available, and your {PlatformText.Device} won't sleep.";
    public string PinTitle => PlatformText.IsMac ? "Find the eye in the menu bar" : "Pin the tray icon";
    public string PinTip => PlatformText.IsMac
        ? "KeepAwake lives in the menu bar at the top of the screen. macOS will also ask for Accessibility permission, which KeepAwake needs to send nudges."
        : "Windows may hide new icons under the ^ arrow. Drag the eye onto the taskbar so you can see at a glance that it's on.";
    public bool ShowTaskbarPicture => !PlatformText.IsMac;
    public string StartLabel => PlatformText.IsMac
        ? "Start KeepAwake when I log in to my Mac"
        : "Start KeepAwake when I sign in to Windows";

    public FirstRunWindow(IServiceProvider sp, TrayIconController tray)
    {
        _sp = sp;
        _tray = tray;

        var mode = KeepAwakeModes.FromConfig(Config.Power);
        StayActive = mode == KeepAwakeMode.StayActive;
        ScreenOff = mode == KeepAwakeMode.ScreenOff;
        PowerSave = mode == KeepAwakeMode.PowerSave;
        // Already completed means the user opened this from About; keep their autostart choice.
        _seenBefore = Config.Ui.FirstRunCompleted;
        StartWithWindows = !_seenBefore || Config.Startup.AutoStartOnLogin;

        AvaloniaXamlLoader.Load(this);
        DataContext = this;

        this.FindControl<Button>("StartButton")!.Click += (_, _) =>
        {
            Finish(saveChoices: true);
            _sp.GetRequiredService<ToastService>().Show(
                PlatformText.IsMac
                    ? "KeepAwake is on. Click the eye in the menu bar to pause it or set a timer."
                    : "KeepAwake is on. Click the eye in the tray to pause it or set a timer.");
            Close();
        };
        this.FindControl<Button>("OpenSettingsButton")!.Click += (_, _) =>
        {
            Finish(saveChoices: true);
            Close();
            _tray.ShowSettings();
        };
        Closed += (_, _) => Finish(saveChoices: false);
    }

    private AppConfig Config => _sp.GetRequiredService<Func<AppConfig>>()();

    private KeepAwakeMode SelectedMode =>
        PowerSave ? KeepAwakeMode.PowerSave : ScreenOff ? KeepAwakeMode.ScreenOff : KeepAwakeMode.StayActive;

    /// <summary>Closing with X only records that the welcome was seen.</summary>
    private void Finish(bool saveChoices)
    {
        if (_done) return;
        _done = true;

        var cfg = Config;
        var next = cfg with { Ui = cfg.Ui with { FirstRunCompleted = true } };
        if (saveChoices)
        {
            next = next with
            {
                Power = KeepAwakeModes.Apply(next.Power, SelectedMode),
                Startup = next.Startup with { AutoStartOnLogin = StartWithWindows }
            };
        }

        if (next != cfg)
        {
            _sp.GetRequiredService<ConfigurationStore>().Save(next);
            if (Avalonia.Application.Current is App app) app.ApplyAutostart(next);
        }

        var scheduler = _sp.GetRequiredService<Scheduler>();
        scheduler.ApplyConfig(next);
        // Reopened from About and closed with X: leave KeepAwake as the user had it.
        if (scheduler.State == EngineState.Stopped && (saveChoices || !_seenBefore)) scheduler.TurnOn();
    }
}
