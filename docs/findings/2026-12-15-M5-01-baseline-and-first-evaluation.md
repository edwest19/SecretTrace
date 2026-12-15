<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-15, from output the owner ran on win10dev and pasted into the project thread. AI-generated. -->
# Finding: M5-01 / V-016 baseline captures 2 to 12 and the first evaluation on real data (win10dev)
Date / operator / commit / environment / requirement IDs: captures 2026-12-14 01:44 UTC to 2026-12-15 04:05 UTC, pasted 2026-12-15
06:17 UTC; evaluation pasted 06:23 UTC. All commands run by the owner (edwest19) by hand on win10dev (Windows 10 build 19045,
Ubuntu 24.04.5 under WSL2, .NET SDK 10.0.116). Captures ran on the build the owner had published (main 6bd47cd or later); the evaluation on `main` at c12a86d (146 of 146
tests passed there first). Recorded by Claude (Claude Opus 5.5), which saw only the pasted text. Requirement IDs: ST-016, ST-014,
ST-015, ST-013, ST-003.

Question and hypothesis: Does a model trained on the earlier baseline hours score later hours, which it never saw, clearly above the
three fixed synthetic probes? Which held-out sequences score low, and what threshold would that suggest? Hypothesis (M5 plan,
2026-12-13, and README ST-016): held-out typical sequences score above every probe. No numbers were predicted beforehand.

Approved scope and commands: the M5 plan (owner approval 2026-12-13 22:14 UTC) asked for about 10 one-hour captures over 3 days
with `symbols` on each. No sudo except each capture.

```
sudo dotnet ~/.local/lib/secrettrace/secrettrace.dll capture --interface eth0 --key ~/.config/secrettrace/pseudonym.key --out ~/.local/share/secrettrace --duration 3600 --count 1000000
dotnet ~/.local/lib/secrettrace/secrettrace.dll symbols --out ~/.local/share/secrettrace --capture ID
```

Evaluation (sent 2026-12-15 06:19 UTC): pull, test and publish; delete the symbol files of the two 30-second test captures
(c-20261214T013127Z-88c8cb9c, c-20261214T013735Z-ef87b5d7); then

```
dotnet ~/.local/lib/secrettrace/secrettrace.dll train --out ~/.local/share/secrettrace --model ~/.local/share/secrettrace/baseline-1.hmm.json --until c-20261214T205736Z-33557cb5
dotnet ~/.local/lib/secrettrace/secrettrace.dll score --out ~/.local/share/secrettrace --model ~/.local/share/secrettrace/baseline-1.hmm.json --capture ID
```

for one training capture (c-20261214T194305Z-a9e54c5b) and the four later ones.

Expected result: held-out typical sequences above every probe; no errors; nothing printed but counts and scores.

Actual sanitized output:

Captures (every one: stopped by duration, libpcap dropped 0, interface dropped 0, no errors or warnings, privileges dropped, every
observation became a symbol). Capture 1 is in docs/findings/2026-12-13-M3-02-baseline-and-wsl-clock-drift.md.

| # | Capture | Observations | notIp | Sequences | Used for |
|---|---|---|---|---|---|
| 1 | c-20261213T180756Z-7e82996e | 615 | 256 | 1 | training |
| 2 | c-20261214T014450Z-8f9122d6 | 718 | 354 | 1 | training |
| 3 | c-20261214T035256Z-26436e10 | 174 | 12 | 15 | training |
| 4 | c-20261214T045429Z-4b366818 | 143 | 4 | 14 | training |
| 5 | c-20261214T134756Z-3b598aa8 | 211 | 8 | 25 | training |
| 6 | c-20261214T184106Z-5fcdcb21 | 151 | 8 | 17 | training |
| 7 | c-20261214T194305Z-a9e54c5b | 144 | 4 | 13 | training (also scored) |
| 8 | c-20261214T205736Z-33557cb5 | 155 | 8 | 11 | training |
| 9 | c-20261214T224424Z-d93319c6 | 194 | 10 | 18 | held out |
| 10 | c-20261215T001925Z-293a5589 | 146 | 8 | 14 | held out |
| 11 | c-20261215T012855Z-171596ba | 145 | 8 | 11 | held out |
| 12 | c-20261215T030533Z-f571d9a7 | 143 | 4 | 11 | held out |

By the counts the owner pasted, the traffic is mostly UDP with unknown direction to a registered port (127 to 168 an hour), a few
ICMP and non-IP frames, and a handful of UDP to and from well-known and dynamic ports. Capture 9 is the only one with TCP (10 out
to a well-known port, 8 in to a dynamic port). Captures 1 and 2 carry most of the non-IP frames (256 and 354). Captures 2 to 12
each lasted 3600.06 to 3600.16 s by their session records.

Training: `Trained on 8 captures, 97 sequences, 2311 symbols: 50 iterations, not converged, average log-likelihood per symbol
-0.7614 before the floor.`

Scores (average natural-log likelihood per symbol; higher is more typical):

| Scored | Sequences | Symbols | Lowest | Median | Highest |
|---|---|---|---|---|---|
| Capture 7 (in training) | 13 | 144 | -4.6384 | -1.5732 | -0.1119 |
| Capture 9 (held out) | 18 | 194 | -10.6029 | -1.8122 | -0.1119 |
| Capture 10 (held out) | 14 | 146 | -5.9063 | -0.9344 | -0.1119 |
| Capture 11 (held out) | 11 | 145 | -5.9063 | -0.7272 | -0.1119 |
| Capture 12 (held out) | 11 | 143 | -5.9063 | -0.9003 | -0.1119 |
| Probe all-239 | 1 | 60 | -12.3884 | | |
| Probe alternating-239-0 | 1 | 60 | -12.3884 | | |
| Probe uniform-random | 1 | 60 | -11.6254 | | |

Held out in all: 54 sequences, 628 symbols. The 31 held-out sequences of 5 symbols or more score -0.1119 to -1.4196, except one:
capture 9, sequence 17 (24 symbols), -10.6029. The 23 shorter sequences (1 to 4 symbols) score -0.7390 to -6.0642: every
1-symbol sequence scores either -2.2048 or -5.9063, and the 2-symbol sequence -6.0642.

The owner, asked what ran in WSL during capture 9 (2026-12-14 22:44 to 23:44 UTC): "i was doing dotnet command to run the
capture." Which program made the TCP connections is not recorded.

Negative control and result: the three synthetic probes (fixed sequences, never captured) score -11.6 to -12.4, close to
ln(0.001/240) = -12.39, the score of a symbol the model gives only its floor (worked out after the run). That is far below every held-out sequence of 5 or more symbols except capture 9 sequence 17. The training capture scored in the
same range as the held-out ones, so holding out did not by itself lower the scores.

Limitations and alternative explanations:
- One split of 12 hours from one machine over about 2.5 days; the held-out hours are all late-evening to night, US Eastern.
- Training stopped at the 50-iteration limit without converging; a longer run could give somewhat different scores.
- The training hours contain no TCP at all, so any TCP sequence is new to the model and should score low. The low score of capture
  9 sequence 17 matches that; it is not evidence of anything harmful. Its source is not known: the owner was running dotnet
  commands at the time, but `capture` and `symbols` themselves make no network connections, and the capture does not record
  programs.
- Scores of very short sequences depend mostly on which single symbol they hold, so they spread widely without meaning much.
- Captures 1 and 2 differ from the rest (many more non-IP frames); the model learned from both kinds.
- The WSL clock drift seen on 2026-12-13 (finding M3-02) did not show in captures 2 to 12, which each ran 3600.1 s. Why is not
  known.
- Nothing here is an alert. README ST-016: a low score is not proof of intrusion.

Conclusion / status / next safe action: V-016 run once on real data. Held-out typical sequences score far above the probes, and the
one held-out sequence near probe level is the only TCP in the data, which the model had never seen. Provisional threshold, from
this split only: flag a sequence of 5 or more symbols whose score is below -5. (The 5th percentile of all 54 held-out
sequences is -5.9063, set by 1-symbol sequences; among sequences of 5 or more symbols, the lowest besides the outlier is -1.4196.)
ST-016 PASS as an evaluation; the threshold is not a detector. Next: decide with the owner whether to train again with more
iterations, on all 12 hours, or with some TCP traffic in the baseline, and how to score a new capture routinely.

Owner approval: the owner asked for this finding on 2026-12-15 at 06:31 UTC in the project thread; acceptance is the owner's merge of
its pull request.
