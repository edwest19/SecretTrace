<!-- Written by Claude (Claude Opus 5.5, Anthropic) from output the owner ran and pasted, 2026-12-13. AI-generated. -->
# Finding: M3 live checks on win10dev, output cap and prune (V-008, V-013)
Date / operator / commit / environment / requirement IDs: 2026-12-13, 02:00 UTC. Commands run by the owner (edwest19) by hand on
win10dev (Ubuntu 24.04.5 under WSL2, Windows 10 build 19045; libpcap 1.10.4; .NET SDK 10.0.116 from apt). Branch
`claude/project-thread-0nnauj` at 348ac27, which has the same tree as main's merge commit f8a6a6b (PR #7). Recorded by Claude
(Claude Opus 5.5), which saw only the pasted text. Requirement IDs: ST-008, ST-013, ST-006 (session record v2).

Question and hypothesis: On the real interface, does a capture stop before its output would cross `--max-output`, and record that in
session record version 2? Does `prune` run as the owner and refuse to run under `sudo`?

Approved scope and commands: M3 plan approved 2026-12-12; PR #7 merged by the owner 2026-12-13 01:57 UTC. The one `sudo` command
was the capture, run by the owner.

```
sudo dotnet ~/.local/lib/secrettrace/secrettrace.dll capture --interface eth0 --key ~/.config/secrettrace/pseudonym.key --out ~/.local/share/secrettrace --duration 60 --count 1000 --max-output 2000
cat "$(ls -t ~/.local/share/secrettrace/*.session.json | head -1)"; wc -c "$(ls -t ~/.local/share/secrettrace/*.jsonl | head -1)"
dotnet ~/.local/lib/secrettrace/secrettrace.dll prune --out ~/.local/share/secrettrace
sudo dotnet ~/.local/lib/secrettrace/secrettrace.dll prune --out ~/.local/share/secrettrace
```

Expected result: the capture stops with `output-cap` well before 60 s, 1,000 packets; the `.jsonl` file is at most 2,000 bytes and
its size equals `observationBytes`; privileges dropped. `prune` reports what it deleted and kept; under `sudo` it refuses.

Actual sanitized output (the session record holds counts and limits only, no addresses):

```
Capture c-20261213T020047Z-f4d21ede: stopped by output-cap; 5 observations; libpcap received 7, dropped 0, interface dropped 0. Only traffic that reached this one interface is included (not the whole network).
{"sessionSchemaVersion":2,"captureId":"c-20261213T020047Z-f4d21ede","interfaceName":"eth0","linkType":1,"linkTypeSupported":true,"promiscuous":false,"limits":{"durationSeconds":60,"packetCount":1000,"snapLength":128,"maxOutputBytes":2000},"clock":{"source":"libpcap","precision":"microsecond"},"startedUtc":"2026-12-13T02:00:47.543660Z","endedUtc":"2026-12-13T02:00:49.806734Z","stopReason":"output-cap","privilegesDropped":true,"observationsWritten":5,"observationBytes":1925,"retentionDeleted":0,"parse":{"frames":6,"parsed":6,"truncated":0,"malformed":0,"unsupportedLinkType":0,"notIp":0,"laterFragments":0},"libpcapStats":{"received":7,"dropped":0,"interfaceDropped":0},"errors":[],"warnings":[],"visibility":"selected-interface-only"}
1925 /home/edwes/.local/share/secrettrace/c-20261213T020047Z-f4d21ede.jsonl
Deleted 0 capture files older than 7 days; kept 11.
Run keygen and prune without sudo, as your own account.
```

The capture ended after 2.3 s. 6 frames were parsed and 5 written: the sixth line would have crossed 2,000 bytes. The file size
(1,925 bytes) equals `observationBytes`.

Negative control and result: `sudo prune` was refused with the fixed message (the root check, ROOT-a). In the unit tests, breaks
OUT-a, OUT-b and OUT-f (cap ignored or off by one) make the output-cap tests fail (break-run.json, clean run from 5c4b261).

Limitations and alternative explanations: No capture file was older than 7 days, so no live deletion was seen; the 7-day deletion
is covered by unit tests and breaks only (RET-a, RET-b, RET-h). It will be seen live when the first baseline files age out. The
1,000,000-frame soak ran in the cloud workspace against a fake libpcap, not live.

Conclusion / status / next safe action: ST-008 PASS live (output cap, plus M1's permission, root and Ctrl+C checks). ST-013 live
prune runs as the owner and refuses root; live deletion NOT RUN yet. Next: the owner's baseline captures (up to 1 hour each, one
`sudo` command at a time).

Owner approval: M3 and session record version 2 approved by the owner (edwest19), 2026-12-13 02:05 UTC, in the project thread.
