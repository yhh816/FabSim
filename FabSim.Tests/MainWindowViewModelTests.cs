using FabSim.HostApp;
using FabSim.Shared;
using FabSim.Simulator;
using Xunit;

namespace FabSim.Tests;

// Tests the window-level view model: the first tool is selected at start,
// and the header counts follow the tools' states after a timer tick.
public class MainWindowViewModelTests : IDisposable
{
    private readonly ImmediateUiScheduler _scheduler = new();
    private readonly EtchChamber _etch = new(new EquipmentId("ETCH-01"), "Etch 1") { AlarmChancePerProcess = 0 };
    private readonly EdsTester _eds = new(new EquipmentId("EDS-01"), "EDS Test 1") { AlarmChancePerProcess = 0 };
    private readonly MainWindowViewModel _viewModel;

    public MainWindowViewModelTests()
    {
        var equipment = new List<EquipmentViewModel>
        {
            new(new InProcessEquipmentClient(_etch), _scheduler),
            new(new InProcessEquipmentClient(_eds), _scheduler)
        };
        var log = new MessageLogViewModel(new MessageLog(), equipment.Select(e => e.EquipmentName), _scheduler);
        _viewModel = new MainWindowViewModel(equipment, log, _scheduler);
    }

    public void Dispose()
    {
        _viewModel.Dispose();
        _etch.Dispose();
        _eds.Dispose();
    }

    [Fact]
    public void FirstEquipment_IsSelectedAtStart()
    {
        Assert.Equal("Etch 1", _viewModel.SelectedEquipment?.EquipmentName);
    }

    [Fact]
    public void Selecting_MovesTheIsSelectedFlag()
    {
        var etch = _viewModel.Equipment[0];
        var eds = _viewModel.Equipment[1];
        Assert.True(etch.IsSelected);
        Assert.False(eds.IsSelected);

        _viewModel.SelectedEquipment = eds;

        Assert.False(etch.IsSelected);
        Assert.True(eds.IsSelected);
    }

    // Only the selected tool's parameter panel is on screen, so only its
    // values are refreshed on a tick; selecting a tool catches it up at once.
    [Fact]
    public void Parameters_RefreshOnlyForTheSelectedTool()
    {
        var eds = _viewModel.Equipment[1];
        var before = eds.TemperatureRows.Concat(eds.GasRows).Select(r => r.Value).ToList();

        _eds.GoOnline();
        _eds.StartProcess("LOT-1", "R");
        Thread.Sleep(1200); // the simulator moves its values every 500 ms
        _scheduler.Tick();
        Assert.Equal(before, eds.TemperatureRows.Concat(eds.GasRows).Select(r => r.Value));

        _viewModel.SelectedEquipment = eds;
        Assert.NotEqual(before, eds.TemperatureRows.Concat(eds.GasRows).Select(r => r.Value));
    }

    [Fact]
    public void Counts_FollowEquipmentStates()
    {
        _etch.GoOnline();
        _eds.GoOnline();
        _eds.StartProcess("LOT-1", "R");

        _scheduler.Tick();

        Assert.Equal(0, _viewModel.OfflineCount);
        Assert.Equal(1, _viewModel.IdleCount);
        Assert.Equal(1, _viewModel.RunningCount);
        Assert.False(_viewModel.HasAnyAlarm);
    }

    [Fact]
    public void AlarmCount_SetsHasAnyAlarm()
    {
        _etch.GoOnline();
        _etch.RaiseAlarm(1401, "test");

        _scheduler.Tick();

        Assert.Equal(1, _viewModel.AlarmCount);
        Assert.True(_viewModel.HasAnyAlarm);
    }

    [Fact]
    public void InProcessLinks_CountAsUp()
    {
        Assert.True(_viewModel.AllLinksUp);
        Assert.Equal("2 / 2", _viewModel.LinkText);
    }
}
