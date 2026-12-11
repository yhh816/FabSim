namespace FabSim.Shared;

// A single equipment alarm: a numeric alarm id and a readable message.
// The number matters because SECS alarm reports (S5F1) identify alarms
// by a numeric ALID; the text is what the operator reads.
public record Alarm(int Id, string Text);
