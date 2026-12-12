# Linux environment
Target: Ubuntu 24.04 LTS under WSL2 on Windows 10. For now the run machine is win10dev, a Surface Laptop, standing in for the Lenovo T460 (owner decision, 2026-12-12; see docs/findings/2026-12-12-ST-001-environment-probe.md). .NET 10 SDK. Verify support and installed versions before setup. Keep source under ~/src/SecretTrace, not /mnt/c. Keep private traces outside repository, e.g. ~/.local/share/secrettrace with restrictive permissions.

Read-only discovery in PowerShell: `wsl --status`, `wsl -l -v`, `wsl --version` (may be unavailable on older WSL).

In Ubuntu: `cat /etc/os-release`, `uname -a`, `ip -br link`, `ip -br addr`, `ip route`, `dotnet --info`, `command -v tcpdump`, `ldconfig -p | grep libpcap`.

Record failures. Propose installation commands separately using official Ubuntu and Microsoft instructions. Do not run unattended upgrades or grant persistent capture privileges. Owner approves any privileged operation.

Reference: https://learn.microsoft.com/windows/wsl/networking and https://learn.microsoft.com/dotnet/core/install/linux-ubuntu
