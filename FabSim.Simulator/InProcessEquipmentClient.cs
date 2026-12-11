using FabSim.Shared;

namespace FabSim.Simulator;

// Adapts a real Equipment instance to IEquipmentClient by calling it
// directly in the same process, with no network in between. The app now
// uses the SECS/GEM client from FabSim.Link; this one stays for view model
// tests, where a fast, predictable client is more useful than a socket.
public class InProcessEquipmentClient : IEquipmentClient
{
    public const int TestAlarmId = 9001;
    public const string TestAlarmText = "Test alarm triggered manually.";

    private readonly Equipment _equipment;
    private int _lotCounter;

    public InProcessEquipmentClient(Equipment equipment)
    {
        _equipment = equipment;
        _equipment.StateChanged += (_, state) => StateChanged?.Invoke(this, state);
        _equipment.AlarmRaised += (_, alarm) => AlarmRaised?.Invoke(this, alarm);
        _equipment.ProcessCompleted += (_, lotId) => ProcessCompleted?.Invoke(this, lotId);
        _equipment.ProcessAborted += (_, lotId) => ProcessAborted?.Invoke(this, lotId);
    }

    public string Name => _equipment.Name;
    public string LinkStatus => "IN-PROCESS";
    public EquipmentState State => _equipment.State;
    public string? CurrentLotId => _equipment.CurrentLotId;
    public Alarm? CurrentAlarm => _equipment.CurrentAlarm;
    public DateTime? ProcessStartedAtUtc => _equipment.ProcessStartedAtUtc;
    public TimeSpan ProcessDuration => _equipment.ProcessDuration;

    // Never raised: an in-process link cannot disconnect.
    public event EventHandler<string>? LinkStatusChanged { add { } remove { } }
    public event EventHandler<EquipmentState>? StateChanged;
    public event EventHandler<Alarm>? AlarmRaised;
    public event EventHandler<string>? ProcessCompleted;
    public event EventHandler<string>? ProcessAborted;

    public IReadOnlyList<ParameterReading> ReadParameters() => _equipment.ReadParameters();

    public Task<TransitionResult> AreYouThereAsync() => Task.FromResult(TransitionResult.Ok());

    public Task<TransitionResult> GoOnlineAsync() => Task.FromResult(_equipment.GoOnline());

    // The UI has no lot/recipe entry fields, so this generates a throwaway
    // lot id and uses a fixed recipe name. The counter only moves forward
    // when the start actually succeeds.
    public Task<TransitionResult> StartAsync()
    {
        var result = _equipment.StartProcess($"LOT-{_lotCounter + 1}", "RECIPE-STD");
        if (result.Success)
            _lotCounter++;
        return Task.FromResult(result);
    }

    public Task<TransitionResult> AbortAsync() => Task.FromResult(_equipment.Abort());

    public Task<TransitionResult> RaiseTestAlarmAsync() =>
        Task.FromResult(_equipment.RaiseAlarm(TestAlarmId, TestAlarmText));

    public Task<TransitionResult> ClearAlarmAsync() => Task.FromResult(_equipment.ClearAlarm());
}
