// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; ARP is parsed from 2026-12-19. AI-generated.
namespace SecretTrace.Core;

/// <summary>How far the parser got with a frame (ST-005).</summary>
public enum ParseOutcome
{
    /// <summary>Every header the parser looks at was present and well formed.</summary>
    Parsed,

    /// <summary>The captured bytes ended inside a header the parser needed.</summary>
    Truncated,

    /// <summary>A header contradicted itself or exceeded a parser bound.</summary>
    Malformed,

    /// <summary>The link type is not one the parser understands.</summary>
    UnsupportedLinkType,

    /// <summary>The link layer carried something other than IPv4, IPv6 or ARP, such as LLDP.</summary>
    NotIp,
}
