using FabSim.Shared;

namespace FabSim.Link;

// What changed after the host applied a poll result or a report. Each
// non-null field is one event the host client must raise for the GUI.
public record StatusChange(
    EquipmentState? NewState = null,
    Alarm? NewAlarm = null,
    string? CompletedLotId = null,
    string? AbortedLotId = null)
{
    public static readonly StatusChange None = new();
}
