// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Net;

namespace SecretTrace.Core;

/// <summary>
/// Decides direction relative to the monitoring host (docs/OBSERVATION_SCHEMA.md), from a list of the host's own
/// addresses that the caller supplies. Nothing is guessed: if neither or both ends are local, the answer is "unknown".
/// </summary>
public sealed class DirectionResolver
{
    private readonly HashSet<IPAddress> local;

    public DirectionResolver(IEnumerable<IPAddress> localAddresses)
    {
        ArgumentNullException.ThrowIfNull(localAddresses);
        local = new HashSet<IPAddress>(localAddresses);
    }

    internal string Resolve(IPAddress? source, IPAddress? destination)
    {
        if (source is null || destination is null)
        {
            return Directions.Unknown;
        }

        bool sourceLocal = local.Contains(source);
        bool destinationLocal = local.Contains(destination);
        return (sourceLocal, destinationLocal) switch
        {
            (true, false) => Directions.Out,
            (false, true) => Directions.In,
            _ => Directions.Unknown,
        };
    }
}
