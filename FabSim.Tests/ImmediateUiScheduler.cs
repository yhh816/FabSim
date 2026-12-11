using FabSim.HostApp;

namespace FabSim.Tests;

// A fake IUiScheduler for view model tests. Posted actions run right away
// instead of on a UI thread, and the repeating timer only fires when a
// test calls Tick(), so every test step is predictable.
public class ImmediateUiScheduler : IUiScheduler
{
    private readonly List<Action> _repeatingActions = new();

    public void Post(Action action) => action();

    public IDisposable Every(TimeSpan interval, Action action)
    {
        _repeatingActions.Add(action);
        return new RemoveOnDispose(() => _repeatingActions.Remove(action));
    }

    public void Tick()
    {
        foreach (var action in _repeatingActions.ToList())
            action();
    }

    private sealed class RemoveOnDispose(Action onDispose) : IDisposable
    {
        public void Dispose() => onDispose();
    }
}
