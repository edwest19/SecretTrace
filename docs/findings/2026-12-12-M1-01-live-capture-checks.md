<!-- Written by Claude (Claude Opus 5.5, Anthropic) from output the owner ran and pasted, 2026-12-12. AI-generated. -->
# Finding: M1 live capture checks on win10dev (V-002, V-003, V-004, V-008, V-009)
Date / operator / commit / environment / requirement IDs: 2026-12-12, 22:31 to 22:41 UTC. Commands run by the owner (edwest19) by hand
on win10dev (Ubuntu 24.04.5 under WSL2, Windows 10 build 19045; libpcap 1.10.4, tcpdump 4.99.4; .NET SDK 10.0.116 from apt).
Branch `claude/project-thread-0nnauj` at a169039, cloned to `~/src/SecretTrace`. Recorded by Claude (Claude Opus 5.5), which saw only
the pasted text. Requirement IDs: ST-002, ST-003, ST-004, ST-007, ST-008, ST-009, ST-013 (directory permissions only).

Question and hypothesis: Does SecretTrace's own capture behave on the real interface as the unit tests say: `any` refused, permission
failure reported, root given up, owner-only files, limits honored, and only WSL's own traffic visible?

Approved scope and commands: M1 plan approved 2026-12-12 19:25 UTC; push of the branch approved 20:32 UTC. Each `sudo` command was
run by the owner. Commands as sent in the thread (docs/PACKET_CAPTURE.md "Running a capture"):

```
dotnet test SecretTrace.slnx -c Release 2>&1 | tail -2
dotnet publish src/SecretTrace.Cli -c Release -o ~/.local/lib/secrettrace 2>&1 | tail -1
dotnet ~/.local/lib/secrettrace/secrettrace.dll interfaces
dotnet ~/.local/lib/secrettrace/secrettrace.dll keygen --key ~/.config/secrettrace/pseudonym.key
dotnet ~/.local/lib/secrettrace/secrettrace.dll capture --interface any --key ~/.config/secrettrace/pseudonym.key --out ~/.local/share/secrettrace; echo "exit $?"
dotnet ~/.local/lib/secrettrace/secrettrace.dll capture --interface eth0 --key ~/.config/secrettrace/pseudonym.key --out ~/.local/share/secrettrace --duration 5; echo "exit $?"
sudo dotnet ~/.local/lib/secrettrace/secrettrace.dll capture --interface eth0 --key ~/.config/secrettrace/pseudonym.key --out ~/.local/share/secrettrace --duration 30 --count 100; echo "exit $?"
f=$(ls -t ~/.local/share/secrettrace/*.jsonl | head -1); wc -l < "$f"; grep -o '"transport":"[a-z]*"' "$f" | sort | uniq -c; grep -c '"transport":"tcp".*"destinationPortClass":"well-known"' "$f"; cat "${f%.jsonl}.session.json"
stat -c '%a %U' ~/.local/share/secrettrace ~/.local/share/secrettrace/* ~/.config/secrettrace/pseudonym.key
```

The `sudo` capture was run twice: the first time with one `curl -sI https://example.com` from a second Ubuntu window, the second
time meant to have only a Windows PowerShell `Invoke-WebRequest -Method Head https://example.com` (the pasted text for this run
does not include the PowerShell window).

Actual sanitized output (counts and session records only; the observation files stayed on win10dev):

- Tests on win10dev: `Passed!  - Failed: 0, Passed: 69, Skipped: 0, Total: 69` (independent run by the owner, ST-009).
- `interfaces`: `eth0 up,running`, `any up,running (not allowed)`, `lo up,running,loopback`, and five down pseudo-devices
  (`bluetooth-monitor`, `nflog`, `nfqueue`, `dbus-system`, `dbus-session`). No addresses printed.
- `keygen`: created the key. `capture --interface any`: "The 'any' pseudo-interface is not allowed; name one interface." exit 2.
- Without sudo: "stopped by error; 0 observations; libpcap statistics unavailable; errors: permission-denied" exit 1.
- Capture 1 (Ubuntu curl): exit 0, stop `duration`, 33 observations (22 tcp, 7 udp, 4 unknown = 4 notIp), 14 TCP to a
  well-known port, `privilegesDropped:true`, libpcap received 34, dropped 0, interface dropped 0. startedUtc 22:37:48.538834,
  endedUtc 22:38:35.876394: **47.3 s for a 30 s duration**.
- Capture 2 (Windows request): exit 0, stop `duration`, 5 observations (3 udp, 2 unknown = 2 notIp), **0 TCP**, libpcap
  received 6, dropped 0. startedUtc 22:40:00.817178, endedUtc 22:40:50.228303: **49.4 s for a 30 s duration**.
- `stat`: trace directory `700 edwes`; all five files in it and the key `600 edwes`.

Negative controls and results: `any` refused (exit 2, nothing opened). Unprivileged capture refused by the kernel and recorded
as `permission-denied` with no libpcap text. Both pass.

Limitations and alternative explanations:
- **Defect found: the duration overran by 17 to 19 s.** Cause, from libpcap 1.10.4's documentation and source: on Linux with
  TPACKET_V3, `pcap_next_ex` blocks until a packet arrives, because the packet buffer timeout does not start until one does
  (pcap(3PCAP), "packet buffer timeout"; pcap-linux.c `set_poll_timeout`). The loop only checked the duration between reads.
  Fixed after this run: a timer calls `pcap_breakloop` when the duration ends or on cancellation, which on Linux wakes the
  blocked read (pcap_breakloop(3PCAP); pcap-linux.c `pcap_breakloop_linux`, eventfd). New tests
  `CaptureTests.Capture_OnAQuietInterface_EndsAtTheDurationEvenIfAReadBlocks` and `SessionTests.Cancellation_WakesABlockedReadAtOnce`,
  breaks WAKE-a to WAKE-c. The same blocking meant Ctrl+C could also wait for the next packet. **The fix has not yet run live.**
- libpcap counted one more packet than was read in both captures (34/33, 6/5). pcap_stats counts what the kernel accepted, which
  can include a packet still in the buffer when the capture stopped; that is the likely reason, not verified.
- Capture 2 saw no TCP at all while a Windows HTTPS request should have run, which fits WSL2 NAT on Windows 10 (the Windows
  host's own traffic is not on WSL's eth0). One run, with the PowerShell output not pasted, so this is supporting evidence, not proof.
- Output size cap (ST-008) and retention (ST-013) are not implemented (M3).

Conclusion / status / next safe action: V-002 PASS on win10dev. V-008 permission failure PASS; cancellation not run live. V-007
(capture path) PASS for what was checked: no addresses in console or session records, owner-only files, root given up. V-003
FAIL at a169039 (duration overrun), fixed in code, to be rerun live. V-004: WSL's own traffic visible; Windows-host HTTPS not
seen in one run. Next: owner reruns one quiet capture and one Ctrl+C on the fixed commit; then a pull request and M1 review.

## Rerun on the fixed commit, 2026-12-12 23:04 UTC

Owner ran on win10dev at d27c291 (`git pull`, `dotnet publish`), then:

```
sudo dotnet ~/.local/lib/secrettrace/secrettrace.dll capture --interface eth0 --key ~/.config/secrettrace/pseudonym.key --out ~/.local/share/secrettrace --duration 10; echo "exit $?"
sudo dotnet ~/.local/lib/secrettrace/secrettrace.dll capture --interface eth0 --key ~/.config/secrettrace/pseudonym.key --out ~/.local/share/secrettrace --duration 60; echo "exit $?"   # Ctrl+C after a few seconds
```

Actual output:
- Quiet capture: "stopped by duration; 0 observations; libpcap received 0, dropped 0, interface dropped 0", exit 0.
  startedUtc 23:04:09.065419, endedUtc 23:04:19.119896: **10.05 s for a 10 s duration** (start is taken before the device is opened).
- Ctrl+C capture: "stopped by cancelled; 0 observations; libpcap received 0, dropped 0", exit 0. startedUtc 23:04:43.975444,
  endedUtc 23:04:52.612839 (8.6 s; the exact moment of Ctrl+C was not recorded).

Both captures saw no packets at all, so a read was waiting when the deadline and the Ctrl+C came: the case that overran before.
V-003 duration and V-008 cancellation PASS live. A busy interface was not retested after the fix; there libpcap checks the
break at the end of each buffer block and the loop checks the deadline before each read.

Owner approval: approved by the owner (edwest19), 2026-12-12, with milestone M1 (PR #5).
