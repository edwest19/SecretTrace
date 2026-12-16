<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-16, from commands Claude ran on BANK-MONITOR in Claude Code with the owner's approval. AI-generated. -->
# Finding: ST-001 / V-001 BANK-MONITOR environment probe
Date / operator / commit / environment / requirement IDs: 2026-12-16 22:56 UTC. Run by Claude (Claude Opus 5.5) in Claude Code on
BANK-MONITOR itself, with the owner's approval ("yes, approved, go ahead with the probe and setup"); not owner-run, so not independent
under ST-009. `main` at 8097905 (README revision 0.10). Requirement IDs: ST-001; setup checks for ST-002 and ST-007.

Question and hypothesis: What does BANK-MONITOR, the new native run machine (README 0.10), report for OS, kernel, hardware, interfaces,
SDK and libpcap? Hypothesis: Kubuntu 26.04 on wired `enp2s0`, libpcap present, the user-space .NET SDK installed on 2026-12-15.

Approved scope and commands: read-only probe, no sudo; then publish, `interfaces` and `keygen` as the owner's account.

```
cat /etc/os-release; uname -srvmo; hostname; cat /sys/class/dmi/id/sys_vendor /sys/class/dmi/id/product_name
ip -br link | MASK; ip -br addr | MASK; ip route | MASK; ip -6 route | wc -l
command -v tcpdump; tcpdump --version; ldconfig -p | grep libpcap; ~/.dotnet/dotnet --info
dotnet test SecretTrace.slnx -c Release
dotnet publish src/SecretTrace.Cli -c Release -o ~/.local/lib/secrettrace
dotnet ~/.local/lib/secrettrace/secrettrace.dll interfaces
dotnet ~/.local/lib/secrettrace/secrettrace.dll keygen --key ~/.config/secrettrace/pseudonym.key   (twice)
```

MASK is a sed script (Claude's scratch folder, not committed) that replaces MAC, IPv6 and IPv4 addresses with `<mac>`, `<ipv6>` and
`<ipv4>`, and withholds its output if anything address-like is left, so raw addresses never reached Claude (docs/PRIVACY.md).

Expected result: as hypothesized; `any` refused by `interfaces`; a 32-byte owner-only key that a second `keygen` will not replace.

Actual sanitized output:
- OS: Ubuntu 26.04.1 LTS (Kubuntu), `ID=ubuntu`, `VERSION_ID="26.04"`. Kernel: Linux 7.0.0-48-generic #48-Ubuntu SMP PREEMPT_DYNAMIC
  (2026-12-02), x86_64. Hostname FIOS-CCA-01. No WSL.
- Hardware: Dell Inc. Inspiron 15-3567; Intel Core i3-7100U at 2.40 GHz, 4 threads; 7 GiB memory.
- Interfaces (`ip -br link`, masked): `lo` UNKNOWN; `enp2s0` UP `<BROADCAST,MULTICAST,UP,LOWER_UP>`; `wlp1s0` DOWN `NO-CARRIER`.
  `enp2s0` has one IPv4 and three IPv6 addresses; the default route is IPv4 through `enp2s0`, `proto dhcp`; 4 IPv6 routes.
- tcpdump 4.99.6; libpcap 1.10.6 (64-bit time_t, with TPACKET_V3); `libpcap.so.0.8` in `/usr/lib/x86_64-linux-gnu`, the name
  SecretTrace.Capture loads. Both were already installed; nothing was installed for this probe.
- .NET SDK 10.0.405 (commit 13555f31c6), runtimes Microsoft.NETCore.App and Microsoft.AspNetCore.App 10.0.16, RID linux-x64, in
  `~/.dotnet` (user-space `dotnet-install.sh`, installed 2026-12-15 with the owner's OK). Not on sudo's PATH.
- `dotnet test`: 147 of 147 passed. Published to `~/.local/lib/secrettrace`.
- `interfaces` (no root): `enp2s0 up,running`; `any up,running (not allowed)`; `lo up,running,loopback`; `wlp1s0 up`; and
  `bluetooth0`, `bluetooth-monitor`, `nflog`, `nfqueue`, `dbus-system`, `dbus-session`, all down. No addresses printed.
- `keygen`: "Created a new 32-byte pseudonym key, readable only by you." Key `-rw-------` 32 bytes, folder `drwx------`, owner `e`.
  Second run: "A file already exists there; the key is never replaced automatically." exit 1.

Negative control and result: `any` is listed and marked not allowed; the second `keygen` refused to replace the key.

Limitations and alternative explanations:
- Run by Claude on the machine, not by the owner by hand. The owner sees the same session; ST-009's "independent" needs owner-run steps.
- The mask left the loopback `::1/128` (the same on every machine). Interface flags differ between tools: `ip` shows `wlp1s0` DOWN
  with no carrier, libpcap reports it `up` (administratively up, no link).
- This is a new pseudonym key: pseudonyms from BANK-MONITOR and win10dev cannot be compared, by design.

Conclusion / status / next safe action: BANK-MONITOR is recorded for ST-001: Kubuntu 26.04.1 natively, kernel 7.0.0-48, x86_64,
.NET SDK 10.0.405, libpcap 1.10.6, capture interface `enp2s0`. Next: the first test capture (finding 2026-12-16-M1-02).

Owner approval: acceptance is the owner's merge of this finding's pull request.
