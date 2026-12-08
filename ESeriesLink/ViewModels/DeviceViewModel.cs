using System.Globalization;
using System.Windows;
using System.Windows.Input;
using ESeriesLink.Core.Icom;
using ESeriesLink.Core.Nvm;
using ESeriesLink.Localization;
using ESeriesLink.Mvvm;
using ESeriesLink.Services;
using ESeriesLink.Ui;

namespace ESeriesLink.ViewModels;

/// <summary>What the card of an ICOM shows as its state.</summary>
public enum DeviceStatus
{
    /// <summary>Free: can be reserved.</summary>
    Free,
    /// <summary>Reserved by this app.</summary>
    Mine,
    /// <summary>Reserved by another program or PC (ISTA, E-Sys, an ITool Radar).</summary>
    Reserved,
    /// <summary>No answer for a few seconds (cable pulled, ICOM restarting).</summary>
    Silent,
    /// <summary>Only the vehicle service answered (no nVM): reservation state not known.</summary>
    Unknown,
}

/// <summary>One attribute of the details list.</summary>
public sealed record AttributeRow(string Name, string Value);

/// <summary>The attributes of one SLP service of the device.</summary>
public sealed record ServiceGroup(string Type, string Address, IReadOnlyList<AttributeRow> Attributes);

/// <summary>The card of one ICOM on the devices page.</summary>
public sealed class DeviceViewModel : ObservableObject
{
    readonly LinkService link;
    bool busy;
    bool showDetails;
    string? error;

    // The last state seen, to tell what changed (for the activity page)
    bool wasResponding = true;
    AllocationState lastAllocation;
    string? lastVin;
    VoltageLevel lastBattery;

    public DeviceViewModel(IcomDevice device, LinkService link)
    {
        Device = device;
        this.link = link;
        lastAllocation = device.Allocation;
        lastVin = device.Vin;
        lastBattery = device.BatteryLevel;

        ReserveCommand = new AsyncRelayCommand(ReserveAsync, () => !busy && Status is DeviceStatus.Free);
        ReleaseCommand = new AsyncRelayCommand(ReleaseAsync, () => !busy && Status is DeviceStatus.Mine or DeviceStatus.Reserved);
        CopyAddressCommand = new RelayCommand(() => Copy(Device.Address.ToString()));
        CopyVinCommand = new RelayCommand(() => Copy(Device.Vin), () => Device.Vin != null);
        ToggleDetailsCommand = new RelayCommand(() => ShowDetails = !ShowDetails);
        SwitchEdiabasCommand = new RelayCommand(() => link.Ediabas.SwitchToIcom(Device));
        AlwaysSwitchEdiabasCommand = new RelayCommand(() => link.Ediabas.SwitchAlways(Device));
        DeclineEdiabasCommand = new RelayCommand(() => link.Ediabas.Decline(Device));

        link.Activity.Add(ItemStatus.Info, Loc.T("Activity.Found", LinkService.Describe(device), device.Address, ViaText));
    }

    public IcomDevice Device { get; }

    public string Key => Device.Key;

    public string Title => Device.DisplayName;

    public string? Serial => Device.Serial;

    public string? Description => Device.Description;

    /// <summary>The old ICOM (A/B/C) has no "ICOM Next" type: the Next is shown with its own picture.</summary>
    public bool IsNext => Device.DeviceType?.Contains("Next", StringComparison.OrdinalIgnoreCase) == true;

    public string AddressText => Device.Address.ToString();

    public string ViaText => Device.Via is { } via ? $"{via.AdapterName} ({via.Address})" : Loc.T("Device.ViaDirect");

    public string? MacText => Device.MacAddress?.ToUpperInvariant();

    public string FirmwareText
    {
        get
        {
            var parts = new List<string>();
            if (Device.FirmwareRevision is { } fw)
                parts.Add($"FW {fw}");
            if (Device.ImageApplication is { } app)
                parts.Add($"App {app}");
            if (Device.ImagePackage is { } package)
                parts.Add($"Pkg {package}");
            if (Device.ImageBoot is { } boot)
                parts.Add($"Boot {boot}");
            return parts.Count == 0 ? "–" : string.Join(" · ", parts);
        }
    }

    public string ChannelsText => Device.Channels.Count == 0
        ? "–"
        : string.Join(", ", Device.Channels.Select(c => c.Port is { } port ? $"{c.Protocol} {port}" : c.Protocol));

    public string? IfhProtocol => Device.IfhProtocol;

    public bool IsResponding => link.IsResponding(Device);

    public bool IsOwn => link.IsOwn(Device);

    public DeviceStatus Status => !IsResponding ? DeviceStatus.Silent
        : Device.Allocation switch
        {
            AllocationState.Free => DeviceStatus.Free,
            AllocationState.Reserved => IsOwn ? DeviceStatus.Mine : DeviceStatus.Reserved,
            _ => DeviceStatus.Unknown,
        };

    /// <summary>Who holds a reservation that is not ours, when the ICOM tells it (the ICOM Next does).</summary>
    public string? ForeignOwner => Status == DeviceStatus.Reserved ? Device.ReservationOwner : null;

    /// <summary>The ITool Radar and this app reserve as EXPERT: such a reservation comes from one of them on another PC.</summary>
    bool HeldByExpert => string.Equals(ForeignOwner, NvmClient.Owner, StringComparison.OrdinalIgnoreCase);

    public string StatusText => ForeignOwner is { } owner ? Loc.T("Device.Status.ReservedBy", owner) : Loc.T("Device.Status." + Status);

    /// <summary>Held by ISTA, E-Sys or another program that is not EXPERT: the ICOM refuses to release it from here.</summary>
    bool HeldByOtherProgram => ForeignOwner != null && !HeldByExpert;

    /// <summary>Release in place of Reserve: only the button that applies is shown, and none for another program's reservation.</summary>
    public bool ShowRelease => Status is DeviceStatus.Mine || (Status is DeviceStatus.Reserved && !HeldByOtherProgram);

    public bool ShowReserve => !ShowRelease && !HeldByOtherProgram;

    public string StatusHint => Status switch
    {
        DeviceStatus.Silent => Loc.T("Device.Hint.Silent", LastSeenText),
        DeviceStatus.Reserved when HeldByExpert => Loc.T("Device.Hint.ReservedByExpert"),
        DeviceStatus.Reserved when ForeignOwner is { } owner => Loc.T("Device.Hint.ReservedBy", owner),
        _ => Loc.T("Device.Hint." + Status),
    };

    public string LastSeenText => Device.LastSeen.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    // The car

    public string? Vin => Device.Vin;

    public bool HasVin => Device.Vin != null;

    /// <summary>Battery voltage on the OBD socket: no voltage means the ICOM is powered from its own supply, not from a car.</summary>
    public bool HasCar => Device.Vin != null || Device.BatteryLevel is not (VoltageLevel.Off or VoltageLevel.Unknown);

    public bool HasVehicleInfo => Device.Ivm != null;

    public VoltageLevel BatteryLevel => Device.BatteryLevel;

    public string BatteryText => Volts(Device.Kl30Voltage);

    /// <summary>The battery voltage of the last 10 minutes, for the graph under it.</summary>
    public VoltageHistory VoltageHistory { get; } = new();

    public int VoltageRevision => VoltageHistory.Revision;

    public bool HasVoltageHistory => VoltageHistory.Samples.Count > 0;

    public string VoltageRangeText => VoltageHistory.Min is { } min && VoltageHistory.Max is { } max
        ? Loc.T("Device.VoltageRange", (int)Math.Ceiling(VoltageHistory.Shown(DateTimeOffset.UtcNow).TotalMinutes - 0.01), Volts(min), Volts(max))
        : "";

    public VoltageLevel IgnitionLevel => Device.IgnitionLevel;

    public string IgnitionText => Device.Kl15Voltage is { } v
        ? Loc.T(v >= IcomDevice.OffVoltage ? "Device.IgnitionOn" : "Device.IgnitionOff", Volts(v))
        : "–";

    public bool IgnitionOn => Device.Kl15Voltage >= IcomDevice.OffVoltage;

    public string DoIpText => Device.DoIp switch
    {
        true => Loc.T("Common.Yes"),
        false => Loc.T("Common.No"),
        _ => "–",
    };

    public string GatewayText => Device.VehicleGateway ?? "–";

    /// <summary>A warning about the battery when it is low, null otherwise.</summary>
    public string? VoltageWarning => Device.BatteryLevel switch
    {
        VoltageLevel.Critical => Loc.T("Device.Voltage.Critical", BatteryText),
        VoltageLevel.Low => Loc.T("Device.Voltage.Low", BatteryText),
        _ => null,
    };

    public bool IsVoltageCritical => Device.BatteryLevel == VoltageLevel.Critical;

    public IReadOnlyList<ServiceGroup> Services => Device.Services
        .OrderBy(s => s.IsVci ? 0 : s.IsIvm ? 1 : 2)
        .Select(s => new ServiceGroup(s.FullType, s.Address.ToString(),
            s.Attributes.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).Select(a => new AttributeRow(a.Name, a.Value ?? "")).ToList()))
        .ToList();

    public bool ShowDetails
    {
        get => showDetails;
        set
        {
            if (SetProperty(ref showDetails, value) && value)
                OnPropertyChanged(nameof(Services));
        }
    }

    public bool IsBusy
    {
        get => busy;
        private set => SetProperty(ref busy, value);
    }

    public string? Error
    {
        get => error;
        private set => SetProperty(ref error, value);
    }

    public ICommand ReserveCommand { get; }

    public ICommand ReleaseCommand { get; }

    public ICommand CopyAddressCommand { get; }

    public ICommand CopyVinCommand { get; }

    public ICommand ToggleDetailsCommand { get; }

    /// <summary>The ICOM is ours, but EDIABAS is set to another interface: the question on the card, or null.</summary>
    public string? EdiabasQuestion => link.Ediabas.Question == Device
        ? Loc.T("Ediabas.Question", EdiabasSync.InterfaceName(link.Ediabas.QuestionInterface))
        : null;

    public ICommand SwitchEdiabasCommand { get; }

    public ICommand AlwaysSwitchEdiabasCommand { get; }

    public ICommand DeclineEdiabasCommand { get; }

    /// <summary>New answers arrived, or a round passed: everything is shown again, and what changed is logged.</summary>
    public void Refresh()
    {
        bool responding = IsResponding;
        string name = LinkService.Describe(Device);
        if (responding != wasResponding)
        {
            // A notification only when it is ours: the work with INPA or NCS Expert stops
            link.Activity.Add(responding ? ItemStatus.Info : ItemStatus.Warning,
                Loc.T(responding ? "Activity.Answering" : "Activity.Silent", name),
                notify: !responding && IsOwn && Device.Allocation == AllocationState.Reserved);
            wasResponding = responding;
        }
        if (responding)
        {
            var allocation = Device.Allocation;
            if (allocation != lastAllocation && !busy)
            {
                if (allocation == AllocationState.Reserved && !IsOwn)
                    link.Activity.Add(ItemStatus.Warning, Loc.T("Activity.ReservedElsewhere", name));
                else if (allocation == AllocationState.Free && lastAllocation == AllocationState.Reserved)
                    link.Activity.Add(ItemStatus.Info, Loc.T("Activity.FreeAgain", name));
            }
            lastAllocation = allocation;

            if (Device.Vin != lastVin)
            {
                // Another car: its battery has nothing to do with the last one's
                if (Device.Vin != null && lastVin != null)
                    VoltageHistory.Clear();
                if (Device.Vin != null)
                    link.Activity.Add(ItemStatus.Info, Loc.T("Activity.CarConnected", name, Device.Vin));
                else if (Device.Ivm != null)
                    link.Activity.Add(ItemStatus.Info, Loc.T("Activity.CarDisconnected", name));
                lastVin = Device.Vin;
            }

            if (Device.Kl30Voltage is { } volts && volts >= IcomDevice.OffVoltage)
                VoltageHistory.Add(DateTimeOffset.UtcNow, volts);

            var battery = Device.BatteryLevel;
            if (battery != lastBattery && battery is VoltageLevel.Low or VoltageLevel.Critical && battery > lastBattery)
                link.Activity.Add(battery == VoltageLevel.Critical ? ItemStatus.Error : ItemStatus.Warning,
                    Loc.T(battery == VoltageLevel.Critical ? "Activity.VoltageCritical" : "Activity.VoltageLow", name, BatteryText),
                    notify: battery == VoltageLevel.Critical);
            lastBattery = battery;
        }

        OnPropertyChanged(string.Empty);
        if (showDetails)
            OnPropertyChanged(nameof(Services));
        CommandManager.InvalidateRequerySuggested();
    }

    async Task ReserveAsync()
    {
        Error = null;
        IsBusy = true;
        try
        {
            var result = await link.ReserveAsync(Device);
            if (!result.Success)
                Error = Loc.T(ErrorKey(result, "Device.Error.ReserveRefused"), LinkService.Reason(result));
        }
        finally
        {
            IsBusy = false;
            Refresh();
        }
    }

    async Task ReleaseAsync()
    {
        Error = null;
        IsBusy = true;
        try
        {
            var result = await link.ReleaseAsync(Device);
            if (!result.Success)
                Error = Loc.T(ErrorKey(result, "Device.Error.ReleaseRefused"), LinkService.Reason(result));
        }
        finally
        {
            IsBusy = false;
            Refresh();
        }
    }

    /// <summary>
    /// HTTP 500 is the ICOM saying no (reserved by someone else, or not an EXPERT reservation); any other status means the
    /// request itself did not fit, which no other program explains.
    /// </summary>
    static string ErrorKey(NvmResult result, string refusedKey) => result.StatusCode switch
    {
        null => "Device.Error.NoAnswer",
        500 => refusedKey,
        _ => "Device.Error.Unexpected",
    };

    static string Volts(double? volts) => volts is { } v ? v.ToString("0.00", Loc.Instance.Culture) + " V" : "–";

    static void Copy(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return;
        try
        {
            Clipboard.SetText(text);
        }
        catch (System.Runtime.InteropServices.ExternalException ex)
        {
            // Another program holds the clipboard
            Log.Warn($"Clipboard: {ex.Message}");
        }
    }
}
