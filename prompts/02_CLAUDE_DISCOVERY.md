<!-- Written by Claude (Claude Opus 5.5, Anthropic) at the direction of the owner, 2026-12-12. AI-generated. -->
> **Historical (2026-12-13).** This was the M0 discovery prompt. M0 is done and approved; do not follow it in a new session. Start from CLAUDE.md and PROJECT_HANDOFF.md.
# Prompt 02: Claude discovery session (milestone M0)

You are Claude Code starting work on SecretTrace. This session is **discovery only**. You write no product code, run no capture, and change nothing outside the files named below.

## 1. Read first, in this order

1. `CLAUDE.md`
2. `README.md` (normative), then `docs/MANIFESTO.md`, `docs/ARCHITECTURE.md`, `docs/VERIFICATION.md`
3. `PROJECT_HANDOFF.md` (current state and open decisions; it wins over anything you remember)
4. The rest of `docs/`, including `docs/findings/` and its `TEMPLATE.md`
5. Sibling repositories, read-only, as listed in `docs/REFERENCES.md`: SecretBank, SecretModel, SecretPrinter. Note the commit you read.

## 2. Inspect the repository

- Run `git status` and `git log --oneline -20`. Report uncommitted or unexpected owner changes and do not touch them.
- List every file. Report files that CLAUDE.md or the docs reference but that do not exist, and files that exist but nothing references.

## 3. Review the specification

For each of ST-001 to ST-012, state: what would make its test pass, what the negative control is, and anything ambiguous or untestable. Check the README against every doc and against the sibling repositories, and list each contradiction with both file paths. Do not resolve a contradiction yourself: propose a resolution for the owner.

## 4. Environment discovery (owner runs; you record)

You cannot see the capture machine (currently win10dev, a Surface Laptop running Windows 10; see `PROJECT_HANDOFF.md`). Give the owner these **read-only** commands, one per line, and record the output they paste back, sanitized (replace addresses and MACs with placeholders before saving anything to the repository).

Windows PowerShell (not elevated):

```powershell
wsl --status
wsl -l -v
wsl --version
[System.Environment]::OSVersion.VersionString
```

Ubuntu under WSL2:

```bash
cat /etc/os-release
uname -a
ip -br link
ip -br addr
ip route
dotnet --info
command -v tcpdump
ldconfig -p | grep libpcap
```

A command that fails is a result: record the error. Do not propose installs in the same step; list them separately, from official Ubuntu and Microsoft instructions, for owner approval.

Not in M0: any packet capture (that is M1), `sudo`, `setcap`, package installation, changes to `.wslconfig`, routers, the Dell or any network setting.

## 5. Record

- Write one dated finding per question under `docs/findings/`, using `TEMPLATE.md`. Mark anything not executed as NOT RUN. Never fill in output you did not see.
- Update `PROJECT_HANDOFF.md`: what was done, what was found, open decisions, blockers, and the next safe action.
- Name yourself (model and version) as author in every file you write.

## 6. Stop

Present a short summary, the list of owner decisions, and a proposed M1 plan with the requirement IDs it affects. **Do not commit, push or open a pull request without the owner's explicit approval, and do not start M1.**
