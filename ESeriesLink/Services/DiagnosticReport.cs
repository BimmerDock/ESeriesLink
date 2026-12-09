using System.Globalization;
using System.Text;
using ESeriesLink.Core.Icom;
using ESeriesLink.Core.Net;
using ESeriesLink.Core.Slp;

namespace ESeriesLink.Services;

/// <summary>
/// A plain-text report for troubleshooting: what the app sees of the network and of every device, with the raw SLP
/// answers, plus the recent activity and today's log. It is meant to be sent by a user whose ICOM does not work, e.g.
/// an original ICOM (A/B/C) that was never tried, so it holds the device's serial and MAC and the car's VIN.
/// </summary>
public static class DiagnosticReport
{
    const int MaxLogLines = 3000;
    const int MaxActivity = 200;

    public static string SuggestedFileName() =>
        $"ESeriesLink-diagnostics-{DateTime.Now:yyyyMMdd-HHmm}.txt";

    public static string Build(LinkService link)
    {
        var text = new StringBuilder();
        var now = DateTimeOffset.UtcNow;

        Section(text, "ESeries Link diagnostic report");
        Line(text, "Created", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture));
        Line(text, "App", $"{AppInfo.VersionText} ({(Environment.Is64BitProcess ? "64" : "32")}-bit)");
        Line(text, "Windows", Environment.OSVersion.ToString());
        Line(text, "Language", Localization.Loc.Instance.Language.ToString());
        Line(text, "Searching", link.IsSearching ? "yes" : "paused");
        Line(text, "Last round", link.LastRound?.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture) ?? "-");

        Section(text, "Settings");
        var settings = AppSettings.Current;
        Line(text, "Virtual adapters", settings.SearchVirtualAdapters ? "searched" : "skipped");
        Line(text, "Manual addresses", settings.ManualAddresses.Count == 0 ? "-" : string.Join(", ", settings.ManualAddresses));
        Line(text, "On exit", settings.ExitRelease.ToString());
        Line(text, "Own reservations", settings.OwnReservations.Count == 0 ? "-" : string.Join(", ", settings.OwnReservations));
        Line(text, "EDIABAS automation", settings.EdiabasSync
            ? $"on, other interface: {settings.EdiabasSwitch}, restore on release: {(settings.EdiabasRestoreOnRelease ? "yes" : "no")}"
            : "off");
        Line(text, "EDIABAS state", link.Ediabas.Describe());
        Line(text, "Command pipe", link.Commands.PipeName ?? "not open");

        Section(text, "Network adapters (IPv4, up)");
        var searched = link.Adapters.Select(a => a.ToString()).ToHashSet();
        IReadOnlyList<LocalAddress> all;
        try
        {
            all = NetworkAdapters.GetAddresses();
        }
        catch (Exception ex)
        {
            all = link.Adapters;
            text.AppendLine($"  (could not list the adapters: {ex.Message})");
        }
        foreach (var adapter in all)
        {
            text.Append("  ").Append(searched.Contains(adapter.ToString()) ? "[searched] " : "[skipped]  ")
                .Append(adapter.AdapterName).Append(" – ").Append(adapter.Description)
                .Append(" – ").Append(adapter.Address).Append('/').Append(adapter.Mask)
                .Append(" – ").Append(adapter.Type)
                .Append(adapter.IsLinkLocal ? ", link-local" : "")
                .Append(adapter.IsVirtual ? ", virtual" : "")
                .AppendLine();
        }
        if (all.Count == 0)
            text.AppendLine("  none");

        Section(text, "Devices");
        var devices = link.Directory.Devices.ToList();
        if (devices.Count == 0)
            text.AppendLine("  none found");
        foreach (var device in devices)
        {
            text.AppendLine();
            text.Append("  ").Append(LinkService.Describe(device)).Append("  (key ").Append(device.Key).AppendLine(")");
            Line(text, "    ICOM", device.IsIcom ? "yes" : "no");
            Line(text, "    Responding", link.IsResponding(device) ? "yes" : "no");
            Line(text, "    Last seen", $"{device.LastSeen.ToLocalTime():HH:mm:ss} ({(now - device.LastSeen).TotalSeconds:0} s ago)");
            Line(text, "    Reservation", $"{device.Allocation}{(device.ReservationOwner is { } owner ? $", owner {owner}" : "")}{(link.IsOwn(device) ? ", ours" : "")}");
            Line(text, "    nVM endpoint", device.Vci != null ? device.NvmEndpoint.ToString() : "-");
            foreach (var service in device.Services.OrderBy(s => s.FullType, StringComparer.Ordinal))
            {
                text.Append("    ").Append(service.FullType).Append(" at ").Append(service.Address)
                    .Append(" via ").Append(service.Via?.ToString() ?? "direct")
                    .Append(", ").Append(service.LastSeen.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture))
                    .AppendLine(":");
                text.Append("      raw: ").AppendLine(service.RawAttributeList ?? SlpAttributes.Format(service.Attributes));
                foreach (var attribute in service.Attributes)
                    text.Append("      ").Append(attribute.Name).Append(" = ").AppendLine(attribute.Value ?? "(keyword)");
            }
        }

        Section(text, $"Activity (newest first, at most {MaxActivity})");
        foreach (var entry in link.Activity.Entries.Take(MaxActivity))
            text.Append("  ").Append(entry.Time.ToString("HH:mm:ss", CultureInfo.InvariantCulture))
                .Append(' ').Append(entry.Status).Append(' ').AppendLine(entry.Text);

        Section(text, $"Log {Path.GetFileName(Log.CurrentFile)} (last {MaxLogLines} lines)");
        try
        {
            if (File.Exists(Log.CurrentFile))
            {
                // Shared read: the log may be written while it is read
                using var stream = new FileStream(Log.CurrentFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream);
                var lines = new Queue<string>();
                while (reader.ReadLine() is { } line)
                {
                    lines.Enqueue(line);
                    if (lines.Count > MaxLogLines)
                        lines.Dequeue();
                }
                foreach (string line in lines)
                    text.AppendLine(line);
            }
            else
            {
                text.AppendLine("  (no log file today)");
            }
        }
        catch (IOException ex)
        {
            text.AppendLine($"  (could not read the log: {ex.Message})");
        }

        return text.ToString();
    }

    static void Section(StringBuilder text, string title)
    {
        if (text.Length > 0)
            text.AppendLine();
        text.AppendLine("== " + title + " ==");
    }

    static void Line(StringBuilder text, string label, string value) =>
        text.Append("  ").Append((label + ":").PadRight(20)).AppendLine(value);
}
