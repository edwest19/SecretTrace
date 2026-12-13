<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13, from output the owner ran on win10dev and pasted into the project thread. AI-generated. -->
# Finding: M3 baseline capture 1 on win10dev, and the WSL clock drift that lengthened it (V-003, V-004, V-008)
Date / operator / commit / environment / requirement IDs: 2026-12-13, 18:07 to 19:41 UTC. Commands run by the owner (edwest19) by
hand on win10dev (Ubuntu 24.04.5 under WSL2, Windows 10 build 19045; libpcap 1.10.4; .NET SDK 10.0.116 from apt), on `main` at
3ff9162 (PRs #10 and #11), published to `~/.local/lib/secrettrace`. Recorded by Claude (Claude Opus 5.5), which saw only the
pasted text. Requirement IDs: ST-003 (duration), ST-004 (visibility, counters), ST-008 (bounded runtime), ST-013 (retention).

Question and hypothesis: Does a 1-hour baseline capture on eth0 run as documented, and how long does it take? Hypothesis: it stops
by duration after 3,600 s, with libpcap counters reported and privileges dropped.

Approved scope and commands: baseline collection approved with M3 (rolling 7 days, one `sudo` capture of up to 1 hour at a time;
docs/PACKET_CAPTURE.md). The owner asked for this run in the project thread on 2026-12-13 at 17:58 UTC. The clock checks below are read-only and need no
`sudo`.

```
cd ~/src/SecretTrace && git pull --ff-only && dotnet test SecretTrace.slnx -c Release && dotnet publish src/SecretTrace.Cli -c Release -o ~/.local/lib/secrettrace
sudo dotnet ~/.local/lib/secrettrace/secrettrace.dll capture --interface eth0 --key ~/.config/secrettrace/pseudonym.key --out ~/.local/share/secrettrace --duration 3600 --count 1000000
cat "$(ls -t ~/.local/share/secrettrace/*.session.json | head -1)"
python3 -c '<counts by transport, direction and destination port class>' <latest .jsonl>
python3 -c '<five largest gaps between consecutive observation timestamps>' <latest .jsonl>
timedatectl status
date -u +%FT%T.%6N; powershell.exe -NoProfile -Command "[DateTime]::UtcNow.ToString('o')"
python3 -c 'import time; w0,m0=time.time(),time.monotonic(); [print(i, round((time.time()-w0)-(time.monotonic()-m0),3),"s", flush=True) or time.sleep(60) for i in range(11)]'
```

The two elided Python one-liners are given in full in the project thread; they print counts and timestamps only.

Expected result: stop reason `duration` after 3,600 s by the wall clock; counters as libpcap gives them; `privilegesDropped: true`.

Actual sanitized output:

- Tests on win10dev: 86 of 86 passed. Publish succeeded.
- Capture: `stopped by duration; 615 observations; libpcap received 615, dropped 0, interface dropped 0.`
- Session record (no addresses in it):
  ```
  {"sessionSchemaVersion":2,"captureId":"c-20261213T180756Z-7e82996e","interfaceName":"eth0","linkType":1,"linkTypeSupported":true,"promiscuous":false,"limits":{"durationSeconds":3600,"packetCount":1000000,"snapLength":128,"maxOutputBytes":10000000},"clock":{"source":"libpcap","precision":"microsecond"},"startedUtc":"2026-12-13T18:07:56.683039Z","endedUtc":"2026-12-13T19:10:25.296721Z","stopReason":"duration","privilegesDropped":true,"observationsWritten":615,"observationBytes":227550,"retentionDeleted":0,"parse":{"frames":615,"parsed":359,"truncated":0,"malformed":0,"unsupportedLinkType":0,"notIp":256,"laterFragments":0},"libpcapStats":{"received":615,"dropped":0,"interfaceDropped":0},"errors":[],"warnings":[],"visibility":"selected-interface-only"}
  ```
- Counts (transport, direction, destination port class): 256 unknown/unknown/unknown (the non-IP frames); 127 udp/unknown/registered;
  114 udp/out/well-known; 58 udp/in/registered; 50 udp/in/dynamic; 8 icmp/unknown/unknown; 2 icmp/out/unknown. No TCP.
- Wall-clock length: 18:07:56.683 to 19:10:25.297 UTC, 3,748.6 s, which is 148.6 s more than the 3,600 s duration.
- The owner reports the laptop stayed on and awake for the whole run. First observation 18:08:18.987, last 19:10:04.960; the five
  largest gaps between consecutive observations were 33.7 to 33.9 s. Traffic kept arriving all hour, so the run did not pause.
- `timedatectl status`: `System clock synchronized: yes`, `NTP service: active`.
- WSL wall clock against Windows, taken back to back twice: `19:27:35.741829` / `19:27:36.4260327Z` and `19:27:52.898727` /
  `19:27:52.6926343Z`. They agree within the start-up time of `powershell.exe`, under a second.
- Wall clock minus monotonic clock, once a minute for 10 minutes: 0.0, 3.221, 6.417, 9.633, 11.307, 14.645, 18.184, 19.372, 21.881,
  24.49, 26.861 s.

Negative control and result: the drift probe compares the two clocks in the same process with nothing of SecretTrace running. It
shows the same effect without SecretTrace, so the overrun is not caused by the capture code.

Limitations and alternative explanations:
- In this WSL instance, the wall clock gained 26.9 s on the monotonic clock in 10 minutes (about 2.7 s a minute, or 4.5%). Over an
  hour that is about 160 s, which fits the 148.6 s overrun. The wall clock agrees with Windows and is NTP-synchronized, so the
  monotonic clock is the one running slow in real time. The capture's duration timer (`CancellationTokenSource(duration,
  TimeProvider)` in CaptureRunner.cs) counts monotonic time, so it counted 3,600 s on that slower clock.
- The drift grows in uneven steps, which suggests periodic corrections to the wall clock. That is an inference; nothing here shows
  how WSL keeps its clock.
- One 10-minute probe and one capture. The drift rate may differ at other times or after a WSL restart.
- The 10 s capture in docs/findings/2026-12-12-M1-01-live-capture-checks.md ended at 10.05 s. Over such a short run the uneven steps
  can fall outside the window, so that result does not contradict this one.
- What the 256 non-IP frames are (for example ARP) is not recorded: the parser counts them only as `notIp`. Direction `unknown` means
  that not exactly one end was a local address of WSL; which case applies is not recorded.

Conclusion / status / next safe action:
- Baseline capture 1 is valid: 615 observations in 62 min 29 s on eth0, none dropped, root given up, no errors.
- ST-003: on win10dev, a capture's duration is measured on WSL's monotonic clock, which runs about 4.5% slow in real time, so a
  3,600 s capture runs about 62.5 real minutes. Owner decision, 2026-12-13 19:42 UTC: keep the monotonic timer and document this (no
  code change). Recorded in docs/PACKET_CAPTURE.md.
- Next: more owner-run baseline captures; live ST-013 deletion from about 2026-12-19 22:40 UTC, when the M1 capture files of 2026-12-12 turn 7 days old.

Owner approval:
