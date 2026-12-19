// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Security.Cryptography;
using System.Text;
using SecretTrace.Capture;
using SecretTrace.Core;
using static SecretTrace.Tests.SyntheticFrames;

namespace SecretTrace.Tests;

/// <summary>
/// ST-008 / V-008 (M3): the observations file is capped (10,000,000 bytes by default, 1,000,000,000 at most), and a
/// capture at the packet-count cap keeps memory flat and gives byte-identical output for the same frames and key
/// (ST-006, ST-010). All synthetic; nothing touches a real interface.
/// </summary>
[TestClass]
public sealed class LimitsTests
{
    [TestMethod]
    public void OutputCap_DefaultsToTenMillionBytes_WithAOneBillionByteCap()
    {
        Assert.AreEqual(10_000_000L, new CaptureLimits().MaxOutputBytes);
        Assert.IsNull(new CaptureLimits { MaxOutputBytes = 1_000_000_000 }.Validate());
        Assert.IsNotNull(new CaptureLimits { MaxOutputBytes = 1_000_000_001 }.Validate());
        Assert.IsNotNull(new CaptureLimits { MaxOutputBytes = 0 }.Validate());
        Assert.IsNull(new CaptureLimits { MaxOutputBytes = 1 }.Validate());
    }

    [TestMethod]
    public void Cli_ReadsAndChecksTheOutputCap()
    {
        foreach ((string value, int expectedExit) in new[] { ("1000000001", 2), ("0", 2), ("10MB", 2), ("5000", 0) })
        {
            using var kit = new CaptureTestKit();
            kit.WriteSyntheticKey();
            kit.Pcap.Reads.Enqueue(FakeRead.End());
            var console = new StringWriter();
            string[] args = ["capture", "--interface", "eth0", "--key", kit.KeyPath, "--out", kit.OutputDirectory, "--max-output", value];

            int exit = Cli.Program.Run(args, console, new LibpcapAdapter(kit.Pcap),
                () => new CaptureCommand(new LibpcapAdapter(kit.Pcap), new Privileges(kit.Libc, kit.Environment), kit.Clock), default);

            Assert.AreEqual(expectedExit, exit, value);
            if (expectedExit == 0)
            {
                StringAssert.Contains(File.ReadAllText(kit.OutputFiles().Single(f => f.EndsWith(".session.json", StringComparison.Ordinal))), "\"maxOutputBytes\":5000");
            }
        }
    }

    [TestMethod]
    public void Capture_StopsBeforeALineWouldCrossTheOutputCap()
    {
        int lineBytes = MeasureOneLine();

        foreach ((long cap, int expectedLines) in new[] { (3L * lineBytes, 3), (3L * lineBytes - 1, 2), (lineBytes - 1L, 0) })
        {
            using var kit = new CaptureTestKit();
            kit.WriteSyntheticKey();
            for (int i = 0; i < 6; i++)
            {
                kit.Pcap.QueueFrame(EthernetIpv4TcpSyn(), microseconds: 100_000 + i);
            }

            Assert.AreEqual(0, kit.Run(limits: new CaptureLimits { MaxOutputBytes = cap }));

            long fileBytes = new FileInfo(kit.OutputFiles().Single(f => f.EndsWith(".jsonl", StringComparison.Ordinal))).Length;
            Assert.AreEqual(expectedLines * (long)lineBytes, fileBytes, $"cap {cap}");
            Assert.IsLessThanOrEqualTo(cap, fileBytes);
            StringAssert.Contains(kit.Session(), "\"stopReason\":\"output-cap\"");
            StringAssert.Contains(kit.Session(), $"\"observationsWritten\":{expectedLines},\"observationBytes\":{fileBytes},");
        }
    }

    [TestMethod]
    [DoNotParallelize]
    public void MillionFrameCapture_KeepsMemoryFlatAndIsByteForByteReproducible()
    {
        Soak first = RunSoak();
        Soak second = RunSoak();

        Assert.AreEqual(StopReasons.PacketCount, first.StopReason);
        Assert.AreEqual(1_000_000L, first.Lines);
        Assert.AreEqual(first.Hash, second.Hash, "same frames and key, same bytes");
        Assert.AreEqual(first.Bytes, second.Bytes);
        // Live managed heap sampled (after a full collection) every 100,000 lines: it must not grow with the frame count.
        Assert.IsLessThan(4_000_000L, first.HeapGrowth, $"heap grew by {first.HeapGrowth} bytes over a million frames");
    }

    private static int MeasureOneLine()
    {
        using var kit = new CaptureTestKit();
        kit.WriteSyntheticKey();
        kit.Pcap.QueueFrame(EthernetIpv4TcpSyn(), microseconds: 100_000);
        kit.Pcap.Reads.Enqueue(FakeRead.End());
        Assert.AreEqual(0, kit.Run());
        return Encoding.UTF8.GetByteCount(kit.Observations());
    }

    private sealed record Soak(string StopReason, long Lines, long Bytes, string Hash, long HeapGrowth);

    private static Soak RunSoak()
    {
        using var pcap = new FakeLibpcap();
        pcap.RepeatFrame(Ethernet(EtherTypeIpv6, Ipv6(RemoteV6, LocalV6, 17, Udp(53, 40000, SecretPayload))), 1_000_000);
        using CaptureHandle handle = new LibpcapAdapter(pcap).Open("eth0", CaptureLimits.DefaultSnapLength, out _, out _)!;
        using var pseudonymizer = new Pseudonymizer(TestKeys.SyntheticKey());
        var builder = new ObservationBuilder("soak-1", "eth0", pseudonymizer, new DirectionResolver([LocalV4, LocalV6]));
        using var sink = new HashingWriter();
        var limits = new CaptureLimits { PacketCount = 1_000_000, MaxOutputBytes = 1_000_000_000, DurationSeconds = 3600 };

        string stop = CaptureRunner.Run(handle, builder, new JsonlObservationWriter(sink), limits, new ManualClock(), () => { }, default, out _, out long bytes);

        return new Soak(stop, sink.Lines, bytes, sink.Finish(), sink.MaxHeap - sink.MinHeap);
    }

    /// <summary>Hashes what is written instead of keeping it, and samples the live heap every 100,000 lines.</summary>
    private sealed class HashingWriter : TextWriter
    {
        private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        private readonly byte[] one = new byte[4];

        public long Lines { get; private set; }
        public long MinHeap { get; private set; } = long.MaxValue;
        public long MaxHeap { get; private set; }

        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value)
        {
            int count = Encoding.UTF8.GetBytes([value], one);
            hash.AppendData(one, 0, count);
            if (value == '\n' && ++Lines % 100_000 == 0)
            {
                long heap = GC.GetTotalMemory(forceFullCollection: true);
                MinHeap = Math.Min(MinHeap, heap);
                MaxHeap = Math.Max(MaxHeap, heap);
            }
        }

        public override void Write(string? value)
        {
            if (value is not null)
            {
                hash.AppendData(Encoding.UTF8.GetBytes(value));
            }
        }

        public string Finish() => Convert.ToHexStringLower(hash.GetHashAndReset());

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                hash.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
