<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2027-01-01, from captures the owner ran on BANK-MONITOR and commands Claude ran there afterwards. AI-generated. -->
# Finding: M5-05 / V-016, V-013 first week of routine scoring on BANK-MONITOR
Date / operator / commit / environment / requirement IDs: 2026-12-24 06:06 to 2027-01-01 02:56 UTC. 43 captures run by the owner (edwest19)
by hand with sudo on BANK-MONITOR (Dell Inspiron 15-3567, FIOS-CCA-01, Kubuntu 26.04, .NET SDK 10.0.405), build published from `main` at
d513c82. Claude (Claude Opus 5.5), on the same machine, read session records, ran `symbols` and `score` without root, count-only scripts
and read system logs with addresses masked. Requirement IDs: ST-003, ST-008, ST-013, ST-015, ST-016.

Question and hypothesis: With the threshold adopted on 2026-12-24 (-3.7659, model `bank-monitor-netgate-i50.hmm.json`, finding
2026-12-24-M5-04), how often are ordinary windows flagged, and can each flag be explained? Does retention delete expired files live?

Approved scope and commands: owner decisions 2026-12-24 ("yes good use that number"; "yes please make 1 gb limit"). Each capture:

```
sudo /home/e/.dotnet/dotnet /home/e/.local/lib/secrettrace/secrettrace.dll capture --interface enp2s0 --key /home/e/.config/secrettrace/pseudonym.key --out /home/e/.local/share/secrettrace-netgate --duration 3600 --count 1000000 --max-output 1000000000
```

then `symbols` and `score --model ~/.local/share/secrettrace-netgate/bank-monitor-netgate-i50.hmm.json` on each.

Expected result: about 5% of windows below the threshold, each explainable; files over 7 days old deleted by later captures, nothing younger.

Actual sanitized output:
- 43 captures, privileges dropped, no errors, warnings or damaged frames, files owner-only. 40 ran the full hour. Three did not:
  - c-20261227T000732Z: 9,324 s. The laptop suspended at 00:27:50 and resumed at 02:03:21 UTC (system log); the duration timer does not
    count suspend (the monotonic clock, as in finding 2026-12-13-M3-02).
  - c-20261229T023154Z (1,404 s) and c-20261229T042521Z (806 s) stopped by the 1,000,000-frame cap, the largest SecretTrace accepts,
    with 6,277 and 10,806 frames dropped by libpcap.
- In 5 captures libpcap counted 1 to 8 more frames received than were delivered; parsed frames equal frames written and none were
  reported dropped, so these were most likely still in libpcap's buffer when the capture stopped.
- 501 windows scored; **12 below the threshold (2.4%)**:
  - 2 around the suspend: 26 symbols, -4.4643, just before it; 1,446 symbols, -3.8673, the reconnect after it.
  - 2 at the start of c-20261229T023154Z, quiet minutes before a download: -4.0415, -4.1287.
  - 8 quiet windows of 353 to 505 symbols: -3.7673 to -3.9145.
  - Described by counts, the flagged windows held BANK-MONITOR's own TCP with 2 to 6 peers and the usual broadcast and multicast; no
    unanswered connection attempts, no TCP between other devices, no new kind of traffic.
- Heavy hours (215,750 to 1,000,000 frames): each one download to BANK-MONITOR over IPv6 from one peer (94 to 99.5% of frames) on a
  well-known port, large frames in and small acknowledgements out. None flagged. System logs show no package update at those times.
- Every capture: no TCP between other devices; ARP from BANK-MONITOR and one other sender. From 2026-12-26 02:26, one other device sent
  about 1,100 ICMPv6 frames of 86 bytes an hour (neighbour-solicitation size) to addresses not BANK-MONITOR's, up from about 420; steady.
- Retention (ST-013): 81 files deleted by the start-up pruning of 19 captures, 3 files per expired capture: all 25 baseline hours and
  the 2 oldest routine hours. Checked by a count-only script: each capture deleted exactly the captures more than 7 days older than its
  own start, and no younger capture is missing. The model file was kept.

Negative control and result: the probes of finding 2026-12-24-M5-04 (-10.5 to -12.6). No deliberate anomaly was injected on the network.

Limitations and alternative explanations:
- 2.4% is below the 5% the rule was set for; the rule came from 10 quiet test hours, and routine hours include busier ones.
- Nothing abnormal was seen, but nothing abnormal was injected: this week shows the flag rate, not the detection rate.
- BANK-VAULT's internet traffic does not reach BANK-MONITOR; these scores say nothing about BANK-VAULT.
- The downloads' content is unknown; only their shape was seen.
- The baseline captures are gone; the model cannot be retrained from them.

Conclusion / status / next safe action: the adopted threshold flags about 1 window in 40, each explained by suspend or quiet traffic.
ST-013 live deletion: PASS. Claude recommends keeping -3.7659. Open owner decisions: the 1,000,000-frame cap, the excluded capture,
and a plan for retraining on a fresh baseline.

Owner approval: acceptance of this finding is the owner's merge of its pull request.
