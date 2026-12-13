// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; raw IP changed to DLT_RAW 2026-12-13. AI-generated.
namespace SecretTrace.Core;

/// <summary>
/// The libpcap link-layer header types the parser understands, as the DLT values that <c>pcap_datalink()</c> returns on
/// Linux (https://www.tcpdump.org/linktypes.html). For these types the DLT and the LINKTYPE stored in savefiles are equal,
/// except raw IP: LINKTYPE_RAW is 101, but a live handle reports DLT_RAW, 12 on Linux (README revision 0.5, ST-005;
/// docs/findings/2026-12-13-ST-009-independent-review.md, D1). SecretTrace reads no savefiles, so 101 is not accepted.
/// Any other value is reported as <see cref="ParseOutcome.UnsupportedLinkType"/>; the parser never assumes Ethernet.
/// </summary>
public static class LinkTypes
{
    public const int Ethernet = 1;     // LINKTYPE_ETHERNET
    public const int Raw = 12;         // DLT_RAW on Linux (14 only on OpenBSD): an IPv4 or IPv6 header, no link header
    public const int LinuxSll = 113;   // LINKTYPE_LINUX_SLL: Linux "cooked" capture v1, 16-byte header
    public const int Ipv4 = 228;       // LINKTYPE_IPV4
    public const int Ipv6 = 229;       // LINKTYPE_IPV6
    public const int LinuxSll2 = 276;  // LINKTYPE_LINUX_SLL2: Linux "cooked" capture v2, 20-byte header

    /// <summary>True for the link types listed above, the ones ST-005 requires.</summary>
    public static bool IsSupported(int linkType) => linkType is Ethernet or Raw or LinuxSll or Ipv4 or Ipv6 or LinuxSll2;
}
