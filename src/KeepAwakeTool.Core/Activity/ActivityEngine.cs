using System;
using System.Threading;
using System.Threading.Tasks;
using KeepAwakeTool.Core.Config;
using KeepAwakeTool.Core.Platform;

namespace KeepAwakeTool.Core.Activity;

public sealed class ActivityEngine
{
    private readonly IInputSimulator _input;
    private readonly IIdleMonitor _idle;
    private readonly IPowerManager _power;
    private readonly IClock _clock;
    private readonly IPermissionGate _gate;
    private AppConfig _config;
    private long _injectionCount;

    public ActivityEngine(IInputSimulator input, IIdleMonitor idle, IPowerManager power,
        IClock clock, AppConfig config, IPermissionGate? permissionGate = null)
    {
        _input = input; _idle = idle; _power = power; _clock = clock; _config = config;
        _gate = permissionGate ?? new AlwaysAllowPermissionGate();
    }

    /// <summary>Raised after a nudge the OS accepted.</summary>
    public event Action? Injected;

    /// <summary>Raised when the OS refused a nudge. Raised on the engine pump thread.</summary>
    public event Action? InjectionBlocked;

    public AppConfig Config => _config;
    public bool HotkeyPaused { get; set; }
    public bool WithinWorkingHours { get; set; } = true;

    /// <summary>Local time of the most recent refused nudge; cleared by the next accepted one.</summary>
    public DateTimeOffset? LastBlockedAt { get; private set; }

    public void UpdateConfig(AppConfig newConfig) => _config = newConfig;

    public async Task TickAsync(CancellationToken ct)
    {
        if (_config.Power.PowerSaveMode) return;
        if (!WithinWorkingHours) return;
        if (HotkeyPaused) return;
        if (_idle.TimeSinceLastUserInput() < TimeSpan.FromSeconds(_config.Activity.IntervalSeconds)) return;
        if (!_gate.CanInjectInput) return;

        var ok = _input.MoveMouse(_config.Activity.Mouse.Mode, _config.Activity.Mouse.JigglePixels);
        _injectionCount++;

        if (_config.Activity.Keystroke.Enabled && (_injectionCount % _config.Activity.Keystroke.EveryNthCycle == 0))
            ok &= _input.SendKey(_config.Activity.Keystroke.Key);

        if (ok)
        {
            LastBlockedAt = null;
            Injected?.Invoke();
        }
        else
        {
            LastBlockedAt = _clock.LocalNow;
            InjectionBlocked?.Invoke();
        }

        if (_config.Power.ForceDisplayOffAfterInjection)
        {
            await _clock.DelayAsync(TimeSpan.FromMilliseconds(200), ct);
            _power.ForceDisplayOff();
        }
    }
}
