using FabSim.Shared;

namespace FabSim.Simulator;

// A simplified state machine for one piece of fab equipment. Subclasses
// only supply their process parameters, how long a process takes and
// which alarms can happen; this base class owns all state transitions,
// the live parameter timer, random alarms and the events others listen to.
//
// State machine (this project's own simplified model, not a literal
// SEMI standard state model):
//
//   Offline --GoOnline()-----------------> Idle
//   Idle    --StartProcess(lotId,recipe)--> Running
//   Running --Complete()------------------> Idle
//   Running --Abort()---------------------> Idle
//   Idle    --RaiseAlarm(id,text)---------> Alarm
//   Running --RaiseAlarm(id,text)---------> Alarm
//   Alarm   --ClearAlarm()----------------> Idle
//
// Complete() and Abort() both return to Idle, but only Complete() raises
// ProcessCompleted: Abort() means the lot did not finish.
public abstract class Equipment : IDisposable
{
    private static readonly TimeSpan ParameterTickInterval = TimeSpan.FromMilliseconds(500);
    private const double NoiseFraction = 0.002;

    private readonly object _gate = new();
    private readonly Random _random = new();
    private readonly List<ProcessParameter> _parameters;
    private Timer? _parameterTimer;
    private Timer? _completionTimer;

    // Counts started processes. Each timer remembers the run it was
    // created for, so a late callback from an old run is ignored.
    private int _runNumber;

    // If this run was picked for a random alarm, how far into the run it
    // fires; null when this run will finish normally.
    private TimeSpan? _randomAlarmAt;

    protected Equipment(EquipmentId id, string name, IEnumerable<ProcessParameter> parameters)
    {
        Id = id;
        Name = name;
        _parameters = parameters.ToList();
    }

    public EquipmentId Id { get; }
    public string Name { get; }
    public EquipmentState State { get; private set; } = EquipmentState.Offline;
    public string? CurrentLotId { get; private set; }
    public string? CurrentRecipe { get; private set; }
    public Alarm? CurrentAlarm { get; private set; }

    // When the current process started, in UTC; null outside Running.
    // Lets a UI compute progress as (now - this) / ProcessDuration.
    public DateTime? ProcessStartedAtUtc { get; private set; }

    // Chance (0..1) that a process hits a random alarm partway through.
    // Set from the equipment config; tests use 0 or 1 to be predictable.
    public double AlarmChancePerProcess { get; set; } = 0.02;

    // How long a process takes once started, before it auto-completes.
    // Each equipment type overrides this with its own (shortened) duration.
    public abstract TimeSpan ProcessDuration { get; }

    // The alarms this equipment type can raise at random during a run.
    public abstract IReadOnlyList<Alarm> PossibleAlarms { get; }

    public event EventHandler<EquipmentState>? StateChanged;
    public event EventHandler<Alarm>? AlarmRaised;
    public event EventHandler<Alarm>? AlarmCleared;
    public event EventHandler<string>? ProcessStarted;
    public event EventHandler<string>? ProcessCompleted;
    public event EventHandler<string>? ProcessAborted;

    public IReadOnlyList<ParameterReading> ReadParameters()
    {
        lock (_gate)
        {
            return _parameters
                .Select(p => new ParameterReading(p.Name, p.Unit, p.Group, p.Value))
                .ToList();
        }
    }

    public TransitionResult GoOnline()
    {
        lock (_gate)
        {
            if (State != EquipmentState.Offline)
                return TransitionResult.Fail($"GoOnline is only valid from Offline, not {State}.");

            State = EquipmentState.Idle;
        }

        StateChanged?.Invoke(this, EquipmentState.Idle);
        return TransitionResult.Ok();
    }

    public TransitionResult StartProcess(string lotId, string recipe)
    {
        lock (_gate)
        {
            if (State != EquipmentState.Idle)
                return TransitionResult.Fail($"StartProcess is only valid from Idle, not {State}.");

            _runNumber++;
            CurrentLotId = lotId;
            CurrentRecipe = recipe;
            State = EquipmentState.Running;
            ProcessStartedAtUtc = DateTime.UtcNow;
            _randomAlarmAt = PickRandomAlarmTime();
            StartTimers(_runNumber);
        }

        StateChanged?.Invoke(this, EquipmentState.Running);
        ProcessStarted?.Invoke(this, lotId);
        return TransitionResult.Ok();
    }

    public TransitionResult Complete() => CompleteRun(expectedRun: null);

    public TransitionResult Abort()
    {
        string? abortedLotId;

        lock (_gate)
        {
            if (State != EquipmentState.Running)
                return TransitionResult.Fail($"Abort is only valid from Running, not {State}.");

            StopTimers();
            abortedLotId = CurrentLotId;
            ClearRunInfo();
            State = EquipmentState.Idle;
        }

        StateChanged?.Invoke(this, EquipmentState.Idle);
        if (abortedLotId is not null)
            ProcessAborted?.Invoke(this, abortedLotId);
        return TransitionResult.Ok();
    }

    public TransitionResult RaiseAlarm(int alarmId, string text)
    {
        Alarm alarm;

        lock (_gate)
        {
            if (State is not (EquipmentState.Idle or EquipmentState.Running))
                return TransitionResult.Fail($"RaiseAlarm is only valid from Idle or Running, not {State}.");

            StopTimers();
            ProcessStartedAtUtc = null;
            alarm = new Alarm(alarmId, text);
            CurrentAlarm = alarm;
            State = EquipmentState.Alarm;
        }

        StateChanged?.Invoke(this, EquipmentState.Alarm);
        AlarmRaised?.Invoke(this, alarm);
        return TransitionResult.Ok();
    }

    public TransitionResult ClearAlarm()
    {
        Alarm? clearedAlarm;

        lock (_gate)
        {
            if (State != EquipmentState.Alarm)
                return TransitionResult.Fail($"ClearAlarm is only valid from Alarm, not {State}.");

            clearedAlarm = CurrentAlarm;
            CurrentAlarm = null;
            ClearRunInfo();
            State = EquipmentState.Idle;
        }

        StateChanged?.Invoke(this, EquipmentState.Idle);
        if (clearedAlarm is not null)
            AlarmCleared?.Invoke(this, clearedAlarm);
        return TransitionResult.Ok();
    }

    // Shared by Complete() (expectedRun = null, always allowed) and the
    // completion timer (expectedRun = the run it was started for).
    private TransitionResult CompleteRun(int? expectedRun)
    {
        string? completedLotId;

        lock (_gate)
        {
            if (expectedRun is not null && expectedRun != _runNumber)
                return TransitionResult.Fail("Ignored a completion timer from an earlier run.");

            if (State != EquipmentState.Running)
                return TransitionResult.Fail($"Complete is only valid from Running, not {State}.");

            StopTimers();
            completedLotId = CurrentLotId;
            ClearRunInfo();
            State = EquipmentState.Idle;
        }

        StateChanged?.Invoke(this, EquipmentState.Idle);
        if (completedLotId is not null)
            ProcessCompleted?.Invoke(this, completedLotId);
        return TransitionResult.Ok();
    }

    // Only called from inside a lock(_gate) block.
    private void ClearRunInfo()
    {
        CurrentLotId = null;
        CurrentRecipe = null;
        ProcessStartedAtUtc = null;
        _randomAlarmAt = null;
    }

    // Rolls the dice once per run. A picked run alarms somewhere between
    // 20% and 80% of the way through, so it is visible on screen.
    private TimeSpan? PickRandomAlarmTime()
    {
        if (PossibleAlarms.Count == 0 || _random.NextDouble() >= AlarmChancePerProcess)
            return null;

        return ProcessDuration * (0.2 + 0.6 * _random.NextDouble());
    }

    // Starts the parameter-noise timer and the one-shot completion timer.
    // Only called from inside a lock(_gate) block above.
    private void StartTimers(int run)
    {
        _parameterTimer = new Timer(_ => OnParameterTick(run), null, ParameterTickInterval, ParameterTickInterval);
        _completionTimer = new Timer(_ => CompleteRun(run), null, ProcessDuration, Timeout.InfiniteTimeSpan);
    }

    // Stops both timers. Only called from inside a lock(_gate) block above.
    // Dispose does not wait for a callback that is already running, which
    // is why the callbacks check the run number themselves.
    private void StopTimers()
    {
        _parameterTimer?.Dispose();
        _parameterTimer = null;
        _completionTimer?.Dispose();
        _completionTimer = null;
    }

    // Sets every parameter to its setpoint plus up to +/-0.2% noise, and
    // fires this run's random alarm once its time has come. The alarm is
    // raised after leaving the lock, because RaiseAlarm takes it again
    // and raises events, which must not run while the lock is held.
    private void OnParameterTick(int run)
    {
        Alarm? alarmToRaise = null;

        lock (_gate)
        {
            if (run != _runNumber || State != EquipmentState.Running)
                return;

            foreach (var parameter in _parameters)
            {
                var noise = (_random.NextDouble() - 0.5) * 2 * NoiseFraction;
                parameter.Value = parameter.Setpoint * (1 + noise);
            }

            if (_randomAlarmAt is { } alarmAt && DateTime.UtcNow - ProcessStartedAtUtc >= alarmAt)
            {
                _randomAlarmAt = null;
                alarmToRaise = PossibleAlarms[_random.Next(PossibleAlarms.Count)];
            }
        }

        if (alarmToRaise is not null)
            RaiseAlarm(alarmToRaise.Id, alarmToRaise.Text);
    }

    public void Dispose()
    {
        lock (_gate)
        {
            StopTimers();
        }
    }
}
