using FabSim.Shared;
using Secs4Net;
using Secs4Net.Sml;

namespace FabSim.Link;

// Receives Secs4Net's log callbacks and turns them into MessageLog entries
// for the GUI. Host and equipment run in the same process, so every message
// would be seen twice; only the host side (recordTraffic = true) records
// messages and HSMS control traffic, the equipment side records only problems.
internal class SecsLogger : ISecsGemLogger
{
    private const string SentControlPrefix = "Sent Control Message: ";
    private const string ReceivedControlPrefix = "Receive Control message: ";

    private readonly MessageLog _log;
    private readonly string _equipmentName;
    private readonly bool _recordTraffic;

    public SecsLogger(MessageLog log, string equipmentName, bool recordTraffic)
    {
        _log = log;
        _equipmentName = equipmentName;
        _recordTraffic = recordTraffic;
    }

    // Called by Secs4Net for every data message the host sent (primary or reply).
    public void MessageOut(SecsMessage msg, int id)
    {
        if (_recordTraffic)
            AddDataMessage(msg, id, MessageDirection.HostToEquipment);
    }

    // Called by Secs4Net for every data message the host received.
    public void MessageIn(SecsMessage msg, int id)
    {
        if (_recordTraffic)
            AddDataMessage(msg, id, MessageDirection.EquipmentToHost);
    }

    // Secs4Net reports HSMS control messages (select, linktest, separate)
    // and timer starts as Info lines; control messages get their own kind.
    public void Info(string msg)
    {
        if (!_recordTraffic)
            return;

        if (msg.StartsWith(SentControlPrefix))
            AddLine(MessageLogKind.Control, MessageDirection.HostToEquipment, msg[SentControlPrefix.Length..]);
        else if (msg.StartsWith(ReceivedControlPrefix))
            AddLine(MessageLogKind.Control, MessageDirection.EquipmentToHost, msg[ReceivedControlPrefix.Length..]);
        else
            AddLine(MessageLogKind.Info, MessageDirection.None, msg);
    }

    // Timer stop/start noise (T8) is not useful in the GUI.
    public void Debug(string msg)
    {
    }

    public void Warning(string msg) =>
        AddLine(MessageLogKind.Error, MessageDirection.None, Side() + "WARNING: " + msg);

    public void Error(string msg, SecsMessage? message, Exception? ex) =>
        AddLine(MessageLogKind.Error, MessageDirection.None, Side() + msg + (ex is null ? "" : $" ({ex.Message})"));

    // Not a Secs4Net callback: lets the host record its own notes, such as
    // HSMS connection state changes, in the same log.
    public void Note(string text) => AddLine(MessageLogKind.Info, MessageDirection.None, text);

    private void AddDataMessage(SecsMessage msg, int id, MessageDirection direction)
    {
        _log.Add(new MessageLogEntry(
            DateTime.Now,
            _equipmentName,
            MessageLogKind.Data,
            direction,
            msg.S,
            msg.F,
            msg.ReplyExpected,
            id,
            SecsMessageNames.For(msg.S, msg.F),
            msg.ToSml()));
    }

    private void AddLine(MessageLogKind kind, MessageDirection direction, string text)
    {
        _log.Add(new MessageLogEntry(
            DateTime.Now, _equipmentName, kind, direction, 0, 0, false, 0, text, text));
    }

    private string Side() => _recordTraffic ? "[host] " : "[equipment] ";
}
