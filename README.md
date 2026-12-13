# SecretTrace

Passive network metadata collection for experimental behavioral modeling on Linux using C# and .NET. The long-term goal is a free, open-source intrusion detection aid for a home network, built from WSL2 network metadata and hidden Markov models. Part of the SecretBank research environment; SecretModel is the source of the HMM work. This repository is standalone and replaces the earlier `tools/SecretTrace` prototype in SecretBank.

Status: approved specification, revision 0.6, 2026-12-13; this is the baseline. Test results are recorded in docs/verification/coverage-matrix.md and docs/findings/, not here.

## Revisions

| Revision | Date | Change | Owner approval |
|---|---|---|---|
| 0.1 | 2026-12-11 | Initial specification. | Not approved |
| 0.2 | 2026-12-12 | Gaps B1 to B13 of docs/findings/2026-12-12-M0-01-readme-review.md: run machine, privilege model, numeric limits, link types, determinism, privacy defaults, retention (ST-013), independence, matrix location, runtime vs installation, approval record, long-term goal. | Approved by the owner (edwest19), 2026-12-12 |
| 0.3 | 2026-12-12 | M1: "Proposed stack" records the capture adapter decision (own minimal libpcap binding, no SharpPcap); session record version 1 in docs/OBSERVATION_SCHEMA.md. Milestone M1 approved (PR #5; docs/findings/2026-12-12-M1-01-live-capture-checks.md). | Approved by the owner (edwest19), 2026-12-12 |
| 0.4 | 2026-12-13 | M3: session record version 2 in docs/OBSERVATION_SCHEMA.md (output cap, `observationBytes`, `retentionDeleted`). Milestone M3 approved (PR #7; docs/findings/2026-12-13-M3-01-live-output-cap-and-prune.md). From 2026-12-13 the owner's merge of a milestone pull request is the owner's approval of that milestone. | Approved by the owner (edwest19), 2026-12-13 |
| 0.5 | 2026-12-13 | ST-005: raw IP is link type 12 (`DLT_RAW`, the value `pcap_datalink()` returns on Linux), not 101 (`LINKTYPE_RAW`, the savefile number, which a live handle never reports). Link types are the values `pcap_datalink()` returns. From docs/findings/2026-12-13-ST-009-independent-review.md, D1. | Approved by the owner (edwest19), 2026-12-13 ("drop 101 as recommended") |
| 0.6 | 2026-12-13 | M4: where the HMM code lives is decided: SecretModel's HMM core (HiddenMarkovModel, the `secretmodel-hmm` model file, SplitMix64) is copied into a new SecretTrace.Model project, with its golden tests, and is tailored to network data here (src/SecretTrace.Model/PROVENANCE.md). ST-011 names symbol contract version 1 (240 symbols) and the 60 s sequence split in docs/OBSERVATION_SCHEMA.md, and the offline `secrettrace symbols` command. Scope: the HMM core is no longer excluded; training on real data, thresholds and alerts remain M5. | Copy decision and M4 plan approved by the owner (edwest19), 2026-12-13 ("Copy SecretModel's HMM core here"; "ok great plan claude approved please proceed"); the wording is approved by the owner's merge of the M4 pull request |

A revision is approved when the owner's name and date are entered in this table. Changes to the requirements require owner approval.

## Normative requirements

| ID | Requirement | Verification |
|---|---|---|
| ST-001 | Run on Ubuntu 24.04 LTS under WSL2 on Windows 10, currently on the machine win10dev (a stand-in for the Lenovo T460, BANK-MONITOR). Record actual OS, kernel, WSL version, SDK and architecture in a dated finding under docs/findings/. | V-001 environment probe |
| ST-002 | Enumerate libpcap interfaces and require explicit interface selection by name. The libpcap `any` pseudo-interface is rejected. | V-002 valid and invalid interface |
| ST-003 | Capture passively using libpcap, with promiscuous mode off and not offered. Duration, packet count and snap length are explicit, with defaults of 60 s, 1,000 packets and 128 bytes, and hard caps of 1 hour and 1,000,000 packets. | V-003 controlled local traffic and timeout |
| ST-004 | Report actual visibility, capture errors and available drop statistics in a session record; never claim full LAN visibility. On Windows 10, WSL2 uses NAT networking only, so a capture sees WSL's own traffic, not the Windows host's or other devices'. | V-004 visibility experiment |
| ST-005 | Extract only the metadata fields listed in docs/OBSERVATION_SCHEMA.md. Supported link types, as the values `pcap_datalink()` returns on Linux: Ethernet (1), raw IP (12, 228, 229) and Linux cooked capture (SLL 113, SLL2 276). Count every other link type as unsupported and every malformed or truncated frame as such, without throwing. | V-005 synthetic fixtures including truncation |
| ST-006 | Export versioned JSONL observations as specified in docs/OBSERVATION_SCHEMA.md. Given the same input frames and pseudonym key, output is byte-for-byte identical. Unknown values are explicit, never omitted. Each capture also writes a session record (capture limits, interface type, clock, counters, drops, errors) to a separate file whose format is defined in docs/OBSERVATION_SCHEMA.md before ST-008 is verified. | V-006 schema and round-trip tests |
| ST-007 | Do not persist payloads, credentials, DNS names, URLs, raw IP addresses or MAC addresses, in output, logs or error messages. Addresses appear only as keyed pseudonyms (HMAC-SHA256). The pseudonym key is at least 32 random bytes, kept outside the repository in a file readable only by its owner, persistent across captures so that sessions can be compared, and replaced only by the owner. Raw packet capture to file is not implemented. | V-007 synthetic secret marker absent from outputs and logs |
| ST-008 | Bound runtime, memory and output size, with a default output cap of 10 MB and a hard cap of 1 GB per capture; handle cancellation and permission failures. | V-008 limits and failure tests |
| ST-009 | Provide independent probes and dated findings with commands and actual evidence. Independent means run by the owner on the run machine, or reviewed by a fresh Claude session that did not write the code under review. | V-009 independent execution and review |
| ST-010 | Produce reproducible offline fixtures and keep the requirements-to-tests matrix in docs/verification/coverage-matrix.md. Synthetic fixtures live under `tests/**/Fixtures/`. | V-010 clean build and test run |
| ST-011 | Export an agreed observation contract for the HMM work: symbol contract version 1 and its symbol sequences (docs/OBSERVATION_SCHEMA.md), written offline by `secrettrace symbols` without privileges. The HMM core is a copy of SecretModel's (owner decision 2026-12-13, src/SecretTrace.Model/PROVENANCE.md); SecretModel's requirement IDs SM-HMM-001 to SM-HMM-012 in the copied code and tests belong to ST-011 here. SecretModel itself is not changed by this repository. | V-011 every symbol of the contract is reachable and distinct, and an HMM from the copied core trains on contract sequences and round-trips its model file |
| ST-012 | At runtime, operate locally without telemetry, cloud services, packet injection or automatic network changes. Installation (SDK, libpcap, tcpdump, packages) is a separate, documented, owner-run step. | V-012 dependency and runtime review |
| ST-013 | Keep captured output for 7 days by default, then delete it. Delete only inside the designated trace directory (default `~/.local/share/secrettrace`, owner-only permissions), never elsewhere. | V-013 retention and deletion-boundary tests |

## Privileges
Live capture needs root or CAP_NET_RAW. Each capture command is run by the owner with `sudo` for that one command, approved per milestone. No `setcap`, no persistent group membership, no service running as root. Capture is a separate step from offline processing, which never needs privileges.

## Scope
Initial capture is limited to whatever WSL2 sees on the run machine. No VMware, port mirroring, wireless monitoring, Dell agent, active scanning or automatic blocking in the initial release. The HMM core (copied from SecretModel at M4) can be trained on symbol sequences, but training on real data, scoring thresholds and alerts are M5 research and not part of the initial release. Never capture on the Dell (BANK-VAULT). Anomalies are not proof of intrusion.

## Proposed stack
.NET 10, C#, libpcap, JSONL, MSTest. SecretTrace.Core takes no package dependencies (owner decision, 2026-12-12). The capture adapter, SecretTrace.Capture, is a minimal binding to Ubuntu's libpcap (`libpcap.so.0.8`) with no packages; SharpPcap was not chosen (owner decision, 2026-12-12). SecretTrace.Model (symbols and the copied HMM core) takes no package dependencies. Pin approved versions. MIT license.

## Acceptance
All applicable requirements must have recorded passing tests and meaningful negative controls. Unexecuted tests remain NOT RUN. See docs/VERIFICATION.md. README is authoritative; changes require owner approval.
