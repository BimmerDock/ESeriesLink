using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace ESeriesLink.Core.Net;

/// <summary>An IPv4 address of a network adapter of this PC.</summary>
public sealed record LocalAddress(string AdapterId, string AdapterName, string Description, IPAddress Address, IPAddress Mask,
    NetworkInterfaceType Type)
{
    /// <summary>169.254.x.x: the address Windows gives itself without DHCP, as an ICOM does.</summary>
    public bool IsLinkLocal => Address.GetAddressBytes() is [169, 254, _, _];

    /// <summary>VMware, VirtualBox, Hyper-V, Bluetooth and VPN adapters: an ICOM is never behind them.</summary>
    public bool IsVirtual =>
        Type is NetworkInterfaceType.Tunnel or NetworkInterfaceType.Ppp
        || ContainsAny(Description, "VMware", "VirtualBox", "Hyper-V", "Virtual", "Bluetooth", "TAP-", "WireGuard", "Npcap", "Loopback")
        || ContainsAny(AdapterName, "vEthernet", "Bluetooth", "VMnet");

    public bool IsWireless => Type == NetworkInterfaceType.Wireless80211;

    /// <summary>The broadcast address of the adapter's subnet (e.g. 169.254.255.255).</summary>
    public IPAddress Broadcast
    {
        get
        {
            byte[] ip = Address.GetAddressBytes(), mask = Mask.GetAddressBytes();
            for (int i = 0; i < 4; i++)
                ip[i] = (byte)(ip[i] | ~mask[i]);
            return new IPAddress(ip);
        }
    }

    public bool Contains(IPAddress other)
    {
        byte[] a = Address.GetAddressBytes(), b = other.GetAddressBytes(), mask = Mask.GetAddressBytes();
        if (b.Length != 4)
            return false;
        for (int i = 0; i < 4; i++)
        {
            if ((a[i] & mask[i]) != (b[i] & mask[i]))
                return false;
        }
        return true;
    }

    public override string ToString() => $"{AdapterName} ({Address})";

    static bool ContainsAny(string text, params string[] parts) =>
        parts.Any(p => text.Contains(p, StringComparison.OrdinalIgnoreCase));
}

public static class NetworkAdapters
{
    /// <summary>The IPv4 addresses of every adapter that is up, loopback excluded.</summary>
    public static IReadOnlyList<LocalAddress> GetAddresses()
    {
        var result = new List<LocalAddress>();
        NetworkInterface[] interfaces;
        try
        {
            interfaces = NetworkInterface.GetAllNetworkInterfaces();
        }
        catch (NetworkInformationException)
        {
            return result;
        }
        foreach (var nic in interfaces)
        {
            if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                continue;
            IPInterfaceProperties properties;
            try
            {
                properties = nic.GetIPProperties();
            }
            catch (NetworkInformationException)
            {
                continue;
            }
            foreach (var unicast in properties.UnicastAddresses)
            {
                if (unicast.Address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(unicast.Address))
                    continue;
                var mask = unicast.IPv4Mask is { } m && !m.Equals(IPAddress.Any) ? m : MaskFromPrefix(unicast.PrefixLength);
                result.Add(new LocalAddress(nic.Id, nic.Name, nic.Description, unicast.Address, mask, nic.NetworkInterfaceType));
            }
        }
        return result;
    }

    public static IPAddress MaskFromPrefix(int prefix)
    {
        uint bits = prefix <= 0 ? 0 : prefix >= 32 ? uint.MaxValue : uint.MaxValue << (32 - prefix);
        return new IPAddress([(byte)(bits >> 24), (byte)(bits >> 16), (byte)(bits >> 8), (byte)bits]);
    }
}
