using FabSim.Shared;
using FabSim.Simulator;

namespace FabSim.Link;

// Builds the whole simulated fab from the equipment config: for each entry
// one simulated tool, its SECS server on the configured port, and a host
// client connected to that port. The GUI only gets the clients, so all
// traffic between GUI and tools really goes over HSMS on localhost.
public sealed class VirtualFab : IAsyncDisposable
{
    private readonly List<Equipment> _equipment = new();
    private readonly List<EquipmentSecsServer> _servers = new();
    private readonly List<HostSecsClient> _clients = new();

    public VirtualFab(IEnumerable<EquipmentConfig> configs, MessageLog log)
    {
        foreach (var config in configs)
        {
            var equipment = EquipmentFactory.Create(config);
            _equipment.Add(equipment);
            _servers.Add(new EquipmentSecsServer(equipment, config.Port, log));
            _clients.Add(new HostSecsClient(equipment.Name, config.Port, log));
        }
    }

    public IReadOnlyList<IEquipmentClient> Clients => _clients;

    // Host side first, so the equipment never sees a half-closed host.
    public async ValueTask DisposeAsync()
    {
        foreach (var client in _clients)
            await client.DisposeAsync();
        foreach (var server in _servers)
            await server.DisposeAsync();
        foreach (var equipment in _equipment)
            equipment.Dispose();
    }
}
