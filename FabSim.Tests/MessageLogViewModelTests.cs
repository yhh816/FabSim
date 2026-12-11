using FabSim.HostApp;
using FabSim.Shared;
using Xunit;

namespace FabSim.Tests;

// Tests the message log panel: newest-first order, the equipment, polling
// and HSMS-control filters, pause/resume, clear, and the SML body of the
// selected row. ImmediateUiScheduler makes each Add show up right away.
public class MessageLogViewModelTests : IDisposable
{
    private readonly MessageLog _log = new();
    private readonly MessageLogViewModel _viewModel;

    public MessageLogViewModelTests()
    {
        _viewModel = new MessageLogViewModel(_log, new[] { "Etch 1", "Photo 1" }, new ImmediateUiScheduler());
    }

    public void Dispose() => _viewModel.Dispose();

    [Fact]
    public void EquipmentFilters_StartWithAll()
    {
        Assert.Equal(new[] { MessageLogViewModel.AllEquipment, "Etch 1", "Photo 1" }, _viewModel.EquipmentFilters);
    }

    [Fact]
    public void NewEntries_AppearNewestFirst()
    {
        _log.Add(TestEntries.Data("Etch 1", 1, 1));
        _log.Add(TestEntries.Data("Etch 1", 1, 2));

        Assert.Equal("S1F2", _viewModel.Rows[0].MessageText);
        Assert.Equal("S1F1 W", _viewModel.Rows[1].MessageText);
    }

    [Fact]
    public void Polling_IsHiddenByDefault_AndShownWhenEnabled()
    {
        _log.Add(TestEntries.Data("Etch 1", 1, 3));
        _log.Add(TestEntries.Data("Etch 1", 1, 4));
        Assert.Empty(_viewModel.Rows);

        _viewModel.ShowPolling = true;

        Assert.Equal(2, _viewModel.Rows.Count);
    }

    [Fact]
    public void EquipmentFilter_ShowsOnlyThatTool()
    {
        _log.Add(TestEntries.Data("Etch 1", 1, 1));
        _log.Add(TestEntries.Data("Photo 1", 1, 1));

        _viewModel.SelectedEquipmentFilter = "Photo 1";

        Assert.Equal("Photo 1", Assert.Single(_viewModel.Rows).Equipment);
    }

    [Fact]
    public void HsmsControlFilter_HidesControlAndInfo_ButNotErrors()
    {
        _log.Add(TestEntries.Line("Etch 1", MessageLogKind.Control, "SelectRequest"));
        _log.Add(TestEntries.Line("Etch 1", MessageLogKind.Info, "HSMS state: SELECTED"));
        _log.Add(TestEntries.Line("Etch 1", MessageLogKind.Error, "T3 Timeout"));

        _viewModel.ShowHsmsControl = false;

        Assert.True(Assert.Single(_viewModel.Rows).IsError);
    }

    [Fact]
    public void Pause_StopsNewRows_AndResumeShowsThem()
    {
        _viewModel.IsPaused = true;
        _log.Add(TestEntries.Data("Etch 1", 1, 1));
        Assert.Empty(_viewModel.Rows);

        _viewModel.IsPaused = false;

        Assert.Single(_viewModel.Rows);
    }

    [Fact]
    public void Clear_EmptiesListAndLog()
    {
        _log.Add(TestEntries.Data("Etch 1", 1, 1));
        _viewModel.SelectedRow = _viewModel.Rows[0];

        _viewModel.ClearCommand.Execute(null);

        Assert.Empty(_viewModel.Rows);
        Assert.Empty(_log.Snapshot());
        Assert.Null(_viewModel.SelectedRow);
    }

    [Fact]
    public void SelectedBody_ShowsTheSmlOfTheSelectedRow()
    {
        _log.Add(TestEntries.Data("Etch 1", 1, 1));

        _viewModel.SelectedRow = _viewModel.Rows[0];

        Assert.Equal("'S1F1'\n.", _viewModel.SelectedBody);
    }

    [Fact]
    public void Rows_AreCappedAtMaxVisibleRows()
    {
        for (int i = 0; i < MessageLogViewModel.MaxVisibleRows + 5; i++)
            _log.Add(TestEntries.Data("Etch 1", 1, 1, systemBytes: i));

        Assert.Equal(MessageLogViewModel.MaxVisibleRows, _viewModel.Rows.Count);
        Assert.Equal($"0x{MessageLogViewModel.MaxVisibleRows + 4:X8}", _viewModel.Rows[0].SystemBytesText);
    }
}
