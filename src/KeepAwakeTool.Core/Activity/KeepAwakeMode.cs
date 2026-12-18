using KeepAwakeTool.Core.Config;

namespace KeepAwakeTool.Core.Activity;

/// <summary>
/// The three user-facing modes. They map onto the two power flags in config:
/// Stay active = neither, Screen off = S1, Power-save = S3.
/// </summary>
public enum KeepAwakeMode { StayActive, ScreenOff, PowerSave }

public static class KeepAwakeModes
{
    public static KeepAwakeMode FromConfig(PowerConfig power) =>
        power.PowerSaveMode ? KeepAwakeMode.PowerSave
        : power.ForceDisplayOffAfterInjection ? KeepAwakeMode.ScreenOff
        : KeepAwakeMode.StayActive;

    public static PowerConfig Apply(PowerConfig power, KeepAwakeMode mode) => power with
    {
        ForceDisplayOffAfterInjection = mode == KeepAwakeMode.ScreenOff,
        PowerSaveMode = mode == KeepAwakeMode.PowerSave
    };
}
