// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Runtime.InteropServices;

namespace SecretTrace.Capture.Native;

/// <summary>
/// Calls Ubuntu's libpcap (package libpcap0.8t64, file libpcap.so.0.8). The library is loaded on first use, so
/// commands that never capture do not need it.
/// </summary>
internal sealed partial class NativeLibpcap : ILibpcap
{
    private const string Library = "libpcap.so.0.8";

    public int FindAllDevices(out IntPtr list, byte[] errorBuffer) => pcap_findalldevs(out list, errorBuffer);
    public void FreeAllDevices(IntPtr list) => pcap_freealldevs(list);
    public IntPtr Create(string source, byte[] errorBuffer) => pcap_create(source, errorBuffer);
    public int SetSnapLength(IntPtr handle, int snapLength) => pcap_set_snaplen(handle, snapLength);
    public int SetPromiscuous(IntPtr handle, int on) => pcap_set_promisc(handle, on);
    public int SetTimeout(IntPtr handle, int milliseconds) => pcap_set_timeout(handle, milliseconds);
    public int Activate(IntPtr handle) => pcap_activate(handle);
    public int DataLink(IntPtr handle) => pcap_datalink(handle);
    public int NextEx(IntPtr handle, out IntPtr header, out IntPtr data) => pcap_next_ex(handle, out header, out data);
    public int Stats(IntPtr handle, out PcapStatistics statistics) => pcap_stats(handle, out statistics);
    public void Close(IntPtr handle) => pcap_close(handle);
    public void BreakLoop(IntPtr handle) => pcap_breakloop(handle);

    [LibraryImport(Library)]
    private static partial int pcap_findalldevs(out IntPtr alldevsp, [Out] byte[] errbuf);

    [LibraryImport(Library)]
    private static partial void pcap_freealldevs(IntPtr alldevs);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    private static partial IntPtr pcap_create(string source, [Out] byte[] errbuf);

    [LibraryImport(Library)]
    private static partial int pcap_set_snaplen(IntPtr p, int snaplen);

    [LibraryImport(Library)]
    private static partial int pcap_set_promisc(IntPtr p, int promisc);

    [LibraryImport(Library)]
    private static partial int pcap_set_timeout(IntPtr p, int toMs);

    [LibraryImport(Library)]
    private static partial int pcap_activate(IntPtr p);

    [LibraryImport(Library)]
    private static partial int pcap_datalink(IntPtr p);

    [LibraryImport(Library)]
    private static partial int pcap_next_ex(IntPtr p, out IntPtr pktHeader, out IntPtr pktData);

    [LibraryImport(Library)]
    private static partial int pcap_stats(IntPtr p, out PcapStatistics ps);

    [LibraryImport(Library)]
    private static partial void pcap_close(IntPtr p);

    [LibraryImport(Library)]
    private static partial void pcap_breakloop(IntPtr p);
}
