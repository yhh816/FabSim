namespace FabSim.HostApp;

// The two UI-thread services the view model needs: run an action on the
// UI thread, and run an action repeatedly on a timer. Hiding them behind
// this interface lets tests run the view model without a real window.
public interface IUiScheduler
{
    void Post(Action action);
    IDisposable Every(TimeSpan interval, Action action);
}
