// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Runtime.InteropServices;
using SecretTrace.Capture;

namespace SecretTrace.Cli;

/// <summary>
/// secrettrace interfaces
/// secrettrace keygen --key FILE
/// secrettrace capture --interface NAME --key FILE --out DIR [--duration SECONDS] [--count PACKETS] [--snaplen BYTES]
/// </summary>
internal static class Program
{
    internal const string Usage =
        "Usage:\n"
        + "  secrettrace interfaces\n"
        + "  secrettrace keygen --key FILE\n"
        + "  secrettrace capture --interface NAME --key FILE --out DIR [--duration SECONDS] [--count PACKETS] [--snaplen BYTES]\n"
        + "Capture is passive: promiscuous mode is always off. Defaults: 60 s, 1000 packets, 128 bytes.\n";

    private static int Main(string[] args)
    {
        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cancellation.Cancel();
        };
        using PosixSignalRegistration term = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
        {
            context.Cancel = true;
            cancellation.Cancel();
        });

        return Run(args, Console.Out, new LibpcapAdapter(), () => new CaptureCommand(), cancellation.Token);
    }

    internal static int Run(string[] args, TextWriter console, LibpcapAdapter adapter, Func<CaptureCommand> captureCommand, CancellationToken cancellation)
    {
        if (args.Length == 0)
        {
            console.Write(Usage);
            return 2;
        }

        if (!TryReadOptions(args.AsSpan(1), out Dictionary<string, string> options))
        {
            console.Write(Usage);
            return 2;
        }

        switch (args[0])
        {
            case "interfaces" when options.Count == 0:
                return ListInterfaces(console, adapter);
            case "keygen" when Only(options, "--key") && options.TryGetValue("--key", out string? keyPath):
                string? keyError = OwnerFiles.CreateKey(keyPath);
                console.WriteLine(keyError ?? "Created a new 32-byte pseudonym key, readable only by you. Keep it outside the repository.");
                return keyError is null ? 0 : 1;
            case "capture" when Only(options, "--interface", "--key", "--out", "--duration", "--count", "--snaplen")
                && options.TryGetValue("--key", out string? key) && options.TryGetValue("--out", out string? output):
                if (!TryReadLimits(options, out CaptureLimits? limits))
                {
                    console.WriteLine("--duration, --count and --snaplen take whole numbers.");
                    return 2;
                }

                options.TryGetValue("--interface", out string? name);
                return captureCommand().Execute(new CaptureRequest(name, key, output, limits), console, cancellation);
            default:
                console.Write(Usage);
                return 2;
        }
    }

    private static int ListInterfaces(TextWriter console, LibpcapAdapter adapter)
    {
        IReadOnlyList<CaptureInterface>? interfaces = adapter.ListInterfaces();
        if (interfaces is null)
        {
            console.WriteLine("libpcap could not list the interfaces (" + CaptureErrors.ListFailed + ").");
            return 1;
        }

        foreach (CaptureInterface item in interfaces)
        {
            string state = (item.IsUp ? "up" : "down") + (item.IsRunning ? ",running" : "") + (item.IsLoopback ? ",loopback" : "");
            string note = item.Name == InterfaceSelection.AnyPseudoInterface ? "  (not allowed)" : "";
            console.WriteLine($"{item.Name}  {state}{note}");
        }

        return 0;
    }

    private static bool TryReadOptions(ReadOnlySpan<string> args, out Dictionary<string, string> options)
    {
        options = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < args.Length; i += 2)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 >= args.Length || !options.TryAdd(args[i], args[i + 1]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool Only(Dictionary<string, string> options, params string[] allowed) => options.Keys.All(allowed.Contains);

    private static bool TryReadLimits(Dictionary<string, string> options, out CaptureLimits limits)
    {
        limits = new CaptureLimits();
        if (!TryReadInt(options, "--duration", CaptureLimits.DefaultDurationSeconds, out int duration)
            || !TryReadInt(options, "--count", CaptureLimits.DefaultPacketCount, out int count)
            || !TryReadInt(options, "--snaplen", CaptureLimits.DefaultSnapLength, out int snap))
        {
            return false;
        }

        limits = new CaptureLimits { DurationSeconds = duration, PacketCount = count, SnapLength = snap };
        return true;
    }

    private static bool TryReadInt(Dictionary<string, string> options, string name, int fallback, out int value)
    {
        if (!options.TryGetValue(name, out string? text))
        {
            value = fallback;
            return true;
        }

        return int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out value);
    }
}
