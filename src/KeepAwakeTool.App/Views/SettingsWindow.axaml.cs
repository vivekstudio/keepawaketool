using System;
using System.Diagnostics;
using System.IO;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using KeepAwakeTool.App.Panel;
using KeepAwakeTool.App.Tray;
using KeepAwakeTool.App.ViewModels;
using KeepAwakeTool.Core.Config;
using KeepAwakeTool.Core.Platform;
using KeepAwakeTool.Core.Scheduling;
using Microsoft.Extensions.DependencyInjection;

namespace KeepAwakeTool.App.Views;

/// <summary>
/// Settings with a side menu. Every change is saved a moment after it is made,
/// so there is no Apply or OK button.
/// </summary>
public partial class SettingsWindow : Window
{
    public const string RepoUrl = "https://github.com/vivekstudio/keepawaketool";

    private readonly IServiceProvider _sp;
    private readonly ConfigurationStore _store;
    private readonly SettingsViewModel _vm;
    private readonly DispatcherTimer _statusTimer;
    private readonly DispatcherTimer _saveTimer;
    private AppConfig? _lastSaved;

    public SettingsWindow(IServiceProvider sp, string? page = null)
    {
        _sp = sp;
        _store = sp.GetRequiredService<ConfigurationStore>();
        _lastSaved = _store.Load();
        _vm = new SettingsViewModel(_lastSaved);
        if (page is not null) _vm.ShowPage(page);
        AvaloniaXamlLoader.Load(this);
        DataContext = _vm;

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); Save(); };
        _vm.Edited += () =>
        {
            if (_vm.Hotkey.IsRecording) return;
            _saveTimer.Stop();
            _saveTimer.Start();
        };

        _store.Changed += OnStoreChanged;

        _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _statusTimer.Tick += (_, _) => RefreshStatus();
        _statusTimer.Start();
        RefreshStatus();

        Wire("OpenLogsButton", () => OpenFolder(Path.Combine(AppDataFolder, "logs")));
        Wire("OpenConfigButton", () => OpenFolder(AppDataFolder));
        Wire("OpenRepoButton", () => Launch(RepoUrl));
        Wire("ShowWelcomeButton", () => (Avalonia.Application.Current as App)?.Tray?.ShowFirstRun());
        Wire("OpenA11yButton", OpenAccessibilitySettings);
        Wire("RecheckA11yButton", RefreshStatus);

        Closed += (_, _) =>
        {
            _statusTimer.Stop();
            if (_saveTimer.IsEnabled) { _saveTimer.Stop(); Save(); }
            _store.Changed -= OnStoreChanged;
        };
    }

    public void ShowPage(string page) => _vm.ShowPage(page);

    private static string AppDataFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeepAwakeTool");

    private void Wire(string name, Action action)
    {
        if (this.FindControl<Button>(name) is { } b) b.Click += (_, _) => action();
    }

    private void Save()
    {
        var current = _sp.GetRequiredService<Func<AppConfig>>()();
        var cfg = _vm.BuildConfig(current);
        if (cfg == current) return;
        _lastSaved = cfg;
        _store.Save(cfg);
        _sp.GetRequiredService<Scheduler>().ApplyConfig(cfg);

        if (Avalonia.Application.Current is App app)
        {
            app.ApplyAutostart(cfg);
            app.ApplyHotkey(cfg);
            app.ApplyTheme(cfg);
        }
    }

    /// <summary>
    /// The tray panel can change the mode while this window is open. Only the Power page is
    /// refreshed, so a reload never fights with something being typed on another page.
    /// </summary>
    private void OnStoreChanged(object? sender, AppConfig cfg) => Dispatcher.UIThread.Post(() =>
    {
        if (_lastSaved == cfg) return;
        _vm.Power.Load(cfg);
    });

    private void RefreshStatus()
    {
        _vm.NeedsAccessibility = !_sp.GetRequiredService<IPermissionGate>().CanInjectInput;
        if (Avalonia.Application.Current is App { Tray: { } tray })
            _vm.UpdateStatus(PanelView.Build(tray.Snapshot()));
    }

    private static void OpenAccessibilitySettings()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            Process.Start(new ProcessStartInfo("open",
                "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility")
            { UseShellExecute = false });
        }
        catch
        {
            // The banner stays until the permission shows up.
        }
    }

    private static void OpenFolder(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            Launch(path);
        }
        catch
        {
            // Nothing useful to do if the file manager can't open.
        }
    }

    private static void Launch(string target)
    {
        try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
        catch { }
    }
}
