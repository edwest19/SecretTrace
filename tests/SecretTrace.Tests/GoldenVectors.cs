// Copied by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13, from the HMM and SplitMix64 parts of
// edwest19/SecretModel tests/SecretModel.Tests/GoldenVectors.cs at 764c395. AI-generated.
//
// Loads the golden-vector files in GoldenVectors/, copied unchanged from SecretModel at 764c395 (hashes in
// src/SecretTrace.Model/PROVENANCE.md). None comes from the C# under test; never edit them by hand. hmm.json was
// made by SecretModel's tools/golden/generate_hmm_vectors.py, which enumerates every hidden-state path in exact
// fractions; splitmix64.json is copied from a published reference (its "source").

using System.Text.Json;
using System.Text.Json.Serialization;

namespace SecretTrace.Tests;

internal static class GoldenVectors
{
    public static SplitMixFile SplitMix64() => Load<SplitMixFile>("splitmix64.json");

    public static HmmFile Hmm() => Load<HmmFile>("hmm.json");

    private static T Load<T>(string fileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "GoldenVectors", fileName);
        T? value = JsonSerializer.Deserialize<T>(File.ReadAllText(path));
        return value ?? throw new InvalidDataException($"{fileName} is empty.");
    }

    internal sealed record SplitMixFile(
        [property: JsonPropertyName("seed")] ulong Seed,
        [property: JsonPropertyName("vectors")] IReadOnlyList<string> Vectors);

    internal sealed record HmmFile(
        [property: JsonPropertyName("fixture")] HmmParameters Fixture,
        [property: JsonPropertyName("forward")] HmmForward Forward,
        [property: JsonPropertyName("viterbi_fixture")] HmmViterbi ViterbiFixture,
        [property: JsonPropertyName("baum_welch_one_iteration")] HmmBaumWelch BaumWelch,
        [property: JsonPropertyName("viterbi_wikipedia")] HmmWikipedia ViterbiWikipedia);

    internal sealed record HmmParameters(
        [property: JsonPropertyName("pi")] double[] Pi,
        [property: JsonPropertyName("a")] double[][] A,
        [property: JsonPropertyName("b")] double[][] B);

    internal sealed record HmmForward(
        [property: JsonPropertyName("observations")] int[] Observations,
        [property: JsonPropertyName("log_likelihood")] double LogLikelihood,
        [property: JsonPropertyName("prefix_probabilities")] string[] PrefixProbabilities);

    internal sealed record HmmViterbi(
        [property: JsonPropertyName("observations")] int[] Observations,
        [property: JsonPropertyName("path")] int[] Path,
        [property: JsonPropertyName("log_probability")] double LogProbability);

    internal sealed record HmmBaumWelch(
        [property: JsonPropertyName("sequences")] int[][] Sequences,
        [property: JsonPropertyName("log_likelihood_before")] double LogLikelihoodBefore,
        [property: JsonPropertyName("log_likelihood_after")] double LogLikelihoodAfter,
        [property: JsonPropertyName("pi")] double[] Pi,
        [property: JsonPropertyName("a")] double[][] A,
        [property: JsonPropertyName("b")] double[][] B);

    internal sealed record HmmWikipedia(
        [property: JsonPropertyName("pi")] double[] Pi,
        [property: JsonPropertyName("a")] double[][] A,
        [property: JsonPropertyName("b")] double[][] B,
        [property: JsonPropertyName("observations")] int[] Observations,
        [property: JsonPropertyName("path")] int[] Path,
        [property: JsonPropertyName("probability")] double Probability);
}
