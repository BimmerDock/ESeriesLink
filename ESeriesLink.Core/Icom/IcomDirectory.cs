using ESeriesLink.Core.Slp;

namespace ESeriesLink.Core.Icom;

/// <summary>
/// The devices found so far, built from the SLP answers. A device that stops answering is first shown as not
/// responding (<see cref="IsResponding"/>) and later forgotten. Not thread-safe: feed it from one thread (the UI).
/// </summary>
public sealed class IcomDirectory
{
    readonly Dictionary<string, IcomDevice> devices = new(StringComparer.Ordinal);

    /// <summary>The ITool Radar drops a service after 2 s, which makes it flicker; an ICOM answers every round (1.5 s).</summary>
    public TimeSpan NotRespondingAfter { get; init; } = TimeSpan.FromSeconds(6);

    /// <summary>
    /// Long enough to ride out a cable plugged back in or an ICOM restart without losing the card, short enough that an
    /// unplugged ICOM leaves the list soon (90 s was felt as far too long at the car).
    /// </summary>
    public TimeSpan ForgetAfter { get; init; } = TimeSpan.FromSeconds(20);

    public event Action<IcomDevice>? Added;

    public event Action<IcomDevice>? Changed;

    public event Action<IcomDevice>? Removed;

    public IReadOnlyCollection<IcomDevice> Devices => devices.Values;

    public IcomDevice Apply(SlpServiceReport report)
    {
        string key = IcomDevice.KeyOf(report);
        if (!devices.TryGetValue(key, out var device))
        {
            // The same device seen before by IP only (a service without MAC address): keep that one
            var byAddress = devices.Values.FirstOrDefault(d => d.Address.Equals(report.Address) && d.Key.StartsWith("ip:", StringComparison.Ordinal));
            if (key.StartsWith("ip:", StringComparison.Ordinal))
                byAddress ??= devices.Values.FirstOrDefault(d => d.Address.Equals(report.Address));
            if (byAddress != null && byAddress.Key != key && key.StartsWith("mac:", StringComparison.Ordinal))
            {
                // It has a MAC address now: move it under the stable key
                devices.Remove(byAddress.Key);
                var moved = new IcomDevice(key) { FirstSeen = byAddress.FirstSeen };
                foreach (var service in byAddress.Services)
                    moved.Apply(new SlpServiceReport(service.FullType, service.Address, service.Via, service.Attributes, service.LastSeen) { RawAttributeList = service.RawAttributeList });
                devices[key] = moved;
                Removed?.Invoke(byAddress);
                moved.Apply(report);
                Added?.Invoke(moved);
                return moved;
            }
            if (byAddress != null)
            {
                byAddress.Apply(report);
                Changed?.Invoke(byAddress);
                return byAddress;
            }
            device = new IcomDevice(key) { FirstSeen = report.Seen };
            device.Apply(report);
            devices[key] = device;
            Added?.Invoke(device);
            return device;
        }
        device.Apply(report);
        Changed?.Invoke(device);
        return device;
    }

    public bool IsResponding(IcomDevice device, DateTimeOffset now) => now - device.LastSeen < NotRespondingAfter;

    /// <summary>Forgets the devices silent for <see cref="ForgetAfter"/>.</summary>
    public void Expire(DateTimeOffset now)
    {
        foreach (var device in devices.Values.Where(d => now - d.LastSeen >= ForgetAfter).ToList())
        {
            devices.Remove(device.Key);
            Removed?.Invoke(device);
        }
    }

    public void Clear()
    {
        foreach (var device in devices.Values.ToList())
        {
            devices.Remove(device.Key);
            Removed?.Invoke(device);
        }
    }
}
