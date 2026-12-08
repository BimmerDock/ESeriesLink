namespace ESeriesLink.Core.Icom;

/// <summary>What an SLP service other than an ICOM is, as far as the BMW workshop network goes.</summary>
public enum ServiceKind
{
    /// <summary>A type this app does not know: shown with its own name.</summary>
    Unknown,
    /// <summary>The nVM service of an ICOM (<c>bmw-vci</c>).</summary>
    IcomVci,
    /// <summary>The iVM service of an ICOM (<c>ivm.agent</c>, <c>ivm.connector</c>).</summary>
    IcomIvm,
    /// <summary>Software Service Station (<c>progman.server</c>): the BMW workshop server.</summary>
    Sss,
    /// <summary>OPS: the older BMW diagnostic interface.</summary>
    Ops,
    /// <summary>OPPS: the successor of the OPS.</summary>
    Opps,
    /// <summary>OPPS Reloaded.</summary>
    OppsReloaded,
    /// <summary>Radiohead: the diagnostic head the ITool Radar shows as a car interface.</summary>
    Radiohead,
    Ldap,
    Smtp,
    Ssh,
    /// <summary>VNC remote desktop (<c>vnc</c>, <c>remotedesktop.kde:vnc</c>).</summary>
    Vnc,
    /// <summary>Java remote desktop (<c>remotedesktop.java</c>).</summary>
    RemoteJava,
    /// <summary>SUSE online update (<c>you.suse</c>) of an ISIS / SSS machine.</summary>
    SuseUpdate,
    /// <summary>An SLP directory agent.</summary>
    DirectoryAgent,
}

/// <summary>
/// The service types a BMW workshop network may answer with. The names are the ones the ITool Radar (2009) knows; this
/// app has not seen most of them on a real network, so an unknown type is never dropped, only shown by its own name.
/// </summary>
public static class ServiceCatalog
{
    /// <summary>The kind of a service type, with or without the "service:" prefix; case is ignored.</summary>
    public static ServiceKind KindOf(string? type)
    {
        if (string.IsNullOrWhiteSpace(type))
            return ServiceKind.Unknown;
        string t = type.Trim().ToLowerInvariant();
        if (t.StartsWith("service:", StringComparison.Ordinal))
            t = t[8..];
        // Exact names first, then the old interfaces whose exact wire names are not known (matched by name part)
        return t switch
        {
            "bmw-vci" => ServiceKind.IcomVci,
            _ when t.StartsWith("ivm.", StringComparison.Ordinal) => ServiceKind.IcomIvm,
            _ when t.StartsWith("progman.server", StringComparison.Ordinal) => ServiceKind.Sss,
            _ when t.StartsWith("directory-agent", StringComparison.Ordinal) => ServiceKind.DirectoryAgent,
            _ when t.StartsWith("ldap", StringComparison.Ordinal) => ServiceKind.Ldap,
            _ when t.StartsWith("smtp", StringComparison.Ordinal) => ServiceKind.Smtp,
            _ when t.StartsWith("ssh", StringComparison.Ordinal) => ServiceKind.Ssh,
            _ when t.StartsWith("remotedesktop.java", StringComparison.Ordinal) => ServiceKind.RemoteJava,
            _ when t.StartsWith("vnc", StringComparison.Ordinal) || t.StartsWith("remotedesktop", StringComparison.Ordinal) => ServiceKind.Vnc,
            _ when t.StartsWith("you.suse", StringComparison.Ordinal) => ServiceKind.SuseUpdate,
            _ when HasWord(t, "radiohead") => ServiceKind.Radiohead,
            _ when HasWord(t, "opps") && t.Contains("reloaded", StringComparison.Ordinal) => ServiceKind.OppsReloaded,
            _ when HasWord(t, "opps") => ServiceKind.Opps,
            _ when HasWord(t, "ops") => ServiceKind.Ops,
            _ => ServiceKind.Unknown,
        };
    }

    /// <summary>One of the dot, colon, dash, underscore or space separated parts of the type is the word ("bmw.opps:x").</summary>
    static bool HasWord(string type, string word) =>
        type.Split(['.', ':', '-', '_', ' ', '/'], StringSplitOptions.RemoveEmptyEntries).Any(part => part == word);

    /// <summary>A diagnostic interface (OPS, OPPS, Radiohead) rather than a server or PC service.</summary>
    public static bool IsInterface(ServiceKind kind) =>
        kind is ServiceKind.Ops or ServiceKind.Opps or ServiceKind.OppsReloaded or ServiceKind.Radiohead;

    /// <summary>The order other devices are listed in: interfaces first, then servers, then the rest.</summary>
    public static int Rank(ServiceKind kind) => kind switch
    {
        _ when IsInterface(kind) => 0,
        ServiceKind.Sss => 1,
        ServiceKind.Unknown => 3,
        _ => 2,
    };
}
