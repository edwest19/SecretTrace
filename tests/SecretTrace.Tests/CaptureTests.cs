// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Runtime.InteropServices;
using SecretTrace.Capture;
using SecretTrace.Capture.Native;
using SecretTrace.Core;
using static SecretTrace.Tests.SyntheticFrames;

namespace SecretTrace.Tests;

/// <summary>
/// ST-003 / V-003 (unit part): passive capture through libpcap with explicit, capped limits. The live part
/// (controlled traffic and a timeout on win10dev) is a manual run recorded in docs/findings/.
/// </summary>
[TestClass]
public sealed class CaptureTests
{
    [TestMethod]
    public void Limits_DefaultToSixtySecondsAThousandPacketsAnd128Bytes()
    {
        var limits = new CaptureLimits();

        Assert.AreEqual(60, limits.DurationSeconds);
        Assert.AreEqual(1000, limits.PacketCount);
        Assert.AreEqual(128, limits.SnapLength);
        Assert.IsNull(limits.Validate());
    }

    [TestMethod]
    public void Limits_EnforceTheHardCapsAtTheirBoundaries()
    {
        Assert.IsNull(new CaptureLimits { DurationSeconds = 3600 }.Validate());
        Assert.IsNotNull(new CaptureLimits { DurationSeconds = 3601 }.Validate());
        Assert.IsNotNull(new CaptureLimits { DurationSeconds = 0 }.Validate());
        Assert.IsNull(new CaptureLimits { DurationSeconds = 1 }.Validate());
        Assert.IsNull(new CaptureLimits { PacketCount = 1_000_000 }.Validate());
        Assert.IsNotNull(new CaptureLimits { PacketCount = 1_000_001 }.Validate());
        Assert.IsNotNull(new CaptureLimits { PacketCount = 0 }.Validate());
        Assert.IsNull(new CaptureLimits { SnapLength = 262144 }.Validate());
        Assert.IsNotNull(new CaptureLimits { SnapLength = 262145 }.Validate());
        Assert.IsNotNull(new CaptureLimits { SnapLength = 0 }.Validate());
    }

    [TestMethod]
    public void Cli_RefusesBadLimitsBeforeOpeningAnything()
    {
        foreach (string[] extra in new[]
        {
            new[] { "--duration", "3601" }, new[] { "--count", "1000001" }, new[] { "--snaplen", "0" },
            new[] { "--duration", "-5" }, new[] { "--count", "1e3" }, new[] { "--promisc", "1" },
        })
        {
            using var kit = new CaptureTestKit();
            kit.WriteSyntheticKey();
            var console = new StringWriter();
            string[] args = ["capture", "--interface", "eth0", "--key", kit.KeyPath, "--out", kit.OutputDirectory, .. extra];

            int exit = Cli.Program.Run(args, console, new LibpcapAdapter(kit.Pcap),
                () => new CaptureCommand(new LibpcapAdapter(kit.Pcap), new Privileges(kit.Libc, kit.Environment), kit.Clock), default);

            Assert.AreEqual(2, exit, string.Join(' ', extra));
            Assert.IsFalse(kit.Pcap.Calls.Any(c => c.StartsWith("create", StringComparison.Ordinal)));
        }
    }

    [TestMethod]
    public void Open_SetsPromiscuousOffAndTheSnapLengthBeforeActivating()
    {
        using var pcap = new FakeLibpcap();

        using CaptureHandle? handle = new LibpcapAdapter(pcap).Open("eth0", 96, out string? error, out _);

        Assert.IsNotNull(handle);
        Assert.IsNull(error);
        Assert.AreEqual(0, pcap.PromiscuousSetTo);
        Assert.AreEqual(96, pcap.SnapLengthSetTo);
        Assert.AreEqual(250, pcap.TimeoutSetTo);
        Assert.IsLessThan(pcap.Calls.IndexOf("activate"), pcap.Calls.IndexOf("set_promisc"));
        Assert.IsLessThan(pcap.Calls.IndexOf("activate"), pcap.Calls.IndexOf("set_snaplen"));
        Assert.AreEqual("create:eth0", pcap.Calls[0]);
    }

    [TestMethod]
    public void NativeStructs_MatchTheLibpcapHeaderLayoutOn64BitLinux()
    {
        // From pcap/pcap.h (libpcap 1.10.4) with LP64 sizes: timeval is two 8-byte longs; pointers are 8 bytes.
        Assert.AreEqual(24, Marshal.SizeOf<PcapPacketHeader>());
        Assert.AreEqual(16, (int)Marshal.OffsetOf<PcapPacketHeader>(nameof(PcapPacketHeader.CapturedLength)));
        Assert.AreEqual(20, (int)Marshal.OffsetOf<PcapPacketHeader>(nameof(PcapPacketHeader.WireLength)));
        Assert.AreEqual(12, Marshal.SizeOf<PcapStatistics>());
        Assert.AreEqual(8, (int)Marshal.OffsetOf<PcapInterface>(nameof(PcapInterface.Name)));
        Assert.AreEqual(24, (int)Marshal.OffsetOf<PcapInterface>(nameof(PcapInterface.Addresses)));
        Assert.AreEqual(32, (int)Marshal.OffsetOf<PcapInterface>(nameof(PcapInterface.Flags)));
        Assert.AreEqual(8, (int)Marshal.OffsetOf<PcapAddress>(nameof(PcapAddress.Address)));
        Assert.AreEqual(40, Marshal.SizeOf<PcapAddress>());
    }

    [TestMethod]
    public void Sockaddr_ReadsOnlyIpv4AndIpv6_NeverALinkLayerAddress()
    {
        Assert.AreEqual(LocalV4, Sockaddr.Parse(FakeLibpcap.SockaddrBytes(LocalV4)));
        Assert.AreEqual(LocalV6, Sockaddr.Parse(FakeLibpcap.SockaddrBytes(LocalV6)));
        Assert.IsNull(Sockaddr.Parse(FakeLibpcap.PacketSockaddr()));
        Assert.IsNull(Sockaddr.Parse(FakeLibpcap.SockaddrBytes(LocalV4)[..7]));
        Assert.IsNull(Sockaddr.Parse([]));
    }

    [TestMethod]
    public void Handle_ReadsTimeLengthsAndBytesFromThePacketHeader()
    {
        using var pcap = new FakeLibpcap();
        byte[] frame = EthernetIpv4TcpSyn();
        pcap.QueueFrame(frame, seconds: 1_765_000_000, microseconds: 654_321, snapLength: 64);
        pcap.Reads.Enqueue(new FakeRead(1, frame[..10], 1, 0, 10, 9)); // wire shorter than captured: inconsistent
        pcap.Reads.Enqueue(new FakeRead(1, frame[..65], 1, 0, 65, 65)); // more than the snap length: refused

        using CaptureHandle handle = new LibpcapAdapter(pcap).Open("eth0", 64, out _, out _)!;

        Assert.AreEqual(ReadOutcome.Frame, handle.Next(out ReadOnlyMemory<byte> data, out DateTimeOffset time, out int? wire));
        CollectionAssert.AreEqual(frame[..64], data.ToArray());
        Assert.AreEqual(frame.Length, wire);
        Assert.AreEqual(DateTimeOffset.FromUnixTimeSeconds(1_765_000_000).AddTicks(6_543_210), time);
        Assert.AreEqual(ReadOutcome.Frame, handle.Next(out _, out _, out int? inconsistent));
        Assert.IsNull(inconsistent);
        Assert.AreEqual(ReadOutcome.Failed, handle.Next(out _, out _, out _));
        Assert.AreEqual(ReadOutcome.Timeout, handle.Next(out _, out _, out _));
    }

    [TestMethod]
    public void Capture_StopsAtThePacketCount()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        for (int i = 0; i < 5; i++)
        {
            kit.Pcap.QueueFrame(EthernetIpv4TcpSyn(), microseconds: i);
        }

        Assert.AreEqual(0, kit.Run(limits: new CaptureLimits { PacketCount = 3 }));

        Assert.HasCount(3, kit.Observations().Split('\n', StringSplitOptions.RemoveEmptyEntries));
        StringAssert.Contains(kit.Session(), "\"stopReason\":\"packet-count\"");
        Assert.HasCount(2, kit.Pcap.Reads, "no packet is read past the count");
    }

    [TestMethod]
    public void Capture_StopsWhenTheDurationIsReached()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        int timeouts = 0;
        kit.Pcap.OnTimeout = () =>
        {
            timeouts++;
            kit.Clock.Advance(TimeSpan.FromSeconds(1));
        };

        Assert.AreEqual(0, kit.Run(limits: new CaptureLimits { DurationSeconds = 5 }));

        Assert.AreEqual(5, timeouts);
        StringAssert.Contains(kit.Session(), "\"stopReason\":\"duration\"");
        StringAssert.Contains(kit.Session(), "\"startedUtc\":\"2026-12-12T19:30:00.000000Z\",\"endedUtc\":\"2026-12-12T19:30:05.000000Z\"");
    }

    [TestMethod]
    public void Capture_OnAQuietInterface_EndsAtTheDurationEvenIfAReadBlocks()
    {
        // Live on win10dev, 2026-12-12: a 30 s capture ran 47 s, because on Linux a read does not time out until a
        // packet arrives. The fake read below blocks the same way until pcap_breakloop is called.
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        kit.Pcap.QueueFrame(EthernetIpv4TcpSyn());
        kit.Pcap.BlockWhenIdle = () => kit.Clock.Advance(TimeSpan.FromSeconds(1));

        Assert.AreEqual(0, kit.Run(limits: new CaptureLimits { DurationSeconds = 30 }));

        StringAssert.Contains(kit.Session(), "\"startedUtc\":\"2026-12-12T19:30:00.000000Z\",\"endedUtc\":\"2026-12-12T19:30:30.000000Z\"");
        StringAssert.Contains(kit.Session(), "\"stopReason\":\"duration\"");
        StringAssert.Contains(kit.Session(), "\"observationsWritten\":1");
        Assert.AreEqual(1, kit.Pcap.BreakCount);
    }

    /// <summary>
    /// A live raw-IP interface (a tun device, a VPN) reports DLT_RAW, 12 on Linux; the ST-009 review saw libpcap 1.10.4
    /// return 12 for a live tun interface (docs/findings/2026-12-13-ST-009-independent-review.md, D1). The literal 12 is
    /// used on purpose, not <see cref="LinkTypes.Raw"/>.
    /// </summary>
    [TestMethod]
    public void Capture_OnARawIpInterface_ParsesTheFramesLibpcapReportsAsDltRaw()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        kit.Pcap.DataLinkValue = 12;
        kit.Pcap.QueueFrame(Ipv4(LocalV4, RemoteV4, 17, Udp(40000, 53, SecretPayload)), microseconds: 1);
        kit.Pcap.Reads.Enqueue(FakeRead.End());

        Assert.AreEqual(0, kit.Run());

        string[] lines = kit.Observations().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.HasCount(1, lines);
        StringAssert.Contains(lines[0], "\"ipVersion\":4,\"transport\":\"udp\"");
        StringAssert.Contains(kit.Session(), "\"linkType\":12,\"linkTypeSupported\":true");
        StringAssert.Contains(kit.Session(), "\"parsed\":1,");
        StringAssert.Contains(kit.Session(), "\"unsupportedLinkType\":0,");
    }

    [TestMethod]
    public void Capture_WritesObservationsInCaptureOrderWithTheHandlesLinkType()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        kit.Pcap.DataLinkValue = LinkTypes.LinuxSll2;
        kit.Pcap.QueueFrame(LinuxSll2(EtherTypeIpv4, Ipv4(LocalV4, RemoteV4, 17, Udp(40000, 53, SecretPayload))), microseconds: 1);
        kit.Pcap.QueueFrame(LinuxSll2(EtherTypeIpv4, Ipv4(RemoteV4, LocalV4, 17, Udp(53, 40000, SecretPayload))), microseconds: 2);
        kit.Pcap.Reads.Enqueue(FakeRead.End());

        Assert.AreEqual(0, kit.Run());

        string[] lines = kit.Observations().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.HasCount(2, lines);
        StringAssert.StartsWith(lines[0], "{\"schemaVersion\":1,\"sequence\":0,");
        StringAssert.Contains(lines[0], "\"interfaceId\":\"eth0\",\"direction\":\"out\",\"ipVersion\":4,\"transport\":\"udp\"");
        StringAssert.StartsWith(lines[1], "{\"schemaVersion\":1,\"sequence\":1,");
        StringAssert.Contains(lines[1], "\"direction\":\"in\"");
        StringAssert.Contains(kit.Session(), "\"linkType\":276,\"linkTypeSupported\":true");
        StringAssert.Contains(kit.Session(), "\"stopReason\":\"ended\"");
    }
}
