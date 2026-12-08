using System.Buffers.Binary;
using System.Text;

namespace ESeriesLink.Core.Slp;

/// <summary>The SLPv2 message types (RFC 2608, 8.).</summary>
public enum SlpFunction : byte
{
    ServiceRequest = 1,
    ServiceReply = 2,
    ServiceRegistration = 3,
    ServiceDeregistration = 4,
    ServiceAcknowledge = 5,
    AttributeRequest = 6,
    AttributeReply = 7,
    DirectoryAgentAdvert = 8,
    ServiceTypeRequest = 9,
    ServiceTypeReply = 10,
    ServiceAgentAdvert = 11,
}

[Flags]
public enum SlpFlags : ushort
{
    None = 0,
    /// <summary>The message did not fit into a datagram.</summary>
    Overflow = 0x8000,
    /// <summary>A new registration.</summary>
    Fresh = 0x4000,
    /// <summary>The request was sent by multicast or broadcast.</summary>
    RequestMulticast = 0x2000,
}

/// <summary>A malformed or unsupported SLP message.</summary>
public sealed class SlpFormatException(string message) : Exception(message);

/// <summary>
/// One SLPv2 message: the common header and the function-specific body.
/// Layout (RFC 2608, 8.): version, function, length (24 bit), flags, next extension offset (24 bit), XID,
/// language tag (16-bit length + ASCII), body. All numbers are big-endian, strings are UTF-8 with a 16-bit length.
/// </summary>
public sealed record SlpMessage(SlpFunction Function, ushort Xid, SlpFlags Flags, string LanguageTag, byte[] Body)
{
    public const byte Version = 2;
    const int FixedHeaderLength = 14;

    public byte[] ToBytes()
    {
        byte[] lang = Encoding.ASCII.GetBytes(LanguageTag);
        int length = FixedHeaderLength + lang.Length + Body.Length;
        var bytes = new byte[length];
        bytes[0] = Version;
        bytes[1] = (byte)Function;
        WriteUInt24(bytes.AsSpan(2), length);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(5), (ushort)Flags);
        WriteUInt24(bytes.AsSpan(7), 0);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(10), Xid);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(12), (ushort)lang.Length);
        lang.CopyTo(bytes, FixedHeaderLength);
        Body.CopyTo(bytes, FixedHeaderLength + lang.Length);
        return bytes;
    }

    public static SlpMessage Parse(ReadOnlySpan<byte> data)
    {
        if (data.Length < FixedHeaderLength)
            throw new SlpFormatException("Too short for an SLP header");
        if (data[0] != Version)
            throw new SlpFormatException($"SLP version {data[0]} is not supported");
        int length = ReadUInt24(data[2..]);
        if (length < FixedHeaderLength || length > data.Length)
            throw new SlpFormatException($"Length {length} does not match the datagram ({data.Length} bytes)");
        var flags = (SlpFlags)BinaryPrimitives.ReadUInt16BigEndian(data[5..]);
        ushort xid = BinaryPrimitives.ReadUInt16BigEndian(data[10..]);
        int langLength = BinaryPrimitives.ReadUInt16BigEndian(data[12..]);
        if (FixedHeaderLength + langLength > length)
            throw new SlpFormatException("The language tag does not fit into the message");
        string lang = Encoding.ASCII.GetString(data.Slice(FixedHeaderLength, langLength));
        byte[] body = data[(FixedHeaderLength + langLength)..length].ToArray();
        return new SlpMessage((SlpFunction)data[1], xid, flags, lang, body);
    }

    static void WriteUInt24(Span<byte> target, int value)
    {
        target[0] = (byte)(value >> 16);
        target[1] = (byte)(value >> 8);
        target[2] = (byte)value;
    }

    static int ReadUInt24(ReadOnlySpan<byte> source) => source[0] << 16 | source[1] << 8 | source[2];
}

/// <summary>Writes the fields of an SLP body.</summary>
public sealed class SlpBodyWriter
{
    readonly MemoryStream stream = new();

    public SlpBodyWriter String(string value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(value);
        UInt16((ushort)bytes.Length);
        stream.Write(bytes);
        return this;
    }

    public SlpBodyWriter UInt16(ushort value)
    {
        Span<byte> buffer = stackalloc byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(buffer, value);
        stream.Write(buffer);
        return this;
    }

    public SlpBodyWriter Byte(byte value)
    {
        stream.WriteByte(value);
        return this;
    }

    public byte[] ToArray() => stream.ToArray();
}

/// <summary>Reads the fields of an SLP body.</summary>
public ref struct SlpBodyReader(ReadOnlySpan<byte> body)
{
    readonly ReadOnlySpan<byte> body = body;
    int position;

    public readonly bool AtEnd => position >= body.Length;

    public ushort UInt16()
    {
        Need(2);
        ushort value = BinaryPrimitives.ReadUInt16BigEndian(body[position..]);
        position += 2;
        return value;
    }

    public byte Byte()
    {
        Need(1);
        return body[position++];
    }

    public string String() => Text(UInt16());

    /// <summary>A UTF-8 string whose length was read before.</summary>
    public string Text(int length)
    {
        Need(length);
        string value = Encoding.UTF8.GetString(body.Slice(position, length));
        position += length;
        return value;
    }

    public void Skip(int count)
    {
        Need(count);
        position += count;
    }

    readonly void Need(int count)
    {
        if (position + count > body.Length)
            throw new SlpFormatException("The message body ends too early");
    }
}

/// <summary>The SLP requests and replies this app sends and understands.</summary>
public static class SlpPackets
{
    public const int Port = 427;
    public const string MulticastAddress = "239.255.255.253";
    public const string DefaultScope = "default";
    public const string DefaultLanguage = "en";

    /// <summary>
    /// Asks which service types an agent offers. An empty naming authority means the IANA one, as the ITool Radar sends it;
    /// 0xFFFF would ask for every naming authority.
    /// </summary>
    public static SlpMessage ServiceTypeRequest(ushort xid, bool multicast, string scope = DefaultScope, string previousResponders = "") =>
        new(SlpFunction.ServiceTypeRequest, xid, multicast ? SlpFlags.RequestMulticast : SlpFlags.None, DefaultLanguage,
            new SlpBodyWriter().String(previousResponders).String("").String(scope).ToArray());

    /// <summary>Asks for the attributes of a service URL or of every service of a type (e.g. "service:bmw-vci").</summary>
    public static SlpMessage AttributeRequest(ushort xid, string urlOrType, bool multicast = false, string scope = DefaultScope) =>
        new(SlpFunction.AttributeRequest, xid, multicast ? SlpFlags.RequestMulticast : SlpFlags.None, DefaultLanguage,
            new SlpBodyWriter().String("").String(urlOrType).String(scope).String("").String("").ToArray());

    public static SlpMessage ServiceTypeReply(ushort xid, IEnumerable<string> types, ushort error = 0, string language = DefaultLanguage) =>
        new(SlpFunction.ServiceTypeReply, xid, SlpFlags.None, language,
            new SlpBodyWriter().UInt16(error).String(string.Join(",", types)).ToArray());

    public static SlpMessage AttributeReply(ushort xid, string attributeList, ushort error = 0, string language = DefaultLanguage) =>
        new(SlpFunction.AttributeReply, xid, SlpFlags.None, language,
            new SlpBodyWriter().UInt16(error).String(attributeList).Byte(0).ToArray());

    public sealed record ServiceTypeReplyBody(ushort Error, IReadOnlyList<string> Types);

    public sealed record AttributeReplyBody(ushort Error, string AttributeList);

    public sealed record ServiceTypeRequestBody(string PreviousResponders, string? NamingAuthority, string Scopes);

    public sealed record AttributeRequestBody(string PreviousResponders, string UrlOrType, string Scopes, string Tags);

    public static ServiceTypeReplyBody ReadServiceTypeReply(SlpMessage message)
    {
        Expect(message, SlpFunction.ServiceTypeReply);
        var reader = new SlpBodyReader(message.Body);
        ushort error = reader.UInt16();
        // An agent with an error may stop after the error code
        string list = reader.AtEnd ? "" : reader.String();
        var types = list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new ServiceTypeReplyBody(error, types);
    }

    public static AttributeReplyBody ReadAttributeReply(SlpMessage message)
    {
        Expect(message, SlpFunction.AttributeReply);
        var reader = new SlpBodyReader(message.Body);
        ushort error = reader.UInt16();
        string list = reader.AtEnd ? "" : reader.String();
        return new AttributeReplyBody(error, list);
    }

    public static ServiceTypeRequestBody ReadServiceTypeRequest(SlpMessage message)
    {
        Expect(message, SlpFunction.ServiceTypeRequest);
        var reader = new SlpBodyReader(message.Body);
        string previous = reader.String();
        ushort authorityLength = reader.UInt16();
        string? authority = null;
        // 0xFFFF: every naming authority, no string follows
        if (authorityLength != 0xFFFF)
            authority = reader.Text(authorityLength);
        string scopes = reader.String();
        return new ServiceTypeRequestBody(previous, authority, scopes);
    }

    public static AttributeRequestBody ReadAttributeRequest(SlpMessage message)
    {
        Expect(message, SlpFunction.AttributeRequest);
        var reader = new SlpBodyReader(message.Body);
        string previous = reader.String();
        string url = reader.String();
        string scopes = reader.String();
        string tags = reader.String();
        return new AttributeRequestBody(previous, url, scopes, tags);
    }

    static void Expect(SlpMessage message, SlpFunction function)
    {
        if (message.Function != function)
            throw new SlpFormatException($"Expected {function}, got {message.Function}");
    }
}
