using System.Text.Json;

namespace FabSim.Simulator;

// Reads equipment.json into a list of EquipmentConfig entries using the
// built-in System.Text.Json, so no extra package is needed. Property names
// in the file are matched without caring about upper/lower case.
public static class EquipmentConfigLoader
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static IReadOnlyList<EquipmentConfig> LoadFile(string path) => Parse(File.ReadAllText(path));

    public static IReadOnlyList<EquipmentConfig> Parse(string json) =>
        JsonSerializer.Deserialize<List<EquipmentConfig>>(json, Options)
        ?? throw new InvalidDataException("Equipment config is empty.");
}
