using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using ESeriesLink.Core.Net;
using ESeriesLink.Core.Slp;

namespace ESeriesLink.Simulator;

public enum SimulatedModel
{
    /// <summary>ICOM Next: bmw-vci + ivm.connector, as measured on a real one (2026-12-08).</summary>
    IcomNext,
    /// <summary>The old ICOM (A/B/C): bmw-vci + ivm.agent. Its attributes are a guess: no real one was measured yet.</summary>
    IcomLegacy,
    /// <summary>
    /// A BMW workshop server (SSS) with its PC services, not an ICOM: for the "other devices" list. The service types are
    /// the ITool Radar's; the attributes are invented (no real one was measured).
    /// </summary>
    Workshop,
    /// <summary>An OPPS interface, not an ICOM. Type and attributes are a guess.</summary>
    Opps,
}

public sealed class SimulatedIcomOptions
{
    public SimulatedModel Model { get; init; } = SimulatedModel.IcomNext;

    /// <summary>The address to listen on; Any also answers searches sent on every adapter of this PC.</summary>
    public IPAddress BindAddress { get; init; } = IPAddress.Any;

    public int SlpPort { get; init; } = SlpPackets.Port;

    public int HttpPort { get; init; } = 5302;

    /// <summary>Join the SLP multicast group on every adapter (off in unit tests, which use unicast).</summary>
    public bool JoinMulticast { get; init; } = true;

    public string Serial { get; init; } = "ICOM0000001";

    public string MacAddress { get; init; } = "02:00:00:12:34:56";

    public string WlanMacAddress { get; init; } = "02:00:00:12:34:57";

    /// <summary>The connected car; null: no car (no VIN, no voltage).</summary>
    public string? Vin { get; init; } = "WBA00000000000001";

    public int BatteryMillivolts { get; init; } = 12560;
}

/// <summary>
/// A pretend ICOM for development and tests: it answers SLP service type and attribute requests like the ICOM Next
/// (values shaped like a real one, but invented) and accepts nVM reservations over HTTP. Not the real firmware: the HTTP
/// answers' bodies are made up, only the status codes matter to the clients.
/// </summary>
public sealed class SimulatedIcom : IDisposable
{
    readonly SimulatedIcomOptions options;
    readonly Socket udp;
    readonly TcpListener http;
    readonly CancellationTokenSource stop = new();
    readonly object gate = new();
    int counter = int.MinValue + 35;

    public SimulatedIcom(SimulatedIcomOptions? options = null)
    {
        this.options = options ?? new SimulatedIcomOptions();
        Vin = this.options.Vin;
        BatteryMillivolts = this.options.Vin == null ? 0 : this.options.BatteryMillivolts;

        udp = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        udp.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        if (OperatingSystem.IsWindows())
            udp.IOControl(-1744830452, [0, 0, 0, 0], null);
        udp.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.PacketInformation, true);
        udp.Bind(new IPEndPoint(this.options.BindAddress, this.options.SlpPort));
        SlpPort = ((IPEndPoint)udp.LocalEndPoint!).Port;
        if (this.options.JoinMulticast)
        {
            var group = IPAddress.Parse(SlpPackets.MulticastAddress);
            foreach (var local in NetworkAdapters.GetAddresses())
            {
                try
                {
                    udp.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.AddMembership, new MulticastOption(group, local.Address));
                }
                catch (SocketException ex)
                {
                    Log?.Invoke($"Multicast not joined on {local}: {ex.Message}");
                }
            }
        }

        http = new TcpListener(this.options.BindAddress, this.options.HttpPort);
        http.Start();
        HttpPort = ((IPEndPoint)http.LocalEndpoint).Port;

        _ = Task.Run(SlpLoop);
        _ = Task.Run(HttpLoop);
    }

    public event Action<string>? Log;

    /// <summary>The ports actually used (a 0 in the options picks a free one).</summary>
    public int SlpPort { get; }

    public int HttpPort { get; }

    public bool IsAllocated { get; private set; }

    /// <summary>Who holds the reservation: "EXPERT" (ITool Radar, ESeries Link) or another one (ISTA).</summary>
    public string? Owner { get; private set; }

    public string? Vin { get; set; }

    public int BatteryMillivolts { get; set; }

    public bool IgnitionOn { get; set; } = true;

    /// <summary>The last request received on the nVM endpoint, for tests.</summary>
    public NvmRequest? LastRequest { get; private set; }

    public sealed record NvmRequest(string Path, string? FunctionName, string? FilePartName, string? DeviceOwner, string? ClientIp);

    /// <summary>Makes it look reserved by somebody else (ISTA through the workshop system).</summary>
    public void ReserveAsOther(string owner = "ISTA")
    {
        lock (gate)
        {
            IsAllocated = true;
            Owner = owner;
        }
    }

    public void ReleaseAll()
    {
        lock (gate)
        {
            IsAllocated = false;
            Owner = null;
        }
    }

    public IReadOnlyList<string> ServiceTypes => options.Model switch
    {
        SimulatedModel.IcomNext => ["service:bmw-vci", "service:ivm.connector"],
        SimulatedModel.Workshop => ["service:progman.server", "service:ssh", "service:remotedesktop.kde:vnc", "service:you.suse"],
        SimulatedModel.Opps => ["service:bmw.opps"],
        _ => ["service:bmw-vci", "service:ivm.agent"],
    };

    /// <summary>The attributes of the services of a workshop server or OPPS (invented values).</summary>
    public IReadOnlyList<SlpAttribute>? OtherAttributes(string url, string ip)
    {
        SlpAttribute A(string name, string value) => new(name, value);
        if (url.Contains("progman.server"))
            return [A("Name", "SSS00001"), A("Version", "3.48.0"), A("IpAddress", ip)];
        if (url.Contains("opps"))
            return [A("DevType", "OPPS"), A("Serial", "OPPS0000001"), A("FirmwareRev", "4.2"), A("IpAddress", ip)];
        if (url.Contains("ssh") || url.Contains("vnc") || url.Contains("you.suse"))
            return [A("Host", "SSS00001")];
        return null;
    }

    public IReadOnlyList<SlpAttribute> VciAttributes(string ip)
    {
        var list = new List<SlpAttribute>
        {
            new("VciChannel1", $"EDIABAS:{options.Serial}:6801"),
            new("DevClass", "BMW-VCI"),
            new("AssignedColor", "white"),
            new("NvmUrl", $"//{options.Serial}:{HttpPort}/nVM"),
            new("VciChannel2", $"EDIABAS:{options.Serial}:6802"),
            new("IsAllocated", IsAllocated ? "1" : "0"),
            new("VciChannels", "2"),
            new("DevType", options.Model == SimulatedModel.IcomNext ? "ICOM-Next" : "ICOM"),
            new("description", options.Model == SimulatedModel.IcomNext ? "ICOM, I + ME-Actia, SIMULATOR" : "ICOM, SIMULATOR"),
            new("FirmwareRev", options.Model == SimulatedModel.IcomNext ? "126" : "4.12"),
            new("MacAddress", options.MacAddress),
            new("IfhProtocol", "RPlus"),
            new("IpAddress", ip),
        };
        return list;
    }

    public IReadOnlyList<SlpAttribute> IvmAttributes(string ip)
    {
        int battery = BatteryMillivolts == 0 ? 0 : BatteryMillivolts + Random.Shared.Next(-40, 41);
        int ignition = IgnitionOn ? battery : 0;
        var list = new List<SlpAttribute>
        {
            new("AccuCapacity", "0"),
            new("UpdateFlagBoot", "Success"),
            new("Counter", Interlocked.Increment(ref counter).ToString(CultureInfo.InvariantCulture)),
            new("NetworkType", "0"),
            new("Gateway", Vin == null ? "0x00" : "0x10"),
            new("UUID", "00000000-0000-0000-0000-000000000000"),
            new("NetGateway", "0"),
            new("DevId", options.Serial),
            new("SignalStrength", "0"),
            new("Kl30Voltage", battery.ToString(CultureInfo.InvariantCulture)),
            new("SignalSnr", "0"),
            new("Kl15Voltage", ignition.ToString(CultureInfo.InvariantCulture)),
            new("ImageVersionApplication", "12610"),
            // Reserved, the real ICOM Next marks the EDIABAS channels with * and reports the owner and State 5
            new("VciChannels", IsAllocated ? "[0*;1*;2?;3+]" : "[0+;1+;2?;3+]"),
            new("DevType", options.Model == SimulatedModel.IcomNext ? "ICOM-Next" : "ICOM"),
            new("Color", "#ede3d3"),
            new("Service", options.Model == SimulatedModel.IcomNext ? "ivm-connector" : "ivm-agent"),
            new("Diag", Vin == null ? "[]" : "[0x63]"),
            new("Kl15Trigger", "false"),
            new("MacAddress", options.MacAddress),
            new("ImageVersionPackage", "42610"),
            new("IfhProtocol", "RPlus"),
            new("Serial", options.Serial),
            new("DoIP", "No"),
            new("UpdateFlagApplication", "Success"),
            new("State", IsAllocated ? "5" : "4"),
            new("VIN", Vin ?? ""),
            new("Netmask", "-65536"),
            new("WLANMacAddress", options.WlanMacAddress),
            new("ImageVersionBoot", "12610"),
        };
        if (options.Model == SimulatedModel.IcomNext)
            list.Add(new("Owner", IsAllocated ? Owner ?? "" : ""));
        return list;
    }

    async Task SlpLoop()
    {
        var buffer = new byte[65536];
        while (!stop.IsCancellationRequested)
        {
            SocketReceiveMessageFromResult result;
            try
            {
                result = await udp.ReceiveMessageFromAsync(buffer, SocketFlags.None, new IPEndPoint(IPAddress.Any, 0), stop.Token);
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException)
            {
                return;
            }
            catch (SocketException)
            {
                continue;
            }

            var from = (IPEndPoint)result.RemoteEndPoint;
            // The address the request reached us on: the IP this ICOM "has" for that client
            string ip = options.BindAddress.Equals(IPAddress.Any) ? result.PacketInformation.Address.ToString() : options.BindAddress.ToString();
            if (ip == SlpPackets.MulticastAddress || ip.EndsWith(".255", StringComparison.Ordinal))
                ip = NetworkAdapters.GetAddresses().FirstOrDefault(a => a.Contains(from.Address))?.Address.ToString() ?? ip;
            try
            {
                var reply = Answer(SlpMessage.Parse(buffer.AsSpan(0, result.ReceivedBytes)), ip);
                if (reply != null)
                    await udp.SendToAsync(reply.ToBytes(), SocketFlags.None, from, stop.Token);
            }
            catch (SlpFormatException ex)
            {
                Log?.Invoke($"Unreadable packet from {from}: {ex.Message}");
            }
            catch (Exception ex) when (ex is SocketException or OperationCanceledException or ObjectDisposedException)
            {
            }
        }
    }

    SlpMessage? Answer(SlpMessage request, string ip)
    {
        switch (request.Function)
        {
            case SlpFunction.ServiceTypeRequest:
            {
                var body = SlpPackets.ReadServiceTypeRequest(request);
                if (!InScope(body.Scopes) || body.PreviousResponders.Split(',').Contains(ip))
                    return null;
                Log?.Invoke($"Service types asked ({(request.Flags.HasFlag(SlpFlags.RequestMulticast) ? "multicast" : "unicast")})");
                return SlpPackets.ServiceTypeReply(request.Xid, ServiceTypes, language: request.LanguageTag);
            }
            case SlpFunction.AttributeRequest:
            {
                var body = SlpPackets.ReadAttributeRequest(request);
                if (!InScope(body.Scopes))
                    return null;
                string url = body.UrlOrType.ToLowerInvariant();
                IReadOnlyList<SlpAttribute>? attributes;
                lock (gate)
                {
                    attributes = options.Model is SimulatedModel.Workshop or SimulatedModel.Opps ? OtherAttributes(url, ip)
                        : url.Contains("bmw-vci") ? VciAttributes(ip)
                        : url.Contains("ivm.") ? IvmAttributes(ip)
                        : null;
                }
                // Unknown service: no answer to a multicast, an empty list to a direct question
                if (attributes == null && request.Flags.HasFlag(SlpFlags.RequestMulticast))
                    return null;
                // The ICOM Next sends bmw-vci without commas between the attributes (seen on a real device, 2026-12-08)
                string separator = url.Contains("bmw-vci") && options.Model == SimulatedModel.IcomNext ? "" : ",";
                return SlpPackets.AttributeReply(request.Xid, SlpAttributes.Format(attributes ?? [], separator), language: request.LanguageTag);
            }
            default:
                return null;
        }
    }

    static bool InScope(string scopes) =>
        scopes.Length == 0 || scopes.Split(',').Any(s => s.Trim().Equals(SlpPackets.DefaultScope, StringComparison.OrdinalIgnoreCase));

    async Task HttpLoop()
    {
        while (!stop.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await http.AcceptTcpClientAsync(stop.Token);
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or SocketException)
            {
                return;
            }
            _ = Task.Run(() => ServeAsync(client));
        }
    }

    async Task ServeAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                var stream = client.GetStream();
                stream.ReadTimeout = 10000;
                var (path, body) = await ReadRequestAsync(stream);
                string clientIp = ((IPEndPoint)client.Client.RemoteEndPoint!).Address.ToString();
                var (status, text) = HandleNvm(path, body, clientIp);
                byte[] payload = Encoding.UTF8.GetBytes(text);
                string head = $"HTTP/1.1 {status} {(status == 200 ? "OK" : status == 404 ? "Not Found" : "Internal Server Error")}\r\n" +
                              $"Content-Type: text/xml; charset=utf-8\r\nContent-Length: {payload.Length}\r\nConnection: close\r\n\r\n";
                await stream.WriteAsync(Encoding.ASCII.GetBytes(head));
                await stream.WriteAsync(payload);
            }
            catch (Exception ex) when (ex is IOException or SocketException or InvalidDataException)
            {
                Log?.Invoke($"HTTP: {ex.Message}");
            }
        }
    }

    (int Status, string Body) HandleNvm(string path, string body, string clientIp)
    {
        string? function = Regex.Match(body, "name=\"FunctionName\"\\r\\n(?:[^\\r\\n]+\\r\\n)*\\r\\n(?<v>[^\\r\\n]+)").Groups["v"].Value is { Length: > 0 } f ? f : null;
        string? filePart = Regex.Match(body, "name=\"(?<v>com\\.nubix\\.nvm\\.commands\\.\\w+)\"").Groups["v"].Value is { Length: > 0 } p ? p : null;
        string? owner = Regex.Match(body, "<var name='DeviceOwner'><string>(?<v>[^<]*)</string>").Groups["v"].Value is { Length: > 0 } o ? o : null;
        LastRequest = new NvmRequest(path, function, filePart, owner, clientIp);

        // Case-sensitive like the real ICOM Next, which answers 404 on the /nVM of its own NvmUrl
        if (path != "/nVm")
            return (404, "");
        lock (gate)
        {
            switch (function)
            {
                case "nvmAllocateDevice" when IsAllocated:
                    Log?.Invoke($"Reserve refused: already reserved by {Owner}");
                    return (500, Result("ERROR", $"Device is allocated by {Owner}"));
                case "nvmAllocateDevice":
                    IsAllocated = true;
                    Owner = owner ?? "EXPERT";
                    Log?.Invoke($"Reserved by {Owner} from {clientIp}");
                    return (200, Result("OK", null));
                case "nvmReleaseDevice" when IsAllocated && !string.Equals(Owner, owner, StringComparison.Ordinal):
                    Log?.Invoke($"Release refused: reserved by {Owner}, asked by {owner}");
                    return (500, Result("ERROR", $"Device is allocated by {Owner}"));
                case "nvmReleaseDevice":
                    IsAllocated = false;
                    Owner = null;
                    Log?.Invoke($"Released from {clientIp}");
                    return (200, Result("OK", null));
                default:
                    return (500, Result("ERROR", $"Unknown function {function}"));
            }
        }
    }

    static string Result(string state, string? message) =>
        "<?xml version='1.0'?><wddxPacket version='1.0'><header/><data><struct>" +
        $"<var name='Result'><string>{state}</string></var>" +
        (message == null ? "" : $"<var name='Message'><string>{message}</string></var>") +
        "</struct></data></wddxPacket>";

    static async Task<(string Path, string Body)> ReadRequestAsync(NetworkStream stream)
    {
        var buffer = new MemoryStream();
        var chunk = new byte[8192];
        int headerEnd = -1;
        while (headerEnd < 0)
        {
            int read = await stream.ReadAsync(chunk);
            if (read == 0)
                throw new InvalidDataException("Connection closed before the headers ended");
            buffer.Write(chunk, 0, read);
            headerEnd = IndexOf(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), "\r\n\r\n"u8);
            if (buffer.Length > 65536)
                throw new InvalidDataException("Headers too long");
        }
        string headers = Encoding.ASCII.GetString(buffer.GetBuffer(), 0, headerEnd);
        string path = headers.Split("\r\n")[0].Split(' ') is [_, var p, ..] ? p : "/";
        int length = Regex.Match(headers, @"(?im)^Content-Length:\s*(\d+)") is { Success: true } m ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        int bodyStart = headerEnd + 4;
        while (buffer.Length - bodyStart < length)
        {
            int read = await stream.ReadAsync(chunk);
            if (read == 0)
                break;
            buffer.Write(chunk, 0, read);
        }
        string body = Encoding.Latin1.GetString(buffer.GetBuffer(), bodyStart, (int)buffer.Length - bodyStart);
        return (path, body);
    }

    static int IndexOf(ReadOnlySpan<byte> data, ReadOnlySpan<byte> value) => data.IndexOf(value);

    public void Dispose()
    {
        stop.Cancel();
        udp.Dispose();
        http.Stop();
        stop.Dispose();
    }
}
