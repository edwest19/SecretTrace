// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
namespace SecretTrace.Capture;

public enum InterfaceChoice
{
    Selected,
    NoNameGiven,
    AnyRejected,
    NotFound,
}

/// <summary>
/// Explicit interface selection by name (ST-002): the name must match a listed interface exactly. There is no
/// default and no guessing, and the libpcap "any" pseudo-interface is always rejected.
/// </summary>
public static class InterfaceSelection
{
    public const string AnyPseudoInterface = "any";

    public static InterfaceChoice Select(IReadOnlyList<CaptureInterface> interfaces, string? name, out CaptureInterface? selected)
    {
        ArgumentNullException.ThrowIfNull(interfaces);
        selected = null;
        if (string.IsNullOrEmpty(name))
        {
            return InterfaceChoice.NoNameGiven;
        }

        if (string.Equals(name, AnyPseudoInterface, StringComparison.Ordinal))
        {
            return InterfaceChoice.AnyRejected;
        }

        selected = interfaces.FirstOrDefault(i => string.Equals(i.Name, name, StringComparison.Ordinal));
        return selected is null ? InterfaceChoice.NotFound : InterfaceChoice.Selected;
    }

    /// <summary>A fixed message for each refusal. The name the user typed is never echoed.</summary>
    public static string Message(InterfaceChoice choice) => choice switch
    {
        InterfaceChoice.Selected => "Interface selected.",
        InterfaceChoice.NoNameGiven => "Name an interface with --interface; run 'secrettrace interfaces' to list them.",
        InterfaceChoice.AnyRejected => "The 'any' pseudo-interface is not allowed; name one interface.",
        InterfaceChoice.NotFound => "No interface has that name; run 'secrettrace interfaces' to list them.",
        _ => throw new ArgumentOutOfRangeException(nameof(choice)),
    };
}
