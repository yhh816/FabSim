using CommunityToolkit.Mvvm.ComponentModel;
using FabSim.Shared;

namespace FabSim.HostApp;

// One line in the temperature or gas panel: a name, a live value and a
// unit. MainWindowViewModel calls Update() on every timer tick with the
// latest reading, which notifies the screen to redraw the value.
public partial class ParameterRowViewModel : ObservableObject
{
    private readonly string _format;

    public ParameterRowViewModel(ParameterReading reading)
    {
        Name = reading.Name;
        Unit = reading.Unit;
        _format = reading.Group == ParameterGroup.Temperature ? "0.0" : "0.00";
        Value = reading.Value;
    }

    public string Name { get; }
    public string Unit { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayValue))]
    private double _value;

    public string DisplayValue => Value.ToString(_format);

    public void Update(double value) => Value = value;
}
