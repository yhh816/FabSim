namespace FabSim.Shared;

// What kind of line a message log entry is. Data lines are SECS-II
// messages (SxFy); Control lines are HSMS link messages such as Select and
// Linktest; Info and Error are connection and timer notes from the library.
public enum MessageLogKind
{
    Data,
    Control,
    Info,
    Error
}
