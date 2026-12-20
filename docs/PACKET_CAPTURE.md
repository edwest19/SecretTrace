# Packet capture background
libpcap provides interface enumeration, live capture, filtering and offline capture reading. On Windows, Npcap is a separate native capture option; not required for the initial WSL2 scope. Evaluate SharpPcap and PacketDotNet, including native library loading, license, version compatibility and maintenance. Prefer an existing reliable adapter if approved; do not write a native binding merely to avoid a package.

Use explicit interface, bounded duration, packet count and snap length. Snap length is not a privacy guarantee: headers vary and payload bytes can still enter memory. Never write payloads in the normal pipeline. Handle IPv4/IPv6, TCP/UDP, fragmentation, VLAN and unsupported link types conservatively. Report observed and dropped packet counters when available, not invented zeros. No promiscuous mode required for initial experiments.

References: https://www.tcpdump.org/manpages/pcap.3pcap.html ; https://github.com/dotpcap/sharppcap ; https://github.com/dotpcap/packetnet

## Running a capture (M1, added 2026-12-12 by Claude, Claude Opus 5.5)
SecretTrace.Capture calls Ubuntu's `libpcap.so.0.8` (package `libpcap0.8t64`, installed with `tcpdump`) directly,
with no packages (owner decision, 2026-12-12). It uses only `pcap_findalldevs`, `pcap_freealldevs`, `pcap_create`,
`pcap_set_snaplen`, `pcap_set_promisc` (always 0), `pcap_set_timeout`, `pcap_activate`, `pcap_datalink`,
`pcap_next_ex`, `pcap_stats` and `pcap_close`. Nothing injects packets or writes a pcap file.

Privileges (README "Privileges"): the owner runs one capture command with `sudo`. The program opens the device as
root, then immediately gives up root for the account that ran sudo (`SUDO_UID`/`SUDO_GID`: `setgroups`, `setgid`,
`setuid`, then checks that `setuid(0)` fails), the same idea as `tcpdump -Z`. The key, the trace directory and every
output file are opened only after that, as the owner. Root without sudo is refused. No `setcap` or group changes.

Commands, in Ubuntu on the run machine (source under `~/src/SecretTrace`, not `/mnt/c`):

```bash
dotnet publish src/SecretTrace.Cli -c Release -o ~/.local/lib/secrettrace
dotnet ~/.local/lib/secrettrace/secrettrace.dll interfaces
dotnet ~/.local/lib/secrettrace/secrettrace.dll keygen --key ~/.config/secrettrace/pseudonym.key
sudo dotnet ~/.local/lib/secrettrace/secrettrace.dll capture --interface eth0 --key ~/.config/secrettrace/pseudonym.key --out ~/.local/share/secrettrace --duration 30 --count 100
```

`~` is expanded by the owner's shell before sudo runs, so the paths are the owner's. Defaults: 60 s, 1,000 packets,
128 bytes, 10,000,000 bytes of output (`--max-output`); caps: 3,600 s, 1,000,000 packets, 262,144 bytes (libpcap's maximum),
1,000,000,000 bytes of output. `interfaces` prints names and
up/running/loopback state only, never addresses. Ctrl+C or SIGTERM stops a capture cleanly and still writes the
session record. Each capture first deletes its own capture files older than 7 days (ST-013); `secrettrace prune --out DIR`
does the same on its own (docs/OBSERVATION_SCHEMA.md, "Session record version 2").

Symbols (M4, offline, no sudo): `dotnet ~/.local/lib/secrettrace/secrettrace.dll symbols --out ~/.local/share/secrettrace --capture ID`
turns one capture into symbol sequences in `ID.symbols.jsonl`, an owner-only file deleted with its capture
(docs/OBSERVATION_SCHEMA.md, "Symbol contract version 3").

Model (M5, offline, no sudo): `dotnet ~/.local/lib/secrettrace/secrettrace.dll train --out ~/.local/share/secrettrace --model FILE [--until ID] [--iterations N]`
trains one owner-only model from the symbol files; `... score --out ~/.local/share/secrettrace --model FILE --capture ID` prints only
counts and scores (docs/OBSERVATION_SCHEMA.md, "Baseline model and scores"). Model files are kept by retention.

Baseline collection (M3, owner decision 2026-12-12: rolling 7 days): the owner runs captures of up to 1 hour each, one `sudo`
command at a time; nothing is scheduled, because nothing may run as root on its own (README "Privileges"). The files stay on
win10dev; only counts and session records are shared.

Duration on win10dev (measured 2026-12-13, owner decision to keep it): the duration is counted on WSL's monotonic clock, which
there runs about 4.5% slow against real time, so a 3,600 s capture lasts about 62.5 real minutes. The session record's `startedUtc`
and `endedUtc` show the real length (docs/findings/2026-12-13-M3-02-baseline-and-wsl-clock-drift.md).
