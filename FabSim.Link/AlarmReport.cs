namespace FabSim.Link;

// One S5F1 alarm report converted into plain values. IsSet is true when
// the alarm was raised and false when it was cleared.
public record AlarmReport(bool IsSet, int AlarmId, string Text);
