using Secs4Net;
using static Secs4Net.Item;

namespace FabSim.Link;

// Builds every SECS-II message the EQUIPMENT sends to the host: replies to
// host requests and the equipment's own reports (alarms and events).
// Layouts follow SEMI E5 as commonly described; see GemConstants for the
// codes that still need checking against the standard.
internal static class EquipmentMessages
{
    // S1F2: L[2] { A MDLN, A SOFTREV }.
    public static SecsMessage OnlineData() =>
        new(1, 2, replyExpected: false)
        {
            Name = SecsMessageNames.For(1, 2),
            SecsItem = L(A(GemConstants.ModelName), A(GemConstants.SoftwareRevision))
        };

    // S1F14: L[2] { B COMMACK, L[2] { A MDLN, A SOFTREV } }.
    public static SecsMessage EstablishCommunicationsAcknowledge() =>
        new(1, 14, replyExpected: false)
        {
            Name = SecsMessageNames.For(1, 14),
            SecsItem = L(
                B(GemConstants.CommAckAccepted),
                L(A(GemConstants.ModelName), A(GemConstants.SoftwareRevision)))
        };

    // S1F18: B ONLACK.
    public static SecsMessage OnlineAcknowledge(byte onlineAck) =>
        new(1, 18, replyExpected: false)
        {
            Name = SecsMessageNames.For(1, 18),
            SecsItem = B(onlineAck)
        };

    // S1F12: L[n] { L[3] { U4 SVID, A SVNAME, A UNITS } }.
    public static SecsMessage StatusVariableNamelistReply(IEnumerable<StatusVariable> variables) =>
        new(1, 12, replyExpected: false)
        {
            Name = SecsMessageNames.For(1, 12),
            SecsItem = L(variables.Select(v => L(U4(v.Id), A(v.Name), A(v.Unit))))
        };

    // S1F4: L[n] { SV }, one value per SVID asked for, in the same order.
    public static SecsMessage SelectedStatusData(IEnumerable<Item> values) =>
        new(1, 4, replyExpected: false)
        {
            Name = SecsMessageNames.For(1, 4),
            SecsItem = L(values)
        };

    // S2F42: L[2] { B HCACK, L[0] }. The empty list would name the bad
    // parameters; this project leaves it empty.
    public static SecsMessage HostCommandAcknowledge(byte hostCommandAck) =>
        new(2, 42, replyExpected: false)
        {
            Name = SecsMessageNames.For(2, 42),
            SecsItem = L(B(hostCommandAck), L())
        };

    // S5F1 W: L[3] { B ALCD, U4 ALID, A ALTX }.
    public static SecsMessage AlarmReport(bool isSet, int alarmId, string alarmText) =>
        new(5, 1)
        {
            Name = SecsMessageNames.For(5, 1),
            SecsItem = L(
                B(isSet ? GemConstants.AlarmSetBit : (byte)0),
                U4((uint)alarmId),
                A(alarmText))
        };

    // S6F11 W: L[3] { U4 DATAID, U4 CEID, L[1] { L[2] { U4 RPTID, L[n] { V } } } }.
    // Each event here carries exactly one report, RPTID = CEID + 1000.
    public static SecsMessage EventReport(uint dataId, uint eventId, params Item[] values) =>
        new(6, 11)
        {
            Name = SecsMessageNames.For(6, 11),
            SecsItem = L(
                U4(dataId),
                U4(eventId),
                L(L(U4(eventId + GemConstants.ReportIdOffset), L(values))))
        };
}
