using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FabSim.Shared;

namespace FabSim.HostApp;

// Backs one tool: its card in the overview and its detail panel. Wraps one
// IEquipmentClient and turns its state into bindable text, flags and button
// availability, plus one command per action (each command is one SECS
// request when the client is a HostSecsClient).
public partial class EquipmentViewModel : ObservableObject, IDisposable
{
    private static readonly TimeSpan LiveRefreshInterval = TimeSpan.FromMilliseconds(500);
    private const string NoValue = "--";

    private readonly IEquipmentClient _client;
    private readonly IUiScheduler _scheduler;
    private readonly IDisposable _liveRefreshTimer;

    // How the last lot ended; shown in the phase bar while Idle.
    private ProcessPhase _idlePhase = ProcessPhase.Standby;
    private string? _lastCommandError;

    // All parameter rows in the order the client reports them, so each
    // tick can update row i from reading i without searching by name.
    private readonly List<ParameterRowViewModel> _parameterRows = new();

    public EquipmentViewModel(IEquipmentClient client, IUiScheduler scheduler)
    {
        _client = client;
        _scheduler = scheduler;

        // The client's events can fire on a simulator timer thread, so each
        // handler is posted to the UI thread before touching any property.
        _client.StateChanged += (_, _) => _scheduler.Post(RefreshFromClient);
        _client.AlarmRaised += (_, _) => _scheduler.Post(OnAlarmRaised);
        _client.ProcessCompleted += (_, _) => _scheduler.Post(() => OnProcessEnded(ProcessPhase.End));
        _client.ProcessAborted += (_, _) => _scheduler.Post(() => OnProcessEnded(ProcessPhase.Abort));
        _client.LinkStatusChanged += (_, status) => _scheduler.Post(() => LinkStatus = status);

        LinkStatus = _client.LinkStatus;
        _liveRefreshTimer = _scheduler.Every(LiveRefreshInterval, RefreshLiveValues);

        RefreshFromClient();
        RefreshParameterRows();
        RefreshProcessTiming();
    }

    public string EquipmentName => _client.Name;

    // Temperature parameters, and all others (gas and process) in a second list.
    public ObservableCollection<ParameterRowViewModel> TemperatureRows { get; } = new();
    public ObservableCollection<ParameterRowViewModel> GasRows { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLinkUp))]
    private string _linkStatus = string.Empty;

    // "SELECTED" is the HSMS state in which SECS messages can flow.
    public bool IsLinkUp => LinkStatus is "SELECTED" or "IN-PROCESS";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOffline), nameof(IsIdle), nameof(IsRunning), nameof(IsInAlarm))]
    [NotifyCanExecuteChangedFor(nameof(GoOnlineCommand))]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    [NotifyCanExecuteChangedFor(nameof(AbortCommand))]
    [NotifyCanExecuteChangedFor(nameof(RaiseTestAlarmCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearAlarmCommand))]
    private EquipmentState _state;

    [ObservableProperty] private string _statusText = string.Empty;
    [ObservableProperty] private string _controlStateText = string.Empty;
    [ObservableProperty] private bool _isOnline;
    [ObservableProperty] private string _messageCode = string.Empty;
    [ObservableProperty] private string _messageText = string.Empty;
    [ObservableProperty] private bool _hasAlarm;
    [ObservableProperty] private string _lotText = string.Empty;
    [ObservableProperty] private string _startTimeText = NoValue;
    [ObservableProperty] private string _estEndTimeText = NoValue;
    [ObservableProperty] private string _processTimeText = "00:00:00";
    [ObservableProperty] private string _progressText = "0 %";
    [ObservableProperty] private double _progress;

    // Set by MainWindowViewModel. Only the selected tool's parameter panel
    // is on screen, so the others skip the parameter refresh on each tick.
    [ObservableProperty] private bool _isSelected;

    partial void OnIsSelectedChanged(bool value)
    {
        if (value)
            RefreshParameterRows();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStandby), nameof(IsReady), nameof(IsRun), nameof(IsEnd), nameof(IsAbort), nameof(PhaseText))]
    private ProcessPhase _phase;

    // One flag per state, so the view can color a card with Classes.
    public bool IsOffline => State == EquipmentState.Offline;
    public bool IsIdle => State == EquipmentState.Idle;
    public bool IsRunning => State == EquipmentState.Running;
    public bool IsInAlarm => State == EquipmentState.Alarm;

    public bool IsStandby => Phase == ProcessPhase.Standby;
    public bool IsReady => Phase == ProcessPhase.Ready;
    public bool IsRun => Phase == ProcessPhase.Run;
    public bool IsEnd => Phase == ProcessPhase.End;
    public bool IsAbort => Phase == ProcessPhase.Abort;
    public string PhaseText => Phase == ProcessPhase.None ? NoValue : Phase.ToString().ToUpperInvariant();

    [RelayCommand]
    private async Task AreYouThere() => ShowResult(await _client.AreYouThereAsync());

    [RelayCommand(CanExecute = nameof(CanGoOnline))]
    private async Task GoOnline() => ShowResult(await _client.GoOnlineAsync());

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task Start() => ShowResult(await _client.StartAsync());

    [RelayCommand(CanExecute = nameof(CanAbort))]
    private async Task Abort() => ShowResult(await _client.AbortAsync());

    [RelayCommand(CanExecute = nameof(CanRaiseTestAlarm))]
    private async Task RaiseTestAlarm() => ShowResult(await _client.RaiseTestAlarmAsync());

    [RelayCommand(CanExecute = nameof(CanClearAlarm))]
    private async Task ClearAlarm() => ShowResult(await _client.ClearAlarmAsync());

    private bool CanGoOnline() => State == EquipmentState.Offline;
    private bool CanStart() => State == EquipmentState.Idle;
    private bool CanAbort() => State == EquipmentState.Running;
    private bool CanRaiseTestAlarm() => State is EquipmentState.Idle or EquipmentState.Running;
    private bool CanClearAlarm() => State == EquipmentState.Alarm;

    public void Dispose() => _liveRefreshTimer.Dispose();

    // Remembers a failed command's error so the message bar can show it;
    // a successful command clears it again.
    private void ShowResult(TransitionResult result)
    {
        _lastCommandError = result.Success ? null : result.Error;
        RefreshFromClient();
    }

    private void OnAlarmRaised()
    {
        _idlePhase = ProcessPhase.Standby;
        RefreshFromClient();
    }

    private void OnProcessEnded(ProcessPhase endPhase)
    {
        _idlePhase = endPhase;
        RefreshFromClient();
    }

    // Re-reads the state from the client. Called on startup, after every
    // command, and whenever the client raises an event.
    private void RefreshFromClient()
    {
        State = _client.State;
        StatusText = _client.State.ToString().ToUpperInvariant();
        IsOnline = _client.State != EquipmentState.Offline;
        ControlStateText = IsOnline ? "ON-LINE" : "OFF-LINE";
        LotText = _client.CurrentLotId ?? string.Empty;
        Phase = PhaseFor(_client.State);
        RefreshMessage();
    }

    private ProcessPhase PhaseFor(EquipmentState state) => state switch
    {
        EquipmentState.Running => ProcessPhase.Run,
        EquipmentState.Idle => _idlePhase,
        _ => ProcessPhase.None
    };

    // An active alarm wins over a command error; with neither, the bar is empty.
    private void RefreshMessage()
    {
        var alarm = _client.CurrentAlarm;
        HasAlarm = alarm is not null;

        if (alarm is not null)
            (MessageCode, MessageText) = (alarm.Id.ToString(), alarm.Text);
        else if (_lastCommandError is not null)
            (MessageCode, MessageText) = ("ERR", _lastCommandError);
        else
            (MessageCode, MessageText) = (string.Empty, "No message");
    }

    // Runs on every timer tick: the process timing (the card's progress bar
    // needs it for every tool) and, for the selected tool, the parameters.
    private void RefreshLiveValues()
    {
        if (IsSelected)
            RefreshParameterRows();
        RefreshProcessTiming();
    }

    // Over SECS the parameter names arrive a moment after connecting
    // (S1F11/S1F12), so the rows are built when the count first changes.
    private void RefreshParameterRows()
    {
        var readings = _client.ReadParameters();
        if (readings.Count != _parameterRows.Count)
            BuildParameterRows(readings);

        for (int i = 0; i < readings.Count; i++)
            _parameterRows[i].Update(readings[i].Value);
    }

    private void BuildParameterRows(IReadOnlyList<ParameterReading> readings)
    {
        TemperatureRows.Clear();
        GasRows.Clear();
        _parameterRows.Clear();
        foreach (var reading in readings)
        {
            var row = new ParameterRowViewModel(reading);
            _parameterRows.Add(row);
            if (reading.Group == ParameterGroup.Temperature)
                TemperatureRows.Add(row);
            else
                GasRows.Add(row);
        }
    }

    private void RefreshProcessTiming()
    {
        if (_client.ProcessStartedAtUtc is not { } startedAtUtc)
        {
            StartTimeText = NoValue;
            EstEndTimeText = NoValue;
            ProcessTimeText = "00:00:00";
            Progress = 0;
            ProgressText = "0 %";
            return;
        }

        var duration = _client.ProcessDuration;
        var elapsed = DateTime.UtcNow - startedAtUtc;
        var startedAtLocal = startedAtUtc.ToLocalTime();

        StartTimeText = startedAtLocal.ToString("HH:mm:ss");
        EstEndTimeText = (startedAtLocal + duration).ToString("HH:mm:ss");
        ProcessTimeText = elapsed.ToString(@"hh\:mm\:ss");
        Progress = Math.Clamp(elapsed.TotalSeconds / duration.TotalSeconds * 100, 0, 100);
        ProgressText = $"{Progress:0} %";
    }
}
