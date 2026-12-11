using FabSim.Shared;
using Microsoft.Extensions.Options;
using Secs4Net;

namespace FabSim.Link;

// The host side of the SECS/GEM link for one tool: connects as the HSMS
// active side, sends commands (S1F1, S1F17, S2F41), polls status (S1F3) and
// answers the tool's alarm (S5F1) and event (S6F11) reports. It implements
// IEquipmentClient, so the GUI never sees SECS messages or Secs4Net types.
public sealed class HostSecsClient : IEquipmentClient, IAsyncDisposable
{
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    public const string Recipe = "RECIPE-STD";

    private readonly HsmsConnection _connection;
    private readonly SecsGem _secsGem;
    private readonly SecsLogger _logger;
    private readonly CancellationTokenSource _stop = new();
    private readonly HostStatusCache _status = new();
    private int _lotCounter;

    public HostSecsClient(string name, int port, MessageLog log)
    {
        Name = name;
        var options = Options.Create(SecsOptions.ForHost(port));
        _logger = new SecsLogger(log, name, recordTraffic: true);
        _connection = new HsmsConnection(options, _logger) { LinkTestEnabled = true };
        _secsGem = new SecsGem(options, _connection, _logger);

        _connection.ConnectionChanged += OnConnectionChanged;
        _connection.Start(_stop.Token);
        _ = Task.Run(HandlePrimaryMessagesAsync);
        _ = Task.Run(PollStatusAsync);
    }

    public string Name { get; }
    public string LinkStatus => _connection.State.ToString().ToUpperInvariant();
    public EquipmentState State => _status.State;
    public string? CurrentLotId => _status.LotId;
    public Alarm? CurrentAlarm => _status.Alarm;
    public DateTime? ProcessStartedAtUtc => _status.ProcessStartedAtUtc;
    public TimeSpan ProcessDuration => _status.ProcessDuration;

    public event EventHandler<string>? LinkStatusChanged;
    public event EventHandler<EquipmentState>? StateChanged;
    public event EventHandler<Alarm>? AlarmRaised;
    public event EventHandler<string>? ProcessCompleted;
    public event EventHandler<string>? ProcessAborted;

    public IReadOnlyList<ParameterReading> ReadParameters() => _status.ReadParameters();

    public async ValueTask DisposeAsync()
    {
        _connection.ConnectionChanged -= OnConnectionChanged;
        _stop.Cancel();
        await _connection.DisposeAsync();
        _secsGem.Dispose();
        _stop.Dispose();
    }

    // ---- Commands from the GUI ---------------------------------------------

    public Task<TransitionResult> AreYouThereAsync() =>
        RequestAsync(HostMessages.AreYouThere(), _ => TransitionResult.Ok());

    public Task<TransitionResult> GoOnlineAsync() =>
        RequestAsync(HostMessages.RequestOnline(), reply => MessageReader.ReadOnlineAck(reply) switch
        {
            GemConstants.OnlineAckAccepted => TransitionResult.Ok(),
            GemConstants.OnlineAckAlreadyOnline => TransitionResult.Fail("Equipment is already online (ONLACK 2)."),
            var code => TransitionResult.Fail($"Equipment refused to go online (ONLACK {code}).")
        });

    public async Task<TransitionResult> StartAsync()
    {
        int lotNumber = _lotCounter + 1;
        string lotId = $"LOT-{lotNumber:0000}";
        var result = await SendHostCommandAsync(GemConstants.CommandStart,
            (GemConstants.ParameterLotId, lotId),
            (GemConstants.ParameterRecipe, Recipe));
        if (result.Success)
            _lotCounter = lotNumber;
        return result;
    }

    public Task<TransitionResult> AbortAsync() => SendHostCommandAsync(GemConstants.CommandAbort);

    public Task<TransitionResult> RaiseTestAlarmAsync() => SendHostCommandAsync(GemConstants.CommandRaiseTestAlarm);

    public Task<TransitionResult> ClearAlarmAsync() => SendHostCommandAsync(GemConstants.CommandClearAlarm);

    private Task<TransitionResult> SendHostCommandAsync(string command, params (string, string)[] parameters) =>
        RequestAsync(HostMessages.HostCommand(command, parameters),
            reply => HostCommandResult(command, MessageReader.ReadHostCommandAck(reply)));

    private static TransitionResult HostCommandResult(string command, byte ack) => ack switch
    {
        GemConstants.HostCommandOk => TransitionResult.Ok(),
        GemConstants.HostCommandInvalid => TransitionResult.Fail($"{command}: command not recognized (HCACK 1)."),
        GemConstants.HostCommandCannotPerformNow => TransitionResult.Fail($"{command}: cannot perform now (HCACK 2)."),
        GemConstants.HostCommandParameterError => TransitionResult.Fail($"{command}: parameter error (HCACK 3)."),
        _ => TransitionResult.Fail($"{command}: rejected (HCACK {ack}).")
    };

    // Sends one primary message, waits for the reply and turns it into a
    // TransitionResult. Network problems become a failed result, not an exception.
    private async Task<TransitionResult> RequestAsync(SecsMessage request, Func<SecsMessage, TransitionResult> readReply)
    {
        using (request)
        {
            if (_connection.State != ConnectionState.Selected)
                return TransitionResult.Fail($"Not connected (HSMS {LinkStatus}).");

            try
            {
                using var reply = await _secsGem.SendAsync(request, _stop.Token);
                return readReply(reply);
            }
            catch (SecsException ex)
            {
                return TransitionResult.Fail(ex.Message);
            }
            catch (Exception ex) when (IsBadLayout(ex))
            {
                _logger.Note($"Unexpected reply layout: {ex.Message}");
                return TransitionResult.Fail("The equipment's reply had an unexpected layout.");
            }
            catch (OperationCanceledException)
            {
                return TransitionResult.Fail("The link is closing.");
            }
        }
    }

    // ---- Connection and status polling -------------------------------------

    private void OnConnectionChanged(object? sender, ConnectionState state)
    {
        _logger.Note($"HSMS state: {state.ToString().ToUpperInvariant()}");
        LinkStatusChanged?.Invoke(this, LinkStatus);
        if (state == ConnectionState.Selected)
            _ = Task.Run(StartCommunicationAsync);
    }

    // What a GEM host does first after HSMS select: establish communications
    // (S1F13), learn the status variables (S1F11), then read them (S1F3).
    private async Task StartCommunicationAsync()
    {
        await RequestAsync(HostMessages.EstablishCommunications(), _ => TransitionResult.Ok());
        await RequestAsync(HostMessages.StatusVariableNamelistRequest(), reply =>
        {
            _status.SetNamelist(MessageReader.ReadNamelist(reply));
            return TransitionResult.Ok();
        });
        await PollOnceAsync();
    }

    private async Task PollStatusAsync()
    {
        using var timer = new PeriodicTimer(PollInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(_stop.Token))
            {
                if (_connection.State == ConnectionState.Selected && _status.HasNamelist)
                    await PollOnceAsync();
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }

    private Task PollOnceAsync() =>
        RequestAsync(HostMessages.SelectedStatusRequest(_status.PolledSvids()), reply =>
        {
            var change = _status.ApplySnapshot(MessageReader.ReadStatusSnapshot(reply));
            RaiseEvents(change);
            return TransitionResult.Ok();
        });

    // ---- Reports from the equipment ----------------------------------------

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
        using var message = request.PrimaryMessage;
        StatusChange change = StatusChange.None;
        SecsMessage? reply = null;

        try
        {
            switch ((message.S, message.F))
            {
                case (5, 1):
                    change = _status.ApplyAlarmReport(MessageReader.ReadAlarmReport(message));
                    reply = HostMessages.AlarmAcknowledge();
                    break;
                case (6, 11):
                    change = _status.ApplyEvent(MessageReader.ReadEventReport(message));
                    reply = HostMessages.EventAcknowledge();
                    break;
            }
        }
        catch (Exception ex) when (IsBadLayout(ex))
        {
            // Leave reply null: the library then answers S9F7 Illegal Data.
            _logger.Note($"Unexpected S{message.S}F{message.F} layout: {ex.Message}");
        }

        try
        {
            if (message.ReplyExpected)
                await request.TryReplyAsync(reply); // null reply = S9F7 (library behavior)
        }
        catch (Exception) when (_stop.IsCancellationRequested)
        {
            // Shutting down.
        }
        catch (SecsException)
        {
            // Secs4Net already logged it.
        }
        finally
        {
            reply?.Dispose();
        }

        RaiseEvents(change);
    }

    private void RaiseEvents(StatusChange change)
    {
        if (change.NewState is { } state)
            StateChanged?.Invoke(this, state);
        if (change.NewAlarm is { } alarm)
            AlarmRaised?.Invoke(this, alarm);
        if (change.CompletedLotId is { } completed)
            ProcessCompleted?.Invoke(this, completed);
        if (change.AbortedLotId is { } aborted)
            ProcessAborted?.Invoke(this, aborted);
    }

    // Exceptions MessageReader and HostStatusCache throw when a message
    // does not have the layout this project expects.
    private static bool IsBadLayout(Exception ex) =>
        ex is FormatException or NotSupportedException or IndexOutOfRangeException or ArgumentOutOfRangeException;
}
