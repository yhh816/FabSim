using Secs4Net;

namespace FabSim.Link;

// One status variable (SV) the equipment can report: its id (SVID), the
// name and unit sent in S1F12, and a function that reads its current value
// as a SECS item for S1F4.
internal record StatusVariable(uint Id, string Name, string Unit, Func<Item> ReadValue);
