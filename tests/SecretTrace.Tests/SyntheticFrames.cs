// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Buffers.Binary;
using System.Net;
using System.Text;

namespace SecretTrace.Tests;

/// <summary>
/// Builds synthetic frames byte by byte, for tests only. Every address is from the documentation ranges
/// (RFC 5737: 192.0.2.0/24, 198.51.100.0/24; RFC 3849: 2001:db8::/32) and every MAC is locally administered.
/// None of this is captured traffic. Checksums are left zero: the parser does not read them.
/// </summary>
internal static class SyntheticFrames
{
    /// <summary>A marker placed in every synthetic payload; it must never appear in any output (V-007).</summary>
    public const string SecretMarker = "ST-SYNTHETIC-SECRET-7f3a";

    public static readonly byte[] SecretPayload = Encoding.ASCII.GetBytes(SecretMarker + " password=hunter2");

    public static readonly byte[] DestinationMac = [0x02, 0x00, 0x00, 0xAA, 0xBB, 0x01];
    public static readonly byte[] SourceMac = [0x02, 0x00, 0x00, 0xAA, 0xBB, 0x02];

    public static readonly IPAddress LocalV4 = IPAddress.Parse("192.0.2.10");
    public static readonly IPAddress RemoteV4 = IPAddress.Parse("198.51.100.20");
    public static readonly IPAddress LocalV6 = IPAddress.Parse("2001:db8::10");
    public static readonly IPAddress RemoteV6 = IPAddress.Parse("2001:db8::20");

    public const ushort EtherTypeIpv4 = 0x0800;
    public const ushort EtherTypeIpv6 = 0x86DD;
    public const ushort EtherTypeArp = 0x0806;
    /// <summary>LLDP: a link-layer protocol that is neither IP nor ARP.</summary>
    public const ushort EtherTypeLldp = 0x88CC;
    public const ushort EtherTypeVlan = 0x8100;
    public const ushort EtherTypeQinQ = 0x88A8;

    public static byte[] Ethernet(ushort etherType, byte[] payload, params ushort[] vlanTagTypes)
    {
        var bytes = new List<byte>();
        bytes.AddRange(DestinationMac);
        bytes.AddRange(SourceMac);
        foreach (ushort tagType in vlanTagTypes)
        {
            bytes.AddRange(U16(tagType));
            bytes.AddRange(U16(0x0064)); // priority 0, VLAN id 100
        }

        bytes.AddRange(U16(etherType));
        bytes.AddRange(payload);
        return [.. bytes];
    }

    /// <summary>Linux cooked capture v1 header (16 bytes), then the payload.</summary>
    public static byte[] LinuxSll(ushort protocol, byte[] payload)
    {
        var bytes = new List<byte>();
        bytes.AddRange(U16(0));       // packet type: to us
        bytes.AddRange(U16(1));       // ARPHRD_ETHER
        bytes.AddRange(U16(6));       // address length
        bytes.AddRange(SourceMac);
        bytes.AddRange(new byte[2]);  // address padding to 8 bytes
        bytes.AddRange(U16(protocol));
        bytes.AddRange(payload);
        return [.. bytes];
    }

    /// <summary>Linux cooked capture v2 header (20 bytes), then the payload.</summary>
    public static byte[] LinuxSll2(ushort protocol, byte[] payload)
    {
        var bytes = new List<byte>();
        bytes.AddRange(U16(protocol));
        bytes.AddRange(U16(0));       // reserved
        bytes.AddRange(new byte[] { 0, 0, 0, 2 }); // interface index
        bytes.AddRange(U16(1));       // ARPHRD_ETHER
        bytes.Add(0);                 // packet type
        bytes.Add(6);                 // address length
        bytes.AddRange(SourceMac);
        bytes.AddRange(new byte[2]);
        bytes.AddRange(payload);
        return [.. bytes];
    }

    public static byte[] Ipv4(IPAddress source, IPAddress destination, byte protocol, byte[] transport,
        int headerWords = 5, int fragmentOffsetUnits = 0, int? totalLengthOverride = null)
    {
        int headerLength = Math.Max(headerWords, 5) * 4;
        var header = new byte[headerLength];
        header[0] = (byte)(0x40 | (headerWords & 0x0F));
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(2), (ushort)(totalLengthOverride ?? headerLength + transport.Length));
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(4), 0x1234); // identification
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(6), (ushort)(fragmentOffsetUnits & 0x1FFF));
        header[8] = 64; // TTL
        header[9] = protocol;
        source.GetAddressBytes().CopyTo(header, 12);
        destination.GetAddressBytes().CopyTo(header, 16);
        return [.. header, .. transport];
    }

    /// <summary>An IPv6 header; <paramref name="afterHeader"/> holds any extension headers and the transport header.</summary>
    public static byte[] Ipv6(IPAddress source, IPAddress destination, byte nextHeader, byte[] afterHeader)
    {
        var header = new byte[40];
        header[0] = 0x60;
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(4), (ushort)afterHeader.Length);
        header[6] = nextHeader;
        header[7] = 64; // hop limit
        source.GetAddressBytes().CopyTo(header, 8);
        destination.GetAddressBytes().CopyTo(header, 24);
        return [.. header, .. afterHeader];
    }

    /// <summary>An 8-byte IPv6 extension header with no options (hop-by-hop, routing or destination options).</summary>
    public static byte[] Ipv6Extension(byte nextHeader) => [nextHeader, 0, 0, 0, 0, 0, 0, 0];

    public static byte[] Ipv6Fragment(byte nextHeader, int offsetUnits) =>
        [nextHeader, 0, (byte)(offsetUnits >> 5), (byte)((offsetUnits << 3) & 0xF8), 0, 0, 0x12, 0x34];

    public static byte[] Tcp(int sourcePort, int destinationPort, byte flags, byte[] payload, int dataOffsetWords = 5)
    {
        int headerLength = Math.Max(dataOffsetWords, 5) * 4;
        var header = new byte[headerLength];
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(0), (ushort)sourcePort);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(2), (ushort)destinationPort);
        header[12] = (byte)((dataOffsetWords & 0x0F) << 4);
        header[13] = flags;
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(14), 64240); // window
        return [.. header, .. payload];
    }

    public static byte[] Udp(int sourcePort, int destinationPort, byte[] payload, int? lengthOverride = null)
    {
        var header = new byte[8];
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(0), (ushort)sourcePort);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(2), (ushort)destinationPort);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(4), (ushort)(lengthOverride ?? 8 + payload.Length));
        return [.. header, .. payload];
    }

    public static byte[] Icmp(byte type, byte code, byte[] payload) => [type, code, 0, 0, .. payload];

    /// <summary>A 28-byte ARP request body from the local host, asking who has the remote address.</summary>
    public static byte[] Arp() => Arp(LocalV4, RemoteV4);

    public static byte[] Arp(IPAddress sender, IPAddress target, byte operation = 1) =>
        [0, 1, 0x08, 0x00, 6, 4, 0, operation, .. SourceMac, .. sender.GetAddressBytes(), 0, 0, 0, 0, 0, 0, .. target.GetAddressBytes()];

    /// <summary>Ethernet + IPv4 + TCP SYN from the local host to a remote web port, with the secret payload.</summary>
    public static byte[] EthernetIpv4TcpSyn() =>
        Ethernet(EtherTypeIpv4, Ipv4(LocalV4, RemoteV4, 6, Tcp(51000, 443, 0x02, SecretPayload)));

    private static byte[] U16(ushort value) => [(byte)(value >> 8), (byte)value];
}
