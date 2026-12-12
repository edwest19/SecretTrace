// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Security.Cryptography;

namespace SecretTrace.Capture;

/// <summary>
/// The pseudonym key file and the trace directory (ST-007, ST-013): both owner-only. Errors are fixed messages.
/// </summary>
public static class OwnerFiles
{
    public const int KeyLength = 32;
    private const int MaxKeyFileLength = 4096;

    private const UnixFileMode OwnerReadWrite = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode OwnerDirectory = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    private const UnixFileMode GroupOrOther =
        UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
        | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;

    /// <summary>Creates a new key of 32 random bytes, readable only by its owner. Never replaces an existing file.</summary>
    public static string? CreateKey(string path)
    {
        if (File.Exists(path) || Directory.Exists(path))
        {
            return "A file already exists there; the key is never replaced automatically.";
        }

        string? parent = Path.GetDirectoryName(Path.GetFullPath(path));
        if (parent is not null && !Directory.Exists(parent))
        {
            Directory.CreateDirectory(parent, OwnerDirectory);
        }

        byte[] key = RandomNumberGenerator.GetBytes(KeyLength);
        try
        {
            using var stream = new FileStream(path, new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                UnixCreateMode = OwnerReadWrite,
            });
            stream.Write(key);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        return null;
    }

    /// <summary>Reads the key. Refuses a missing, short or oversized key, and one that anyone but its owner can use.</summary>
    public static byte[]? LoadKey(string path, out string? error)
    {
        if (!File.Exists(path))
        {
            error = "The key file was not found; create one with 'secrettrace keygen --key <file>'.";
            return null;
        }

        if ((File.GetUnixFileMode(path) & GroupOrOther) != 0)
        {
            error = "The key file must be readable only by its owner (chmod 600).";
            return null;
        }

        byte[] key;
        try
        {
            if (new FileInfo(path).Length > MaxKeyFileLength)
            {
                error = "The key file is too large to be a key.";
                return null;
            }

            key = File.ReadAllBytes(path);
        }
        catch (UnauthorizedAccessException)
        {
            error = "The key file could not be read by this account.";
            return null;
        }

        if (key.Length < KeyLength)
        {
            CryptographicOperations.ZeroMemory(key);
            error = $"The key must be at least {KeyLength} bytes.";
            return null;
        }

        error = null;
        return key;
    }

    /// <summary>Creates the trace directory owner-only if it is missing; refuses one that others can use.</summary>
    public static string? PrepareTraceDirectory(string path)
    {
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path, OwnerDirectory);
        }

        return (File.GetUnixFileMode(path) & GroupOrOther) != 0
            ? "The output directory must be usable only by its owner (chmod 700)."
            : null;
    }

    /// <summary>Creates a new owner-only file; never overwrites.</summary>
    public static FileStream CreateOwnerOnlyFile(string path) => new(path, new FileStreamOptions
    {
        Mode = FileMode.CreateNew,
        Access = FileAccess.Write,
        UnixCreateMode = OwnerReadWrite,
    });
}
