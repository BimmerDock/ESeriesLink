using ESeriesLink.Core.Slp;

namespace ESeriesLink.Tests;

public class SlpPacketTests
{
    [Fact]
    public void ServiceTypeRequest_has_the_SLPv2_header_and_body()
    {
        byte[] bytes = SlpPackets.ServiceTypeRequest(0x1234, multicast: true).ToBytes();

        Assert.Equal(2, bytes[0]);                                   // version
        Assert.Equal(9, bytes[1]);                                   // SrvTypeRqst
        Assert.Equal(bytes.Length, bytes[2] << 16 | bytes[3] << 8 | bytes[4]);
        Assert.Equal(0x20, bytes[5]);                                // request multicast flag
        Assert.Equal([0x12, 0x34], bytes[10..12]);                   // XID
        Assert.Equal([0, 2, (byte)'e', (byte)'n'], bytes[12..16]);   // language tag
        // previous responders "", naming authority "" (IANA, as the ITool Radar sends it), scope "default"
        Assert.Equal([0, 0, 0, 0, 0, 7, .. "default"u8.ToArray()], bytes[16..]);
    }

    [Fact]
    public void AttributeRequest_round_trips()
    {
        var message = SlpMessage.Parse(SlpPackets.AttributeRequest(7, "service:bmw-vci").ToBytes());
        var body = SlpPackets.ReadAttributeRequest(message);

        Assert.Equal(SlpFunction.AttributeRequest, message.Function);
        Assert.Equal(7, message.Xid);
        Assert.False(message.Flags.HasFlag(SlpFlags.RequestMulticast));
        Assert.Equal("service:bmw-vci", body.UrlOrType);
        Assert.Equal("default", body.Scopes);
        Assert.Equal("", body.Tags);
    }

    [Fact]
    public void Replies_round_trip()
    {
        var types = SlpPackets.ReadServiceTypeReply(SlpMessage.Parse(
            SlpPackets.ServiceTypeReply(3, ["service:bmw-vci", "service:ivm.connector"]).ToBytes()));
        Assert.Equal(0, types.Error);
        Assert.Equal(["service:bmw-vci", "service:ivm.connector"], types.Types);

        var attributes = SlpPackets.ReadAttributeReply(SlpMessage.Parse(SlpPackets.AttributeReply(4, "(IsAllocated=0)").ToBytes()));
        Assert.Equal("(IsAllocated=0)", attributes.AttributeList);
    }

    [Fact]
    public void ServiceTypeRequest_with_every_naming_authority_is_read()
    {
        // 0xFFFF: no naming authority string follows
        byte[] body = [0, 0, 0xFF, 0xFF, 0, 7, .. "default"u8.ToArray()];
        var request = SlpPackets.ReadServiceTypeRequest(new SlpMessage(SlpFunction.ServiceTypeRequest, 1, SlpFlags.None, "en", body));
        Assert.Null(request.NamingAuthority);
        Assert.Equal("default", request.Scopes);
    }

    [Theory]
    [InlineData(new byte[] { 1, 9, 0, 0, 16 })]
    [InlineData(new byte[] { 2, 9, 0, 0, 99, 0, 0, 0, 0, 0, 0, 1, 0, 0 })]
    public void Broken_packets_are_rejected(byte[] data) =>
        Assert.Throws<SlpFormatException>(() => SlpMessage.Parse(data));

    [Fact]
    public void A_truncated_body_is_rejected()
    {
        var message = new SlpMessage(SlpFunction.AttributeReply, 1, SlpFlags.None, "en", [0, 0, 0, 50, 1]);
        Assert.Throws<SlpFormatException>(() => SlpPackets.ReadAttributeReply(message));
    }
}
