using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KeepAwakeTool.Core.Config;

namespace KeepAwakeTool.App.ViewModels;

public sealed class ScheduleTabViewModel : SettingsSection
{
    private bool _enabled;
    public bool Enabled { get => _enabled; set => Set(ref _enabled, value); }

    private string _startTime = "09:00";
    public string StartTime
    {
        get => _startTime;
        set { if (Set(ref _startTime, value)) OnPropertyChanged(nameof(StartTimeValue)); }
    }

    private string _endTime = "18:00";
    public string EndTime
    {
        get => _endTime;
        set { if (Set(ref _endTime, value)) OnPropertyChanged(nameof(EndTimeValue)); }
    }

    /// TimePicker binding for <see cref="StartTime"/>.
    public TimeSpan? StartTimeValue { get => ParseTime(StartTime); set { if (value is { } t) StartTime = FormatTime(t); } }

    /// TimePicker binding for <see cref="EndTime"/>.
    public TimeSpan? EndTimeValue { get => ParseTime(EndTime); set { if (value is { } t) EndTime = FormatTime(t); } }

    private bool _mon = true, _tue = true, _wed = true, _thu = true, _fri = true, _sat, _sun;
    public bool Mon { get => _mon; set => Set(ref _mon, value); }
    public bool Tue { get => _tue; set => Set(ref _tue, value); }
    public bool Wed { get => _wed; set => Set(ref _wed, value); }
    public bool Thu { get => _thu; set => Set(ref _thu, value); }
    public bool Fri { get => _fri; set => Set(ref _fri, value); }
    public bool Sat { get => _sat; set => Set(ref _sat, value); }
    public bool Sun { get => _sun; set => Set(ref _sun, value); }

    public ScheduleTabViewModel(AppConfig cfg) => Load(cfg);

    protected override void LoadCore(AppConfig cfg)
    {
        Enabled = cfg.Schedule.Enabled;
        StartTime = cfg.Schedule.StartTime;
        EndTime = cfg.Schedule.EndTime;
        var days = cfg.Schedule.Days;
        Mon = days.Contains(DayOfWeek.Monday);
        Tue = days.Contains(DayOfWeek.Tuesday);
        Wed = days.Contains(DayOfWeek.Wednesday);
        Thu = days.Contains(DayOfWeek.Thursday);
        Fri = days.Contains(DayOfWeek.Friday);
        Sat = days.Contains(DayOfWeek.Saturday);
        Sun = days.Contains(DayOfWeek.Sunday);
    }

    public static TimeSpan? ParseTime(string text) =>
        TimeSpan.TryParseExact(text, @"hh\:mm", CultureInfo.InvariantCulture, out var t) ? t : null;

    public static string FormatTime(TimeSpan t) =>
        new TimeSpan(t.Hours, t.Minutes, 0).ToString(@"hh\:mm", CultureInfo.InvariantCulture);

    public ScheduleConfig Build()
    {
        var days = new List<DayOfWeek>();
        if (Mon) days.Add(DayOfWeek.Monday);
        if (Tue) days.Add(DayOfWeek.Tuesday);
        if (Wed) days.Add(DayOfWeek.Wednesday);
        if (Thu) days.Add(DayOfWeek.Thursday);
        if (Fri) days.Add(DayOfWeek.Friday);
        if (Sat) days.Add(DayOfWeek.Saturday);
        if (Sun) days.Add(DayOfWeek.Sunday);
        return new ScheduleConfig
        {
            Enabled = Enabled, StartTime = StartTime, EndTime = EndTime, Days = days
        };
    }

    public override AppConfig ApplyTo(AppConfig current) => current with { Schedule = Build() };
}
