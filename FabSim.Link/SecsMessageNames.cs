namespace FabSim.Link;

// Readable names for the stream/function pairs this project uses, shown in
// the message log next to "SxFy". The names follow SEMI E5 message titles
// as commonly used (VERIFY against the standard's text).
public static class SecsMessageNames
{
    private static readonly Dictionary<(int Stream, int Function), string> Names = new()
    {
        [(1, 1)] = "Are You There",
        [(1, 2)] = "On Line Data",
        [(1, 3)] = "Selected Equipment Status Request",
        [(1, 4)] = "Selected Equipment Status Data",
        [(1, 11)] = "Status Variable Namelist Request",
        [(1, 12)] = "Status Variable Namelist Reply",
        [(1, 13)] = "Establish Communications Request",
        [(1, 14)] = "Establish Communications Acknowledge",
        [(1, 17)] = "Request ON-LINE",
        [(1, 18)] = "ON-LINE Acknowledge",
        [(2, 41)] = "Host Command Send",
        [(2, 42)] = "Host Command Acknowledge",
        [(5, 1)] = "Alarm Report Send",
        [(5, 2)] = "Alarm Report Acknowledge",
        [(6, 11)] = "Event Report Send",
        [(6, 12)] = "Event Report Acknowledge",
        [(9, 3)] = "Unrecognized Stream Type",
        [(9, 5)] = "Unrecognized Function Type",
        [(9, 7)] = "Illegal Data"
    };

    public static string For(int stream, int function) =>
        Names.TryGetValue((stream, function), out var name) ? name : "Unknown message";
}
