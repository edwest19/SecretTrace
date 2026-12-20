// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13. AI-generated.
// Expected values here come from the symbol contract as written in docs/OBSERVATION_SCHEMA.md ("Symbol contract
// version 1" to "version 3"), worked by hand, never from the code under test.
using SecretTrace.Capture;
using SecretTrace.Core;
using SecretTrace.Model.Hmm;
using SecretTrace.Model.Symbols;

namespace SecretTrace.Tests;

/// <summary>
/// ST-011 / V-011 (M4): observations become symbols of contract version 3, are split into sequences, and an HMM can be
/// trained on them. All data here is synthetic.
/// </summary>
[TestClass]
public sealed class SymbolTests
{
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    private const string CaptureId = "c-20261213T180756Z-0a0b0c0d";
    private static readonly DateTimeOffset T0 = new(2026, 12, 13, 18, 7, 56, TimeSpan.Zero);

    // The documented orders, written out here rather than read from SymbolContract.
    private static readonly string[] Transports = ["tcp", "udp", "icmp", "other", "unknown", "arp"];
    private static readonly string[] DirectionValues = ["in", "out", "unknown"];
    private static readonly string[] PortClassValues = ["well-known", "registered", "dynamic", "unknown"];

    [TestMethod]
    public void SymbolContract_MapsAll288CombinationsToDistinctSymbols0To287()
    {
        int expected = 0;
        foreach (string transport in Transports)
        {
            foreach (string direction in DirectionValues)
            {
                foreach (string portClass in PortClassValues)
                {
                    for (int bin = 0; bin < 4; bin++)
                    {
                        Assert.AreEqual(expected, SymbolContract.Encode(transport, direction, portClass, bin),
                            $"{transport}/{direction}/{portClass}/{bin}");
                        expected++;
                    }
                }
            }
        }

        Assert.AreEqual(288, expected);
    }

    [TestMethod]
    public void SymbolContract_KnownAnswers()
    {
        Assert.AreEqual(0, SymbolContract.Encode("tcp", "in", "well-known", 0));
        Assert.AreEqual(16, SymbolContract.Encode("tcp", "out", "well-known", 0));
        Assert.AreEqual(59, SymbolContract.Encode("udp", "in", "dynamic", 3));
        Assert.AreEqual(126, SymbolContract.Encode("icmp", "out", "unknown", 2));
        Assert.AreEqual(239, SymbolContract.Encode("unknown", "unknown", "unknown", 3));
        Assert.AreEqual(252, SymbolContract.Encode("arp", "in", "unknown", 0));
        Assert.AreEqual(268, SymbolContract.Encode("arp", "out", "unknown", 0));
        Assert.AreEqual(284, SymbolContract.Encode("arp", "unknown", "unknown", 0));
    }

    [TestMethod]
    public void LengthBins_HaveTheDocumentedBoundaries()
    {
        int[][] cases = [[0, 0], [100, 0], [101, 1], [300, 1], [301, 2], [1000, 2], [1001, 3], [65535, 3]];
        foreach (int[] c in cases)
        {
            Assert.AreEqual(c[1], SymbolContract.LengthBin(c[0]), $"wire length {c[0]}");
            Assert.AreEqual(c[1], SymbolContract.Encode(Obs(0, T0, wireLength: c[0], transport: "tcp", direction: "in", port: "well-known")));
        }

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => SymbolContract.LengthBin(-1));
    }

    [TestMethod]
    public void Encode_WithoutWireLength_IsNull_AndUnknownValuesAreRejectedWithoutEcho()
    {
        Assert.IsNull(SymbolContract.Encode(Obs(0, T0, wireLength: null)));

        foreach (Action call in new Action[]
        {
            () => SymbolContract.Encode(SyntheticFrames.SecretMarker, "in", "well-known", 0),
            () => SymbolContract.Encode("tcp", SyntheticFrames.SecretMarker, "well-known", 0),
            () => SymbolContract.Encode("tcp", "in", SyntheticFrames.SecretMarker, 0),
        })
        {
            ArgumentException e = Assert.Throws<ArgumentException>(call);
            Assert.DoesNotContain(SyntheticFrames.SecretMarker, e.Message);
        }

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => SymbolContract.Encode("tcp", "in", "well-known", 4));
    }

    [TestMethod]
    public void Split_StartsANewSequenceAtANewCaptureAndAfterMoreThan60Seconds()
    {
        const string other = "c-20261213T190000Z-11111111";
        Observation[] observations =
        [
            Obs(1, T0, wireLength: 60),                                                 // tcp/out/well-known/0 = 16
            Obs(2, T0.AddSeconds(60), wireLength: 200),                                 // exactly 60 s: same sequence, 17
            Obs(3, T0.AddSeconds(61), wireLength: null),                                // no symbol, counted
            Obs(4, T0.AddSeconds(120).AddTicks(10), wireLength: 2000),                  // 60.000001 s after 2: new, 19
            Obs(5, T0.AddSeconds(121), wireLength: 500, captureId: other),              // new capture: new, 18
        ];

        SymbolSequenceResult result = SymbolSequences.Split(observations);

        Assert.AreEqual(1, result.WithoutWireLength);
        Assert.HasCount(3, result.Sequences);
        AssertSequence(result.Sequences[0], CaptureId, 1, T0, [16, 17]);
        AssertSequence(result.Sequences[1], CaptureId, 4, T0.AddSeconds(120).AddTicks(10), [19]);
        AssertSequence(result.Sequences[2], other, 5, T0.AddSeconds(121), [18]);
    }

    /// <summary>
    /// Contract version 2 (README revision 0.11): a sequence never spans 300 s or more. The first symbol 300 s or more
    /// after the sequence's first symbol starts a new one; the span is measured from the first symbol, not the previous.
    /// Added 2026-12-18 by Claude Opus 5.5 (Anthropic). AI-generated.
    /// </summary>
    [TestMethod]
    public void Split_StartsANewSequence300SecondsAfterItsFirstSymbol()
    {
        const string other = "c-20261213T190000Z-11111111";
        TimeSpan almost300 = TimeSpan.FromSeconds(300) - TimeSpan.FromTicks(1);
        Observation[] observations =
        [
            Obs(1, T0, wireLength: 60),                                                 // 16
            Obs(2, T0.AddSeconds(59), wireLength: 200),                                 // 17, gaps of 59 s never split
            Obs(3, T0.AddSeconds(118), wireLength: 2000),                               // 19
            Obs(4, T0.AddSeconds(177), wireLength: 60),                                 // 16
            Obs(5, T0.AddSeconds(236), wireLength: 200),                                // 17
            Obs(6, T0.AddSeconds(295), wireLength: 500),                                // 18
            Obs(7, T0 + almost300, wireLength: 60),                                     // 299.9999999 s: same sequence, 16
            Obs(8, T0.AddSeconds(300), wireLength: null),                               // no symbol: does not start one
            Obs(9, T0.AddSeconds(300), wireLength: 200),                                // exactly 300 s: new sequence, 17
            Obs(10, T0.AddSeconds(359), wireLength: 2000),                              // 19
            Obs(11, T0.AddSeconds(360), wireLength: 500, captureId: other),             // new capture: new, 18
        ];

        SymbolSequenceResult result = SymbolSequences.Split(observations);

        Assert.AreEqual(1, result.WithoutWireLength);
        Assert.HasCount(3, result.Sequences);
        AssertSequence(result.Sequences[0], CaptureId, 1, T0, [16, 17, 19, 16, 17, 18, 16]);
        AssertSequence(result.Sequences[1], CaptureId, 9, T0.AddSeconds(300), [17, 19]);
        AssertSequence(result.Sequences[2], other, 11, T0.AddSeconds(360), [18]);
        StringAssert.StartsWith(SymbolSequences.Serialize(result.Sequences[1]), "{\"symbolContractVersion\":3,");
    }

    [TestMethod]
    public void Serialize_GivesTheDocumentedLine()
    {
        var sequence = new SymbolSequence(CaptureId, 7, T0.AddTicks(1230), [16, 239, 0]);

        Assert.AreEqual(
            "{\"symbolContractVersion\":3,\"captureId\":\"c-20261213T180756Z-0a0b0c0d\",\"firstSequence\":7,"
            + "\"startUtc\":\"2026-12-13T18:07:56.000123Z\",\"symbols\":[16,239,0]}",
            SymbolSequences.Serialize(sequence));
    }

    /// <summary>
    /// V-011: an HMM from the copied core trains on contract sequences: the log-likelihood never falls, stays finite,
    /// and the model file round-trips with 288 symbols, including the last one.
    /// </summary>
    [TestMethod]
    public void Hmm_TrainsOnContractSequences()
    {
        var observations = new List<Observation>();
        for (int i = 0; i < 300; i++)
        {
            int?[] lengths = [60, 200, 2000];
            observations.Add(Obs(i, T0.AddSeconds(i * 30), wireLength: lengths[i % 3],
                transport: i % 7 == 0 ? "arp" : "tcp", direction: i % 7 == 0 ? "unknown" : "out",
                port: i % 7 == 0 ? "unknown" : "well-known"));
        }

        int[][] sequences = SymbolSequences.Split(observations).Sequences.Select(s => s.Symbols.ToArray()).ToArray();
        Assert.IsTrue(sequences.Any(s => s.Contains(287)), "the last symbol is used");

        HiddenMarkovModel start = HiddenMarkovModel.CreateRandom(seed: 11, stateCount: 5, symbolCount: SymbolContract.SymbolCount);
        HmmTrainingResult trained = start.Train(sequences, maxIterations: 10, tolerance: 0);
        HiddenMarkovModel model = trained.Model;

        Assert.HasCount(11, trained.LogLikelihoods);
        for (int i = 0; i < trained.LogLikelihoods.Count; i++)
        {
            Assert.IsTrue(double.IsFinite(trained.LogLikelihoods[i]), $"entry {i}");
            if (i > 0)
            {
                Assert.IsGreaterThanOrEqualTo(trained.LogLikelihoods[i - 1] - 1e-9, trained.LogLikelihoods[i], $"entry {i}");
            }
        }

        HiddenMarkovModel read = HmmModelFile.Read(HmmModelFile.Write(model));
        Assert.AreEqual(288, read.SymbolCount);
        Assert.AreEqual(model.LogLikelihood(sequences[0]), read.LogLikelihood(sequences[0]));
    }

    [TestMethod]
    public void CliSymbols_WritesAnOwnerOnlyFileOnce_AndRetentionDeletesIt()
    {
        using var folder = new TraceFolder();
        folder.WriteCapture(
            ObservationJsonl.Serialize(Obs(0, T0, wireLength: 60)),
            ObservationJsonl.Serialize(Obs(1, T0.AddSeconds(1), wireLength: null)),
            ObservationJsonl.Serialize(Obs(2, T0.AddSeconds(2), wireLength: 1500, transport: "udp", direction: "in", port: "dynamic")));
        var console = new StringWriter();

        Assert.AreEqual(0, RunCli(["symbols", "--out", folder.Directory, "--capture", CaptureId], console));

        Assert.AreEqual("Wrote 1 sequences, 2 symbols, from 3 observations; 1 without a wire length were left out.\n", console.ToString());
        string output = Path.Combine(folder.Directory, CaptureId + ".symbols.jsonl");
        Assert.AreEqual(
            "{\"symbolContractVersion\":3,\"captureId\":\"c-20261213T180756Z-0a0b0c0d\",\"firstSequence\":0,"
            + "\"startUtc\":\"2026-12-13T18:07:56.000000Z\",\"symbols\":[16,59]}\n",
            File.ReadAllText(output));
        Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(output));

        var second = new StringWriter();
        Assert.AreEqual(1, RunCli(["symbols", "--out", folder.Directory, "--capture", CaptureId], second));
        StringAssert.Contains(second.ToString(), "(file-failed)");
        Assert.DoesNotContain(folder.Directory, second.ToString());

        PruneResult pruned = Retention.Prune(folder.Directory, T0.AddDays(8));
        Assert.AreEqual(new PruneResult(2, 0, null), pruned);
        Assert.IsFalse(File.Exists(output));
    }

    [TestMethod]
    public void CliSymbols_RejectsABadCaptureIdOrLine_WithoutEchoAndWithoutWriting()
    {
        using var folder = new TraceFolder();
        var console = new StringWriter();
        foreach (string bad in new[] { "../x", CaptureId + ".symbols", SyntheticFrames.SecretMarker, "c-20261313T000000Z-0a0b0c0d" })
        {
            Assert.AreEqual(2, RunCli(["symbols", "--out", folder.Directory, "--capture", bad], console), bad);
        }

        Assert.DoesNotContain(SyntheticFrames.SecretMarker, console.ToString());

        string good = ObservationJsonl.Serialize(Obs(0, T0, wireLength: 60));
        folder.WriteCapture(good, good.Replace("\"transport\":\"tcp\"", $"\"transport\":\"{SyntheticFrames.SecretMarker}\""));
        var badLine = new StringWriter();

        Assert.AreEqual(1, RunCli(["symbols", "--out", folder.Directory, "--capture", CaptureId], badLine));

        Assert.AreEqual("Line 2 does not follow the observation schema (transport); nothing was written.\n", badLine.ToString());
        Assert.IsFalse(File.Exists(Path.Combine(folder.Directory, CaptureId + ".symbols.jsonl")));
    }

    [TestMethod]
    public void CliSymbols_RefusesToRunAsRootOrInASharedDirectory()
    {
        using var folder = new TraceFolder();
        folder.WriteCapture(ObservationJsonl.Serialize(Obs(0, T0, wireLength: 60)));
        string[] args = ["symbols", "--out", folder.Directory, "--capture", CaptureId];
        var console = new StringWriter();

        Assert.AreEqual(2, Cli.Program.Run(args, console, new LibpcapAdapter(new FakeLibpcap()), () => throw new InvalidOperationException(), default, isRoot: () => true));
        StringAssert.Contains(console.ToString(), "without sudo");

        File.SetUnixFileMode(folder.Directory, OwnerOnly | UnixFileMode.GroupRead | UnixFileMode.GroupExecute);
        Assert.AreEqual(1, RunCli(args, new StringWriter()));
        File.SetUnixFileMode(folder.Directory, OwnerOnly);

        Assert.IsFalse(File.Exists(Path.Combine(folder.Directory, CaptureId + ".symbols.jsonl")));
    }

    private static int RunCli(string[] args, TextWriter console) =>
        Cli.Program.Run(args, console, new LibpcapAdapter(new FakeLibpcap()), () => throw new InvalidOperationException(), default, isRoot: () => false);

    private static void AssertSequence(SymbolSequence sequence, string captureId, long first, DateTimeOffset start, int[] symbols)
    {
        Assert.AreEqual(captureId, sequence.CaptureId);
        Assert.AreEqual(first, sequence.FirstSequence);
        Assert.AreEqual(start, sequence.StartUtc);
        CollectionAssert.AreEqual(symbols, sequence.Symbols.ToArray());
    }

    private static Observation Obs(long sequence, DateTimeOffset time, int? wireLength, string transport = "tcp",
        string direction = "out", string port = "well-known", string captureId = CaptureId) => new()
    {
        Sequence = sequence,
        TimestampUtc = time,
        CaptureId = captureId,
        InterfaceId = "if-1",
        Direction = direction,
        IpVersion = transport == "unknown" ? null : 4,
        Transport = transport,
        SourceId = null,
        DestinationId = null,
        SourcePortClass = "dynamic",
        DestinationPortClass = port,
        WireLength = wireLength,
        CapturedLength = wireLength is null ? null : Math.Min(wireLength.Value, 128),
        TcpFlags = null,
    };

    private sealed class TraceFolder : IDisposable
    {
        private readonly string root;

        public TraceFolder()
        {
            root = System.IO.Directory.CreateTempSubdirectory("secrettrace-symbols-").FullName;
            Directory = Path.Combine(root, "trace");
            System.IO.Directory.CreateDirectory(Directory, OwnerOnly);
        }

        public string Directory { get; }

        public void WriteCapture(params string[] lines) =>
            File.WriteAllText(Path.Combine(Directory, CaptureId + ".jsonl"), string.Concat(lines.Select(l => l + "\n")));

        public void Dispose()
        {
            File.SetUnixFileMode(Directory, OwnerOnly);
            System.IO.Directory.Delete(root, recursive: true);
        }
    }
}
