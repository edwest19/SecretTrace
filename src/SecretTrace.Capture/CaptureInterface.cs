// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Net;

namespace SecretTrace.Capture;

/// <summary>
/// One interface as libpcap lists it (ST-002). <see cref="LocalAddresses"/> stays in memory: it is used only to
/// decide direction and is never printed or written.
/// </summary>
public sealed record CaptureInterface(string Name, bool IsUp, bool IsRunning, bool IsLoopback)
{
    internal IReadOnlyList<IPAddress> LocalAddresses { get; init; } = [];
}
