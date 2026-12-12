// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using SecretTrace.Core;

namespace SecretTrace.Tests;

/// <summary>Synthetic test settings shared by the tests. The key is public and must never protect real data.</summary>
internal static class TestKeys
{
    /// <summary>The bytes 00 to 1f, the same key tools/golden/pseudonyms.py uses.</summary>
    public static byte[] SyntheticKey() => Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();

    public static ObservationBuilder NewBuilder()
    {
        var pseudonymizer = new Pseudonymizer(SyntheticKey());
        var direction = new DirectionResolver([SyntheticFrames.LocalV4, SyntheticFrames.LocalV6]);
        return new ObservationBuilder("synthetic-1", "if-1", pseudonymizer, direction);
    }

    public static DateTimeOffset At(string utc) => DateTimeOffset.Parse(utc, System.Globalization.CultureInfo.InvariantCulture);
}
