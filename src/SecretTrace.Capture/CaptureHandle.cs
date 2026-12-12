// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using SecretTrace.Capture.Native;

namespace SecretTrace.Capture;

public enum ReadOutcome
{
    Frame,
    Timeout,
    Ended,
    Failed,
}

/// <summary>Counters from pcap_stats, exactly as libpcap reports them; see pcap_stats(3PCAP) for their meaning on Linux.</summary>
public sealed record LibpcapStatistics(uint Received, uint Dropped, uint InterfaceDropped);

/// <summary>
/// An open, activated libpcap handle. Each frame's bytes are copied into one reusable buffer of snap-length size,
/// which is cleared when the handle is disposed; nothing else keeps them.
/// </summary>
public sealed class CaptureHandle : IDisposable
{
    private readonly ILibpcap pcap;
    private readonly byte[] buffer;
    private IntPtr handle;

    internal CaptureHandle(ILibpcap pcap, IntPtr handle, int linkType, int snapLength)
    {
        this.pcap = pcap;
        this.handle = handle;
        LinkType = linkType;
        buffer = new byte[snapLength];
    }

    /// <summary>The libpcap link type (DLT) of every frame from this handle.</summary>
    public int LinkType { get; }

    /// <summary>
    /// Reads the next frame. On <see cref="ReadOutcome.Frame"/>, <paramref name="data"/> is valid only until the next
    /// call, <paramref name="timestampUtc"/> is libpcap's time stamp and <paramref name="wireLength"/> the length on the wire, or null if libpcap's value is inconsistent.
    /// </summary>
    public ReadOutcome Next(out ReadOnlyMemory<byte> data, out DateTimeOffset timestampUtc, out int? wireLength)
    {
        ObjectDisposedException.ThrowIf(handle == IntPtr.Zero, this);
        data = default;
        timestampUtc = default;
        wireLength = null;

        int status = pcap.NextEx(handle, out IntPtr headerPointer, out IntPtr dataPointer);
        switch (status)
        {
            case 1:
                break;
            case 0:
                return ReadOutcome.Timeout;
            case Pcap.ErrorBreak:
                return ReadOutcome.Ended;
            default:
                return ReadOutcome.Failed;
        }

        var header = Marshal.PtrToStructure<PcapPacketHeader>(headerPointer);
        if (header.CapturedLength > (uint)buffer.Length || header.Microseconds is < 0 or > 999_999)
        {
            return ReadOutcome.Failed;
        }

        int captured = (int)header.CapturedLength;
        Marshal.Copy(dataPointer, buffer, 0, captured);
        data = buffer.AsMemory(0, captured);
        timestampUtc = DateTimeOffset.UnixEpoch.AddSeconds(header.Seconds).AddTicks(header.Microseconds * 10);
        // A wire length shorter than the captured bytes cannot be right, so it is reported as unknown.
        wireLength = header.WireLength >= header.CapturedLength && header.WireLength <= int.MaxValue ? (int)header.WireLength : null;
        return ReadOutcome.Frame;
    }

    /// <summary>
    /// Wakes a <see cref="Next"/> call that is blocked waiting for packets, from any thread; that call (or the next one)
    /// then returns <see cref="ReadOutcome.Ended"/>. Needed because on Linux the read timeout does not start until a
    /// packet arrives, so a quiet interface can block a read indefinitely (pcap(3PCAP), pcap_breakloop(3PCAP)).
    /// Must not be called after <see cref="Dispose"/>.
    /// </summary>
    public void Break()
    {
        IntPtr current = handle;
        if (current != IntPtr.Zero)
        {
            pcap.BreakLoop(current);
        }
    }

    /// <summary>libpcap's counters, or null if pcap_stats failed (never invented zeros).</summary>
    public LibpcapStatistics? Statistics()
    {
        ObjectDisposedException.ThrowIf(handle == IntPtr.Zero, this);
        return pcap.Stats(handle, out PcapStatistics stats) == 0
            ? new LibpcapStatistics(stats.Received, stats.Dropped, stats.InterfaceDropped)
            : null;
    }

    public void Dispose()
    {
        if (handle != IntPtr.Zero)
        {
            pcap.Close(handle);
            handle = IntPtr.Zero;
            CryptographicOperations.ZeroMemory(buffer);
        }
    }
}
