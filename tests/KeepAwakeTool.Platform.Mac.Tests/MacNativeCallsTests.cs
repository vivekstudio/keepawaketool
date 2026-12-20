using System;
using FluentAssertions;
using KeepAwakeTool.Platform.Mac;
using Xunit;

namespace KeepAwakeTool.Platform.Mac.Tests;

/// <summary>
/// Calls each read-only native API the app touches at start-up. An Objective-C exception
/// (such as an unknown selector) aborts the test process, so these fail loudly on the macOS
/// CI runner. They return early elsewhere, because the calls only exist on macOS.
/// </summary>
public class MacNativeCallsTests
{
    [Fact]
    public void Login_item_status_reads_without_crashing()
    {
        if (!OperatingSystem.IsMacOS()) return;
        var act = () => new MacAutoStartManager().IsEnabled;
        act.Should().NotThrow();
    }

    [Fact]
    public void Lock_and_battery_read_without_crashing()
    {
        if (!OperatingSystem.IsMacOS()) return;
        var c = new MacSystemConditions();
        var act = () => (c.IsSessionLocked, c.Battery);
        act.Should().NotThrow();
    }

    [Fact]
    public void Accessibility_check_reads_without_crashing()
    {
        if (!OperatingSystem.IsMacOS()) return;
        var act = () => MacAccessibility.IsTrusted();
        act.Should().NotThrow();
    }
}
