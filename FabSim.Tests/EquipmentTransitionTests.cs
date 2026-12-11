using FabSim.Shared;
using FabSim.Simulator;
using Xunit;

namespace FabSim.Tests;

// Covers every state transition on Equipment (via OxidationFurnace, since
// Equipment itself is abstract): one test per valid transition and one
// per invalid attempt, matching the project rule that every state-machine
// function gets tests.
public class EquipmentTransitionTests : IDisposable
{
    private readonly OxidationFurnace _furnace = new(new EquipmentId("OXI-01"), "Oxidation Furnace 1");

    public void Dispose() => _furnace.Dispose();

    [Fact]
    public void GoOnline_FromOffline_Succeeds()
    {
        var result = _furnace.GoOnline();

        Assert.True(result.Success);
        Assert.Equal(EquipmentState.Idle, _furnace.State);
    }

    [Fact]
    public void StartProcess_FromIdle_Succeeds()
    {
        _furnace.GoOnline();

        var result = _furnace.StartProcess("LOT-1", "RECIPE-A");

        Assert.True(result.Success);
        Assert.Equal(EquipmentState.Running, _furnace.State);
    }

    [Fact]
    public void Complete_FromRunning_Succeeds()
    {
        _furnace.GoOnline();
        _furnace.StartProcess("LOT-1", "RECIPE-A");

        var result = _furnace.Complete();

        Assert.True(result.Success);
        Assert.Equal(EquipmentState.Idle, _furnace.State);
    }

    [Fact]
    public void RaiseAlarm_FromIdle_Succeeds()
    {
        _furnace.GoOnline();

        var result = _furnace.RaiseAlarm(1, "Test alarm");

        Assert.True(result.Success);
        Assert.Equal(EquipmentState.Alarm, _furnace.State);
    }

    [Fact]
    public void RaiseAlarm_FromRunning_Succeeds()
    {
        _furnace.GoOnline();
        _furnace.StartProcess("LOT-1", "RECIPE-A");

        var result = _furnace.RaiseAlarm(1, "Test alarm");

        Assert.True(result.Success);
        Assert.Equal(EquipmentState.Alarm, _furnace.State);
    }

    [Fact]
    public void ClearAlarm_FromAlarm_Succeeds()
    {
        _furnace.GoOnline();
        _furnace.RaiseAlarm(1, "Test alarm");

        var result = _furnace.ClearAlarm();

        Assert.True(result.Success);
        Assert.Equal(EquipmentState.Idle, _furnace.State);
    }

    [Fact]
    public void Abort_FromRunning_Succeeds()
    {
        _furnace.GoOnline();
        _furnace.StartProcess("LOT-1", "RECIPE-A");

        var result = _furnace.Abort();

        Assert.True(result.Success);
        Assert.Equal(EquipmentState.Idle, _furnace.State);
        Assert.Null(_furnace.CurrentLotId);
    }

    [Fact]
    public void Abort_DoesNotRaiseProcessCompleted()
    {
        var completedLotIds = new List<string>();
        _furnace.ProcessCompleted += (_, lotId) => completedLotIds.Add(lotId);
        _furnace.GoOnline();
        _furnace.StartProcess("LOT-1", "RECIPE-A");

        _furnace.Abort();

        Assert.Empty(completedLotIds);
    }

    [Fact]
    public void Abort_FromOffline_Fails()
    {
        var result = _furnace.Abort();

        Assert.False(result.Success);
    }

    [Fact]
    public void Abort_FromIdle_Fails()
    {
        _furnace.GoOnline();

        var result = _furnace.Abort();

        Assert.False(result.Success);
    }

    [Fact]
    public void Abort_FromAlarm_Fails()
    {
        _furnace.GoOnline();
        _furnace.RaiseAlarm(1, "Test alarm");

        var result = _furnace.Abort();

        Assert.False(result.Success);
    }

    [Fact]
    public void GoOnline_FromIdle_Fails()
    {
        _furnace.GoOnline();

        var result = _furnace.GoOnline();

        Assert.False(result.Success);
        Assert.Equal(EquipmentState.Idle, _furnace.State);
    }

    [Fact]
    public void GoOnline_FromRunning_Fails()
    {
        _furnace.GoOnline();
        _furnace.StartProcess("LOT-1", "RECIPE-A");

        var result = _furnace.GoOnline();

        Assert.False(result.Success);
        Assert.Equal(EquipmentState.Running, _furnace.State);
    }

    [Fact]
    public void GoOnline_FromAlarm_Fails()
    {
        _furnace.GoOnline();
        _furnace.RaiseAlarm(1, "Test alarm");

        var result = _furnace.GoOnline();

        Assert.False(result.Success);
        Assert.Equal(EquipmentState.Alarm, _furnace.State);
    }

    [Fact]
    public void StartProcess_FromOffline_Fails()
    {
        var result = _furnace.StartProcess("LOT-1", "RECIPE-A");

        Assert.False(result.Success);
        Assert.Equal(EquipmentState.Offline, _furnace.State);
    }

    [Fact]
    public void StartProcess_FromRunning_Fails()
    {
        _furnace.GoOnline();
        _furnace.StartProcess("LOT-1", "RECIPE-A");

        var result = _furnace.StartProcess("LOT-2", "RECIPE-B");

        Assert.False(result.Success);
    }

    [Fact]
    public void StartProcess_FromAlarm_Fails()
    {
        _furnace.GoOnline();
        _furnace.RaiseAlarm(1, "Test alarm");

        var result = _furnace.StartProcess("LOT-1", "RECIPE-A");

        Assert.False(result.Success);
    }

    [Fact]
    public void Complete_FromOffline_Fails()
    {
        var result = _furnace.Complete();

        Assert.False(result.Success);
    }

    [Fact]
    public void Complete_FromIdle_Fails()
    {
        _furnace.GoOnline();

        var result = _furnace.Complete();

        Assert.False(result.Success);
    }

    [Fact]
    public void Complete_FromAlarm_Fails()
    {
        _furnace.GoOnline();
        _furnace.RaiseAlarm(1, "Test alarm");

        var result = _furnace.Complete();

        Assert.False(result.Success);
    }

    [Fact]
    public void RaiseAlarm_FromOffline_Fails()
    {
        var result = _furnace.RaiseAlarm(1, "Test alarm");

        Assert.False(result.Success);
    }

    [Fact]
    public void RaiseAlarm_FromAlarm_Fails()
    {
        _furnace.GoOnline();
        _furnace.RaiseAlarm(1, "First alarm");

        var result = _furnace.RaiseAlarm(2, "Second alarm");

        Assert.False(result.Success);
    }

    [Fact]
    public void ClearAlarm_FromOffline_Fails()
    {
        var result = _furnace.ClearAlarm();

        Assert.False(result.Success);
    }

    [Fact]
    public void ClearAlarm_FromIdle_Fails()
    {
        _furnace.GoOnline();

        var result = _furnace.ClearAlarm();

        Assert.False(result.Success);
    }

    [Fact]
    public void ClearAlarm_FromRunning_Fails()
    {
        _furnace.GoOnline();
        _furnace.StartProcess("LOT-1", "RECIPE-A");

        var result = _furnace.ClearAlarm();

        Assert.False(result.Success);
    }
}
