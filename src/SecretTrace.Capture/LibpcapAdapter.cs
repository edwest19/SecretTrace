// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; CurrentAddresses added 2026-12-19. AI-generated.
using System.Net;
using System.Runtime.InteropServices;
using SecretTrace.Capture.Native;

namespace SecretTrace.Capture;

/// <summary>
/// The capture adapter: lists interfaces and opens one for passive capture through libpcap (ST-002, ST-003).
/// Every handle is opened with promiscuous mode explicitly off; no other mode is offered.
/// </summary>
public sealed class LibpcapAdapter
{
    /// <summary>How long one read waits for packets before returning, so limits and cancellation are checked often.</summary>
    internal const int ReadTimeoutMilliseconds = 250;

    private readonly ILibpcap pcap;

    public LibpcapAdapter()
        : this(new NativeLibpcap())
    {
    }

    internal LibpcapAdapter(ILibpcap pcap)
    {
        this.pcap = pcap;
    }

    /// <summary>Lists the interfaces libpcap can see, in libpcap's order. Null if libpcap could not list them.</summary>
    public IReadOnlyList<CaptureInterface>? ListInterfaces()
    {
        var errors = new byte[Pcap.ErrorBufferSize];
        if (pcap.FindAllDevices(out IntPtr list, errors) != 0)
        {
            return null;
        }

        try
        {
            var result = new List<CaptureInterface>();
            for (IntPtr node = list; node != IntPtr.Zero;)
            {
                var item = Marshal.PtrToStructure<PcapInterface>(node);
                string? name = Marshal.PtrToStringUTF8(item.Name);
                if (!string.IsNullOrEmpty(name))
                {
                    result.Add(new CaptureInterface(
                        name,
                        IsUp: (item.Flags & Pcap.InterfaceUp) != 0,
                        IsRunning: (item.Flags & Pcap.InterfaceRunning) != 0,
                        IsLoopback: (item.Flags & Pcap.InterfaceLoopback) != 0)
                    {
                        LocalAddresses = ReadAddresses(item.Addresses),
                    });
                }

                node = item.Next;
            }

            return result;
        }
        finally
        {
            if (list != IntPtr.Zero)
            {
                pcap.FreeAllDevices(list);
            }
        }
    }

    /// <summary>
    /// The addresses the named interface has now; none if libpcap cannot list the interfaces or no longer lists this one.
    /// </summary>
    internal IReadOnlyList<IPAddress> CurrentAddresses(string interfaceName) =>
        ListInterfaces()?.FirstOrDefault(i => i.Name == interfaceName)?.LocalAddresses ?? [];

    /// <summary>
    /// Opens <paramref name="interfaceName"/> for passive capture. On failure returns null and a fixed error code;
    /// any warnings from activation are returned as codes too.
    /// </summary>
    public CaptureHandle? Open(string interfaceName, int snapLength, out string? error, out IReadOnlyList<string> warnings)
    {
        ArgumentException.ThrowIfNullOrEmpty(interfaceName);
        if (string.Equals(interfaceName, InterfaceSelection.AnyPseudoInterface, StringComparison.Ordinal))
        {
            throw new ArgumentException("The 'any' pseudo-interface is not allowed.", nameof(interfaceName));
        }

        warnings = [];
        var errors = new byte[Pcap.ErrorBufferSize];
        IntPtr handle = pcap.Create(interfaceName, errors);
        if (handle == IntPtr.Zero)
        {
            error = CaptureErrors.CreateFailed;
            return null;
        }

        bool keep = false;
        try
        {
            if (pcap.SetSnapLength(handle, snapLength) != 0
                || pcap.SetPromiscuous(handle, 0) != 0
                || pcap.SetTimeout(handle, ReadTimeoutMilliseconds) != 0)
            {
                error = CaptureErrors.SetupFailed;
                return null;
            }

            int status = pcap.Activate(handle);
            if (status < 0)
            {
                error = CaptureErrors.FromActivate(status);
                return null;
            }

            if (status > 0)
            {
                warnings = [CaptureErrors.ActivateWarning];
            }

            error = null;
            keep = true;
            return new CaptureHandle(pcap, handle, pcap.DataLink(handle), snapLength);
        }
        finally
        {
            if (!keep)
            {
                pcap.Close(handle);
            }
        }
    }

    private static List<IPAddress> ReadAddresses(IntPtr node)
    {
        var addresses = new List<IPAddress>();
        while (node != IntPtr.Zero)
        {
            var item = Marshal.PtrToStructure<PcapAddress>(node);
            if (Sockaddr.Read(item.Address) is { } address)
            {
                addresses.Add(address);
            }

            node = item.Next;
        }

        return addresses;
    }
}
