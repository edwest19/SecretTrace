// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
namespace SecretTrace.Core;

/// <summary>
/// Turns captured frames into observations (ST-005, ST-007). Raw addresses go only to the pseudonymizer and the
/// direction resolver; payload bytes are never read. Every frame gets exactly one observation, and its outcome
/// is counted in <see cref="Counters"/>.
/// </summary>
public sealed class ObservationBuilder
{
    private readonly string captureId;
    private readonly string interfaceId;
    private readonly Pseudonymizer pseudonymizer;
    private readonly DirectionResolver directionResolver;

    public ObservationBuilder(string captureId, string interfaceId, Pseudonymizer pseudonymizer, DirectionResolver directionResolver)
    {
        ArgumentNullException.ThrowIfNull(pseudonymizer);
        ArgumentNullException.ThrowIfNull(directionResolver);
        if (!ObservationRules.IsOpaqueId(captureId))
        {
            throw new ArgumentException("The capture id must be 1 to 64 letters, digits, '.', '_' or '-'.", nameof(captureId));
        }

        if (!ObservationRules.IsOpaqueId(interfaceId))
        {
            throw new ArgumentException("The interface id must be 1 to 64 letters, digits, '.', '_' or '-'.", nameof(interfaceId));
        }

        this.captureId = captureId;
        this.interfaceId = interfaceId;
        this.pseudonymizer = pseudonymizer;
        this.directionResolver = directionResolver;
    }

    public ParseCounters Counters { get; } = new();

    public Observation Build(CapturedFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (frame.Sequence < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(frame), "The sequence number must not be negative.");
        }

        int capturedLength = frame.Data.Length;
        if (frame.WireLength is { } wire && (wire < 0 || wire < capturedLength))
        {
            throw new ArgumentOutOfRangeException(nameof(frame), "The wire length must not be negative or shorter than the captured bytes.");
        }

        ParsedHeaders headers = HeaderParser.Parse(frame.LinkType, frame.Data.Span);
        Counters.Count(headers.Outcome, headers.IsLaterFragment);

        return new Observation
        {
            Sequence = frame.Sequence,
            TimestampUtc = ObservationRules.TruncateToMicroseconds(frame.TimestampUtc),
            CaptureId = captureId,
            InterfaceId = interfaceId,
            Direction = directionResolver.Resolve(headers.Source, headers.Destination),
            IpVersion = headers.IpVersion,
            Transport = headers.Transport,
            SourceId = headers.Source is null ? null : pseudonymizer.Pseudonym(headers.Source),
            DestinationId = headers.Destination is null ? null : pseudonymizer.Pseudonym(headers.Destination),
            SourcePortClass = PortClasses.Classify(headers.SourcePort),
            DestinationPortClass = PortClasses.Classify(headers.DestinationPort),
            WireLength = frame.WireLength,
            CapturedLength = capturedLength,
            TcpFlags = headers.TcpFlags,
        };
    }
}
