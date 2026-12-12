// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
namespace SecretTrace.Core;

/// <summary>
/// Counts of what the parser saw (ST-005). Unsupported and malformed frames are counted here and still get a
/// record with unknown values, so nothing is dropped silently. Not thread-safe: one builder per capture.
/// </summary>
public sealed class ParseCounters
{
    public long Frames { get; private set; }
    public long Parsed { get; private set; }
    public long Truncated { get; private set; }
    public long Malformed { get; private set; }
    public long UnsupportedLinkType { get; private set; }
    public long NotIp { get; private set; }
    public long LaterFragments { get; private set; }

    internal void Count(ParseOutcome outcome, bool laterFragment)
    {
        Frames++;
        switch (outcome)
        {
            case ParseOutcome.Parsed: Parsed++; break;
            case ParseOutcome.Truncated: Truncated++; break;
            case ParseOutcome.Malformed: Malformed++; break;
            case ParseOutcome.UnsupportedLinkType: UnsupportedLinkType++; break;
            case ParseOutcome.NotIp: NotIp++; break;
            default: throw new ArgumentOutOfRangeException(nameof(outcome));
        }

        if (laterFragment)
        {
            LaterFragments++;
        }
    }
}
