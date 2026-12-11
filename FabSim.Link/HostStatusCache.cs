using FabSim.Shared;

namespace FabSim.Link;

// The host's copy of one tool's status, built only from what arrived over
// SECS: polls (S1F4), event reports (S6F11) and alarm reports (S5F1).
// Each Apply method updates the copy under a lock and returns what changed,
// so the caller can raise GUI events after the lock is released.
public class HostStatusCache
{
    // The fixed SVIDs every poll asks for, in this order, before the parameters.
    public static readonly IReadOnlyList<uint> FixedSvids = new[]
    {
        GemConstants.SvidState,
        GemConstants.SvidLotId,
        GemConstants.SvidRecipe,
        GemConstants.SvidProcessElapsedMs,
        GemConstants.SvidProcessDurationMs,
        GemConstants.SvidAlarmId,
        GemConstants.SvidAlarmText
    };

    private readonly object _gate = new();
    private List<StatusVariableInfo> _parameters = new();
    private double[] _parameterValues = Array.Empty<double>();

    public EquipmentState State { get; private set; } = EquipmentState.Offline;
    public string? LotId { get; private set; }
    public Alarm? Alarm { get; private set; }
    private DateTime? _processStartedAtUtc;
    private TimeSpan _processDuration;

    // DateTime? and TimeSpan are not read atomically, so these take the lock.
    public DateTime? ProcessStartedAtUtc
    {
        get { lock (_gate) return _processStartedAtUtc; }
        private set { lock (_gate) _processStartedAtUtc = value; }
    }

    public TimeSpan ProcessDuration
    {
        get { lock (_gate) return _processDuration; }
        private set { lock (_gate) _processDuration = value; }
    }
    public bool HasNamelist { get; private set; }

    // Keeps the process parameters (SVID >= FirstParameterSvid) from S1F12.
    public void SetNamelist(IEnumerable<StatusVariableInfo> variables)
    {
        lock (_gate)
        {
            _parameters = variables
                .Where(v => v.Id >= GemConstants.FirstParameterSvid)
                .OrderBy(v => v.Id)
                .ToList();
            _parameterValues = new double[_parameters.Count];
            HasNamelist = true;
        }
    }

    public IReadOnlyList<uint> PolledSvids()
    {
        lock (_gate)
        {
            return FixedSvids.Concat(_parameters.Select(p => p.Id)).ToList();
        }
    }

    public IReadOnlyList<ParameterReading> ReadParameters()
    {
        lock (_gate)
        {
            return _parameters
                .Select((p, index) => ToReading(p, _parameterValues[index]))
                .ToList();
        }
    }

    public StatusChange ApplySnapshot(StatusSnapshot snapshot)
    {
        lock (_gate)
        {
            var newState = SetState(snapshot.State);
            var newAlarm = SetAlarm(snapshot.Alarm);
            LotId = snapshot.LotId;
            ProcessDuration = snapshot.Duration;
            SetStartTimeFromElapsed(snapshot.Elapsed);
            CopyParameterValues(snapshot.ParameterValues);
            return new StatusChange(NewState: newState, NewAlarm: newAlarm);
        }
    }

    public StatusChange ApplyAlarmReport(AlarmReport report)
    {
        lock (_gate)
        {
            if (!report.IsSet)
            {
                Alarm = null;
                return StatusChange.None;
            }

            return new StatusChange(NewAlarm: SetAlarm(new Alarm(report.AlarmId, report.Text)));
        }
    }

    public StatusChange ApplyEvent(CollectionEvent report)
    {
        lock (_gate)
        {
            switch (report.EventId)
            {
                case GemConstants.EventStateChanged when report.State is { } state:
                    return new StatusChange(NewState: SetState(state));
                case GemConstants.EventProcessStarted:
                    LotId = report.LotId;
                    ProcessStartedAtUtc = DateTime.UtcNow;
                    ProcessDuration = report.Duration ?? ProcessDuration;
                    return StatusChange.None;
                case GemConstants.EventProcessCompleted:
                    ClearRun();
                    return new StatusChange(CompletedLotId: report.LotId);
                case GemConstants.EventProcessAborted:
                    ClearRun();
                    return new StatusChange(AbortedLotId: report.LotId);
                default:
                    return StatusChange.None;
            }
        }
    }

    // "Temperature.TOP" -> group Temperature, name "TOP". Names without a
    // known group prefix fall into the Process group.
    public static ParameterReading ToReading(StatusVariableInfo variable, double value)
    {
        int dot = variable.Name.IndexOf('.');
        if (dot > 0 && Enum.TryParse<ParameterGroup>(variable.Name[..dot], out var group))
            return new ParameterReading(variable.Name[(dot + 1)..], variable.Unit, group, value);
        return new ParameterReading(variable.Name, variable.Unit, ParameterGroup.Process, value);
    }

    // Returns the new state, or null if it did not change.
    private EquipmentState? SetState(EquipmentState state)
    {
        if (State == state)
            return null;
        State = state;
        return state;
    }

    // Returns the alarm if it is new, or null if nothing new was raised.
    private Alarm? SetAlarm(Alarm? alarm)
    {
        bool isNew = alarm is not null && alarm.Id != Alarm?.Id;
        Alarm = alarm;
        return isNew ? alarm : null;
    }

    // Polls only say how long the run has lasted; keep the start time from
    // the ProcessStarted event if we have one, so the clock does not jump.
    private void SetStartTimeFromElapsed(TimeSpan elapsed)
    {
        if (elapsed == TimeSpan.Zero)
            ProcessStartedAtUtc = null;
        else
            ProcessStartedAtUtc ??= DateTime.UtcNow - elapsed;
    }

    private void CopyParameterValues(IReadOnlyList<double> values)
    {
        int count = Math.Min(values.Count, _parameterValues.Length);
        for (int i = 0; i < count; i++)
            _parameterValues[i] = values[i];
    }

    private void ClearRun()
    {
        LotId = null;
        ProcessStartedAtUtc = null;
    }
}
