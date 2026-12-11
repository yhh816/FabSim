namespace FabSim.Shared;

// One live measurement inside the simulator, such as a zone temperature
// or a gas flow. Value moves around Setpoint while running; it is only
// changed by Equipment while holding its lock, and other code reads it
// through ParameterReading snapshots instead of touching it directly.
public class ProcessParameter(string name, string unit, ParameterGroup group, double setpoint)
{
    public string Name { get; } = name;
    public string Unit { get; } = unit;
    public ParameterGroup Group { get; } = group;
    public double Setpoint { get; } = setpoint;
    public double Value { get; set; } = setpoint;
}
