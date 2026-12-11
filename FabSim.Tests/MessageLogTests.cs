using FabSim.Shared;
using Xunit;

namespace FabSim.Tests;

// Tests the shared message log store: entries are kept in order, the
// oldest are dropped past MaxEntries, and Clear empties it.
public class MessageLogTests
{
    private readonly MessageLog _log = new();

    [Fact]
    public void Add_KeepsOrder_AndRaisesEntryAdded()
    {
        MessageLogEntry? raised = null;
        _log.EntryAdded += (_, entry) => raised = entry;

        _log.Add(TestEntries.Data("Etch 1", 1, 1));
        _log.Add(TestEntries.Data("Etch 1", 1, 2));

        Assert.Equal(new[] { 1, 2 }, _log.Snapshot().Select(e => e.Function));
        Assert.Equal(2, raised?.Function);
    }

    [Fact]
    public void Add_PastMaxEntries_DropsTheOldest()
    {
        for (int i = 0; i < MessageLog.MaxEntries + 1; i++)
            _log.Add(TestEntries.Data("Etch 1", 1, 1, systemBytes: i));

        var entries = _log.Snapshot();
        Assert.Equal(MessageLog.MaxEntries, entries.Count);
        Assert.Equal(1, entries[0].SystemBytes);
    }

    [Fact]
    public void Clear_RemovesEverything()
    {
        _log.Add(TestEntries.Data("Etch 1", 1, 1));

        _log.Clear();

        Assert.Empty(_log.Snapshot());
    }
}
