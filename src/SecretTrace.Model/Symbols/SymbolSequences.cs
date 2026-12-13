// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13. AI-generated.
using System.Globalization;
using System.Text;
using SecretTrace.Core;

namespace SecretTrace.Model.Symbols;

/// <summary>One sequence of symbols from one capture, in capture order.</summary>
public sealed record SymbolSequence(string CaptureId, long FirstSequence, DateTimeOffset StartUtc, IReadOnlyList<int> Symbols);

/// <summary>The sequences made from a list of observations, and how many observations had no symbol.</summary>
public sealed record SymbolSequenceResult(IReadOnlyList<SymbolSequence> Sequences, int WithoutWireLength);

/// <summary>
/// Splits observations into symbol sequences (symbol contract version 1, docs/OBSERVATION_SCHEMA.md): a new sequence
/// starts at a new capture and wherever two symbols are more than <see cref="MaxGap"/> apart. Observations with no
/// wire length have no symbol; they are counted and left out, and the gap is measured between the symbols on either
/// side of them.
/// </summary>
public static class SymbolSequences
{
    public static readonly TimeSpan MaxGap = TimeSpan.FromSeconds(60);

    public static SymbolSequenceResult Split(IEnumerable<Observation> observations)
    {
        ArgumentNullException.ThrowIfNull(observations);
        var sequences = new List<SymbolSequence>();
        int withoutWireLength = 0;
        List<int>? current = null;
        string? captureId = null;
        long firstSequence = 0;
        DateTimeOffset start = default;
        DateTimeOffset last = default;

        foreach (Observation observation in observations)
        {
            if (SymbolContract.Encode(observation) is not int symbol)
            {
                withoutWireLength++;
                continue;
            }

            if (current is null || observation.CaptureId != captureId || observation.TimestampUtc - last > MaxGap)
            {
                if (current is not null)
                {
                    sequences.Add(new SymbolSequence(captureId!, firstSequence, start, current));
                }

                current = [];
                captureId = observation.CaptureId;
                firstSequence = observation.Sequence;
                start = observation.TimestampUtc;
            }

            current.Add(symbol);
            last = observation.TimestampUtc;
        }

        if (current is not null)
        {
            sequences.Add(new SymbolSequence(captureId!, firstSequence, start, current));
        }

        return new SymbolSequenceResult(sequences, withoutWireLength);
    }

    /// <summary>
    /// One sequence as one JSON line (no spaces, fields in this order):
    /// <c>{"symbolContractVersion":1,"captureId":"…","firstSequence":0,"startUtc":"…","symbols":[…]}</c>.
    /// </summary>
    public static string Serialize(SymbolSequence sequence)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        var line = new StringBuilder();
        line.Append("{\"symbolContractVersion\":").Append(SymbolContract.Version.ToString(CultureInfo.InvariantCulture));
        line.Append(",\"captureId\":").Append(JsonString(sequence.CaptureId));
        line.Append(",\"firstSequence\":").Append(sequence.FirstSequence.ToString(CultureInfo.InvariantCulture));
        line.Append(",\"startUtc\":\"")
            .Append(sequence.StartUtc.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'", CultureInfo.InvariantCulture)).Append('"');
        line.Append(",\"symbols\":[");
        for (int i = 0; i < sequence.Symbols.Count; i++)
        {
            if (i > 0)
            {
                line.Append(',');
            }

            line.Append(sequence.Symbols[i].ToString(CultureInfo.InvariantCulture));
        }

        return line.Append("]}").ToString();
    }

    private static string JsonString(string value) => System.Text.Json.JsonSerializer.Serialize(value);
}
