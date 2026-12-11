using FabSim.HostApp;
using FabSim.Shared;
using Xunit;

namespace FabSim.Tests;

// Tests the short column texts one log row shows: message id with the
// W (wait for reply) flag, direction arrow, and system bytes in hex.
public class MessageLogRowViewModelTests
{
    [Fact]
    public void PrimaryMessage_ShowsWFlag_AndHostToEquipment()
    {
        var row = new MessageLogRowViewModel(TestEntries.Data("Etch 1", 2, 41, systemBytes: 42));

        Assert.Equal("S2F41 W", row.MessageText);
        Assert.Equal("H -> E", row.DirectionText);
        Assert.Equal("0x0000002A", row.SystemBytesText);
    }

    [Fact]
    public void Reply_HasNoWFlag_AndEquipmentToHost()
    {
        var row = new MessageLogRowViewModel(
            TestEntries.Data("Etch 1", 2, 42, MessageDirection.EquipmentToHost));

        Assert.Equal("S2F42", row.MessageText);
        Assert.Equal("E -> H", row.DirectionText);
        Assert.True(row.IsFromEquipment);
    }

    [Fact]
    public void ControlLine_ShowsHsms_AndNoSystemBytes()
    {
        var row = new MessageLogRowViewModel(TestEntries.Line("Etch 1", MessageLogKind.Control, "SelectRequest"));

        Assert.Equal("HSMS", row.MessageText);
        Assert.Equal(string.Empty, row.SystemBytesText);
        Assert.True(row.IsControl);
    }
}
