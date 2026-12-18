using System;
using System.Threading;
using System.Threading.Tasks;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Config;
using KeepAwakeTool.Core.Platform;

namespace KeepAwakeTool.Core.Scheduling;

public sealed class Scheduler
{
    private readonly ActivityEngine _engine;
    private readonly Func<AppConfig> _configProvider;
    private readonly IClock _clock;
    private readonly ISystemConditions _conditions;

    public Scheduler(ActivityEngine engine, Func<AppConfig> configProvider, IClock clock,
                     ISystemConditions? conditions = null)
    {
        _engine = engine; _configProvider = configProvider; _clock = clock;
        _conditions = conditions ?? NoSystemConditions.Instance;
    }

    public EngineState State { get; private set; } = EngineState.Stopped;
    public PauseReason PauseReason { get; private set; } = PauseReason.None;

    /// <summary>The quick timer the user picked, or null when none is running.</summary>
    public QuickTimer? ActiveTimer { get; private set; }
    public DateTimeOffset? TimerStartedAt { get; private set; }
    public DateTimeOffset? StopAt { get; private set; }

    /// <summary>False when stopped, or when paused for low battery so the PC can sleep.</summary>
    public bool ShouldHoldSystemAwake =>
        State != EngineState.Stopped && PauseReason != PauseReason.LowBattery;

    /// <summary>Raised when <see cref="State"/> or <see cref="PauseReason"/> changes.</summary>
    public event EventHandler<EngineState>? StateChanged;

    /// <summary>Raised when a quick timer reaches its stop time and the scheduler stops.</summary>
    public event EventHandler? TimerExpired;

    public bool IsWithinWorkingHours => _engine.WithinWorkingHours;

    public void Start() => SetState(EvaluateState());

    /// <summary>Turn keeping-awake on from the tray panel or first-run screen. Clears a user pause.</summary>
    public void TurnOn(QuickTimer timer = QuickTimer.NoLimit)
    {
        var now = _clock.LocalNow;
        var deadline = QuickTimers.Deadline(timer, now);
        if (deadline is null)
        {
            ClearTimer();
        }
        else
        {
            ActiveTimer = timer;
            TimerStartedAt = now;
            StopAt = deadline;
        }
        _engine.HotkeyPaused = false;
        SetState(EvaluateState());
    }

    public void Stop()
    {
        ClearTimer();
        _engine.HotkeyPaused = false;
        SetState(EngineState.Stopped);
    }

    public void TogglePause()
    {
        if (State == EngineState.Stopped) return;
        if (State == EngineState.Paused && _engine.HotkeyPaused)
            _engine.HotkeyPaused = false;
        else if (State is EngineState.Running or EngineState.Paused)
            _engine.HotkeyPaused = true;
        SetState(EvaluateState());
    }

    public void ApplyConfig(AppConfig cfg)
    {
        _engine.UpdateConfig(cfg);
        if (State != EngineState.Stopped) SetState(EvaluateState());
    }

    public async Task RunOneTickAsync(CancellationToken ct)
    {
        var cfg = _configProvider();
        _engine.UpdateConfig(cfg);
        if (State == EngineState.Stopped) return;

        if (StopAt is { } stopAt && _clock.UtcNow >= stopAt)
        {
            Stop();
            TimerExpired?.Invoke(this, EventArgs.Empty);
            return;
        }

        _engine.WithinWorkingHours = WorkingHoursPolicy.IsWithinWindow(cfg.Schedule, _clock.LocalNow);
        SetState(EvaluateState());
        if (State == EngineState.Running) await _engine.TickAsync(ct);
    }

    private void ClearTimer()
    {
        ActiveTimer = null;
        TimerStartedAt = null;
        StopAt = null;
    }

    private (EngineState, PauseReason) EvaluateState()
    {
        var cfg = _configProvider();
        if (cfg.Power.PauseOnLowBattery && IsLowBattery(_conditions.Battery, cfg.Power.LowBatteryPercent))
            return (EngineState.Paused, PauseReason.LowBattery);
        if (cfg.Power.PowerSaveMode) return (EngineState.PowerSave, PauseReason.None);
        if (_engine.HotkeyPaused) return (EngineState.Paused, PauseReason.User);
        if (cfg.Activity.PauseWhileLocked && _conditions.IsSessionLocked)
            return (EngineState.Paused, PauseReason.Locked);
        return (EngineState.Running, PauseReason.None);
    }

    public static bool IsLowBattery(BatteryReading battery, int thresholdPercent) =>
        battery.OnBattery && battery.Percent is int p && p < thresholdPercent;

    private void SetState((EngineState state, PauseReason reason) next) => SetState(next.state, next.reason);

    private void SetState(EngineState next, PauseReason reason = PauseReason.None)
    {
        if (State == next && PauseReason == reason) return;
        State = next;
        PauseReason = reason;
        StateChanged?.Invoke(this, next);
    }
}
