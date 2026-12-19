using System;

namespace KeepAwakeTool.Core.Scheduling;

/// <summary>The "Keep awake for" choices on the tray panel.</summary>
public enum QuickTimer { ThirtyMinutes, OneHour, UntilFivePm, NoLimit }

public static class QuickTimers
{
    public static readonly TimeSpan FivePm = new(17, 0, 0);

    /// <summary>"Until 5 PM" only makes sense before 5 PM local time.</summary>
    public static bool IsAvailable(QuickTimer timer, DateTimeOffset localNow) =>
        timer != QuickTimer.UntilFivePm || localNow.TimeOfDay < FivePm;

    /// <summary>When the timer should stop keeping awake, or null for no limit.</summary>
    public static DateTimeOffset? Deadline(QuickTimer timer, DateTimeOffset localNow) => timer switch
    {
        QuickTimer.ThirtyMinutes => localNow.AddMinutes(30),
        QuickTimer.OneHour       => localNow.AddHours(1),
        QuickTimer.UntilFivePm   => IsAvailable(timer, localNow)
                                        ? new DateTimeOffset(localNow.Date + FivePm, localNow.Offset)
                                        : null,
        _                        => null
    };
}
