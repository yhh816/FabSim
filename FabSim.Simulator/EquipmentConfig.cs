namespace FabSim.Simulator;

// One entry of equipment.json: which equipment type to create, its id and
// display name, the TCP port its SECS/GEM link listens on, and its chance
// of a random alarm per process. Keeping this in a file means adding or
// moving a tool needs no code change.
public record EquipmentConfig(string Type, string Id, string Name, int Port, double AlarmChance);
