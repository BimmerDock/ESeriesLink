using System.Net;
using System.Net.NetworkInformation;
using System.Windows.Threading;
using ESeriesLink.Core.Icom;
using ESeriesLink.Core.Net;
using ESeriesLink.Core.Nvm;
using ESeriesLink.Core.Slp;

namespace ESeriesLink.Services;

/// <summary>
/// The search (an SLP round every 1.5 s, like the ITool Radar) and the reservations. Everything it raises and every
/// method is on the UI thread; the sockets' callbacks are moved there.
/// </summary>
public sealed class LinkService : IDisposable
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(1.5);

    readonly Dispatcher dispatcher;
    readonly SlpClient slp;
    readonly NvmClient nvm = new();
    readonly DispatcherTimer timer;
    readonly DispatcherTimer adapterChange;
    /// <summary>When this app last reserved a device: an SLP answer on its way before that still says "free".</summary>
    readonly Dictionary<string, DateTimeOffset> reservedAt = [];
    readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> rawLogged = [];
    bool searching = true;

    public LinkService(Dispatcher dispatcher)
    {
        this.dispatcher = dispatcher;
        slp = new SlpClient(new SlpClientOptions
        {
            // Read every time the adapters are refreshed, so the setting needs no restart
            AdapterFilter = a => AppSettings.Current.SearchVirtualAdapters || !a.IsVirtual,
        });
        slp.ServiceSeen += report => dispatcher.BeginInvoke(() => OnServiceSeen(report));
        slp.Trace += line => Log.Info("SLP: " + line);

        // This constructor starts the timers: they run only from Start() / a network change on
        timer = new DispatcherTimer(Interval, DispatcherPriority.Background, (_, _) => Round(), dispatcher);
        timer.Stop();
        // Windows raises several address changes for one cable plugged in: one refresh after they settle
        adapterChange = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (_, _) =>
        {
            adapterChange!.Stop();
            RefreshAdapters();
        }, dispatcher);
        adapterChange.Stop();
        NetworkChange.NetworkAddressChanged += OnNetworkAddressChanged;
        Ediabas = new EdiabasSync(this);
        Commands = new CommandServer(this, dispatcher);
        State = new StatePublisher(this);
    }

    /// <summary>The command pipe: the other BimmerDock apps reserve and release through it.</summary>
    public CommandServer Commands { get; }

    /// <summary>The state file for the other BimmerDock apps.</summary>
    public StatePublisher State { get; }

    public IcomDirectory Directory { get; } = new();

    /// <summary>Keeps the E-series EDIABAS pointed at the ICOM reserved here.</summary>
    public EdiabasSync Ediabas { get; }

    public ActivityLog Activity { get; } = new();

    /// <summary>Raised after every search round (devices that went silent are shown so).</summary>
    public event Action? RoundDone;

    /// <summary>The adapters changed (cable plugged in, address received, setting changed).</summary>
    public event Action? AdaptersChanged;

    /// <summary>Raised when a device became ours or stopped being ours.</summary>
    public event Action<IcomDevice>? OwnershipChanged;

    /// <summary>The adapters searched on.</summary>
    public IReadOnlyList<LocalAddress> Adapters => slp.Adapters;

    public DateTimeOffset? LastRound { get; private set; }

    public bool IsSearching
    {
        get => searching;
        set
        {
            if (searching == value)
                return;
            searching = value;
            if (value)
            {
                timer.Start();
                Round();
            }
            else
            {
                timer.Stop();
            }
            Activity.Add(Ui.ItemStatus.Info, Localization.Loc.T(value ? "Activity.SearchResumed" : "Activity.SearchPaused"));
        }
    }

    public void Start()
    {
        Activity.Add(Ui.ItemStatus.Info, Localization.Loc.T("Activity.Started", string.Join(", ", Adapters.Select(a => a.ToString()))));
        timer.Start();
        Round();
    }

    /// <summary>One search round now (also after the manual addresses changed).</summary>
    public void Round()
    {
        if (!searching)
            return;
        try
        {
            slp.Probe(ManualTargets());
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        LastRound = DateTimeOffset.UtcNow;
        Directory.Expire(DateTimeOffset.UtcNow);
        RoundDone?.Invoke();
    }

    public void RefreshAdapters()
    {
        var before = Adapters.Select(a => a.ToString()).ToHashSet();
        slp.RefreshAdapters();
        var after = Adapters.Select(a => a.ToString()).ToHashSet();
        foreach (var gone in before.Except(after))
            Activity.Add(Ui.ItemStatus.Info, Localization.Loc.T("Activity.AdapterGone", gone));
        foreach (var added in after.Except(before))
            Activity.Add(Ui.ItemStatus.Info, Localization.Loc.T("Activity.AdapterAdded", added));
        AdaptersChanged?.Invoke();
        Round();
    }

    public bool IsResponding(IcomDevice device) => Directory.IsResponding(device, DateTimeOffset.UtcNow);

    public bool IsOwn(IcomDevice device) => AppSettings.Current.OwnReservations.Contains(device.Key);

    public async Task<NvmResult> ReserveAsync(IcomDevice device)
    {
        string name = Describe(device);
        Activity.Add(Ui.ItemStatus.Info, Localization.Loc.T("Activity.Reserving", name, device.NvmEndpoint));
        var result = await nvm.ReserveAsync(device.NvmEndpoint);
        if (result.Success)
        {
            reservedAt[device.Key] = DateTimeOffset.UtcNow;
            // Logged first: what follows from it (EDIABAS set to this ICOM) comes after it in the activity log
            Activity.Add(Ui.ItemStatus.Ok, Localization.Loc.T("Activity.Reserved", name));
            SetOwn(device, true);
        }
        else
        {
            Activity.Add(Ui.ItemStatus.Error, Localization.Loc.T("Activity.ReserveFailed", name, Reason(result)));
            LogAnswer(result);
        }
        AskAgain(device);
        return result;
    }

    public async Task<NvmResult> ReleaseAsync(IcomDevice device)
    {
        string name = Describe(device);
        Activity.Add(Ui.ItemStatus.Info, Localization.Loc.T("Activity.Releasing", name, device.NvmEndpoint));
        var result = await nvm.ReleaseAsync(device.NvmEndpoint);
        if (result.Success)
        {
            reservedAt.Remove(device.Key);
            Activity.Add(Ui.ItemStatus.Ok, Localization.Loc.T("Activity.Released", name));
            SetOwn(device, false);
        }
        else
        {
            Activity.Add(Ui.ItemStatus.Error, Localization.Loc.T("Activity.ReleaseFailed", name, Reason(result)));
            LogAnswer(result);
        }
        AskAgain(device);
        return result;
    }

    /// <summary>The devices this app reserved that are still reserved and answering, for the question on exit.</summary>
    public IReadOnlyList<IcomDevice> OwnReserved() =>
        Directory.Devices.Where(d => IsOwn(d) && d.Allocation == AllocationState.Reserved && IsResponding(d)).ToList();

    public static string Describe(IcomDevice device) => device.Serial is { } serial ? $"{device.DisplayName} {serial}" : device.DisplayName;

    /// <summary>What the ICOM answered to a failed command, for diagnosing devices that behave differently.</summary>
    static void LogAnswer(NvmResult result)
    {
        if (!string.IsNullOrWhiteSpace(result.Body))
            Log.Info($"nVM answer to {result.Command}: {result.Body.ReplaceLineEndings(" ")}");
    }

    public static string Reason(NvmResult result) =>
        result.StatusCode is { } code
            ? Localization.Loc.T("Activity.Http", code, result.Attempts)
            : Localization.Loc.T("Activity.NoAnswer", result.Error ?? "?", result.Attempts);

    void OnServiceSeen(SlpServiceReport report)
    {
        // The raw list once per service and address and run: the log then shows what a device really sends
        if (report.RawAttributeList is { } raw && rawLogged.TryAdd($"{report.Address}|{report.ServiceType}", 0))
            Log.Info($"SLP: {report.ServiceType} at {report.Address}: {raw}");
        var device = Directory.Apply(report);
        // Free again although we reserved it: released by another program, or the ICOM was restarted
        if (device.Allocation == AllocationState.Free && IsOwn(device)
            && (!reservedAt.TryGetValue(device.Key, out var at) || DateTimeOffset.UtcNow - at > TimeSpan.FromSeconds(5)))
        {
            SetOwn(device, false);
            Activity.Add(Ui.ItemStatus.Warning, Localization.Loc.T("Activity.FreedElsewhere", Describe(device)), notify: true);
        }
        // Remembered as ours, but the ICOM names another owner (ISTA, E-Sys): ours ended (released elsewhere, ICOM
        // restarted, or the app was ended without releasing) and somebody else reserved it since
        else if (device.Allocation == AllocationState.Reserved && IsOwn(device)
            && device.ReservationOwner is { } owner && !owner.Equals(NvmClient.Owner, StringComparison.OrdinalIgnoreCase))
        {
            SetOwn(device, false);
            Activity.Add(Ui.ItemStatus.Warning, Localization.Loc.T("Activity.TakenBy", Describe(device), owner), notify: true);
        }
    }

    void SetOwn(IcomDevice device, bool own)
    {
        var list = AppSettings.Current.OwnReservations;
        bool changed = own ? !list.Contains(device.Key) : list.Remove(device.Key);
        if (own && changed)
            list.Add(device.Key);
        if (!changed)
            return;
        AppSettings.Save();
        OwnershipChanged?.Invoke(device);
    }

    /// <summary>The new state of the reservation without waiting for the next round.</summary>
    void AskAgain(IcomDevice device)
    {
        if (device.Vci is { } vci)
            slp.QueryAttributes(vci.Address, vci.FullType);
    }

    static IEnumerable<IPAddress> ManualTargets()
    {
        foreach (string text in AppSettings.Current.ManualAddresses)
        {
            if (IPAddress.TryParse(text.Trim(), out var address))
                yield return address;
        }
    }

    void OnNetworkAddressChanged(object? sender, EventArgs e) => dispatcher.BeginInvoke(() =>
    {
        adapterChange.Stop();
        adapterChange.Start();
    });

    public void Dispose()
    {
        NetworkChange.NetworkAddressChanged -= OnNetworkAddressChanged;
        timer.Stop();
        adapterChange.Stop();
        Commands.Dispose();
        State.Dispose();
        slp.Dispose();
        nvm.Dispose();
    }
}
