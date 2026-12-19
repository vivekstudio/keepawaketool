using System;
using System.Text;
using KeepAwakeTool.Core.Platform;
using KeepAwakeTool.Platform.Mac.Interop;

namespace KeepAwakeTool.Platform.Mac;

/// <summary>
/// Reads the lock screen state from the Quartz session dictionary and the battery from
/// IOKit's power-source API, on demand. Any failure reads as "unlocked, plugged in", so a
/// bad read never pauses KeepAwake.
/// </summary>
public sealed class MacSystemConditions : ISystemConditions
{
    public bool IsSessionLocked
    {
        get
        {
            try
            {
                var dict = CoreGraphics.CGSessionCopyCurrentDictionary();
                if (dict == IntPtr.Zero) return false;
                try
                {
                    var key = CoreFoundation.CFStr("CGSSessionScreenIsLocked");
                    try
                    {
                        var value = CoreFoundation.CFDictionaryGetValue(dict, key);
                        return value != IntPtr.Zero && CoreFoundation.CFBooleanGetValue(value);
                    }
                    finally { CoreFoundation.CFRelease(key); }
                }
                finally { CoreFoundation.CFRelease(dict); }
            }
            catch
            {
                return false;
            }
        }
    }

    public BatteryReading Battery
    {
        get
        {
            try { return ReadBattery(); }
            catch { return BatteryReading.PluggedIn; }
        }
    }

    /// <summary>Maps one power source's description; public for tests.</summary>
    /// <param name="type">"InternalBattery" for a laptop battery.</param>
    /// <param name="state">"AC Power" or "Battery Power".</param>
    public static BatteryReading FromPowerSource(string? type, string? state, int? current, int? max)
    {
        if (type != "InternalBattery") return BatteryReading.PluggedIn;
        int? percent = current is int c && max is int m && m > 0
            ? Math.Clamp((int)Math.Round(100.0 * c / m), 0, 100)
            : null;
        return new BatteryReading(state == "Battery Power", percent);
    }

    private static BatteryReading ReadBattery()
    {
        var blob = IOKit.IOPSCopyPowerSourcesInfo();
        if (blob == IntPtr.Zero) return BatteryReading.PluggedIn;
        try
        {
            var list = IOKit.IOPSCopyPowerSourcesList(blob);
            if (list == IntPtr.Zero) return BatteryReading.PluggedIn;
            try
            {
                var count = CoreFoundation.CFArrayGetCount(list);
                for (long i = 0; i < count; i++)
                {
                    var ps = CoreFoundation.CFArrayGetValueAtIndex(list, i);
                    // Get rule: the description is owned by the blob, so it is not released.
                    var desc = IOKit.IOPSGetPowerSourceDescription(blob, ps);
                    if (desc == IntPtr.Zero) continue;
                    var type = GetString(desc, "Type");
                    if (type != "InternalBattery") continue;
                    return FromPowerSource(
                        type,
                        GetString(desc, "Power Source State"),
                        GetInt(desc, "Current Capacity"),
                        GetInt(desc, "Max Capacity"));
                }
                return BatteryReading.PluggedIn;
            }
            finally { CoreFoundation.CFRelease(list); }
        }
        finally { CoreFoundation.CFRelease(blob); }
    }

    private static IntPtr GetValue(IntPtr dict, string name)
    {
        var key = CoreFoundation.CFStr(name);
        try { return CoreFoundation.CFDictionaryGetValue(dict, key); }
        finally { CoreFoundation.CFRelease(key); }
    }

    private static string? GetString(IntPtr dict, string name)
    {
        var value = GetValue(dict, name);
        if (value == IntPtr.Zero) return null;
        var buffer = new byte[256];
        if (!CoreFoundation.CFStringGetCString(value, buffer, buffer.Length, CoreFoundation.kCFStringEncodingUTF8))
            return null;
        var end = Array.IndexOf(buffer, (byte)0);
        return Encoding.UTF8.GetString(buffer, 0, end >= 0 ? end : buffer.Length);
    }

    private static int? GetInt(IntPtr dict, string name)
    {
        var value = GetValue(dict, name);
        if (value == IntPtr.Zero) return null;
        return CoreFoundation.CFNumberGetValue(value, CoreFoundation.kCFNumberSInt32Type, out int result)
            ? result
            : null;
    }
}
