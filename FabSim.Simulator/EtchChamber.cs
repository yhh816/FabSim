using FabSim.Shared;

namespace FabSim.Simulator;

// A simulated plasma etch chamber: removes material where the photoresist
// left it exposed, using RF power to make a reactive gas plasma at low
// pressure. Values are illustrative for this learning project only.
public class EtchChamber : Equipment
{
    public EtchChamber(EquipmentId id, string name)
        : base(id, name, CreateParameters())
    {
    }

    public override TimeSpan ProcessDuration => TimeSpan.FromSeconds(7);

    public override IReadOnlyList<Alarm> PossibleAlarms { get; } = new[]
    {
        new Alarm(1401, "RF reflected power high"),
        new Alarm(1402, "Chamber pressure unstable")
    };

    private static List<ProcessParameter> CreateParameters() => new()
    {
        new ProcessParameter("ChamberPress", "mTorr", ParameterGroup.Gas, 20),
        new ProcessParameter("RfPower", "W", ParameterGroup.Process, 800),
        new ProcessParameter("EtchRate", "nm/min", ParameterGroup.Process, 120),
        new ProcessParameter("MFC-CF4", "sccm", ParameterGroup.Gas, 50)
    };
}
