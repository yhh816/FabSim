namespace FabSim.Shared;

// One line of the SECS message log. Stream/Function are 0 for lines that
// are not SECS-II data messages. SystemBytes is the message id that pairs
// a reply with its request, and Body is the full message as SML text.
public record MessageLogEntry(
    DateTime Time,
    string Equipment,
    MessageLogKind Kind,
    MessageDirection Direction,
    int Stream,
    int Function,
    bool ReplyExpected,
    int SystemBytes,
    string Title,
    string Body);
