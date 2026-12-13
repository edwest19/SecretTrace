// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using SecretTrace.Capture;
using SecretTrace.Capture.Native;
using static SecretTrace.Tests.SyntheticFrames;

namespace SecretTrace.Tests;

/// <summary>
/// ST-004 / V-004 (unit part) and ST-008: the session record reports limits, counters, libpcap's drop statistics
/// and errors as they are, never invents zeros, and never claims more than the selected interface. Failures and
/// cancellation end the capture cleanly. The visibility experiment itself is manual (docs/NETWORK_VISIBILITY.md).
/// </summary>
[TestClass]
public sealed class SessionTests
{
    [TestMethod]
    public void SessionRecord_MatchesVersionTwoByteForByte()
    {
        // Expected line written by hand from docs/OBSERVATION_SCHEMA.md "Session record version 2", not from the C#.
        const string expected =
            "{\"sessionSchemaVersion\":2,\"captureId\":\"c-20261212T193000Z-0a1b2c3d\",\"interfaceName\":\"eth0\","
            + "\"linkType\":1,\"linkTypeSupported\":true,\"promiscuous\":false,"
            + "\"limits\":{\"durationSeconds\":60,\"packetCount\":1000,\"snapLength\":128,\"maxOutputBytes\":10000000},"
            + "\"clock\":{\"source\":\"libpcap\",\"precision\":\"microsecond\"},"
            + "\"startedUtc\":\"2026-12-12T19:30:00.000000Z\",\"endedUtc\":\"2026-12-12T19:31:00.123456Z\","
            + "\"stopReason\":\"output-cap\",\"privilegesDropped\":true,\"observationsWritten\":0,"
            + "\"observationBytes\":0,\"retentionDeleted\":4,"
            + "\"parse\":null,\"libpcapStats\":{\"received\":7,\"dropped\":1,\"interfaceDropped\":0},"
            + "\"errors\":[],\"warnings\":[\"activate-warning\"],\"visibility\":\"selected-interface-only\"}\n";

        var record = new SessionRecord
        {
            CaptureId = "c-20261212T193000Z-0a1b2c3d",
            InterfaceName = "eth0",
            LinkType = 1,
            LinkTypeSupported = true,
            Limits = new CaptureLimits(),
            StartedUtc = new DateTimeOffset(2026, 12, 12, 19, 30, 0, TimeSpan.Zero),
            EndedUtc = new DateTimeOffset(2026, 12, 12, 19, 31, 0, TimeSpan.Zero).AddTicks(1_234_567),
            StopReason = StopReasons.OutputCap,
            PrivilegesDropped = true,
            RetentionDeleted = 4,
            Statistics = new LibpcapStatistics(7, 1, 0),
            Warnings = [CaptureErrors.ActivateWarning],
        };

        Assert.AreEqual(expected, record.Serialize());
    }

    [TestMethod]
    public void Statistics_AreReportedAsLibpcapGivesThem_OrNullWhenUnavailable()
    {
        using (var kit = new CaptureTestKit())
        {
            kit.WriteSyntheticKey();
            kit.Pcap.StatsValue = new PcapStatistics { Received = 41, Dropped = 3, InterfaceDropped = 2 };
            kit.Pcap.Reads.Enqueue(FakeRead.End());

            Assert.AreEqual(0, kit.Run());
            StringAssert.Contains(kit.Session(), "\"libpcapStats\":{\"received\":41,\"dropped\":3,\"interfaceDropped\":2}");
            StringAssert.Contains(kit.Console, "libpcap received 41, dropped 3, interface dropped 2");
        }

        using (var kit = new CaptureTestKit())
        {
            kit.WriteSyntheticKey();
            kit.Pcap.StatsResult = Pcap.Error;
            kit.Pcap.Reads.Enqueue(FakeRead.End());

            Assert.AreEqual(0, kit.Run());
            StringAssert.Contains(kit.Session(), "\"libpcapStats\":null");
            StringAssert.Contains(kit.Console, "libpcap statistics unavailable");
        }
    }

    [TestMethod]
    public void Capture_NeverClaimsMoreThanTheSelectedInterface()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        kit.Pcap.QueueFrame(EthernetIpv4TcpSyn());
        kit.Pcap.Reads.Enqueue(FakeRead.End());

        Assert.AreEqual(0, kit.Run());

        StringAssert.EndsWith(kit.Session(), ",\"visibility\":\"selected-interface-only\"}\n");
        StringAssert.Contains(kit.Console, "Only traffic that reached this one interface is included (not the whole network).");
        StringAssert.Contains(kit.Session(), "\"parse\":{\"frames\":1,\"parsed\":1,");
        StringAssert.Contains(kit.Session(), "\"promiscuous\":false");
    }

    [TestMethod]
    public void UnsupportedLinkType_IsRecordedAndEveryFrameStillCounted()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        kit.Pcap.DataLinkValue = 127; // LINKTYPE_IEEE802_11_RADIOTAP: not supported
        kit.Pcap.QueueFrame(EthernetIpv4TcpSyn());
        kit.Pcap.Reads.Enqueue(FakeRead.End());

        Assert.AreEqual(0, kit.Run());

        StringAssert.Contains(kit.Session(), "\"linkType\":127,\"linkTypeSupported\":false");
        StringAssert.Contains(kit.Session(), "\"unsupportedLinkType\":1");
        StringAssert.Contains(kit.Session(), "\"observationsWritten\":1");
    }

    [TestMethod]
    public void Cancellation_StopsTheCaptureAndStillWritesTheSessionRecord()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        using var cancellation = new CancellationTokenSource();
        kit.Pcap.QueueFrame(EthernetIpv4TcpSyn());
        kit.Pcap.OnTimeout = cancellation.Cancel;

        Assert.AreEqual(0, kit.Run(cancellation: cancellation.Token));

        StringAssert.Contains(kit.Session(), "\"stopReason\":\"cancelled\"");
        StringAssert.Contains(kit.Session(), "\"observationsWritten\":1");
        Assert.AreEqual(1, kit.Pcap.CloseCount);
    }

    [TestMethod]
    public void Cancellation_WakesABlockedReadAtOnce()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        using var cancellation = new CancellationTokenSource();
        int waited = 0;
        kit.Pcap.BlockWhenIdle = () =>
        {
            kit.Clock.Advance(TimeSpan.FromSeconds(1));
            if (++waited == 3)
            {
                cancellation.Cancel(); // Ctrl+C three seconds into a read that is waiting for packets
            }
        };

        Assert.AreEqual(0, kit.Run(cancellation: cancellation.Token));

        StringAssert.Contains(kit.Session(), "\"stopReason\":\"cancelled\"");
        StringAssert.Contains(kit.Session(), "\"endedUtc\":\"2026-12-12T19:30:03.000000Z\"");
    }

    [TestMethod]
    public void PermissionDenied_IsRecordedAsAFixedCode()
    {
        using var kit = new CaptureTestKit(libc: new FakeLibc(uid: 1000), environment: _ => null);
        kit.WriteSyntheticKey();
        kit.Pcap.ActivateResult = Pcap.ErrorPermissionDenied;

        Assert.AreEqual(1, kit.Run());

        StringAssert.Contains(kit.Session(), "\"stopReason\":\"error\"");
        StringAssert.Contains(kit.Session(), "\"errors\":[\"permission-denied\"]");
        StringAssert.Contains(kit.Session(), "\"linkType\":null,\"linkTypeSupported\":null");
        StringAssert.Contains(kit.Console, "permission-denied");
        Assert.IsFalse(kit.OutputFiles().Any(f => f.EndsWith(".jsonl", StringComparison.Ordinal)));
        Assert.AreEqual(1, kit.Pcap.CloseCount, "a handle that failed to activate is closed");
    }

    [TestMethod]
    public void ReadError_StopsTheCaptureWithReadFailed()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        kit.Pcap.QueueFrame(EthernetIpv4TcpSyn());
        kit.Pcap.Reads.Enqueue(FakeRead.Error());
        kit.Pcap.QueueFrame(EthernetIpv4TcpSyn());

        Assert.AreEqual(1, kit.Run());

        StringAssert.Contains(kit.Session(), "\"stopReason\":\"error\"");
        StringAssert.Contains(kit.Session(), "\"errors\":[\"read-failed\"]");
        StringAssert.Contains(kit.Session(), "\"observationsWritten\":1");
        Assert.HasCount(1, kit.Pcap.Reads, "nothing is read after an error");
    }
}
