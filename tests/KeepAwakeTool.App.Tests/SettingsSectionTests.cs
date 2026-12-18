using System;
using FluentAssertions;
using KeepAwakeTool.App.ViewModels;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Config;
using KeepAwakeTool.Core.Platform;
using KeepAwakeTool.Platform.Win;
using Xunit;

namespace KeepAwakeTool.App.Tests;

public class SettingsSectionTests
{
    [Fact]
    public void Activity_page_writes_activity_and_battery_but_keeps_mode()
    {
        var cfg = ConfigDefaults.Default();
        cfg = cfg with { Power = KeepAwakeModes.Apply(cfg.Power, KeepAwakeMode.ScreenOff) };
        var vm = new ActivityTabViewModel(cfg)
        {
            IntervalSeconds = 90,
            MouseMode = MouseMode.Jiggle,
            JigglePixels = 3,
            KeystrokeEnabled = true,
            PauseWhileLocked = true,
            PauseOnLowBattery = false,
            BatteryIndex = 0
        };

        var next = vm.ApplyTo(cfg);

        next.Activity.IntervalSeconds.Should().Be(90);
        next.Activity.Mouse.Mode.Should().Be(MouseMode.Jiggle);
        next.Activity.Mouse.JigglePixels.Should().Be(3);
        next.Activity.Keystroke.Enabled.Should().BeTrue();
        next.Activity.PauseWhileLocked.Should().BeTrue();
        next.Power.PauseOnLowBattery.Should().BeFalse();
        next.Power.LowBatteryPercent.Should().Be(10);
        next.Power.ForceDisplayOffAfterInjection.Should().BeTrue("the Activity page must not reset the mode");
    }

    [Fact]
    public void Slider_snaps_to_five_seconds_and_clamps()
    {
        var vm = new ActivityTabViewModel(ConfigDefaults.Default());
        vm.IntervalValue = 47;
        vm.IntervalSeconds.Should().Be(45);
        vm.IntervalValue = 500;
        vm.IntervalSeconds.Should().Be(240);
        vm.IntervalText.Should().Be("4 minutes");
    }

    [Fact]
    public void Reset_restores_activity_defaults_and_counts_as_an_edit()
    {
        var vm = new ActivityTabViewModel(ConfigDefaults.Default()) { IntervalSeconds = 200, KeystrokeEnabled = true };
        var edits = 0;
        vm.Edited += () => edits++;
        vm.Reset();
        vm.IntervalSeconds.Should().Be(60);
        vm.KeystrokeEnabled.Should().BeFalse();
        edits.Should().BeGreaterThan(0);
    }

    [Fact]
    public void Load_does_not_raise_Edited()
    {
        var vm = new ActivityTabViewModel(ConfigDefaults.Default());
        var edits = 0;
        vm.Edited += () => edits++;
        vm.Load(ConfigDefaults.Default() with { Activity = new ActivityConfig { IntervalSeconds = 120 } });
        vm.IntervalSeconds.Should().Be(120);
        edits.Should().Be(0);
    }

    [Fact]
    public void General_page_keeps_first_run_flag()
    {
        var cfg = ConfigDefaults.Default() with { Ui = new UiConfig { FirstRunCompleted = true } };
        var vm = new GeneralTabViewModel(cfg) { ThemeIndex = 2, AutoStartOnLogin = true, ShowHeartbeatAnimation = true };
        var next = vm.ApplyTo(cfg);
        next.Ui.Theme.Should().Be("Dark");
        next.Ui.FirstRunCompleted.Should().BeTrue();
        next.Ui.ShowHeartbeatAnimation.Should().BeTrue();
        next.Startup.AutoStartOnLogin.Should().BeTrue();
    }

    [Theory]
    [InlineData(KeepAwakeMode.StayActive, false, false)]
    [InlineData(KeepAwakeMode.ScreenOff, true, false)]
    [InlineData(KeepAwakeMode.PowerSave, false, true)]
    public void Power_page_maps_mode_to_flags(KeepAwakeMode mode, bool s1, bool s3)
    {
        var cfg = ConfigDefaults.Default();
        var vm = new PowerTabViewModel(cfg) { Mode = mode };
        var next = vm.ApplyTo(cfg);
        next.Power.ForceDisplayOffAfterInjection.Should().Be(s1);
        next.Power.PowerSaveMode.Should().Be(s3);
        next.Power.PauseOnLowBattery.Should().Be(cfg.Power.PauseOnLowBattery);
    }

    [Fact]
    public void Schedule_time_picker_maps_to_text()
    {
        var vm = new ScheduleTabViewModel(ConfigDefaults.Default());
        vm.StartTimeValue = new TimeSpan(8, 30, 0);
        vm.EndTimeValue = new TimeSpan(17, 0, 0);
        vm.Sat = true;
        var next = vm.ApplyTo(ConfigDefaults.Default());
        next.Schedule.StartTime.Should().Be("08:30");
        next.Schedule.EndTime.Should().Be("17:00");
        next.Schedule.Days.Should().Contain(DayOfWeek.Saturday);
    }

    [Fact]
    public void Settings_build_keeps_values_no_page_shows()
    {
        var cfg = ConfigDefaults.Default() with { Ui = new UiConfig { FirstRunCompleted = true }, SchemaVersion = 1 };
        var vm = new SettingsViewModel(cfg);
        vm.BuildConfig(cfg).Should().Be(cfg);
    }

    [Fact]
    public void Settings_edit_is_reported_once_per_change()
    {
        var vm = new SettingsViewModel(ConfigDefaults.Default());
        var edits = 0;
        vm.Edited += () => edits++;
        vm.Hotkey.Enabled = true;
        edits.Should().Be(1);
    }

    [Fact]
    public void Hotkey_recording_saves_when_it_ends()
    {
        var vm = new HotkeyTabViewModel(ConfigDefaults.Default());
        var edits = 0;
        vm.Edited += () => edits++;
        vm.BeginRecording();
        vm.IsRecording.Should().BeTrue();
        vm.EndRecording();
        vm.IsRecording.Should().BeFalse();
        edits.Should().Be(1);
    }

    [Fact]
    public void Page_names_select_pages()
    {
        var vm = new SettingsViewModel(ConfigDefaults.Default());
        vm.IsActivityPage.Should().BeTrue();
        vm.ShowPage("about");
        vm.IsAboutPage.Should().BeTrue();
        vm.PageTitle.Should().Be("About");
    }

    [Theory]
    [InlineData(1, 8, 55, false, 55)]   // plugged in
    [InlineData(0, 8, 14, true, 14)]    // on battery
    [InlineData(0, 128, 255, false, null)] // desktop with no battery
    [InlineData(255, 255, 255, false, null)] // unknown
    public void Battery_status_mapping(int ac, int flag, int percent, bool onBattery, int? expected)
    {
        var r = WindowsSystemConditions.FromStatus((byte)ac, (byte)flag, (byte)percent);
        r.OnBattery.Should().Be(onBattery);
        r.Percent.Should().Be(expected);
    }
}
