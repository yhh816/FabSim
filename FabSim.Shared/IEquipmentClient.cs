namespace FabSim.Shared;

// Everything the host app needs to show and control one piece of
// equipment. HostApp depends only on this interface, never on how the
// equipment is reached: in-process (for tests) or over SECS/GEM (FabSim.Link).
// Commands are async because over SECS/GEM each one is a request that
// waits for the equipment's reply on the network.
public interface IEquipmentClient
{
    string Name { get; }
    string LinkStatus { get; }
    EquipmentState State { get; }
    string? CurrentLotId { get; }
    Alarm? CurrentAlarm { get; }
    DateTime? ProcessStartedAtUtc { get; }
    TimeSpan ProcessDuration { get; }

    event EventHandler<string>? LinkStatusChanged;
    event EventHandler<EquipmentState>? StateChanged;
    event EventHandler<Alarm>? AlarmRaised;
    event EventHandler<string>? ProcessCompleted;
    event EventHandler<string>? ProcessAborted;

    IReadOnlyList<ParameterReading> ReadParameters();

    Task<TransitionResult> AreYouThereAsync();
    Task<TransitionResult> GoOnlineAsync();
    Task<TransitionResult> StartAsync();
    Task<TransitionResult> AbortAsync();
    Task<TransitionResult> RaiseTestAlarmAsync();
    Task<TransitionResult> ClearAlarmAsync();
}
