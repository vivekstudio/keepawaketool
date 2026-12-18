using System.Linq;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Platform;

namespace KeepAwakeTool.Core.Config;

public sealed record AppConfig
{
    public int SchemaVersion { get; init; } = 1;
    public ActivityConfig Activity { get; init; } = new();
    public PowerConfig Power { get; init; } = new();
    public ScheduleConfig Schedule { get; init; } = new();
    public HotkeyConfig Hotkey { get; init; } = new();
    public StartupConfig Startup { get; init; } = new();
    public UiConfig Ui { get; init; } = new();
}

public sealed record ActivityConfig
{
    public int IntervalSeconds { get; init; } = 60;
    public MouseConfig Mouse { get; init; } = new();
    public KeystrokeConfig Keystroke { get; init; } = new();

    /// <summary>
    /// Off by default: staying Available on the lock screen (e.g. during meetings) is the
    /// original design intent. When on, nudges pause while the Windows session is locked.
    /// </summary>
    public bool PauseWhileLocked { get; init; } = false;
}

public sealed record MouseConfig
{
    public MouseMode Mode { get; init; } = MouseMode.Invisible;
    public int JigglePixels { get; init; } = 1;
}

public sealed record KeystrokeConfig
{
    // Off by default: Teams rarely needs a key press, and some apps react to F13-F15.
    public bool Enabled { get; init; } = false;
    public VirtualKey Key { get; init; } = VirtualKey.F15;
    public int EveryNthCycle { get; init; } = 3;
}

public sealed record PowerConfig
{
    public bool ForceDisplayOffAfterInjection { get; init; } = false;
    public bool PowerSaveMode { get; init; } = false;

    /// <summary>When unplugged and the battery drops below <see cref="LowBatteryPercent"/>,
    /// pause nudges and let the PC sleep. Resumes when plugged in.</summary>
    public bool PauseOnLowBattery { get; init; } = true;
    public int LowBatteryPercent { get; init; } = 20;
}

public sealed record ScheduleConfig
{
    public bool Enabled { get; init; } = false;
    public string StartTime { get; init; } = "09:00";
    public string EndTime { get; init; } = "18:00";
    public IReadOnlyList<DayOfWeek> Days { get; init; } = new[]
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
    };

    public bool Equals(ScheduleConfig? other) =>
        other is not null
        && Enabled == other.Enabled
        && StartTime == other.StartTime
        && EndTime == other.EndTime
        && Days.SequenceEqual(other.Days);

    public override int GetHashCode()
    {
        var h = new HashCode();
        h.Add(Enabled);
        h.Add(StartTime);
        h.Add(EndTime);
        foreach (var d in Days) h.Add(d);
        return h.ToHashCode();
    }
}

public sealed record HotkeyConfig
{
    public bool Enabled { get; init; } = false;
    public string Combination { get; init; } = "Ctrl+Alt+P";
}

public sealed record StartupConfig
{
    public bool AutoStartOnLogin { get; init; } = false;
    public bool StartMinimizedToTray { get; init; } = true;
}

public sealed record UiConfig
{
    public string Theme { get; init; } = "System";
    public bool ShowHeartbeatAnimation { get; init; } = false;

    /// <summary>Set once the welcome screen has been shown and closed.</summary>
    public bool FirstRunCompleted { get; init; } = false;
}
