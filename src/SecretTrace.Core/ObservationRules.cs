// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; schema version 2, 2026-12-19. AI-generated.
namespace SecretTrace.Core;

/// <summary>The value rules of schema version 2, shared by the builder, the writer and the reader (ST-006).</summary>
public static class ObservationRules
{
    /// <summary>The longest opaque id accepted, in characters.</summary>
    public const int MaxIdLength = 64;

    /// <summary>
    /// True for an opaque id: 1 to 64 ASCII letters, digits, '.', '_' or '-'. This keeps ids from carrying
    /// free text, though it cannot stop a caller from choosing a meaningful name.
    /// </summary>
    public static bool IsOpaqueId(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > MaxIdLength)
        {
            return false;
        }

        foreach (char c in value)
        {
            bool allowed = c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '.' or '_' or '-';
            if (!allowed)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Converts to UTC and drops anything finer than a microsecond, the precision the schema keeps.</summary>
    public static DateTimeOffset TruncateToMicroseconds(DateTimeOffset value)
    {
        long ticks = value.UtcTicks;
        return new DateTimeOffset(ticks - (ticks % 10), TimeSpan.Zero);
    }

    /// <summary>Returns the name of the first field that breaks a rule, or null if the observation is valid.</summary>
    public static string? FindInvalidField(Observation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (observation.SchemaVersion != Observation.CurrentSchemaVersion) return "schemaVersion";
        if (observation.Sequence < 0) return "sequence";
        if (observation.TimestampUtc.Offset != TimeSpan.Zero
            || observation.TimestampUtc.UtcTicks % 10 != 0) return "timestampUtc";
        if (!IsOpaqueId(observation.CaptureId)) return "captureId";
        if (!IsOpaqueId(observation.InterfaceId)) return "interfaceId";
        if (!Directions.IsValid(observation.Direction)) return "direction";
        if (observation.IpVersion is not (null or 4 or 6)) return "ipVersion";
        if (!Transports.IsValid(observation.Transport)) return "transport";
        if (observation.Transport == Transports.Arp && observation.IpVersion is not null) return "ipVersion";
        if (observation.SourceId is not null && !IsOpaqueId(observation.SourceId)) return "sourceId";
        if (observation.DestinationId is not null && !IsOpaqueId(observation.DestinationId)) return "destinationId";
        if (!PortClasses.IsValid(observation.SourcePortClass)) return "sourcePortClass";
        if (!PortClasses.IsValid(observation.DestinationPortClass)) return "destinationPortClass";
        if (observation.WireLength is < 0) return "wireLength";
        if (observation.CapturedLength is < 0) return "capturedLength";
        if (observation.WireLength is { } wire && observation.CapturedLength is { } captured && captured > wire) return "capturedLength";
        if (observation.TcpFlags is { } flags && (flags is < 0 or > 255 || observation.Transport != Transports.Tcp)) return "tcpFlags";
        return null;
    }
}

/// <summary>
/// An observation or JSONL line broke the schema. The message names the field only and never repeats the
/// offending value, which might be sensitive (ST-007).
/// </summary>
public sealed class ObservationFormatException : FormatException
{
    public ObservationFormatException(string field)
        : base($"Observation field '{field}' is missing or invalid.")
    {
        Field = field;
    }

    public string Field { get; }
}
