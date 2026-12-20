// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13 (M5). AI-generated.
// Known answers here are worked by hand or by an independent Python script (named where used), never taken from the
// code under test. All data is synthetic.
using SecretTrace.Capture;
using SecretTrace.Model.Hmm;
using SecretTrace.Model.Symbols;
using SecretTrace.Model.Training;

namespace SecretTrace.Tests;

/// <summary>ST-014 to ST-016 (M5): training a baseline model, the emission floor, scoring and the synthetic probes.</summary>
[TestClass]
public sealed class ModelTests
{
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    private const string Early = "c-20261213T180756Z-0a0b0c0d";
    private const string Late = "c-20261214T180756Z-11111111";
    private static readonly DateTimeOffset T0 = new(2026, 12, 13, 18, 7, 56, TimeSpan.Zero);

    [TestMethod]
    public void Floor_HasTheDocumentedValues_AndKeepsEveryRowADistribution()
    {
        // One state, two symbols, b = [1, 0]: b' = 0.999 * b + 0.001 / 2 = [0.9995, 0.0005].
        var model = new HiddenMarkovModel([1.0], new double[,] { { 1.0 } }, new double[,] { { 1.0, 0.0 } });

        HiddenMarkovModel floored = BaselineModel.ApplyFloor(model);

        Assert.AreEqual(0.9995, floored.Emission(0, 0), 1e-15);
        Assert.AreEqual(0.0005, floored.Emission(0, 1), 1e-15);
        Assert.AreEqual(1.0, floored.Initial(0));
        Assert.AreEqual(1.0, floored.Transition(0, 0));
    }

    [TestMethod]
    public void Train_MakesUnseenSymbolsPossible_AndIsDeterministic()
    {
        int[][] training = Typical(seed: 3, count: 20);
        Assert.IsFalse(training.Any(s => s.Contains(239)), "symbol 239 is never seen in training");

        BaselineTraining first = BaselineModel.Train(training);
        BaselineTraining second = BaselineModel.Train(training);

        CollectionAssert.AreEqual(HmmModelFile.Write(first.Model), HmmModelFile.Write(second.Model));
        Assert.AreEqual(5, first.Model.StateCount);
        Assert.AreEqual(288, first.Model.SymbolCount);
        Assert.AreEqual(training.Sum(s => s.Length), first.SymbolCount);
        Assert.IsTrue(double.IsFinite(first.Model.LogLikelihood([239])));
        for (int state = 0; state < 5; state++)
        {
            Assert.IsGreaterThanOrEqualTo(0.001 / 288 * (1 - 1e-12), first.Model.Emission(state, 239));
        }
    }

    [TestMethod]
    public void AverageLogLikelihood_IsTheLogLikelihoodPerSymbol()
    {
        // One state, b = [0.25, 0.75]: [1, 1, 0] gives (2 ln 0.75 + ln 0.25) / 3 = -0.6538861686744841 (Python math.log).
        var model = new HiddenMarkovModel([1.0], new double[,] { { 1.0 } }, new double[,] { { 0.25, 0.75 } });

        Assert.AreEqual(-0.6538861686744841, BaselineModel.AverageLogLikelihood(model, [1, 1, 0]), 1e-12);
        Assert.ThrowsExactly<ArgumentException>(() => BaselineModel.AverageLogLikelihood(model, []));
    }

    [TestMethod]
    public void Probes_AreTheDocumentedFixedSequences()
    {
        IReadOnlyList<Probe> probes = BaselineModel.Probes();

        CollectionAssert.AreEqual(new[] { "all-239", "alternating-239-0", "uniform-random" }, probes.Select(p => p.Name).ToArray());
        Assert.IsTrue(probes.All(p => p.Symbols.Length == 60));
        Assert.IsTrue(probes[0].Symbols.All(s => s == 239));
        CollectionAssert.AreEqual(new[] { 239, 0, 239, 0 }, probes[1].Symbols[..4]);
        // SplitMix64 seed 1, each output mod 288, computed by an independent Python script from the reference definition.
        CollectionAssert.AreEqual(new[] { 257, 7, 30, 11, 57 }, probes[2].Symbols[..5]);
        Assert.AreEqual(50, probes[2].Symbols[^1]);
    }

    [TestMethod]
    public void HeldOutTypicalSequences_ScoreAboveEveryProbe()
    {
        HiddenMarkovModel model = BaselineModel.Train(Typical(seed: 3, count: 20)).Model;

        double lowestTypical = Typical(seed: 99, count: 10).Min(s => BaselineModel.AverageLogLikelihood(model, s));
        double highestProbe = BaselineModel.Probes().Max(p => BaselineModel.AverageLogLikelihood(model, p.Symbols));

        Assert.IsGreaterThan(highestProbe, lowestTypical);
    }

    [TestMethod]
    public void SymbolLines_RoundTrip_AndBadLinesAreRejectedWithoutEcho()
    {
        var sequence = new SymbolSequence(Early, 7, T0.AddTicks(1230), [16, 239, 0]);
        string line = SymbolSequences.Serialize(sequence);
        SymbolSequence read = SymbolSequences.Deserialize(line);
        Assert.AreEqual(Early, read.CaptureId);
        Assert.AreEqual(7, read.FirstSequence);
        Assert.AreEqual(sequence.StartUtc, read.StartUtc);
        CollectionAssert.AreEqual(new[] { 16, 239, 0 }, read.Symbols.ToArray());

        (string bad, string field)[] cases =
        [
            (line.Replace("\"symbolContractVersion\":3", "\"symbolContractVersion\":2"), "symbolContractVersion"),  // version 2 is refused (0.13)
            (line.Replace("\"symbolContractVersion\":3", "\"symbolContractVersion\":4"), "symbolContractVersion"),
            (line.Replace("[16,239,0]", "[16,288,0]"), "symbols"),
            (line.Replace("[16,239,0]", "[16,-1,0]"), "symbols"),
            (line.Replace("[16,239,0]", "[]"), "symbols"),
            (line.Replace("[16,239,0]", "[\"16\"]"), "symbols"),
            (line.Replace("\"firstSequence\":7", "\"firstSequence\":\"7\""), "firstSequence"),
            (line.Replace(Early, SyntheticFrames.SecretMarker + " x"), "captureId"),
            (line.Replace(",\"symbols\"", ", \"symbols\""), "(canonical form)"),
            (line.Replace("\"firstSequence\":7", "\"firstSequence\":-7"), "firstSequence"),
            ("[1,2]", "(object)"),
            ("{\"symbols\":[1]}", "(field count)"),
        ];
        foreach ((string bad, string field) in cases)
        {
            SymbolFormatException e = Assert.ThrowsExactly<SymbolFormatException>(() => SymbolSequences.Deserialize(bad), bad);
            Assert.AreEqual(field, e.Field, bad);
            Assert.DoesNotContain(SyntheticFrames.SecretMarker, e.Message);
        }
    }

    [TestMethod]
    public void CliTrain_WritesAnOwnerOnlyModelOnce_HonoursUntil_AndRetentionKeepsTheModel()
    {
        using var folder = new TraceFolder();
        folder.WriteSymbols(Early, Typical(seed: 3, count: 4));
        folder.WriteSymbols(Late, Typical(seed: 4, count: 3));
        string model = Path.Combine(folder.Directory, "baseline.hmm.json");
        var console = new StringWriter();

        Assert.AreEqual(0, RunCli(["train", "--out", folder.Directory, "--model", model, "--until", Early], console));

        StringAssert.StartsWith(console.ToString(), "Trained on 1 captures, 4 sequences, 160 symbols: ");
        Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(model));
        Assert.AreEqual(288, HmmModelFile.Read(File.ReadAllBytes(model)).SymbolCount);

        var second = new StringWriter();
        Assert.AreEqual(1, RunCli(["train", "--out", folder.Directory, "--model", model], second));
        StringAssert.Contains(second.ToString(), "(file-failed)");
        Assert.DoesNotContain(folder.Directory, second.ToString());

        string all = Path.Combine(folder.Directory, "all.hmm.json");
        var both = new StringWriter();
        Assert.AreEqual(0, RunCli(["train", "--out", folder.Directory, "--model", all], both));
        StringAssert.StartsWith(both.ToString(), "Trained on 2 captures, 7 sequences, 280 symbols: ");

        Assert.AreEqual(new PruneResult(2, 0, null), Retention.Prune(folder.Directory, T0.AddDays(9)));
        Assert.IsTrue(File.Exists(model) && File.Exists(all), "retention leaves model files alone (owner decision 2026-12-13)");

        var none = new StringWriter();
        Assert.AreEqual(1, RunCli(["train", "--out", folder.Directory, "--model", Path.Combine(folder.Directory, "x.hmm.json")], none));
        StringAssert.Contains(none.ToString(), "no symbol files");
    }

    // Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-15 (ST-014, README revision 0.9: --iterations). AI-generated.
    [TestMethod]
    public void CliTrain_IterationsOption_SetsTheLimit_AndRejectsBadValues()
    {
        using var folder = new TraceFolder();
        // This data needs 146 iterations to converge, so a default limit other than 50 changes the output (checked below).
        folder.WriteSymbols(Early, Typical(seed: 2, count: 4));
        string Model(string name) => Path.Combine(folder.Directory, name + ".hmm.json");
        string Train(string name, params string[] extra)
        {
            var console = new StringWriter();
            Assert.AreEqual(0, RunCli(["train", "--out", folder.Directory, "--model", Model(name), .. extra], console), name);
            return console.ToString();
        }

        StringAssert.Contains(Train("one", "--iterations", "1"), ": 1 iterations, not converged, ");

        // Without the option the limit is still 50: the same output and the same model as --iterations 50.
        string fifty = Train("fifty", "--iterations", "50");
        StringAssert.Contains(fifty, ": 50 iterations, not converged, ");
        Assert.AreEqual(fifty, Train("default"));
        CollectionAssert.AreEqual(File.ReadAllBytes(Model("fifty")), File.ReadAllBytes(Model("default")));

        // The cap lets training run until it converges, and the same files and limit still give the same model.
        string converged = Train("cap", "--iterations", "10000");
        StringAssert.Matches(converged, new System.Text.RegularExpressions.Regex(@": \d+ iterations, converged, "));
        Assert.AreEqual(converged, Train("cap-again", "--iterations", "10000"));
        CollectionAssert.AreEqual(File.ReadAllBytes(Model("cap")), File.ReadAllBytes(Model("cap-again")));

        foreach (string bad in new[] { "0", "10001", "-5", "1.5", "abc", "", SyntheticFrames.SecretMarker })
        {
            var console = new StringWriter();
            Assert.AreEqual(2, RunCli(["train", "--out", folder.Directory, "--model", Model("bad"), "--iterations", bad], console), bad);
            Assert.AreEqual("--iterations takes a whole number from 1 to 10000. No model was written.\n", console.ToString(), bad);
            Assert.IsFalse(File.Exists(Model("bad")), bad);
        }
    }

    [TestMethod]
    public void CliScore_PrintsOnlyCountsAndScores()
    {
        using var folder = new TraceFolder();
        folder.WriteSymbols(Early, Typical(seed: 3, count: 20));
        folder.WriteSymbols(Late, [[16, 16, 0, 59], [239, 239]]);
        string model = Path.Combine(folder.Directory, "baseline.hmm.json");
        Assert.AreEqual(0, RunCli(["train", "--out", folder.Directory, "--model", model, "--until", Early], new StringWriter()));
        var console = new StringWriter();

        Assert.AreEqual(0, RunCli(["score", "--out", folder.Directory, "--model", model, "--capture", Late], console));

        string[] lines = console.ToString().TrimEnd('\n').Split('\n');
        Assert.HasCount(6, lines);
        StringAssert.Matches(lines[0], new System.Text.RegularExpressions.Regex(@"\ASequence 1: 4 symbols, average log-likelihood per symbol -\d+\.\d{4}\z"));
        StringAssert.Matches(lines[1], new System.Text.RegularExpressions.Regex(@"\ASequence 2: 2 symbols, average log-likelihood per symbol -\d+\.\d{4}\z"));
        StringAssert.StartsWith(lines[2], "Probe all-239: 60 symbols, average log-likelihood per symbol -");
        StringAssert.StartsWith(lines[3], "Probe alternating-239-0: 60 symbols, ");
        StringAssert.StartsWith(lines[4], "Probe uniform-random: 60 symbols, ");
        StringAssert.Matches(lines[5], new System.Text.RegularExpressions.Regex(@"\ASummary: 2 sequences; lowest -\d+\.\d{4}, median -\d+\.\d{4}, highest -\d+\.\d{4}\.\z"));
        Assert.DoesNotContain(Late, console.ToString());
    }

    [TestMethod]
    public void CliScore_RejectsABadModelCaptureOrLine_WithoutEcho()
    {
        using var folder = new TraceFolder();
        folder.WriteSymbols(Early, [[16, 17]]);
        string wrongSize = Path.Combine(folder.Directory, "three.hmm.json");
        File.WriteAllBytes(wrongSize, HmmModelFile.Write(HiddenMarkovModel.CreateRandom(1, 2, 3)));
        string notModel = Path.Combine(folder.Directory, "junk.hmm.json");
        File.WriteAllText(notModel, SyntheticFrames.SecretMarker);

        var console = new StringWriter();
        Assert.AreEqual(1, RunCli(["score", "--out", folder.Directory, "--model", wrongSize, "--capture", Early], console));
        Assert.AreEqual(1, RunCli(["score", "--out", folder.Directory, "--model", notModel, "--capture", Early], console));
        Assert.AreEqual(2, RunCli(["score", "--out", folder.Directory, "--model", notModel, "--capture", SyntheticFrames.SecretMarker], console));
        StringAssert.Contains(console.ToString(), "not for symbol contract version 3 (model-invalid)");

        string model = Path.Combine(folder.Directory, "baseline.hmm.json");
        Assert.AreEqual(0, RunCli(["train", "--out", folder.Directory, "--model", model], console));
        File.AppendAllText(Path.Combine(folder.Directory, Early + ".symbols.jsonl"),
            SymbolSequences.Serialize(new SymbolSequence(Early, 9, T0, [1])).Replace("[1]", $"[\"{SyntheticFrames.SecretMarker}\"]") + "\n");
        var badLine = new StringWriter();
        Assert.AreEqual(1, RunCli(["score", "--out", folder.Directory, "--model", model, "--capture", Early], badLine));
        Assert.AreEqual("The symbol file, line 2, does not follow the symbol format (symbols).\n", badLine.ToString());
        Assert.DoesNotContain(SyntheticFrames.SecretMarker, console.ToString());
    }

    [TestMethod]
    public void CliTrainAndScore_RefuseToRunAsRoot()
    {
        using var folder = new TraceFolder();
        folder.WriteSymbols(Early, [[16, 17]]);
        string model = Path.Combine(folder.Directory, "baseline.hmm.json");
        foreach (string[] args in new[]
        {
            new[] { "train", "--out", folder.Directory, "--model", model },
            new[] { "score", "--out", folder.Directory, "--model", model, "--capture", Early },
        })
        {
            var console = new StringWriter();
            Assert.AreEqual(2, Cli.Program.Run(args, console, new LibpcapAdapter(new FakeLibpcap()), () => throw new InvalidOperationException(), default, isRoot: () => true), args[0]);
            StringAssert.Contains(console.ToString(), "without sudo");
        }

        Assert.IsFalse(File.Exists(model));
    }

    /// <summary>
    /// Synthetic "typical" traffic: 40 symbols per sequence, mostly small outbound TCP to a well-known port (16) and its
    /// replies (0), with some UDP (59, 58), in a repeating rhythm with seeded noise. Never symbol 239.
    /// </summary>
    private static int[][] Typical(ulong seed, int count)
    {
        var rng = new SplitMix64(seed);
        int[] rhythm = [16, 0, 16, 0, 59, 58];
        return Enumerable.Range(0, count)
            .Select(_ => Enumerable.Range(0, 40).Select(i => rng.NextUInt64() % 10 == 0 ? 17 : rhythm[i % rhythm.Length]).ToArray())
            .ToArray();
    }

    private static int RunCli(string[] args, TextWriter console) =>
        Cli.Program.Run(args, console, new LibpcapAdapter(new FakeLibpcap()), () => throw new InvalidOperationException(), default, isRoot: () => false);

    private sealed class TraceFolder : IDisposable
    {
        private readonly string root;

        public TraceFolder()
        {
            root = System.IO.Directory.CreateTempSubdirectory("secrettrace-model-").FullName;
            Directory = Path.Combine(root, "trace");
            System.IO.Directory.CreateDirectory(Directory, OwnerOnly);
        }

        public string Directory { get; }

        public void WriteSymbols(string captureId, int[][] sequences) =>
            File.WriteAllText(Path.Combine(Directory, captureId + ".symbols.jsonl"), string.Concat(sequences.Select((s, i) =>
                SymbolSequences.Serialize(new SymbolSequence(captureId, i * 100, T0.AddMinutes(i * 2), s)) + "\n")));

        public void Dispose() => System.IO.Directory.Delete(root, recursive: true);
    }
}
