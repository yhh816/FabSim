using FabSim.Shared;

namespace FabSim.Simulator;

// A simulated metallization (sputter) tool: lays down the metal film that
// later becomes the wiring between transistors. Values are illustrative
// for this learning project only.
public class MetalizationTool : Equipment
{
    public MetalizationTool(EquipmentId id, string name)
        : base(id, name, CreateParameters())
    {
    }

    public override TimeSpan ProcessDuration => TimeSpan.FromSeconds(9);

    public override IReadOnlyList<Alarm> PossibleAlarms { get; } = new[]
    {
        new Alarm(1601, "Sputter target life low"),
        new Alarm(1602, "Film thickness out of spec")
    };

    private static List<ProcessParameter> CreateParameters() => new()
    {
        new ProcessParameter("SputterPower", "kW", ParameterGroup.Process, 10),
        new ProcessParameter("FilmThickness", "nm", ParameterGroup.Process, 500),
        new ProcessParameter("MFC-Ar", "sccm", ParameterGroup.Gas, 40)
    };
}
