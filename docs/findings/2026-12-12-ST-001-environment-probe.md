<!-- Written by Claude (Opus 5.5) from command output the owner ran and pasted. -->
# Finding: ST-001 / V-001 WSL2 environment probe
Date / operator / commit / environment / requirement IDs:
2026-12-12, run by the owner (Gump) by hand, recorded by Claude. Repo commit a5d7cfe. Machine: win10dev, a Surface Laptop (Intel i7-7660U, 16 GB, 64-bit Windows 10, x64), standing in for the Lenovo T460 (BANK-MONITOR) for now, on the owner's instruction. Never the Dell (BANK-VAULT). Windows 10.0.19045.7943 (build 19045). Requirements: ST-001, ST-009.
Two attempts the same day: attempt 1 found WSL2 unusable; the owner then installed WSL and Ubuntu 24.04 (attempt 2).

Question and hypothesis:
Does win10dev have a working WSL2 Ubuntu environment, and what OS, kernel, SDK and architecture does it report? Hypothesis: WSL is enabled but Ubuntu may not be installed.

Approved scope and commands:
Read-only. No sudo, no admin, nothing installed.
PowerShell (normal user): `wsl --status; wsl -l -v; wsl --version`
Ubuntu (not run, see below): `cat /etc/os-release; uname -a; ip -br link | sed ...; ip -br addr | sed ...; ip route | sed ...; dotnet --info; command -v tcpdump; ldconfig -p | grep libpcap`.
Difference from docs/LINUX_ENVIRONMENT.md: the `ip` commands go through `sed` to replace MAC and IP addresses with placeholders (docs/PRIVACY.md).

Expected result:
A WSL2 default, an installed Ubuntu distribution running as version 2, and the WSL version.

Actual sanitized output (or NOT RUN):
PowerShell, verbatim (nothing to redact):
```
Default Version: 2

WSL automatic updates are on.

The WSL 2 kernel file is not found. To update or restore the kernel please run 'wsl --update'.
Windows Subsystem for Linux has no installed distributions.
Distributions can be installed by visiting the Microsoft Store:
https://aka.ms/wslstore
Invalid command line option: --version
```
Ubuntu commands: NOT RUN, because there is no installed distribution.

Negative control and result:
None needed for a read-only probe. The failing outputs above are themselves the recorded failure case.

Limitations and alternative explanations:
- "Invalid command line option: --version" suggests an older WSL build. That's an inference from the error, not confirmed. Microsoft's docs (learn.microsoft.com/windows/wsl/basic-commands, fetched 2026-12-12) list `--version` but don't say which builds lack it.
- The Windows 10 build number has not been recorded. Microsoft says `wsl --install` needs Windows 10 version 2004 / build 19041 or later (learn.microsoft.com/windows/wsl/install).
- OS, kernel, SDK, architecture inside Linux, interfaces, tcpdump and libpcap: all unknown until a distribution exists.

## Attempt 2 (after owner-run install)

Approved scope and commands:
The owner ran Microsoft's steps (learn.microsoft.com/windows/wsl/install): `wsl --update`, `wsl --list --online`, `wsl --install -d Ubuntu-24.04`. Ubuntu-24.04 was listed in `--list --online`, along with Ubuntu-26.04 and Ubuntu-22.04. The install created a default Unix user. Then the same read-only Ubuntu command line as attempt 1 ran inside the new distribution. No restart was recorded between install and probe.

Actual sanitized output:
Install (verbatim, user account prompts omitted):
```
Installing: Windows Subsystem for Linux
Windows Subsystem for Linux has been installed.
Downloading: Ubuntu 24.04 LTS
Installing: Ubuntu 24.04 LTS
Distribution successfully installed. It can be launched via 'wsl.exe -d Ubuntu-24.04'
```
Probe (verbatim. Addresses are replaced by `sed` at source; the shell prompt is omitted):
```
PRETTY_NAME="Ubuntu 24.04.5 LTS"
VERSION_ID="24.04"
VERSION="24.04.5 LTS (Noble Numbat)"
VERSION_CODENAME=noble
Linux win10dev 6.18.40.1-microsoft-standard-WSL2 #1 SMP PREEMPT_DYNAMIC Fri Jul 31 22:12:15 UTC 2026 x86_64 x86_64 x86_64 GNU/Linux
lo               UNKNOWN        <mac> <LOOPBACK,UP,LOWER_UP>
eth0             UP             <mac> <BROADCAST,MULTICAST,UP,LOWER_UP>
lo               UNKNOWN        <ipv4>/8 <ipv6>/128
eth0             UP             <ipv4>/20 <ipv6>/64
default via <ipv4> dev eth0 proto kernel onlink
<ipv4>/20 dev eth0 proto kernel scope link src <ipv4>
Command 'dotnet' not found, but can be installed with:
sudo snap install dotnet            # version 11.0.0, or
sudo snap install dotnet-sdk        # version 8.0.407
sudo apt  install dotnet-host-10.0  # version 10.0.9-0ubuntu1~24.04.1
sudo apt  install dotnet-host-8.0   # version 8.0.28-0ubuntu1~24.04.1
tcpdump: NOT FOUND
libpcap: NOT FOUND
```
(os-release lines that only hold URLs and IDs are left out.)

Observations:
- OS: Ubuntu 24.04.5 LTS (noble), matching the target in docs/LINUX_ENVIRONMENT.md.
- Kernel: 6.18.40.1-microsoft-standard-WSL2, architecture x86_64.
- Interfaces: `lo` and one `eth0` (UP, IPv4 /20, IPv6 /64), with a single default route via eth0. That's consistent with WSL2's default NAT networking. Because the addresses were masked, the address range itself was not checked, so NAT is not confirmed.
- .NET SDK: not installed. tcpdump: not installed. libpcap: not in the linker cache.
- The shell started in /mnt/c/Users/<user>. docs/LINUX_ENVIRONMENT.md says to keep source under ~/src/SecretTrace, not /mnt/c.

Limitations:
- Windows 10 build number: still not recorded.
- `wsl --version` and `wsl -l -v` were not re-run after the update, so the WSL version and the distribution's WSL version (1 or 2) were not printed. The kernel name says WSL2.
- The `dotnet` install suggestions come from Ubuntu's command-not-found helper. They are not a recommendation: install commands will be proposed separately from Microsoft's and Ubuntu's official pages.

## Attempt 3 (versions and .NET SDK)

Commands: PowerShell (normal user) `[System.Environment]::OSVersion.Version; wsl --version; wsl -l -v`. Then, with owner approval, in Ubuntu: `sudo apt-get update && sudo apt-get install -y dotnet-sdk-10.0` (Microsoft's command for Ubuntu 24.04, built-in Ubuntu feed, learn.microsoft.com/dotnet/core/install/linux-ubuntu).

Actual output (verbatim excerpts):
```
Major  Minor  Build  Revision
10     0      19045  0
WSL version: 3.0.1.0
Kernel version: 6.18.40.1-1
WSLg version: 1.0.79
MSRDC version: 1.2.7214
Direct3D version: 1.611.1-81528511
DXCore version: 10.0.26100.1-240331-1435.ge-release
Windows version: 10.0.19045.7943
  NAME            STATE           VERSION
* Ubuntu-24.04    Running         2
```
apt installed 14 new packages from Ubuntu's noble-security/main and noble-updates/main, with no errors. Among them: `dotnet-sdk-10.0 10.0.116-0ubuntu1~24.04.1`, `dotnet-runtime-10.0 10.0.16-0ubuntu1~24.04.1`, `aspnetcore-runtime-10.0 10.0.16-0ubuntu1~24.04.1`, `dotnet-sdk-aot-10.0 10.0.116-0ubuntu1~24.04.1`. apt reported "161 not upgraded"; those packages were left alone, as docs/LINUX_ENVIRONMENT.md says (no unattended upgrades).

Observations:
- Windows 10 build 19045 meets Microsoft's 19041 minimum for `wsl --install`.
- WSL 3.0.1.0, which now supports `wsl --version` (attempt 1's error came from the older WSL).
- Ubuntu-24.04 is the default distribution and runs as WSL version 2.
- `dotnet --info` was not yet run after the install, so the SDK is installed according to apt but not yet confirmed by the SDK itself.

## Attempt 4 (SDK check)

Command (Ubuntu): `dotnet --info`. Verbatim excerpt:
```
.NET SDK:
 Version:           10.0.116
 Commit:            70751fcf86
 MSBuild version:   18.0.38+70751fcf8
Runtime Environment:
 OS Name:     ubuntu
 OS Version:  24.04
 OS Platform: Linux
 RID:         ubuntu.24.04-x64
 Base Path:   /usr/lib/dotnet/sdk/10.0.116/
Host:
  Version:      10.0.16
  Architecture: x64
.NET SDKs installed:
  10.0.116 [/usr/lib/dotnet/sdk]
.NET runtimes installed:
  Microsoft.AspNetCore.App 10.0.16 [/usr/lib/dotnet/shared/Microsoft.AspNetCore.App]
  Microsoft.NETCore.App 10.0.16 [/usr/lib/dotnet/shared/Microsoft.NETCore.App]
Other architectures found:
  None
```
Afterwards the owner reported running `apt upgrade` (the 161 held-back packages). Its output was not recorded, and `dotnet --info` was not re-run after it, so the versions above are from before the upgrade.

Conclusion / status / next safe action:
V-001: PASS (docs/VERIFICATION.md status), so ST-001 is met for win10dev. Evidence: Windows 10 build 19045 (10.0.19045.7943) x64; WSL 3.0.1.0; Ubuntu 24.04.5 LTS as a WSL version 2 distribution; kernel 6.18.40.1-microsoft-standard-WSL2, x86_64; .NET SDK 10.0.116 with runtime 10.0.16, RID ubuntu.24.04-x64.
Caveat: the README and docs/LINUX_ENVIRONMENT.md name the Lenovo T460 as the target. This result covers win10dev, which the owner chose as the machine for now. The probe needs re-running if the Lenovo becomes the sensor.
Not covered by ST-001: tcpdump and libpcap are not installed (ST-002/ST-003, separate approval). Interface visibility is for ST-004.
Next safe action: ST-002 (interface enumeration) after the tcpdump/libpcap install is approved.

Owner approval:
Accepted by the owner (Gump) on 2026-12-12 as met for win10dev, with approval to commit this finding through a pull request.
