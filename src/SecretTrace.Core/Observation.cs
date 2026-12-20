// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; schema version 2 (ARP), 2026-12-19. AI-generated.
namespace SecretTrace.Core;

/// <summary>
/// One exported metadata record, schema version 2 (docs/OBSERVATION_SCHEMA.md, ST-006). It holds no payload,
/// no raw address, no MAC address and no name: only pseudonyms, classes and counts (ST-007).
/// Null means unknown and is written as an explicit JSON null.
/// </summary>
public sealed record Observation
{
    public const int CurrentSchemaVersion = 2;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public required long Sequence { get; init; }
    public required DateTimeOffset TimestampUtc { get; init; }
    public required string CaptureId { get; init; }
    public required string InterfaceId { get; init; }
    public required string Direction { get; init; }
    public int? IpVersion { get; init; }
    public required string Transport { get; init; }
    public string? SourceId { get; init; }
    public string? DestinationId { get; init; }
    public required string SourcePortClass { get; init; }
    public required string DestinationPortClass { get; init; }
    public int? WireLength { get; init; }
    public int? CapturedLength { get; init; }
    public int? TcpFlags { get; init; }
}
