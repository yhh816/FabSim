using FabSim.Shared;

namespace FabSim.Simulator;

// A simulated photolithography scanner: exposes the circuit pattern from
// a reticle onto photoresist on the wafer. Dose, focus and overlay are
// the values an engineer watches. Values are illustrative only.
public class PhotolithographyScanner : Equipment
{
    public PhotolithographyScanner(EquipmentId id, string name)
        : base(id, name, CreateParameters())
    {
    }

    public override TimeSpan ProcessDuration => TimeSpan.FromSeconds(6);

    public override IReadOnlyList<Alarm> PossibleAlarms { get; } = new[]
    {
        new Alarm(1301, "Overlay error exceeds limit"),
        new Alarm(1302, "Reticle not found")
    };

    private static List<ProcessParameter> CreateParameters() => new()
    {
        new ProcessParameter("ExposureDose", "mJ/cm2", ParameterGroup.Process, 25),
        new ProcessParameter("FocusOffset", "nm", ParameterGroup.Process, 15),
        new ProcessParameter("OverlayError", "nm", ParameterGroup.Process, 3),
        new ProcessParameter("StageTemp", "degC", ParameterGroup.Temperature, 23)
    };
}
