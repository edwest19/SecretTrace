// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using SecretTrace.Core;
using static SecretTrace.Tests.SyntheticFrames;

namespace SecretTrace.Tests;

/// <summary>ST-005 / V-005: metadata-only parsing of synthetic frames, including truncated and malformed ones.</summary>
[TestClass]
public sealed class HeaderParserTests
{
    [TestMethod]
    public void EthernetIpv4Tcp_ReadsAddressesPortsAndFlags()
    {
        ParsedHeaders headers = HeaderParser.Parse(LinkTypes.Ethernet, EthernetIpv4TcpSyn());

        Assert.AreEqual(ParseOutcome.Parsed, headers.Outcome);
        Assert.AreEqual(4, headers.IpVersion);
        Assert.AreEqual(Transports.Tcp, headers.Transport);
        Assert.AreEqual(LocalV4, headers.Source);
        Assert.AreEqual(RemoteV4, headers.Destination);
        Assert.AreEqual(51000, headers.SourcePort);
        Assert.AreEqual(443, headers.DestinationPort);
        Assert.AreEqual(0x02, headers.TcpFlags);
        Assert.IsFalse(headers.IsLaterFragment);
    }

    [TestMethod]
    public void EthernetIpv6Udp_ReadsAddressesAndPorts()
    {
        byte[] frame = Ethernet(EtherTypeIpv6, Ipv6(RemoteV6, LocalV6, 17, Udp(53, 40000, SecretPayload)));

        ParsedHeaders headers = HeaderParser.Parse(LinkTypes.Ethernet, frame);

        Assert.AreEqual(ParseOutcome.Parsed, headers.Outcome);
        Assert.AreEqual(6, headers.IpVersion);
        Assert.AreEqual(Transports.Udp, headers.Transport);
        Assert.AreEqual(RemoteV6, headers.Source);
        Assert.AreEqual(LocalV6, headers.Destination);
        Assert.AreEqual(53, headers.SourcePort);
        Assert.AreEqual(40000, headers.DestinationPort);
        Assert.IsNull(headers.TcpFlags);
    }

    [TestMethod]
    public void VlanTags_OneAndTwoAreSkipped_ThreeIsMalformed()
    {
        byte[] ip = Ipv4(LocalV4, RemoteV4, 17, Udp(40000, 53, SecretPayload));

        ParsedHeaders single = HeaderParser.Parse(LinkTypes.Ethernet, Ethernet(EtherTypeIpv4, ip, EtherTypeVlan));
        ParsedHeaders qinq = HeaderParser.Parse(LinkTypes.Ethernet, Ethernet(EtherTypeIpv4, ip, EtherTypeQinQ, EtherTypeVlan));
        ParsedHeaders three = HeaderParser.Parse(LinkTypes.Ethernet, Ethernet(EtherTypeIpv4, ip, EtherTypeQinQ, EtherTypeVlan, EtherTypeVlan));

        Assert.AreEqual(ParseOutcome.Parsed, single.Outcome);
        Assert.AreEqual(53, single.DestinationPort);
        Assert.AreEqual(ParseOutcome.Parsed, qinq.Outcome);
        Assert.AreEqual(53, qinq.DestinationPort);
        Assert.AreEqual(ParseOutcome.Malformed, three.Outcome);
        Assert.IsNull(three.IpVersion);
    }

    /// <summary>
    /// The supported link types are the DLT values <c>pcap_datalink()</c> returns on Linux. Expected numbers come from
    /// https://www.tcpdump.org/linktypes.html (LINKTYPE_RAW 101 is stored as DLT_RAW, 12 on Linux) and libpcap 1.10.4's
    /// pcap/dlt.h, as probed in docs/findings/2026-12-13-ST-009-independent-review.md (D1); not from the C# under test.
    /// </summary>
    [TestMethod]
    public void LinkTypes_AreTheValuesPcapDatalinkReturnsOnLinux()
    {
        int[] supported = [1, 12, 113, 228, 229, 276];
        foreach (int value in supported)
        {
            Assert.IsTrue(LinkTypes.IsSupported(value), $"link type {value}");
        }

        Assert.IsFalse(LinkTypes.IsSupported(101), "101 is the savefile number; a live handle never reports it on Linux");
        Assert.IsFalse(LinkTypes.IsSupported(14), "14 is DLT_RAW only on OpenBSD");
    }

    [TestMethod]
    public void OtherLinkTypes_LinuxCookedAndRawIp_AreParsed()
    {
        byte[] ipv4 = Ipv4(LocalV4, RemoteV4, 6, Tcp(51000, 443, 0x18, SecretPayload));
        byte[] ipv6 = Ipv6(LocalV6, RemoteV6, 6, Tcp(51000, 443, 0x18, SecretPayload));

        var cases = new (string Name, int LinkType, byte[] Data, int Version)[]
        {
            ("SLL", LinkTypes.LinuxSll, LinuxSll(EtherTypeIpv4, ipv4), 4),
            ("SLL2", LinkTypes.LinuxSll2, LinuxSll2(EtherTypeIpv6, ipv6), 6),
            ("RAW v4", LinkTypes.Raw, ipv4, 4),
            ("RAW v6", LinkTypes.Raw, ipv6, 6),
            ("IPV4", LinkTypes.Ipv4, ipv4, 4),
            ("IPV6", LinkTypes.Ipv6, ipv6, 6),
        };

        foreach (var c in cases)
        {
            ParsedHeaders headers = HeaderParser.Parse(c.LinkType, c.Data);
            Assert.AreEqual(ParseOutcome.Parsed, headers.Outcome, c.Name);
            Assert.AreEqual(c.Version, headers.IpVersion, c.Name);
            Assert.AreEqual(Transports.Tcp, headers.Transport, c.Name);
            Assert.AreEqual(443, headers.DestinationPort, c.Name);
            Assert.AreEqual(0x18, headers.TcpFlags, c.Name);
        }
    }

    [TestMethod]
    public void Ipv6ExtensionHeaders_AreWalkedToTheTransportHeader()
    {
        byte[] after = [.. Ipv6Extension(60), .. Ipv6Extension(44), .. Ipv6Fragment(6, 0), .. Tcp(51000, 22, 0x10, SecretPayload)];
        byte[] frame = Ethernet(EtherTypeIpv6, Ipv6(LocalV6, RemoteV6, 0, after));

        ParsedHeaders headers = HeaderParser.Parse(LinkTypes.Ethernet, frame);

        Assert.AreEqual(ParseOutcome.Parsed, headers.Outcome);
        Assert.AreEqual(Transports.Tcp, headers.Transport);
        Assert.AreEqual(22, headers.DestinationPort);
        Assert.AreEqual(0x10, headers.TcpFlags);
        Assert.IsFalse(headers.IsLaterFragment);
    }

    [TestMethod]
    public void TooManyIpv6ExtensionHeaders_IsMalformed()
    {
        var after = new List<byte>();
        for (int i = 0; i < HeaderParser.MaxIpv6ExtensionHeaders + 1; i++)
        {
            after.AddRange(Ipv6Extension(60));
        }

        after.AddRange(Tcp(51000, 22, 0x10, SecretPayload));
        byte[] frame = Ethernet(EtherTypeIpv6, Ipv6(LocalV6, RemoteV6, 60, [.. after]));

        ParsedHeaders headers = HeaderParser.Parse(LinkTypes.Ethernet, frame);

        Assert.AreEqual(ParseOutcome.Malformed, headers.Outcome);
        Assert.AreEqual(Transports.Unknown, headers.Transport);
        Assert.IsNull(headers.DestinationPort);
    }

    [TestMethod]
    public void LaterFragments_HaveNoPortsOrFlags()
    {
        byte[] tcp = Tcp(51000, 443, 0x02, SecretPayload);
        byte[] v4 = Ethernet(EtherTypeIpv4, Ipv4(LocalV4, RemoteV4, 6, tcp, fragmentOffsetUnits: 185));
        byte[] v6 = Ethernet(EtherTypeIpv6, Ipv6(LocalV6, RemoteV6, 44, [.. Ipv6Fragment(6, 185), .. tcp]));

        foreach (byte[] frame in new[] { v4, v6 })
        {
            ParsedHeaders headers = HeaderParser.Parse(LinkTypes.Ethernet, frame);
            Assert.AreEqual(ParseOutcome.Parsed, headers.Outcome);
            Assert.IsTrue(headers.IsLaterFragment);
            Assert.AreEqual(Transports.Tcp, headers.Transport);
            Assert.IsNotNull(headers.Source);
            Assert.IsNull(headers.SourcePort);
            Assert.IsNull(headers.DestinationPort);
            Assert.IsNull(headers.TcpFlags);
        }
    }

    [TestMethod]
    public void IcmpAndOtherProtocols_AreNamed()
    {
        ParsedHeaders icmp4 = HeaderParser.Parse(LinkTypes.Ethernet, Ethernet(EtherTypeIpv4, Ipv4(LocalV4, RemoteV4, 1, Icmp(8, 0, SecretPayload))));
        ParsedHeaders icmp6 = HeaderParser.Parse(LinkTypes.Ethernet, Ethernet(EtherTypeIpv6, Ipv6(LocalV6, RemoteV6, 58, Icmp(128, 0, SecretPayload))));
        ParsedHeaders gre = HeaderParser.Parse(LinkTypes.Ethernet, Ethernet(EtherTypeIpv4, Ipv4(LocalV4, RemoteV4, 47, SecretPayload)));
        // Protocol 58 is ICMPv6 only inside IPv6; inside IPv4 it is just another protocol.
        ParsedHeaders v4With58 = HeaderParser.Parse(LinkTypes.Ethernet, Ethernet(EtherTypeIpv4, Ipv4(LocalV4, RemoteV4, 58, SecretPayload)));

        Assert.AreEqual(Transports.Icmp, icmp4.Transport);
        Assert.AreEqual(Transports.Icmp, icmp6.Transport);
        Assert.AreEqual(Transports.Other, gre.Transport);
        Assert.AreEqual(Transports.Other, v4With58.Transport);
        foreach (ParsedHeaders headers in new[] { icmp4, icmp6, gre, v4With58 })
        {
            Assert.AreEqual(ParseOutcome.Parsed, headers.Outcome);
            Assert.IsNull(headers.SourcePort);
            Assert.IsNull(headers.TcpFlags);
        }
    }

    [TestMethod]
    public void NonIpAndUnsupportedLinkTypes_AreReportedNotGuessed()
    {
        ParsedHeaders lldp = HeaderParser.Parse(LinkTypes.Ethernet, Ethernet(EtherTypeLldp, Arp()));
        // 105 is LINKTYPE_IEEE802_11; the parser must not treat it as Ethernet.
        ParsedHeaders wifi = HeaderParser.Parse(105, EthernetIpv4TcpSyn());

        Assert.AreEqual(ParseOutcome.NotIp, lldp.Outcome);
        Assert.IsNull(lldp.IpVersion);
        Assert.IsNull(lldp.Source);
        Assert.AreEqual(Transports.Unknown, lldp.Transport);
        Assert.AreEqual(ParseOutcome.UnsupportedLinkType, wifi.Outcome);
        Assert.IsNull(wifi.IpVersion);
        Assert.IsNull(wifi.Source);
    }

    [TestMethod]
    public void Arp_ReadsSenderAndTarget_OnEveryLinkTypeThatCarriesIt()
    {
        byte[] request = Arp(LocalV4, RemoteV4);
        byte[] reply = Arp(RemoteV4, LocalV4, operation: 2);
        foreach ((string name, int linkType, byte[] frame, bool isRequest) in new[]
        {
            ("request", LinkTypes.Ethernet, Ethernet(EtherTypeArp, request), true),
            ("reply", LinkTypes.Ethernet, Ethernet(EtherTypeArp, reply), false),
            ("padded to 60 bytes", LinkTypes.Ethernet, Ethernet(EtherTypeArp, [.. request, .. new byte[18]]), true),
            ("VLAN tag", LinkTypes.Ethernet, Ethernet(EtherTypeArp, request, EtherTypeVlan), true),
            ("cooked v1", LinkTypes.LinuxSll, LinuxSll(EtherTypeArp, request), true),
            ("cooked v2", LinkTypes.LinuxSll2, LinuxSll2(EtherTypeArp, request), true),
        })
        {
            ParsedHeaders headers = HeaderParser.Parse(linkType, frame);
            Assert.AreEqual(ParseOutcome.Parsed, headers.Outcome, name);
            Assert.AreEqual("arp", headers.Transport, name);
            Assert.AreEqual(isRequest ? LocalV4 : RemoteV4, headers.Source, name);
            Assert.AreEqual(isRequest ? RemoteV4 : LocalV4, headers.Destination, name);
            Assert.IsNull(headers.IpVersion, name);
            Assert.IsNull(headers.SourcePort, name);
            Assert.IsNull(headers.DestinationPort, name);
            Assert.IsNull(headers.TcpFlags, name);
        }
    }

    [TestMethod]
    public void DamagedArp_IsCountedAndGivesNoAddresses()
    {
        byte[] full = Ethernet(EtherTypeArp, Arp());
        for (int length = 14; length < full.Length; length++)
        {
            AssertNoAddresses(ParseOutcome.Truncated, full[..length], $"length {length}");
        }

        // Hardware type, protocol type, hardware and protocol address length: anything but Ethernet and IPv4 moves the addresses.
        foreach (int offset in new[] { 0, 1, 2, 3, 4, 5 })
        {
            byte[] frame = Ethernet(EtherTypeArp, Arp());
            frame[14 + offset] ^= 0x10;
            AssertNoAddresses(ParseOutcome.Malformed, frame, $"byte {offset}");
        }

        static void AssertNoAddresses(ParseOutcome expected, byte[] frame, string name)
        {
            ParsedHeaders headers = HeaderParser.Parse(LinkTypes.Ethernet, frame);
            Assert.AreEqual(expected, headers.Outcome, name);
            Assert.AreEqual("arp", headers.Transport, name);
            Assert.IsNull(headers.Source, name);
            Assert.IsNull(headers.Destination, name);
        }
    }

    [TestMethod]
    public void EveryTruncationOfAValidFrame_IsReportedWithoutThrowing()
    {
        byte[] full = EthernetIpv4TcpSyn();
        const int headersEnd = 14 + 20 + 20;

        for (int length = 0; length < full.Length; length++)
        {
            ParsedHeaders headers = HeaderParser.Parse(LinkTypes.Ethernet, full.AsSpan(0, length));
            ParseOutcome expected = length < headersEnd ? ParseOutcome.Truncated : ParseOutcome.Parsed;
            Assert.AreEqual(expected, headers.Outcome, $"length {length}");
            if (length < 14 + 20)
            {
                Assert.IsNull(headers.IpVersion, $"length {length}");
                Assert.IsNull(headers.Source, $"length {length}");
            }

            if (length < headersEnd)
            {
                Assert.IsNull(headers.SourcePort, $"length {length}");
                Assert.IsNull(headers.TcpFlags, $"length {length}");
            }
        }
    }

    [TestMethod]
    public void MalformedHeaders_AreReported()
    {
        byte[] tcp = Tcp(51000, 443, 0x02, SecretPayload);
        byte[] rawVersion5 = new byte[40];
        rawVersion5[0] = 0x50;
        var cases = new (string Name, int LinkType, byte[] Data, bool IpKnown)[]
        {
            ("IPv4 header length below 20", LinkTypes.Ethernet, Ethernet(EtherTypeIpv4, Ipv4(LocalV4, RemoteV4, 6, tcp, headerWords: 4)), false),
            ("IPv4 total length below header", LinkTypes.Ethernet, Ethernet(EtherTypeIpv4, Ipv4(LocalV4, RemoteV4, 6, tcp, totalLengthOverride: 19)), false),
            ("IPv6 inside IPv4 EtherType", LinkTypes.Ethernet, Ethernet(EtherTypeIpv4, Ipv6(LocalV6, RemoteV6, 6, tcp)), false),
            ("IPv4 inside IPv6 EtherType", LinkTypes.Ethernet, Ethernet(EtherTypeIpv6, [.. Ipv4(LocalV4, RemoteV4, 6, tcp), .. new byte[40]]), false),
            ("Raw IP version 5", LinkTypes.Raw, rawVersion5, false),
            ("TCP data offset below 5", LinkTypes.Ethernet, Ethernet(EtherTypeIpv4, Ipv4(LocalV4, RemoteV4, 6, Tcp(51000, 443, 0x02, SecretPayload, dataOffsetWords: 4))), true),
            ("UDP length below 8", LinkTypes.Ethernet, Ethernet(EtherTypeIpv4, Ipv4(LocalV4, RemoteV4, 17, Udp(40000, 53, SecretPayload, lengthOverride: 7))), true),
        };

        foreach (var c in cases)
        {
            ParsedHeaders headers = HeaderParser.Parse(c.LinkType, c.Data);
            Assert.AreEqual(ParseOutcome.Malformed, headers.Outcome, c.Name);
            Assert.AreEqual(c.IpKnown, headers.IpVersion is not null, c.Name);
            Assert.IsNull(headers.SourcePort, c.Name);
            Assert.IsNull(headers.TcpFlags, c.Name);
        }
    }

    [TestMethod]
    public void Ipv4TotalLength_KeepsEthernetPaddingOutOfTheTransportHeader()
    {
        // IPv4 says the datagram is 20 + 4 bytes: a UDP header cut to 4 bytes. Ethernet then pads the frame.
        // Without the total-length bound, the padding would be read as the rest of the UDP header.
        byte[] ip = Ipv4(LocalV4, RemoteV4, 17, Udp(40000, 53, [])[..4]);
        byte[] frame = Ethernet(EtherTypeIpv4, [.. ip, .. new byte[22]]);

        ParsedHeaders headers = HeaderParser.Parse(LinkTypes.Ethernet, frame);

        Assert.AreEqual(ParseOutcome.Truncated, headers.Outcome);
        Assert.AreEqual(Transports.Udp, headers.Transport);
        Assert.IsNull(headers.DestinationPort);
    }

    [TestMethod]
    public void RandomBytes_NeverThrow()
    {
        // A fixed seed keeps the run reproducible (ST-010).
        var random = new Random(20261212);
        int[] linkTypes = [LinkTypes.Ethernet, LinkTypes.LinuxSll, LinkTypes.LinuxSll2, LinkTypes.Raw, LinkTypes.Ipv4, LinkTypes.Ipv6];
        byte[] seed = EthernetIpv4TcpSyn();

        for (int i = 0; i < 20000; i++)
        {
            byte[] data;
            if (i % 2 == 0)
            {
                data = new byte[random.Next(0, 120)];
                random.NextBytes(data);
            }
            else
            {
                // Mutate a few bytes of a valid frame, so the parser gets deep before it meets damage.
                data = (byte[])seed.Clone();
                for (int k = 0; k < 4; k++)
                {
                    data[random.Next(data.Length)] = (byte)random.Next(256);
                }
            }

            ParsedHeaders headers = HeaderParser.Parse(linkTypes[i % linkTypes.Length], data);
            Assert.IsTrue(Enum.IsDefined(headers.Outcome));
        }
    }
}
