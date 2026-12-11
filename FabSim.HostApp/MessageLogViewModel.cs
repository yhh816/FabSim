using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FabSim.Shared;

namespace FabSim.HostApp;

// Backs the SECS message log at the bottom of the screen: a filtered,
// newest-first list of log rows, the filters (equipment, polling, HSMS
// control lines), pause/clear, and the SML body of the selected row.
public partial class MessageLogViewModel : ObservableObject, IDisposable
{
    public const int MaxVisibleRows = 1000;
    public const string AllEquipment = "ALL";
    private const string NoSelectionText = "Select a message to see its SML body.";

    private readonly MessageLog _log;
    private readonly IUiScheduler _scheduler;

    // Entries waiting for the UI thread. Network threads add to the queue
    // and post one flush at a time, so a burst of messages costs one
    // dispatcher call instead of one per message.
    private readonly ConcurrentQueue<MessageLogEntry> _pending = new();
    private int _flushPosted;

    public MessageLogViewModel(MessageLog log, IEnumerable<string> equipmentNames, IUiScheduler scheduler)
    {
        _log = log;
        _scheduler = scheduler;
        EquipmentFilters = new[] { AllEquipment }.Concat(equipmentNames).ToList();

        _log.EntryAdded += OnEntryAdded;
        Rebuild();
    }

    public IReadOnlyList<string> EquipmentFilters { get; }

    // Newest first.
    public ObservableCollection<MessageLogRowViewModel> Rows { get; } = new();

    [ObservableProperty] private string _selectedEquipmentFilter = AllEquipment;

    // S1F3/S1F4 status polling every 2 s per tool; hidden by default.
    [ObservableProperty] private bool _showPolling;

    // HSMS control messages (select, linktest) and info lines.
    [ObservableProperty] private bool _showHsmsControl = true;

    [ObservableProperty] private bool _isPaused;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedBody))]
    private MessageLogRowViewModel? _selectedRow;

    [ObservableProperty] private string _countText = string.Empty;

    public string SelectedBody => SelectedRow?.Body ?? NoSelectionText;

    public void Dispose() => _log.EntryAdded -= OnEntryAdded;

    [RelayCommand]
    private void Clear()
    {
        _log.Clear();
        Rows.Clear();
        SelectedRow = null;
        UpdateCountText();
    }

    partial void OnSelectedEquipmentFilterChanged(string value) => Rebuild();
    partial void OnShowPollingChanged(bool value) => Rebuild();
    partial void OnShowHsmsControlChanged(bool value) => Rebuild();

    // Resuming shows everything that arrived while paused.
    partial void OnIsPausedChanged(bool value)
    {
        if (!value)
            Rebuild();
        UpdateCountText();
    }

    // Log entries come from network threads; hop to the UI thread first.
    private void OnEntryAdded(object? sender, MessageLogEntry entry)
    {
        _pending.Enqueue(entry);
        if (Interlocked.Exchange(ref _flushPosted, 1) == 0)
            _scheduler.Post(FlushPending);
    }

    // Runs on the UI thread. The flag is reset before draining, so an entry
    // that arrives during the drain posts a new flush and is never lost.
    private void FlushPending()
    {
        Volatile.Write(ref _flushPosted, 0);

        bool added = false;
        while (_pending.TryDequeue(out var entry))
            added |= AddEntry(entry);

        if (added)
            UpdateCountText();
    }

    private bool AddEntry(MessageLogEntry entry)
    {
        if (IsPaused || !IsVisible(entry))
            return false;

        Rows.Insert(0, new MessageLogRowViewModel(entry));
        if (Rows.Count > MaxVisibleRows)
            Rows.RemoveAt(Rows.Count - 1);
        return true;
    }

    // Refills the list from the full log, e.g. after a filter changed.
    private void Rebuild()
    {
        var visible = _log.Snapshot()
            .Where(IsVisible)
            .Reverse()
            .Take(MaxVisibleRows)
            .Select(entry => new MessageLogRowViewModel(entry));

        Rows.Clear();
        foreach (var row in visible)
            Rows.Add(row);
        UpdateCountText();
    }

    public bool IsVisible(MessageLogEntry entry)
    {
        if (SelectedEquipmentFilter != AllEquipment && entry.Equipment != SelectedEquipmentFilter)
            return false;
        if (!ShowPolling && IsPolling(entry))
            return false;
        if (!ShowHsmsControl && entry.Kind is MessageLogKind.Control or MessageLogKind.Info)
            return false;
        return true;
    }

    private static bool IsPolling(MessageLogEntry entry) =>
        entry.Kind == MessageLogKind.Data && entry.Stream == 1 && entry.Function is 3 or 4;

    private void UpdateCountText() =>
        CountText = IsPaused ? $"{Rows.Count} shown - PAUSED" : $"{Rows.Count} shown";
}
