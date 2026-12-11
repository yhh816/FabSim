using Avalonia.Controls;

namespace FabSim.HostApp;

// The main (and currently only) window. All its behavior lives in
// MainWindowViewModel; this code-behind file just loads the XAML.
public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();
}
