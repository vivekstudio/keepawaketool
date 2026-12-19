using System;
using System.Collections.Generic;
using KeepAwakeTool.Core.Config;

namespace KeepAwakeTool.App.ViewModels;

/// <summary>Settings window: a side menu of pages that save as soon as they change.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    public static readonly string[] PageNames = { "General", "Activity", "Power", "Schedule", "Hotkey", "About" };

    public GeneralTabViewModel General { get; }
    public ActivityTabViewModel Activity { get; }
    public PowerTabViewModel Power { get; }
    public ScheduleTabViewModel Schedule { get; }
    public HotkeyTabViewModel Hotkey { get; }

    public IReadOnlyList<SettingsSection> Sections { get; }

    /// <summary>Raised after any page is edited by the user.</summary>
    public event Action? Edited;

    public SettingsViewModel(AppConfig initial)
    {
        General  = new GeneralTabViewModel(initial);
        Activity = new ActivityTabViewModel(initial);
        Power    = new PowerTabViewModel(initial);
        Schedule = new ScheduleTabViewModel(initial);
        Hotkey   = new HotkeyTabViewModel(initial);
        Sections = new SettingsSection[] { General, Activity, Power, Schedule, Hotkey };
        foreach (var s in Sections) s.Edited += () => Edited?.Invoke();
        ResetActivityCommand = new RelayCommand(_ => Activity.Reset());
    }

    public RelayCommand ResetActivityCommand { get; }

    /// <summary>All pages written onto <paramref name="current"/>; anything no page shows is kept.</summary>
    public AppConfig BuildConfig(AppConfig current)
    {
        var cfg = current;
        foreach (var s in Sections) cfg = s.ApplyTo(cfg);
        return cfg;
    }

    /// <summary>Refreshes the pages from a config that changed outside this window.</summary>
    public void Reload(AppConfig cfg)
    {
        foreach (var s in Sections) s.Load(cfg);
    }

    // ---- Side menu ----

    private int _pageIndex = 1;
    public int PageIndex
    {
        get => _pageIndex;
        set
        {
            if (value < 0 || value >= PageNames.Length) return;
            if (!SetField(ref _pageIndex, value)) return;
            OnPropertyChanged(nameof(IsGeneralPage));
            OnPropertyChanged(nameof(IsActivityPage));
            OnPropertyChanged(nameof(IsPowerPage));
            OnPropertyChanged(nameof(IsSchedulePage));
            OnPropertyChanged(nameof(IsHotkeyPage));
            OnPropertyChanged(nameof(IsAboutPage));
            OnPropertyChanged(nameof(PageTitle));
        }
    }

    public string PageTitle => PageNames[PageIndex];
    public bool IsGeneralPage => PageIndex == 0;
    public bool IsActivityPage => PageIndex == 1;
    public bool IsPowerPage => PageIndex == 2;
    public bool IsSchedulePage => PageIndex == 3;
    public bool IsHotkeyPage => PageIndex == 4;
    public bool IsAboutPage => PageIndex == 5;

    public void ShowPage(string name)
    {
        var i = Array.FindIndex(PageNames, n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
        if (i >= 0) PageIndex = i;
    }

    // ---- Status header ----

    private string _statusTitle = "";
    public string StatusTitle { get => _statusTitle; set => SetField(ref _statusTitle, value); }

    private string _statusDetail = "";
    public string StatusDetail { get => _statusDetail; set => SetField(ref _statusDetail, value); }

    private Panel.StatusKind _status;
    public Panel.StatusKind Status
    {
        get => _status;
        set
        {
            if (!SetField(ref _status, value)) return;
            OnPropertyChanged(nameof(IsRunning));
            OnPropertyChanged(nameof(IsPaused));
            OnPropertyChanged(nameof(IsStopped));
            OnPropertyChanged(nameof(IsPowerSave));
        }
    }

    public bool IsRunning => Status == Panel.StatusKind.Running;
    public bool IsPaused => Status == Panel.StatusKind.Paused;
    public bool IsStopped => Status == Panel.StatusKind.Stopped;
    public bool IsPowerSave => Status == Panel.StatusKind.PowerSave;

    public void UpdateStatus(Panel.PanelView view)
    {
        Status = view.Status;
        StatusTitle = view.StatusLabel;
        StatusDetail = view.Status == Panel.StatusKind.Running && view.RingTitle == "Next nudge"
            ? $"Next nudge in {view.RingBig}"
            : view.Subtitle;
    }

    // ---- macOS Accessibility ----

    private bool _needsAccessibility;
    /// <summary>True on macOS until KeepAwake is allowed under Accessibility.</summary>
    public bool NeedsAccessibility { get => _needsAccessibility; set => SetField(ref _needsAccessibility, value); }

    public string AccessibilityHelp { get; } =
        $"KeepAwake can't send nudges until you turn it on in {Panel.PlatformText.AccessibilityPath}. Sleep is still blocked meanwhile.";

    // ---- Words that differ by platform ----

    public string StartWithOsTitle { get; } = Panel.PlatformText.IsMac ? "Start at login" : "Start with Windows";
    public string StartWithOsHelp { get; } = Panel.PlatformText.IsMac
        ? "KeepAwake opens in the menu bar when you log in."
        : "KeepAwake opens in the tray when you sign in.";

    // ---- About ----

    public string Version { get; } =
        typeof(SettingsViewModel).Assembly.GetName().Version is { } v ? $"Version {v.Major}.{v.Minor}.{v.Build}" : "Version 1.0.0";
}
