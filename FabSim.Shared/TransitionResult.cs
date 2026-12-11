namespace FabSim.Shared;

// The outcome of trying to move equipment from one state to another.
// Invalid transitions return Success = false with an Error message
// instead of throwing, so callers (UI, tests) can handle them cleanly.
public record TransitionResult(bool Success, string? Error = null)
{
    public static TransitionResult Ok() => new(true);
    public static TransitionResult Fail(string error) => new(false, error);
}
