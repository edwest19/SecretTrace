// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; file errors caught 2026-12-13; symbol files are own names from M4, 2026-12-13; capture-time reader public for M5. AI-generated.
using System.Globalization;
using System.Text.RegularExpressions;

namespace SecretTrace.Capture;

/// <summary>What one prune did.</summary>
public sealed record PruneResult(int Deleted, int Kept, string? Error);

/// <summary>
/// ST-013 retention: captures are kept for 7 days, then deleted (owner decision 2026-12-12: a rolling 7-day baseline).
/// The deletion boundary is strict. Only regular files directly inside the trace directory whose names are exactly
/// SecretTrace's own (<c>c-yyyyMMddTHHmmssZ-xxxxxxxx.jsonl</c>, <c>.session.json</c> or, from M4, <c>.symbols.jsonl</c>) are candidates; their age comes
/// from the capture id in the name, not from file times. Subdirectories, symbolic links, any other name and anything
/// outside the directory are never touched, and a trace directory that is a link or that others can use is refused.
/// A file that cannot be read or deleted stops the prune with a fixed message that names no path (ST-008).
/// </summary>
public static partial class Retention
{
    public static readonly TimeSpan KeepFor = TimeSpan.FromDays(7);

    private const UnixFileMode GroupOrOther =
        UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
        | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;

    public static PruneResult Prune(string traceDirectory, DateTimeOffset now) =>
        Prune(traceDirectory, now, static file => file.Delete());

    /// <summary>As <see cref="Prune(string, DateTimeOffset)"/>, with the deletion given by the caller (tests).</summary>
    internal static PruneResult Prune(string traceDirectory, DateTimeOffset now, Action<FileInfo> delete)
    {
        var directory = new DirectoryInfo(traceDirectory);
        if (!directory.Exists)
        {
            return new PruneResult(0, 0, "The trace directory does not exist.");
        }

        if (directory.LinkTarget is not null)
        {
            return new PruneResult(0, 0, "The trace directory is a symbolic link; nothing was deleted.");
        }

        if ((directory.UnixFileMode & GroupOrOther) != 0)
        {
            return new PruneResult(0, 0, "The trace directory must be usable only by its owner (chmod 700); nothing was deleted.");
        }

        int deleted = 0;
        int kept = 0;
        try
        {
            foreach (FileSystemInfo entry in directory.EnumerateFileSystemInfos("*", new EnumerationOptions
            {
                RecurseSubdirectories = false,
                AttributesToSkip = 0,
                IgnoreInaccessible = true,
                MatchType = MatchType.Simple,
            }))
            {
                if (entry is not FileInfo file || file.LinkTarget is not null || !TryReadCaptureTime(file.Name, out DateTimeOffset captured))
                {
                    continue;
                }

                if (now - captured > KeepFor)
                {
                    delete(file);
                    deleted++;
                }
                else
                {
                    kept++;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The exception's own text can name a path, so it is never shown.
            return new PruneResult(deleted, kept, DeleteFailed(deleted));
        }

        return new PruneResult(deleted, kept, null);
    }

    private static string DeleteFailed(int deleted) =>
        $"A file in the trace directory could not be read or deleted (file-failed); {deleted} capture files were deleted before that.";

    /// <summary>True when the text is exactly a capture id SecretTrace gives (<c>c-yyyyMMddTHHmmssZ-xxxxxxxx</c>).</summary>
    public static bool IsCaptureId(string text) => !text.Contains('.') && TryReadCaptureTime(text + ".jsonl", out _);

    /// <summary>Reads the start time from a name SecretTrace gives its own files; false for any other name.</summary>
    public static bool TryReadCaptureTime(string name, out DateTimeOffset captured)
    {
        captured = default;
        Match match = OwnFileName().Match(name);
        return match.Success && DateTimeOffset.TryParseExact(
            match.Groups[1].Value, "yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out captured);
    }

    [GeneratedRegex(@"\Ac-(\d{8}T\d{6}Z)-[0-9a-f]{8}\.(?:jsonl|session\.json|symbols\.jsonl)\z", RegexOptions.CultureInvariant)]
    private static partial Regex OwnFileName();
}
