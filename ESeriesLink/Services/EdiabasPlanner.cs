using BimmerDock.Ediabas;

namespace ESeriesLink.Services;

/// <summary>What the E-series EDIABAS is set to right now (read from its INI files).</summary>
/// <param name="Mode">E-series tools, ISTA+ or mixed (system environment variables).</param>
/// <param name="Interface">EDIABAS.INI [Configuration] Interface.</param>
/// <param name="IcomHost">Rplus.ini [ICOM_P] RemoteHost.</param>
/// <param name="Enet">ENET through a cable or through an ICOM (the ports in [XEthernet]).</param>
/// <param name="EnetHost">EDIABAS.INI [XEthernet] RemoteHost.</param>
public sealed record EdiabasSnapshot(ToolMode Mode, InterfaceKind Interface, string? IcomHost, EnetVariant Enet, string? EnetHost)
{
    /// <summary>ENET through an ICOM Next (its ports 50160 / 50161) also talks to the ICOM's address.</summary>
    public bool IsEnetThroughIcom => Interface == InterfaceKind.Enet && Enet == EnetVariant.Icom;

    /// <summary>EDIABAS talks to the ICOM at this address.</summary>
    public bool PointsTo(string address) =>
        (Interface == InterfaceKind.Icom && Same(IcomHost, address))
        || (IsEnetThroughIcom && Same(EnetHost, address));

    static bool Same(string? host, string address) => string.Equals(host?.Trim(), address, StringComparison.OrdinalIgnoreCase);
}

public enum EdiabasStep
{
    /// <summary>EDIABAS already talks to this ICOM, or it is not the app's business (ISTA+ mode, switched off).</summary>
    Nothing,
    /// <summary>Interface ICOM, other address in Rplus.ini.</summary>
    WriteIcomHost,
    /// <summary>ENET through the ICOM, other address in EDIABAS.INI [XEthernet].</summary>
    WriteEnetHost,
    /// <summary>Another interface: ask whether to switch to ICOM.</summary>
    Ask,
    /// <summary>Another interface: switch to ICOM (setting "always").</summary>
    SwitchToIcom,
}

/// <summary>
/// The decisions of the EDIABAS automation, without any file access (so they can be tested): what to do when an ICOM
/// is reserved, and what to set back when it is released.
/// </summary>
public static class EdiabasPlanner
{
    /// <summary>The ICOM at <paramref name="address"/> is reserved by this app (or still is, checked every few seconds).</summary>
    public static EdiabasStep OnReserved(EdiabasSnapshot ediabas, string address, EdiabasSwitchMode switchMode)
    {
        // ISTA+ mode: the E-series EDIABAS is not in use, and ISTA+ reserves and addresses the ICOM itself
        if (ediabas.Mode != ToolMode.ESeries)
            return EdiabasStep.Nothing;
        if (ediabas.PointsTo(address))
            return EdiabasStep.Nothing;
        if (ediabas.Interface == InterfaceKind.Icom)
            return EdiabasStep.WriteIcomHost;
        if (ediabas.IsEnetThroughIcom)
            return EdiabasStep.WriteEnetHost;
        return switchMode switch
        {
            EdiabasSwitchMode.Ask => EdiabasStep.Ask,
            EdiabasSwitchMode.Automatic => EdiabasStep.SwitchToIcom,
            _ => EdiabasStep.Nothing,
        };
    }

    /// <summary>
    /// The interface to set when the ICOM at <paramref name="address"/> is no longer reserved by this app, or null to
    /// leave EDIABAS alone: it is not set to this ICOM (somebody changed it since), or it is not the app's business.
    /// </summary>
    /// <param name="previous">The interface before the app switched to ICOM; null if it did not switch.</param>
    public static InterfaceKind? OnReleased(EdiabasSnapshot ediabas, string address, InterfaceKind? previous)
    {
        if (ediabas.Mode != ToolMode.ESeries || !ediabas.PointsTo(address))
            return null;
        // The interface it had before, if it can be set again; otherwise Offline: INPA and Tool32 then start without
        // the NET-0009 timeout of an ICOM that is not there
        var target = previous is InterfaceKind.Enet or InterfaceKind.KDcan or InterfaceKind.Offline
            ? previous.Value
            : InterfaceKind.Offline;
        return target == ediabas.Interface && !ediabas.IsEnetThroughIcom ? null : target;
    }
}
