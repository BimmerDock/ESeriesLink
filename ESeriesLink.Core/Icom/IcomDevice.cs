using System.Globalization;
using System.Net;
using ESeriesLink.Core.Net;
using ESeriesLink.Core.Slp;

namespace ESeriesLink.Core.Icom;

/// <summary>Whether the ICOM is reserved, as its nVM service reports it.</summary>
public enum AllocationState
{
    /// <summary>No nVM service seen (yet): it cannot be reserved through this app.</summary>
    Unknown,
    Free,
    Reserved,
}

/// <summary>How a voltage looks for diagnosis and coding.</summary>
public enum VoltageLevel
{
    /// <summary>Not reported.</summary>
    Unknown,
    /// <summary>Practically zero: nothing connected (KL30) or ignition off (KL15).</summary>
    Off,
    Good,
    /// <summary>Coding is risky; programming needs a charger.</summary>
    Low,
    /// <summary>Do not code or program.</summary>
    Critical,
}

/// <summary>A diagnostic channel the ICOM opens for EDIABAS (VciChannel1 = EDIABAS:ICOM0000001:6801).</summary>
public sealed record VciChannel(int Index, string Protocol, string Host, int? Port);

/// <summary>The SLP attribute names the ICOM uses (case is ignored when they are read).</summary>
public static class IcomAttributes
{
    public const string DevType = "DevType";
    public const string DevClass = "DevClass";
    public const string DevId = "DevId";
    public const string Serial = "Serial";
    public const string Description = "description";
    public const string FirmwareRev = "FirmwareRev";
    public const string IsAllocated = "IsAllocated";
    public const string NvmUrl = "NvmUrl";
    public const string VciChannels = "VciChannels";
    public const string IfhProtocol = "IfhProtocol";
    public const string MacAddress = "MacAddress";
    public const string WlanMacAddress = "WLANMacAddress";
    public const string IpAddress = "IpAddress";
    public const string Netmask = "Netmask";
    public const string AssignedColor = "AssignedColor";
    public const string Vin = "VIN";
    public const string Kl30Voltage = "Kl30Voltage";
    public const string Kl15Voltage = "Kl15Voltage";
    public const string Kl15Trigger = "Kl15Trigger";
    public const string DoIp = "DoIP";
    public const string Gateway = "Gateway";
    public const string Diag = "Diag";
    public const string ImageVersionBoot = "ImageVersionBoot";
    public const string ImageVersionApplication = "ImageVersionApplication";
    public const string ImageVersionPackage = "ImageVersionPackage";
    public const string UpdateFlagApplication = "UpdateFlagApplication";
    public const string NetworkType = "NetworkType";
    public const string SignalStrength = "SignalStrength";
    public const string State = "State";
    public const string Owner = "Owner";
}

/// <summary>The latest answer of one SLP service of a device.</summary>
public sealed class IcomService
{
    public IcomService(SlpServiceReport report) => Update(report);

    /// <summary>E.g. "bmw-vci", "ivm.connector", "ivm.agent".</summary>
    public string Type { get; private set; } = "";

    public string FullType { get; private set; } = "";

    public IPAddress Address { get; private set; } = IPAddress.None;

    public LocalAddress? Via { get; private set; }

    public DateTimeOffset LastSeen { get; private set; }

    public IReadOnlyList<SlpAttribute> Attributes { get; private set; } = [];

    /// <summary>The attribute list as it came on the wire, for the diagnostic report.</summary>
    public string? RawAttributeList { get; private set; }

    /// <summary>The nVM service of the VCI agent: the one that can be reserved.</summary>
    public bool IsVci => Type.Equals("bmw-vci", StringComparison.OrdinalIgnoreCase);

    /// <summary>The iVM service: live data (VIN, voltages, firmware). "ivm.agent" on the old ICOM, "ivm.connector" on the ICOM Next.</summary>
    public bool IsIvm => Type.StartsWith("ivm.", StringComparison.OrdinalIgnoreCase);

    public string? Get(string name) =>
        Attributes.FirstOrDefault(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Value;

    internal void Update(SlpServiceReport report)
    {
        Type = report.ShortType;
        FullType = report.ServiceType;
        Address = report.Address;
        Via = report.Via ?? Via;
        LastSeen = report.Seen;
        Attributes = report.Attributes;
        RawAttributeList = report.RawAttributeList ?? RawAttributeList;
    }
}

/// <summary>
/// One ICOM (or another device that offers SLP services), with every service it answered for. The ICOM offers two:
/// <c>bmw-vci</c> (nVM: reservation, channels) and <c>ivm.connector</c> / <c>ivm.agent</c> (iVM: VIN, voltages, firmware).
/// </summary>
public sealed class IcomDevice
{
    public const double LowVoltage = 12.5;
    public const double CriticalVoltage = 12.0;
    public const double OffVoltage = 3.0;

    readonly Dictionary<string, IcomService> services = new(StringComparer.OrdinalIgnoreCase);

    internal IcomDevice(string key) => Key = key;

    /// <summary>What identifies the device across IP changes: its MAC address, else its IP.</summary>
    public string Key { get; }

    public IReadOnlyCollection<IcomService> Services => services.Values;

    public IcomService? Vci => services.Values.FirstOrDefault(s => s.IsVci);

    public IcomService? Ivm => services.Values.FirstOrDefault(s => s.IsIvm);

    /// <summary>True when one of its services is an ICOM service (not an SSS, a PC, an OPPS…).</summary>
    public bool IsIcom => Vci != null || Ivm != null
        || Get(IcomAttributes.DevType)?.StartsWith("ICOM", StringComparison.OrdinalIgnoreCase) == true;

    public DateTimeOffset LastSeen => services.Values.Max(s => s.LastSeen);

    public DateTimeOffset FirstSeen { get; internal set; }

    public IPAddress Address => (Vci ?? Ivm ?? services.Values.First()).Address;

    public LocalAddress? Via => (Vci ?? Ivm ?? services.Values.First()).Via ?? services.Values.Select(s => s.Via).FirstOrDefault(v => v != null);

    /// <summary>"ICOM-Next", "ICOM"…; null when not reported.</summary>
    public string? DeviceType => Get(IcomAttributes.DevType);

    /// <summary>A readable model name: "ICOM Next", "ICOM", or the service type for other devices.</summary>
    public string DisplayName => DeviceType is { } type ? type.Replace('-', ' ') : IsIcom ? "ICOM" : services.Values.First().Type;

    /// <summary>The serial number, which is also its host name: ICOM0000001.</summary>
    public string? Serial => Get(IcomAttributes.Serial) ?? Get(IcomAttributes.DevId) ?? Channels.FirstOrDefault()?.Host;

    public string? Description => Get(IcomAttributes.Description);

    public string? MacAddress => Get(IcomAttributes.MacAddress);

    public string? WlanMacAddress => Get(IcomAttributes.WlanMacAddress);

    public string? FirmwareRevision => Get(IcomAttributes.FirmwareRev);

    public string? ImageBoot => Get(IcomAttributes.ImageVersionBoot);

    public string? ImageApplication => Get(IcomAttributes.ImageVersionApplication);

    public string? ImagePackage => Get(IcomAttributes.ImageVersionPackage);

    /// <summary>The result of the last firmware update ("Success").</summary>
    public string? UpdateResult => Get(IcomAttributes.UpdateFlagApplication);

    public string? IfhProtocol => Get(IcomAttributes.IfhProtocol);

    public AllocationState Allocation => Vci?.Get(IcomAttributes.IsAllocated)?.Trim() switch
    {
        "1" or "true" or "TRUE" or "True" => AllocationState.Reserved,
        "0" or "false" or "FALSE" or "False" => AllocationState.Free,
        _ => AllocationState.Unknown,
    };

    /// <summary>The VIN of the connected car; null when none is reported (or it is empty / all zeros).</summary>
    /// <summary>
    /// Who holds the reservation, from the vehicle service of the ICOM Next: <c>EXPERT</c> for the ITool Radar and this
    /// app, another name for ISTA or E-Sys; empty while free. Null when not reported (the original ICOM).
    /// </summary>
    public string? ReservationOwner => Ivm?.Get(IcomAttributes.Owner)?.Trim() is { Length: > 0 } owner ? owner : null;

    public string? Vin => Get(IcomAttributes.Vin) is { } vin && vin.Trim() is { Length: > 0 } v && v.Any(c => c != '0') ? v : null;

    /// <summary>Battery voltage (KL30) in volts; reported in millivolts.</summary>
    public double? Kl30Voltage => Millivolts(IcomAttributes.Kl30Voltage);

    /// <summary>Ignition voltage (KL15) in volts.</summary>
    public double? Kl15Voltage => Millivolts(IcomAttributes.Kl15Voltage);

    public VoltageLevel BatteryLevel => Classify(Kl30Voltage);

    public VoltageLevel IgnitionLevel => Classify(Kl15Voltage);

    /// <summary>"Yes"/"No" as the ICOM reports whether DoIP (ethernet diagnosis of the G series) is used.</summary>
    public bool? DoIp => Get(IcomAttributes.DoIp)?.Trim().ToLowerInvariant() switch
    {
        "yes" or "true" or "1" => true,
        "no" or "false" or "0" => false,
        _ => null,
    };

    /// <summary>The diagnostic address of the car's gateway, as reported (0x10).</summary>
    public string? VehicleGateway => Get(IcomAttributes.Gateway);

    public IPAddress? Netmask => Get(IcomAttributes.Netmask) is { } text
        && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            ? new IPAddress([(byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value])
            : null;

    /// <summary>The EDIABAS channels of the nVM service (VciChannel1, VciChannel2…).</summary>
    public IReadOnlyList<VciChannel> Channels
    {
        get
        {
            var result = new List<VciChannel>();
            foreach (var attribute in Vci?.Attributes ?? [])
            {
                if (!attribute.Name.StartsWith("VciChannel", StringComparison.OrdinalIgnoreCase) || attribute.Value == null
                    || !int.TryParse(attribute.Name.AsSpan(10), NumberStyles.Integer, CultureInfo.InvariantCulture, out int index))
                    continue;
                string[] parts = attribute.Value.Split(':');
                int? port = parts.Length > 2 && int.TryParse(parts[^1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int p) ? p : null;
                result.Add(new VciChannel(index, parts[0], parts.Length > 1 ? parts[1] : "", port));
            }
            return result.OrderBy(c => c.Index).ToList();
        }
    }

    /// <summary>
    /// The nVM reservation endpoint: <c>http://&lt;IP&gt;:5302/nVm</c>, with the port the ICOM reports.
    /// </summary>
    /// <remarks>
    /// The ICOM reports it as <c>//ICOM0000001:5302/nVM</c>, but neither its host name (it does not resolve on a workshop PC)
    /// nor its path can be used: the ICOM Next answers 404 on <c>/nVM</c> and serves the nVM on <c>/nVm</c>, the path of
    /// the ITool Radar (tried on a real ICOM Next, 2026-12-08).
    /// </remarks>
    public const string NvmPath = "/nVm";

    public Uri NvmEndpoint
    {
        get
        {
            int port = 5302;
            if (Vci?.Get(IcomAttributes.NvmUrl) is { } url)
            {
                string rest = url.TrimStart('/');
                int slash = rest.IndexOf('/');
                string hostPort = slash < 0 ? rest : rest[..slash];
                int colon = hostPort.LastIndexOf(':');
                if (colon >= 0 && int.TryParse(hostPort.AsSpan(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int p))
                    port = p;
            }
            return new UriBuilder(Uri.UriSchemeHttp, Address.ToString(), port, NvmPath).Uri;
        }
    }

    /// <summary>An attribute of any service (the nVM one first).</summary>
    public string? Get(string name) =>
        Vci?.Get(name) ?? Ivm?.Get(name) ?? services.Values.Select(s => s.Get(name)).FirstOrDefault(v => v != null);

    public static VoltageLevel Classify(double? volts) => volts switch
    {
        null => VoltageLevel.Unknown,
        < OffVoltage => VoltageLevel.Off,
        < CriticalVoltage => VoltageLevel.Critical,
        < LowVoltage => VoltageLevel.Low,
        _ => VoltageLevel.Good,
    };

    double? Millivolts(string name) =>
        Get(name) is { } text && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double mv) ? mv / 1000.0 : null;

    internal void Apply(SlpServiceReport report)
    {
        if (services.TryGetValue(report.ShortType, out var service))
            service.Update(report);
        else
            services[report.ShortType] = new IcomService(report);
    }

    /// <summary>The device a report belongs to: by MAC address when it has one, else by IP.</summary>
    internal static string KeyOf(SlpServiceReport report) =>
        report.Attributes.FirstOrDefault(a => a.Name.Equals(IcomAttributes.MacAddress, StringComparison.OrdinalIgnoreCase))?.Value is { Length: > 0 } mac
            ? "mac:" + mac.Trim().ToLowerInvariant().Replace('-', ':')
            : "ip:" + report.Address;
}
