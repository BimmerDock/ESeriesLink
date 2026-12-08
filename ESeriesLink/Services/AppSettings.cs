using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ESeriesLink.Localization;

namespace ESeriesLink.Services;

public enum ThemeChoice
{
    System,
    Light,
    Dark,
}

/// <summary>What happens to the ICOMs this app reserved when it closes.</summary>
public enum ExitReleaseAction
{
    /// <summary>Ask every time (the ITool Radar warns too).</summary>
    Ask,
    /// <summary>Release them without asking.</summary>
    Release,
    /// <summary>Leave them reserved, e.g. for INPA or NCS Expert started after the app.</summary>
    Keep,
}

/// <summary>What happens when an ICOM is reserved but EDIABAS is set to another interface (Offline, K+DCAN, ENET cable).</summary>
public enum EdiabasSwitchMode
{
    /// <summary>Ask on the ICOM's card (one click switches).</summary>
    Ask,
    /// <summary>Switch to ICOM without asking.</summary>
    Automatic,
    /// <summary>Leave the interface alone.</summary>
    Never,
}

/// <summary>The interface EDIABAS had before the app switched it to ICOM, to restore it on release.</summary>
public sealed class EdiabasRestoreData
{
    /// <summary>The ICOM the switch was made for.</summary>
    public string DeviceKey { get; set; } = "";

    /// <summary>Null: it was already ICOM (or unknown), so release sets Offline.</summary>
    public BimmerDock.Ediabas.InterfaceKind? Previous { get; set; }
}

/// <summary>Saved size and position of the main window (device independent pixels).</summary>
public sealed class WindowPlacementData
{
    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public bool Maximized { get; set; }
}

/// <summary>
/// User preferences, stored as JSON in %LOCALAPPDATA%\ESeriesLink\settings.json.
/// A missing or damaged file simply gives the defaults.
/// </summary>
public sealed class AppSettings
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string FilePath { get; } = Path.Combine(AppInfo.DataFolder, "settings.json");

    public static AppSettings Current { get; private set; } = new();

    public AppLanguage? Language { get; set; }

    public ThemeChoice Theme { get; set; } = ThemeChoice.System;

    public WindowPlacementData? Window { get; set; }

    public bool NavigationExpanded { get; set; } = true;

    public ExitReleaseAction ExitRelease { get; set; } = ExitReleaseAction.Ask;

    /// <summary>Closing the window keeps the app in the notification area (it is left from the tray menu).</summary>
    public bool CloseToTray { get; set; } = true;

    /// <summary>Windows notifications: your ICOM stopped answering or was taken, the battery fell below 12.0 V.</summary>
    public bool Notifications { get; set; } = true;

    /// <summary>The "still running in the notification area" notice was shown once.</summary>
    public bool TrayNoticeShown { get; set; }

    /// <summary>Reserving an ICOM writes its address into the E-series EDIABAS (and keeps it current while reserved).</summary>
    public bool EdiabasSync { get; set; } = true;

    /// <summary>When EDIABAS is set to another interface while an ICOM is reserved.</summary>
    public EdiabasSwitchMode EdiabasSwitch { get; set; } = EdiabasSwitchMode.Ask;

    /// <summary>Releasing the ICOM sets EDIABAS back to the interface it had before (Offline if unknown).</summary>
    public bool EdiabasRestoreOnRelease { get; set; } = true;

    /// <summary>Set while the app switched EDIABAS to ICOM for a reservation (kept across restarts).</summary>
    public EdiabasRestoreData? EdiabasRestore { get; set; }

    /// <summary>Also search on virtual adapters (VMware, VirtualBox, Hyper-V, VPN), e.g. for an ICOM shared into a VM.</summary>
    public bool SearchVirtualAdapters { get; set; }

    /// <summary>Addresses asked directly every round, for ICOMs that multicast and broadcast do not reach (other subnet, VPN).</summary>
    public List<string> ManualAddresses { get; set; } = [];

    /// <summary>
    /// The ICOMs this app reserved and has not released yet (device keys). Kept across restarts, so a reservation of an
    /// earlier session is still recognised as ours: the ICOM itself only says "reserved", not by whom.
    /// </summary>
    public List<string> OwnReservations { get; set; } = [];

    /// <summary>The saved language, or Hungarian on a Hungarian Windows and English everywhere else.</summary>
    [JsonIgnore]
    public AppLanguage EffectiveLanguage =>
        Language ?? (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "hu" ? AppLanguage.Hungarian : AppLanguage.English);

    public static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
                Current = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Log.Warn($"Settings could not be read, using defaults: {ex.Message}");
            Current = new AppSettings();
        }
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(AppInfo.DataFolder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn($"Settings could not be saved: {ex.Message}");
        }
    }
}
