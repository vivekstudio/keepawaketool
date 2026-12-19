using System;

namespace KeepAwakeTool.App.Panel;

/// <summary>Words that differ between Windows and macOS.</summary>
public static class PlatformText
{
    public static bool IsMac { get; } = OperatingSystem.IsMacOS();

    /// <summary>"PC" or "Mac", for sentences like "Your PC can sleep".</summary>
    public static string Device => IsMac ? "Mac" : "PC";

    public static string OsName => IsMac ? "macOS" : "Windows";

    public const string AccessibilityPath = "System Settings > Privacy & Security > Accessibility";
}
