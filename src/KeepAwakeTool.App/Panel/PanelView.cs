using System;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Config;
using KeepAwakeTool.Core.Platform;
using KeepAwakeTool.Core.Scheduling;

namespace KeepAwakeTool.App.Panel;

/// <summary>Everything the tray panel shows, computed from one snapshot of app state.</summary>
public sealed record PanelInputs(
    EngineState State,
    PauseReason Reason,
    AppConfig Config,
    TimeSpan Idle,
    DateTimeOffset LocalNow,
    QuickTimer? ActiveTimer,
    DateTimeOffset? TimerStartedAt,
    DateTimeOffset? StopAt,
    DateTimeOffset? LastBlockedAt,
    bool WithinWorkingHours,
    BatteryReading Battery,
    bool CanInjectInput = true);

public enum StatusKind { Stopped, Running, Paused, PowerSave }

public sealed record PanelView
{
    public StatusKind Status { get; init; }
    public string StatusLabel { get; init; } = "";
    public string Subtitle { get; init; } = "";

    /// 0..1 share of the ring that is filled.
    public double RingFraction { get; init; }
    // An Arc with a 360 degree sweep draws nothing, so stop just short of a full circle.
    public double RingSweep => Math.Round(Math.Min(359.9, 360 * Math.Clamp(RingFraction, 0, 1)), 1);
    public string RingBig { get; init; } = "";
    public string RingUnit { get; init; } = "";
    public bool HasRingUnit => RingUnit.Length > 0;
    public string RingTitle { get; init; } = "";
    public string Presence { get; init; } = "";

    public bool IsOn { get; init; }
    public KeepAwakeMode Mode { get; init; }
    public string ModeHelp { get; init; } = "";

    public QuickTimer? SelectedTimer { get; init; }
    public bool UntilFivePmAvailable { get; init; }

    public string HotkeyHint { get; init; } = "";

    public bool HasWarning { get; init; }
    public string WarningTitle { get; init; } = "";
    public string WarningBody { get; init; } = "";

    // Flags for XAML style classes.
    public bool IsRunning => Status == StatusKind.Running;
    public bool IsPaused => Status == StatusKind.Paused;
    public bool IsStopped => Status == StatusKind.Stopped;
    public bool IsPowerSave => Status == StatusKind.PowerSave;
    public bool IsStayActive => Mode == KeepAwakeMode.StayActive;
    public bool IsScreenOff => Mode == KeepAwakeMode.ScreenOff;
    public bool IsPowerSaveMode => Mode == KeepAwakeMode.PowerSave;
    public bool Is30Min => SelectedTimer == QuickTimer.ThirtyMinutes;
    public bool Is1Hour => SelectedTimer == QuickTimer.OneHour;
    public bool IsUntil5 => SelectedTimer == QuickTimer.UntilFivePm;
    public bool IsNoLimit => SelectedTimer == QuickTimer.NoLimit;

    public static PanelView Build(PanelInputs i)
    {
        var cfg = i.Config;
        var mode = KeepAwakeModes.FromConfig(cfg.Power);
        var interval = cfg.Activity.IntervalSeconds;
        var timerActive = i.State != EngineState.Stopped && i.StopAt is not null;

        var view = new PanelView
        {
            IsOn = i.State != EngineState.Stopped,
            Mode = mode,
            ModeHelp = ModeHelpText(mode, cfg),
            SelectedTimer = i.State == EngineState.Stopped ? null : i.ActiveTimer ?? QuickTimer.NoLimit,
            UntilFivePmAvailable = QuickTimers.IsAvailable(QuickTimer.UntilFivePm, i.LocalNow),
            HotkeyHint = cfg.Hotkey.Enabled
                ? $"Pause from anywhere: {cfg.Hotkey.Combination}"
                : "Tip: set a pause hotkey in Settings",
            HasWarning = i.LastBlockedAt is not null && i.State == EngineState.Running,
            WarningTitle = i.LastBlockedAt is { } at ? $"{PlatformText.OsName} blocked a nudge at {DisplayFormat.Clock(at)}" : "",
            WarningBody = "This can happen on the lock screen or when an admin app has focus. KeepAwake keeps trying."
        };
        if (!i.CanInjectInput && i.State != EngineState.Stopped && mode != KeepAwakeMode.PowerSave)
        {
            view = view with
            {
                HasWarning = true,
                WarningTitle = "KeepAwake needs Accessibility permission",
                WarningBody = $"Turn on KeepAwake in {PlatformText.AccessibilityPath} so it can send nudges. Sleep is still blocked meanwhile."
            };
        }

        string running = timerActive
            ? $"Stops at {DisplayFormat.Clock(i.StopAt!.Value.ToOffset(i.LocalNow.Offset))}"
            : "Runs until you turn it off";

        switch (i.State)
        {
            case EngineState.Stopped:
                return view with
                {
                    Status = StatusKind.Stopped, StatusLabel = "Stopped", Subtitle = "Turned off by you",
                    RingFraction = 0, RingBig = "Off", RingTitle = "Not keeping awake",
                    Presence = $"Your {PlatformText.Device} can sleep and Teams may show you as Away."
                };

            case EngineState.Paused:
                view = view with { Status = StatusKind.Paused, StatusLabel = "Paused", RingFraction = 0, RingTitle = "Nudges paused" };
                return i.Reason switch
                {
                    PauseReason.LowBattery => view with
                    {
                        Subtitle = $"Paused on low battery{BatterySuffix(i.Battery)}",
                        RingBig = i.Battery.Percent is int p ? $"{p}%" : "Low",
                        RingTitle = "Low battery",
                        Presence = $"Your {PlatformText.Device} can sleep to save battery. KeepAwake resumes when you plug in."
                    },
                    PauseReason.Locked => view with
                    {
                        Subtitle = $"Paused while your {PlatformText.Device} is locked",
                        RingBig = "Locked",
                        Presence = $"Nudges start again when you unlock your {PlatformText.Device}."
                    },
                    _ => view with
                    {
                        Subtitle = "Paused by you",
                        RingBig = "Paused",
                        Presence = $"Your {PlatformText.Device} stays awake, but Teams may show you as Away until you resume."
                    }
                };

            case EngineState.PowerSave:
                view = view with { Status = StatusKind.PowerSave, StatusLabel = "Power-save", Subtitle = running };
                return timerActive
                    ? WithTimerRing(view, i)
                    : view with
                    {
                        RingFraction = 1, RingBig = "On", RingTitle = "Sleep blocked",
                        Presence = $"No input is sent, so Teams will show Away. Your {PlatformText.Device} won\u2019t sleep."
                    };

            default:
                view = view with { Status = StatusKind.Running, StatusLabel = "Running", Subtitle = running };
                if (!i.WithinWorkingHours)
                {
                    return view with
                    {
                        Subtitle = "Waiting for your working hours",
                        RingFraction = 0, RingBig = "Wait", RingTitle = "Outside working hours",
                        Presence = $"Nudges start again at {cfg.Schedule.StartTime} on your working days."
                    };
                }
                if (timerActive) return WithTimerRing(view, i);

                var secs = (int)Math.Ceiling(Math.Max(0, interval - i.Idle.TotalSeconds));
                return view with
                {
                    RingFraction = interval > 0 ? (double)secs / interval : 0,
                    RingBig = $"{secs} s",
                    RingTitle = "Next nudge",
                    Presence = mode == KeepAwakeMode.ScreenOff
                        ? "Screen turns off after each nudge. Teams still shows Available."
                        : "Teams and Slack keep showing Available."
                };
        }
    }

    private static PanelView WithTimerRing(PanelView view, PanelInputs i)
    {
        var stopAt = i.StopAt!.Value;
        var started = i.TimerStartedAt ?? i.LocalNow;
        var total = (stopAt - started).TotalSeconds;
        var left = TimeSpan.FromSeconds(Math.Max(0, (stopAt - i.LocalNow).TotalSeconds));

        string big, unit;
        if (left.TotalHours >= 1) { big = $"{(int)left.TotalHours}:{left.Minutes:00}"; unit = "hrs left"; }
        else if (left.TotalMinutes >= 1) { big = $"{(int)Math.Ceiling(left.TotalMinutes)}"; unit = "min left"; }
        else { big = $"{(int)Math.Ceiling(left.TotalSeconds)} s"; unit = ""; }

        return view with
        {
            RingFraction = total > 0 ? left.TotalSeconds / total : 0,
            RingBig = big,
            RingUnit = unit,
            RingTitle = $"Awake until {DisplayFormat.Clock(stopAt.ToOffset(i.LocalNow.Offset))}",
            Presence = $"Then it stops by itself and your {PlatformText.Device} can sleep as usual."
        };
    }

    private static string BatterySuffix(BatteryReading b) => b.Percent is int p ? $" ({p}%)" : "";

    public static string ModeHelpText(KeepAwakeMode mode, AppConfig cfg) => mode switch
    {
        KeepAwakeMode.ScreenOff => "Keeps you Available and turns the display off to save power.",
        KeepAwakeMode.PowerSave => "Only stops sleep. No input is sent.",
        _ => cfg.Activity.Mouse.Mode == MouseMode.Jiggle
            ? $"Jiggles the pointer slightly after {DisplayFormat.Interval(cfg.Activity.IntervalSeconds)} idle. Real input resets the timer."
            : $"Sends a tiny invisible input after {DisplayFormat.Interval(cfg.Activity.IntervalSeconds)} idle. Real input resets the timer."
    };
}
