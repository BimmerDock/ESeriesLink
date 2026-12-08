using ESeriesLink.Core.Icom;

namespace ESeriesLink.Tests;

public class ServiceCatalogTests
{
    [Theory]
    [InlineData("service:bmw-vci", ServiceKind.IcomVci)]
    [InlineData("ivm.connector", ServiceKind.IcomIvm)]
    [InlineData("service:ivm.agent:http", ServiceKind.IcomIvm)]
    [InlineData("service:progman.server", ServiceKind.Sss)]
    [InlineData("service:directory-agent", ServiceKind.DirectoryAgent)]
    [InlineData("service:ldap", ServiceKind.Ldap)]
    [InlineData("SMTP", ServiceKind.Smtp)]
    [InlineData("service:ssh", ServiceKind.Ssh)]
    [InlineData("service:remotedesktop.kde:vnc", ServiceKind.Vnc)]
    [InlineData("service:vnc", ServiceKind.Vnc)]
    [InlineData("service:remotedesktop.java", ServiceKind.RemoteJava)]
    [InlineData("service:you.suse", ServiceKind.SuseUpdate)]
    [InlineData("service:RADIOHEAD", ServiceKind.Radiohead)]
    [InlineData("service:bmw.opps", ServiceKind.Opps)]
    [InlineData("OPPS Reloaded", ServiceKind.OppsReloaded)]
    [InlineData("service:ops:http", ServiceKind.Ops)]
    [InlineData("service:printer:ipp", ServiceKind.Unknown)]
    [InlineData("service:devops", ServiceKind.Unknown)]
    [InlineData("", ServiceKind.Unknown)]
    public void Knows_the_workshop_service_types(string type, ServiceKind expected) =>
        Assert.Equal(expected, ServiceCatalog.KindOf(type));

    [Fact]
    public void Interfaces_come_first()
    {
        Assert.True(ServiceCatalog.Rank(ServiceKind.Opps) < ServiceCatalog.Rank(ServiceKind.Sss));
        Assert.True(ServiceCatalog.Rank(ServiceKind.Sss) < ServiceCatalog.Rank(ServiceKind.Vnc));
        Assert.True(ServiceCatalog.Rank(ServiceKind.Vnc) < ServiceCatalog.Rank(ServiceKind.Unknown));
    }
}
