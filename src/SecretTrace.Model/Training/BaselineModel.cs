// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13 (M5, owner-approved plan); iteration limit added 2026-12-15 (README revision 0.9); 288 symbols 2026-12-19. AI-generated.
using SecretTrace.Model.Hmm;
using SecretTrace.Model.Symbols;

namespace SecretTrace.Model.Training;

/// <summary>What one training run did.</summary>
public sealed record BaselineTraining(HiddenMarkovModel Model, int Iterations, bool Converged, double FinalLogLikelihood, long SymbolCount);

/// <summary>A fixed synthetic sequence scored next to real ones (ST-016).</summary>
public sealed record Probe(string Name, int[] Symbols);

/// <summary>
/// ST-014 to ST-016 (M5): trains one HMM on baseline symbol sequences, keeps every symbol possible with an emission floor,
/// and scores sequences as the average log-likelihood per symbol. The HMM math is the copied SecretModel core; nothing here
/// changes it.
/// </summary>
public static class BaselineModel
{
    public const ulong Seed = 1;
    public const int StateCount = 5;
    /// <summary>The default limit on Baum-Welch iterations (README ST-014).</summary>
    public const int MaxIterations = 50;

    /// <summary>The largest limit <c>train --iterations</c> accepts (README ST-014, revision 0.9).</summary>
    public const int MaxIterationsCap = 10_000;
    public const double Tolerance = 1e-6;

    /// <summary>
    /// The share of each emission row spread evenly over all 288 symbols after training:
    /// <c>b' = (1 - FloorWeight) * b + FloorWeight / 288</c>. A symbol never seen in training then has probability
    /// at least 0.001 / 288 in every state, so one new kind of packet lowers a score instead of making it minus infinity.
    /// </summary>
    public const double FloorWeight = 0.001;

    /// <summary>
    /// Trains from a fixed seed for at most <paramref name="maxIterations"/> iterations (1 to <see cref="MaxIterationsCap"/>),
    /// stopping earlier when it converges, so the same sequences in the same order and the same limit give the same model.
    /// </summary>
    public static BaselineTraining Train(IReadOnlyList<int[]> sequences, int maxIterations = MaxIterations)
    {
        ArgumentNullException.ThrowIfNull(sequences);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxIterations, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxIterations, MaxIterationsCap);
        HiddenMarkovModel start = HiddenMarkovModel.CreateRandom(Seed, StateCount, SymbolContract.SymbolCount);
        HmmTrainingResult result = start.Train(sequences, maxIterations, Tolerance);
        long symbols = sequences.Sum(s => (long)s.Length);
        return new BaselineTraining(ApplyFloor(result.Model), result.Iterations, result.Converged, result.LogLikelihoods[^1], symbols);
    }

    /// <summary>The model with <see cref="FloorWeight"/> spread over every emission row; pi and a are unchanged.</summary>
    public static HiddenMarkovModel ApplyFloor(HiddenMarkovModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        int n = model.StateCount;
        int m = model.SymbolCount;
        var pi = new double[n];
        var a = new double[n, n];
        var b = new double[n, m];
        for (int i = 0; i < n; i++)
        {
            pi[i] = model.Initial(i);
            for (int j = 0; j < n; j++)
            {
                a[i, j] = model.Transition(i, j);
            }

            for (int k = 0; k < m; k++)
            {
                b[i, k] = (1 - FloorWeight) * model.Emission(i, k) + FloorWeight / m;
            }
        }

        return new HiddenMarkovModel(pi, a, b);
    }

    /// <summary>The sequence's log-likelihood divided by its length (natural log). Higher is more typical.</summary>
    public static double AverageLogLikelihood(HiddenMarkovModel model, int[] symbols)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(symbols);
        if (symbols.Length == 0)
        {
            throw new ArgumentException("A sequence has at least one symbol.", nameof(symbols));
        }

        return model.LogLikelihood(symbols) / symbols.Length;
    }

    /// <summary>
    /// Fixed synthetic sequences of 60 symbols each, the same on every run (ST-016): all symbol 239 (unknown transport,
    /// direction and port, largest length), symbols 239 and 0 alternating, and 60 symbols drawn evenly from all 288 with
    /// SplitMix64 seed 1. None comes from a capture.
    /// </summary>
    public static IReadOnlyList<Probe> Probes()
    {
        var random = new SplitMix64(1);
        return
        [
            new Probe("all-239", Enumerable.Repeat(239, 60).ToArray()),
            new Probe("alternating-239-0", Enumerable.Range(0, 60).Select(i => i % 2 == 0 ? 239 : 0).ToArray()),
            new Probe("uniform-random", Enumerable.Range(0, 60).Select(_ => (int)(random.NextUInt64() % (ulong)SymbolContract.SymbolCount)).ToArray()),
        ];
    }
}
