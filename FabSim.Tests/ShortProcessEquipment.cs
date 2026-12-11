using FabSim.Shared;
using FabSim.Simulator;

namespace FabSim.Tests;

// A tiny Equipment used only by tests. Its process takes a fraction of a
// second, so timer-driven behavior (auto-complete, parameter noise, random
// alarms) can be tested without waiting for a real tool's full duration.
public class ShortProcessEquipment(TimeSpan processDuration)
    : Equipment(new EquipmentId("TEST-01"), "Test Equipment", CreateParameters())
{
    public const double TemperatureSetpoint = 1000;
    public static readonly Alarm OnlyAlarm = new(4242, "Test random alarm");

    public override TimeSpan ProcessDuration { get; } = processDuration;

    public override IReadOnlyList<Alarm> PossibleAlarms { get; } = new[] { OnlyAlarm };

    private static List<ProcessParameter> CreateParameters() => new()
    {
        new ProcessParameter("TEMP", "degC", ParameterGroup.Temperature, TemperatureSetpoint)
    };
}
