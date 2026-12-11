using FabSim.Shared;
using FabSim.Simulator;
using Xunit;

namespace FabSim.Tests;

// One test case per equipment type (the pack asks for one test per
// equipment class): each is built from config, has parameters and alarms,
// and goes through a full Online -> Start -> Complete cycle.
public class EquipmentFactoryTests
{
    [Theory]
    [InlineData(nameof(WaferGrowthFurnace))]
    [InlineData(nameof(OxidationFurnace))]
    [InlineData(nameof(PhotolithographyScanner))]
    [InlineData(nameof(EtchChamber))]
    [InlineData(nameof(DepositionTool))]
    [InlineData(nameof(MetalizationTool))]
    [InlineData(nameof(EdsTester))]
    [InlineData(nameof(PackagingLine))]
    public void EachType_IsCreated_AndRunsAFullCycle(string type)
    {
        using var equipment = EquipmentFactory.Create(new EquipmentConfig(type, "EQ-01", "Tool", 5001, 0));

        Assert.Equal(type, equipment.GetType().Name);
        Assert.NotEmpty(equipment.ReadParameters());
        Assert.NotEmpty(equipment.PossibleAlarms);
        Assert.True(equipment.ProcessDuration > TimeSpan.Zero);
        Assert.True(equipment.GoOnline().Success);
        Assert.True(equipment.StartProcess("LOT-1", "RECIPE-A").Success);
        Assert.True(equipment.Complete().Success);
        Assert.Equal(EquipmentState.Idle, equipment.State);
    }

    [Fact]
    public void Create_CopiesAlarmChanceFromConfig()
    {
        using var equipment = EquipmentFactory.Create(new EquipmentConfig(nameof(EtchChamber), "EQ-01", "Tool", 5001, 0.5));

        Assert.Equal(0.5, equipment.AlarmChancePerProcess);
    }

    [Fact]
    public void Create_UnknownType_ThrowsWithTheTypeName()
    {
        var error = Assert.Throws<ArgumentException>(() =>
            EquipmentFactory.Create(new EquipmentConfig("Toaster", "EQ-01", "Tool", 5001, 0)));

        Assert.Contains("Toaster", error.Message);
    }

    [Fact]
    public void AllEightTypes_HaveDifferentAlarmIds()
    {
        var types = new[]
        {
            nameof(WaferGrowthFurnace), nameof(OxidationFurnace), nameof(PhotolithographyScanner), nameof(EtchChamber),
            nameof(DepositionTool), nameof(MetalizationTool), nameof(EdsTester), nameof(PackagingLine)
        };

        var alarmIds = types
            .SelectMany(t => EquipmentFactory.Create(new EquipmentConfig(t, "EQ", "Tool", 5001, 0)).PossibleAlarms)
            .Select(a => a.Id)
            .ToList();

        Assert.Equal(alarmIds.Count, alarmIds.Distinct().Count());
    }
}
