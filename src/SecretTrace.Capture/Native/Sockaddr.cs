// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Buffers.Binary;
using System.Net;
using System.Runtime.InteropServices;

namespace SecretTrace.Capture.Native;

/// <summary>
/// Reads an IPv4 or IPv6 address from a Linux struct sockaddr (linux/socket.h, netinet/in.h): sa_family is a
/// 2-byte host-order value at offset 0; sockaddr_in (AF_INET = 2) holds the address at offset 4, sockaddr_in6
/// (AF_INET6 = 10) at offset 8. Every other family, including AF_PACKET (which holds a MAC address), is ignored
/// without reading past the family field.
/// </summary>
internal static class Sockaddr
{
    public const ushort AfInet = 2;
    public const ushort AfInet6 = 10;

    public static IPAddress? Read(IntPtr sockaddr)
    {
        if (sockaddr == IntPtr.Zero)
        {
            return null;
        }

        var family = new byte[2];
        Marshal.Copy(sockaddr, family, 0, 2);
        int needed = BinaryPrimitives.ReadUInt16LittleEndian(family) switch
        {
            AfInet => 8,
            AfInet6 => 24,
            _ => 0,
        };
        if (needed == 0)
        {
            return null;
        }

        var bytes = new byte[needed];
        Marshal.Copy(sockaddr, bytes, 0, needed);
        return Parse(bytes);
    }

    /// <summary>Parses the leading bytes of a sockaddr; null for any family other than IPv4 or IPv6, or too few bytes.</summary>
    public static IPAddress? Parse(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 2)
        {
            return null;
        }

        return BinaryPrimitives.ReadUInt16LittleEndian(bytes) switch
        {
            AfInet when bytes.Length >= 8 => new IPAddress(bytes.Slice(4, 4)),
            AfInet6 when bytes.Length >= 24 => new IPAddress(bytes.Slice(8, 16)),
            _ => null,
        };
    }
}
