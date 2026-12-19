// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using SecretTrace.Capture;
using SecretTrace.Capture.Native;

namespace SecretTrace.Tests;

/// <summary>
/// A stand-in for libpcap, for tests only. It builds the same C structures libpcap returns (pcap_if, pcap_addr,
/// sockaddr, pcap_pkthdr) in unmanaged memory, so the adapter's struct reading is tested too, and records every
/// call. Nothing here touches a real interface.
/// </summary>
internal sealed class FakeLibpcap : ILibpcap, IDisposable
{
    /// <summary>libpcap error text that must never be shown or written; it carries the secret marker and an address.</summary>
    public static readonly string ErrorText = SyntheticFrames.SecretMarker + " 192.0.2.10 eth0: socket: Operation not permitted";

    private static readonly IntPtr Handle = new(0x5eed);
    private readonly List<IntPtr> allocations = [];

    public List<(string Name, uint Flags, IPAddress[] Addresses)> Interfaces { get; } = [];
    public List<string> Calls { get; } = [];
    public Queue<FakeRead> Reads { get; } = new();

    /// <summary>Runs on every read that finds no queued packet (a libpcap timeout), e.g. to advance a clock.</summary>
    public Action? OnTimeout { get; set; }

    /// <summary>Runs before every read, with the number of reads so far, e.g. to change the interface's addresses.</summary>
    public Action<int>? BeforeRead { get; set; }

    private int readCount;

    /// <summary>
    /// When set, a read that finds no queued packet blocks the way Linux libpcap does on a quiet interface: it does not
    /// time out, but waits until pcap_breakloop is called. Waiting is simulated by running this action (e.g. moving a
    /// clock one second) until a break arrives, at most <see cref="MaxBlockedSteps"/> times; after that the read
    /// returns as a timeout, so code that never breaks still ends, late.
    /// </summary>
    public Action? BlockWhenIdle { get; set; }

    public int MaxBlockedSteps { get; set; } = 600;

    private int repeatRemaining;
    private IntPtr repeatHeader;
    private IntPtr repeatData;

    /// <summary>Returns the same frame <paramref name="count"/> times from one allocation, for long runs (soak tests).</summary>
    public void RepeatFrame(byte[] frame, int count)
    {
        repeatHeader = Struct(new PcapPacketHeader { Seconds = 1_765_000_000, CapturedLength = (uint)frame.Length, WireLength = (uint)frame.Length });
        repeatData = Bytes(frame);
        repeatRemaining = count;
    }
    public int BreakCount { get; private set; }
    private bool breakRequested;

    public int FindAllDevicesResult { get; set; }
    public bool CreateFails { get; set; }
    public int ActivateResult { get; set; }
    public int DataLinkValue { get; set; } = Core.LinkTypes.Ethernet;
    public int StatsResult { get; set; }
    public PcapStatistics StatsValue { get; set; } = new() { Received = 7, Dropped = 1, InterfaceDropped = 0 };

    public int? PromiscuousSetTo { get; private set; }
    public int? SnapLengthSetTo { get; private set; }
    public int? TimeoutSetTo { get; private set; }
    public int CloseCount { get; private set; }
    public int FreeCount { get; private set; }

    public static FakeLibpcap WithEth0()
    {
        var fake = new FakeLibpcap();
        fake.Interfaces.Add(("eth0", Pcap.InterfaceUp | Pcap.InterfaceRunning, [SyntheticFrames.LocalV4, SyntheticFrames.LocalV6]));
        fake.Interfaces.Add(("any", Pcap.InterfaceUp | Pcap.InterfaceRunning, []));
        fake.Interfaces.Add(("lo", Pcap.InterfaceUp | Pcap.InterfaceRunning | Pcap.InterfaceLoopback, [IPAddress.Loopback]));
        return fake;
    }

    public void QueueFrame(byte[] frame, long seconds = 1_765_000_000, long microseconds = 123_456, uint? wireLength = null, int snapLength = CaptureLimits.DefaultSnapLength)
    {
        byte[] captured = frame.Length > snapLength ? frame[..snapLength] : frame;
        Reads.Enqueue(new FakeRead(1, captured, seconds, microseconds, (uint)captured.Length, wireLength ?? (uint)frame.Length));
    }

    public int FindAllDevices(out IntPtr list, byte[] errorBuffer)
    {
        Calls.Add("findalldevs");
        list = IntPtr.Zero;
        if (FindAllDevicesResult != 0)
        {
            WriteError(errorBuffer);
            return FindAllDevicesResult;
        }

        for (int i = Interfaces.Count - 1; i >= 0; i--)
        {
            var (name, flags, addresses) = Interfaces[i];
            IntPtr addressList = IntPtr.Zero;
            for (int a = addresses.Length - 1; a >= 0; a--)
            {
                addressList = Struct(new PcapAddress { Next = addressList, Address = SockaddrFor(addresses[a]) });
            }

            // Every Linux interface also lists an AF_PACKET entry holding its MAC; the adapter must skip it.
            addressList = Struct(new PcapAddress { Next = addressList, Address = Bytes(PacketSockaddr()) });
            list = Struct(new PcapInterface { Next = list, Name = Bytes([.. Encoding.UTF8.GetBytes(name), 0]), Addresses = addressList, Flags = flags });
        }

        return 0;
    }

    public void FreeAllDevices(IntPtr list)
    {
        Calls.Add("freealldevs");
        FreeCount++;
    }

    public IntPtr Create(string source, byte[] errorBuffer)
    {
        Calls.Add("create:" + source);
        if (CreateFails)
        {
            WriteError(errorBuffer);
            return IntPtr.Zero;
        }

        return Handle;
    }

    public int SetSnapLength(IntPtr handle, int snapLength)
    {
        Calls.Add("set_snaplen");
        SnapLengthSetTo = snapLength;
        return 0;
    }

    public int SetPromiscuous(IntPtr handle, int on)
    {
        Calls.Add("set_promisc");
        PromiscuousSetTo = on;
        return 0;
    }

    public int SetTimeout(IntPtr handle, int milliseconds)
    {
        Calls.Add("set_timeout");
        TimeoutSetTo = milliseconds;
        return 0;
    }

    public int Activate(IntPtr handle)
    {
        Calls.Add("activate");
        return ActivateResult;
    }

    public int DataLink(IntPtr handle) => DataLinkValue;

    public int NextEx(IntPtr handle, out IntPtr header, out IntPtr data)
    {
        if (repeatRemaining > 0 && !breakRequested)
        {
            // Not recorded in Calls, so a long run does not grow the fake itself.
            repeatRemaining--;
            header = repeatHeader;
            data = repeatData;
            return 1;
        }

        BeforeRead?.Invoke(readCount++);
        Calls.Add("next_ex");
        header = IntPtr.Zero;
        data = IntPtr.Zero;
        if (breakRequested)
        {
            breakRequested = false;
            return Pcap.ErrorBreak;
        }

        if (!Reads.TryDequeue(out FakeRead? read))
        {
            if (BlockWhenIdle is { } wait)
            {
                for (int step = 0; step < MaxBlockedSteps; step++)
                {
                    wait();
                    if (breakRequested)
                    {
                        breakRequested = false;
                        return Pcap.ErrorBreak;
                    }
                }

                return 0;
            }

            OnTimeout?.Invoke();
            return 0;
        }

        if (read.Status == 1)
        {
            header = Struct(new PcapPacketHeader
            {
                Seconds = read.Seconds,
                Microseconds = read.Microseconds,
                CapturedLength = read.CapturedLength,
                WireLength = read.WireLength,
            });
            data = Bytes(read.Data.Length == 0 ? [0] : read.Data);
        }

        return read.Status;
    }

    public int Stats(IntPtr handle, out PcapStatistics statistics)
    {
        Calls.Add("stats");
        statistics = StatsResult == 0 ? StatsValue : default;
        return StatsResult;
    }

    public void BreakLoop(IntPtr handle)
    {
        BreakCount++;
        breakRequested = true;
    }

    public void Close(IntPtr handle)
    {
        Calls.Add("close");
        CloseCount++;
    }

    public void Dispose()
    {
        foreach (IntPtr pointer in allocations)
        {
            Marshal.FreeHGlobal(pointer);
        }

        allocations.Clear();
    }

    internal static byte[] SockaddrBytes(IPAddress address)
    {
        byte[] raw = address.GetAddressBytes();
        if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            return [2, 0, 0, 0, .. raw, 0, 0, 0, 0, 0, 0, 0, 0]; // sockaddr_in (AF_INET = 2, little-endian), 16 bytes
        }

        return [10, 0, 0, 0, 0, 0, 0, 0, .. raw, 0, 0, 0, 0]; // sockaddr_in6 (AF_INET6 = 10), 28 bytes
    }

    /// <summary>A Linux sockaddr_ll (AF_PACKET = 17) holding a synthetic MAC at offset 12.</summary>
    internal static byte[] PacketSockaddr() =>
        [17, 0, 0, 0, 2, 0, 0, 0, 1, 0, 0, 6, .. SyntheticFrames.SourceMac, 0, 0];

    private IntPtr SockaddrFor(IPAddress address) => Bytes(SockaddrBytes(address));

    private IntPtr Struct<T>(T value) where T : struct
    {
        IntPtr pointer = Marshal.AllocHGlobal(Marshal.SizeOf<T>());
        allocations.Add(pointer);
        Marshal.StructureToPtr(value, pointer, false);
        return pointer;
    }

    private IntPtr Bytes(byte[] value)
    {
        IntPtr pointer = Marshal.AllocHGlobal(value.Length);
        allocations.Add(pointer);
        Marshal.Copy(value, 0, pointer, value.Length);
        return pointer;
    }

    private static void WriteError(byte[] errorBuffer)
    {
        byte[] text = Encoding.ASCII.GetBytes(ErrorText);
        Array.Copy(text, errorBuffer, Math.Min(text.Length, errorBuffer.Length - 1));
    }
}

internal sealed record FakeRead(int Status, byte[] Data, long Seconds, long Microseconds, uint CapturedLength, uint WireLength)
{
    public static FakeRead Error() => new(Pcap.Error, [], 0, 0, 0, 0);
    public static FakeRead End() => new(Pcap.ErrorBreak, [], 0, 0, 0, 0);
}

/// <summary>A clock that moves only when a test moves it. Its timers fire, on the calling thread, when it passes them.</summary>
internal sealed class ManualClock : TimeProvider
{
    private readonly List<ManualTimer> timers = [];
    private DateTimeOffset now = new(2026, 12, 12, 19, 30, 0, TimeSpan.Zero);
    private long ticks;

    public override DateTimeOffset GetUtcNow() => now;
    public override long GetTimestamp() => ticks;
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public void Advance(TimeSpan by)
    {
        now += by;
        ticks += by.Ticks;
        foreach (ManualTimer due in timers.Where(t => t.DueTicks is { } d && d <= ticks).ToList())
        {
            due.Fire();
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(this, callback, state);
        timers.Add(timer);
        timer.Change(dueTime, period);
        return timer;
    }

    private sealed class ManualTimer(ManualClock clock, TimerCallback callback, object? state) : ITimer
    {
        public long? DueTicks { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            DueTicks = dueTime == Timeout.InfiniteTimeSpan ? null : clock.ticks + dueTime.Ticks;
            return true;
        }

        public void Fire()
        {
            DueTicks = null; // one-shot: periods are not needed here
            callback(state);
        }

        public void Dispose()
        {
            DueTicks = null;
            clock.timers.Remove(this);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

/// <summary>A stand-in for the C library's user and group calls. It starts as root reached through sudo.</summary>
internal sealed class FakeLibc : ILibc
{
    public uint Uid { get; private set; }
    public uint Euid { get; private set; }
    public List<string> Calls { get; } = [];
    public bool FailSetUid { get; set; }
    public bool RootCanBeRegained { get; set; }

    /// <summary>Runs before each setuid call, with the target uid.</summary>
    public Action<uint>? BeforeSetUid { get; set; }

    public FakeLibc(uint uid = 0) => Uid = Euid = uid;

    public uint GetUid() => Uid;
    public uint GetEuid() => Euid;

    public int SetGroups()
    {
        Calls.Add("setgroups");
        return 0;
    }

    public int SetGid(uint gid)
    {
        Calls.Add("setgid:" + gid);
        return 0;
    }

    public int SetUid(uint uid)
    {
        Calls.Add("setuid:" + uid);
        BeforeSetUid?.Invoke(uid);
        if (FailSetUid)
        {
            return -1;
        }

        if (uid == 0 && Euid != 0 && !RootCanBeRegained)
        {
            return -1; // EPERM: an unprivileged process cannot become root again
        }

        Uid = Euid = uid;
        return 0;
    }

    public static Func<string, string?> SudoEnvironment(string? uid = "1000", string? gid = "1000") =>
        name => name switch
        {
            "SUDO_UID" => uid,
            "SUDO_GID" => gid,
            _ => null,
        };
}
