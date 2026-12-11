namespace FabSim.Shared;

// Which way a logged SECS message travelled. The log shows this as
// "H->E" (host to equipment) or "E->H" (equipment to host); None is for
// log lines that are not a message, such as connection state changes.
public enum MessageDirection
{
    None,
    HostToEquipment,
    EquipmentToHost
}
