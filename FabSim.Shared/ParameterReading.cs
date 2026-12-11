namespace FabSim.Shared;

// A read-only copy of one parameter's value at a single moment. The
// simulator's timer thread keeps changing the real values, so the UI
// gets these copies instead, which can never change while being read.
public record ParameterReading(string Name, string Unit, ParameterGroup Group, double Value);
