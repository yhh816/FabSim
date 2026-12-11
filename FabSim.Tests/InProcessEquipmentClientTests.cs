using FabSim.Shared;
using FabSim.Simulator;
using Xunit;

namespace FabSim.Tests;

// Tests the adapter between Equipment and IEquipmentClient: generated lot
// ids, the fixed test alarm, and that equipment events reach the client's
// subscribers with the client (not the equipment) as the sender.
public class InProcessEquipmentClientTests : IDisposable
{
    private readonly OxidationFurnace _furnace = new(new EquipmentId("OXI-01"), "Oxidation Furnace 1");
    private readonly InProcessEquipmentClient _client;

    public InProcessEquipmentClientTests() => _client = new InProcessEquipmentClient(_furnace);

    public void Dispose() => _furnace.Dispose();

    [Fact]
    public async Task Start_GeneratesIncreasingLotIds()
    {
        await _client.GoOnlineAsync();

        await _client.StartAsync();
        var firstLot = _client.CurrentLotId;
        await _client.AbortAsync();
        await _client.StartAsync();

        Assert.Equal("LOT-1", firstLot);
        Assert.Equal("LOT-2", _client.CurrentLotId);
    }

    [Fact]
    public async Task Start_WhenItFails_DoesNotUseUpALotId()
    {
        var failed = await _client.StartAsync();
        await _client.GoOnlineAsync();

        await _client.StartAsync();

        Assert.False(failed.Success);
        Assert.Equal("LOT-1", _client.CurrentLotId);
    }

    [Fact]
    public async Task RaiseTestAlarm_UsesTheFixedTestAlarm()
    {
        await _client.GoOnlineAsync();

        await _client.RaiseTestAlarmAsync();

        Assert.Equal(InProcessEquipmentClient.TestAlarmId, _client.CurrentAlarm?.Id);
    }

    [Fact]
    public async Task StateChanged_IsForwarded_WithClientAsSender()
    {
        object? sender = null;
        EquipmentState? newState = null;
        _client.StateChanged += (s, state) => (sender, newState) = (s, state);

        await _client.GoOnlineAsync();

        Assert.Same(_client, sender);
        Assert.Equal(EquipmentState.Idle, newState);
    }

    [Fact]
    public async Task ProcessAborted_IsForwarded()
    {
        string? abortedLot = null;
        _client.ProcessAborted += (_, lotId) => abortedLot = lotId;
        await _client.GoOnlineAsync();
        await _client.StartAsync();

        await _client.AbortAsync();

        Assert.Equal("LOT-1", abortedLot);
    }

    [Fact]
    public void ReadParameters_ReturnsAllFurnaceParameters()
    {
        var readings = _client.ReadParameters();

        Assert.Equal(6, readings.Count(r => r.Group == ParameterGroup.Temperature));
        Assert.Equal(5, readings.Count(r => r.Group == ParameterGroup.Gas));
    }
}
