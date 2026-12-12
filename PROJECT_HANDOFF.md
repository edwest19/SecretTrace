<!-- Written by Claude (Claude Opus 5.5, Anthropic) at the direction of the owner, 2026-12-12. AI-generated. -->
# Project handoff

Read this after README.md and before any work. Update it at the end of every session. Newest entry first.

## Current state

- **Milestone:** M0 (repository review and environment discovery), awaiting owner approval. M2 (parser and JSONL) was allowed to run first and is merged (PR #1); see docs/verification/coverage-matrix.md for its status.
- **README:** revision 0.2 proposed 2026-12-12, not yet approved (revision table in README).
- **ST-001:** met for win10dev, accepted by the owner 2026-12-12 (PR #2, docs/findings/2026-12-12-ST-001-environment-probe.md).
- **Dependencies:** SecretTrace.Core takes no packages (owner decision 2026-12-12); tests use MSTest 4.0.2. SharpPcap for the capture adapter is an M1 decision.
- **Last commit read:** 7c165b6 on `main`.

## Owner decisions, 2026-12-12

- The Dell is BANK-VAULT (hostname FIOS-CCC-01). The Lenovo T460 is BANK-MONITOR. SecretBank's README has these reversed; fix it during the SecretBank cleanup.
- The Netgear is a NETGEAR N750 WNDR4300 (per its label), in access-point mode, not v2.
- For now SecretTrace runs on **win10dev**, a Surface Laptop (Windows 10, x64, Intel i7-7660U, 16 GB), not on the Lenovo. Probed 2026-12-12 (draft finding `docs/findings/2026-12-12-ST-001-environment-probe.md`, from the probe thread): Windows 10 build 19045, WSL 3.0.1.0, Ubuntu 24.04.5 under WSL2, kernel 6.18.40.1, .NET SDK 10.0.116. tcpdump and libpcap are **not installed**. README and docs/LINUX_ENVIRONMENT.md still name the Lenovo T460 as the target and need updating.
- This repository is standalone and replaces `SecretBank/tools/SecretTrace`; SecretBank is cleaned up later.
- M2 (parser and JSONL) may run before M0 and M1 are approved. SecretTrace.Core takes no packages; MSTest 4.0.2; synthetic `*.jsonl` fixtures allowed under `tests/**/Fixtures/`.

## Open owner decisions

1. Where the HMM work lives (ST-011): decided at M4. The owner leans toward bringing SecretModel's HMM code into this repository, tailored to network data. That would change the README Scope ("no HMM implementation in the initial release") and docs/ARCHITECTURE.md ("must not duplicate HMM math"), so it needs a README revision when decided.
2. Approve README revision 0.2 (enter name and date in its revision table).

## Blockers

- M1 live capture needs libpcap (and tcpdump for the visibility experiment) installed on win10dev's Ubuntu. That is a privileged install the owner must approve and run.

## Next safe action

Owner reviews and approves README rev 0.2 and M0. Then M1 starts with an owner-approved, owner-run install of libpcap and tcpdump on win10dev. No capture before M1 is approved.

## Session log

### 2026-12-12, Claude (Claude Opus 5.5), cloud workspace "Secret projects (.NET SDK)"

- Installed .NET SDK 10.0.405 in user space; `dotnet test SecretTrace.slnx -c Release` built clean, 34 passed.
- Breaks: 31 of 32 on first run; PRIV-g's edit didn't compile (CS0649 as error), fixed the break only; rerun 32 of 32.
- Updated coverage-matrix.md and docs/verification/README.md. Nothing committed or pushed yet (waiting for owner).

### 2026-12-12, Claude (Claude Opus 5.5), cloud workspace, read-only

- Read every file in SecretTrace and the READMEs of SecretBank (9b1c072), SecretModel (764c395) and SecretPrinter (ef8f3f2).
- Drafted the README review finding, this handoff and `prompts/02_CLAUDE_DISCOVERY.md`.
- Owner resolved review items A1 to A3, deferred A4 to M4, and accepted gaps B1 to B13. Drafted README rev 0.2 from them; updated docs/LINUX_ENVIRONMENT.md to name win10dev.
- Ran nothing on any owner machine.
