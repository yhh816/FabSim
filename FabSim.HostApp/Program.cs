using Avalonia;

namespace FabSim.HostApp;

// The process entry point. It only configures Avalonia (platform, font,
// logging) and starts the desktop app; everything else begins in App.
sealed class Program
{
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
