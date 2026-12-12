// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using SecretTrace.Core;

namespace SecretTrace.Capture;

/// <summary>
/// Reads frames from an open handle into observations until the first limit is reached (ST-003): the packet
/// count, the duration (measured on the injected clock), cancellation (ST-008), the end of the source or a read
/// error. Sequence numbers start at 0 in raw capture order. A read can block for as long as no packet arrives
/// (live on win10dev, 2026-12-12, a 30 s capture ran 47 s), so when the duration ends or cancellation is requested,
/// a timer calls pcap_breakloop to wake it. On Linux libpcap 1.10.4 that wakes a waiting read at once; while packets
/// keep arriving, libpcap checks for the break at the end of each buffer block, and this loop checks the deadline
/// before every read.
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
        TimeSpan duration = TimeSpan.FromSeconds(limits.DurationSeconds);
        long sequence = 0;

        using var deadline = new CancellationTokenSource(duration, clock);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellation, deadline.Token);
        using CancellationTokenRegistration wake = stop.Token.Register(handle.Break);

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

            if (deadline.IsCancellationRequested)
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
                case ReadOutcome.Ended when cancellation.IsCancellationRequested:
                    return StopReasons.Cancelled;
                case ReadOutcome.Ended when deadline.IsCancellationRequested:
                    return StopReasons.Duration;
                case ReadOutcome.Ended:
                    return StopReasons.Ended;
                default:
                    error = CaptureErrors.ReadFailed;
                    return StopReasons.Error;
            }
        }
    }
}
