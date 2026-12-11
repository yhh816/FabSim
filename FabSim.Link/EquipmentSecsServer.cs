using FabSim.Shared;
using FabSim.Simulator;
using Microsoft.Extensions.Options;
using Secs4Net;
using System.Threading.Channels;
using static Secs4Net.Item;

namespace FabSim.Link;

// The equipment side of the SECS/GEM link: listens on a TCP port as the
// HSMS passive side, answers host requests using the simulated Equipment,
// and reports the equipment's own events (S6F11) and alarms (S5F1).
// One server per tool, so eight tools means eight ports.
public sealed class EquipmentSecsServer : IAsyncDisposable
{
    private readonly Equipment _equipment;
    private readonly StatusVariableTable _statusVariables;
    private readonly HsmsConnection _connection;
    private readonly SecsGem _secsGem;
    private readonly CancellationTokenSource _stop = new();

    // Replies and event reports share this gate so a command's reply is
    // always sent before the events the command caused.
    private readonly SemaphoreSlim _sendGate = new(1, 1);
    private readonly Channel<SecsMessage> _reports = Channel.CreateUnbounded<SecsMessage>();
    private uint _nextDataId;

    public EquipmentSecsServer(Equipment equipment, int port, MessageLog log)
    {
        _equipment = equipment;
        _statusVariables = new StatusVariableTable(equipment);

        var options = Options.Create(SecsOptions.ForEquipment(port));
        var logger = new SecsLogger(log, equipment.Name, recordTraffic: false);
        _connection = new HsmsConnection(options, logger);
        _secsGem = new SecsGem(options, _connection, logger);

        SubscribeToEquipment();
        _connection.Start(_stop.Token);
        _ = Task.Run(HandlePrimaryMessagesAsync);
        _ = Task.Run(SendReportsAsync);
    }

    public int Port => _connection.Port;

    public async ValueTask DisposeAsync()
    {
        UnsubscribeFromEquipment();
        _stop.Cancel();
        await _connection.DisposeAsync();
        _secsGem.Dispose();
        _stop.Dispose();
    }

    // ---- Requests from the host -------------------------------------------

    private async Task HandlePrimaryMessagesAsync()
    {
        try
        {
            await foreach (var request in _secsGem.GetPrimaryMessageAsync(_stop.Token))
                await HandleOneAsync(request);
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }

    private async Task HandleOneAsync(PrimaryMessageWrapper request)
    {
        await _sendGate.WaitAsync();
        try
        {
            using var message = request.PrimaryMessage;
            using var reply = BuildReply(message);
            if (message.ReplyExpected)
                await request.TryReplyAsync(reply); // null reply = S9F7 (library behavior)
        }
        catch (Exception) when (_stop.IsCancellationRequested)
        {
            // The connection closed while replying during shutdown.
        }
        catch (SecsException)
        {
            // The host is gone or timed out; Secs4Net already logged it.
        }
        finally
        {
            _sendGate.Release();
        }
    }

    // Returns null for messages this equipment does not understand.
    private SecsMessage? BuildReply(SecsMessage message) => (message.S, message.F) switch
    {
        (1, 1) => EquipmentMessages.OnlineData(),
        (1, 3) => ReplyToStatusRequest(message),
        (1, 11) => EquipmentMessages.StatusVariableNamelistReply(_statusVariables.All),
        (1, 13) => EquipmentMessages.EstablishCommunicationsAcknowledge(),
        (1, 17) => ReplyToOnlineRequest(),
        (2, 41) => ReplyToHostCommand(message),
        _ => null
    };

    private SecsMessage ReplyToStatusRequest(SecsMessage message)
    {
        var svids = MessageReader.ReadStatusVariableIds(message);
        if (svids.Count == 0)
            svids = _statusVariables.All.Select(v => v.Id).ToList();
        return EquipmentMessages.SelectedStatusData(svids.Select(_statusVariables.ReadValue));
    }

    // PROJECT simplification: "online" here is the simulator's Offline -> Idle
    // step. Real E30 has a separate control state (ONLINE LOCAL/REMOTE).
    private SecsMessage ReplyToOnlineRequest()
    {
        if (_equipment.State != EquipmentState.Offline)
            return EquipmentMessages.OnlineAcknowledge(GemConstants.OnlineAckAlreadyOnline);

        var result = _equipment.GoOnline();
        return EquipmentMessages.OnlineAcknowledge(
            result.Success ? GemConstants.OnlineAckAccepted : GemConstants.OnlineAckNotAllowed);
    }

    private SecsMessage ReplyToHostCommand(SecsMessage message)
    {
        var (command, parameters) = MessageReader.ReadHostCommand(message);
        byte ack = RunHostCommand(command, parameters);
        return EquipmentMessages.HostCommandAcknowledge(ack);
    }

    private byte RunHostCommand(string command, Dictionary<string, string> parameters)
    {
        switch (command)
        {
            case GemConstants.CommandStart:
                if (!parameters.TryGetValue(GemConstants.ParameterLotId, out var lotId) ||
                    !parameters.TryGetValue(GemConstants.ParameterRecipe, out var recipe))
                    return GemConstants.HostCommandParameterError;
                return ToAck(_equipment.StartProcess(lotId, recipe));
            case GemConstants.CommandAbort:
                return ToAck(_equipment.Abort());
            case GemConstants.CommandClearAlarm:
                return ToAck(_equipment.ClearAlarm());
            case GemConstants.CommandRaiseTestAlarm:
                return ToAck(_equipment.RaiseAlarm(GemConstants.TestAlarmId, GemConstants.TestAlarmText));
            default:
                return GemConstants.HostCommandInvalid;
        }
    }

    private static byte ToAck(TransitionResult result) =>
        result.Success ? GemConstants.HostCommandOk : GemConstants.HostCommandCannotPerformNow;

    // ---- Reports to the host -----------------------------------------------

    private void SubscribeToEquipment()
    {
        _equipment.StateChanged += OnStateChanged;
        _equipment.ProcessStarted += OnProcessStarted;
        _equipment.ProcessCompleted += OnProcessCompleted;
        _equipment.ProcessAborted += OnProcessAborted;
        _equipment.AlarmRaised += OnAlarmRaised;
        _equipment.AlarmCleared += OnAlarmCleared;
    }

    private void UnsubscribeFromEquipment()
    {
        _equipment.StateChanged -= OnStateChanged;
        _equipment.ProcessStarted -= OnProcessStarted;
        _equipment.ProcessCompleted -= OnProcessCompleted;
        _equipment.ProcessAborted -= OnProcessAborted;
        _equipment.AlarmRaised -= OnAlarmRaised;
        _equipment.AlarmCleared -= OnAlarmCleared;
    }

    private void OnStateChanged(object? sender, EquipmentState state) =>
        SendReport(EventReport(GemConstants.EventStateChanged, A(state.ToString())));

    private void OnProcessStarted(object? sender, string lotId) =>
        SendReport(EventReport(GemConstants.EventProcessStarted,
            A(lotId),
            A(_equipment.CurrentRecipe ?? ""),
            U4((uint)_equipment.ProcessDuration.TotalMilliseconds)));

    private void OnProcessCompleted(object? sender, string lotId) =>
        SendReport(EventReport(GemConstants.EventProcessCompleted, A(lotId)));

    private void OnProcessAborted(object? sender, string lotId) =>
        SendReport(EventReport(GemConstants.EventProcessAborted, A(lotId)));

    private void OnAlarmRaised(object? sender, Alarm alarm) =>
        SendReport(EquipmentMessages.AlarmReport(isSet: true, alarm.Id, alarm.Text));

    private void OnAlarmCleared(object? sender, Alarm alarm) =>
        SendReport(EquipmentMessages.AlarmReport(isSet: false, alarm.Id, alarm.Text));

    private SecsMessage EventReport(uint eventId, params Item[] values) =>
        EquipmentMessages.EventReport(Interlocked.Increment(ref _nextDataId), eventId, values);

    // Equipment events arrive on timer threads and must not wait for the
    // network, so they are queued here and sent one by one, in order, by
    // SendReportsAsync.
    private void SendReport(SecsMessage report) => _reports.Writer.TryWrite(report);

    // Without a selected host the report is dropped (a real tool would
    // spool it and send it later).
    private async Task SendReportsAsync()
    {
        try
        {
            await foreach (var report in _reports.Reader.ReadAllAsync(_stop.Token))
                await SendOneReportAsync(report);
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }

    private async Task SendOneReportAsync(SecsMessage report)
    {
        await _sendGate.WaitAsync();
        try
        {
            if (_connection.State == ConnectionState.Selected)
                using (await _secsGem.SendAsync(report, _stop.Token)) { }
        }
        catch (Exception) when (_stop.IsCancellationRequested)
        {
            // Shutting down.
        }
        catch (SecsException)
        {
            // T3 timeout or an error reply; Secs4Net already logged it.
        }
        finally
        {
            _sendGate.Release();
            report.Dispose();
        }
    }
}
