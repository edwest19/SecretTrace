// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using SecretTrace.Capture.Native;

namespace SecretTrace.Capture;

/// <summary>
/// Fixed error codes for the session record and the console. libpcap's own error text is never shown or written,
/// because it can name addresses or devices (ST-007); the code says what failed.
/// </summary>
public static class CaptureErrors
{
    public const string ListFailed = "interface-list-failed";
    public const string CreateFailed = "create-failed";
    public const string SetupFailed = "setup-failed";
    public const string PermissionDenied = "permission-denied";
    public const string NoSuchDevice = "no-such-device";
    public const string InterfaceNotUp = "interface-not-up";
    public const string ActivateFailed = "activate-failed";
    public const string ReadFailed = "read-failed";
    public const string ActivateWarning = "activate-warning";
    public const string FileFailed = "file-failed";

    internal static string FromActivate(int status) => status switch
    {
        Pcap.ErrorPermissionDenied => PermissionDenied,
        Pcap.ErrorNoSuchDevice => NoSuchDevice,
        Pcap.ErrorInterfaceNotUp => InterfaceNotUp,
        _ => ActivateFailed,
    };
}
