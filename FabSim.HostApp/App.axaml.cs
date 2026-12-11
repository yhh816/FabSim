using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using FabSim.Link;
using FabSim.Shared;
using FabSim.Simulator;

namespace FabSim.HostApp;

// Avalonia's application entry point. It reads equipment.json, starts the
// virtual fab (eight tools, each behind its own SECS/GEM server, plus one
// host client per tool), builds the view models and opens MainWindow.
// On exit everything is closed again so no sockets or timers stay open.
public partial class App : Application
{
    private static readonly TimeSpan ShutdownLimit = TimeSpan.FromSeconds(3);

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var configs = EquipmentConfigLoader.LoadFile(Path.Combine(AppContext.BaseDirectory, "equipment.json"));
            var log = new MessageLog();
            var fab = new VirtualFab(configs, log);
            var scheduler = new AvaloniaUiScheduler();

            var equipment = fab.Clients.Select(client => new EquipmentViewModel(client, scheduler)).ToList();
            var messageLog = new MessageLogViewModel(log, fab.Clients.Select(c => c.Name), scheduler);
            var viewModel = new MainWindowViewModel(equipment, messageLog, scheduler);

            desktop.MainWindow = new MainWindow { DataContext = viewModel };
            desktop.Exit += (_, _) =>
            {
                viewModel.Dispose();
                // Run on a pool thread: waiting on the UI thread for async
                // code that may want the UI thread back would deadlock.
                Task.Run(async () => await fab.DisposeAsync()).Wait(ShutdownLimit);
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
