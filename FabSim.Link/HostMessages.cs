using Secs4Net;
using static Secs4Net.Item;

namespace FabSim.Link;

// Builds every SECS-II message the HOST sends to the equipment. Keeping the
// message layouts in one place makes them easy to compare with the
// equipment-side builders. Internal, so no other project sees Secs4Net types.
internal static class HostMessages
{
    // S1F1 W: header only, no data item.
    public static SecsMessage AreYouThere() =>
        new(1, 1) { Name = SecsMessageNames.For(1, 1) };

    // S1F13 W: L[0]. A host sends an empty list (equipment sends MDLN/SOFTREV).
    public static SecsMessage EstablishCommunications() =>
        new(1, 13) { Name = SecsMessageNames.For(1, 13), SecsItem = L() };

    // S1F17 W: header only.
    public static SecsMessage RequestOnline() =>
        new(1, 17) { Name = SecsMessageNames.For(1, 17) };

    // S1F11 W: L[0] means "send me every status variable".
    public static SecsMessage StatusVariableNamelistRequest() =>
        new(1, 11) { Name = SecsMessageNames.For(1, 11), SecsItem = L() };

    // S1F3 W: L[n] of U4 SVIDs, values come back in the same order in S1F4.
    public static SecsMessage SelectedStatusRequest(IEnumerable<uint> svids) =>
        new(1, 3)
        {
            Name = SecsMessageNames.For(1, 3),
            SecsItem = L(svids.Select(svid => U4(svid)))
        };

    // S2F41 W: L[2] { A RCMD, L[n] { L[2] { A CPNAME, A CPVAL } } }.
    public static SecsMessage HostCommand(string command, params (string Name, string Value)[] parameters) =>
        new(2, 41)
        {
            Name = SecsMessageNames.For(2, 41),
            SecsItem = L(
                A(command),
                L(parameters.Select(p => L(A(p.Name), A(p.Value)))))
        };

    // S5F2: B ACKC5.
    public static SecsMessage AlarmAcknowledge() =>
        new(5, 2, replyExpected: false)
        {
            Name = SecsMessageNames.For(5, 2),
            SecsItem = B(GemConstants.AlarmAckAccepted)
        };

    // S6F12: B ACKC6.
    public static SecsMessage EventAcknowledge() =>
        new(6, 12, replyExpected: false)
        {
            Name = SecsMessageNames.For(6, 12),
            SecsItem = B(GemConstants.EventAckAccepted)
        };
}
