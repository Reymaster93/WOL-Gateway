using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
namespace WolGateway.Core;
public record Target(string Name, string IncomingMac, string DestinationMac, string LocalAddress, string BroadcastAddress, int Port = 9, string? TargetIp = null);
public record Configuration(string[] AllowedSources, Target[] Targets, int ListenPort = 9);
public static class Relay
{
    public static byte[] Magic(string mac)
    {
        var address = PhysicalAddress.Parse(mac.Replace(":", "-")).GetAddressBytes();
        if (address.Length != 6 || address.All(b => b == 0) || (address[0] & 1) != 0) throw new ArgumentException("Expected a unicast six-byte MAC");
        var packet = new byte[102];
        Array.Fill(packet, (byte)255, 0, 6);
        for (int i = 0; i < 16; i++) address.CopyTo(packet, 6 + i * 6);
        return packet;
    }
    public static bool Allowed(IPAddress address, string[] networks) =>
        networks.Any(n => IPNetwork.TryParse(n, out var network) && network.Contains(address));
    public static IPAddress IPv4(string value)
    {
        var ip = IPAddress.Parse(value);
        if (ip.AddressFamily != AddressFamily.InterNetwork || ip.Equals(IPAddress.Any) || IPAddress.IsLoopback(ip)) throw new ArgumentException("Enter a non-loopback IPv4 address");
        return ip;
    }
    public static IPAddress Broadcast(IPAddress local, int prefix)
    {
        if (prefix < 1 || prefix > 30) throw new ArgumentException("Broadcast requires a subnet prefix between 1 and 30");
        var bytes = local.GetAddressBytes();
        for (int bit = prefix; bit < 32; bit++) bytes[bit / 8] |= (byte)(1 << (7 - bit % 8));
        return new IPAddress(bytes);
    }
    public static IEnumerable<(string Name, IPAddress Address, int Prefix)> Interfaces() =>
        NetworkInterface.GetAllNetworkInterfaces().Where(n => n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses.Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(a => (n.Name, a.Address, a.PrefixLength)));
    public static void Validate(Configuration config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.ListenPort is < 1 or > 65535) throw new ArgumentException("Invalid listen port");
        if (config.AllowedSources is null || config.AllowedSources.Length == 0 || config.AllowedSources.Any(n => !IPNetwork.TryParse(n, out var net) || net.BaseAddress.AddressFamily != AddressFamily.InterNetwork || net.PrefixLength == 0)) throw new ArgumentException("Use restricted IPv4 source CIDRs");
        if (config.Targets is null) throw new ArgumentException("Missing targets");
        foreach (var t in config.Targets)
        {
            if (string.IsNullOrWhiteSpace(t.Name)) throw new ArgumentException("Target name required");
            Magic(t.IncomingMac); Magic(t.DestinationMac);
            var local = IPv4(t.LocalAddress); var destination = IPv4(t.BroadcastAddress);
            if (t.Port is < 1 or > 65535) throw new ArgumentException("Invalid target port");
            var octet = destination.GetAddressBytes()[0];
            if (octet >= 224 && !destination.Equals(IPAddress.Broadcast)) throw new ArgumentException("Multicast destinations are not supported");
            // Do not allow arbitrary off-link destinations.
            if (!Interfaces().Any(a => a.Address.Equals(local) && a.Prefix is >= 1 and <= 30 && Broadcast(local, a.Prefix).Equals(destination)))
                throw new ArgumentException($"Destination must be the directed broadcast of an installed IPv4 interface: {t.Name}");
            if (!string.IsNullOrWhiteSpace(t.TargetIp))
            {
                var targetIp = IPv4(t.TargetIp);
                if (targetIp.Equals(local) || targetIp.Equals(destination) || !Interfaces().Any(a => a.Address.Equals(local) && a.Prefix is >= 1 and <= 30 && Broadcast(targetIp, a.Prefix).Equals(destination)))
                    throw new ArgumentException($"Target IP must be a different host on the outgoing subnet: {t.Name}");
            }
        }
    }
    public static async Task Wake(Target target, CancellationToken token = default)
    {
        using var sender = new UdpClient(new IPEndPoint(IPv4(target.LocalAddress), 0));
        sender.EnableBroadcast = true;
        await sender.SendAsync(Magic(target.DestinationMac), new IPEndPoint(IPv4(target.BroadcastAddress), target.Port), token);
    }
    public static async Task Run(Configuration config, Action<string> log, CancellationToken token)
    {
        Validate(config);
        var mappings = config.Targets.Select(t => (Target:t, Incoming:Magic(t.IncomingMac))).ToArray();
        using var listener = new UdpClient(AddressFamily.InterNetwork);
        listener.ExclusiveAddressUse = true;
        listener.Client.Bind(new IPEndPoint(IPAddress.Any, config.ListenPort));
        log("Listening on UDP " + config.ListenPort);
        var lastSent = new Dictionary<Target, long>();
        while (!token.IsCancellationRequested)
        {
            var received = await listener.ReceiveAsync(token);
            if (!Allowed(received.RemoteEndPoint.Address, config.AllowedSources) || Interfaces().Any(a => a.Address.Equals(received.RemoteEndPoint.Address))) continue;
            foreach (var mapping in mappings)
            {
                if (!received.Buffer.AsSpan().SequenceEqual(mapping.Incoming)) continue;
                var now = Environment.TickCount64;
                if (lastSent.TryGetValue(mapping.Target, out var last) && now - last < 500) continue;
                lastSent[mapping.Target] = now;
                try { await Wake(mapping.Target, token); log("Forwarded: " + mapping.Target.Name); }
                catch (Exception e) when (e is SocketException or FormatException or ArgumentException) { log("Forward failed: " + e.Message); }
            }
        }
    }
}
