// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; ARP added 2026-12-19 (README revision 0.13). AI-generated.
using System.Buffers.Binary;
using System.Net;

namespace SecretTrace.Core;

/// <summary>
/// What the parser read from one frame. Internal on purpose: it holds raw addresses, which must never
/// leave SecretTrace.Core; <see cref="ObservationBuilder"/> turns them into pseudonyms (ST-007).
/// </summary>
internal sealed class ParsedHeaders
{
    public ParseOutcome Outcome { get; set; } = ParseOutcome.Parsed;
    public int? IpVersion { get; set; }
    public string Transport { get; set; } = Transports.Unknown;
    public IPAddress? Source { get; set; }
    public IPAddress? Destination { get; set; }
    public int? SourcePort { get; set; }
    public int? DestinationPort { get; set; }
    public int? TcpFlags { get; set; }

    /// <summary>True for an IP fragment that is not the first one, which has no transport header.</summary>
    public bool IsLaterFragment { get; set; }
}

/// <summary>
/// A bounded, metadata-only header parser (ST-005). It reads link, IP and transport headers and stops there:
/// it never reads, copies or returns payload bytes. It never throws on frame contents; problems become a
/// <see cref="ParseOutcome"/>.
/// </summary>
/// <remarks>
/// When the IP header itself is truncated or malformed, every IP and transport field stays unknown, because
/// the addresses in a broken header cannot be trusted. When the IP header is good but a later header is
/// broken, the IP fields are kept and only the transport fields become unknown. An ARP frame's addresses are kept only
/// when its whole header is present and is the Ethernet and IPv4 kind.
/// </remarks>
internal static class HeaderParser
{
    /// <summary>At most this many 802.1Q or 802.1ad tags are skipped (single tag and QinQ).</summary>
    public const int MaxVlanTags = 2;

    /// <summary>At most this many IPv6 extension headers are walked before the frame is called malformed.</summary>
    public const int MaxIpv6ExtensionHeaders = 8;

    private const ushort EtherTypeIpv4 = 0x0800;
    private const ushort EtherTypeArp = 0x0806;
    private const ushort EtherTypeIpv6 = 0x86DD;
    private const ushort EtherTypeVlan = 0x8100;
    private const ushort EtherTypeQinQ = 0x88A8;

    private const byte ProtocolIcmp = 1;
    private const byte ProtocolTcp = 6;
    private const byte ProtocolUdp = 17;
    private const byte ProtocolIcmpv6 = 58;

    private const byte Ipv6HopByHop = 0;
    private const byte Ipv6Routing = 43;
    private const byte Ipv6Fragment = 44;
    private const byte Ipv6AuthenticationHeader = 51;
    private const byte Ipv6DestinationOptions = 60;

    public static ParsedHeaders Parse(int linkType, ReadOnlySpan<byte> data)
    {
        var result = new ParsedHeaders();
        switch (linkType)
        {
            case LinkTypes.Ethernet:
                ParseEthernet(data, result);
                break;
            case LinkTypes.LinuxSll:
                // 16-byte header; the protocol (an EtherType) is the last two bytes.
                if (data.Length < 16) { result.Outcome = ParseOutcome.Truncated; break; }
                ParseByEtherType(BinaryPrimitives.ReadUInt16BigEndian(data.Slice(14, 2)), data[16..], result);
                break;
            case LinkTypes.LinuxSll2:
                // 20-byte header; the protocol (an EtherType) is the first two bytes.
                if (data.Length < 20) { result.Outcome = ParseOutcome.Truncated; break; }
                ParseByEtherType(BinaryPrimitives.ReadUInt16BigEndian(data[..2]), data[20..], result);
                break;
            case LinkTypes.Raw:
                ParseRawIp(data, result);
                break;
            case LinkTypes.Ipv4:
                ParseIpv4(data, result);
                break;
            case LinkTypes.Ipv6:
                ParseIpv6(data, result);
                break;
            default:
                result.Outcome = ParseOutcome.UnsupportedLinkType;
                break;
        }

        return result;
    }

    private static void ParseEthernet(ReadOnlySpan<byte> data, ParsedHeaders result)
    {
        // Destination MAC (6), source MAC (6), EtherType (2). The MACs are skipped, never read.
        if (data.Length < 14) { result.Outcome = ParseOutcome.Truncated; return; }
        ushort etherType = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(12, 2));
        int offset = 14;

        for (int tags = 0; etherType is EtherTypeVlan or EtherTypeQinQ; tags++)
        {
            if (tags == MaxVlanTags) { result.Outcome = ParseOutcome.Malformed; return; }
            // Tag control information (2), then the next EtherType (2).
            if (data.Length < offset + 4) { result.Outcome = ParseOutcome.Truncated; return; }
            etherType = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset + 2, 2));
            offset += 4;
        }

        ParseByEtherType(etherType, data[offset..], result);
    }

    private static void ParseByEtherType(ushort etherType, ReadOnlySpan<byte> rest, ParsedHeaders result)
    {
        switch (etherType)
        {
            case EtherTypeIpv4: ParseIpv4(rest, result); break;
            case EtherTypeIpv6: ParseIpv6(rest, result); break;
            case EtherTypeArp: ParseArp(rest, result); break;
            default: result.Outcome = ParseOutcome.NotIp; break;
        }
    }

    private static void ParseArp(ReadOnlySpan<byte> arp, ParsedHeaders result)
    {
        // RFC 826: hardware type (2), protocol type (2), hardware and protocol address lengths (1 each), operation (2), then
        // sender MAC (6), sender IPv4 (4), target MAC (6), target IPv4 (4). The MACs are skipped, never read.
        result.Transport = Transports.Arp;
        if (arp.Length < 8) { result.Outcome = ParseOutcome.Truncated; return; }
        if (!arp[..6].SequenceEqual(ArpEthernetIpv4)) { result.Outcome = ParseOutcome.Malformed; return; }
        if (arp.Length < 28) { result.Outcome = ParseOutcome.Truncated; return; }
        result.Source = new IPAddress(arp.Slice(14, 4));
        result.Destination = new IPAddress(arp.Slice(24, 4));
    }

    /// <summary>The start of every ARP header for IPv4 over Ethernet: types 1 and 0x0800, address lengths 6 and 4.</summary>
    private static ReadOnlySpan<byte> ArpEthernetIpv4 => [0, 1, 0x08, 0x00, 6, 4];

    private static void ParseRawIp(ReadOnlySpan<byte> data, ParsedHeaders result)
    {
        if (data.Length < 1) { result.Outcome = ParseOutcome.Truncated; return; }
        switch (data[0] >> 4)
        {
            case 4: ParseIpv4(data, result); break;
            case 6: ParseIpv6(data, result); break;
            default: result.Outcome = ParseOutcome.Malformed; break;
        }
    }

    private static void ParseIpv4(ReadOnlySpan<byte> ip, ParsedHeaders result)
    {
        if (ip.Length < 20) { result.Outcome = ParseOutcome.Truncated; return; }
        if (ip[0] >> 4 != 4) { result.Outcome = ParseOutcome.Malformed; return; }

        int headerLength = (ip[0] & 0x0F) * 4;
        if (headerLength < 20) { result.Outcome = ParseOutcome.Malformed; return; }
        if (ip.Length < headerLength) { result.Outcome = ParseOutcome.Truncated; return; }

        int totalLength = BinaryPrimitives.ReadUInt16BigEndian(ip.Slice(2, 2));
        if (totalLength < headerLength) { result.Outcome = ParseOutcome.Malformed; return; }

        int fragmentOffset = BinaryPrimitives.ReadUInt16BigEndian(ip.Slice(6, 2)) & 0x1FFF;
        byte protocol = ip[9];

        result.IpVersion = 4;
        result.Source = new IPAddress(ip.Slice(12, 4));
        result.Destination = new IPAddress(ip.Slice(16, 4));

        // The total length bounds the transport header, so Ethernet padding is never mistaken for it.
        int end = Math.Min(totalLength, ip.Length);
        ReadOnlySpan<byte> transport = ip[headerLength..end];

        if (fragmentOffset != 0)
        {
            result.IsLaterFragment = true;
            result.Transport = TransportName(protocol, ipVersion: 4);
            return;
        }

        ParseTransport(protocol, ipVersion: 4, transport, result);
    }

    private static void ParseIpv6(ReadOnlySpan<byte> ip, ParsedHeaders result)
    {
        if (ip.Length < 40) { result.Outcome = ParseOutcome.Truncated; return; }
        if (ip[0] >> 4 != 6) { result.Outcome = ParseOutcome.Malformed; return; }

        int payloadLength = BinaryPrimitives.ReadUInt16BigEndian(ip.Slice(4, 2));
        byte next = ip[6];

        result.IpVersion = 6;
        result.Source = new IPAddress(ip.Slice(8, 16));
        result.Destination = new IPAddress(ip.Slice(24, 16));

        // A payload length of 0 means a jumbogram (RFC 2675); then the captured bytes are the only bound.
        ReadOnlySpan<byte> rest = ip[40..];
        if (payloadLength != 0 && payloadLength < rest.Length)
        {
            rest = rest[..payloadLength];
        }

        for (int count = 0; ; count++)
        {
            switch (next)
            {
                case Ipv6HopByHop or Ipv6Routing or Ipv6DestinationOptions or Ipv6AuthenticationHeader:
                {
                    if (count == MaxIpv6ExtensionHeaders) { result.Outcome = ParseOutcome.Malformed; return; }
                    if (rest.Length < 2) { result.Outcome = ParseOutcome.Truncated; return; }
                    // RFC 8200 section 4: length in 8-octet units, not counting the first 8.
                    // RFC 4302 section 2.2: the AH length is in 4-octet units, minus 2.
                    int length = next == Ipv6AuthenticationHeader ? (rest[1] + 2) * 4 : (rest[1] + 1) * 8;
                    if (rest.Length < length) { result.Outcome = ParseOutcome.Truncated; return; }
                    next = rest[0];
                    rest = rest[length..];
                    break;
                }

                case Ipv6Fragment:
                {
                    if (count == MaxIpv6ExtensionHeaders) { result.Outcome = ParseOutcome.Malformed; return; }
                    if (rest.Length < 8) { result.Outcome = ParseOutcome.Truncated; return; }
                    int fragmentOffset = BinaryPrimitives.ReadUInt16BigEndian(rest.Slice(2, 2)) >> 3;
                    next = rest[0];
                    rest = rest[8..];
                    if (fragmentOffset != 0)
                    {
                        result.IsLaterFragment = true;
                        result.Transport = TransportName(next, ipVersion: 6);
                        return;
                    }

                    break;
                }

                default:
                    ParseTransport(next, ipVersion: 6, rest, result);
                    return;
            }
        }
    }

    private static string TransportName(byte protocol, int ipVersion) => protocol switch
    {
        ProtocolTcp => Transports.Tcp,
        ProtocolUdp => Transports.Udp,
        ProtocolIcmp when ipVersion == 4 => Transports.Icmp,
        ProtocolIcmpv6 when ipVersion == 6 => Transports.Icmp,
        _ => Transports.Other,
    };

    private static void ParseTransport(byte protocol, int ipVersion, ReadOnlySpan<byte> header, ParsedHeaders result)
    {
        result.Transport = TransportName(protocol, ipVersion);
        switch (result.Transport)
        {
            case Transports.Tcp:
            {
                if (header.Length < 20) { result.Outcome = ParseOutcome.Truncated; return; }
                int dataOffset = (header[12] >> 4) * 4;
                if (dataOffset < 20) { result.Outcome = ParseOutcome.Malformed; return; }
                result.SourcePort = BinaryPrimitives.ReadUInt16BigEndian(header[..2]);
                result.DestinationPort = BinaryPrimitives.ReadUInt16BigEndian(header.Slice(2, 2));
                result.TcpFlags = header[13];
                return;
            }

            case Transports.Udp:
            {
                if (header.Length < 8) { result.Outcome = ParseOutcome.Truncated; return; }
                int udpLength = BinaryPrimitives.ReadUInt16BigEndian(header.Slice(4, 2));
                // 0 is allowed in IPv6 jumbograms (RFC 2675); anything else below 8 is impossible.
                if (udpLength is > 0 and < 8) { result.Outcome = ParseOutcome.Malformed; return; }
                result.SourcePort = BinaryPrimitives.ReadUInt16BigEndian(header[..2]);
                result.DestinationPort = BinaryPrimitives.ReadUInt16BigEndian(header.Slice(2, 2));
                return;
            }

            case Transports.Icmp:
                // Type (1), code (1), checksum (2). Nothing from the ICMP header is exported yet.
                if (header.Length < 4) { result.Outcome = ParseOutcome.Truncated; }
                return;

            default:
                return;
        }
    }
}
