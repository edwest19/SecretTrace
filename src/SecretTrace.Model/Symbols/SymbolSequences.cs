// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13; reader added for M5 the same day; 300 s span for contract version 2 on 2026-12-18. AI-generated.
using System.Globalization;
using System.Text;
using System.Text.Json;
using SecretTrace.Core;

namespace SecretTrace.Model.Symbols;

/// <summary>One sequence of symbols from one capture, in capture order.</summary>
public sealed record SymbolSequence(string CaptureId, long FirstSequence, DateTimeOffset StartUtc, IReadOnlyList<int> Symbols);

/// <summary>The sequences made from a list of observations, and how many observations had no symbol.</summary>
public sealed record SymbolSequenceResult(IReadOnlyList<SymbolSequence> Sequences, int WithoutWireLength);

/// <summary>
/// Splits observations into symbol sequences (symbol contract version 3, docs/OBSERVATION_SCHEMA.md): a new sequence
/// starts at a new capture, wherever two symbols are more than <see cref="MaxGap"/> apart, and at the first symbol
/// <see cref="MaxSpan"/> or more after the sequence's first symbol, so no sequence spans 300 s. Observations with no
/// wire length have no symbol; they are counted and left out, and the gap is measured between the symbols on either
/// side of them.
/// </summary>
public static class SymbolSequences
{
    public static readonly TimeSpan MaxGap = TimeSpan.FromSeconds(60);

    public static readonly TimeSpan MaxSpan = TimeSpan.FromSeconds(300);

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

            if (current is null || observation.CaptureId != captureId || observation.TimestampUtc - last > MaxGap
                || observation.TimestampUtc - start >= MaxSpan)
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
    /// <c>{"symbolContractVersion":2,"captureId":"…","firstSequence":0,"startUtc":"…","symbols":[…]}</c>.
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

    private static string JsonString(string value) => JsonSerializer.Serialize(value);

    /// <summary>The longest symbol line read, in characters (a little over 1,000,000 symbols of three digits).</summary>
    public const int MaxLineLength = 4_200_000;

    private static readonly string[] FieldOrder = ["symbolContractVersion", "captureId", "firstSequence", "startUtc", "symbols"];

    /// <summary>
    /// Reads one line written by <see cref="Serialize"/> (M5). Strict: the fields, their order and the form must be exactly
    /// what <see cref="Serialize"/> writes, the contract version must be 3 and every symbol 0 to 287. A line that breaks
    /// a rule throws <see cref="SymbolFormatException"/>, which names the field, never the value.
    /// </summary>
    public static SymbolSequence Deserialize(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (line.Length > MaxLineLength)
        {
            throw new SymbolFormatException("(line length)");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(line);
        }
        catch (JsonException)
        {
            throw new SymbolFormatException("(json)");
        }

        using (document)
        {
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new SymbolFormatException("(object)");
            }

            var properties = root.EnumerateObject().ToList();
            if (properties.Count != FieldOrder.Length)
            {
                throw new SymbolFormatException("(field count)");
            }

            for (int i = 0; i < FieldOrder.Length; i++)
            {
                if (properties[i].Name != FieldOrder[i])
                {
                    throw new SymbolFormatException("(field order)");
                }
            }

            if (!TryGetInt32(root.GetProperty("symbolContractVersion"), out int version) || version != SymbolContract.Version)
            {
                throw new SymbolFormatException("symbolContractVersion");
            }

            JsonElement id = root.GetProperty("captureId");
            if (id.ValueKind != JsonValueKind.String || !SecretTrace.Core.ObservationRules.IsOpaqueId(id.GetString()))
            {
                throw new SymbolFormatException("captureId");
            }

            JsonElement firstElement = root.GetProperty("firstSequence");
            if (firstElement.ValueKind != JsonValueKind.Number || !firstElement.TryGetInt64(out long first) || first < 0)
            {
                throw new SymbolFormatException("firstSequence");
            }

            JsonElement startText = root.GetProperty("startUtc");
            if (startText.ValueKind != JsonValueKind.String || !DateTimeOffset.TryParseExact(
                startText.GetString(), "yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset start))
            {
                throw new SymbolFormatException("startUtc");
            }

            JsonElement array = root.GetProperty("symbols");
            if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() == 0)
            {
                throw new SymbolFormatException("symbols");
            }

            var symbols = new int[array.GetArrayLength()];
            int k = 0;
            foreach (JsonElement element in array.EnumerateArray())
            {
                if (!TryGetInt32(element, out int symbol) || symbol < 0 || symbol >= SymbolContract.SymbolCount)
                {
                    throw new SymbolFormatException("symbols");
                }

                symbols[k++] = symbol;
            }

            var sequence = new SymbolSequence(id.GetString()!, first, start, symbols);
            if (Serialize(sequence) != line)
            {
                throw new SymbolFormatException("(canonical form)");
            }

            return sequence;
        }
    }

    // TryGetInt32 throws on a string or other non-number, so the kind is checked first.
    private static bool TryGetInt32(JsonElement element, out int value)
    {
        value = 0;
        return element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out value);
    }
}

/// <summary>A symbol line broke the format. The message names the field only, never the value.</summary>
public sealed class SymbolFormatException(string field) : FormatException($"The symbol line is not valid ({field}).")
{
    public string Field { get; } = field;
}
