using System.Text.Json;
using BimmerDock.Shared;
using ESeriesLink.Core.Icom;

namespace ESeriesLink.Services;

/// <summary>
/// Writes what the Link sees into <c>C:\ProgramData\BimmerDock\link-state.json</c> for the other BimmerDock apps (the
/// ESeries Switch shows the ICOM from it): after a round when something changed, and every heartbeat. Used on the UI thread.
/// </summary>
public sealed class StatePublisher : IDisposable
{
    readonly LinkService link;
    string? lastContent;
    DateTimeOffset lastWrite;
    bool failed;

    public StatePublisher(LinkService link)
    {
        this.link = link;
        try
        {
            // The shared folder with rights for every user, before anything (EDIABAS backups too) is written into it
            SharedFolder.Ensure();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("Shared folder could not be created: " + ex.Message);
        }
        link.RoundDone += Publish;
        link.OwnershipChanged += _ => Publish();
    }

    void Publish() => Write(running: true);

    void Write(bool running)
    {
        var state = Build(running);
        // Compared without the time: a round where nothing changed writes only the heartbeat
        string content = JsonSerializer.Serialize(state.Devices) + state.Searching + running;
        var now = DateTimeOffset.UtcNow;
        if (running && content == lastContent && now - lastWrite < LinkStateFile.Heartbeat)
            return;

        state.Updated = now;
        bool ok = LinkStateFile.Write(state);
        if (ok)
        {
            lastContent = content;
            lastWrite = now;
            failed = false;
        }
        else if (!failed)
        {
            failed = true;
            Log.Warn("The state file could not be written: " + LinkStateFile.Path);
        }
    }

    LinkState Build(bool running) => new()
    {
        AppVersion = AppInfo.VersionText,
        ProcessId = Environment.ProcessId,
        Running = running,
        Searching = link.IsSearching,
        CommandPipe = running ? link.Commands.PipeName : null,
        Devices = link.Directory.Devices.Where(d => d.IsIcom).Select(ToShared).ToList(),
    };

    LinkDevice ToShared(IcomDevice device) => new()
    {
        Key = device.Key,
        Name = device.DisplayName,
        Serial = device.Serial,
        Address = device.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? device.Address.ToString() : null,
        MacAddress = device.MacAddress,
        Firmware = device.FirmwareRevision,
        Responding = link.IsResponding(device),
        LastSeen = device.LastSeen,
        Reservation = device.Allocation switch
        {
            AllocationState.Free => LinkReservation.Free,
            AllocationState.Reserved => LinkReservation.Reserved,
            _ => LinkReservation.Unknown,
        },
        ReservedHere = link.IsOwn(device) && device.Allocation == AllocationState.Reserved,
        Holder = device.ReservationOwner,
        Vin = device.Vin,
        BatteryVolts = device.Kl30Voltage,
        Battery = device.BatteryLevel switch
        {
            VoltageLevel.Good => LinkBattery.Ok,
            VoltageLevel.Low => LinkBattery.Low,
            VoltageLevel.Critical => LinkBattery.Critical,
            _ => LinkBattery.Unknown,
        },
        IgnitionVolts = device.Kl15Voltage,
    };

    /// <summary>On exit: the last devices stay in the file, marked as no longer live.</summary>
    public void Dispose()
    {
        link.RoundDone -= Publish;
        Write(running: false);
    }
}
