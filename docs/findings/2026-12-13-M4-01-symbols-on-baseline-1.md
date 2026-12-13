<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13, from output the owner ran on win10dev and pasted into the project thread. AI-generated. -->
# Finding: M4-01 / V-011 `secrettrace symbols` on baseline capture 1 (win10dev)
Date / operator / commit / environment / requirement IDs: 2026-12-13, pasted at 22:03 UTC. Commands run by the owner (edwest19) by
hand on win10dev (Windows 10 build 19045, Ubuntu 24.04.5 under WSL2, .NET SDK 10.0.116), on `main` at 6bd47cd (PR #14 merged,
M4). Recorded by Claude (Claude Opus 5.5), which saw only the pasted text. Requirement IDs: ST-011, ST-010.

Question and hypothesis: Does the M4 build pass its tests on the run machine, and does the offline `symbols` command turn a real
capture into symbol sequences (symbol contract version 1, docs/OBSERVATION_SCHEMA.md)? Hypothesis: all tests pass; baseline capture 1
(c-20261213T180756Z-7e82996e, 615 observations, finding 2026-12-13-M3-02) gives one sequence, because its largest gap between
observations was about 34 s, under the 60 s split, and every observation has a wire length.

Approved scope and commands: listed in PR #14, asked for in the project thread at 22:00 UTC. No sudo.

```
cd ~/src/SecretTrace && git switch main && git pull && dotnet test SecretTrace.slnx -c Release
dotnet publish src/SecretTrace.Cli -c Release -o ~/.local/lib/secrettrace
dotnet ~/.local/lib/secrettrace/secrettrace.dll symbols --out ~/.local/share/secrettrace --capture c-20261213T180756Z-7e82996e
```

Expected result: 136 of 136 tests pass; the command prints one sequence of 615 symbols with none left out.

Actual sanitized output (only the lines that carry results; build lines omitted):
- `git pull`: fast-forward 3ff9162..6bd47cd.
- Tests: `Test summary: total: 136, failed: 0, succeeded: 136, skipped: 0, duration: 29.1s`.
- Publish: `SecretTrace.Cli net10.0 succeeded` to `~/.local/lib/secrettrace/`.
- Symbols: `Wrote 1 sequences, 615 symbols, from 615 observations; 0 without a wire length were left out.`

The symbol file itself stays on win10dev and was not shared (CLAUDE.md "Machines and data").

Negative control and result: on the run machine, none. The command's failure cases (bad capture id, bad line, shared directory, root,
existing output file) are unit tests with breaks, all seen failing in the clean run from d4bfd64 (break-run.json). The
expectation of one sequence was written from the earlier gap measurement before the command ran.

Limitations and alternative explanations:
- One capture. It does not exercise the 60 s split or the left-out count on real data; both are covered only by unit tests.
- The file's mode (600) and content were not checked on win10dev; only the printed counts were pasted.
- The symbols are not yet used: training, scoring and evaluation are M5.

Conclusion / status / next safe action: the M4 build passes 136 of 136 tests on win10dev, and `symbols` works on a real capture as
expected. ST-011 stays PASS (unit tests and breaks), now also run once on win10dev. Next: the M5 plan (training and evaluation on the
real baseline), presented before any code; baseline captures continue.

Owner approval: the owner asked for this finding on 2026-12-13 at 22:04 UTC in the project thread; acceptance is the owner's merge of
its pull request.
