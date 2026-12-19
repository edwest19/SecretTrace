<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-19, from captures the owner ran on BANK-MONITOR and commands Claude ran there afterwards. AI-generated. -->
# Finding: M5-03 / V-016 five-minute windows on BANK-MONITOR, a provisional threshold, and a direction defect
Date / operator / commit / environment / requirement IDs: 2026-12-19 20:14 to 20:16 UTC for the main run, with count-only checks after
it. Run by Claude (Claude Opus 5.5), in Claude Code on BANK-MONITOR (Dell Inspiron 15-3567, FIOS-CCA-01), without sudo, at the
owner's direction. Build published from `main` at dd4bc3e (PR #23 merged, symbol contract version 2), .NET SDK 10.0.405. The
captures are the 13 of finding 2026-12-18-M5-02, made on the old network (NETGEAR WNDR4300). Requirement IDs: ST-011, ST-014,
ST-015, ST-016; the defect concerns the `direction` field (ST-005, ST-006).

Question and hypothesis: With sequences of less than 5 minutes, how do the scores of the held-out hours 9 to 12 spread, and what
threshold does that suggest? Hypothesis (README ST-016): held-out windows score above every probe.

Approved scope and commands: plan approved by the owner 2026-12-19 ("yes i approve the plan please go ahead"). The threshold rule was
fixed in that plan before any score was seen: the 5th percentile (nearest rank) of held-out windows with at least 50 symbols.

```
dotnet test SecretTrace.slnx -c Release
dotnet publish src/SecretTrace.Cli -c Release -o ~/.local/lib/secrettrace
dotnet ~/.local/lib/secrettrace/secrettrace.dll symbols --out ~/.local/share/secrettrace --capture ID
dotnet ~/.local/lib/secrettrace/secrettrace.dll train --out ~/.local/share/secrettrace --model ~/.local/share/secrettrace/bank-monitor-m5-03-i50.hmm.json --until c-20261217T214724Z-32f42c74
dotnet ~/.local/lib/secrettrace/secrettrace.dll score --out ~/.local/share/secrettrace --model ~/.local/share/secrettrace/bank-monitor-m5-03-i50.hmm.json --capture ID
```

Before `symbols`, the 13 version-1 symbol files were deleted by name, after a count-only check that every line was version 1 and
every capture file was present. Claude did not read the observation or symbol files itself. Local scripts read them and printed only
counts (per symbol kind, window, transport and IP version) and whether pseudonyms matched, never a pseudonym.

Expected result: symbol totals equal to M5-02; about 48 held-out windows; every probe below the threshold.

Actual sanitized output:

- Tests: 148 of 148 passed.
- `symbols`: 12 sequences for each hour, 1 for the 30 s test capture; nothing left out. Totals equal M5-02: 77,491 training symbols,
  then 8,633, 8,298, 11,685 and 10,773.
- `Trained on 9 captures, 97 sequences, 77491 symbols: 50 iterations, not converged, average log-likelihood per symbol -2.4021 before
  the floor.` 1.6 s. The model is owner-only, 27,042 bytes.

| Hour | Windows | Lowest | Median | Highest |
|---|---|---|---|---|
| 8 (in training) | 12 | -2.8271 | -2.3689 | -2.2126 |
| 9 (held out) | 12 | -4.8690 | -2.5480 | -2.2559 |
| 10 (held out) | 12 | -2.5071 | -2.4358 | -2.1907 |
| 11 (held out) | 12 | -2.5388 | -2.3895 | -1.9601 |
| 12 (held out) | 12 | -2.6792 | -2.3928 | -2.1674 |

All 48 held-out windows have at least 50 symbols (425 to 3,181, median 619). Minimum -4.8690, 5th percentile -3.6709, 25th -2.4786,
median -2.4329, 75th -2.3365, maximum -1.9601.

**Threshold by the fixed rule: -3.6709.** Two held-out windows score below it, hour 9 windows 11 (-4.8690) and 12 (-4.1867); window 9
is the threshold itself. No window of hour 8 is below it.

Negative control and result: the probes score -12.3884, -9.6676 and -11.0349, all below the threshold by about 6 or more.

Stability (the threshold set from three hours, applied to the fourth):

| Hour left out | Threshold | Its windows below |
|---|---|---|
| 9 | -2.5388 | 6 of 12 |
| 10 | -4.1867 | 0 of 12 |
| 11 | -4.1867 | 0 of 12 |
| 12 | -4.1867 | 0 of 12 |

The threshold is not stable: it is decided by hour 9 alone.

**Cause: a SecretTrace defect, not unusual traffic.** In hour 9, windows 9 to 12, SecretTrace gave BANK-MONITOR's own traffic the
direction `unknown`:
- Hour 9 has 195 TCP frames of unknown direction; the other 12 captures have none. All 195 are IPv6 and share one endpoint. That
  endpoint was not a local address when the capture started, and is BANK-MONITOR's own address in hours 10, 11 and 12.
- 780 frames (534 UDP, 195 TCP, 51 ICMP) of hour 9 are mislabelled this way: 172, 94, 338 and 176 in windows 9 to 12, none in windows
  1 to 8. The same check finds none in any other capture, so the training data is not affected.
- The code explains it: a capture reads the interface's addresses once, when it starts (`LibpcapAdapter`, `CaptureCommand`), and
  `DirectionResolver` never updates them. An address the machine gains later is not recognised as its own. BANK-MONITOR uses IPv6
  temporary addresses (`use_tempaddr` 2, preferred for at most 24 hours), so a new one is expected about once a day.

Without those four windows, the other 44 have a 5th percentile of -2.6377 and a minimum of -2.7315. This was worked out after seeing
the scores, so it describes the data and is not a threshold.

Correction to finding 2026-12-18-M5-02: it attributed hour 9's low score to its large share of unknown-direction traffic, described as
other devices'. 780 of those 2,498 frames were BANK-MONITOR's own. The rest, 1,718 (20 %), is in the range of the other hours.

Limitations and alternative explanations:
- The captures are from the old network. Neither the model nor any threshold from it applies to captures made after the Netgate 1100
  was installed (README revision 0.12).
- Four held-out hours from one night. Windows within an hour are not independent, so 48 windows are fewer than 48 separate samples.
- By definition about 5 % of ordinary windows fall at or below a 5th percentile: about one every 100 minutes of capture. That is too
  many to act on without a second criterion.
- The mislabelled frames fit the low windows exactly, but the windows were not scored again with corrected directions. An address
  that appeared and went away within one capture would not be found by this check.
- The low scores do show that the model notices a change in the traffic's labels within 5 minutes.
- Nothing here is an alert. README ST-016: a low score is not proof of intrusion.

Conclusion / status / next safe action: V-016 evaluation done; ST-016 stays PASS as an evaluation. The fixed rule gives -3.6709, but
Claude recommends not adopting it: it rests on mislabelled frames and on a network that no longer exists. Next, with the owner's OK:
fix the direction defect (test first, with a break), then record a new baseline on the new network in a separate trace folder.

Owner approval: acceptance of this finding is the owner's merge of its pull request.
