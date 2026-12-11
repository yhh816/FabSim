using FabSim.Shared;
using Xunit;

namespace FabSim.Tests;

// Tests the timer-driven parts of Equipment: automatic completion, the
// process start time, the abort event, live parameter noise, and the
// fix that stops an old run's timer from completing a newer run.
public class EquipmentTimingTests : IDisposable
{
    private static readonly TimeSpan ShortDuration = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(3);

    private readonly ShortProcessEquipment _equipment = new(ShortDuration) { AlarmChancePerProcess = 0 };

    public void Dispose() => _equipment.Dispose();

    [Fact]
    public void Process_CompletesByItself_AfterProcessDuration()
    {
        var completedLots = new List<string>();
        _equipment.ProcessCompleted += (_, lotId) => completedLots.Add(lotId);
        _equipment.GoOnline();

        _equipment.StartProcess("LOT-1", "RECIPE-A");

        Assert.True(WaitUntil(() => _equipment.State == EquipmentState.Idle));
        Assert.Equal(new[] { "LOT-1" }, completedLots);
    }

    [Fact]
    public void StartProcess_SetsStartTime()
    {
        _equipment.GoOnline();
        var before = DateTime.UtcNow;

        _equipment.StartProcess("LOT-1", "RECIPE-A");

        Assert.NotNull(_equipment.ProcessStartedAtUtc);
        Assert.InRange(_equipment.ProcessStartedAtUtc!.Value, before, DateTime.UtcNow);
    }

    [Fact]
    public void Complete_ClearsStartTime()
    {
        _equipment.GoOnline();
        _equipment.StartProcess("LOT-1", "RECIPE-A");

        _equipment.Complete();

        Assert.Null(_equipment.ProcessStartedAtUtc);
    }

    [Fact]
    public void Abort_ClearsStartTime_AndRaisesProcessAborted()
    {
        var abortedLots = new List<string>();
        _equipment.ProcessAborted += (_, lotId) => abortedLots.Add(lotId);
        _equipment.GoOnline();
        _equipment.StartProcess("LOT-1", "RECIPE-A");

        _equipment.Abort();

        Assert.Null(_equipment.ProcessStartedAtUtc);
        Assert.Equal(new[] { "LOT-1" }, abortedLots);
    }

    [Fact]
    public void RaiseAlarm_WhileRunning_ClearsStartTime()
    {
        _equipment.GoOnline();
        _equipment.StartProcess("LOT-1", "RECIPE-A");

        _equipment.RaiseAlarm(1, "Test alarm");

        Assert.Null(_equipment.ProcessStartedAtUtc);
    }

    [Fact]
    public void AbortThenRestart_CompletesOnlyTheNewLot_Once()
    {
        var completedLots = new List<string>();
        _equipment.ProcessCompleted += (_, lotId) => completedLots.Add(lotId);
        _equipment.GoOnline();
        _equipment.StartProcess("LOT-A", "RECIPE-A");
        _equipment.Abort();

        _equipment.StartProcess("LOT-B", "RECIPE-A");

        Assert.True(WaitUntil(() => _equipment.State == EquipmentState.Idle));
        Thread.Sleep(ShortDuration);
        Assert.Equal(new[] { "LOT-B" }, completedLots);
    }

    [Fact]
    public void ReadParameters_WhileRunning_StaysNearSetpoint()
    {
        _equipment.GoOnline();
        _equipment.StartProcess("LOT-1", "RECIPE-A");
        Thread.Sleep(TimeSpan.FromMilliseconds(250));

        var reading = Assert.Single(_equipment.ReadParameters());

        var allowed = ShortProcessEquipment.TemperatureSetpoint * 0.01;
        Assert.InRange(reading.Value,
            ShortProcessEquipment.TemperatureSetpoint - allowed,
            ShortProcessEquipment.TemperatureSetpoint + allowed);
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
