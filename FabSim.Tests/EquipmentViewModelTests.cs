using FabSim.HostApp;
using FabSim.Shared;
using FabSim.Simulator;
using Xunit;

namespace FabSim.Tests;

// Tests one tool's view model without opening a window: which
// buttons are enabled in each state, the STANDBY/RUN/END/ABORT phase, the
// message bar, and the parameter panels. Uses ImmediateUiScheduler so
// every event is handled before the next line of the test runs.
public class EquipmentViewModelTests : IDisposable
{
    private readonly OxidationFurnace _furnace = new(new EquipmentId("OXI-01"), "Oxidation Furnace 1");
    private readonly InProcessEquipmentClient _client;
    private readonly ImmediateUiScheduler _scheduler = new();
    private readonly EquipmentViewModel _viewModel;

    public EquipmentViewModelTests()
    {
        _client = new InProcessEquipmentClient(_furnace);
        _viewModel = new EquipmentViewModel(_client, _scheduler);
    }

    public void Dispose()
    {
        _viewModel.Dispose();
        _furnace.Dispose();
    }

    [Fact]
    public void Offline_OnlyGoOnlineIsEnabled()
    {
        Assert.True(_viewModel.GoOnlineCommand.CanExecute(null));
        Assert.False(_viewModel.StartCommand.CanExecute(null));
        Assert.False(_viewModel.AbortCommand.CanExecute(null));
        Assert.False(_viewModel.RaiseTestAlarmCommand.CanExecute(null));
        Assert.False(_viewModel.ClearAlarmCommand.CanExecute(null));
        Assert.Equal("OFF-LINE", _viewModel.ControlStateText);
    }

    [Fact]
    public void Idle_StartAndRaiseAlarmAreEnabled()
    {
        _viewModel.GoOnlineCommand.Execute(null);

        Assert.False(_viewModel.GoOnlineCommand.CanExecute(null));
        Assert.True(_viewModel.StartCommand.CanExecute(null));
        Assert.True(_viewModel.RaiseTestAlarmCommand.CanExecute(null));
        Assert.Equal("ON-LINE", _viewModel.ControlStateText);
        Assert.Equal(ProcessPhase.Standby, _viewModel.Phase);
    }

    [Fact]
    public void Running_AbortIsEnabled_AndPhaseIsRun()
    {
        _viewModel.GoOnlineCommand.Execute(null);

        _viewModel.StartCommand.Execute(null);

        Assert.True(_viewModel.AbortCommand.CanExecute(null));
        Assert.False(_viewModel.StartCommand.CanExecute(null));
        Assert.True(_viewModel.IsRun);
        Assert.Equal("LOT-1", _viewModel.LotText);
    }

    [Fact]
    public void AfterComplete_PhaseIsEnd()
    {
        _viewModel.GoOnlineCommand.Execute(null);
        _viewModel.StartCommand.Execute(null);

        _furnace.Complete();

        Assert.Equal(ProcessPhase.End, _viewModel.Phase);
        Assert.Equal(string.Empty, _viewModel.LotText);
    }

    [Fact]
    public void AfterAbort_PhaseIsAbort()
    {
        _viewModel.GoOnlineCommand.Execute(null);
        _viewModel.StartCommand.Execute(null);

        _viewModel.AbortCommand.Execute(null);

        Assert.Equal(ProcessPhase.Abort, _viewModel.Phase);
    }

    [Fact]
    public void Alarm_ShowsCodeInMessageBar_AndOnlyClearIsEnabled()
    {
        _viewModel.GoOnlineCommand.Execute(null);

        _viewModel.RaiseTestAlarmCommand.Execute(null);

        Assert.True(_viewModel.HasAlarm);
        Assert.Equal(InProcessEquipmentClient.TestAlarmId.ToString(), _viewModel.MessageCode);
        Assert.True(_viewModel.ClearAlarmCommand.CanExecute(null));
        Assert.False(_viewModel.StartCommand.CanExecute(null));
    }

    [Fact]
    public void ClearAlarm_EmptiesMessageBar()
    {
        _viewModel.GoOnlineCommand.Execute(null);
        _viewModel.RaiseTestAlarmCommand.Execute(null);

        _viewModel.ClearAlarmCommand.Execute(null);

        Assert.False(_viewModel.HasAlarm);
        Assert.Equal(string.Empty, _viewModel.MessageCode);
    }

    [Fact]
    public void FailedCommand_ShowsErrorInMessageBar()
    {
        // Execute ignores CanExecute, which lets the test force an invalid action.
        _viewModel.StartCommand.Execute(null);

        Assert.Equal("ERR", _viewModel.MessageCode);
        Assert.Contains("Idle", _viewModel.MessageText);
    }

    [Fact]
    public void Parameters_AreSplitIntoTemperatureAndGasPanels()
    {
        Assert.Equal(6, _viewModel.TemperatureRows.Count);
        Assert.Equal(5, _viewModel.GasRows.Count);
        Assert.Equal("TOP", _viewModel.TemperatureRows[0].Name);
    }

    [Fact]
    public void StateFlags_FollowTheState()
    {
        Assert.True(_viewModel.IsOffline);

        _viewModel.GoOnlineCommand.Execute(null);
        _viewModel.StartCommand.Execute(null);

        Assert.False(_viewModel.IsOffline);
        Assert.True(_viewModel.IsRunning);
    }

    [Fact]
    public void LinkStatus_ComesFromTheClient()
    {
        Assert.Equal("IN-PROCESS", _viewModel.LinkStatus);
        Assert.True(_viewModel.IsLinkUp);
    }

    [Fact]
    public void AreYouThere_Succeeds_AndLeavesMessageBarEmpty()
    {
        _viewModel.AreYouThereCommand.Execute(null);

        Assert.Equal(string.Empty, _viewModel.MessageCode);
    }

    [Fact]
    public void Tick_WhileRunning_ShowsStartTime()
    {
        _viewModel.GoOnlineCommand.Execute(null);
        _viewModel.StartCommand.Execute(null);

        _scheduler.Tick();

        Assert.NotEqual("--", _viewModel.StartTimeText);
        Assert.NotEqual("--", _viewModel.EstEndTimeText);
    }
}
