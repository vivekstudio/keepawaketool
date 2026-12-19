using System;
using System.Globalization;

namespace KeepAwakeTool.App.Panel;

/// <summary>Short, friendly time and duration text shared by the panel, Settings and tooltip.</summary>
public static class DisplayFormat
{
    /// "5 PM", "2:45 PM"
    public static string Clock(DateTimeOffset t) =>
        t.Minute == 0
            ? t.ToString("h tt", CultureInfo.InvariantCulture)
            : t.ToString("h:mm tt", CultureInfo.InvariantCulture);

    /// "60 s", "2 min", "2 min 30 s"
    public static string Interval(int seconds)
    {
        if (seconds < 60) return $"{seconds} s";
        var m = seconds / 60;
        var s = seconds % 60;
        return s == 0 ? $"{m} min" : $"{m} min {s} s";
    }

    /// "60 seconds", "2 minutes 30 seconds"
    public static string IntervalLong(int seconds)
    {
        if (seconds < 60) return $"{seconds} seconds";
        var m = seconds / 60;
        var s = seconds % 60;
        var mins = m == 1 ? "1 minute" : $"{m} minutes";
        return s == 0 ? mins : $"{mins} {s} seconds";
    }
}
