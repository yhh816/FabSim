namespace FabSim.Shared;

// Collects message log entries from all SECS links. Entries arrive from
// many network threads at once, so every access takes a lock; only the
// newest MaxEntries are kept so a long run cannot use unlimited memory.
public class MessageLog
{
    public const int MaxEntries = 5000;

    private readonly object _gate = new();
    private readonly LinkedList<MessageLogEntry> _entries = new();

    public event EventHandler<MessageLogEntry>? EntryAdded;

    public void Add(MessageLogEntry entry)
    {
        lock (_gate)
        {
            _entries.AddLast(entry);
            if (_entries.Count > MaxEntries)
                _entries.RemoveFirst();
        }

        EntryAdded?.Invoke(this, entry);
    }

    public IReadOnlyList<MessageLogEntry> Snapshot()
    {
        lock (_gate)
        {
            return _entries.ToList();
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _entries.Clear();
        }
    }
}
