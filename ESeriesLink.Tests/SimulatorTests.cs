using System.Collections.Concurrent;
using System.Net;
using ESeriesLink.Core.Icom;
using ESeriesLink.Core.Nvm;
using ESeriesLink.Core.Slp;
using ESeriesLink.Simulator;

namespace ESeriesLink.Tests;

/// <summary>Discovery and reservation end to end, against the simulated ICOM on the loopback address.</summary>
public sealed class SimulatorTests : IDisposable
{
    readonly SimulatedIcom icom = new(new SimulatedIcomOptions
    {
        BindAddress = IPAddress.Loopback,
        SlpPort = 0,
        HttpPort = 0,
        JoinMulticast = false,
    });

    readonly NvmClient nvm = new() { RetryDelay = TimeSpan.FromMilliseconds(50) };

    public void Dispose()
    {
        nvm.Dispose();
        icom.Dispose();
    }

    async Task<IcomDevice> DiscoverAsync()
    {
        using var client = new SlpClient(new SlpClientOptions { AgentPort = icom.SlpPort, UseMulticast = false });
        var reports = new ConcurrentQueue<SlpServiceReport>();
        client.ServiceSeen += reports.Enqueue;
        for (int round = 0; round < 20 && reports.Select(r => r.ShortType).Distinct().Count() < 2; round++)
        {
            client.Probe([IPAddress.Loopback]);
            await Task.Delay(100);
        }
        var directory = new IcomDirectory();
        foreach (var report in reports)
            directory.Apply(report);
        return Assert.Single(directory.Devices);
    }

    [Fact]
    public async Task Finds_both_services_with_their_attributes()
    {
        var device = await DiscoverAsync();

        Assert.Equal(["bmw-vci", "ivm.connector"], device.Services.Select(s => s.Type).Order());
        Assert.Equal("ICOM Next", device.DisplayName);
        Assert.Equal("ICOM0000001", device.Serial);
        Assert.Equal("WBA00000000000001", device.Vin);
        Assert.Equal(AllocationState.Free, device.Allocation);
        Assert.Null(device.ReservationOwner);
        Assert.Contains("(DevClass=BMW-VCI)", device.Vci!.RawAttributeList);
        Assert.Equal(IPAddress.Loopback, device.Address);
        Assert.Equal(icom.HttpPort, device.NvmEndpoint.Port);
    }

    [Fact]
    public async Task Reserves_and_releases_like_the_ITool_Radar()
    {
        var device = await DiscoverAsync();

        var reserve = await nvm.ReserveAsync(device.NvmEndpoint);
        Assert.True(reserve.Success, reserve.Error);
        Assert.Equal(200, reserve.StatusCode);
        Assert.True(icom.IsAllocated);
        Assert.Equal("EXPERT", icom.Owner);
        Assert.Equal(new SimulatedIcom.NvmRequest("/nVm", "nvmAllocateDevice", "com.nubix.nvm.commands.Allocate", "EXPERT", "127.0.0.1"),
            icom.LastRequest);
        var reserved = await DiscoverAsync();
        Assert.Equal(AllocationState.Reserved, reserved.Allocation);
        Assert.Equal("EXPERT", reserved.ReservationOwner);
        Assert.Equal("[0*;1*;2?;3+]", reserved.Ivm!.Get("VciChannels"));

        var release = await nvm.ReleaseAsync(device.NvmEndpoint);
        Assert.True(release.Success, release.Error);
        Assert.False(icom.IsAllocated);
        Assert.Equal("com.nubix.nvm.commands.Release", icom.LastRequest!.FilePartName);
    }

    [Fact]
    public async Task A_reservation_of_somebody_else_is_not_taken_over()
    {
        icom.ReserveAsOther("ISTA");
        var device = await DiscoverAsync();
        Assert.Equal(AllocationState.Reserved, device.Allocation);
        Assert.Equal("ISTA", device.ReservationOwner);

        var reserve = await nvm.ReserveAsync(device.NvmEndpoint);
        Assert.False(reserve.Success);
        Assert.Equal(2, reserve.Attempts);
        Assert.Equal(500, reserve.StatusCode);

        var release = await nvm.ReleaseAsync(device.NvmEndpoint);
        Assert.False(release.Success);
        Assert.Equal("ISTA", icom.Owner);
    }

    [Fact]
    public async Task The_path_of_the_NvmUrl_is_not_found_like_on_a_real_ICOM_Next()
    {
        var device = await DiscoverAsync();
        using var once = new NvmClient { MaxAttempts = 1 };
        var wrong = await once.ReserveAsync(new UriBuilder(device.NvmEndpoint) { Path = "/nVM" }.Uri);
        Assert.Equal(404, wrong.StatusCode);
        Assert.False(icom.IsAllocated);
    }

    [Fact]
    public async Task An_unreachable_ICOM_gives_an_error_not_an_exception()
    {
        using var quick = new NvmClient(new HttpClient { Timeout = TimeSpan.FromSeconds(2) }) { MaxAttempts = 1 };
        var result = await quick.ReserveAsync(new Uri("http://127.0.0.1:1/nVm"));
        Assert.False(result.Success);
        Assert.Null(result.StatusCode);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task The_request_body_matches_commons_httpclient()
    {
        string body = await NvmClient.BuildContent(NvmCommand.Reserve).ReadAsStringAsync();
        Assert.Contains("Content-Disposition: form-data; name=\"FunctionName\"\r\nContent-Type: text/plain; charset=US-ASCII\r\n" +
                        "Content-Transfer-Encoding: 8bit\r\n\r\nnvmAllocateDevice\r\n", body);
        Assert.Contains("name=\"com.nubix.nvm.commands.Allocate\"; filename=\"com.nubix.nvm.commands.Allocate\"", body);
        Assert.Contains(NvmClient.AllocatePacket, body);
        Assert.Contains("<var name='IfhClientIpAddr'><string>ANY_HOST</string></var>", body);
    }
}

public class RadarFileTests
{
    /// <summary>The WDDX packets are byte for byte the files the ITool Radar sends (when it is installed on this PC).</summary>
    [Theory]
    [InlineData("com.nubix.nvm.commands.Allocate", true)]
    [InlineData("com.nubix.nvm.commands.Release", false)]
    public void Packets_match_the_ITool_Radar_files(string file, bool reserve)
    {
        string path = Path.Combine(@"C:\EC-APPS\IToolRadar", file);
        if (!File.Exists(path))
            return;
        Assert.Equal(File.ReadAllText(path).Trim(), reserve ? NvmClient.AllocatePacket : NvmClient.ReleasePacket);
    }
}
