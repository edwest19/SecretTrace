// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; own addresses re-read during a capture, 2026-12-19. AI-generated.
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using SecretTrace.Core;

namespace SecretTrace.Capture;

/// <summary>What the owner asked for on the command line.</summary>
public sealed record CaptureRequest(string? InterfaceName, string KeyPath, string OutputDirectory, CaptureLimits Limits);

/// <summary>
/// One bounded, passive capture, start to finish: check limits and privileges, select the interface, open it,
/// give up root, load the key, delete captures older than 7 days (ST-013), then write observations (JSONL) and a
/// session record into the owner-only trace directory. Console messages are fixed text and counts; they never contain addresses or libpcap's error text.
/// Exit codes: 0 captured, 1 failed, 2 refused before anything was opened.
/// </summary>
public sealed class CaptureCommand
{
    private readonly LibpcapAdapter adapter;
    private readonly Privileges privileges;
    private readonly TimeProvider clock;

    public CaptureCommand()
        : this(new LibpcapAdapter(), new Privileges(), TimeProvider.System)
    {
    }

    internal CaptureCommand(LibpcapAdapter adapter, Privileges privileges, TimeProvider clock)
    {
        this.adapter = adapter;
        this.privileges = privileges;
        this.clock = clock;
    }

    public int Execute(CaptureRequest request, TextWriter console, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(console);

        if (request.Limits.Validate() is { } limitError)
        {
            console.WriteLine(limitError);
            return 2;
        }

        PrivilegeState state = privileges.Check();
        if (state == PrivilegeState.RootWithoutSudo)
        {
            console.WriteLine("Run the capture with sudo from your own account; running as root directly is not supported.");
            return 2;
        }

        IReadOnlyList<CaptureInterface>? interfaces = adapter.ListInterfaces();
        if (interfaces is null)
        {
            console.WriteLine("libpcap could not list the interfaces (" + CaptureErrors.ListFailed + ").");
            return 1;
        }

        InterfaceChoice choice = InterfaceSelection.Select(interfaces, request.InterfaceName, out CaptureInterface? selected);
        if (choice != InterfaceChoice.Selected || selected is null)
        {
            console.WriteLine(InterfaceSelection.Message(choice));
            return 2;
        }

        if (!ObservationRules.IsOpaqueId(selected.Name))
        {
            console.WriteLine("That interface name cannot be used as an interface id (letters, digits, '.', '_' or '-' only).");
            return 2;
        }

        DateTimeOffset started = clock.GetUtcNow();
        CaptureHandle? handle = adapter.Open(selected.Name, request.Limits.SnapLength, out string? openError, out IReadOnlyList<string> warnings);
        try
        {
            bool dropped = false;
            if (state == PrivilegeState.RootFromSudo)
            {
                dropped = privileges.DropToSudoAccount();
                if (!dropped)
                {
                    console.WriteLine("Could not give up root after opening the interface; nothing was captured or written.");
                    return 1;
                }
            }

            try
            {
                byte[]? key = OwnerFiles.LoadKey(request.KeyPath, out string? keyError);
                if (key is null)
                {
                    console.WriteLine(keyError);
                    return 1;
                }

                try
                {
                    if (OwnerFiles.PrepareTraceDirectory(request.OutputDirectory) is { } directoryError)
                    {
                        console.WriteLine(directoryError);
                        return 1;
                    }

                    PruneResult pruned = Retention.Prune(request.OutputDirectory, started);
                    if (pruned.Error is { } pruneError)
                    {
                        console.WriteLine(pruneError);
                        return 1;
                    }

                    string captureId = NewCaptureId(started);
                    string observationsPath = Path.Combine(request.OutputDirectory, captureId + ".jsonl");
                    string sessionPath = Path.Combine(request.OutputDirectory, captureId + ".session.json");

                    SessionRecord record;
                    if (handle is null)
                    {
                        record = new SessionRecord
                        {
                            CaptureId = captureId,
                            InterfaceName = selected.Name,
                            Limits = request.Limits,
                            StartedUtc = started,
                            EndedUtc = clock.GetUtcNow(),
                            StopReason = StopReasons.Error,
                            PrivilegesDropped = dropped,
                            Errors = [openError ?? CaptureErrors.ActivateFailed],
                            Warnings = warnings,
                            RetentionDeleted = pruned.Deleted,
                        };
                    }
                    else
                    {
                        record = Capture(handle, selected, key, captureId, observationsPath, started, request.Limits, dropped, warnings, cancellation)
                            with { RetentionDeleted = pruned.Deleted };
                    }

                    using (FileStream session = OwnerFiles.CreateOwnerOnlyFile(sessionPath))
                    {
                        session.Write(Encoding.UTF8.GetBytes(record.Serialize()));
                    }

                    console.WriteLine(Summary(record));
                    return record.StopReason == StopReasons.Error ? 1 : 0;
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(key);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Fixed text only: the exception message can name paths (ST-007 keeps output free of such detail).
                console.WriteLine("Could not read or write the key or trace files (" + CaptureErrors.FileFailed + "); the capture stopped.");
                return 1;
            }
        }
        finally
        {
            handle?.Dispose();
        }
    }

    private SessionRecord Capture(
        CaptureHandle handle,
        CaptureInterface selected,
        byte[] key,
        string captureId,
        string observationsPath,
        DateTimeOffset started,
        CaptureLimits limits,
        bool dropped,
        IReadOnlyList<string> warnings,
        CancellationToken cancellation)
    {
        using var pseudonymizer = new Pseudonymizer(key);
        var direction = new DirectionResolver(selected.LocalAddresses);
        var builder = new ObservationBuilder(captureId, selected.Name, pseudonymizer, direction);

        string stopReason;
        string? runError;
        long written;
        long bytes;
        using (FileStream file = OwnerFiles.CreateOwnerOnlyFile(observationsPath))
        using (var text = new StreamWriter(file, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
        {
            var writer = new JsonlObservationWriter(text);
            stopReason = CaptureRunner.Run(handle, builder, writer, limits, clock, () => direction.Add(adapter.CurrentAddresses(selected.Name)), cancellation, out runError, out bytes);
            written = writer.LinesWritten;
        }

        return new SessionRecord
        {
            CaptureId = captureId,
            InterfaceName = selected.Name,
            LinkType = handle.LinkType,
            LinkTypeSupported = LinkTypes.IsSupported(handle.LinkType),
            Limits = limits,
            StartedUtc = started,
            EndedUtc = clock.GetUtcNow(),
            StopReason = stopReason,
            PrivilegesDropped = dropped,
            ObservationsWritten = written,
            ObservationBytes = bytes,
            Parse = builder.Counters,
            Statistics = handle.Statistics(),
            Errors = runError is null ? [] : [runError],
            Warnings = warnings,
        };
    }

    private static string NewCaptureId(DateTimeOffset started) =>
        "c-" + started.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture)
        + "-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(4));

    private static string Summary(SessionRecord record)
    {
        string stats = record.Statistics is { } s
            ? $"libpcap received {s.Received}, dropped {s.Dropped}, interface dropped {s.InterfaceDropped}"
            : "libpcap statistics unavailable";
        string errors = record.Errors.Count == 0 ? "" : "; errors: " + string.Join(", ", record.Errors);
        return $"Capture {record.CaptureId}: stopped by {record.StopReason}; {record.ObservationsWritten} observations; {stats}{errors}. "
            + "Only traffic that reached this one interface is included (not the whole network).";
    }
}
