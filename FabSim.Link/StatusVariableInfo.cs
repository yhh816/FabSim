namespace FabSim.Link;

// One entry of the S1F12 namelist reply: a status variable's id, name and
// unit, as the host learns them from the equipment.
public record StatusVariableInfo(uint Id, string Name, string Unit);
