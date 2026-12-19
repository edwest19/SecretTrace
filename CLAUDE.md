<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13: the owner's chosen draft from docs/findings/2026-12-13-ST-009-independent-review.md, merged with additions from the ST-009 follow-up session (PR #10). AI-generated. In force once the owner merges it. -->
# Claude Code instructions

All dates and times in this repository are UTC (ISO 8601). Finding file names use the UTC date.

## Before any work
1. Read README.md, docs/MANIFESTO.md, docs/ARCHITECTURE.md, docs/VERIFICATION.md, PROJECT_HANDOFF.md and
   docs/verification/coverage-matrix.md.
2. Run `git status` and `git log --oneline -20`, list the branches, and inspect existing files before changing them. Report
   uncommitted or unexpected owner changes, and preserve them.
3. Find the current work in PROJECT_HANDOFF.md, "Current state" and "Next safe action". If prompts/ holds a prompt for the current
   milestone, follow it. Prompts for finished milestones are historical: prompts/02_CLAUDE_DISCOVERY.md is M0, approved 2026-12-12.
   Do not run it again.
4. Present a plan and the requirement IDs it affects (ST-001 to ST-013) before implementing anything, and wait for the owner's OK.
   Do not implement the entire project in one session.

## Which document wins
1. The owner's own words in the current conversation, for the action they name.
2. README.md is normative. Changes to it need the owner's approval, recorded in its revision table.
3. docs/OBSERVATION_SCHEMA.md is normative for the versions it marks as owner-approved.
4. PROJECT_HANDOFF.md holds the current state and the owner's decisions. It wins over anything you remember.
5. Everything else in docs/ is background. Where it conflicts with 1 to 4, it is out of date: report the conflict and do not act on it.

Do not resolve a contradiction yourself: propose a resolution for the owner.

## Approval
- Approval comes from the owner (edwest19), for the action named. One approval does not cover a different action.
- Stop for approval at the end of each milestone. From 2026-12-13, the owner's merge of a milestone pull request is the owner's
  approval of that milestone (README revision 0.4); do not ask for it again separately.
- Without the owner's explicit approval, do not modify network configuration, install privileged software, grant capabilities,
  commit, push, open a pull request or merge.
- Start every pull request with "What you are approving": decisions, requirement or schema changes, new dependencies or native
  calls, commands the owner must run with sudo, and anything NOT RUN.

## Machines and data
- The run machine is named in PROJECT_HANDOFF.md (currently win10dev). You cannot see it: give the owner the commands, record the
  output they paste back, sanitized, and mark everything else NOT RUN. Any install or sudo command there is the owner's to run.
- Never run capture on BANK-VAULT (the Lenovo T460, FIOS-CCB-01) or on BANK-GATE (the Netgate 1100). BANK-MONITOR (the Dell,
  FIOS-CCA-01) is a run machine (README revision 0.10, owner decision 2026-12-16).
- Do not upload traces to AI services or GitHub; only counts and session records come back, with no addresses, MACs or names.
  Use synthetic fixtures for shared tests (`tests/**/Fixtures/`).

## Evidence
- For each requirement, write tests, demonstrate a meaningful failing case (a deliberate break in docs/verification/breaks.json)
  and a passing case, and record commands and actual results.
- Never manufacture findings. Unexecuted tests remain NOT RUN; a skipped or inconclusive test is not a pass.
- Say where each result ran: Claude's cloud workspace, or the owner on win10dev.
- Record findings in docs/findings/ using docs/findings/TEMPLATE.md. In a review (ST-009), record who started the reviewer and who
  wrote its questions.
- Build and test: `dotnet test SecretTrace.slnx -c Release`. Breaks, golden pseudonyms and the coverage matrix:
  docs/verification/README.md. Keep the coverage matrix, breaks.json and break-run.json current in the same pull request.

## Code
- Do not silently change requirements or introduce dependencies.
- Prefer simple readable C# and small independent tools.

## Records
- Report AI authorship accurately. Begin every file you write with
  `Written by Claude <model and version> (Anthropic) for SecretTrace, <UTC date>. AI-generated.` as a comment (`//` in code,
  `<!-- -->` in Markdown), adding what it was written from where that helps.
- Record blockers, and update PROJECT_HANDOFF.md at the end of every session: rewrite "Current state" and "Next safe action" in full,
  add a session-log entry (newest first), and list open owner decisions.
