using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FabSim.Shared;

namespace FabSim.HostApp;

// Backs the whole window: the eight equipment cards, which one is selected
// for the detail panel, the per-state counts and clock in the header, and
// the message log below. Each part has its own view model; this one only
// holds them together.
public partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private static readonly TimeSpan HeaderRefreshInterval = TimeSpan.FromMilliseconds(500);

    private readonly IDisposable _headerTimer;

    public MainWindowViewModel(IReadOnlyList<EquipmentViewModel> equipment, MessageLogViewModel messageLog, IUiScheduler scheduler)
    {
        Equipment = new ObservableCollection<EquipmentViewModel>(equipment);
        MessageLog = messageLog;
        SelectedEquipment = Equipment.FirstOrDefault();

        _headerTimer = scheduler.Every(HeaderRefreshInterval, RefreshHeader);
        RefreshHeader();
    }

    public ObservableCollection<EquipmentViewModel> Equipment { get; }
    public MessageLogViewModel MessageLog { get; }

    [ObservableProperty] private EquipmentViewModel? _selectedEquipment;

    [ObservableProperty] private int _connectedCount;
    [ObservableProperty] private int _offlineCount;
    [ObservableProperty] private int _idleCount;
    [ObservableProperty] private int _runningCount;
    [ObservableProperty] private int _alarmCount;
    [ObservableProperty] private string _dateText = string.Empty;
    [ObservableProperty] private string _timeText = string.Empty;

    public bool HasAnyAlarm => AlarmCount > 0;
    public bool AllLinksUp => ConnectedCount == Equipment.Count;
    public string LinkText => $"{ConnectedCount} / {Equipment.Count}";

    // Tells the tools which one's detail panel is on screen.
    partial void OnSelectedEquipmentChanged(EquipmentViewModel? oldValue, EquipmentViewModel? newValue)
    {
        if (oldValue is not null)
            oldValue.IsSelected = false;
        if (newValue is not null)
            newValue.IsSelected = true;
    }

    partial void OnAlarmCountChanged(int value) => OnPropertyChanged(nameof(HasAnyAlarm));

    partial void OnConnectedCountChanged(int value)
    {
        OnPropertyChanged(nameof(AllLinksUp));
        OnPropertyChanged(nameof(LinkText));
    }

    public void Dispose()
    {
        _headerTimer.Dispose();
        foreach (var equipment in Equipment)
            equipment.Dispose();
        MessageLog.Dispose();
    }

    private void RefreshHeader()
    {
        ConnectedCount = Equipment.Count(e => e.IsLinkUp);
        OfflineCount = CountIn(EquipmentState.Offline);
        IdleCount = CountIn(EquipmentState.Idle);
        RunningCount = CountIn(EquipmentState.Running);
        AlarmCount = CountIn(EquipmentState.Alarm);

        // Invariant culture keeps the English month (11-DEC-2026) on any OS language.
        var now = DateTime.Now;
        DateText = now.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture).ToUpperInvariant();
        TimeText = now.ToString("HH:mm:ss");
    }

    private int CountIn(EquipmentState state) => Equipment.Count(e => e.State == state);
}
