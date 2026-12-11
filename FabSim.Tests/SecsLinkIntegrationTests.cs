using FabSim.Link;
using FabSim.Shared;
using Xunit;

namespace FabSim.Tests;

// Runs a real equipment server and host client over localhost TCP (HSMS)
// and checks the whole round trip: commands go out as SECS messages, the
// equipment reacts, and its reports (S6F11, S5F1) update the host's view.
// The message log is checked too, because that is what the GUI shows.
public class SecsLinkIntegrationTests : IAsyncLifetime
{
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(8);

    private readonly ShortProcessEquipment _equipment = new(TimeSpan.FromSeconds(1)) { AlarmChancePerProcess = 0 };
    private readonly MessageLog _log = new();
    private EquipmentSecsServer _server = null!;
    private HostSecsClient _client = null!;

    public async Task InitializeAsync()
    {
        int port = TestPorts.FindFreePort();
        _server = new EquipmentSecsServer(_equipment, port, _log);
        _client = new HostSecsClient(_equipment.Name, port, _log);

        // Ready when HSMS is selected and the S1F11 namelist has arrived.
        await WaitUntil(() => _client.LinkStatus == "SELECTED" && _client.ReadParameters().Count > 0);
    }

    public async Task DisposeAsync()
    {
        await _client.DisposeAsync();
        await _server.DisposeAsync();
        _equipment.Dispose();
    }

    [Fact]
    public void Connect_RunsTheGemStartupSequence()
    {
        Assert.True(HasData(1, 13) && HasData(1, 14), "S1F13/S1F14 missing");
        Assert.True(HasData(1, 11) && HasData(1, 12), "S1F11/S1F12 missing");
        Assert.Contains(_log.Snapshot(), e => e.Kind == MessageLogKind.Control && e.Title.Contains("Select"));
    }

    [Fact]
    public void Connect_LearnsParameterNamesFromTheNamelist()
    {
        var reading = Assert.Single(_client.ReadParameters());

        Assert.Equal("TEMP", reading.Name);
        Assert.Equal(ParameterGroup.Temperature, reading.Group);
    }

    [Fact]
    public async Task AreYouThere_IsAnsweredWithModelName()
    {
        var result = await _client.AreYouThereAsync();

        Assert.True(result.Success, result.Error);
        var reply = Assert.Single(_log.Snapshot(), e => e.Stream == 1 && e.Function == 2);
        Assert.Contains(GemConstants.ModelName, reply.Body);
        Assert.Equal(MessageDirection.EquipmentToHost, reply.Direction);
    }

    [Fact]
    public async Task ReplyHasTheSameSystemBytesAsItsRequest()
    {
        await _client.AreYouThereAsync();

        var request = Assert.Single(_log.Snapshot(), e => e.Stream == 1 && e.Function == 1);
        var reply = Assert.Single(_log.Snapshot(), e => e.Stream == 1 && e.Function == 2);
        Assert.Equal(request.SystemBytes, reply.SystemBytes);
        Assert.True(request.ReplyExpected);
    }

    [Fact]
    public async Task GoOnline_MovesEquipmentToIdle_AndHostHearsItByEvent()
    {
        var result = await _client.GoOnlineAsync();

        Assert.True(result.Success, result.Error);
        await WaitUntil(() => _client.State == EquipmentState.Idle);
        Assert.True(HasData(6, 11), "S6F11 missing");
    }

    [Fact]
    public async Task GoOnline_Twice_FailsWithAlreadyOnline()
    {
        await _client.GoOnlineAsync();

        var second = await _client.GoOnlineAsync();

        Assert.False(second.Success);
        Assert.Contains("already online", second.Error);
    }

    [Fact]
    public async Task Start_WhileOffline_IsRejectedWithHcack2()
    {
        var result = await _client.StartAsync();

        Assert.False(result.Success);
        Assert.Contains("HCACK 2", result.Error);
        Assert.Equal(EquipmentState.Offline, _equipment.State);
    }

    [Fact]
    public async Task Start_SendsLotAndRecipe_AndProcessCompletes()
    {
        string? completedLot = null;
        _client.ProcessCompleted += (_, lot) => completedLot = lot;
        await _client.GoOnlineAsync();

        var result = await _client.StartAsync();

        Assert.True(result.Success, result.Error);
        var command = Assert.Single(_log.Snapshot(), e => e.Stream == 2 && e.Function == 41);
        Assert.Contains("LOT-0001", command.Body);
        Assert.Contains(HostSecsClient.Recipe, command.Body);
        await WaitUntil(() => completedLot is not null);
        Assert.Equal("LOT-0001", completedLot);
    }

    [Fact]
    public async Task Abort_IsReportedBackWithTheLotId()
    {
        string? abortedLot = null;
        _client.ProcessAborted += (_, lot) => abortedLot = lot;
        await _client.GoOnlineAsync();
        await _client.StartAsync();

        var result = await _client.AbortAsync();

        Assert.True(result.Success, result.Error);
        await WaitUntil(() => abortedLot is not null);
        Assert.Equal("LOT-0001", abortedLot);
    }

    [Fact]
    public async Task Alarm_IsReportedWithS5F1_AndClearedByCommand()
    {
        Alarm? raised = null;
        _client.AlarmRaised += (_, alarm) => raised = alarm;
        await _client.GoOnlineAsync();

        await _client.RaiseTestAlarmAsync();
        await WaitUntil(() => raised is not null && _client.State == EquipmentState.Alarm);
        var clear = await _client.ClearAlarmAsync();

        Assert.Equal(GemConstants.TestAlarmId, raised!.Id);
        Assert.True(clear.Success, clear.Error);
        await WaitUntil(() => _client.State == EquipmentState.Idle && _client.CurrentAlarm is null);
        Assert.Equal(2, _log.Snapshot().Count(e => e.Stream == 5 && e.Function == 1));
    }

    private bool HasData(int stream, int function) =>
        _log.Snapshot().Any(e => e.Kind == MessageLogKind.Data && e.Stream == stream && e.Function == function);

    private static async Task WaitUntil(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + WaitLimit;
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("Condition not met in time.");
            await Task.Delay(20);
        }
    }
}
