using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
namespace WolGateway.Core;
public record Target(string Name, string IncomingMac, string DestinationMac, string LocalAddress, string BroadcastAddress, int Port = 9);
public record Configuration(string[] AllowedSources, Target[] Targets, int ListenPort = 9);
public static class Relay
{
    public static byte[] Magic(string mac)
    {
        var address = PhysicalAddress.Parse(mac.Replace(":", "-")).GetAddressBytes();
        if (address.Length != 6) throw new ArgumentException("Expected a six-byte MAC");
        var packet = new byte[102];
        Array.Fill(packet, (byte)255, 0, 6);
        for (int i = 0; i < 16; i++) address.CopyTo(packet, 6 + i * 6);
        return packet;
    }
    public static bool Allowed(IPAddress address, string[] networks) =>
        networks.Any(n => IPNetwork.TryParse(n, out var network) && network.Contains(address));
    public static async Task Run(Configuration config, Action<string> log, CancellationToken token)
    {
        if (config.AllowedSources.Length == 0) throw new ArgumentException("Source allowlist required");
        var mappings = config.Targets.Select(t => (Target:t, Incoming:Magic(t.IncomingMac), Outgoing:Magic(t.DestinationMac))).ToArray();
        using var listener = new UdpClient(config.ListenPort);
        log("Listening on UDP " + config.ListenPort);
        while (!token.IsCancellationRequested)
        {
            var received = await listener.ReceiveAsync(token);
            if (!Allowed(received.RemoteEndPoint.Address, config.AllowedSources)) continue;
            foreach (var mapping in mappings)
            {
                if (!received.Buffer.AsSpan().SequenceEqual(mapping.Incoming)) continue;
                try
                {
                    using var sender = new UdpClient(new IPEndPoint(IPAddress.Parse(mapping.Target.LocalAddress), 0));
                    sender.EnableBroadcast = true;
                    await sender.SendAsync(mapping.Outgoing, new IPEndPoint(IPAddress.Parse(mapping.Target.BroadcastAddress), mapping.Target.Port), token);
                    log("Forwarded: " + mapping.Target.Name);
                }
                catch (Exception e) when (e is SocketException or FormatException or ArgumentException) { log("Forward failed: " + e.Message); }
            }
        }
    }
}
