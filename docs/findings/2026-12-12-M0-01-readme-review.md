<!-- Written by Claude (Claude Opus 5.5, Anthropic) at the direction of the owner, 2026-12-12. AI-generated. -->
# Finding: M0-01 README rev 0.1 review against the docs and sibling repositories

Date / operator / commit / environment / requirement IDs: 2026-12-12 / Claude (cloud Linux workspace, read-only) / SecretTrace a5d7cfe; SecretBank 9b1c072; SecretModel 764c395; SecretPrinter ef8f3f2 / ST-001..ST-012

Question and hypothesis: Is README rev 0.1 complete and consistent enough for the owner to approve it as the M0 baseline? Hypothesis: mostly yes, with gaps that should be closed or explicitly deferred first.

Approved scope and commands: Reading files only. `git status`, `git log`, `cat` of every file in SecretTrace; reading the READMEs of SecretBank, SecretModel and SecretPrinter. No code built, no capture, nothing run on any owner machine.

Expected result: A list of contradictions and gaps, each tied to a requirement ID, with a proposed resolution for the owner to accept or reject.

## Actual result

### A. Contradictions with other repositories (owner decision needed before M1)

| # | Where | What conflicts | Proposed resolution |
|---|---|---|---|
| A1 | docs/NETWORK_TOPOLOGY.md vs SecretBank README "Computer names and LAN monitoring" | SecretTrace: the Dell is **BANK-VAULT**, the Lenovo T460 is **BANK-MONITOR**. SecretBank: the vault is renamed BANK-VAULT and "for the Dell, repeat with BANK-MONITOR"; LanWatch is a monitor that runs **on the Dell**. SecretBank also describes the vault as a ThinkPad T420. | Owner states which physical machine is which; fix whichever repo is wrong. CLAUDE.md "Never run capture on the Dell" only makes sense under SecretTrace's version. |
| A2 | NETWORK_TOPOLOGY.md vs SecretBank NETWORK-ARCHITECTURE.md | SecretTrace: NETGEAR WNDR4300 "NOT v2", in **access-point** mode under the Verizon router. SecretBank: WNDR4300**v2**, in **router** mode, and says "do not use access-point/bridge mode". | Owner confirms model and mode as measured; SecretBank's text is marked "planned, not verified", SecretTrace's "owner-confirmed", so SecretTrace is probably current, but that is not for Claude to decide. |
| A3 | README Scope / docs/ARCHITECTURE.md vs SecretBank `tools/SecretTrace` | A Windows/Npcap tool already named **SecretTrace** exists inside SecretBank, with an HMM study and a vendored copy of SecretModel's HMM. This repo says no HMM in the initial release and "must not duplicate HMM math". | Decide the relationship: (a) this repo supersedes that prototype and SecretBank's README points here, (b) both stay, the SecretBank one renamed, or (c) migrate it here as M5 research. Until decided, a reader has two different things called SecretTrace. |
| A4 | ST-011 vs SecretModel README | SecretModel is a per-card fraud server: it takes tokenized card-transaction journals and validates tokens. A network observation does not fit its input without either a SecretModel requirement change or an offline adapter that lives somewhere. ST-011 says "without changing its card model" but does not say where the adapter lives. | Keep ST-011 deferred to M4 as written, and add: "The adapter lives in SecretTrace (or SecretModel); SecretModel changes go through its own README and PR rules." |

### B. Gaps inside the README requirements

| # | ID | Gap | Proposed wording or decision |
|---|---|---|---|
| B1 | ST-001 | Windows 10 left support on 2025-10-14 (consumer ESU to 2027-10-12, per SecretBank's README). WSL **mirrored** networking needs Windows 11 22H2+; on Windows 10 only the default NAT mode exists ([Microsoft](https://learn.microsoft.com/en-us/windows/wsl/networking)). | Say so in Scope: on Windows 10 the capture sees only WSL's own NAT traffic. Add the target Ubuntu version (24.04 is only in docs/LINUX_ENVIRONMENT.md). Say where the probe output is recorded. |
| B2 | ST-002 | Is the libpcap `any` pseudo-interface allowed? Is selection by name or index? | Proposed: by name only; `any` rejected in the initial release (it uses Linux cooked framing and mixes interfaces). |
| B3 | ST-003, ST-012, CLAUDE.md | Live capture needs root or CAP_NET_RAW. CLAUDE.md forbids granting capabilities and installing privileged software without approval, but nothing says how M1 capture will be run. | Add a privilege model: each capture run uses `sudo` for that single command, approved per milestone; no setcap, no persistent group change. Separate capture binary from offline processing (already in ARCHITECTURE). |
| B4 | ST-003, ST-008 | No numbers. Default and maximum duration, packet count, snap length, output size, memory. Promiscuous mode is "not required" in docs but not stated as off. | Propose defaults for approval, e.g. 60 s / 1,000 packets / snaplen 128 / 10 MB output, hard caps 1 h / 1,000,000 / 1 GB; promiscuous mode off and not offered. |
| B5 | ST-005 | "Approved packet metadata" is not defined in the README; the list is in the draft docs/OBSERVATION_SCHEMA.md. Supported link types are not listed. | README references the schema doc as normative once approved, and lists link types: Ethernet (EN10MB), Linux cooked (SLL/SLL2) if `any` is ever allowed, raw IP; everything else counted as unsupported. |
| B6 | ST-006 | "Deterministic ordering" of what? Timestamps from live capture are not deterministic; only offline replay can be. Unknowns are `null` for some fields and the string `unknown` for others in the schema. The session metadata record has no format. | Say: given the same input packets and pseudonym key, output is byte-identical. Pick one unknown convention per field and document it. Define a session record (separate file or first/last line). |
| B7 | ST-007 vs docs/PRIVACY.md | ST-007 covers only payloads and credentials. PRIVACY.md's stronger default (no DNS names, raw IPs or MACs; keyed pseudonyms) is not normative. Pseudonym key storage, scope (per capture or persistent) and rotation are undefined; a persistent key lets sessions be linked, which the HMM needs but which is also a privacy cost. | Raise PRIVACY.md's defaults into ST-007 or a new ST-013, and decide the key policy. Exceptions and stack traces must not contain addresses either. |
| B8 | (none) | Retention: PRIVACY.md proposes a 7-day default and deletion limited to the trace directory, but no requirement ID carries it. | New requirement for retention and deletion. |
| B9 | ST-009 | "Independent" is undefined: a different person, a fresh AI session, or a different tool? SecretModel uses a fresh-agent review of the tests. | Define it, e.g. "run by the owner on the Lenovo, or reviewed by a fresh Claude session that did not write the code". |
| B10 | ST-010 | The repository's `.gitignore` ignores `*.jsonl`, `data/` and `*.pcap`, so committed synthetic fixtures would be silently left out. The requirements-to-tests matrix has no location. | Add `!tests/fixtures/**` exceptions (or a fixture extension) and name the matrix file, e.g. `docs/verification/coverage-matrix.md`. |
| B11 | ST-012 | Build-time NuGet restore and `apt install libpcap` need the network and privilege; ST-012 reads as if they were forbidden. | Clarify "at runtime"; installation steps are separate, owner-run, and listed. |
| B12 | README header | Approval mechanism: how does rev 0.1 become approved (a line in the README, a tag, a findings entry)? The LICENSE file already commits MIT while the README says "proposed". | Add a revision table with owner approval date; confirm MIT. |
| B13 | README intro | The project goal (a home intrusion detection system) is not in the README; Scope says anomalies are not proof of intrusion and no HMM in the first release. | One sentence of long-term goal, so later milestones have an anchor. |

### C. Missing files

`prompts/02_CLAUDE_DISCOVERY.md` and `PROJECT_HANDOFF.md`, both required by CLAUDE.md, do not exist. Drafts are alongside this file.

Negative control and result: Not applicable to a document review. Each claim above cites the file it came from; the owner can check any of them.

Limitations and alternative explanations: Only the default branches were read, at the commits above. The topology statements in either repo may both be out of date; only the owner knows the physical wiring. Nothing was measured on the Lenovo.

Conclusion / status / next safe action: README rev 0.1 is a sound outline but not yet approvable as written. Next: owner decides A1 to A4 and accepts, rejects or edits B1 to B13; then Claude drafts README rev 0.2 in a pull request (only with approval), and the owner runs the read-only discovery commands in the discovery prompt on the Lenovo.

Owner decisions, 2026-12-12:
- A1: the Dell is BANK-VAULT (hostname FIOS-CCC-01); the Lenovo T460 is BANK-MONITOR; for now SecretTrace runs on win10dev. SecretBank's README is wrong and is fixed in its later cleanup.
- A2: the Netgear is a NETGEAR N750 WNDR4300, not v2, in access-point mode. docs/NETWORK_TOPOLOGY.md already says so.
- A3: this repository is standalone and replaces SecretBank's tools/SecretTrace.
- A4: decided at M4; the owner leans toward network-tailored HMM code in this repository.
- B1 to B13: all accepted. B10 was already done by PR #1. The rest are in README revision 0.2.

Owner approval: findings accepted 2026-12-12; README revision 0.2 and milestone M0 approved by the owner 2026-12-12.
