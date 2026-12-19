using KeepAwakeTool.Core.Platform;

namespace KeepAwakeTool.Core.Tests.Fakes;

public sealed class FakeSystemConditions : ISystemConditions
{
    public bool IsSessionLocked { get; set; }
    public BatteryReading Battery { get; set; } = BatteryReading.PluggedIn;
}
