using KeepAwakeTool.App.Panel;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Config;
using KeepAwakeTool.Core.Platform;

namespace KeepAwakeTool.App.ViewModels;

/// <summary>The Activity page: when and how KeepAwake nudges, and when it pauses by itself.</summary>
public sealed class ActivityTabViewModel : SettingsSection
{
    public const int MinIntervalSeconds = 10;
    public const int MaxIntervalSeconds = 240;
    public static readonly int[] BatteryThresholds = { 10, 15, 20, 25, 30, 40, 50 };

    private int _intervalSeconds = 60;
    public int IntervalSeconds
    {
        get => _intervalSeconds;
        set
        {
            if (Set(ref _intervalSeconds, System.Math.Clamp(value, MinIntervalSeconds, MaxIntervalSeconds)))
            {
                OnPropertyChanged(nameof(IntervalValue));
                OnPropertyChanged(nameof(IntervalText));
            }
        }
    }

    /// Slider value; snaps to 5-second steps.
    public double IntervalValue
    {
        get => IntervalSeconds;
        set => IntervalSeconds = (int)(System.Math.Round(value / 5.0) * 5);
    }

    public string IntervalText => DisplayFormat.IntervalLong(IntervalSeconds);

    private MouseMode _mouseMode;
    public MouseMode MouseMode
    {
        get => _mouseMode;
        set
        {
            if (Set(ref _mouseMode, value))
            {
                OnPropertyChanged(nameof(IsInvisible));
                OnPropertyChanged(nameof(IsJiggle));
            }
        }
    }

    public bool IsInvisible { get => MouseMode == MouseMode.Invisible; set { if (value) MouseMode = MouseMode.Invisible; } }
    public bool IsJiggle { get => MouseMode == MouseMode.Jiggle; set { if (value) MouseMode = MouseMode.Jiggle; } }

    private int _jigglePixels = 1;
    public int JigglePixels
    {
        get => _jigglePixels;
        set { if (Set(ref _jigglePixels, System.Math.Clamp(value, 1, 10))) OnPropertyChanged(nameof(JiggleIndex)); }
    }

    public string[] JiggleOptions { get; } = { "1 px", "2 px", "3 px", "4 px", "5 px", "6 px", "7 px", "8 px", "9 px", "10 px" };
    public int JiggleIndex { get => JigglePixels - 1; set { if (value >= 0) JigglePixels = value + 1; } }

    private bool _keystrokeEnabled;
    public bool KeystrokeEnabled { get => _keystrokeEnabled; set => Set(ref _keystrokeEnabled, value); }

    private VirtualKey _keystrokeKey = VirtualKey.F15;
    public VirtualKey KeystrokeKey
    {
        get => _keystrokeKey;
        set { if (Set(ref _keystrokeKey, value)) OnPropertyChanged(nameof(KeyIndex)); }
    }

    public VirtualKey[] Keys { get; } = { VirtualKey.F13, VirtualKey.F14, VirtualKey.F15 };
    public string[] KeyOptions { get; } = { "F13", "F14", "F15" };
    public int KeyIndex
    {
        get => System.Math.Max(0, System.Array.IndexOf(Keys, KeystrokeKey));
        set { if (value >= 0 && value < Keys.Length) KeystrokeKey = Keys[value]; }
    }

    private int _everyNthCycle = 3;
    public int EveryNthCycle
    {
        get => _everyNthCycle;
        set { if (Set(ref _everyNthCycle, System.Math.Clamp(value, 1, 10))) OnPropertyChanged(nameof(EveryNthIndex)); }
    }

    public string[] EveryNthOptions { get; } =
        { "Every nudge", "Every 2nd nudge", "Every 3rd nudge", "Every 4th nudge", "Every 5th nudge",
          "Every 6th nudge", "Every 7th nudge", "Every 8th nudge", "Every 9th nudge", "Every 10th nudge" };
    public int EveryNthIndex { get => EveryNthCycle - 1; set { if (value >= 0) EveryNthCycle = value + 1; } }

    private bool _pauseWhileLocked;
    public bool PauseWhileLocked { get => _pauseWhileLocked; set => Set(ref _pauseWhileLocked, value); }

    private bool _pauseOnLowBattery = true;
    public bool PauseOnLowBattery { get => _pauseOnLowBattery; set => Set(ref _pauseOnLowBattery, value); }

    private int _lowBatteryPercent = 20;
    public int LowBatteryPercent
    {
        get => _lowBatteryPercent;
        set { if (Set(ref _lowBatteryPercent, value)) OnPropertyChanged(nameof(BatteryIndex)); }
    }

    public string[] BatteryOptions { get; } = { "Below 10%", "Below 15%", "Below 20%", "Below 25%", "Below 30%", "Below 40%", "Below 50%" };
    public int BatteryIndex
    {
        get
        {
            var i = System.Array.IndexOf(BatteryThresholds, LowBatteryPercent);
            return i >= 0 ? i : 2;
        }
        set { if (value >= 0 && value < BatteryThresholds.Length) LowBatteryPercent = BatteryThresholds[value]; }
    }

    public ActivityTabViewModel(AppConfig cfg) => Load(cfg);

    protected override void LoadCore(AppConfig cfg)
    {
        IntervalSeconds = cfg.Activity.IntervalSeconds;
        MouseMode = cfg.Activity.Mouse.Mode;
        JigglePixels = cfg.Activity.Mouse.JigglePixels;
        KeystrokeEnabled = cfg.Activity.Keystroke.Enabled;
        KeystrokeKey = cfg.Activity.Keystroke.Key;
        EveryNthCycle = cfg.Activity.Keystroke.EveryNthCycle;
        PauseWhileLocked = cfg.Activity.PauseWhileLocked;
        PauseOnLowBattery = cfg.Power.PauseOnLowBattery;
        LowBatteryPercent = cfg.Power.LowBatteryPercent;
    }

    /// <summary>Puts this page back to the defaults.</summary>
    public void Reset() => LoadAndEdit(ConfigDefaults.Default());

    private void LoadAndEdit(AppConfig defaults)
    {
        IntervalSeconds = defaults.Activity.IntervalSeconds;
        MouseMode = defaults.Activity.Mouse.Mode;
        JigglePixels = defaults.Activity.Mouse.JigglePixels;
        KeystrokeEnabled = defaults.Activity.Keystroke.Enabled;
        KeystrokeKey = defaults.Activity.Keystroke.Key;
        EveryNthCycle = defaults.Activity.Keystroke.EveryNthCycle;
        PauseWhileLocked = defaults.Activity.PauseWhileLocked;
        PauseOnLowBattery = defaults.Power.PauseOnLowBattery;
        LowBatteryPercent = defaults.Power.LowBatteryPercent;
    }

    public ActivityConfig Build() => new()
    {
        IntervalSeconds = IntervalSeconds,
        Mouse = new MouseConfig { Mode = MouseMode, JigglePixels = JigglePixels },
        Keystroke = new KeystrokeConfig { Enabled = KeystrokeEnabled, Key = KeystrokeKey, EveryNthCycle = EveryNthCycle },
        PauseWhileLocked = PauseWhileLocked
    };

    public override AppConfig ApplyTo(AppConfig current) => current with
    {
        Activity = Build(),
        Power = current.Power with { PauseOnLowBattery = PauseOnLowBattery, LowBatteryPercent = LowBatteryPercent }
    };
}
