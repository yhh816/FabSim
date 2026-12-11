namespace FabSim.HostApp;

// The step shown in the furnace screen's STANDBY/READY/RUN/END/ABORT bar.
// It is worked out from the equipment state plus how the last lot ended.
// Ready is shown on screen but never used yet: it needs recipe download,
// which this project does not have.
public enum ProcessPhase
{
    None,
    Standby,
    Ready,
    Run,
    End,
    Abort
}
