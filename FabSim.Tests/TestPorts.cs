using System.Net;
using System.Net.Sockets;

namespace FabSim.Tests;

// Asks the OS for an unused TCP port, so link tests never clash with each
// other or with the running app (ports 5001-5008).
public static class TestPorts
{
    public static int FindFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
