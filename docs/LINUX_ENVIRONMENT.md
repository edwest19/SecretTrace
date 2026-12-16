<!-- Machine names corrected by Claude Opus 5.5 (Anthropic), 2026-12-16 (README revision 0.10). -->
# Linux environment
Run machines (README ST-001): win10dev, a Surface Laptop, with Ubuntu 24.04 LTS under WSL2 on Windows 10 (docs/findings/2026-12-12-ST-001-environment-probe.md); and BANK-MONITOR, a Dell Inspiron 15-3567 (FIOS-CCA-01) running Kubuntu 26.04 natively (from 2026-12-16; its environment probe is not yet recorded). The Lenovo T460 is BANK-VAULT and is never a run machine. On BANK-MONITOR there is no WSL; `dotnet` in `~/.dotnet` is not on sudo's PATH, so a capture names it in full. .NET 10 SDK. Verify support and installed versions before setup. Keep source under ~/src/SecretTrace, not /mnt/c. Keep private traces outside repository, e.g. ~/.local/share/secrettrace with restrictive permissions.

Read-only discovery in PowerShell: `wsl --status`, `wsl -l -v`, `wsl --version` (may be unavailable on older WSL).

In Ubuntu: `cat /etc/os-release`, `uname -a`, `ip -br link`, `ip -br addr`, `ip route`, `dotnet --info`, `command -v tcpdump`, `ldconfig -p | grep libpcap`.

Record failures. Propose installation commands separately using official Ubuntu and Microsoft instructions. Do not run unattended upgrades or grant persistent capture privileges. Owner approves any privileged operation.

Reference: https://learn.microsoft.com/windows/wsl/networking and https://learn.microsoft.com/dotnet/core/install/linux-ubuntu
