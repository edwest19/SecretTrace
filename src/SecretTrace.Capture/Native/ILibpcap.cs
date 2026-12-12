// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
namespace SecretTrace.Capture.Native;

/// <summary>
/// The libpcap calls this adapter makes, one method per C function, with the same meaning and return codes
/// (https://www.tcpdump.org/manpages/). <see cref="NativeLibpcap"/> calls the real library; tests use a fake.
/// No other libpcap function is used: in particular, promiscuous mode is only ever set off, and there is no
/// call that injects packets or writes a capture file. <see cref="BreakLoop"/> is the only call made from another
/// thread; pcap_breakloop(3PCAP) documents it as thread-safe.
/// </summary>
internal interface ILibpcap
{
    int FindAllDevices(out IntPtr list, byte[] errorBuffer);
    void FreeAllDevices(IntPtr list);
    IntPtr Create(string source, byte[] errorBuffer);
    int SetSnapLength(IntPtr handle, int snapLength);
    int SetPromiscuous(IntPtr handle, int on);
    int SetTimeout(IntPtr handle, int milliseconds);
    int Activate(IntPtr handle);
    int DataLink(IntPtr handle);
    int NextEx(IntPtr handle, out IntPtr header, out IntPtr data);
    int Stats(IntPtr handle, out PcapStatistics statistics);
    void BreakLoop(IntPtr handle);
    void Close(IntPtr handle);
}
