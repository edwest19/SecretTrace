// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; own addresses re-read during a capture, 2026-12-19. AI-generated.
using System.Text;
using SecretTrace.Core;

namespace SecretTrace.Capture;

/// <summary>
/// Reads frames from an open handle into observations until the first limit is reached (ST-003, ST-008): the packet
/// count, the output cap (a line that would cross it is not written), the duration (measured on the injected clock), cancellation (ST-008), the end of the source or a read
/// error. Sequence numbers start at 0 in raw capture order. A read can block for as long as no packet arrives
/// (live on win10dev, 2026-12-12, a 30 s capture ran 47 s), so when the duration ends or cancellation is requested,
/// a timer calls pcap_breakloop to wake it. On Linux libpcap 1.10.4 that wakes a waiting read at once; while packets
/// keep arriving, libpcap checks for the break at the end of each buffer block, and this loop checks the deadline
/// before every read. The machine's own addresses can change during a capture (IPv6 temporary addresses do, about once a
/// day), so they are read again before a frame is labelled once <see cref="AddressRefreshInterval"/> has passed.
/// </summary>
internal static class CaptureRunner
{
    /// <summary>How old the list of the machine's own addresses may be when a frame's direction is decided.</summary>
    internal static readonly TimeSpan AddressRefreshInterval = TimeSpan.FromSeconds(10);

    public static string Run(
        CaptureHandle handle,
        ObservationBuilder builder,
        JsonlObservationWriter writer,
        CaptureLimits limits,
        TimeProvider clock,
        Action refreshAddresses,
        CancellationToken cancellation,
        out string? error,
        out long outputBytes)
    {
        error = null;
        outputBytes = 0;
        TimeSpan duration = TimeSpan.FromSeconds(limits.DurationSeconds);
        long sequence = 0;
        long addressesRead = clock.GetTimestamp();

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
                    if (clock.GetElapsedTime(addressesRead) >= AddressRefreshInterval)
                    {
                        refreshAddresses();
                        addressesRead = clock.GetTimestamp();
                    }

                    Observation observation = builder.Build(new CapturedFrame(sequence, timestamp, handle.LinkType, wireLength, data));
                    long lineBytes = Encoding.UTF8.GetByteCount(ObservationJsonl.Serialize(observation)) + 1; // + LF
                    if (outputBytes + lineBytes > limits.MaxOutputBytes)
                    {
                        return StopReasons.OutputCap;
                    }

                    writer.Write(observation);
                    outputBytes += lineBytes;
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
