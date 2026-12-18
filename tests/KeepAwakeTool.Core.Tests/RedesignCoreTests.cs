using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Config;
using KeepAwakeTool.Core.Scheduling;
using KeepAwakeTool.Core.Tests.Fakes;
using Xunit;

namespace KeepAwakeTool.Core.Tests;

public class RedesignCoreTests
{
    [Fact]
    public void Key_press_is_off_by_default()
        => ConfigDefaults.Default().Activity.Keystroke.Enabled.Should().BeFalse();

    [Fact]
    public void Pause_while_locked_is_off_and_low_battery_pause_is_on_at_20_percent_by_default()
    {
        var cfg = ConfigDefaults.Default();
        cfg.Activity.PauseWhileLocked.Should().BeFalse();
        cfg.Power.PauseOnLowBattery.Should().BeTrue();
        cfg.Power.LowBatteryPercent.Should().Be(20);
        cfg.Ui.FirstRunCompleted.Should().BeFalse();
    }

    [Theory]
    [InlineData(1, 5)]
    [InlineData(99, 50)]
    [InlineData(25, 25)]
    public void LowBatteryPercent_is_clamped(int input, int expected)
    {
        var cfg = new AppConfig { Power = new PowerConfig { LowBatteryPercent = input } };
        ConfigClamping.Sanitize(cfg).Power.LowBatteryPercent.Should().Be(expected);
    }

    [Theory]
    [InlineData(false, false, KeepAwakeMode.StayActive)]
    [InlineData(true, false, KeepAwakeMode.ScreenOff)]
    [InlineData(false, true, KeepAwakeMode.PowerSave)]
    [InlineData(true, true, KeepAwakeMode.PowerSave)]
    public void Mode_is_read_from_the_power_flags(bool s1, bool s3, KeepAwakeMode expected)
        => KeepAwakeModes.FromConfig(new PowerConfig { ForceDisplayOffAfterInjection = s1, PowerSaveMode = s3 })
            .Should().Be(expected);

    [Theory]
    [InlineData(KeepAwakeMode.StayActive, false, false)]
    [InlineData(KeepAwakeMode.ScreenOff, true, false)]
    [InlineData(KeepAwakeMode.PowerSave, false, true)]
    public void Mode_sets_the_power_flags_and_keeps_other_power_settings(KeepAwakeMode mode, bool s1, bool s3)
    {
        var before = new PowerConfig { ForceDisplayOffAfterInjection = true, PowerSaveMode = true, LowBatteryPercent = 30 };
        var after = KeepAwakeModes.Apply(before, mode);
        after.ForceDisplayOffAfterInjection.Should().Be(s1);
        after.PowerSaveMode.Should().Be(s3);
        after.LowBatteryPercent.Should().Be(30);
    }

    [Fact]
    public void Quick_timer_deadlines()
    {
        var now = new DateTimeOffset(2026, 12, 18, 14, 15, 0, TimeSpan.FromHours(11));
        QuickTimers.Deadline(QuickTimer.ThirtyMinutes, now).Should().Be(now.AddMinutes(30));
        QuickTimers.Deadline(QuickTimer.OneHour, now).Should().Be(now.AddHours(1));
        QuickTimers.Deadline(QuickTimer.UntilFivePm, now)
            .Should().Be(new DateTimeOffset(2026, 12, 18, 17, 0, 0, TimeSpan.FromHours(11)));
        QuickTimers.Deadline(QuickTimer.NoLimit, now).Should().BeNull();
    }

    [Fact]
    public void Until_five_pm_is_not_offered_after_five()
    {
        var evening = new DateTimeOffset(2026, 12, 18, 17, 0, 0, TimeSpan.Zero);
        QuickTimers.IsAvailable(QuickTimer.UntilFivePm, evening).Should().BeFalse();
        QuickTimers.Deadline(QuickTimer.UntilFivePm, evening).Should().BeNull();
        QuickTimers.IsAvailable(QuickTimer.OneHour, evening).Should().BeTrue();
    }

    [Fact]
    public async Task Blocked_nudge_is_recorded_and_cleared_by_the_next_accepted_one()
    {
        var clock = new FakeClock();
        var input = new FakeInputSimulator { Accept = false };
        var engine = new ActivityEngine(input, new FakeIdleMonitor(), new FakePowerManager(), clock, ConfigDefaults.Default());
        int blocked = 0, injected = 0;
        engine.InjectionBlocked += () => blocked++;
        engine.Injected += () => injected++;

        await engine.TickAsync(CancellationToken.None);
        engine.LastBlockedAt.Should().Be(clock.LocalNow);
        blocked.Should().Be(1);
        injected.Should().Be(0);

        input.Accept = true;
        await engine.TickAsync(CancellationToken.None);
        engine.LastBlockedAt.Should().BeNull();
        injected.Should().Be(1);
    }
}
