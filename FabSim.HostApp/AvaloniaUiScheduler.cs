using Avalonia.Threading;

namespace FabSim.HostApp;

// The real IUiScheduler used when the app runs. It uses Avalonia's UI
// dispatcher, so actions posted from simulator timer threads run safely
// on the UI thread, where bound properties are allowed to change.
public class AvaloniaUiScheduler : IUiScheduler
{
    public void Post(Action action) => Dispatcher.UIThread.Post(action);

    public IDisposable Every(TimeSpan interval, Action action) =>
        DispatcherTimer.Run(() => { action(); return true; }, interval);
}
