// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; arp added 2026-12-19 (README revision 0.13). AI-generated.
namespace SecretTrace.Core;

/// <summary>The string values the observation schema allows (docs/OBSERVATION_SCHEMA.md).</summary>
public static class Directions
{
    public const string In = "in";
    public const string Out = "out";
    public const string Unknown = "unknown";

    internal static bool IsValid(string? value) => value is In or Out or Unknown;
}

/// <summary>Transport values. "other" is an IP protocol the parser does not break down; "arp" is ARP, which runs beside IP, not over it; "unknown" means it could not be told.</summary>
public static class Transports
{
    public const string Tcp = "tcp";
    public const string Udp = "udp";
    public const string Icmp = "icmp";
    public const string Other = "other";
    public const string Arp = "arp";
    public const string Unknown = "unknown";

    internal static bool IsValid(string? value) => value is Tcp or Udp or Icmp or Other or Arp or Unknown;
}

/// <summary>Port classes, using the IANA ranges of RFC 6335 section 6.</summary>
public static class PortClasses
{
    public const string WellKnown = "well-known";
    public const string Registered = "registered";
    public const string Dynamic = "dynamic";
    public const string Unknown = "unknown";

    internal static bool IsValid(string? value) => value is WellKnown or Registered or Dynamic or Unknown;

    /// <summary>0-1023 well-known, 1024-49151 registered, 49152-65535 dynamic, anything else unknown.</summary>
    public static string Classify(int? port) => port switch
    {
        null => Unknown,
        >= 0 and <= 1023 => WellKnown,
        >= 1024 and <= 49151 => Registered,
        >= 49152 and <= 65535 => Dynamic,
        _ => Unknown,
    };
}
