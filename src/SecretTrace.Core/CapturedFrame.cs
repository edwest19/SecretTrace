// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
namespace SecretTrace.Core;

/// <summary>
/// One frame as a capture adapter (or a test) hands it to the parser.
/// <paramref name="Data"/> is the captured bytes; only header bytes are ever read from it, and nothing keeps it.
/// </summary>
/// <param name="Sequence">Position in raw capture order, assigned by the capture adapter.</param>
/// <param name="TimestampUtc">Capture time, in UTC.</param>
/// <param name="LinkType">The libpcap link type of <paramref name="Data"/> (see <see cref="LinkTypes"/>).</param>
/// <param name="WireLength">Length of the frame on the wire, or null if the adapter does not know it.</param>
/// <param name="Data">The captured bytes, possibly cut short by the snap length.</param>
public sealed record CapturedFrame(
    long Sequence,
    DateTimeOffset TimestampUtc,
    int LinkType,
    int? WireLength,
    ReadOnlyMemory<byte> Data);
