// Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
using System.Globalization;
using SecretTrace.Capture.Native;

namespace SecretTrace.Capture;

public enum PrivilegeState
{
    /// <summary>Not root: capture works only if the account already may capture; otherwise libpcap reports permission-denied.</summary>
    NotRoot,

    /// <summary>Root through sudo, with SUDO_UID and SUDO_GID naming the owner's own account.</summary>
    RootFromSudo,

    /// <summary>Root with no sudo account to return to; refused.</summary>
    RootWithoutSudo,
}

/// <summary>
/// README "Privileges": the owner runs one capture command with sudo. Root is needed only to open the device, so
/// right after that the process gives up root for good and returns to the account that ran sudo (SUDO_UID,
/// SUDO_GID): setgroups(0, NULL), setgid, then setuid, the order setuid(2) requires. Every file (key, output,
/// session record) is then opened as the owner. No setcap, group membership or service is used.
/// </summary>
internal sealed class Privileges
{
    private readonly ILibc libc;
    private readonly Func<string, string?> environment;

    public Privileges()
        : this(new NativeLibc(), Environment.GetEnvironmentVariable)
    {
    }

    internal Privileges(ILibc libc, Func<string, string?> environment)
    {
        this.libc = libc;
        this.environment = environment;
    }

    public PrivilegeState Check()
    {
        if (libc.GetEuid() != 0 && libc.GetUid() != 0)
        {
            return PrivilegeState.NotRoot;
        }

        return TryReadSudoAccount(out _, out _) ? PrivilegeState.RootFromSudo : PrivilegeState.RootWithoutSudo;
    }

    /// <summary>
    /// Gives up root for the sudo account. Returns true only if the process is then that account, with no way back
    /// to root (a test setuid(0) must fail).
    /// </summary>
    public bool DropToSudoAccount()
    {
        if (!TryReadSudoAccount(out uint uid, out uint gid))
        {
            return false;
        }

        if (libc.SetGroups() != 0 || libc.SetGid(gid) != 0 || libc.SetUid(uid) != 0)
        {
            return false;
        }

        return libc.GetUid() == uid && libc.GetEuid() == uid && libc.SetUid(0) != 0;
    }

    private bool TryReadSudoAccount(out uint uid, out uint gid)
    {
        gid = 0;
        return TryReadId("SUDO_UID", out uid) && TryReadId("SUDO_GID", out gid);
    }

    private bool TryReadId(string name, out uint id)
    {
        return uint.TryParse(environment(name), NumberStyles.None, CultureInfo.InvariantCulture, out id) && id != 0;
    }
}
