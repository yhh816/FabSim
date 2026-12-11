using FabSim.Shared;

namespace FabSim.Simulator;

// A simulated EDS (electrical die sorting) tester: probes every die on the
// wafer and sorts good from bad, which gives the yield. The counts here
// just wobble around fixed numbers; they are illustrative values only.
public class EdsTester : Equipment
{
    public EdsTester(EquipmentId id, string name)
        : base(id, name, CreateParameters())
    {
    }

    public override TimeSpan ProcessDuration => TimeSpan.FromSeconds(5);

    public override IReadOnlyList<Alarm> PossibleAlarms { get; } = new[]
    {
        new Alarm(1701, "Probe card contact failure"),
        new Alarm(1702, "Yield below limit")
    };

    private static List<ProcessParameter> CreateParameters() => new()
    {
        new ProcessParameter("TestedCount", "pcs", ParameterGroup.Process, 250),
        new ProcessParameter("PassCount", "pcs", ParameterGroup.Process, 238),
        new ProcessParameter("Yield", "%", ParameterGroup.Process, 95.2),
        new ProcessParameter("ProbeTemp", "degC", ParameterGroup.Temperature, 25)
    };
}
