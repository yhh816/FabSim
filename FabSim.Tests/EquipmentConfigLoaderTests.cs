using FabSim.Simulator;
using Xunit;

namespace FabSim.Tests;

// Tests that equipment.json style text turns into config entries, with
// property names matched regardless of upper/lower case.
public class EquipmentConfigLoaderTests
{
    [Fact]
    public void Parse_ReadsAllFields()
    {
        const string json = """
            [
              { "type": "EtchChamber", "id": "ETCH-01", "name": "Etch 1", "port": 5004, "alarmChance": 0.02 }
            ]
            """;

        var config = Assert.Single(EquipmentConfigLoader.Parse(json));

        Assert.Equal(new EquipmentConfig("EtchChamber", "ETCH-01", "Etch 1", 5004, 0.02), config);
    }
}
