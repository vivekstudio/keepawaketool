using FluentAssertions;
using KeepAwakeTool.App.Tray;
using Xunit;

namespace KeepAwakeTool.App.Tests;

public class TrayAssetTests
{
    [Fact]
    public void Mac_uses_one_template_png_per_state()
    {
        TrayIconController.TrayAsset("running", light: true, mac: true)
            .Should().Be("avares://KeepAwakeTool/Tray/Assets/tray-running-mac.png");
        TrayIconController.TrayAsset("running", light: false, mac: true)
            .Should().Be("avares://KeepAwakeTool/Tray/Assets/tray-running-mac.png");
    }

    [Fact]
    public void Windows_picks_the_ico_for_the_taskbar_colour()
    {
        TrayIconController.TrayAsset("paused", light: true, mac: false)
            .Should().Be("avares://KeepAwakeTool/Tray/Assets/tray-paused-light.ico");
        TrayIconController.TrayAsset("paused", light: false, mac: false)
            .Should().Be("avares://KeepAwakeTool/Tray/Assets/tray-paused-dark.ico");
    }

    [Theory]
    [InlineData("running")]
    [InlineData("paused")]
    [InlineData("stopped")]
    [InlineData("powersave")]
    [InlineData("heartbeat")]
    public void Every_mac_icon_is_in_the_app(string state)
    {
        var path = System.IO.Path.Combine(FindRepoRoot(), "src", "KeepAwakeTool.App", "Tray", "Assets", $"tray-{state}-mac.png");
        System.IO.File.Exists(path).Should().BeTrue(path);
    }

    private static string FindRepoRoot()
    {
        var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir is not null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "KeepAwakeTool.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? ".";
    }
}
