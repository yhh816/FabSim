namespace FabSim.Shared;

// Identifies one piece of equipment by a short human-readable name.
// This exists so Simulator, Link, and HostApp can all refer to "which
// equipment" without any of them depending on the SECS/GEM library.
public record EquipmentId(string Name)
{
    public override string ToString() => Name;
}
