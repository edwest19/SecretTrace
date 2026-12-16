// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; symbols command added 2026-12-13 (M4); train and score added 2026-12-13 (M5); train --iterations added 2026-12-15. AI-generated.
using System.Runtime.InteropServices;
using SecretTrace.Capture;
using SecretTrace.Model.Training;

namespace SecretTrace.Cli;

/// <summary>
/// secrettrace interfaces
/// secrettrace keygen --key FILE
/// secrettrace prune --out DIR
/// secrettrace symbols --out DIR --capture ID
/// secrettrace train --out DIR --model FILE [--until ID] [--iterations N]
/// secrettrace score --out DIR --model FILE --capture ID
/// secrettrace capture --interface NAME --key FILE --out DIR [--duration SECONDS] [--count PACKETS] [--snaplen BYTES] [--max-output BYTES]
/// </summary>
internal static class Program
{
    internal const string Usage =
        "Usage:\n"
        + "  secrettrace interfaces\n"
        + "  secrettrace keygen --key FILE\n"
        + "  secrettrace prune --out DIR\n"
        + "  secrettrace symbols --out DIR --capture ID\n"
        + "  secrettrace train --out DIR --model FILE [--until ID] [--iterations N]\n"
        + "  secrettrace score --out DIR --model FILE --capture ID\n"
        + "  secrettrace capture --interface NAME --key FILE --out DIR [--duration SECONDS] [--count PACKETS] [--snaplen BYTES] [--max-output BYTES]\n"
        + "Capture is passive: promiscuous mode is always off. Defaults: 60 s, 1000 packets, 128 bytes, 10,000,000 bytes of output.\n";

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

        return Run(args, Console.Out, new LibpcapAdapter(), () => new CaptureCommand(), cancellation.Token,
            isRoot: () => new Privileges().Check() != PrivilegeState.NotRoot);
    }

    internal static int Run(string[] args, TextWriter console, LibpcapAdapter adapter, Func<CaptureCommand> captureCommand, CancellationToken cancellation, Func<bool>? isRoot = null)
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

        // keygen, prune, symbols, train and score only touch the owner's own files, so they never run as root (README
        // "Privileges"): a key, a deletion, a symbol or model file made as root would leave root-owned files or act with
        // more rights than needed.
        if (args[0] is "keygen" or "prune" or "symbols" or "train" or "score" && (isRoot?.Invoke() ?? false))
        {
            console.WriteLine("Run keygen, prune, symbols, train and score without sudo, as your own account.");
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
            case "prune" when Only(options, "--out") && options.TryGetValue("--out", out string? traceDirectory):
                PruneResult pruned = Retention.Prune(traceDirectory, DateTimeOffset.UtcNow);
                console.WriteLine(pruned.Error ?? $"Deleted {pruned.Deleted} capture files older than 7 days; kept {pruned.Kept}.");
                return pruned.Error is null ? 0 : 1;
            case "symbols" when Only(options, "--out", "--capture")
                && options.TryGetValue("--out", out string? symbolsDirectory) && options.TryGetValue("--capture", out string? captureId):
                return SymbolsCommand.Run(symbolsDirectory, captureId, console);
            case "train" when Only(options, "--out", "--model", "--until", "--iterations")
                && options.TryGetValue("--out", out string? trainDirectory) && options.TryGetValue("--model", out string? trainModel):
                options.TryGetValue("--until", out string? until);
                if (!TryReadInt(options, "--iterations", BaselineModel.MaxIterations, out int iterations)
                    || iterations < 1 || iterations > BaselineModel.MaxIterationsCap)
                {
                    // The value is never echoed: it is whatever was typed.
                    console.WriteLine($"--iterations takes a whole number from 1 to {BaselineModel.MaxIterationsCap}. No model was written.");
                    return 2;
                }

                return ModelCommands.Train(trainDirectory, trainModel, until, iterations, console);
            case "score" when Only(options, "--out", "--model", "--capture")
                && options.TryGetValue("--out", out string? scoreDirectory) && options.TryGetValue("--model", out string? scoreModel)
                && options.TryGetValue("--capture", out string? scoreCapture):
                return ModelCommands.Score(scoreDirectory, scoreModel, scoreCapture, console);
            case "capture" when Only(options, "--interface", "--key", "--out", "--duration", "--count", "--snaplen", "--max-output")
                && options.TryGetValue("--key", out string? key) && options.TryGetValue("--out", out string? output):
                if (!TryReadLimits(options, out CaptureLimits? limits))
                {
                    console.WriteLine("--duration, --count, --snaplen and --max-output take whole numbers.");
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
            || !TryReadInt(options, "--snaplen", CaptureLimits.DefaultSnapLength, out int snap)
            || !TryReadLong(options, "--max-output", CaptureLimits.DefaultMaxOutputBytes, out long maxOutput))
        {
            return false;
        }

        limits = new CaptureLimits { DurationSeconds = duration, PacketCount = count, SnapLength = snap, MaxOutputBytes = maxOutput };
        return true;
    }

    private static bool TryReadLong(Dictionary<string, string> options, string name, long fallback, out long value)
    {
        if (!options.TryGetValue(name, out string? text))
        {
            value = fallback;
            return true;
        }

        return long.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out value);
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
