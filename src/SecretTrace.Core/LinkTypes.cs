// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
namespace SecretTrace.Core;

/// <summary>
/// The libpcap link-layer header types the parser understands (https://www.tcpdump.org/linktypes.html).
/// Any other value is reported as <see cref="ParseOutcome.UnsupportedLinkType"/>; the parser never assumes Ethernet.
/// </summary>
public static class LinkTypes
{
    public const int Ethernet = 1;     // LINKTYPE_ETHERNET
    public const int Raw = 101;        // LINKTYPE_RAW: an IPv4 or IPv6 header, no link header
    public const int LinuxSll = 113;   // LINKTYPE_LINUX_SLL: Linux "cooked" capture v1, 16-byte header
    public const int Ipv4 = 228;       // LINKTYPE_IPV4
    public const int Ipv6 = 229;       // LINKTYPE_IPV6
    public const int LinuxSll2 = 276;  // LINKTYPE_LINUX_SLL2: Linux "cooked" capture v2, 20-byte header

    /// <summary>True for the link types listed above, the ones ST-005 requires.</summary>
    public static bool IsSupported(int linkType) => linkType is Ethernet or Raw or LinuxSll or Ipv4 or Ipv6 or LinuxSll2;
}
