<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-24, from captures the owner ran on BANK-MONITOR and commands Claude ran there afterwards. AI-generated. -->
# Finding: M5-04 / V-016 baseline on the new network (ARP recorded) and a threshold
Date / operator / commit / environment / requirement IDs: 2026-12-24. 26 one-hour captures, 2026-12-20 01:51 to 2026-12-24 03:16 UTC, run
by the owner (edwest19) by hand with sudo on BANK-MONITOR (Dell Inspiron 15-3567, FIOS-CCA-01, Kubuntu 26.04, .NET SDK 10.0.405), build
published from `main` at d513c82. Claude (Claude Opus 5.5), on the same machine, read session records, ran count-only scripts, `symbols`,
`train` and `score`. Requirement IDs: ST-011, ST-013, ST-014, ST-015, ST-016.

Question and hypothesis: Does a baseline of the new network give a threshold that is stable and far above the probes?

Approved scope and commands: plan approved by the owner 2026-12-24 ("yes i approve the plan please proceed"), fixed before any score was
computed: train on the first hours in time order and test on the last 10; set aside the capture stopped by the output cap; 50 iterations;
threshold = 5th percentile (nearest rank) of test windows with at least 50 symbols; all probes must be below it; recompute it with each
test hour left out. The owner decided on 2026-12-22 to train on the hour with the router reset. Each capture:

```
sudo /home/e/.dotnet/dotnet /home/e/.local/lib/secrettrace/secrettrace.dll capture --interface enp2s0 --key /home/e/.config/secrettrace/pseudonym.key --out /home/e/.local/share/secrettrace-netgate --duration 3600 --count 1000000 --max-output 100000000
```

Then, without root: `symbols` on each; `train --out ~/.local/share/secrettrace-netgate --model .../bank-monitor-netgate-i50.hmm.json --until
c-20261222T154042Z-35bb8c7d`; `score` on each of the 10 test hours and, for comparison, the 15 training hours.

Expected result: test windows above the probes, a threshold that moves little when one hour is left out.

Actual sanitized output:
- Captures: 25 ran the full hour (3600.0 to 3600.1 s). Privileges dropped, no errors or warnings, no damaged frames, files owner-only.
  Frames per hour 3,519 to 61,591, except 246,514 at 2026-12-22 03:22 (3,183 dropped by libpcap).
- c-20261222T050605Z-22e8652b stopped by the 100 MB output cap after 194 s (259,806 frames, 1,704 dropped; 99.9% of TCP with one peer).
  It was moved, not deleted, to `~/.local/share/secrettrace-netgate-excluded`.
- System logs (not capture data): at 03:35 UTC on 2026-12-22 the owner ran `apt-get update` and installed `nautilus-dropbox`, after
  which Dropbox logged. The heavy hour and the cap are probably updates and Dropbox's first sync.
- 2026-12-21 01:33 (router reset by the owner): link down twice; new IPv4 and IPv6 addresses at 01:48:57; 1,539 TCP frames of those new
  addresses had direction `unknown` until 01:49:03.9, about 7 s, when the address was read again. Every one of them involved
  BANK-MONITOR's new addresses; none was between other devices. This is the direction fix (PR #25) seen working live. 8 ARP senders that hour, 2 in others.
- Every hour: no TCP between other devices; ARP from BANK-MONITOR and one other sender (3 or 4 in two hours). From 2026-12-22 15:40,
  ICMPv6 rose from about 700 to about 1,100 frames an hour, steady since; cause not known.
- Training: `Trained on 15 captures, 180 sequences, 487820 symbols: 50 iterations, not converged, average log-likelihood per symbol -1.6450
  before the floor.` (9 s). The 03:22 hour is 246,514 of those symbols.
- Test, 10 hours, 120 windows, all with at least 50 symbols: median -3.4003, lowest -3.9528, highest -0.9291; hour medians -3.21 to -3.57.
- **Threshold by the fixed rule: -3.7659** (rank 6 of 120). Probes: all-239 -12.5707, alternating-239-0 -10.5355, uniform-random -10.9904,
  all far below. 5 test windows are below it, in 5 different hours.
- Leave one hour out: thresholds -3.6957 to -3.7659; flagged in the left-out hour: 3, 0, 1, 1, 1, 0, 0, 0, 1, 1 of 12 (8 of 120 in all).
- Training hours scored against the model: window median -2.5370, 7 of 180 below the threshold; the 03:22 hour median -2.1979; the
  quietest hours lowest (3,519 frames: -3.5389).

Negative control and result: the three probes, as above.

Limitations and alternative explanations:
- Test hours score about 0.9 lower than training hours. Two explanations fit and the data does not separate them: quiet hours score
  lower in general (all test hours are quiet, 5,453 to 10,214 frames), and the network changed around 2026-12-22 (Dropbox installed,
  more ICMPv6). The one training hour after the change scores like the test hours (-3.2589).
- The 03:22 hour is half the training symbols. The model fits it best; it did not stop ordinary hours from scoring well.
- By design about 5% of normal windows fall below the threshold: on this data roughly one five-minute window in every two hours.
- 50 iterations did not converge (as in M5-02, where more iterations changed scores by less than 0.004).
- BANK-VAULT's internet traffic is not visible to BANK-MONITOR; a window above the threshold does not mean BANK-VAULT is clean.
- The 100 MB output cap cut a capture after 3 minutes during a large download.

Conclusion / status / next safe action: V-016 evaluation on the new network done; ST-016 stays PASS as an evaluation. The fixed rule gives
-3.7659; it is stable and all probes are far below it. Claude recommends adopting it provisionally for scoring new captures, reviewed
after a week of use, with the owner's decision.

Owner approval: acceptance of this finding is the owner's merge of its pull request.
