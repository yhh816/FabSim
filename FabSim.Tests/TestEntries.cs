using FabSim.Shared;

namespace FabSim.Tests;

// Small factory for MessageLogEntry objects in tests, so each test only
// states the fields it cares about.
public static class TestEntries
{
    public static MessageLogEntry Data(string equipment, int stream, int function,
        MessageDirection direction = MessageDirection.HostToEquipment, int systemBytes = 1) =>
        new(DateTime.Now, equipment, MessageLogKind.Data, direction, stream, function,
            ReplyExpected: function % 2 == 1, systemBytes, $"S{stream}F{function}", $"'S{stream}F{function}'\n.");

    public static MessageLogEntry Line(string equipment, MessageLogKind kind, string text) =>
        new(DateTime.Now, equipment, kind, MessageDirection.None, 0, 0, false, 0, text, text);
}
