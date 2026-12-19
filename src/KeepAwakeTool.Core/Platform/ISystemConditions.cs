namespace KeepAwakeTool.Core.Platform;

/// <summary>Battery state as reported by the OS. <see cref="Percent"/> is null when unknown.</summary>
public readonly record struct BatteryReading(bool OnBattery, int? Percent)
{
    public static BatteryReading PluggedIn => new(false, null);
}

/// <summary>Live machine conditions that can auto-pause nudging.</summary>
public interface ISystemConditions
{
    bool IsSessionLocked { get; }
    BatteryReading Battery { get; }
}

/// <summary>Default when no platform implementation is wired: never locked, always plugged in.</summary>
public sealed class NoSystemConditions : ISystemConditions
{
    public static readonly NoSystemConditions Instance = new();
    public bool IsSessionLocked => false;
    public BatteryReading Battery => BatteryReading.PluggedIn;
}
