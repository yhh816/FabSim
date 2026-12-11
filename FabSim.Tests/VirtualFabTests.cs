using FabSim.Link;
using FabSim.Shared;
using FabSim.Simulator;
using Xunit;

namespace FabSim.Tests;

// Tests that VirtualFab builds one connected SECS client per config entry
// and that every client reaches the HSMS SELECTED state on its own port.
public class VirtualFabTests
{
    [Fact]
    public async Task EveryConfiguredTool_GetsAConnectedClient()
    {
        var configs = new[]
        {
            new EquipmentConfig("EtchChamber", "ETCH-01", "Etch 1", TestPorts.FindFreePort(), 0),
            new EquipmentConfig("EdsTester", "EDS-01", "EDS Test 1", TestPorts.FindFreePort(), 0)
        };
        var log = new MessageLog();

        await using var fab = new VirtualFab(configs, log);
        var deadline = DateTime.UtcNow.AddSeconds(8);
        while (fab.Clients.Any(c => c.LinkStatus != "SELECTED") && DateTime.UtcNow < deadline)
            await Task.Delay(20);

        Assert.Equal(new[] { "Etch 1", "EDS Test 1" }, fab.Clients.Select(c => c.Name));
        Assert.All(fab.Clients, client => Assert.Equal("SELECTED", client.LinkStatus));
    }
}
