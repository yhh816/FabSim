using FabSim.Shared;

namespace FabSim.Simulator;

// A simulated deposition and ion implantation tool: deposits thin films
// and implants dopant ions to change how the silicon conducts. Values,
// including the implant dose shown in units of 1e15 ions/cm2, are
// illustrative for this learning project only.
public class DepositionTool : Equipment
{
    public DepositionTool(EquipmentId id, string name)
        : base(id, name, CreateParameters())
    {
    }

    public override TimeSpan ProcessDuration => TimeSpan.FromSeconds(10);

    public override IReadOnlyList<Alarm> PossibleAlarms { get; } = new[]
    {
        new Alarm(1501, "Heater fault"),
        new Alarm(1502, "Ion beam current low")
    };

    private static List<ProcessParameter> CreateParameters() => new()
    {
        new ProcessParameter("DepoRate", "nm/min", ParameterGroup.Process, 50),
        new ProcessParameter("ChamberTemp", "degC", ParameterGroup.Temperature, 400),
        new ProcessParameter("ImplantDose", "e15/cm2", ParameterGroup.Process, 2)
    };
}
