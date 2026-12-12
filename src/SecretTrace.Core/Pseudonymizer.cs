// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Net;
using System.Security.Cryptography;

namespace SecretTrace.Core;

/// <summary>
/// Turns an IP address into a local keyed pseudonym (ST-007, docs/PRIVACY.md): "p-" followed by the first
/// 8 bytes of HMAC-SHA256(key, address bytes) in lowercase hex. The address bytes are the 4 (IPv4) or
/// 16 (IPv6) network-order bytes. Without the key, a pseudonym cannot be checked against a guessed address.
/// The caller owns the key: this class never stores it anywhere but in memory, and clears it on dispose.
/// </summary>
public sealed class Pseudonymizer : IDisposable
{
    /// <summary>The shortest key accepted, in bytes (the HMAC-SHA256 output size).</summary>
    public const int MinimumKeyLength = 32;

    private readonly byte[] key;
    private bool disposed;

    public Pseudonymizer(ReadOnlySpan<byte> key)
    {
        if (key.Length < MinimumKeyLength)
        {
            throw new ArgumentException($"The pseudonym key must be at least {MinimumKeyLength} bytes.", nameof(key));
        }

        this.key = key.ToArray();
    }

    public string Pseudonym(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        ObjectDisposedException.ThrowIf(disposed, this);

        Span<byte> addressBytes = stackalloc byte[16];
        if (!address.TryWriteBytes(addressBytes, out int written))
        {
            throw new ArgumentException("The address could not be read.", nameof(address));
        }

        Span<byte> mac = stackalloc byte[32];
        HMACSHA256.HashData(key, addressBytes[..written], mac);
        return "p-" + Convert.ToHexStringLower(mac[..8]);
    }

    public void Dispose()
    {
        if (!disposed)
        {
            CryptographicOperations.ZeroMemory(key);
            disposed = true;
        }
    }
}
