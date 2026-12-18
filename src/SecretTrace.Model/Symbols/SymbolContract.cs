// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13; version 2 on 2026-12-18. AI-generated.
using SecretTrace.Core;

namespace SecretTrace.Model.Symbols;

/// <summary>
/// Symbol contract version 2 (README ST-011, revision 0.11; docs/OBSERVATION_SCHEMA.md "Symbol contract version 2"):
/// the symbols of version 1 (owner approved 2026-12-13), with sequences of at most 300 s (<see cref="SymbolSequences"/>).
/// Each observation becomes one of 240 symbols,
/// <c>symbol = ((transport * 3 + direction) * 4 + destinationPortClass) * 4 + lengthBin</c>.
/// Unknown values are symbols of their own, never guessed. An observation with no wire length has no symbol.
/// </summary>
public static class SymbolContract
{
    public const int Version = 2;

    /// <summary>Index = position in this list.</summary>
    public static IReadOnlyList<string> TransportOrder { get; } =
        [Transports.Tcp, Transports.Udp, Transports.Icmp, Transports.Other, Transports.Unknown];

    public static IReadOnlyList<string> DirectionOrder { get; } = [Directions.In, Directions.Out, Directions.Unknown];

    public static IReadOnlyList<string> PortClassOrder { get; } =
        [PortClasses.WellKnown, PortClasses.Registered, PortClasses.Dynamic, PortClasses.Unknown];

    /// <summary>The largest wire length, in bytes, of length bins 0, 1 and 2; bin 3 is everything larger.</summary>
    public static IReadOnlyList<int> LengthBinUpperLimits { get; } = [100, 300, 1000];

    public const int LengthBinCount = 4;

    public const int SymbolCount = 5 * 3 * 4 * LengthBinCount;

    /// <summary>The wire-length bin: up to 100 bytes is 0, 101 to 300 is 1, 301 to 1000 is 2, more is 3.</summary>
    public static int LengthBin(int wireLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(wireLength);
        return wireLength <= 100 ? 0 : wireLength <= 300 ? 1 : wireLength <= 1000 ? 2 : 3;
    }

    /// <summary>The observation's symbol, 0 to 239, or null when its wire length is unknown.</summary>
    public static int? Encode(Observation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (observation.WireLength is not int wireLength)
        {
            return null;
        }

        return Encode(observation.Transport, observation.Direction, observation.DestinationPortClass, LengthBin(wireLength));
    }

    /// <summary>The symbol for one combination of the four features.</summary>
    public static int Encode(string transport, string direction, string destinationPortClass, int lengthBin)
    {
        int t = IndexOf(TransportOrder, transport, nameof(transport));
        int d = IndexOf(DirectionOrder, direction, nameof(direction));
        int p = IndexOf(PortClassOrder, destinationPortClass, nameof(destinationPortClass));
        if (lengthBin is < 0 or >= LengthBinCount)
        {
            throw new ArgumentOutOfRangeException(nameof(lengthBin), lengthBin, "Length bins are 0 to 3.");
        }

        return ((t * 3 + d) * 4 + p) * LengthBinCount + lengthBin;
    }

    private static int IndexOf(IReadOnlyList<string> values, string value, string name)
    {
        for (int i = 0; i < values.Count; i++)
        {
            if (values[i] == value)
            {
                return i;
            }
        }

        // The value itself is not echoed (the observation schema's rule for rejected values).
        throw new ArgumentException("Not a value of symbol contract version 1.", name);
    }
}
