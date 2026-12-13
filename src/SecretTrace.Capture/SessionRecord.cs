// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Globalization;
using System.Text;
using System.Text.Json;
using SecretTrace.Core;

namespace SecretTrace.Capture;

/// <summary>Why a capture stopped.</summary>
public static class StopReasons
{
    public const string PacketCount = "packet-count";
    public const string Duration = "duration";
    public const string Cancelled = "cancelled";
    public const string Ended = "ended";
    public const string OutputCap = "output-cap";
    public const string Error = "error";
}

/// <summary>
/// The session record of one capture (ST-004, ST-006, docs/OBSERVATION_SCHEMA.md "Session record version 2"):
/// limits, link type, clock, counters, libpcap's drop statistics, errors and the fixed visibility statement.
/// It holds no address, MAC, payload or libpcap error text.
/// </summary>
public sealed record SessionRecord
{
    public const int Version = 2;

    /// <summary>The only visibility this tool claims: what the one named interface delivered, never the whole LAN.</summary>
    public const string Visibility = "selected-interface-only";

    public required string CaptureId { get; init; }
    public required string InterfaceName { get; init; }
    public int? LinkType { get; init; }
    public bool? LinkTypeSupported { get; init; }
    public required CaptureLimits Limits { get; init; }
    public required DateTimeOffset StartedUtc { get; init; }
    public required DateTimeOffset EndedUtc { get; init; }
    public required string StopReason { get; init; }
    public bool PrivilegesDropped { get; init; }
    public long ObservationsWritten { get; init; }
    public long ObservationBytes { get; init; }
    public int RetentionDeleted { get; init; }
    public ParseCounters? Parse { get; init; }
    public LibpcapStatistics? Statistics { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>One line of JSON, fields in a fixed order, unknown values as explicit nulls, ended by one LF.</summary>
    public string Serialize()
    {
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            json.WriteNumber("sessionSchemaVersion", Version);
            json.WriteString("captureId", CaptureId);
            json.WriteString("interfaceName", InterfaceName);
            WriteNullable(json, "linkType", LinkType);
            if (LinkTypeSupported is { } supported) json.WriteBoolean("linkTypeSupported", supported); else json.WriteNull("linkTypeSupported");
            json.WriteBoolean("promiscuous", false);
            json.WriteStartObject("limits");
            json.WriteNumber("durationSeconds", Limits.DurationSeconds);
            json.WriteNumber("packetCount", Limits.PacketCount);
            json.WriteNumber("snapLength", Limits.SnapLength);
            json.WriteNumber("maxOutputBytes", Limits.MaxOutputBytes);
            json.WriteEndObject();
            json.WriteStartObject("clock");
            json.WriteString("source", "libpcap");
            json.WriteString("precision", "microsecond");
            json.WriteEndObject();
            json.WriteString("startedUtc", Timestamp(StartedUtc));
            json.WriteString("endedUtc", Timestamp(EndedUtc));
            json.WriteString("stopReason", StopReason);
            json.WriteBoolean("privilegesDropped", PrivilegesDropped);
            json.WriteNumber("observationsWritten", ObservationsWritten);
            json.WriteNumber("observationBytes", ObservationBytes);
            json.WriteNumber("retentionDeleted", RetentionDeleted);
            if (Parse is { } p)
            {
                json.WriteStartObject("parse");
                json.WriteNumber("frames", p.Frames);
                json.WriteNumber("parsed", p.Parsed);
                json.WriteNumber("truncated", p.Truncated);
                json.WriteNumber("malformed", p.Malformed);
                json.WriteNumber("unsupportedLinkType", p.UnsupportedLinkType);
                json.WriteNumber("notIp", p.NotIp);
                json.WriteNumber("laterFragments", p.LaterFragments);
                json.WriteEndObject();
            }
            else
            {
                json.WriteNull("parse");
            }

            if (Statistics is { } s)
            {
                json.WriteStartObject("libpcapStats");
                json.WriteNumber("received", s.Received);
                json.WriteNumber("dropped", s.Dropped);
                json.WriteNumber("interfaceDropped", s.InterfaceDropped);
                json.WriteEndObject();
            }
            else
            {
                json.WriteNull("libpcapStats");
            }

            WriteCodes(json, "errors", Errors);
            WriteCodes(json, "warnings", Warnings);
            json.WriteString("visibility", Visibility);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    private static void WriteNullable(Utf8JsonWriter json, string name, int? value)
    {
        if (value is { } v) json.WriteNumber(name, v); else json.WriteNull(name);
    }

    private static void WriteCodes(Utf8JsonWriter json, string name, IReadOnlyList<string> codes)
    {
        json.WriteStartArray(name);
        foreach (string code in codes)
        {
            json.WriteStringValue(code);
        }

        json.WriteEndArray();
    }

    private static string Timestamp(DateTimeOffset value) =>
        ObservationRules.TruncateToMicroseconds(value).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'", CultureInfo.InvariantCulture);
}
