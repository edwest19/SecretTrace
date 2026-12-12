// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
namespace SecretTrace.Core;

/// <summary>
/// Writes observations to a text writer, one canonical line each, ended by a single LF on every platform
/// (ST-006). Sequence numbers must strictly increase, so a file always keeps raw capture order.
/// The caller owns the text writer and its encoding, which should be UTF-8 without a byte order mark.
/// </summary>
public sealed class JsonlObservationWriter
{
    private readonly TextWriter output;
    private long? lastSequence;

    public JsonlObservationWriter(TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        this.output = output;
    }

    public long LinesWritten { get; private set; }

    public void Write(Observation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (lastSequence is { } last && observation.Sequence <= last)
        {
            throw new InvalidOperationException("Sequence numbers must strictly increase.");
        }

        string line = ObservationJsonl.Serialize(observation);
        output.Write(line);
        output.Write('\n');
        lastSequence = observation.Sequence;
        LinesWritten++;
    }
}
