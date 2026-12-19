using FluentAssertions;
using KeepAwakeTool.Core.Platform;
using KeepAwakeTool.Platform.Mac;
using Xunit;

namespace KeepAwakeTool.Platform.Mac.Tests;

public class MacSystemConditionsTests
{
    [Fact]
    public void Laptop_on_battery_reports_percent()
    {
        MacSystemConditions.FromPowerSource("InternalBattery", "Battery Power", 18, 100)
            .Should().Be(new BatteryReading(true, 18));
    }

    [Fact]
    public void Laptop_on_charger_is_not_on_battery()
    {
        MacSystemConditions.FromPowerSource("InternalBattery", "AC Power", 64, 100)
            .Should().Be(new BatteryReading(false, 64));
    }

    [Fact]
    public void Capacity_is_scaled_when_max_is_not_100()
    {
        MacSystemConditions.FromPowerSource("InternalBattery", "Battery Power", 2500, 5000)
            .Percent.Should().Be(50);
    }

    [Fact]
    public void Desktop_or_ups_reads_as_plugged_in()
    {
        MacSystemConditions.FromPowerSource("UPS", "Battery Power", 10, 100)
            .Should().Be(BatteryReading.PluggedIn);
        MacSystemConditions.FromPowerSource(null, null, null, null)
            .Should().Be(BatteryReading.PluggedIn);
    }

    [Fact]
    public void Missing_capacity_gives_unknown_percent()
    {
        MacSystemConditions.FromPowerSource("InternalBattery", "Battery Power", null, 100)
            .Should().Be(new BatteryReading(true, null));
    }
}
