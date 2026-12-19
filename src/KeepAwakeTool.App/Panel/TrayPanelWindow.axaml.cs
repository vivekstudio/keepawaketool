using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

namespace KeepAwakeTool.App.Panel;

/// <summary>
/// The quick panel that opens above the tray icon. It hides when it loses focus or on Esc,
/// and refreshes once a second while visible.
/// </summary>
public partial class TrayPanelWindow : Window
{
    private readonly DispatcherTimer _refresh;
    private TrayPanelViewModel? _vm;

    /// <summary>When the panel last hid, so a tray click that caused the hide doesn't reopen it.</summary>
    public DateTime LastHiddenUtc { get; private set; } = DateTime.MinValue;

    public TrayPanelWindow()
    {
        AvaloniaXamlLoader.Load(this);
        _refresh = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _refresh.Tick += (_, _) => _vm?.Refresh();
        Deactivated += (_, _) => HidePanel();
        KeyDown += (_, e) => { if (e.Key == Key.Escape) HidePanel(); };
        Opened += (_, _) => PlaceAboveTray();
    }

    public TrayPanelWindow(TrayPanelViewModel vm) : this()
    {
        _vm = vm;
        DataContext = vm;
    }

    public void ShowPanel()
    {
        _vm?.Refresh();
        _refresh.Start();
        if (IsVisible)
        {
            PlaceAboveTray();
        }
        else
        {
            Show();
        }
        Activate();
    }

    public void HidePanel()
    {
        if (!IsVisible) return;
        _refresh.Stop();
        LastHiddenUtc = DateTime.UtcNow;
        Hide();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // Alt+F4 hides the panel for reuse; app shutdown closes it for real.
        if (e.CloseReason == WindowCloseReason.WindowClosing && !e.IsProgrammatic)
        {
            e.Cancel = true;
            HidePanel();
        }
        base.OnClosing(e);
    }

    /// <summary>
    /// Bottom-right of the working area on Windows, where the tray sits; top-right on macOS,
    /// just under the menu bar.
    /// </summary>
    private void PlaceAboveTray()
    {
        try
        {
            var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
            if (screen is null) return;
            var wa = screen.WorkingArea;
            var scale = screen.Scaling;
            var w = (int)Math.Ceiling(Bounds.Width * scale);
            var h = (int)Math.Ceiling(Bounds.Height * scale);
            var y = PlatformText.IsMac ? wa.Y : wa.Y + wa.Height - h;
            Position = new PixelPoint(wa.X + wa.Width - w, y);
        }
        catch
        {
            // A misplaced panel is still usable.
        }
    }
}
