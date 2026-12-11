namespace FabSim.Shared;

// A rough category for a process parameter, used by the host screen to
// pick how many decimals to show. Temperatures, gas/pressure values and
// everything else (power, dose, counts, ...) are shown a bit differently.
public enum ParameterGroup
{
    Temperature,
    Gas,
    Process
}
