// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using SecretTrace.Core;

namespace SecretTrace.Capture;

/// <summary>
/// Reads frames from an open handle into observations until the first limit is reached (ST-003): the packet
/// count, the duration (measured on the injected clock), cancellation (ST-008), the end of the source or a read
/// error. Sequence numbers start at 0 in raw capture order.
/// </summary>
internal static class CaptureRunner
{
    public static string Run(
        CaptureHandle handle,
        ObservationBuilder builder,
        JsonlObservationWriter writer,
        CaptureLimits limits,
        TimeProvider clock,
        CancellationToken cancellation,
        out string? error)
    {
        error = null;
        long started = clock.GetTimestamp();
        TimeSpan duration = TimeSpan.FromSeconds(limits.DurationSeconds);
        long sequence = 0;

        while (true)
        {
            if (sequence >= limits.PacketCount)
            {
                return StopReasons.PacketCount;
            }

            if (cancellation.IsCancellationRequested)
            {
                return StopReasons.Cancelled;
            }

            if (clock.GetElapsedTime(started) >= duration)
            {
                return StopReasons.Duration;
            }

            switch (handle.Next(out ReadOnlyMemory<byte> data, out DateTimeOffset timestamp, out int? wireLength))
            {
                case ReadOutcome.Frame:
                    writer.Write(builder.Build(new CapturedFrame(sequence, timestamp, handle.LinkType, wireLength, data)));
                    sequence++;
                    break;
                case ReadOutcome.Timeout:
                    break;
                case ReadOutcome.Ended:
                    return StopReasons.Ended;
                default:
                    error = CaptureErrors.ReadFailed;
                    return StopReasons.Error;
            }
        }
    }
}
