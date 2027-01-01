<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12, at the owner's direction; updated 2026-12-13 (M4), 2026-12-15 (train --iterations) 2026-12-16 (BANK-MONITOR records and first capture) and 2026-12-18 (M5-02 on BANK-MONITOR; symbol contract version 2) and 2026-12-19 (M5-03, new network) 2026-12-20 (ARP) and 2027-01-01 (routine scoring). AI-generated. -->
# Project handoff

Read this first, before README.md and any work (CLAUDE.md). Update it at the end of every session. Newest entry first.

## Current state

Rewritten in full each session; dated history is in the session log below.

- **In progress:** routine monitoring. The owner captures hourly into `~/.local/share/secrettrace-netgate`; Claude runs `symbols` and
  `score` against `bank-monitor-netgate-i50.hmm.json` with the adopted threshold -3.7659. First week (43 captures, 501 windows, 12
  flagged, 2.4%, each explained): finding 2027-01-01-M5-05, branch `claude/routine-monitoring`.
- **Purpose (owner, 2026-12-19):** SecretTrace runs on BANK-MONITOR only, captures whatever it sees and scores it against a baseline, to
  notice something out of the ordinary. It cannot see BANK-VAULT's internet traffic, so a normal score never means BANK-VAULT is clean.
- **Milestones:** M0 to M4 are merged and approved. M5 code (ST-014 to ST-016) is merged (PR #16); M5 evaluations continue. The
  owner's merge of a milestone pull request is the owner's approval of that milestone (from 2026-12-13).
- **README:** revision 0.13 is approved (PR #26).
- **Network (owner's description, 2026-12-19; docs/NETWORK_TOPOLOGY.md):** the Verizon router has three wired connections: FIOS-STB-01
  (Dell XPS 8300 tower, Windows 10 Pro), BANK-MONITOR, and BANK-GATE (Netgate 1100, domain secretbank.home.arpa) with BANK-VAULT
  behind it. The WNDR4300 is removed. BANK-GATE's LAN uses a different subnet (owner, 2026-12-19). A 30 s capture on this network
  agreed with ST-004 (finding 2026-12-19-M1-03).
- **Machines:** BANK-MONITOR is the Dell Inspiron 15-3567 (FIOS-CCA-01, Kubuntu 26.04, wired `enp2s0`); Claude Code runs on it.
  BANK-VAULT is the Lenovo T460 (FIOS-CCB-01, Windows 10 Pro): never capture on it or on BANK-GATE. win10dev (Surface Laptop, WSL2) is
  the first run machine. The owner confirmed the host names on 2026-12-19.
- **BANK-MONITOR setup:** .NET SDK 10.0.405 in `~/.dotnet` (not on sudo's PATH), gh in `~/.local/bin`, program
  `~/.local/lib/secrettrace` (published from d513c82), old trace folder `~/.local/share/secrettrace`, new baseline folder
  `~/.local/share/secrettrace-netgate` (routine captures of the last 7 days and the model; the baseline hours are deleted),
  `~/.local/share/secrettrace-netgate-excluded` (the capture cut by the output cap), key
  `~/.config/secrettrace/pseudonym.key` (the owner should back it up). The owner runs captures as
  `sudo /home/e/.dotnet/dotnet /home/e/.local/lib/secrettrace/secrettrace.dll capture --interface enp2s0 ...`. Claude never opens
  observation or symbol files itself; it reads session records and output that is only counts or scores.
- **M5-03 (2026-12-19, finding 2026-12-19-M5-03):** the 13 captures of the old-network baseline now have version 2 symbol files, 12
  sequences an hour. Model `bank-monitor-m5-03-i50.hmm.json` (kept in the trace folder with the two M5-02 models). 48 held-out
  windows: median -2.4329, lowest -4.8690; probes -9.67 to -12.39. The rule fixed beforehand gives a threshold of -3.6709; Claude
  recommends not adopting it (next point).
- **Direction fix (PR #25):** a capture reads the machine's own addresses again, at most every 10 s. Seen live 2026-12-21 (router reset):
  new address recognised after about 7 s.
- **Old captures and models:** everything recorded before README 0.13 (schema 1, 240 symbols) is refused by the new version. It
  describes the old network, except the 30 s test of 2026-12-19, and expires with retention; model files stay.
- **win10dev:** 12 baseline captures and model `baseline-1.hmm.json` (finding 2026-12-15-M5-01). Its symbol files are version 1 and
  its baseline expires around 2026-12-22.
- **Tests and breaks:** 154 tests; 182 breaks, all seen failing in the clean run from 1a81543, 2026-12-20 (break-run.json).
- **Dependencies:** SecretTrace.Core and SecretTrace.Model take no packages; tests use MSTest 4.0.2; own minimal libpcap binding.
- **OPERATING.md** is approved (2026-12-14) but its claims table and `train` line are out of date (open decision 5).
- **Status per requirement:** docs/verification/coverage-matrix.md, "Requirement status". ST-007 is still NOT RUN live; ST-013 live deletion PASS (2027-01-01).

## Owner decisions

- 2026-12-24: threshold -3.7659 adopted for scoring new captures against `bank-monitor-netgate-i50.hmm.json` ("yes good use that
  number"), to be reviewed after a week of use; routine captures use `--max-output 1000000000` ("yes please make 1 gb limit").
- 2026-12-22: the baseline hour c-20261221T013355Z-20dbb67e, during which the owner reset the router (link down twice, new addresses at
  01:48:57 UTC), is trained on like the others: "we should train on that because it could happen". In it 1,539 TCP frames of BANK-MONITOR's
  new addresses had direction unknown for about 6 s, until the address was read again at 01:49:03.9 (direction fix, live).
- 2026-12-19: SecretTrace watches from BANK-MONITOR only; no BANK-GATE logging and no port mirroring. ARP plan approved ("yes i approve
  great job"), before a new baseline.
- 2026-12-19: plan for the direction fix approved ("yes approved"): addresses read again every 10 s, old ones kept.
- 2026-12-19: network changed: Netgate 1100 (BANK-GATE) in front of BANK-VAULT, WNDR4300 removed. Host names confirmed: BANK-VAULT
  FIOS-CCB-01, BANK-MONITOR FIOS-CCA-01, Dell XPS 8300 FIOS-STB-01. M5-03 and README 0.12 plan approved, including deletion of the 13
  version-1 symbol files.
- 2026-12-16: corrections to the 2026-12-12 entry below: BANK-MONITOR is the Dell Inspiron 15-3567 (FIOS-CCA-01, Kubuntu 26.04)
  and BANK-VAULT is the Lenovo T460 (FIOS-CCB-01, Windows 10 Pro). Capture runs on BANK-MONITOR; it may see and record
  pseudonymized metadata of all traffic it receives, BANK-VAULT's broadcasts included ("that is the idea"). Planned: a
  Netgate 1100 in front of BANK-VAULT with BANK-MONITOR on its router side; the WNDR4300 for now. The project says plainly
  that it is AI-generated by Claude and meant to be operated with the user's own AI assistant (README revision 0.10).
- 2026-12-12 (machine identities superseded 2026-12-16, above): the Dell is BANK-VAULT (hostname FIOS-CCC-01); the Lenovo T460
  is BANK-MONITOR (SecretBank's README has them reversed; fix during the SecretBank cleanup; by the 2026-12-16 correction,
  SecretBank's README may be right). The Netgear is an N750 WNDR4300 in access-point mode, not v2. This
  repository is standalone and replaces `SecretBank/tools/SecretTrace`.
- 2026-12-12: SecretTrace.Core takes no packages; own libpcap binding, no SharpPcap; MSTest 4.0.2.
- 2026-12-12: rolling 7-day retention that includes baseline captures (ST-013).
- 2026-12-13: a merged milestone PR is the owner's approval of that milestone.
- 2026-12-13: drop link type 101; raw IP is 12 (README revision 0.5).
- 2026-12-13: copy SecretModel's HMM core into SecretTrace (new SecretTrace.Model), tailored to network data; M4 plan
  approved: symbol contract version 1 (240 symbols), 60 s sequence split, `secrettrace symbols` (README revision 0.6).
- 2026-12-13: M5 plan approved (train, emission floor, score with probes, held-out evaluation); model files kept by
  retention ("keep for now"); the owner collects about 10 one-hour baseline captures over 3 days, with `symbols` on each.
- 2026-12-13: keep the monotonic duration timer; on win10dev a 1-hour capture runs about 62.5 real minutes because WSL's
  monotonic clock is slow there (docs/findings/2026-12-13-M3-02-baseline-and-wsl-clock-drift.md).

## Open owner decisions

1. M5: whether to keep 50 iterations; review the adopted threshold -3.7659 after a week of routine scoring (from 2026-12-24).
2. Symbol contract details the owner may want to change: the wire-length bins (100, 300, 1000 bytes, chosen
   without real data) and leaving out observations with no wire length.
3. ST-009 review items not yet decided: D2 (a test lane against the real libpcap, which needs a new native call,
   `pcap_open_offline`), I2 (a committed prompt per milestone), I5 (status lines on background docs), P1 (an M2 finding
   and approval record), P3 (the empty approval lines in the ST-004, ST-012 and ST-009 findings), P5 (SDK pinning).
4. docs/MANIFESTO.md still says "SecretModel learns"; it is background and the owner's text, so it is left as is.
5. Update OPERATING.md's claims table (lines on `train`/`score` and ST-016) now that a real-data run exists, and its `train`
   command line (section 5) for `--iterations` (left unchanged on 2026-12-15; the owner did not choose).
6. CLAUDE.md "Before any work" step 4 names requirement IDs ST-001 to ST-013, but the README now has ST-014 to ST-016
   (found 2026-12-15). The owner chose to leave CLAUDE.md as is for now (2026-12-15); on 2026-12-16 only its capture rule was
   corrected, with the machine records. Its "Machines and data" section still describes a run machine Claude cannot see,
   which is not true on BANK-MONITOR.
7. Findings before 2026-12-16 (M0-01, ST-001, ST-009) name the machines the old way; they are dated history and left as written.

## Blockers

- None.
8. Frame cap: two downloads reached `--count` 1,000,000, the largest allowed, ending captures after 13 and 23 minutes. Allow more
   (code and README change)?
9. The capture cut by the output cap (c-20261222T050605Z) is kept in `~/.local/share/secrettrace-netgate-excluded`, outside retention.
   Keep or delete it?
10. Retraining: the baseline hours are gone. A new model needs a fresh baseline in its own folder and a plan first.

## Next safe action

The owner keeps capturing; Claude checks each session record, runs `symbols` and `score`, and reports flagged windows by counts. Keep the
laptop from sleeping during captures. Do not run `train` in the routine folder without a plan: it reads every symbol file there.

Still worth doing: the ST-007 live run.

## Session log

### 2026-12-24 to 2027-01-01, Claude (Claude Opus 5.5), BANK-MONITOR, routine scoring

- Owner adopted -3.7659 and the 1 GB output cap (2026-12-24) and ran 43 captures. Claude checked each by counts, scored it, and traced
  the flags to a suspend and quiet windows, and the heavy hours to single downloads (finding 2027-01-01-M5-05). Retention deleted 81
  files, each past 7 days (ST-013 live). No code, sudo or network change.

### 2026-12-20 to 2026-12-24, Claude (Claude Opus 5.5), BANK-MONITOR, new baseline

- Owner ran 26 one-hour captures; Claude ran `symbols` on each and count-only checks. The router reset hour showed the direction fix
  working live. With the owner's OK: the capture cut by the output cap moved aside, model trained on 15 hours, 10 hours scored, threshold
  -3.7659 by the fixed rule (finding 2026-12-24-M5-04). No code, sudo or network change.

### 2026-12-20, Claude (Claude Opus 5.5), BANK-MONITOR, ARP live

- Owner merged PR #26 (main d513c82). Claude ran 154 of 154 tests, published, and checked the owner's 30 s capture by counts: 9 ARP
  frames, own pseudonym the same as in IPv4, 215 symbols (finding 2026-12-20-M1-04). No code or network change.

### 2026-12-19, Claude (Claude Opus 5.5), BANK-MONITOR, ARP

- Owner merged PR #25 (main 2f55a39); Claude published it. The owner ran a 30 s capture on the new network (finding 2026-12-19-M1-03),
  chose to watch from BANK-MONITOR only, and approved recording ARP. Tests changed first (22 failed), then the code; 154 of 154 tests
  pass; 7 new breaks. No network change.
- The full break run from 83706af caught 181 of 182: ITER-d showed that the iteration-limit test had lost its effect with 288 symbols.
  Claude fixed the test (1a81543; no production code changed) and repeated the full run: 182 of 182 (2026-12-20 01:23 UTC).

### 2026-12-19, Claude (Claude Opus 5.5), BANK-MONITOR, direction fix

- Owner merged PR #24 (main dfa03bc) and approved the plan. Claude wrote four tests (all failed), then the fix, with 6 breaks; 152 of 152
  tests pass. Measured here without root: listing the interfaces takes about 0.2 ms (median of 300, slowest 40 ms). Full break run from
  ece3ab3 in three parallel parts. No capture, sudo or network change; nothing published.

### 2026-12-19, Claude (Claude Opus 5.5), BANK-MONITOR, M5-03 and the new network

- Owner merged PR #23 (main dd4bc3e), described the new network, confirmed the host names and approved the plan. Claude checked `enp2s0`
  and the routes (addresses masked), ran 148 of 148 tests, published, deleted the 13 version-1 symbol files by name, ran `symbols`,
  `train` and `score`, and applied the threshold rule fixed in the plan. Count-only scripts traced hour 9's low scores to the direction
  defect. Finding 2026-12-19-M5-03; README 0.12 drafted. No code changed; no capture, sudo or network change.

### 2026-12-18, Claude (Claude Opus 5.5), BANK-MONITOR, symbol contract version 2

- Owner merged PR #22 (main 85ad4b3) and approved the plan for 5-minute windows. Claude wrote the test first (it failed: 2
  sequences instead of 3), then the change; 148 of 148 tests pass; WIN-a to WIN-d each made only the new or reader test fail
  (subset run). README 0.11, schema "Symbol contract version 2", ARCHITECTURE and PACKET_CAPTURE pointers. Committed locally
  with the owner's OK (5825f38); full break run on BANK-MONITOR.

### 2026-12-16 to 2026-12-18, Claude (Claude Opus 5.5), BANK-MONITOR, baseline and M5-02

- Owner merged PR #21 (main 7fe72a4) and ran 12 one-hour captures with sudo; after each, Claude read the session record (masked)
  and file modes, ran `symbols` and a count-only tally, and never opened capture data. The owner chose to include the 30 s test
  capture in training and note it, and approved the M5-02 plan. Claude ran `train` (50 and 10,000 iterations) and `score` on hour 8
  and hours 9 to 12. Finding 2026-12-18-M5-02; ST-014, ST-015 and ST-016 status notes updated. No code changed.

### 2026-12-16, Claude (Claude Opus 5.5), BANK-MONITOR, probe and first capture

- Owner merged PR #20 (main 8097905, README 0.10) and approved the probe and setup. Claude ran the probe (addresses masked before
  Claude saw them), 147 of 147 tests, publish, `interfaces` and `keygen` (a second `keygen` refused). The owner ran a 30 s capture
  with sudo; Claude read the session record and file modes, ran `symbols` and a count-only tally, and never opened capture data.
  Findings 2026-12-16-ST-001 and 2026-12-16-M1-02.

### 2026-12-16, Claude (Claude Opus 5.5), BANK-MONITOR (kubuntu-laptop), machine records

- Owner merged PR #19 (main e237420). The owner then tried the win10dev commands on this laptop: no trace data here, and `dotnet`
  is not on the shell's PATH. Claude found the laptop is a Dell (Inspiron 15-3567) and stopped before any capture; the owner
  then said it is BANK-MONITOR (FIOS-CCA-01) and BANK-VAULT is the Lenovo T460 (FIOS-CCB-01), approved correcting the records,
  accepted that BANK-MONITOR sees and records others' traffic, and asked that the project say it is generated by Claude.
- README 0.10 drafted; NETWORK_TOPOLOGY, NETWORK_VISIBILITY, PRIVACY, LINUX_ENVIRONMENT, MANIFESTO (one sentence), OPERATING.md
  (one line) and CLAUDE.md (capture rule) corrected. No capture, sudo or network change.

### 2026-12-15 to 2026-12-16, Claude (Claude Opus 5.5), kubuntu-laptop, `train --iterations`

- First session on kubuntu-laptop (the owner's Kubuntu 26.04 laptop; the owner named it): with the owner's OK, cloned the repository and installed .NET SDK 10.0.405 in user space (no
  sudo). 146 of 146 tests passed on `main` at 2107ca5.
- Owner approved the plan (default 50, cap 10,000). Wrote the test first and saw it fail; added the option; 147 of 147 pass. Four
  breaks, each seen failing in an uncommitted run of those four. README 0.9 drafted, unapproved until the merge. With the
  owner's OK: committed ffded74; full break run from it (165 of 165, 2026-12-16); installed gh 2.107.0 in `~/.local/bin` (no
  sudo, checksum checked; the owner logged it in and git uses it for github.com); pushed and opened the pull request. Nothing run
  on win10dev. The owner named the laptop kubuntu-laptop and chose to leave CLAUDE.md as is for now.

### 2026-12-15, Claude (Claude Opus 5.5), cloud workspace, M5 evaluation

- Owner pasted captures 2 to 12 and ran the first evaluation on win10dev: train on 8 hours, score 4 held-out hours and one training
  hour. Recorded in finding 2026-12-15-M5-01; ST-014 to ST-016 rows updated. The one low-scoring held-out sequence is the only TCP
  in the data; its source is not recorded. Nothing run in the cloud workspace but the tests.

### 2026-12-14, Claude (Claude Opus 5.5), cloud workspace, OPERATING.md

- Studied SecretPrinter's docs/operating.md, its README section for AI reviewers, and its git-ignored session handoffs (not
  in the repository, not seen). Owner chose one plain-Markdown OPERATING.md for people and AIs over a separate AI-only file.
  Wrote it from the owner's draft; every command is one recorded in a finding; untested steps are marked. No code changed;
  nothing run on win10dev (a baseline capture was running there).

### 2026-12-13, Claude (Claude Opus 5.5), cloud workspace, M5 code

- Owner approved the M5 plan. Built `train` (with the emission floor) and `score` (with three fixed probes), a strict symbol
  line reader, README 0.7 (ST-014 to ST-016), schema and capture docs. A test caught that the reader threw on a string where a
  number belongs; fixed and covered by SYMR-d. 146 tests pass in the cloud workspace; nothing run on win10dev.

### 2026-12-13, Claude (Claude Opus 5.5), cloud workspace, M4 on win10dev

- Owner merged PR #14 (M4, README 0.6) at 22:00 UTC, then on win10dev pulled 6bd47cd, ran 136 of 136 tests, republished and ran
  `symbols` on baseline capture 1: 1 sequence, 615 symbols, 0 left out (finding 2026-12-13-M4-01).

### 2026-12-13, Claude (Claude Opus 5.5), cloud workspace, M4

- Owner chose to copy SecretModel's HMM core (card) and approved the M4 plan. Built SecretTrace.Model (symbol contract
  version 1, sequence split, copied HMM core with its golden tests and provenance), the `symbols` command, README 0.6,
  ARCHITECTURE and OBSERVATION_SCHEMA updates. The matrix check could not see test classes with digits in their names
  (SplitMix64Tests); its pattern is fixed and covered by break VER-d. 136 tests pass in the cloud workspace and all 145 breaks failed as
  expected from clean commit d4bfd64; nothing run on win10dev.

### 2026-12-13, Claude (Claude Opus 5.5), cloud workspace, ST-004

- Owner ran a controlled Windows-only check: five Windows HTTPS requests during a 30 s capture, no TCP on WSL's eth0. ST-004
  PASS on win10dev (finding 2026-12-13-ST-004-windows-host-check.md).

### 2026-12-13, Claude (Claude Opus 5.5), cloud workspace, baseline capture 1

- Owner ran the first 1-hour baseline on win10dev (615 observations, 0 dropped). It ran 148.6 s long; owner-run clock checks
  showed WSL's monotonic clock about 4.5% slow. Owner chose to document it, not change the code. Finding M3-02.

### 2026-12-13, Claude (Claude Opus 5.5), cloud workspace, ST-009 acceptance

- Owner approved and merged PR #10 (main 99d2fe7) and accepted ST-009 as PASS at 17:54 UTC. Recorded in the review's
  approval line, the coverage matrix and this handoff.

### 2026-12-13, Claude (Claude Opus 5.5), cloud workspace, ST-009 follow-up

- Started from the old CLAUDE.md ("Read CLAUDE.md and begin"). It sent the session to prompts/02, the finished M0 prompt
  (review item I1); the session read it, did not repeat discovery, and went on to this handoff and the owner's
  next-session prompt.
- Owner switched win10dev to `main` (3669108): 82 of 82 passed.
- Owner approved the plan and dropping link type 101. Fixed D1 (README revision 0.5, `LinkTypes.Raw` = 12), added status
  rows for ST-001, ST-009 and ST-011 and a test that every README requirement has one (P2), caught file errors in
  `prune` with a fixed message (the known M3 gap), merged the review's draft CLAUDE.md (the owner's copy) with this session's additions (I1, I3, I4, I7, I8, I9), and rewrote this section (I6).
  4 tests and 4 breaks added; 86 of 86 pass in the cloud workspace (SDK 10.0.405).

### 2026-12-13, Claude (Claude Opus 5.5), cloud workspace, M3 approval

- PR #7 merged by the owner 01:57 UTC. Owner ran the live checks on win10dev (docs/findings/2026-12-13-M3-01-live-output-cap-and-prune.md):
  output cap PASS, prune as owner PASS, prune under sudo refused. Owner approved M3 and session record v2 at 02:05 UTC, and said a
  merged milestone PR counts as approval from now on. Recorded as README revision 0.4.

### 2026-12-12, Claude (Claude Opus 5.5), cloud workspace, M3

- Owner approved the M3 plan and chose a rolling 7-day retention window that includes baseline captures.
- Added the output cap (`--max-output`, 10,000,000 bytes default, 1,000,000,000 cap), session record v2, retention (`prune`, and
  pruning before each capture), and a 1,000,000-frame soak test (flat memory, byte-identical output).
- ST-012 reviewed by a separate Claude agent (docs/findings/2026-12-12-ST-012-runtime-review.md); its privilege concern fixed.
- 82 of 82 tests pass. Nothing pushed yet; nothing run on win10dev yet.

### 2026-12-12, Claude (Claude Opus 5.5), cloud workspace, M1

- Owner approved the M1 plan, chose an own minimal libpcap binding, installed tcpdump/libpcap and ran the tcpdump
  visibility experiment (docs/findings/2026-12-12-ST-004-visibility-experiment.md).
- Added SecretTrace.Capture (libpcap binding, interface selection, limits, privilege drop after opening, key and
  owner-only files, session record) and SecretTrace.Cli (`interfaces`, `keygen`, `capture`). Session record v1 in
  docs/OBSERVATION_SCHEMA.md (proposed). README "Proposed stack" line records the adapter decision.
- Owner merged PR #5 and approved M1, the README stack line and session record v1 (2026-12-12 23:12 UTC).
- Pushed 61fe709 and a169039 with owner approval (no PR). Owner ran the live checks on win10dev: V-002 pass, permission
  failure pass, files owner-only, root given up; 30 s captures ran 47 to 49 s. Fixed with pcap_breakloop; 71 tests, 85 breaks.
  Owner reran on d27c291: quiet 10 s capture ended at 10.05 s; Ctrl+C stopped a waiting capture.

### 2026-12-12, Claude (Claude Opus 5.5), cloud workspace "Secret projects (.NET SDK)"

- Installed .NET SDK 10.0.405 in user space; `dotnet test SecretTrace.slnx -c Release` built clean, 34 passed.
- Breaks: 31 of 32 on first run; PRIV-g's edit didn't compile (CS0649 as error), fixed the break only; rerun 32 of 32.
- Updated coverage-matrix.md and docs/verification/README.md. Nothing committed or pushed yet (waiting for owner).

### 2026-12-12, Claude (Claude Opus 5.5), cloud workspace, read-only

- Read every file in SecretTrace and the READMEs of SecretBank (9b1c072), SecretModel (764c395) and SecretPrinter (ef8f3f2).
- Drafted the README review finding, this handoff and `prompts/02_CLAUDE_DISCOVERY.md`.
- Owner resolved review items A1 to A3, deferred A4 to M4, and accepted gaps B1 to B13. Drafted README rev 0.2 from them; updated docs/LINUX_ENVIRONMENT.md to name win10dev.
- Ran nothing on any owner machine.
