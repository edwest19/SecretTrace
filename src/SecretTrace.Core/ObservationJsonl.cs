// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; schema version 2, 2026-12-19. AI-generated.
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace SecretTrace.Core;

/// <summary>
/// Writes and reads schema version 2 observations as single JSONL lines (ST-006). The output is canonical:
/// fields always appear in <see cref="FieldOrder"/>, unknown values are explicit nulls, numbers are invariant
/// integers and timestamps always have six fractional digits. The reader accepts only that canonical form.
/// </summary>
public static class ObservationJsonl
{
    /// <summary>The UTC timestamp format: always six fractional digits and a literal Z.</summary>
    public const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'";

    /// <summary>The longest line the reader accepts, in characters. A canonical line is far shorter.</summary>
    public const int MaxLineLength = 1024;

    /// <summary>Every field of schema version 2 (the same as version 1), in the order it is written.</summary>
    public static IReadOnlyList<string> FieldOrder { get; } =
    [
        "schemaVersion", "sequence", "timestampUtc", "captureId", "interfaceId", "direction", "ipVersion",
        "transport", "sourceId", "destinationId", "sourcePortClass", "destinationPortClass", "wireLength",
        "capturedLength", "tcpFlags",
    ];

    /// <summary>Serializes one observation as a JSON line, without the line ending.</summary>
    public static string Serialize(Observation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (ObservationRules.FindInvalidField(observation) is { } field)
        {
            throw new ObservationFormatException(field);
        }

        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = false }))
        {
            json.WriteStartObject();
            json.WriteNumber("schemaVersion", observation.SchemaVersion);
            json.WriteNumber("sequence", observation.Sequence);
            json.WriteString("timestampUtc", observation.TimestampUtc.UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture));
            json.WriteString("captureId", observation.CaptureId);
            json.WriteString("interfaceId", observation.InterfaceId);
            json.WriteString("direction", observation.Direction);
            WriteNullableNumber(json, "ipVersion", observation.IpVersion);
            json.WriteString("transport", observation.Transport);
            WriteNullableString(json, "sourceId", observation.SourceId);
            WriteNullableString(json, "destinationId", observation.DestinationId);
            json.WriteString("sourcePortClass", observation.SourcePortClass);
            json.WriteString("destinationPortClass", observation.DestinationPortClass);
            WriteNullableNumber(json, "wireLength", observation.WireLength);
            WriteNullableNumber(json, "capturedLength", observation.CapturedLength);
            WriteNullableNumber(json, "tcpFlags", observation.TcpFlags);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>
    /// Parses one canonical JSON line. Throws <see cref="ObservationFormatException"/>, naming the field but not
    /// its value, for anything that breaks the schema: a missing, extra or reordered field, a wrong type, a value
    /// out of range, or a line that is valid but not in canonical form.
    /// </summary>
    public static Observation Deserialize(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (line.Length > MaxLineLength)
        {
            throw new ObservationFormatException("(line length)");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(line);
        }
        catch (JsonException)
        {
            // The parser's own message can quote the input, so it is not passed on.
            throw new ObservationFormatException("(json)");
        }

        using (document)
        {
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new ObservationFormatException("(object)");
            }

            var properties = new List<JsonProperty>(root.EnumerateObject());
            for (int i = 0; i < Math.Max(properties.Count, FieldOrder.Count); i++)
            {
                if (i >= properties.Count) throw new ObservationFormatException(FieldOrder[i]);
                if (i >= FieldOrder.Count || properties[i].Name != FieldOrder[i]) throw new ObservationFormatException("(field order)");
            }

            JsonElement Field(int index) => properties[index].Value;

            var observation = new Observation
            {
                SchemaVersion = (int)ReadInteger(Field(0), "schemaVersion", int.MinValue, int.MaxValue),
                Sequence = ReadInteger(Field(1), "sequence", 0, long.MaxValue),
                TimestampUtc = ReadTimestamp(Field(2)),
                CaptureId = ReadString(Field(3), "captureId"),
                InterfaceId = ReadString(Field(4), "interfaceId"),
                Direction = ReadString(Field(5), "direction"),
                IpVersion = ReadNullableInt(Field(6), "ipVersion"),
                Transport = ReadString(Field(7), "transport"),
                SourceId = ReadNullableString(Field(8), "sourceId"),
                DestinationId = ReadNullableString(Field(9), "destinationId"),
                SourcePortClass = ReadString(Field(10), "sourcePortClass"),
                DestinationPortClass = ReadString(Field(11), "destinationPortClass"),
                WireLength = ReadNullableInt(Field(12), "wireLength"),
                CapturedLength = ReadNullableInt(Field(13), "capturedLength"),
                TcpFlags = ReadNullableInt(Field(14), "tcpFlags"),
            };

            if (ObservationRules.FindInvalidField(observation) is { } invalid)
            {
                throw new ObservationFormatException(invalid);
            }

            // Valid but differently written (extra spaces, escaped letters, 1E0): not canonical.
            if (!string.Equals(Serialize(observation), line, StringComparison.Ordinal))
            {
                throw new ObservationFormatException("(canonical form)");
            }

            return observation;
        }
    }

    private static void WriteNullableNumber(Utf8JsonWriter json, string name, int? value)
    {
        if (value is { } number) json.WriteNumber(name, number);
        else json.WriteNull(name);
    }

    private static void WriteNullableString(Utf8JsonWriter json, string name, string? value)
    {
        if (value is null) json.WriteNull(name);
        else json.WriteString(name, value);
    }

    private static long ReadInteger(JsonElement element, string field, long minimum, long maximum)
    {
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetInt64(out long value) || value < minimum || value > maximum)
        {
            throw new ObservationFormatException(field);
        }

        return value;
    }

    private static int? ReadNullableInt(JsonElement element, string field) =>
        element.ValueKind == JsonValueKind.Null ? null : (int)ReadInteger(element, field, int.MinValue, int.MaxValue);

    private static string ReadString(JsonElement element, string field) =>
        element.ValueKind == JsonValueKind.String ? element.GetString()! : throw new ObservationFormatException(field);

    private static string? ReadNullableString(JsonElement element, string field) =>
        element.ValueKind == JsonValueKind.Null ? null : ReadString(element, field);

    private static DateTimeOffset ReadTimestamp(JsonElement element)
    {
        string text = ReadString(element, "timestampUtc");
        if (!DateTimeOffset.TryParseExact(text, TimestampFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset value))
        {
            throw new ObservationFormatException("timestampUtc");
        }

        return value;
    }
}
