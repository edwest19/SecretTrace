// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Runtime.InteropServices;

namespace SecretTrace.Capture.Native;

// Managed copies of the libpcap 1.10.4 structures this adapter reads, as declared in pcap/pcap.h
// (https://github.com/the-tcpdump-group/libpcap/blob/libpcap-1.10.4/pcap/pcap.h), for 64-bit Linux (LP64):
// pointers and C "long" are 8 bytes, "u_int" and "bpf_u_int32" are 4.

/// <summary>struct pcap_pkthdr { struct timeval ts; bpf_u_int32 caplen; bpf_u_int32 len; }</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct PcapPacketHeader
{
    public long Seconds;        // ts.tv_sec
    public long Microseconds;   // ts.tv_usec
    public uint CapturedLength; // caplen
    public uint WireLength;     // len
}

/// <summary>struct pcap_stat { u_int ps_recv; u_int ps_drop; u_int ps_ifdrop; } (Linux has no extra fields).</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct PcapStatistics
{
    public uint Received;
    public uint Dropped;
    public uint InterfaceDropped;
}

/// <summary>struct pcap_if { pcap_if *next; char *name; char *description; pcap_addr *addresses; bpf_u_int32 flags; }</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct PcapInterface
{
    public IntPtr Next;
    public IntPtr Name;
    public IntPtr Description;
    public IntPtr Addresses;
    public uint Flags;
}

/// <summary>struct pcap_addr { pcap_addr *next; sockaddr *addr; sockaddr *netmask; sockaddr *broadaddr; sockaddr *dstaddr; }</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct PcapAddress
{
    public IntPtr Next;
    public IntPtr Address;
    public IntPtr Netmask;
    public IntPtr BroadcastAddress;
    public IntPtr DestinationAddress;
}

/// <summary>Return codes and flags from pcap/pcap.h (libpcap 1.10.4).</summary>
internal static class Pcap
{
    public const int ErrorBufferSize = 256;           // PCAP_ERRBUF_SIZE

    public const int Error = -1;                      // PCAP_ERROR
    public const int ErrorBreak = -2;                 // PCAP_ERROR_BREAK
    public const int ErrorNoSuchDevice = -5;          // PCAP_ERROR_NO_SUCH_DEVICE
    public const int ErrorPermissionDenied = -8;      // PCAP_ERROR_PERM_DENIED
    public const int ErrorInterfaceNotUp = -9;        // PCAP_ERROR_IFACE_NOT_UP

    public const uint InterfaceLoopback = 0x1;        // PCAP_IF_LOOPBACK
    public const uint InterfaceUp = 0x2;              // PCAP_IF_UP
    public const uint InterfaceRunning = 0x4;         // PCAP_IF_RUNNING
}
