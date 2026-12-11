using FabSim.Shared;
using Xunit;

namespace FabSim.Tests;

// Verifies EquipmentId's basic behavior. This is the smallest possible
// example test, meant as the template to copy when testing the real
// protocol/state-machine logic that goes into Link later.
public class EquipmentIdTests
{
    [Fact]
    public void ToString_ReturnsName()
    {
        var id = new EquipmentId("SIM-001");

        Assert.Equal("SIM-001", id.ToString());
    }
}
