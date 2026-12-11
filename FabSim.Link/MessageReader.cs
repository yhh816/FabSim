using FabSim.Shared;
using Secs4Net;

namespace FabSim.Link;

// Reads the fields out of received SECS-II messages, the mirror image of
// HostMessages and EquipmentMessages. Every method assumes the layout
// written in those builders and throws if a message does not match it.
internal static class MessageReader
{
    // S1F3: L[n] { U4 SVID }.
    public static List<uint> ReadStatusVariableIds(SecsMessage message) =>
        RootList(message).Select(item => item.FirstValue<uint>()).ToList();

    // S2F41: L[2] { A RCMD, L[n] { L[2] { A CPNAME, A CPVAL } } }.
    public static (string Command, Dictionary<string, string> Parameters) ReadHostCommand(SecsMessage message)
    {
        var root = RootList(message);
        var parameters = new Dictionary<string, string>();
        foreach (var pair in root[1].Items)
            parameters[pair[0].GetString()] = pair[1].GetString();
        return (root[0].GetString(), parameters);
    }

    // S1F18: B ONLACK.
    public static byte ReadOnlineAck(SecsMessage message) =>
        message.SecsItem!.FirstValue<byte>();

    // S2F42: L[2] { B HCACK, L[n] }.
    public static byte ReadHostCommandAck(SecsMessage message) =>
        RootList(message)[0].FirstValue<byte>();

    // S1F12: L[n] { L[3] { U4 SVID, A SVNAME, A UNITS } }.
    public static List<StatusVariableInfo> ReadNamelist(SecsMessage message) =>
        RootList(message)
            .Select(entry => new StatusVariableInfo(entry[0].FirstValue<uint>(), entry[1].GetString(), entry[2].GetString()))
            .ToList();

    // S1F4 for the SVIDs in HostStatusCache.FixedSvids followed by the
    // parameter SVIDs: L[n] { A STATE, A LOTID, A RECIPE, U4 ELAPSED_MS,
    // U4 DURATION_MS, U4 ALID, A ALTX, F8 parameter... }.
    public static StatusSnapshot ReadStatusSnapshot(SecsMessage message)
    {
        var values = RootList(message);
        int alarmId = (int)values[5].FirstValueOrDefault<uint>();
        var parameters = values
            .Skip(HostStatusCache.FixedSvids.Count)
            .Select(item => item.FirstValueOrDefault<double>())
            .ToList();

        return new StatusSnapshot(
            ParseState(values[0].GetString()),
            NullIfEmpty(values[1].GetString()),
            TimeSpan.FromMilliseconds(values[3].FirstValueOrDefault<uint>()),
            TimeSpan.FromMilliseconds(values[4].FirstValueOrDefault<uint>()),
            alarmId == 0 ? null : new Alarm(alarmId, values[6].GetString()),
            parameters);
    }

    // S5F1: L[3] { B ALCD, U4 ALID, A ALTX }.
    public static AlarmReport ReadAlarmReport(SecsMessage message)
    {
        var root = RootList(message);
        bool isSet = (root[0].FirstValue<byte>() & GemConstants.AlarmSetBit) != 0;
        return new AlarmReport(isSet, (int)root[1].FirstValue<uint>(), root[2].GetString());
    }

    // S6F11: L[3] { U4 DATAID, U4 CEID, L[1] { L[2] { U4 RPTID, L[n] { V } } } }.
    // The meaning of the values depends on the CEID (see GemConstants).
    public static CollectionEvent ReadEventReport(SecsMessage message)
    {
        var root = RootList(message);
        uint eventId = root[1].FirstValue<uint>();
        var reports = root[2].Items;
        var values = reports.Length > 0 ? reports[0][1].Items : Array.Empty<Item>();

        return eventId switch
        {
            GemConstants.EventStateChanged =>
                new CollectionEvent(eventId, State: ParseState(values[0].GetString())),
            GemConstants.EventProcessStarted =>
                new CollectionEvent(eventId,
                    LotId: values[0].GetString(),
                    Recipe: values[1].GetString(),
                    Duration: TimeSpan.FromMilliseconds(values[2].FirstValue<uint>())),
            GemConstants.EventProcessCompleted or GemConstants.EventProcessAborted =>
                new CollectionEvent(eventId, LotId: values[0].GetString()),
            _ => new CollectionEvent(eventId)
        };
    }

    // The state travels as its enum name, e.g. "Running" (PROJECT choice).
    private static EquipmentState ParseState(string text) =>
        Enum.TryParse<EquipmentState>(text, out var state)
            ? state
            : throw new FormatException($"Unknown equipment state '{text}'.");

    private static string? NullIfEmpty(string text) => text.Length == 0 ? null : text;

    private static Item[] RootList(SecsMessage message) =>
        message.SecsItem?.Items ?? throw new FormatException($"S{message.S}F{message.F} has no data item.");
}
