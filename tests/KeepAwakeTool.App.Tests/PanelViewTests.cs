using System;
using FluentAssertions;
using KeepAwakeTool.App.Panel;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Config;
using KeepAwakeTool.Core.Platform;
using KeepAwakeTool.Core.Scheduling;
using Xunit;

namespace KeepAwakeTool.App.Tests;

public class PanelViewTests
{
    private static readonly DateTimeOffset Morning = new(2026, 12, 18, 9, 0, 0, TimeSpan.FromHours(11));

    private static PanelInputs Inputs(
        EngineState state = EngineState.Running,
        PauseReason reason = PauseReason.None,
        AppConfig? cfg = null,
        int idleSeconds = 18,
        DateTimeOffset? now = null,
        QuickTimer? timer = null,
        DateTimeOffset? started = null,
        DateTimeOffset? stopAt = null,
        DateTimeOffset? blockedAt = null,
        bool withinHours = true,
        BatteryReading? battery = null,
        bool canInject = true) =>
        new(state, reason, cfg ?? ConfigDefaults.Default(), TimeSpan.FromSeconds(idleSeconds),
            now ?? Morning, timer, started, stopAt, blockedAt, withinHours, battery ?? BatteryReading.PluggedIn,
            canInject);

    [Fact]
    public void Missing_input_permission_shows_the_accessibility_notice()
    {
        var v = PanelView.Build(Inputs(canInject: false));
        v.HasWarning.Should().BeTrue();
        v.WarningTitle.Should().Be("KeepAwake needs Accessibility permission");
        v.WarningBody.Should().Contain("Privacy & Security > Accessibility");
    }

    [Fact]
    public void Missing_input_permission_is_not_a_problem_when_stopped_or_in_power_save()
    {
        PanelView.Build(Inputs(state: EngineState.Stopped, canInject: false)).HasWarning.Should().BeFalse();

        var powerSave = ConfigDefaults.Default() with
        {
            Power = ConfigDefaults.Default().Power with { PowerSaveMode = true }
        };
        PanelView.Build(Inputs(state: EngineState.PowerSave, cfg: powerSave, canInject: false))
            .HasWarning.Should().BeFalse();
    }

    [Fact]
    public void Windows_wording_is_used_on_windows()
    {
        // CI runs the App tests on Windows.
        PlatformText.Device.Should().Be("PC");
        PlatformText.OsName.Should().Be("Windows");
    }

    [Fact]
    public void Running_shows_seconds_to_next_nudge()
    {
        var v = PanelView.Build(Inputs(idleSeconds: 18));
        v.StatusLabel.Should().Be("Running");
        v.RingBig.Should().Be("42 s");
        v.RingTitle.Should().Be("Next nudge");
        v.IsOn.Should().BeTrue();
        v.SelectedTimer.Should().Be(QuickTimer.NoLimit);
        v.RingSweep.Should().BeApproximately(252, 0.1);
    }

    [Fact]
    public void Timer_shows_time_left_and_stop_time()
    {
        var started = Morning;
        var stop = Morning.AddHours(8);
        var v = PanelView.Build(Inputs(timer: QuickTimer.UntilFivePm, started: started, stopAt: stop,
            now: Morning.AddHours(5).AddMinutes(15)));
        v.RingBig.Should().Be("2:45");
        v.RingUnit.Should().Be("hrs left");
        v.RingTitle.Should().Be("Awake until 5 PM");
        v.Subtitle.Should().Be("Stops at 5 PM");
        v.IsUntil5.Should().BeTrue();
    }

    [Fact]
    public void Short_timer_counts_minutes()
    {
        var v = PanelView.Build(Inputs(timer: QuickTimer.ThirtyMinutes, started: Morning,
            stopAt: Morning.AddMinutes(30), now: Morning.AddMinutes(10)));
        v.RingBig.Should().Be("20");
        v.RingUnit.Should().Be("min left");
    }

    [Fact]
    public void Full_ring_never_reaches_360_degrees()
    {
        var v = PanelView.Build(Inputs(idleSeconds: 0));
        v.RingSweep.Should().BeLessThan(360);
    }

    [Fact]
    public void Stopped_is_off()
    {
        var v = PanelView.Build(Inputs(state: EngineState.Stopped));
        v.StatusLabel.Should().Be("Stopped");
        v.IsOn.Should().BeFalse();
        v.SelectedTimer.Should().BeNull();
        v.IsStopped.Should().BeTrue();
    }

    [Fact]
    public void Power_save_blocks_sleep_without_input()
    {
        var cfg = ConfigDefaults.Default();
        cfg = cfg with { Power = KeepAwakeModes.Apply(cfg.Power, KeepAwakeMode.PowerSave) };
        var v = PanelView.Build(Inputs(state: EngineState.PowerSave, cfg: cfg));
        v.StatusLabel.Should().Be("Power-save");
        v.RingTitle.Should().Be("Sleep blocked");
        v.IsPowerSaveMode.Should().BeTrue();
    }

    [Theory]
    [InlineData(PauseReason.User, "Paused by you", "Paused")]
    [InlineData(PauseReason.Locked, "Paused while your PC is locked", "Locked")]
    public void Paused_explains_why(PauseReason reason, string subtitle, string big)
    {
        var v = PanelView.Build(Inputs(state: EngineState.Paused, reason: reason));
        v.Subtitle.Should().Be(subtitle);
        v.RingBig.Should().Be(big);
        v.IsPaused.Should().BeTrue();
    }

    [Fact]
    public void Low_battery_pause_shows_percent()
    {
        var v = PanelView.Build(Inputs(state: EngineState.Paused, reason: PauseReason.LowBattery,
            battery: new BatteryReading(true, 14)));
        v.RingBig.Should().Be("14%");
        v.Subtitle.Should().Be("Paused on low battery (14%)");
    }

    [Fact]
    public void Blocked_nudge_shows_warning_while_running()
    {
        var v = PanelView.Build(Inputs(blockedAt: Morning.AddMinutes(-3)));
        v.HasWarning.Should().BeTrue();
        v.WarningTitle.Should().Be("Windows blocked a nudge at 8:57 AM");
    }

    [Fact]
    public void Blocked_warning_hidden_when_stopped()
    {
        PanelView.Build(Inputs(state: EngineState.Stopped, blockedAt: Morning)).HasWarning.Should().BeFalse();
    }

    [Fact]
    public void Hotkey_hint_names_the_combination()
    {
        var cfg = ConfigDefaults.Default() with { Hotkey = new HotkeyConfig { Enabled = true, Combination = "Ctrl+Alt+P" } };
        PanelView.Build(Inputs(cfg: cfg)).HotkeyHint.Should().Be("Pause from anywhere: Ctrl+Alt+P");
        PanelView.Build(Inputs()).HotkeyHint.Should().Be("Tip: set a pause hotkey in Settings");
    }

    [Fact]
    public void Outside_working_hours_waits()
    {
        var v = PanelView.Build(Inputs(withinHours: false));
        v.RingTitle.Should().Be("Outside working hours");
    }

    [Fact]
    public void Until_five_pm_not_offered_in_the_evening()
    {
        var evening = new DateTimeOffset(2026, 12, 18, 18, 0, 0, TimeSpan.FromHours(11));
        PanelView.Build(Inputs(now: evening)).UntilFivePmAvailable.Should().BeFalse();
        PanelView.Build(Inputs()).UntilFivePmAvailable.Should().BeTrue();
    }

    [Theory]
    [InlineData(30, "30 s")]
    [InlineData(60, "1 min")]
    [InlineData(150, "2 min 30 s")]
    public void Interval_text(int seconds, string expected) => DisplayFormat.Interval(seconds).Should().Be(expected);
}
