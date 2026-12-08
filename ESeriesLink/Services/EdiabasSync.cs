using System.Diagnostics;
using System.Net.Sockets;
using BimmerDock.Ediabas;
using ESeriesLink.Core.Icom;
using ESeriesLink.Localization;
using ESeriesLink.Ui;

namespace ESeriesLink.Services;

/// <summary>
/// Keeps the E-series EDIABAS pointed at the ICOM this app reserved: writes its address on reserve (and again when it
/// changes), asks whether to switch the interface to ICOM, and sets the interface back on release. Only in E-series
/// mode; the files are changed through the shared BimmerDock.Ediabas library, one value at a time, with a backup.
/// Used on the UI thread.
/// </summary>
public sealed class EdiabasSync
{
    /// <summary>How often a reserved ICOM is checked again (EDIABAS changed by the Switch, new ICOM address).</summary>
    static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(5);

    // The E-series tools that read EDIABAS.INI only when they start
    static readonly string[] EdiabasTools = ["INPALOAD", "INPA", "NCSEXPER", "TOOL32", "WINKFP", "NFS"];

    readonly LinkService link;
    readonly Dictionary<string, DateTimeOffset> lastCheck = [];
    /// <summary>"Not now" on the question: not asked again until the ICOM is released.</summary>
    readonly HashSet<string> declined = [];
    /// <summary>The question was put in the activity log for this reservation.</summary>
    readonly HashSet<string> announced = [];
    string? lastError;

    public EdiabasSync(LinkService link)
    {
        this.link = link;
        link.OwnershipChanged += OnOwnershipChanged;
        link.RoundDone += OnRound;
    }

    /// <summary>The ICOM whose card asks whether to switch EDIABAS to ICOM, or null.</summary>
    public IcomDevice? Question { get; private set; }

    /// <summary>The interface EDIABAS is set to while <see cref="Question"/> is asked.</summary>
    public InterfaceKind QuestionInterface { get; private set; }

    /// <summary>The question appeared or went away.</summary>
    public event Action<IcomDevice>? QuestionChanged;

    /// <summary>"Switch to ICOM" on the card.</summary>
    public void SwitchToIcom(IcomDevice device)
    {
        if (Read() is { } ediabas && Address(device) is { } address)
            Switch(device, ediabas, address);
        SetQuestion(null);
    }

    /// <summary>"Always" on the card: switch now and from now on without asking.</summary>
    public void SwitchAlways(IcomDevice device)
    {
        AppSettings.Current.EdiabasSwitch = EdiabasSwitchMode.Automatic;
        AppSettings.Save();
        SwitchToIcom(device);
    }

    /// <summary>"Not now": not asked again until this ICOM is released.</summary>
    public void Decline(IcomDevice device)
    {
        declined.Add(device.Key);
        SetQuestion(null);
    }

    /// <summary>For the diagnostic report.</summary>
    public string Describe()
    {
        try
        {
            var e = Read();
            return e == null
                ? "EDIABAS: not readable"
                : $"EDIABAS: {e.Mode}, {EdiabasEnvironment.EdiabasBin}, Interface {e.Interface}, ICOM_P {e.IcomHost ?? "-"}, ENET {e.Enet} {e.EnetHost ?? "-"}, LoadWin64 {EdiabasConfig.ReadLoadWin64() ?? "-"}";
        }
        catch (Exception ex)
        {
            return "EDIABAS: " + ex.Message;
        }
    }

    void OnOwnershipChanged(IcomDevice device)
    {
        lastCheck.Remove(device.Key);
        if (link.IsOwn(device))
            Check(device, justReserved: true);
        else
            Released(device);
    }

    void OnRound()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var device in link.OwnReserved())
        {
            if (lastCheck.TryGetValue(device.Key, out var at) && now - at < CheckInterval)
                continue;
            Check(device, justReserved: false);
        }
    }

    /// <param name="justReserved">Reserved this moment: the last SLP answer may still say "free".</param>
    void Check(IcomDevice device, bool justReserved)
    {
        lastCheck[device.Key] = DateTimeOffset.UtcNow;
        if (!AppSettings.Current.EdiabasSync)
        {
            if (Question == device)
                SetQuestion(null);
            return;
        }
        if ((!justReserved && device.Allocation != AllocationState.Reserved) || Address(device) is not { } address)
            return;
        if (Read() is not { } ediabas)
            return;

        var step = EdiabasPlanner.OnReserved(ediabas, address, AppSettings.Current.EdiabasSwitch);
        if (step == EdiabasStep.Ask && declined.Contains(device.Key))
            step = EdiabasStep.Nothing;

        switch (step)
        {
            case EdiabasStep.WriteIcomHost:
                Write(() => EdiabasConfig.SetIcomHost(address),
                    Loc.T("Ediabas.AddressWritten", ediabas.IcomHost ?? "–", address));
                break;
            case EdiabasStep.WriteEnetHost:
                Write(() => EdiabasConfig.SetEnetHost(address),
                    Loc.T("Ediabas.EnetAddressWritten", ediabas.EnetHost ?? "–", address));
                break;
            case EdiabasStep.SwitchToIcom:
                Switch(device, ediabas, address);
                break;
            case EdiabasStep.Ask:
                QuestionInterface = ediabas.Interface;
                SetQuestion(device);
                if (announced.Add(device.Key))
                    link.Activity.Add(ItemStatus.Warning, Loc.T("Ediabas.AskActivity", InterfaceName(ediabas.Interface)), notify: true);
                return;
        }
        if (Question == device)
            SetQuestion(null);
    }

    void Switch(IcomDevice device, EdiabasSnapshot ediabas, string address)
    {
        if (ediabas.Mode != ToolMode.ESeries)
            return;
        // Remember the first interface only: a second switch for the same reservation must not overwrite it with ICOM
        var restore = AppSettings.Current.EdiabasRestore;
        if (restore == null || restore.DeviceKey != device.Key)
        {
            AppSettings.Current.EdiabasRestore = new EdiabasRestoreData
            {
                DeviceKey = device.Key,
                Previous = ediabas.Interface == InterfaceKind.Icom ? null : ediabas.Interface,
            };
            AppSettings.Save();
        }
        Write(() =>
        {
            EdiabasConfig.SetInterface(InterfaceKind.Icom);
            if (EdiabasConfig.ReadIcomHost() != address)
                EdiabasConfig.SetIcomHost(address);
            NfsConfig.SyncWith(EdiabasConfig.InterfaceValue(InterfaceKind.Icom));
        }, Loc.T("Ediabas.Switched", InterfaceName(ediabas.Interface), address));
    }

    void Released(IcomDevice device)
    {
        declined.Remove(device.Key);
        announced.Remove(device.Key);
        if (Question == device)
            SetQuestion(null);

        var restore = AppSettings.Current.EdiabasRestore;
        var previous = restore?.DeviceKey == device.Key ? restore.Previous : null;
        if (restore?.DeviceKey == device.Key)
        {
            AppSettings.Current.EdiabasRestore = null;
            AppSettings.Save();
        }

        // Another reservation of ours may still use EDIABAS; and nothing to do if the automation is off
        if (!AppSettings.Current.EdiabasSync || !AppSettings.Current.EdiabasRestoreOnRelease || link.OwnReserved().Count > 0)
            return;
        if (Address(device) is not { } address || Read() is not { } ediabas)
            return;
        if (EdiabasPlanner.OnReleased(ediabas, address, previous) is not { } target)
            return;

        Write(() =>
        {
            EdiabasConfig.SetInterface(target);
            NfsConfig.SyncWith(EdiabasConfig.InterfaceValue(target));
        }, Loc.T("Ediabas.Restored", InterfaceName(target)));
    }

    /// <summary>The state of the E-series EDIABAS, or null when it cannot be read (logged once).</summary>
    EdiabasSnapshot? Read()
    {
        try
        {
            var status = EdiabasEnvironment.GetStatus();
            if (status.EdiabasBinMissing || !File.Exists(EdiabasConfig.IniPath))
                return null;
            var iface = EdiabasConfig.ReadInterface();
            var snapshot = new EdiabasSnapshot(status.Mode, EdiabasConfig.Classify(iface), EdiabasConfig.ReadIcomHost(),
                EdiabasConfig.ReadEnetVariant(out _, out _), EdiabasConfig.ReadEnetHost());
            lastError = null;
            return snapshot;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            if (lastError != ex.Message)
                Log.Warn("EDIABAS could not be read: " + ex.Message);
            lastError = ex.Message;
            return null;
        }
    }

    void Write(Action change, string done)
    {
        try
        {
            change();
            string text = done;
            if (RunningTools() is { Length: > 0 } tools)
                text += " " + Loc.T("Ediabas.RestartTools", tools);
            link.Activity.Add(ItemStatus.Ok, text, notify: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            string reason = ex switch
            {
                UnauthorizedAccessException => Loc.T("Ediabas.NoRights", EdiabasEnvironment.EdiabasBin),
                IniKeyMissingException missing => Loc.T("Ediabas.LineMissing", missing.Key, missing.Section, Path.GetFileName(missing.FilePath)),
                _ => ex.Message,
            };
            link.Activity.Add(ItemStatus.Error, Loc.T("Ediabas.WriteFailed", reason), notify: true);
        }
    }

    void SetQuestion(IcomDevice? device)
    {
        if (Question == device)
            return;
        var before = Question;
        Question = device;
        if (before != null)
            QuestionChanged?.Invoke(before);
        if (device != null)
            QuestionChanged?.Invoke(device);
    }

    /// <summary>The ICOM's IPv4 address as EDIABAS needs it.</summary>
    static string? Address(IcomDevice device) =>
        device.Address.AddressFamily == AddressFamily.InterNetwork ? device.Address.ToString() : null;

    public static string InterfaceName(InterfaceKind kind) => Loc.T("Ediabas.Interface." + kind);

    static string RunningTools()
    {
        try
        {
            return string.Join(", ", EdiabasTools
                .Where(IsRunning)
                .Select(name => name == "INPALOAD" ? "INPA" : name)
                .Distinct());
        }
        catch (InvalidOperationException)
        {
            return "";
        }
    }

    static bool IsRunning(string name)
    {
        var processes = Process.GetProcessesByName(name);
        foreach (var process in processes)
            process.Dispose();
        return processes.Length > 0;
    }
}
