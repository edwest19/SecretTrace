<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated. -->
# Verification records

- [coverage-matrix.md](coverage-matrix.md): which test covers which requirement, and its status.
- [breaks.json](breaks.json): deliberate breaks. Each one changes a line of production code (or the matrix)
  and names the tests that must fail because of it. They are applied only to a throwaway copy of the
  repository; production code is never left broken (docs/VERIFICATION.md).
- [break-run.json](break-run.json): the record of a break run: commit, date, where it ran, OS, SDK,
  the baseline result, and for each break which tests failed and whether the expected ones were among them.

## Commands

Build and run every test (from the repository root):

```
dotnet test SecretTrace.slnx -c Release
```

Run the breaks in a copy of the repository (Python 3 standard library and the .NET SDK on PATH):

```
python3 -I tools/breaks/run_breaks.py --repo . --work /tmp/secrettrace-breaks --breaks docs/verification/breaks.json --record docs/verification/break-run.json --where "<where it ran>"
```

Check the pseudonym known answers independently of the C# (Python standard library):

```
python3 -I tools/golden/pseudonyms.py
```

## Results

### 2026-12-12, Claude's cloud Linux workspace (environment "Secret projects (.NET SDK)")

- OS: Linux 6.18 x86_64 (glibc 2.39). .NET SDK 10.0.405, installed in user space with Microsoft's
  `dotnet-install.sh --channel 10.0 --install-dir ~/.dotnet` (no sudo). Commit b891718 plus the PRIV-g fix below.
- `dotnet test SecretTrace.slnx -c Release`: built with no warnings or errors; 34 passed, 0 failed, 0 skipped.
  No code or test changes were needed.
- `python3 -I tools/golden/pseudonyms.py`: printed p-b6a72c4699145fe2, p-2c48683a3917db2e, p-4d90528a0456dd8e and
  p-0933e353ca8f3b4d, the same values asserted in PrivacyTests and used in the golden fixture.
- Breaks, first run: 31 of 32 made their named tests fail. PRIV-g did not build: deleting `disposed = true;` left the
  field never assigned, and warning CS0649 is an error here (TreatWarningsAsErrors). Only the break was wrong, so its
  edit now replaces the line with `disposed = false;` (same meaning: dispose no longer marks the object disposed).
  No test or production code changed.
- Breaks, second run (`--allow-uncommitted`, because the breaks.json fix was not yet committed): baseline 34 passed;
  all 32 breaks built and made every expected test fail. Every test in the matrix was seen failing under each break
  listed for it.
- Breaks, third run, from clean commit 0dbb8e5 (no `--allow-uncommitted`): baseline 34 passed; all 32 breaks made
  every expected test fail. This is the run recorded in [break-run.json](break-run.json).

### 2026-12-12, Claude's cloud Linux workspace, M1 capture adapter (uncommitted tree on d589eef)

- .NET SDK 10.0.405 in user space (`dotnet-install.sh --channel 10.0 --install-dir ~/.dotnet`). No libpcap in the
  workspace: the capture tests use a fake libpcap and a fake C library, never a real interface.
- `dotnet test SecretTrace.slnx -c Release`: no warnings or errors; 69 passed (34 earlier, 35 new), 0 failed.
- Breaks, first run: stopped by hand. With PRIVS-e (a failed drop of root ignored) the capture loop never ended,
  because the fake's empty reads did not move the clock. The test kit now advances the fake clock one second per empty
  read, so every run ends by its duration whatever a break does. CAP-j did not make its test fail: an `int` in place of
  an `IntPtr` left the later offsets unchanged because of alignment padding. Its edit now removes the field instead.
- Breaks, second run (`--allow-uncommitted`): baseline 69 passed; all 82 breaks built and made every expected test
  fail.
- Breaks, third run, from clean commit 61fe709 (no `--allow-uncommitted`): baseline 69 passed; all 82 breaks made
  every expected test fail. This is the run recorded in [break-run.json](break-run.json).

### 2026-12-12, after the live checks on win10dev (duration fix)

- The live run (docs/findings/2026-12-12-M1-01-live-capture-checks.md) showed a 30 s capture lasting 47 to 49 s. Fixed with
  pcap_breakloop on a timer; 2 tests and 3 breaks added (WAKE-a, WAKE-b, WAKE-c). RUN-b now lengthens the duration timer by one
  second, and RUN-c's text was made unique, because the loop now ends through that timer.
- `dotnet test SecretTrace.slnx -c Release`: 71 passed. Breaks (`--allow-uncommitted`): baseline 71 passed; all 85 made every
  expected test fail. Clean rerun from commit 3ec0a91 (no `--allow-uncommitted`): baseline 71 passed, all 85 seen failing;
  that is the run recorded in [break-run.json](break-run.json).

### 2026-12-13, Claude's cloud Linux workspace, M3 output cap and retention (uncommitted tree on beb2a4c)

- `dotnet test SecretTrace.slnx -c Release`: no warnings or errors; 82 passed (71 earlier, 11 new or replaced), 0 failed.
  The million-frame soak test takes most of the roughly 19 s.
- 20 new breaks (OUT-a..f, SOAK-a/b, RET-a..i, SES2-a, ROOT-a, FILEERR-a), 105 in all. Changed: LIM-e's old text now includes
  `--max-output`, because the old text was no longer unique; SES-a/b/e and OUT-c expect the version 2 golden test.
- Breaks, first run (`--allow-uncommitted`): baseline 82 passed; 104 of 105 made every expected test fail. FILE-c (a shared
  trace directory allowed) did not: the new retention check also refuses a shared directory, so the capture still stopped.
  FILE-c now breaks both checks; run alone, its expected tests fail.
- Breaks, clean run from commit 5c4b261 (no `--allow-uncommitted`): baseline 82 passed; all 105 breaks made every expected
  test fail. This is the run recorded in [break-run.json](break-run.json).

### 2026-12-13, Claude's cloud Linux workspace, ST-009 follow-up (D1, P2, prune file errors)

- .NET SDK 10.0.405 in user space. `dotnet test SecretTrace.slnx -c Release`: 86 passed (82 earlier, 4 new), 0 failed.
  Before the matrix was updated, the new `CoverageMatrix_HasOneStatusRowForEveryReadmeRequirement` failed naming ST-001,
  ST-009 and ST-011, the three rows the review found missing.
- 4 new breaks (LT-b, PRUNEERR-a, PRUNEERR-b, VER-c), 109 in all. First run of the 4 (`--allow-uncommitted`): baseline 86
  passed; each made its expected tests fail.
- Breaks, clean run from commit 706a8e6 (no `--allow-uncommitted`): baseline 86 passed; all 109 breaks made every expected
  test fail. This is the run recorded in [break-run.json](break-run.json).
- The prune test injects the failing delete, because a permission failure cannot be made in a workspace that runs as root.
  No raw-IP interface was captured; live raw-IP capture on win10dev is NOT RUN.

### 2026-12-13, Claude's cloud Linux workspace, M4 (ST-011: symbols and the copied HMM core)

- .NET SDK 10.0.405 in user space. `dotnet test SecretTrace.slnx -c Release`: 136 passed (86 earlier, 26 copied from
  SecretModel, 10 new symbol tests, 0 changed), 0 failed. Before the matrix rows were added, the matrix check failed
  naming the 36 new tests; it also showed that its pattern skipped class names with digits (`SplitMix64Tests`), fixed and
  covered by VER-d.
- 36 new breaks (HMM-001-a to HMM-012-b ported from SecretModel at 764c395, HMM-X-a to HMM-X-e, SYM-a to SYM-n, ROOT-b,
  RET-j, VER-d), 145 in all. First run of the 36 (`--allow-uncommitted`): baseline 136 passed; 35 made their expected
  tests fail; SYM-l did not build (its replacement left `e` unused, CS0168, a warning as error). SYM-l was changed to keep
  `e` and rerun alone: its expected test failed.
- Breaks, clean run from commit d4bfd64 (no `--allow-uncommitted`): baseline 136 passed; all 145 breaks made every
  expected test fail. This is the run recorded in [break-run.json](break-run.json).
- Not run on win10dev: the `symbols` command on a real capture.

### 2026-12-13, Claude's cloud Linux workspace, M5 code (ST-014 to ST-016: train, score, probes)

- .NET SDK 10.0.405 in user space. `dotnet test SecretTrace.slnx -c Release`: 146 passed (136 earlier, 10 new), 0 failed. The
  new bad-line case first failed with an exception: the symbol reader asked a JSON string for a number, which throws. Fixed
  (the value kind is checked first) and covered by SYMR-d.
- 16 new breaks (MOD-a to MOD-f, SYMR-a to SYMR-d, TRAIN-a, TRAIN-b, SCORE-a to SCORE-c, ROOT-c), 161 in all. First run of the
  16 (`--allow-uncommitted`): baseline 146 passed; 15 made their expected tests fail; SCORE-b did not build (unused `e`, the
  same mistake as SYM-l). SCORE-b was changed to keep `e` and rerun alone: its expected test failed.
- The first full run from a3e2648 stopped at ROOT-b: adding train and score to the root check had changed the line ROOT-b
  edits. Its old text was updated (it still removes `symbols` from the check), seen failing alone, and the full run repeated.
- Breaks, clean run from commit e781b7c (no `--allow-uncommitted`): baseline 146 passed; all 161 breaks made every expected
  test fail. This is the run recorded in [break-run.json](break-run.json).
- All data is synthetic. Not run on win10dev: training and scoring on real baseline captures.

### 2026-12-15, kubuntu-laptop, ST-014 `train --iterations` (uncommitted tree on 2107ca5)

- Written by Claude Opus 5.5 (Anthropic), 2026-12-15. AI-generated. kubuntu-laptop is the owner's Kubuntu 26.04 laptop (the owner's
  name for it), a third place results come from, besides Claude's cloud workspace and win10dev. .NET SDK 10.0.405 installed in user space (`dotnet-install.sh --channel 10.0
  --install-dir ~/.dotnet`, no sudo; the owner approved the install). Python 3.14.4.
- `dotnet test SecretTrace.slnx -c Release` on `main` at 2107ca5, unchanged: 146 passed, 0 failed.
- The new test `ModelTests.CliTrain_IterationsOption_SetsTheLimit_AndRejectsBadValues` was written first and run on the unchanged
  code: it failed, because `train --iterations 1` exited 2 (unknown option, usage printed) where 0 was expected.
- After the change: 147 passed, 0 failed. Before the matrix row was added, `CoverageMatrix_ListsEveryTestAndOnlyRealTests`
  failed naming the new test.
- 4 new breaks (ITER-a to ITER-d), 165 in all. Run of the 4 (`--ids`, `--allow-uncommitted`): baseline 147 passed; each made the
  new test fail and no other. ITER-c (0 not refused by `train`) fails through the model's own range check, which throws, not
  through a wrong message.
- Committed as ffded74 with the owner's OK. Breaks, clean run from commit ffded74 (no `--allow-uncommitted`), finished
  2026-12-16 on kubuntu-laptop (Linux 7.0.0-48, glibc 2.43, SDK 10.0.405), 113 minutes: baseline 147 passed; all 165 breaks
  built and made every expected test fail. This is the run recorded in [break-run.json](break-run.json). A first start of this
  run was stopped by Claude after a few minutes, before any record was kept, to change its `--where` text to the owner's name
  for the laptop.
- Not run on win10dev: training with `--iterations` on real baseline captures.

### 2026-12-18, kubuntu-laptop (BANK-MONITOR), ST-011 symbol contract version 2

- Written by Claude Opus 5.5 (Anthropic), 2026-12-18. AI-generated. kubuntu-laptop is BANK-MONITOR (README revision 0.10).
- `dotnet test SecretTrace.slnx -c Release` on `main` at 85ad4b3 with only the new test added: 147 passed, 1 failed, the new
  `SymbolTests.Split_StartsANewSequence300SecondsAfterItsFirstSymbol` (2 sequences where 3 were expected).
- After the change: 148 passed, 0 failed.
- 4 new breaks (WIN-a to WIN-d), 169 in all. Run of the 4 (`--ids`, `--allow-uncommitted`): baseline 148 passed; each made its
  expected test fail and no other.
- Committed as 5825f38 with the owner's OK. Breaks, clean run from commit 5825f38 (no `--allow-uncommitted`), finished
  2026-12-18 20:44 UTC on kubuntu-laptop (Linux 7.0.0-48, glibc 2.43, SDK 10.0.405), about 2 hours: baseline 148 passed; all 169
  breaks built and made every expected test fail. This is the run recorded in [break-run.json](break-run.json).
- Not run: `symbols`, `train` or `score` on real captures with contract version 2 (M5-03).

### 2026-12-19, BANK-MONITOR, ST-005 direction after an address change

- Written by Claude Opus 5.5 (Anthropic), 2026-12-19. AI-generated.
- The four tests of `AddressRefreshTests` were written first and run on the unchanged production code: 4 failed. After the change: 152
  passed, 0 failed.
- 6 new breaks (ADDR-a to ADDR-f), 175 in all. Run of the 6 (`--ids`, `--allow-uncommitted`): each made its expected tests fail.
- Breaks, clean run from commit ece3ab3 (no `--allow-uncommitted`), 2026-12-19 20:41 to 21:53 UTC, 72 minutes: baseline 152 passed;
  all 175 breaks built and made every expected test fail. The runner was started three times at once, each with a third of the
  breaks (`--ids`) and its own work folder, on one clone of that commit. The three records, equal in commit, SDK and baseline, were
  joined in the order of breaks.json into [break-run.json](break-run.json).
- RUN-a has 151 results, not 152: with that break the million-frame test never ends, because its fake clock does not move, and the test
  process crashes. Its expected test did fail. The run from 5825f38 has the same gap (147 of 148), which was not noted then.
- Not run: a real capture during which BANK-MONITOR's address changes.

### 2026-12-19 and 2026-12-20, BANK-MONITOR, ST-005, ST-006 and ST-011 ARP (observation schema 2, symbol contract 3)

- Written by Claude Opus 5.5 (Anthropic), 2026-12-20. AI-generated.
- The tests were changed first and run on the unchanged production code: 22 failed. After the change: 154 passed, 0 failed.
- 7 new breaks (ARP-a to ARP-g), 182 in all. First run of these and 2 changed ones: each made its expected tests fail.
- Breaks, first full run, from clean commit 83706af, 2026-12-19 22:50 to 2026-12-20 00:04 UTC: baseline 154 passed; 181 of 182 made
  every expected test fail. ITER-d (default limit 100 in place of 50) made no test fail. The 288 symbols change the model's random
  start, and the data of `ModelTests.CliTrain_IterationsOption_SetsTheLimit_AndRejectsBadValues` then converged after 40
  iterations, so limits of 50 and 100 gave the same model. The program's default was still 50. The test now uses data that needs 146
  iterations and checks that training stops at 50. No production code or break changed; ITER-a to ITER-d were then seen failing.
- Breaks, second full run, from clean commit 1a81543, 2026-12-20 00:10 to 01:23 UTC, 74 minutes, three parallel parts joined as
  in the section above: baseline 154 passed; all 182 breaks built and made every expected test fail. This is the run recorded in
  [break-run.json](break-run.json). RUN-a has 153 results, not 154, for the reason given above.
- Not run: a real capture with ARP recorded, and `symbols`, `train` or `score` on one.
