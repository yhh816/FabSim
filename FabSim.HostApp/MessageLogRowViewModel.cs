using FabSim.Shared;

namespace FabSim.HostApp;

// One row of the SECS message log list: the log entry plus the short texts
// the list's columns show. Rows never change after they are created, so
// this class needs no change notification.
public class MessageLogRowViewModel
{
    public MessageLogRowViewModel(MessageLogEntry entry)
    {
        Entry = entry;
        TimeText = entry.Time.ToString("HH:mm:ss.fff");
        DirectionText = DirectionTextFor(entry.Direction);
        MessageText = MessageTextFor(entry);
        SystemBytesText = entry.SystemBytes == 0 ? string.Empty : $"0x{entry.SystemBytes:X8}";
    }

    public MessageLogEntry Entry { get; }
    public string TimeText { get; }
    public string Equipment => Entry.Equipment;
    public string DirectionText { get; }
    public string MessageText { get; }
    public string Title => Entry.Title;
    public string SystemBytesText { get; }
    public string Body => Entry.Body;

    public bool IsData => Entry.Kind == MessageLogKind.Data;
    public bool IsControl => Entry.Kind == MessageLogKind.Control;
    public bool IsError => Entry.Kind == MessageLogKind.Error;
    public bool IsFromEquipment => Entry.Direction == MessageDirection.EquipmentToHost;

    private static string DirectionTextFor(MessageDirection direction) => direction switch
    {
        MessageDirection.HostToEquipment => "H -> E",
        MessageDirection.EquipmentToHost => "E -> H",
        _ => string.Empty
    };

    // "S1F1 W" for data messages ("W" = the sender waits for a reply),
    // "HSMS" for control messages, the kind name for everything else.
    private static string MessageTextFor(MessageLogEntry entry) => entry.Kind switch
    {
        MessageLogKind.Data => $"S{entry.Stream}F{entry.Function}{(entry.ReplyExpected ? " W" : "")}",
        MessageLogKind.Control => "HSMS",
        MessageLogKind.Error => "ERROR",
        _ => "INFO"
    };
}
