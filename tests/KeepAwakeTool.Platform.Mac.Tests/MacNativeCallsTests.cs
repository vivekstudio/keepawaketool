using System;
using System.Threading;
using System.Threading.Tasks;
using KeepAwakeTool.Core.Platform;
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

    // v1.0.1 froze at Quit: stopping a run loop thread whose loop had already ended touched
    // freed memory. Each of these does what Quit does and must finish within 10 seconds.

    [Fact]
    public async Task Sleep_and_wake_events_start_and_stop_cleanly()
    {
        if (!OperatingSystem.IsMacOS()) return;
        var work = Task.Run(() =>
        {
            var events = new MacSystemPowerEvents();
            events.Start();
            Thread.Sleep(300);
            events.Stop();
            events.Dispose();
        });
        (await Task.WhenAny(work, Task.Delay(TimeSpan.FromSeconds(10)))).Should().BeSameAs(work, "stopping must not hang");
        await work;
    }

    [Fact]
    public async Task Hotkey_service_disposes_cleanly_after_its_thread_has_finished()
    {
        if (!OperatingSystem.IsMacOS()) return;
        var work = Task.Run(() =>
        {
            var hk = new MacGlobalHotkeyService();
            hk.TryRegister(Hotkey.Parse("Ctrl+Alt+F15"), () => { });
            // The hotkey thread's run loop has no sources, so the thread ends almost at once.
            Thread.Sleep(500);
            hk.Dispose();
        });
        (await Task.WhenAny(work, Task.Delay(TimeSpan.FromSeconds(10)))).Should().BeSameAs(work, "Dispose must not hang");
        await work;
    }

    [Fact]
    public void Power_assertion_turns_on_and_off()
    {
        if (!OperatingSystem.IsMacOS()) return;
        var pm = new MacPowerManager();
        var act = () => { pm.KeepSystemAwake(true); pm.KeepSystemAwake(false); };
        act.Should().NotThrow();
    }
}
