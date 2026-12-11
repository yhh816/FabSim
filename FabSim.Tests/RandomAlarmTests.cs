using FabSim.Shared;
using Xunit;

namespace FabSim.Tests;

// Tests the random alarm and the alarm-cleared event. The alarm chance is
// set to exactly 1 or 0 so the "random" outcome is certain in each test.
// The run is 3 s so the latest possible alarm time (80% = 2.4 s) is still
// seen by a 500 ms parameter tick (at 2.5 s) before completion at 3 s.
public class RandomAlarmTests : IDisposable
{
    private static readonly TimeSpan ShortDuration = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(5);

    private readonly ShortProcessEquipment _equipment = new(ShortDuration);

    public void Dispose() => _equipment.Dispose();

    [Fact]
    public void AlarmChanceOne_RaisesOneOfThePossibleAlarms_DuringTheRun()
    {
        var raised = new List<Alarm>();
        _equipment.AlarmRaised += (_, alarm) => raised.Add(alarm);
        _equipment.AlarmChancePerProcess = 1;
        _equipment.GoOnline();

        _equipment.StartProcess("LOT-1", "RECIPE-A");

        Assert.True(WaitUntil(() => _equipment.State != EquipmentState.Running));
        Assert.Equal(EquipmentState.Alarm, _equipment.State);
        Assert.Equal(new[] { ShortProcessEquipment.OnlyAlarm }, raised);
    }

    [Fact]
    public void AlarmChanceZero_CompletesNormally()
    {
        _equipment.AlarmChancePerProcess = 0;
        _equipment.GoOnline();

        _equipment.StartProcess("LOT-1", "RECIPE-A");

        Assert.True(WaitUntil(() => _equipment.State != EquipmentState.Running));
        Assert.Equal(EquipmentState.Idle, _equipment.State);
    }

    [Fact]
    public void ClearAlarm_RaisesAlarmCleared_WithTheClearedAlarm()
    {
        Alarm? cleared = null;
        _equipment.AlarmCleared += (_, alarm) => cleared = alarm;
        _equipment.GoOnline();
        _equipment.RaiseAlarm(7, "Manual alarm");

        _equipment.ClearAlarm();

        Assert.Equal(new Alarm(7, "Manual alarm"), cleared);
    }

    [Fact]
    public void ClearAlarm_AfterAlarmDuringRun_ForgetsTheLot()
    {
        _equipment.AlarmChancePerProcess = 0;
        _equipment.GoOnline();
        _equipment.StartProcess("LOT-1", "RECIPE-A");
        _equipment.RaiseAlarm(7, "Manual alarm");

        _equipment.ClearAlarm();

        Assert.Null(_equipment.CurrentLotId);
    }

    private static bool WaitUntil(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + WaitLimit;
        while (DateTime.UtcNow < deadline)
        {
            if (condition())
                return true;
            Thread.Sleep(20);
        }
        return condition();
    }
}
