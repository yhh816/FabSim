namespace FabSim.Shared;

// The four states our simplified equipment state machine can be in.
// This is this project's own simplified model for the simulator, not a
// literal mapping of any SEMI standard's equipment/communication states.
public enum EquipmentState
{
    Offline,
    Idle,
    Running,
    Alarm
}
