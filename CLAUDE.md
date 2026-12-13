<!-- Rewritten by Claude Opus 5.5 (Anthropic) at the owner's direction, 2026-12-13, from items I1, I3, I4, I7, I8 and I9 of docs/findings/2026-12-13-ST-009-independent-review.md. AI-generated. -->
# Claude Code instructions

## Start here

1. Read `PROJECT_HANDOFF.md` first: "Current state" and "Next safe action" say where the project is and what comes next.
2. Then read `README.md` (normative), `docs/VERIFICATION.md`, `docs/ARCHITECTURE.md`, `docs/MANIFESTO.md` and
   `docs/verification/coverage-matrix.md`.
3. Run `git status` and list the branches. Preserve owner changes; report anything unexpected.
4. If `prompts/` holds a prompt for the current milestone, follow it. `prompts/02_CLAUDE_DISCOVERY.md` is the M0
   discovery prompt and is historical: M0 is done, so do not repeat discovery.
5. Present a plan with the affected requirement IDs (ST-001 to ST-013) and wait for the owner's OK before implementing.

## Which file wins

1. The owner's words in the current conversation.
2. `README.md`, the specification. Changes to it need the owner's approval, recorded in its revision table.
3. `docs/OBSERVATION_SCHEMA.md` for the versions the README revision table marks approved.
4. `PROJECT_HANDOFF.md` for current state and owner decisions.
5. Other files in `docs/` are background. Where they differ from the files above, the files above win.

## Approvals

- Stop for the owner's approval at each milestone. The owner's merge of a milestone pull request is the owner's approval
  of that milestone (README revision 0.4); do not ask for it again separately.
- Do not modify network configuration, install privileged software, grant capabilities, commit, push or merge without
  explicit approval. Any install or `sudo` command on the run machine is the owner's to run.
- Open every pull request with a short "What you are approving" list: decisions, requirement or schema changes, new
  dependencies or native calls, commands to run with `sudo`, and anything NOT RUN.

## Safety and privacy

- Never run capture on the Dell (BANK-VAULT). Do not upload traces to AI services or GitHub; only counts and session
  records come back, with no addresses, MACs or names. Use synthetic fixtures for shared tests.

## Evidence

- For each requirement, write tests, demonstrate a meaningful failing case (a deliberate break in
  `docs/verification/breaks.json`) and a passing case, and record commands and actual results. Keep the coverage matrix,
  `break-run.json` and the handoff current.
- Never manufacture findings. Mark anything not executed NOT RUN. Record blockers and update `PROJECT_HANDOFF.md`.
- In every review, record who started the reviewer and who wrote its questions.
- Say where each result ran: Claude's cloud workspace, or the owner on win10dev.

## Style

- Do not silently change requirements or introduce dependencies. Prefer simple readable C# and small independent tools.
- Report AI authorship accurately. Files Claude writes start with a header in this form:
  `Written by Claude Opus 5.5 (Anthropic) for SecretTrace, <date>. AI-generated.` The owner is edwest19.
- All dates and times in this repository, including file names, are UTC.
