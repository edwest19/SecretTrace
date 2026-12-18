<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-18, from captures the owner ran on BANK-MONITOR and commands Claude ran there afterwards. AI-generated. -->
# Finding: M5-02 / V-014, V-016 baseline on BANK-MONITOR, and training to convergence
Date / operator / commit / environment / requirement IDs: captures 2026-12-16 23:12 UTC to 2026-12-18 05:36 UTC; training and
scoring 2026-12-18 14:43 to 14:44 UTC. Each capture was run by the owner (edwest19) by hand with sudo on BANK-MONITOR (Dell Inspiron
15-3567, FIOS-CCA-01, Kubuntu 26.04.1, kernel 7.0.0-48, .NET SDK 10.0.405, libpcap 1.10.6; finding 2026-12-16-ST-001), build
published from `main` at 8097905 (later merges up to 7fe72a4 changed documents only). Claude (Claude Opus 5.5), in Claude Code on
the same machine, read each session record and file modes, ran `symbols` and a count-only tally after each capture, then ran
`train` and `score`. Requirement IDs: ST-014, ST-015, ST-016, ST-013, ST-003.

Question and hypothesis: On BANK-MONITOR's wired Ethernet, does a model trained on the first 8 baseline hours score the 4 later
hours clearly above the three fixed synthetic probes (ST-016)? Does training with `--iterations 10000` converge, and does it change
the scores compared with the default limit of 50 (finding 2026-12-15-M5-01: 50 iterations did not converge on win10dev)?
Hypothesis: held-out hours score above every probe; no numbers were predicted beforehand.

Approved scope and commands: baseline of about 12 one-hour captures (owner, 2026-12-16 "ok starting the first one-hour capture
now"); M5-02 plan approved by the owner 2026-12-18 ("yes plan approved, go ahead after hour 12"). The 30-second test capture of
2026-12-16 (c-20261216T230209Z-fd86b6b5, 145 symbols, finding 2026-12-16-M1-02) is in the training set: `train` has no option for
where training starts, and the owner chose to include it and note it (2026-12-17, "include it and note it").

```
sudo /home/e/.dotnet/dotnet /home/e/.local/lib/secrettrace/secrettrace.dll capture --interface enp2s0 --key /home/e/.config/secrettrace/pseudonym.key --out /home/e/.local/share/secrettrace --duration 3600 --count 1000000
dotnet ~/.local/lib/secrettrace/secrettrace.dll symbols --out ~/.local/share/secrettrace --capture ID
dotnet ~/.local/lib/secrettrace/secrettrace.dll train --out ~/.local/share/secrettrace --model ~/.local/share/secrettrace/bank-monitor-m5-02-i50.hmm.json --until c-20261217T214724Z-32f42c74
dotnet ~/.local/lib/secrettrace/secrettrace.dll train --out ~/.local/share/secrettrace --model ~/.local/share/secrettrace/bank-monitor-m5-02-i10000.hmm.json --until c-20261217T214724Z-32f42c74 --iterations 10000
dotnet ~/.local/lib/secrettrace/secrettrace.dll score --out ~/.local/share/secrettrace --model MODEL --capture ID
```

`score` was run for one training hour (8) and the four held-out hours (9 to 12), against each model. Claude never opened the
observation or symbol files: capture data is not sent to an AI service (CLAUDE.md). It read session records (counters only, through
an address mask) and ran a local script that prints only counts per (ipVersion, transport, direction, source port class,
destination port class).

Expected result: every capture stops by duration with nothing dropped; both trainings finish; held-out hours above every probe;
nothing printed but counts and scores.

Actual sanitized output:

Captures (every one: stopped by duration, libpcap dropped 0, interface dropped 0, 0 malformed, no errors or warnings, privileges
dropped, owner-only files `-rw------- e e`, every observation became a symbol, 1 sequence each). Durations by session record:
3600.04 to 3600.06 s.

| # | Capture | Observations | notIp | Unknown direction | Bytes | Used for |
|---|---|---|---|---|---|---|
| test | c-20261216T230209Z-fd86b6b5 | 145 | 12 | 15 | 54,798 | training (30 s, owner's choice) |
| 1 | c-20261216T231223Z-4a205e9d | 13,316 | 1,113 | 1,988 | 5,065,513 | training |
| 2 | c-20261217T002256Z-b689ea0a | 7,627 | 1,073 | 1,602 | 2,887,048 | training |
| 3 | c-20261217T015159Z-10501510 | 10,919 | 1,088 | 1,686 | 4,141,856 | training |
| 4 | c-20261217T035610Z-a5bcc495 | 10,422 | 1,321 | 2,713 | 3,942,990 | training |
| 5 | c-20261217T144623Z-c5a41951 | 9,499 | 1,184 | 2,175 | 3,598,570 | training |
| 6 | c-20261217T173416Z-fac762c9 | 8,354 | 1,097 | 1,879 | 3,164,859 | training |
| 7 | c-20261217T204234Z-b335aca9 | 8,445 | 1,128 | 2,062 | 3,199,254 | training |
| 8 | c-20261217T214724Z-32f42c74 | 8,764 | 1,235 | 2,011 | 3,317,095 | training (also scored) |
| 9 | c-20261218T005151Z-ecb73a7b | 8,633 | 1,036 | 2,498 | 3,275,850 | held out |
| 10 | c-20261218T021550Z-d6136831 | 8,298 | 1,006 | 1,582 | 3,148,045 | held out |
| 11 | c-20261218T032608Z-498f87eb | 11,685 | 1,025 | 2,010 | 4,445,491 | held out |
| 12 | c-20261218T043629Z-b80dc5b4 | 10,773 | 1,109 | 1,719 | 4,090,495 | held out |

By the counts, every hour is mostly BANK-MONITOR's own TCP to and from well-known ports (IPv6 more than IPv4), then own UDP to and
from well-known ports and outbound ICMP. Non-IP frames are steady at 1,006 to 1,321 an hour. Unknown direction (traffic between
other devices that reached this port: broadcast, multicast and non-IP) is 16 % to 29 % of each hour. Hours 4 and 11 hold a kind
the others barely have: IPv4 UDP of unknown direction from a dynamic to a registered port (635 and 293 frames). Every hour fits in
the default 10 MB output limit (largest 5.07 MB).

Training (both on 9 captures: the test capture and hours 1 to 8):
- Default limit: `Trained on 9 captures, 9 sequences, 77491 symbols: 50 iterations, not converged, average log-likelihood per symbol
  -2.4022 before the floor.` 1.58 s.
- `--iterations 10000`: `Trained on 9 captures, 9 sequences, 77491 symbols: 241 iterations, converged, average log-likelihood per
  symbol -2.4017 before the floor.` 7.46 s.

Both model files are owner-only (`-rw-------`), 27,028 and 26,965 bytes.

Scores (average natural-log likelihood per symbol; higher is more typical; one sequence per capture):

| Scored | Symbols | 50 iterations | 241 iterations (converged) |
|---|---|---|---|
| Hour 8 (in training) | 8,764 | -2.3855 | -2.3863 |
| Hour 9 (held out) | 8,633 | -2.9135 | -2.9132 |
| Hour 10 (held out) | 8,298 | -2.4077 | -2.4065 |
| Hour 11 (held out) | 11,685 | -2.3689 | -2.3652 |
| Hour 12 (held out) | 10,773 | -2.3456 | -2.3422 |
| Probe all-239 | 60 | -12.3884 | -12.3884 |
| Probe alternating-239-0 | 60 | -9.6943 | -9.6940 |
| Probe uniform-random | 60 | -11.0210 | -11.0243 |

Every command exited 0.

Negative control and result: the three synthetic probes score -9.69 to -12.39 against both models; the held-out hours score -2.34
to -2.91, at least 6.7 per symbol above the highest probe. The all-239 probe again scores ln(0.001/240) = -12.39, the floor. The
training hour scored within the range of the held-out hours, so holding out did not by itself lower the scores. Hour 9, the lowest,
also has the largest share of unknown-direction traffic (29 %).

Convergence: with this much data (77,491 symbols, against 2,311 on win10dev) Baum-Welch converged at 241 iterations. Going from 50
to 241 iterations raised the training log-likelihood per symbol by 0.0005 and moved every held-out score by at most 0.0037. On
this data the default limit of 50 gives practically the same model as training to convergence.

Limitations and alternative explanations:
- BANK-MONITOR's traffic never pauses for 60 s, so each hour is one sequence. There are only 4 held-out sequences, so this run
  compares the two models and the held-out hours with the probes; it cannot set a per-sequence threshold the way M5-01 did. M5-01's
  provisional threshold (5+ symbols, below -5) came from win10dev's very different traffic and is not tested here. A shorter split
  would need a README revision.
- A one-hour average hides short unusual stretches: a few minutes of new traffic inside an hour would barely move its score.
- One split of 12 hours from one machine over about 1.3 days, about half of it at night US Eastern. Nothing unusual was
  deliberately done during any hour, and what BANK-MONITOR was used for in each hour is not recorded.
- The 30-second test capture (0.2 % of training symbols) is in the training set by the owner's choice.
- Average log-likelihood here (-2.40) is much lower than on win10dev (-0.76) because BANK-MONITOR's traffic is far more varied;
  scores from the two machines are not comparable.
- Unknown-direction traffic is other devices' broadcast, multicast and non-IP frames that reached this switch port (README ST-004);
  which devices sent it is not known, because Claude saw no addresses.
- Nothing here is an alert. README ST-016: a low score is not proof of intrusion.

Conclusion / status / next safe action: V-016 run on BANK-MONITOR. Held-out hours score far above the probes with both models.
`--iterations 10000` converged at 241 iterations, its first run on real data (V-014), and changed the scores by less than 0.004 per
symbol. ST-014 and ST-016 PASS as evaluations; no threshold is set. Next: decide with the owner whether to score shorter windows
than one sequence per hour (a README change), and how to score new captures routinely.

Owner approval: the owner approved the M5-02 plan on 2026-12-18 in the project thread; acceptance of this finding is the owner's
merge of its pull request.
