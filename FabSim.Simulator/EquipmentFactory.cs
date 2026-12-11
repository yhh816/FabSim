using FabSim.Shared;

namespace FabSim.Simulator;

// Turns one EquipmentConfig entry into the matching Equipment subclass.
// It is the only place that maps the type names used in equipment.json
// to classes, so a typo in the file fails here with a clear message.
public static class EquipmentFactory
{
    public static Equipment Create(EquipmentConfig config)
    {
        var equipment = CreateByType(config.Type, new EquipmentId(config.Id), config.Name);
        equipment.AlarmChancePerProcess = config.AlarmChance;
        return equipment;
    }

    private static Equipment CreateByType(string type, EquipmentId id, string name) => type switch
    {
        nameof(WaferGrowthFurnace) => new WaferGrowthFurnace(id, name),
        nameof(OxidationFurnace) => new OxidationFurnace(id, name),
        nameof(PhotolithographyScanner) => new PhotolithographyScanner(id, name),
        nameof(EtchChamber) => new EtchChamber(id, name),
        nameof(DepositionTool) => new DepositionTool(id, name),
        nameof(MetalizationTool) => new MetalizationTool(id, name),
        nameof(EdsTester) => new EdsTester(id, name),
        nameof(PackagingLine) => new PackagingLine(id, name),
        _ => throw new ArgumentException($"Unknown equipment type '{type}' in equipment config.", nameof(type))
    };
}
