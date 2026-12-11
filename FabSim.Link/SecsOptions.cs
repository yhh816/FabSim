using Secs4Net;

namespace FabSim.Link;

// The HSMS settings for both ends of a link. Equipment is the passive side
// (it listens), the host is the active side (it connects). Timers are
// shorter than the library defaults so problems show up quickly in a demo.
internal static class SecsOptions
{
    public const string Address = "127.0.0.1";
    public const ushort DeviceId = 0;

    public static SecsGemOptions ForEquipment(int port) => new()
    {
        IsActive = false,
        IpAddress = Address,
        Port = port,
        DeviceId = DeviceId,
        T3 = 10_000   // reply timeout, ms
    };

    public static SecsGemOptions ForHost(int port) => new()
    {
        IsActive = true,
        IpAddress = Address,
        Port = port,
        DeviceId = DeviceId,
        T3 = 10_000,                // reply timeout, ms
        T5 = 2_000,                 // wait before reconnecting, ms
        LinkTestInterval = 20_000   // linktest every 20 s, so it shows in the log
    };
}
