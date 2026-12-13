<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13, from output the owner ran on win10dev and pasted into the project thread. AI-generated. -->
# Finding: ST-004 / V-004 controlled check that Windows-host traffic is not seen on WSL's eth0 (win10dev)
Date / operator / commit / environment / requirement IDs: 2026-12-13, 19:53:39 to 19:54:11 UTC. Commands run by the owner (edwest19)
by hand on win10dev (Windows 10 build 19045, Ubuntu 24.04.5 under WSL2 with NAT networking; libpcap 1.10.4; .NET SDK 10.0.116),
SecretTrace published from `main` at 3ff9162. Recorded by Claude (Claude Opus 5.5), which saw only the pasted text. Requirement ID:
ST-004.

Question and hypothesis: Is the Windows host's own traffic seen by a capture on WSL's `eth0`? Hypothesis (README ST-004,
docs/NETWORK_VISIBILITY.md): no; with WSL2 NAT on Windows 10 a capture sees WSL's own traffic only. This repeats the Windows-only run
of docs/findings/2026-12-12-M1-01-live-capture-checks.md, whose PowerShell output was not pasted.

Approved scope and commands: the owner chose this check on 2026-12-13 at 19:52 UTC. One `sudo` capture, run by the owner:

```
sudo dotnet ~/.local/lib/secrettrace/secrettrace.dll capture --interface eth0 --key ~/.config/secrettrace/pseudonym.key --out ~/.local/share/secrettrace --duration 30
```

During it, in Windows PowerShell on the same laptop:

```
1..5 | % { (Invoke-WebRequest -Method Head https://example.com -UseBasicParsing).StatusCode }
```

Then the counts line (transport, direction, destination port class) and `cat` of the session record, as in
docs/findings/2026-12-13-M3-02-baseline-and-wsl-clock-drift.md.

Expected result: five HTTPS requests from Windows succeed; the capture holds no TCP from them.

Actual sanitized output:

- PowerShell: `200` five times. The owner confirms all five ran while the 30-second capture was running.
- Capture: `stopped by duration; 2 observations; libpcap received 2, dropped 0, interface dropped 0.`
- Counts: `1 udp out well-known`, `1 udp in dynamic`. No TCP.
- Session record (no addresses in it):
  ```
  {"sessionSchemaVersion":2,"captureId":"c-20261213T195339Z-e7d94c0b","interfaceName":"eth0","linkType":1,"linkTypeSupported":true,"promiscuous":false,"limits":{"durationSeconds":30,"packetCount":1000,"snapLength":128,"maxOutputBytes":10000000},"clock":{"source":"libpcap","precision":"microsecond"},"startedUtc":"2026-12-13T19:53:39.742385Z","endedUtc":"2026-12-13T19:54:11.105494Z","stopReason":"duration","privilegesDropped":true,"observationsWritten":2,"observationBytes":751,"retentionDeleted":0,"parse":{"frames":2,"parsed":2,"truncated":0,"malformed":0,"unsupportedLinkType":0,"notIp":0,"laterFragments":0},"libpcapStats":{"received":2,"dropped":0,"interfaceDropped":0},"errors":[],"warnings":[],"visibility":"selected-interface-only"}
  ```

Negative control and result: the positive control is the Ubuntu-only run of 2026-12-12 (finding M1-01): an HTTPS request from WSL
gave 22 TCP observations on the same interface with the same tool. Here five HTTPS requests from Windows, each of which needs a TCP
handshake, gave none. The session record says `selected-interface-only` and claims nothing about the LAN.

Limitations and alternative explanations:
- One 30-second run. Overlap of the requests with the capture is the owner's statement; no timestamps were taken on the Windows side.
- What the two UDP frames were is not recorded (one outbound to a well-known port, one inbound to a dynamic port).
- The capture lasted 31.4 s for a 30 s duration, consistent with WSL's slow monotonic clock on win10dev (finding M3-02).
- This holds for WSL NAT networking on Windows 10. Mirrored networking (Windows 11 22H2 and later) or another machine may differ.

Conclusion / status / next safe action: V-004 PASS on win10dev. WSL's own traffic is seen (2026-12-12); the Windows host's own traffic
is not (this run and the 2026-12-12 run); session records report libpcap's counters as given and say `selected-interface-only`. ST-004's
unit tests and breaks already pass, so ST-004 is PASS.

Owner approval: accepted by the owner (edwest19) on 2026-12-13 at 19:57 UTC, in the project thread: ST-004 PASS.
