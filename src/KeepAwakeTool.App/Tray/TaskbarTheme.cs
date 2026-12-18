using System;
using Microsoft.Win32;

namespace KeepAwakeTool.App.Tray;

/// <summary>Reads whether the Windows taskbar uses a light theme, to pick tray icons that stay visible.</summary>
public static class TaskbarTheme
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public static bool IsLight()
    {
        try
        {
            if (!OperatingSystem.IsWindows()) return true;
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
