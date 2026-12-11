using FabSim.Shared;

namespace FabSim.Link;

// The status values the host reads with one S1F3/S1F4 poll, already
// converted from SECS items into plain C# values. ParameterValues are in
// the same order as the parameter SVIDs the host asked for.
public record StatusSnapshot(
    EquipmentState State,
    string? LotId,
    TimeSpan Elapsed,
    TimeSpan Duration,
    Alarm? Alarm,
    IReadOnlyList<double> ParameterValues);
