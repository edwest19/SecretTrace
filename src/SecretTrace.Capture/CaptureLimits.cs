// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
namespace SecretTrace.Capture;

/// <summary>
/// The explicit bounds of one capture (ST-003): duration, packet count and snap length, with the README defaults
/// and hard caps. Promiscuous mode is not a setting: it is always off.
/// </summary>
public sealed record CaptureLimits
{
    public const int DefaultDurationSeconds = 60;
    public const int MaxDurationSeconds = 3600;
    public const int DefaultPacketCount = 1000;
    public const int MaxPacketCount = 1_000_000;
    public const int DefaultSnapLength = 128;

    /// <summary>libpcap's largest snap length (MAXIMUM_SNAPLEN in libpcap 1.10.4's pcap-int.h).</summary>
    public const int MaxSnapLength = 262144;

    public int DurationSeconds { get; init; } = DefaultDurationSeconds;
    public int PacketCount { get; init; } = DefaultPacketCount;
    public int SnapLength { get; init; } = DefaultSnapLength;

    /// <summary>Null when the limits are valid, otherwise a fixed message naming the limit (never the value given).</summary>
    public string? Validate()
    {
        if (DurationSeconds is < 1 or > MaxDurationSeconds)
        {
            return $"The duration must be 1 to {MaxDurationSeconds} seconds.";
        }

        if (PacketCount is < 1 or > MaxPacketCount)
        {
            return $"The packet count must be 1 to {MaxPacketCount}.";
        }

        if (SnapLength is < 1 or > MaxSnapLength)
        {
            return $"The snap length must be 1 to {MaxSnapLength} bytes.";
        }

        return null;
    }
}
