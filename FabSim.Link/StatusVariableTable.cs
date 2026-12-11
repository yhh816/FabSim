using FabSim.Simulator;
using Secs4Net;
using static Secs4Net.Item;

namespace FabSim.Link;

// The list of status variables one piece of equipment offers: fixed ones
// (state, lot, recipe, timing, alarm) plus one per process parameter.
// Parameter names are sent as "Group.Name" (e.g. "Temperature.TOP") so the
// host can sort them into panels; that naming is a PROJECT convention.
internal class StatusVariableTable
{
    private readonly Equipment _equipment;
    private readonly Dictionary<uint, StatusVariable> _byId = new();

    public StatusVariableTable(Equipment equipment)
    {
        _equipment = equipment;

        Add(GemConstants.SvidState, "State", "", () => A(_equipment.State.ToString()));
        Add(GemConstants.SvidLotId, "LotId", "", () => A(_equipment.CurrentLotId ?? ""));
        Add(GemConstants.SvidRecipe, "Recipe", "", () => A(_equipment.CurrentRecipe ?? ""));
        Add(GemConstants.SvidProcessElapsedMs, "ProcessElapsedMs", "ms", () => U4(ElapsedMs()));
        Add(GemConstants.SvidProcessDurationMs, "ProcessDurationMs", "ms",
            () => U4((uint)_equipment.ProcessDuration.TotalMilliseconds));
        Add(GemConstants.SvidAlarmId, "AlarmId", "", () => U4((uint)(_equipment.CurrentAlarm?.Id ?? 0)));
        Add(GemConstants.SvidAlarmText, "AlarmText", "", () => A(_equipment.CurrentAlarm?.Text ?? ""));
        AddParameters();
    }

    public IReadOnlyList<StatusVariable> All => _byId.Values.OrderBy(v => v.Id).ToList();

    // Unknown SVIDs get a zero-length item. VERIFY: as far as we know E5
    // says an unknown SVID is answered with a zero-length item in S1F4.
    public Item ReadValue(uint svid) =>
        _byId.TryGetValue(svid, out var variable) ? variable.ReadValue() : L();

    private void AddParameters()
    {
        var readings = _equipment.ReadParameters();
        for (int index = 0; index < readings.Count; index++)
        {
            int capturedIndex = index;
            var reading = readings[index];
            Add(GemConstants.FirstParameterSvid + (uint)index,
                $"{reading.Group}.{reading.Name}",
                reading.Unit,
                () => F8(_equipment.ReadParameters()[capturedIndex].Value));
        }
    }

    private void Add(uint id, string name, string unit, Func<Item> readValue) =>
        _byId[id] = new StatusVariable(id, name, unit, readValue);

    private uint ElapsedMs()
    {
        var startedAt = _equipment.ProcessStartedAtUtc;
        if (startedAt is null)
            return 0;
        return (uint)Math.Max(0, (DateTime.UtcNow - startedAt.Value).TotalMilliseconds);
    }
}
