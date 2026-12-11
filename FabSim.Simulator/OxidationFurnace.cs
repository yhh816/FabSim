using FabSim.Shared;

namespace FabSim.Simulator;

// A simulated vertical oxidation furnace: grows an oxide layer on a boat
// of wafers using heat and reactive gases. It has six heater zones from
// TOP to BTM plus pressure and gas flows, like a real furnace screen.
// All setpoints are illustrative values for this learning project, not
// a real recipe.
public class OxidationFurnace : Equipment
{
    public OxidationFurnace(EquipmentId id, string name)
        : base(id, name, CreateParameters())
    {
    }

    // Real oxidation runs for many minutes; shortened to seconds here
    // so the simulator is usable without waiting.
    public override TimeSpan ProcessDuration => TimeSpan.FromSeconds(8);

    public override IReadOnlyList<Alarm> PossibleAlarms { get; } = new[]
    {
        new Alarm(1201, "Heater zone temperature deviation"),
        new Alarm(1202, "O2 flow below limit")
    };

    private static List<ProcessParameter> CreateParameters() => new()
    {
        new ProcessParameter("TOP", "degC", ParameterGroup.Temperature, 1000),
        new ProcessParameter("CTR-4", "degC", ParameterGroup.Temperature, 1000),
        new ProcessParameter("CTR-3", "degC", ParameterGroup.Temperature, 1000),
        new ProcessParameter("CTR-2", "degC", ParameterGroup.Temperature, 1000),
        new ProcessParameter("CTR-1", "degC", ParameterGroup.Temperature, 1000),
        new ProcessParameter("BTM", "degC", ParameterGroup.Temperature, 1000),
        new ProcessParameter("Press.", "Torr", ParameterGroup.Gas, 760),
        new ProcessParameter("MFC-O2", "sLm", ParameterGroup.Gas, 10),
        new ProcessParameter("MFC-N2", "sLm", ParameterGroup.Gas, 5),
        new ProcessParameter("MFC-H2", "sLm", ParameterGroup.Gas, 6),
        new ProcessParameter("MFC-HCl", "sccm", ParameterGroup.Gas, 50)
    };
}
