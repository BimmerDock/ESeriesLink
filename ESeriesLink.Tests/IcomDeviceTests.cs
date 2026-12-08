using System.Net;
using ESeriesLink.Core.Icom;
using ESeriesLink.Core.Slp;

namespace ESeriesLink.Tests;

/// <summary>
/// The attribute lists below have the shape an ICOM Next sent on 2026-12-08 (ITool Radar screenshots). Serial number,
/// MAC addresses and VIN are replaced with invented ones.
/// </summary>
public class IcomDeviceTests
{
    /// <summary>
    /// The shape of the ICOM Next's <c>bmw-vci</c> list on the wire: the groups follow each other without the commas SLP
    /// requires, with one comma before the IP address (as a real device sent it on 2026-12-08).
    /// </summary>
    internal const string VciList =
        "(DevClass=BMW-VCI)(FirmwareRev=126)(MacAddress=02:00:00:12:34:56)(VciChannel1=EDIABAS:ICOM0000001:6801)" +
        "(VciChannel2=EDIABAS:ICOM0000001:6802)(NvmUrl=//ICOM0000001:5302/nVM)(description=ICOM, I + ME-Actia, IR00000X)" +
        "(IsAllocated=0)(IfhProtocol=RPlus),(IpAddress=169.254.5.120)(AssignedColor=white)(VciChannels=2)(DevType=ICOM-Next)";

    internal const string IvmList =
        "(AccuCapacity=0),(UpdateFlagBoot=Success),(Counter=-2147483613),(NetworkType=0),(Gateway=0x10)," +
        "(UUID=00000000-0000-0000-0000-000000000000),(NetGateway=0),(DevId=ICOM0000001),(SignalStrength=0),(Kl30Voltage=12156)," +
        "(SignalSnr=0),(Kl15Voltage=12156),(ImageVersionApplication=12610),(VciChannels=[0+;1+;2?;3+]),(DevType=ICOM-Next)," +
        "(Color=#ede3d3),(Service=ivm-connector),(Diag=[0x63]),(Kl15Trigger=false),(MacAddress=02:00:00:12:34:56)," +
        "(ImageVersionPackage=42610),(IfhProtocol=RPlus),(Serial=ICOM0000001),(DoIP=No),(UpdateFlagApplication=Success),(State=4)," +
        "(VIN=WBA00000000000001),(Netmask=-65536),(WLANMacAddress=02:00:00:12:34:57),(ImageVersionBoot=12610)";

    static readonly IPAddress Ip = IPAddress.Parse("169.254.5.120");

    internal static SlpServiceReport Report(string type, string list, IPAddress? ip = null, DateTimeOffset? seen = null) =>
        new(type, ip ?? Ip, null, SlpAttributes.Parse(list), seen ?? DateTimeOffset.UtcNow);

    [Fact]
    public void Attribute_list_keeps_commas_of_free_text()
    {
        var attributes = SlpAttributes.Parse(VciList);
        Assert.Equal(13, attributes.Count);
        Assert.Equal("ICOM, I + ME-Actia, IR00000X", attributes.Single(a => a.Name == "description").Value);
        Assert.Equal(new SlpAttribute("DevClass", "BMW-VCI"), attributes[0]);
        Assert.Equal("0", attributes.Single(a => a.Name == "IsAllocated").Value);
        Assert.Equal("169.254.5.120", attributes.Single(a => a.Name == "IpAddress").Value);
    }

    [Theory]
    [InlineData("(a=1),(b=2),(c=3)")]
    [InlineData("(a=1)(b=2)(c=3)")]
    [InlineData("(a=1)(b=2),(c=3)")]
    [InlineData(" (a=1) , (b=2)(c=3) ")]
    public void Attribute_groups_with_or_without_commas(string list) =>
        Assert.Equal([new("a", "1"), new("b", "2"), new("c", "3")], SlpAttributes.Parse(list));

    [Fact]
    public void Keywords_between_groups_and_an_unclosed_group()
    {
        Assert.Equal([new("kw", null), new("a", "1"), new("other", null)], SlpAttributes.Parse("kw(a=1),other"));
        Assert.Equal([new("a", "1"), new("b", "2")], SlpAttributes.Parse("(a=1)(b=2"));
    }

    [Fact]
    public void Attribute_list_reads_keywords_and_escapes()
    {
        var attributes = SlpAttributes.Parse(@"(a=x\2Cy),flag,(b=),(c\21=1)");
        Assert.Equal(new SlpAttribute("a", "x,y"), attributes[0]);
        Assert.Equal(new SlpAttribute("flag", null), attributes[1]);
        Assert.Equal(new SlpAttribute("b", ""), attributes[2]);
        Assert.Equal(new SlpAttribute("c!", "1"), attributes[3]);
    }

    [Fact]
    public void Format_and_parse_round_trip()
    {
        SlpAttribute[] attributes = [new("description", "ICOM, (test)"), new("x", "a=b"), new("kw", null)];
        Assert.Equal(attributes, SlpAttributes.Parse(SlpAttributes.Format(attributes)));
    }

    [Fact]
    public void The_two_services_make_one_ICOM_Next()
    {
        var directory = new IcomDirectory();
        directory.Apply(Report("service:bmw-vci", VciList));
        directory.Apply(Report("service:ivm.connector", IvmList));

        var icom = Assert.Single(directory.Devices);
        Assert.True(icom.IsIcom);
        Assert.Equal("ICOM Next", icom.DisplayName);
        Assert.Equal("ICOM0000001", icom.Serial);
        Assert.Equal("126", icom.FirmwareRevision);
        Assert.Equal("12610", icom.ImageApplication);
        Assert.Equal("42610", icom.ImagePackage);
        Assert.Equal(AllocationState.Free, icom.Allocation);
        Assert.Equal("WBA00000000000001", icom.Vin);
        Assert.Equal(12.156, icom.Kl30Voltage!.Value, 3);
        Assert.Equal(12.156, icom.Kl15Voltage!.Value, 3);
        Assert.Equal(VoltageLevel.Low, icom.BatteryLevel);
        Assert.False(icom.DoIp);
        Assert.Equal("0x10", icom.VehicleGateway);
        Assert.Equal(IPAddress.Parse("255.255.0.0"), icom.Netmask);
        Assert.Equal("02:00:00:12:34:57", icom.WlanMacAddress);
        Assert.Equal(
            [new VciChannel(1, "EDIABAS", "ICOM0000001", 6801), new VciChannel(2, "EDIABAS", "ICOM0000001", 6802)],
            icom.Channels);
    }

    [Fact]
    public void The_owner_of_a_reservation_comes_from_the_vehicle_service()
    {
        var directory = new IcomDirectory();
        var icom = directory.Apply(Report("service:bmw-vci", VciList));
        Assert.Null(icom.ReservationOwner);
        directory.Apply(Report("service:ivm.connector", IvmList + ",(Owner=)"));
        Assert.Null(icom.ReservationOwner);
        directory.Apply(Report("service:ivm.connector", IvmList + ",(Owner=ISTA)"));
        Assert.Equal("ISTA", icom.ReservationOwner);
    }

    [Fact]
    public void The_nVM_endpoint_uses_the_IP_and_port_with_the_ITool_Radar_path()
    {
        var directory = new IcomDirectory();
        var icom = directory.Apply(Report("service:bmw-vci", VciList));
        // Not the /nVM of the NvmUrl: the real ICOM Next answers 404 there
        Assert.Equal("/nVm", icom.NvmEndpoint.AbsolutePath);
        Assert.Equal(new Uri("http://169.254.5.120:5302/nVm"), icom.NvmEndpoint);
        Assert.Equal(new Uri("http://169.254.5.120:6000/nVm"),
            directory.Apply(Report("service:bmw-vci", "(MacAddress=02:00:00:00:00:09)(NvmUrl=//X:6000/nVM)")).NvmEndpoint);

        var withoutUrl = directory.Apply(Report("service:bmw-vci", "(IsAllocated=1)", IPAddress.Parse("10.0.0.9")));
        Assert.Equal(new Uri("http://10.0.0.9:5302/nVm"), withoutUrl.NvmEndpoint);
        Assert.Equal(AllocationState.Reserved, withoutUrl.Allocation);
    }

    [Theory]
    [InlineData(null, VoltageLevel.Unknown)]
    [InlineData(0.0, VoltageLevel.Off)]
    [InlineData(11.8, VoltageLevel.Critical)]
    [InlineData(12.0, VoltageLevel.Low)]
    [InlineData(12.49, VoltageLevel.Low)]
    [InlineData(12.5, VoltageLevel.Good)]
    [InlineData(14.2, VoltageLevel.Good)]
    public void Voltage_levels(double? volts, VoltageLevel level) => Assert.Equal(level, IcomDevice.Classify(volts));

    [Fact]
    public void No_car_means_no_VIN()
    {
        var icom = new IcomDirectory().Apply(Report("service:ivm.connector", "(MacAddress=aa),(VIN=),(Kl30Voltage=0)"));
        Assert.Null(icom.Vin);
        Assert.Equal(VoltageLevel.Off, icom.BatteryLevel);
        Assert.Equal(AllocationState.Unknown, icom.Allocation);
    }

    [Fact]
    public void A_device_seen_by_IP_first_moves_under_its_MAC()
    {
        var directory = new IcomDirectory();
        var removed = new List<IcomDevice>();
        directory.Removed += removed.Add;
        directory.Apply(Report("service:ivm.agent", "(VIN=WBA00000000000002)"));
        var icom = directory.Apply(Report("service:bmw-vci", VciList));

        Assert.Single(directory.Devices);
        Assert.Single(removed);
        Assert.Equal("mac:02:00:00:12:34:56", icom.Key);
        Assert.Equal(2, icom.Services.Count);
        Assert.Equal("WBA00000000000002", icom.Vin);
    }

    [Fact]
    public void Silent_devices_stop_responding_and_are_forgotten()
    {
        var directory = new IcomDirectory { NotRespondingAfter = TimeSpan.FromSeconds(6), ForgetAfter = TimeSpan.FromSeconds(90) };
        var t0 = DateTimeOffset.UtcNow;
        var icom = directory.Apply(Report("service:bmw-vci", VciList, seen: t0));

        Assert.True(directory.IsResponding(icom, t0.AddSeconds(5)));
        Assert.False(directory.IsResponding(icom, t0.AddSeconds(7)));
        directory.Expire(t0.AddSeconds(60));
        Assert.Single(directory.Devices);
        directory.Expire(t0.AddSeconds(91));
        Assert.Empty(directory.Devices);
    }

    [Fact]
    public void Other_SLP_devices_are_not_ICOMs()
    {
        var device = new IcomDirectory().Apply(Report("service:progman.server", "(Name=SSS)", IPAddress.Parse("10.0.0.2")));
        Assert.False(device.IsIcom);
        Assert.Equal("progman.server", device.DisplayName);
    }
}
