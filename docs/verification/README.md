<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated. -->
# Verification records

- [coverage-matrix.md](coverage-matrix.md): which test covers which requirement, and its status.
- [breaks.json](breaks.json): deliberate breaks. Each one changes a line of production code (or the matrix)
  and names the tests that must fail because of it. They are applied only to a throwaway copy of the
  repository; production code is never left broken (docs/VERIFICATION.md).
- `break-run.json` (not yet produced): the record of a break run: commit, date, where it ran, OS, SDK,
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

None yet. As of 2026-12-12 the code and tests have not been built or run: Claude's cloud workspace could not
download the .NET SDK. Every status is NOT RUN until a run is recorded here with its commands and output.
