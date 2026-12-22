using System.Buffers.Binary;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace EzController.Core;

public sealed class LanAddress
{
    const uint SmallestScanMask = 0xffffff00;

    readonly uint network;
    readonly uint mask;

    LanAddress(IPAddress local, IPAddress subnetMask)
    {
        Local = local;
        mask = ToNumber(subnetMask);
        network = ToNumber(local) & mask;
    }

    public IPAddress Local { get; }

    uint Broadcast => network | ~mask;

    public static bool TryParse(string? value, out IPAddress address)
    {
        if (IPAddress.TryParse(value, out var parsed) && parsed.ToString() == value && IsPrivate(parsed))
        {
            address = parsed;
            return true;
        }
        address = IPAddress.None;
        return false;
    }

    public static LanAddress ForPeer(IPAddress peer)
    {
        var routes = Routes();
        if (routes.Any(route => route.Local.Equals(peer)))
            throw new InvalidOperationException("Choose a target on another computer.");
        return routes.Where(route => route.Allows(peer)).MaxBy(route => route.mask)
            ?? throw new InvalidOperationException("That address is outside this home network.");
    }

    public static bool IsNeighbor(IPAddress peer)
    {
        if (peer.IsIPv4MappedToIPv6)
            peer = peer.MapToIPv4();
        var routes = Routes();
        return !routes.Any(route => route.Local.Equals(peer)) && routes.Any(route => route.Allows(peer));
    }

    public static IPAddress[] Candidates()
    {
        var routes = Routes();
        var own = routes.Select(route => ToNumber(route.Local)).ToHashSet();
        return routes.SelectMany(route => route.Hosts()).Distinct().Where(host => !own.Contains(host))
            .Select(ToAddress).ToArray();
    }

    IEnumerable<uint> Hosts()
    {
        var block = mask | SmallestScanMask;
        var first = ToNumber(Local) & block;
        var last = first | ~block;
        for (var host = first + 1; host < last; host++)
            if (IsHost(host))
                yield return host;
    }

    bool Allows(IPAddress peer) => IsPrivate(peer) && (ToNumber(peer) & mask) == network && IsHost(ToNumber(peer));

    bool IsHost(uint value) => value != network && value != Broadcast;

    static LanAddress[] Routes() =>
        (from adapter in NetworkInterface.GetAllNetworkInterfaces()
         where adapter.OperationalStatus == OperationalStatus.Up
         from address in adapter.GetIPProperties().UnicastAddresses
         where IsPrivate(address.Address) && address.PrefixLength is >= 8 and <= 30
         select new LanAddress(address.Address, address.IPv4Mask)).ToArray();

    static bool IsPrivate(IPAddress address)
    {
        if (address.AddressFamily != AddressFamily.InterNetwork)
            return false;
        var bytes = address.GetAddressBytes();
        return bytes[0] == 10 || bytes[0] == 192 && bytes[1] == 168 || bytes[0] == 172 && bytes[1] is >= 16 and <= 31;
    }

    static uint ToNumber(IPAddress address) => BinaryPrimitives.ReadUInt32BigEndian(address.GetAddressBytes());

    static IPAddress ToAddress(uint value)
    {
        var bytes = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return new IPAddress(bytes);
    }
}
