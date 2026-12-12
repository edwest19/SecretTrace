// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Runtime.InteropServices;

namespace SecretTrace.Capture.Native;

/// <summary>The C library calls used to give up root after the capture device is open (see <see cref="Privileges"/>).</summary>
internal interface ILibc
{
    uint GetUid();
    uint GetEuid();
    int SetGroups(); // setgroups(0, NULL): drop every supplementary group
    int SetGid(uint gid);
    int SetUid(uint uid);
}

internal sealed partial class NativeLibc : ILibc
{
    private const string Library = "libc.so.6"; // glibc on Ubuntu 24.04

    public uint GetUid() => getuid();
    public uint GetEuid() => geteuid();
    public int SetGroups() => setgroups(0, IntPtr.Zero);
    public int SetGid(uint gid) => setgid(gid);
    public int SetUid(uint uid) => setuid(uid);

    [LibraryImport(Library)]
    private static partial uint getuid();

    [LibraryImport(Library)]
    private static partial uint geteuid();

    [LibraryImport(Library, SetLastError = true)]
    private static partial int setgroups(nuint size, IntPtr list);

    [LibraryImport(Library, SetLastError = true)]
    private static partial int setgid(uint gid);

    [LibraryImport(Library, SetLastError = true)]
    private static partial int setuid(uint uid);
}
