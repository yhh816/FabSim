using FabSim.Link;
using FabSim.Shared;
using Xunit;

namespace FabSim.Tests;

// Tests how the host's status copy reacts to polls, alarm reports and
// event reports, without any network: the inputs are the plain records
// MessageReader would produce from real SECS messages.
public class HostStatusCacheTests
{
    private readonly HostStatusCache _cache = new();

    [Fact]
    public void SetNamelist_KeepsOnlyParameterSvids_AndAddsThemToThePoll()
    {
        _cache.SetNamelist(new[]
        {
            new StatusVariableInfo(GemConstants.SvidState, "State", ""),
            new StatusVariableInfo(102, "Gas.MFC-O2", "sLm"),
            new StatusVariableInfo(101, "Temperature.TOP", "degC")
        });

        Assert.True(_cache.HasNamelist);
        Assert.Equal(HostStatusCache.FixedSvids.Concat(new uint[] { 101, 102 }), _cache.PolledSvids());
    }

    [Fact]
    public void ToReading_SplitsGroupAndName()
    {
        var reading = HostStatusCache.ToReading(new StatusVariableInfo(101, "Temperature.TOP", "degC"), 1000);

        Assert.Equal(new ParameterReading("TOP", "degC", ParameterGroup.Temperature, 1000), reading);
    }

    [Fact]
    public void ToReading_KeepsADotInsideTheName()
    {
        var reading = HostStatusCache.ToReading(new StatusVariableInfo(105, "Gas.Press.", "Torr"), 760);

        Assert.Equal("Press.", reading.Name);
        Assert.Equal(ParameterGroup.Gas, reading.Group);
    }

    [Fact]
    public void ToReading_WithoutKnownGroup_UsesProcessGroup()
    {
        var reading = HostStatusCache.ToReading(new StatusVariableInfo(101, "Speed", "rpm"), 12);

        Assert.Equal(ParameterGroup.Process, reading.Group);
        Assert.Equal("Speed", reading.Name);
    }

    [Fact]
    public void ApplySnapshot_ReportsStateChangeOnlyOnce()
    {
        var running = Snapshot(EquipmentState.Running);

        var first = _cache.ApplySnapshot(running);
        var second = _cache.ApplySnapshot(running);

        Assert.Equal(EquipmentState.Running, first.NewState);
        Assert.Null(second.NewState);
    }

    [Fact]
    public void ApplySnapshot_CopiesParameterValuesInNamelistOrder()
    {
        _cache.SetNamelist(new[] { new StatusVariableInfo(101, "Temperature.TOP", "degC") });

        _cache.ApplySnapshot(Snapshot(EquipmentState.Idle) with { ParameterValues = new[] { 998.5 } });

        Assert.Equal(998.5, _cache.ReadParameters().Single().Value);
    }

    [Fact]
    public void ApplySnapshot_WithElapsedTime_SetsStartTime_AndZeroClearsIt()
    {
        _cache.ApplySnapshot(Snapshot(EquipmentState.Running) with { Elapsed = TimeSpan.FromSeconds(3) });
        var startedAt = _cache.ProcessStartedAtUtc;

        _cache.ApplySnapshot(Snapshot(EquipmentState.Idle));

        Assert.NotNull(startedAt);
        Assert.InRange((DateTime.UtcNow - startedAt.Value).TotalSeconds, 2.5, 4);
        Assert.Null(_cache.ProcessStartedAtUtc);
    }

    [Fact]
    public void ApplyAlarmReport_Set_ReportsNewAlarm_OnlyTheFirstTime()
    {
        var report = new AlarmReport(IsSet: true, 1201, "Heater over temperature");

        var first = _cache.ApplyAlarmReport(report);
        var second = _cache.ApplyAlarmReport(report);

        Assert.Equal(new Alarm(1201, "Heater over temperature"), first.NewAlarm);
        Assert.Null(second.NewAlarm);
        Assert.Equal(1201, _cache.Alarm?.Id);
    }

    [Fact]
    public void ApplyAlarmReport_Clear_RemovesTheAlarm()
    {
        _cache.ApplyAlarmReport(new AlarmReport(true, 1201, "x"));

        _cache.ApplyAlarmReport(new AlarmReport(false, 1201, "x"));

        Assert.Null(_cache.Alarm);
    }

    [Fact]
    public void ApplyEvent_StateChanged_ReportsNewState()
    {
        var change = _cache.ApplyEvent(new CollectionEvent(GemConstants.EventStateChanged, State: EquipmentState.Idle));

        Assert.Equal(EquipmentState.Idle, change.NewState);
        Assert.Equal(EquipmentState.Idle, _cache.State);
    }

    [Fact]
    public void ApplyEvent_ProcessStarted_StoresLotAndDuration()
    {
        _cache.ApplyEvent(new CollectionEvent(GemConstants.EventProcessStarted,
            LotId: "LOT-0001", Recipe: "RECIPE-STD", Duration: TimeSpan.FromSeconds(8)));

        Assert.Equal("LOT-0001", _cache.LotId);
        Assert.Equal(TimeSpan.FromSeconds(8), _cache.ProcessDuration);
        Assert.NotNull(_cache.ProcessStartedAtUtc);
    }

    [Fact]
    public void ApplyEvent_ProcessCompleted_ClearsLot_AndReportsIt()
    {
        _cache.ApplyEvent(new CollectionEvent(GemConstants.EventProcessStarted, LotId: "LOT-0001", Duration: TimeSpan.FromSeconds(1)));

        var change = _cache.ApplyEvent(new CollectionEvent(GemConstants.EventProcessCompleted, LotId: "LOT-0001"));

        Assert.Equal("LOT-0001", change.CompletedLotId);
        Assert.Null(_cache.LotId);
        Assert.Null(_cache.ProcessStartedAtUtc);
    }

    [Fact]
    public void ApplyEvent_ProcessAborted_ReportsAbortedLot()
    {
        var change = _cache.ApplyEvent(new CollectionEvent(GemConstants.EventProcessAborted, LotId: "LOT-0002"));

        Assert.Equal("LOT-0002", change.AbortedLotId);
    }

    [Fact]
    public void ApplyEvent_UnknownEvent_ChangesNothing()
    {
        var change = _cache.ApplyEvent(new CollectionEvent(9999));

        Assert.Equal(StatusChange.None, change);
    }

    private static StatusSnapshot Snapshot(EquipmentState state) =>
        new(state, null, TimeSpan.Zero, TimeSpan.FromSeconds(8), null, Array.Empty<double>());
}
