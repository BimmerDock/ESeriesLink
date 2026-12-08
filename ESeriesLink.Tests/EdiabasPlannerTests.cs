using BimmerDock.Ediabas;
using ESeriesLink.Services;

namespace ESeriesLink.Tests;

public class EdiabasPlannerTests
{
    const string Ip = "169.254.5.120";

    static EdiabasSnapshot State(InterfaceKind kind, string? icomHost = "0.0.0.0", EnetVariant enet = EnetVariant.Cable,
        string? enetHost = "Autodetect", ToolMode mode = ToolMode.ESeries) =>
        new(mode, kind, icomHost, enet, enetHost);

    [Fact]
    public void Writes_the_address_when_icom_points_elsewhere()
    {
        Assert.Equal(EdiabasStep.WriteIcomHost, EdiabasPlanner.OnReserved(State(InterfaceKind.Icom), Ip, EdiabasSwitchMode.Ask));
        Assert.Equal(EdiabasStep.WriteIcomHost, EdiabasPlanner.OnReserved(State(InterfaceKind.Icom, "169.254.9.9"), Ip, EdiabasSwitchMode.Never));
    }

    [Fact]
    public void Nothing_when_it_already_points_to_the_icom()
    {
        Assert.Equal(EdiabasStep.Nothing, EdiabasPlanner.OnReserved(State(InterfaceKind.Icom, " " + Ip + " "), Ip, EdiabasSwitchMode.Ask));
        Assert.Equal(EdiabasStep.Nothing,
            EdiabasPlanner.OnReserved(State(InterfaceKind.Enet, enet: EnetVariant.Icom, enetHost: Ip), Ip, EdiabasSwitchMode.Ask));
    }

    [Fact]
    public void Enet_through_the_icom_gets_the_address_too()
    {
        Assert.Equal(EdiabasStep.WriteEnetHost,
            EdiabasPlanner.OnReserved(State(InterfaceKind.Enet, enet: EnetVariant.Icom), Ip, EdiabasSwitchMode.Ask));
    }

    [Theory]
    [InlineData(InterfaceKind.Offline, EdiabasSwitchMode.Ask, EdiabasStep.Ask)]
    [InlineData(InterfaceKind.KDcan, EdiabasSwitchMode.Ask, EdiabasStep.Ask)]
    [InlineData(InterfaceKind.Enet, EdiabasSwitchMode.Ask, EdiabasStep.Ask)]
    [InlineData(InterfaceKind.Other, EdiabasSwitchMode.Ask, EdiabasStep.Ask)]
    [InlineData(InterfaceKind.Offline, EdiabasSwitchMode.Automatic, EdiabasStep.SwitchToIcom)]
    [InlineData(InterfaceKind.Offline, EdiabasSwitchMode.Never, EdiabasStep.Nothing)]
    public void Another_interface_follows_the_setting(InterfaceKind kind, EdiabasSwitchMode mode, EdiabasStep expected) =>
        Assert.Equal(expected, EdiabasPlanner.OnReserved(State(kind), Ip, mode));

    [Theory]
    [InlineData(ToolMode.Ista)]
    [InlineData(ToolMode.Mixed)]
    public void Ista_mode_is_left_alone(ToolMode mode)
    {
        Assert.Equal(EdiabasStep.Nothing, EdiabasPlanner.OnReserved(State(InterfaceKind.Icom, mode: mode), Ip, EdiabasSwitchMode.Automatic));
        Assert.Null(EdiabasPlanner.OnReleased(State(InterfaceKind.Icom, Ip, mode: mode), Ip, InterfaceKind.KDcan));
    }

    [Theory]
    [InlineData(InterfaceKind.KDcan, InterfaceKind.KDcan)]
    [InlineData(InterfaceKind.Enet, InterfaceKind.Enet)]
    [InlineData(InterfaceKind.Offline, InterfaceKind.Offline)]
    [InlineData(InterfaceKind.Other, InterfaceKind.Offline)]
    [InlineData(null, InterfaceKind.Offline)]
    public void Release_sets_the_previous_interface_or_offline(InterfaceKind? previous, InterfaceKind expected) =>
        Assert.Equal(expected, EdiabasPlanner.OnReleased(State(InterfaceKind.Icom, Ip), Ip, previous));

    [Fact]
    public void Release_leaves_a_changed_setting_alone()
    {
        // Somebody pointed EDIABAS elsewhere (another ICOM, K+DCAN) while it was reserved
        Assert.Null(EdiabasPlanner.OnReleased(State(InterfaceKind.Icom, "169.254.9.9"), Ip, null));
        Assert.Null(EdiabasPlanner.OnReleased(State(InterfaceKind.KDcan), Ip, InterfaceKind.Offline));
    }

    [Fact]
    public void Release_of_enet_through_the_icom_goes_offline()
    {
        Assert.Equal(InterfaceKind.Offline,
            EdiabasPlanner.OnReleased(State(InterfaceKind.Enet, enet: EnetVariant.Icom, enetHost: Ip), Ip, null));
    }
}
