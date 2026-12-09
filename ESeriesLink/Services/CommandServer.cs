using System.Windows.Threading;
using BimmerDock.Shared;
using ESeriesLink.Core.Icom;
using ESeriesLink.Localization;

namespace ESeriesLink.Services;

/// <summary>
/// The command pipe of BimmerDock.Shared: the other BimmerDock apps (the ESeries Switch) ask the Link to reserve or
/// release an ICOM. Only what the user could do on the card: reserve a free ICOM, release one the Link reserved.
/// Every request is logged in the activity log, with who asked.
/// </summary>
public sealed class CommandServer : IDisposable
{
    readonly LinkService link;
    readonly Dispatcher dispatcher;
    readonly LinkPipeServer server;

    public CommandServer(LinkService link, Dispatcher dispatcher)
    {
        this.link = link;
        this.dispatcher = dispatcher;
        server = new LinkPipeServer(Handle) { AppVersion = AppInfo.VersionText };
        server.Trace += line => Log.Warn(line);
        if (server.Start())
            PipeName = server.Name;
    }

    /// <summary>The pipe the Link listens on, for the state file; null if it could not be opened.</summary>
    public string? PipeName { get; }

    // Everything about the devices and the reservations lives on the UI thread
    Task<LinkResponse> Handle(LinkRequest request) => dispatcher.InvokeAsync(() => HandleOnUi(request)).Task.Unwrap();

    async Task<LinkResponse> HandleOnUi(LinkRequest request)
    {
        if (request.Command == LinkCommand.Hello)
            return LinkResponse.Of(LinkResult.Ok);

        var device = link.Directory.Devices.FirstOrDefault(d => d.IsIcom && d.Key == request.Device);
        if (device == null)
            return LinkResponse.Of(LinkResult.UnknownDevice);
        string client = string.IsNullOrWhiteSpace(request.Client) ? Loc.T("Commands.UnknownClient") : request.Client.Trim();
        if (client.Length > 40)
            client = client[..40];
        string name = LinkService.Describe(device);
        bool own = link.IsOwn(device) && device.Allocation == AllocationState.Reserved;

        if (request.Command == LinkCommand.Reserve)
        {
            if (own)
                return LinkResponse.Of(LinkResult.Ok);
            if (!link.IsResponding(device))
                return LinkResponse.Of(LinkResult.NotResponding);
            if (device.Allocation != AllocationState.Free)
                return LinkResponse.Of(device.Allocation == AllocationState.Reserved ? LinkResult.NotFree : LinkResult.Failed,
                    device.Allocation == AllocationState.Unknown ? Loc.T("Commands.NoNvm") : null);
            link.Activity.Add(Ui.ItemStatus.Info, Loc.T("Commands.Reserve", client, name));
            var result = await link.ReserveAsync(device);
            return result.Success ? LinkResponse.Of(LinkResult.Ok) : LinkResponse.Of(LinkResult.Failed, LinkService.Reason(result));
        }

        // Release: only what the Link reserved itself; a free ICOM is already what was asked for
        if (device.Allocation == AllocationState.Free)
            return LinkResponse.Of(LinkResult.Ok);
        if (!own)
            return LinkResponse.Of(LinkResult.NotYours);
        if (!link.IsResponding(device))
            return LinkResponse.Of(LinkResult.NotResponding);
        link.Activity.Add(Ui.ItemStatus.Info, Loc.T("Commands.Release", client, name));
        var released = await link.ReleaseAsync(device);
        return released.Success ? LinkResponse.Of(LinkResult.Ok) : LinkResponse.Of(LinkResult.Failed, LinkService.Reason(released));
    }

    public void Dispose() => server.Dispose();
}
