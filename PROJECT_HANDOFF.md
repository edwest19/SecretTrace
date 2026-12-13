<!-- Written by Claude (Claude Opus 5.5, Anthropic) at the direction of the owner, 2026-12-12. AI-generated. -->
# Project handoff

Read this after README.md and before any work. Update it at the end of every session. Newest entry first.

## Current state

- **Milestone:** M0 approved by the owner 2026-12-12. **M1 approved by the owner 2026-12-12** (PR #5 merged; README revision 0.3). **M3 in progress** (plan approved 2026-12-12 23:22 UTC; retention: rolling 7 days, baseline included). M2 (parser and JSONL) was allowed to run first and is merged (PR #1); see docs/verification/coverage-matrix.md for its status.
- **README:** revision 0.2, approved by the owner 2026-12-12 (revision table in README).
- **ST-001:** met for win10dev, accepted by the owner 2026-12-12 (PR #2, docs/findings/2026-12-12-ST-001-environment-probe.md).
- **Dependencies:** SecretTrace.Core takes no packages (owner decision 2026-12-12); tests use MSTest 4.0.2. Capture adapter: own minimal libpcap binding, no SharpPcap (owner decision, 2026-12-12 19:16 UTC).
- **Last commit read:** 3b0a3ec on `main`.

## Owner decisions, 2026-12-12

- The Dell is BANK-VAULT (hostname FIOS-CCC-01). The Lenovo T460 is BANK-MONITOR. SecretBank's README has these reversed; fix it during the SecretBank cleanup.
- The Netgear is a NETGEAR N750 WNDR4300 (per its label), in access-point mode, not v2.
- For now SecretTrace runs on **win10dev**, a Surface Laptop (Windows 10, x64, Intel i7-7660U, 16 GB), not on the Lenovo. Probed 2026-12-12 (draft finding `docs/findings/2026-12-12-ST-001-environment-probe.md`, from the probe thread): Windows 10 build 19045, WSL 3.0.1.0, Ubuntu 24.04.5 under WSL2, kernel 6.18.40.1, .NET SDK 10.0.116. tcpdump and libpcap are **not installed**. README and docs/LINUX_ENVIRONMENT.md still name the Lenovo T460 as the target and need updating.
- This repository is standalone and replaces `SecretBank/tools/SecretTrace`; SecretBank is cleaned up later.
- M2 (parser and JSONL) may run before M0 and M1 are approved. SecretTrace.Core takes no packages; MSTest 4.0.2; synthetic `*.jsonl` fixtures allowed under `tests/**/Fixtures/`.

## Open owner decisions

1. Where the HMM work lives (ST-011): decided at M4. The owner leans toward bringing SecretModel's HMM code into this repository, tailored to network data. That would change the README Scope ("no HMM implementation in the initial release") and docs/ARCHITECTURE.md ("must not duplicate HMM math"), so it needs a README revision when decided.

## Blockers

- None. libpcap 1.10.4 and tcpdump 4.99.4 are installed on win10dev (owner-run, 2026-12-12).

## Next safe action

With the owner's approval, push the M3 change and open a pull request. Then the owner runs, on win10dev: a capture with a small
`--max-output`, `secrettrace prune`, and baseline captures (one `sudo` capture of up to 1 hour at a time). Session record v2 needs
the owner's approval.

## Session log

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
