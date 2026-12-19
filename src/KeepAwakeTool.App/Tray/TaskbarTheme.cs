using System;
using Avalonia;
using Avalonia.Platform;
using Microsoft.Win32;

namespace KeepAwakeTool.App.Tray;

/// <summary>
/// Whether the taskbar (Windows) or menu bar (macOS) is light, to pick tray icons that stay visible.
/// </summary>
public static class TaskbarTheme
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public static bool IsLight()
    {
        try
        {
            if (!OperatingSystem.IsWindows())
            {
                // The macOS menu bar follows the system appearance.
                var colors = Application.Current?.PlatformSettings?.GetColorValues();
                return colors is null || colors.ThemeVariant == PlatformThemeVariant.Light;
            }
            using var k = Registry.CurrentUser.OpenSubKey(Key);
            // Missing value means Windows 10 before 1903, which only had a dark taskbar.
            return k?.GetValue("SystemUsesLightTheme") is int v && v != 0;
        }
        catch
        {
            return false;
        }
    }
}
