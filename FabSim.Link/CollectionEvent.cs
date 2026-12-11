using FabSim.Shared;

namespace FabSim.Link;

// One S6F11 event report converted into plain values. Which fields are
// filled depends on the event id (see GemConstants): StateChanged fills
// State, ProcessStarted fills LotId/Recipe/Duration, the others fill LotId.
public record CollectionEvent(
    uint EventId,
    EquipmentState? State = null,
    string? LotId = null,
    string? Recipe = null,
    TimeSpan? Duration = null);
