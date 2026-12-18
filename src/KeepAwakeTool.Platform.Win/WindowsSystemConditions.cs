using System.Runtime.InteropServices;
using KeepAwakeTool.Core.Platform;

namespace KeepAwakeTool.Platform.Win;

/// <summary>
/// Lock state is pushed in by the app (from SystemEvents.SessionSwitch);
/// battery state is read on demand with GetSystemPowerStatus.
/// </summary>
public sealed class WindowsSystemConditions : ISystemConditions
{
    private volatile bool _locked;

    public bool IsSessionLocked => _locked;

    public void SetSessionLocked(bool locked) => _locked = locked;

    public BatteryReading Battery
    {
        get
        {
            if (!GetSystemPowerStatus(out var s)) return BatteryReading.PluggedIn;
            return FromStatus(s.ACLineStatus, s.BatteryFlag, s.BatteryLifePercent);
        }
    }

    /// <summary>Maps the raw SYSTEM_POWER_STATUS bytes; public for tests.</summary>
    public static BatteryReading FromStatus(byte acLineStatus, byte batteryFlag, byte batteryLifePercent)
    {
        const byte NoSystemBattery = 128;
        const byte Unknown = 255;
        var hasBattery = batteryFlag != Unknown && (batteryFlag & NoSystemBattery) == 0;
        var onBattery = hasBattery && acLineStatus == 0;
        int? percent = batteryLifePercent <= 100 ? batteryLifePercent : null;
        return new BatteryReading(onBattery, percent);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS status);
}
