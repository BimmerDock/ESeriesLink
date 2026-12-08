using ESeriesLink.Core.Icom;
using ESeriesLink.Localization;
using ESeriesLink.Mvvm;
using ESeriesLink.Services;

namespace ESeriesLink.ViewModels;

/// <summary>
/// A device on the network that answers SLP but is not an ICOM: an SSS server, an OPS / OPPS interface, a Radiohead,
/// a PC's remote desktop… Only shown, like in the ITool Radar: none of them can be reserved.
/// </summary>
public sealed class OtherDeviceViewModel : ObservableObject
{
    readonly LinkService link;
    bool showDetails;

    public OtherDeviceViewModel(IcomDevice device, LinkService link)
    {
        Device = device;
        this.link = link;
        Log.Info($"Other SLP device at {device.Address}: {string.Join(", ", device.Services.Select(s => s.Type))}");
    }

    public IcomDevice Device { get; }

    /// <summary>The kind of its most telling service (an interface before a server before a PC service).</summary>
    public ServiceKind Kind => Device.Services.Select(s => ServiceCatalog.KindOf(s.Type)).OrderBy(ServiceCatalog.Rank).FirstOrDefault();

    public bool IsInterface => ServiceCatalog.IsInterface(Kind);

    public string Title
    {
        get
        {
            var main = Device.Services.OrderBy(s => ServiceCatalog.Rank(ServiceCatalog.KindOf(s.Type))).First();
            string name = NameOf(main.Type);
            return Device.Serial is { } serial ? $"{name} {serial}" : name;
        }
    }

    /// <summary>"192.168.1.20 · SSH · VNC remote desktop": its address and the services it offers besides the one in the title.</summary>
    public string Subtitle => string.Join(" · ", new[] { Device.Address.ToString() }.Concat(
        Device.Services.OrderBy(s => ServiceCatalog.Rank(ServiceCatalog.KindOf(s.Type))).Select(s => NameOf(s.Type)).Distinct().Skip(1)));

    public bool IsResponding => link.IsResponding(Device);

    /// <summary>For sorting: interfaces first, then by address.</summary>
    public string SortKey => $"{ServiceCatalog.Rank(Kind)}|{string.Join(".", Device.Address.GetAddressBytes().Select(b => b.ToString("000")))}";

    public IReadOnlyList<ServiceGroup> Services => Device.Services
        .OrderBy(s => ServiceCatalog.Rank(ServiceCatalog.KindOf(s.Type)))
        .Select(s => new ServiceGroup(s.FullType, s.Address.ToString(),
            s.Attributes.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).Select(a => new AttributeRow(a.Name, a.Value ?? "")).ToList()))
        .ToList();

    public bool ShowDetails
    {
        get => showDetails;
        set => SetProperty(ref showDetails, value);
    }

    /// <summary>A readable name of a service type; an unknown one keeps its own name.</summary>
    public static string NameOf(string type) => ServiceCatalog.KindOf(type) is var kind and not ServiceKind.Unknown
        ? Loc.T("Other.Kind." + kind)
        : type;

    public void Refresh() => OnPropertyChanged(string.Empty);
}
