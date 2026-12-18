using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Config;
using KeepAwakeTool.Core.Platform;
using KeepAwakeTool.Core.Scheduling;
using KeepAwakeTool.Core.Tests.Fakes;
using Xunit;

namespace KeepAwakeTool.Core.Tests;

/// Quick timers, the on/off switch and automatic pauses (locked, low battery).
public class SchedulerRedesignTests
{
    private readonly FakeClock _clock = new();
    private readonly FakeInputSimulator _input = new();
    private readonly FakeIdleMonitor _idle = new() { Value = TimeSpan.FromMinutes(5) };
    private readonly FakePowerManager _power = new();
    private readonly FakeSystemConditions _conditions = new();
    private AppConfig _cfg = ConfigDefaults.Default();

    private Scheduler Build()
    {
        var engine = new ActivityEngine(_input, _idle, _power, _clock, _cfg);
        return new Scheduler(engine, () => _cfg, _clock, _conditions);
    }

    [Fact]
    public async Task Stopped_scheduler_stays_stopped_and_sends_nothing_on_tick()
    {
        var s = Build();
        s.Start();
        s.Stop();
        await s.RunOneTickAsync(CancellationToken.None);
        s.State.Should().Be(EngineState.Stopped);
        _input.MouseMoves.Should().BeEmpty();
        s.ShouldHoldSystemAwake.Should().BeFalse();
    }

    [Fact]
    public void TurnOn_from_stopped_runs_and_clears_a_user_pause()
    {
        var s = Build();
        s.Start();
        s.TogglePause();
        s.State.Should().Be(EngineState.Paused);
        s.TurnOn();
        s.State.Should().Be(EngineState.Running);
        s.ActiveTimer.Should().BeNull();
        s.ShouldHoldSystemAwake.Should().BeTrue();
    }

    [Fact]
    public async Task Quick_timer_stops_when_its_time_is_up()
    {
        var s = Build();
        var expired = 0;
        s.TimerExpired += (_, _) => expired++;
        s.TurnOn(QuickTimer.ThirtyMinutes);
        s.ActiveTimer.Should().Be(QuickTimer.ThirtyMinutes);
        s.StopAt.Should().Be(_clock.LocalNow.AddMinutes(30));

        _clock.Advance(TimeSpan.FromMinutes(29));
        await s.RunOneTickAsync(CancellationToken.None);
        s.State.Should().Be(EngineState.Running);

        _clock.Advance(TimeSpan.FromMinutes(1));
        await s.RunOneTickAsync(CancellationToken.None);
        s.State.Should().Be(EngineState.Stopped);
        s.ActiveTimer.Should().BeNull();
        expired.Should().Be(1);
    }

    [Fact]
    public void Picking_no_limit_clears_an_earlier_timer()
    {
        var s = Build();
        s.TurnOn(QuickTimer.OneHour);
        s.TurnOn(QuickTimer.NoLimit);
        s.StopAt.Should().BeNull();
        s.ActiveTimer.Should().BeNull();
    }

    [Fact]
    public async Task Pauses_while_locked_only_when_the_option_is_on()
    {
        _conditions.IsSessionLocked = true;
        var s = Build();
        s.Start();
        await s.RunOneTickAsync(CancellationToken.None);
        s.State.Should().Be(EngineState.Running, "staying Available on the lock screen is the default");
        _input.MouseMoves.Should().ContainSingle();

        _cfg = _cfg with { Activity = _cfg.Activity with { PauseWhileLocked = true } };
        await s.RunOneTickAsync(CancellationToken.None);
        s.State.Should().Be(EngineState.Paused);
        s.PauseReason.Should().Be(PauseReason.Locked);
        s.ShouldHoldSystemAwake.Should().BeTrue();
        _input.MouseMoves.Should().ContainSingle();

        _conditions.IsSessionLocked = false;
        await s.RunOneTickAsync(CancellationToken.None);
        s.State.Should().Be(EngineState.Running);
    }

    [Fact]
    public async Task Low_battery_pauses_and_lets_the_pc_sleep_until_plugged_in()
    {
        _conditions.Battery = new BatteryReading(OnBattery: true, Percent: 15);
        var s = Build();
        s.Start();
        await s.RunOneTickAsync(CancellationToken.None);
        s.State.Should().Be(EngineState.Paused);
        s.PauseReason.Should().Be(PauseReason.LowBattery);
        s.ShouldHoldSystemAwake.Should().BeFalse();
        _input.MouseMoves.Should().BeEmpty();

        _conditions.Battery = new BatteryReading(OnBattery: false, Percent: 15);
        await s.RunOneTickAsync(CancellationToken.None);
        s.State.Should().Be(EngineState.Running);
    }

    [Fact]
    public async Task Low_battery_pause_can_be_turned_off()
    {
        _conditions.Battery = new BatteryReading(true, 5);
        _cfg = _cfg with { Power = _cfg.Power with { PauseOnLowBattery = false } };
        var s = Build();
        s.Start();
        await s.RunOneTickAsync(CancellationToken.None);
        s.State.Should().Be(EngineState.Running);
    }

    [Theory]
    [InlineData(true, 19, 20, true)]
    [InlineData(true, 20, 20, false)]
    [InlineData(false, 5, 20, false)]
    [InlineData(true, null, 20, false)]
    public void IsLowBattery_threshold(bool onBattery, int? percent, int threshold, bool expected)
        => Scheduler.IsLowBattery(new BatteryReading(onBattery, percent), threshold).Should().Be(expected);

    [Fact]
    public void StateChanged_fires_when_only_the_pause_reason_changes()
    {
        _cfg = _cfg with { Activity = _cfg.Activity with { PauseWhileLocked = true } };
        _conditions.IsSessionLocked = true;
        var s = Build();
        s.Start();
        s.PauseReason.Should().Be(PauseReason.Locked);
        var fired = 0;
        s.StateChanged += (_, _) => fired++;
        s.TogglePause();
        s.State.Should().Be(EngineState.Paused);
        s.PauseReason.Should().Be(PauseReason.User);
        fired.Should().Be(1);
    }

    [Fact]
    public void TogglePause_does_nothing_when_stopped()
    {
        var s = Build();
        s.TogglePause();
        s.State.Should().Be(EngineState.Stopped);
    }
}
