using FabSim.Shared;

namespace FabSim.Simulator;

// A simulated packaging line: picks tested dies, bonds them to a package
// and seals them into finished chips. Throughput is in units per hour.
// Values are illustrative for this learning project only.
public class PackagingLine : Equipment
{
    public PackagingLine(EquipmentId id, string name)
        : base(id, name, CreateParameters())
    {
    }

    public override TimeSpan ProcessDuration => TimeSpan.FromSeconds(6);

    public override IReadOnlyList<Alarm> PossibleAlarms { get; } = new[]
    {
        new Alarm(1801, "Die pick failure"),
        new Alarm(1802, "Bond temperature low")
    };

    private static List<ProcessParameter> CreateParameters() => new()
    {
        new ProcessParameter("PlacedCount", "pcs", ParameterGroup.Process, 1200),
        new ProcessParameter("BondTemp", "degC", ParameterGroup.Temperature, 260),
        new ProcessParameter("Throughput", "UPH", ParameterGroup.Process, 3600)
    };
}
