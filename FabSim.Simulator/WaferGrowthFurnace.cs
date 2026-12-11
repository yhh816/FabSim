using FabSim.Shared;

namespace FabSim.Simulator;

// A simulated crystal puller that grows a silicon ingot for wafer
// manufacturing: a seed is slowly pulled and rotated out of molten silicon.
// Values are illustrative for this learning project, not a real recipe.
public class WaferGrowthFurnace : Equipment
{
    public WaferGrowthFurnace(EquipmentId id, string name)
        : base(id, name, CreateParameters())
    {
    }

    public override TimeSpan ProcessDuration => TimeSpan.FromSeconds(12);

    public override IReadOnlyList<Alarm> PossibleAlarms { get; } = new[]
    {
        new Alarm(1101, "Melt temperature out of range"),
        new Alarm(1102, "Pull speed deviation")
    };

    private static List<ProcessParameter> CreateParameters() => new()
    {
        new ProcessParameter("CrystalTemp", "degC", ParameterGroup.Temperature, 1420),
        new ProcessParameter("PullSpeed", "mm/min", ParameterGroup.Process, 1.0),
        new ProcessParameter("Rotation", "rpm", ParameterGroup.Process, 12),
        new ProcessParameter("ArgonFlow", "sLm", ParameterGroup.Gas, 50)
    };
}
