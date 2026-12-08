using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using ESeriesLink.Core.Net;

namespace ESeriesLink.Core.Slp;

/// <summary>A service an SLP agent answered for: its type, the agent's address and the service's attributes.</summary>
/// <param name="ServiceType">As the agent reported it, e.g. "service:bmw-vci".</param>
/// <param name="Via">The adapter of this PC the answer came in on; null for the shared unicast socket.</param>
public sealed record SlpServiceReport(string ServiceType, IPAddress Address, LocalAddress? Via, IReadOnlyList<SlpAttribute> Attributes,
    DateTimeOffset Seen)
{
    /// <summary>The type without the "service:" prefix, e.g. "bmw-vci".</summary>
    public string ShortType => ServiceType.StartsWith("service:", StringComparison.OrdinalIgnoreCase) ? ServiceType[8..] : ServiceType;

    /// <summary>The attribute list as it came on the wire, for diagnostics.</summary>
    public string? RawAttributeList { get; init; }
}

public sealed class SlpClientOptions
{
    /// <summary>The port the agents listen on (427; tests use another one).</summary>
    public int AgentPort { get; init; } = SlpPackets.Port;

    public IPAddress MulticastGroup { get; init; } = IPAddress.Parse(SlpPackets.MulticastAddress);

    public string Scope { get; init; } = SlpPackets.DefaultScope;

    /// <summary>Also send the search to the subnet's broadcast address (agents without multicast still answer).</summary>
    public bool UseBroadcast { get; init; } = true;

    /// <summary>Send multicast and broadcast searches; false: only the unicast targets are asked (tests).</summary>
    public bool UseMulticast { get; init; } = true;

    /// <summary>Which adapters to search on; null: all of them.</summary>
    public Func<LocalAddress, bool>? AdapterFilter { get; init; }

    /// <summary>How long a search waits for answers before its XID is forgotten.</summary>
    public TimeSpan RequestLifetime { get; init; } = TimeSpan.FromSeconds(6);
}

/// <summary>
/// Finds SLP services the way the ITool Radar does: a Service Type Request by multicast (and broadcast) on every adapter,
/// then, for every type an agent offers, an Attribute Request for that type straight to the agent. The ICOM answers with
/// its attributes (state, VIN, voltages…). Searches are sent with <see cref="Probe"/>, typically every 1.5 seconds.
/// Answers arrive on background threads through <see cref="ServiceSeen"/>.
/// </summary>
public sealed class SlpClient : IDisposable
{
    enum RequestKind { ServiceTypes, Attributes }

    sealed record Pending(RequestKind Kind, string? ServiceType, DateTimeOffset Sent);

    sealed class Endpoint(Socket socket, LocalAddress? local)
    {
        public Socket Socket { get; } = socket;
        public LocalAddress? Local { get; } = local;
    }

    // SIO_UDP_CONNRESET: without it an ICMP "port unreachable" breaks the next receive on Windows
    const int SioUdpConnReset = -1744830452;

    readonly SlpClientOptions options;
    readonly CancellationTokenSource stop = new();
    readonly ConcurrentDictionary<ushort, Pending> pending = new();
    readonly Dictionary<string, Endpoint> endpoints = new(StringComparer.Ordinal);
    readonly object gate = new();
    readonly Endpoint unicast;
    int nextXid = Random.Shared.Next(1, 0xFFFF);
    bool disposed;

    public SlpClient(SlpClientOptions? options = null)
    {
        this.options = options ?? new SlpClientOptions();
        unicast = Open(null);
        RefreshAdapters();
    }

    /// <summary>A service answered. Raised on a background thread.</summary>
    public event Action<SlpServiceReport>? ServiceSeen;

    /// <summary>Diagnostic lines (sent and received packets, errors). Raised on any thread.</summary>
    public event Action<string>? Trace;

    /// <summary>The adapters searched on.</summary>
    public IReadOnlyList<LocalAddress> Adapters
    {
        get
        {
            lock (gate)
                return endpoints.Values.Select(e => e.Local!).ToList();
        }
    }

    /// <summary>Opens a socket for every new adapter address and closes those whose address is gone.</summary>
    public void RefreshAdapters()
    {
        if (!options.UseMulticast)
            return;
        var current = NetworkAdapters.GetAddresses().Where(a => options.AdapterFilter?.Invoke(a) ?? true).ToList();
        lock (gate)
        {
            foreach (var key in endpoints.Keys.Where(k => current.All(a => Key(a) != k)).ToList())
            {
                Trace?.Invoke($"Adapter gone: {endpoints[key].Local}");
                endpoints[key].Socket.Dispose();
                endpoints.Remove(key);
            }
            foreach (var address in current)
            {
                if (endpoints.ContainsKey(Key(address)))
                    continue;
                try
                {
                    endpoints[Key(address)] = Open(address);
                    Trace?.Invoke($"Searching on {address}");
                }
                catch (SocketException ex)
                {
                    Trace?.Invoke($"Cannot search on {address}: {ex.Message}");
                }
            }
        }
    }

    /// <summary>Sends one search round: multicast / broadcast on every adapter, unicast to <paramref name="targets"/>.</summary>
    public void Probe(IEnumerable<IPAddress>? targets = null)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ForgetOldRequests();
        if (options.UseMulticast)
        {
            List<Endpoint> list;
            lock (gate)
                list = endpoints.Values.ToList();
            foreach (var endpoint in list)
            {
                Send(endpoint, SlpPackets.ServiceTypeRequest(NewXid(RequestKind.ServiceTypes, null), multicast: true, options.Scope),
                    options.MulticastGroup);
                if (options.UseBroadcast && endpoint.Local is { } local && !local.Broadcast.Equals(local.Address))
                    Send(endpoint, SlpPackets.ServiceTypeRequest(NewXid(RequestKind.ServiceTypes, null), multicast: true, options.Scope),
                        local.Broadcast);
            }
        }
        foreach (var target in targets ?? [])
            Send(EndpointFor(target), SlpPackets.ServiceTypeRequest(NewXid(RequestKind.ServiceTypes, null), multicast: false, options.Scope), target);
    }

    /// <summary>Asks an agent for the attributes of one service type straight away (e.g. after a reservation).</summary>
    public void QueryAttributes(IPAddress target, string serviceType)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        Send(EndpointFor(target), SlpPackets.AttributeRequest(NewXid(RequestKind.Attributes, serviceType), serviceType, false, options.Scope), target);
    }

    Endpoint EndpointFor(IPAddress target)
    {
        lock (gate)
            return endpoints.Values.FirstOrDefault(e => e.Local!.Contains(target)) ?? unicast;
    }

    Endpoint Open(LocalAddress? local)
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        try
        {
            if (OperatingSystem.IsWindows())
                socket.IOControl(SioUdpConnReset, [0, 0, 0, 0], null);
            socket.EnableBroadcast = true;
            socket.Bind(new IPEndPoint(local?.Address ?? IPAddress.Any, 0));
            if (local != null)
            {
                socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastInterface, local.Address.GetAddressBytes());
                socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastTimeToLive, 8);
            }
        }
        catch
        {
            socket.Dispose();
            throw;
        }
        var endpoint = new Endpoint(socket, local);
        _ = Task.Run(() => ReceiveLoop(endpoint));
        return endpoint;
    }

    ushort NewXid(RequestKind kind, string? serviceType)
    {
        ushort xid;
        do
            xid = (ushort)(Interlocked.Increment(ref nextXid) & 0xFFFF);
        while (xid == 0);
        pending[xid] = new Pending(kind, serviceType, DateTimeOffset.UtcNow);
        return xid;
    }

    void ForgetOldRequests()
    {
        var limit = DateTimeOffset.UtcNow - options.RequestLifetime;
        foreach (var (xid, request) in pending)
        {
            if (request.Sent < limit)
                pending.TryRemove(xid, out _);
        }
    }

    void Send(Endpoint endpoint, SlpMessage message, IPAddress target)
    {
        try
        {
            endpoint.Socket.SendTo(message.ToBytes(), new IPEndPoint(target, options.AgentPort));
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
        {
            Trace?.Invoke($"{message.Function} to {target} via {endpoint.Local?.ToString() ?? "any"} failed: {ex.Message}");
        }
    }

    async Task ReceiveLoop(Endpoint endpoint)
    {
        var buffer = new byte[65536];
        while (!stop.IsCancellationRequested)
        {
            SocketReceiveFromResult result;
            try
            {
                result = await endpoint.Socket.ReceiveFromAsync(buffer, SocketFlags.None, new IPEndPoint(IPAddress.Any, 0), stop.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (SocketException ex) when (ex.SocketErrorCode is SocketError.ConnectionReset or SocketError.MessageSize)
            {
                continue;
            }
            catch (SocketException ex)
            {
                Trace?.Invoke($"Receive on {endpoint.Local?.ToString() ?? "any"} stopped: {ex.Message}");
                return;
            }

            var from = (IPEndPoint)result.RemoteEndPoint;
            try
            {
                Handle(endpoint, from, SlpMessage.Parse(buffer.AsSpan(0, result.ReceivedBytes)));
            }
            catch (SlpFormatException ex)
            {
                Trace?.Invoke($"Unreadable packet from {from}: {ex.Message}");
            }
        }
    }

    void Handle(Endpoint endpoint, IPEndPoint from, SlpMessage message)
    {
        if (!pending.TryGetValue(message.Xid, out var request))
            return;
        switch (message.Function)
        {
            case SlpFunction.ServiceTypeReply when request.Kind == RequestKind.ServiceTypes:
            {
                var reply = SlpPackets.ReadServiceTypeReply(message);
                if (reply.Error != 0)
                {
                    Trace?.Invoke($"{from.Address}: service types error {reply.Error}");
                    return;
                }
                foreach (string type in reply.Types)
                    Send(endpoint, SlpPackets.AttributeRequest(NewXid(RequestKind.Attributes, type), type, false, options.Scope), from.Address);
                break;
            }
            case SlpFunction.AttributeReply when request.Kind == RequestKind.Attributes:
            {
                pending.TryRemove(message.Xid, out _);
                var reply = SlpPackets.ReadAttributeReply(message);
                if (reply.Error != 0)
                {
                    Trace?.Invoke($"{from.Address}: attributes of {request.ServiceType} error {reply.Error}");
                    return;
                }
                var report = new SlpServiceReport(request.ServiceType!, from.Address, endpoint.Local,
                    SlpAttributes.Parse(reply.AttributeList), DateTimeOffset.UtcNow) { RawAttributeList = reply.AttributeList };
                ServiceSeen?.Invoke(report);
                break;
            }
        }
    }

    static string Key(LocalAddress address) => $"{address.AdapterId}|{address.Address}";

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        stop.Cancel();
        lock (gate)
        {
            foreach (var endpoint in endpoints.Values)
                endpoint.Socket.Dispose();
            endpoints.Clear();
        }
        unicast.Socket.Dispose();
        stop.Dispose();
    }
}
