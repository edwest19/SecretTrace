# SecretTrace

Passive network metadata collection for experimental behavioral modeling on Linux using C# and .NET. Part of the SecretBank research environment; SecretModel is the downstream HMM engine.

Status: proposed specification, revision 0.1, 2026-12-11. No implementation or test results are claimed. Owner approval establishes the baseline.

## Normative requirements

| ID | Requirement | Verification |
|---|---|---|
| ST-001 | Run on Ubuntu under WSL2 on Windows 10; record actual OS, SDK and architecture. | V-001 environment probe |
| ST-002 | Enumerate libpcap interfaces and require explicit interface selection. | V-002 valid and invalid interface |
| ST-003 | Capture passively using libpcap, with explicit duration and packet limits. | V-003 controlled local traffic and timeout |
| ST-004 | Report actual visibility, capture errors and available drop statistics; never claim full LAN visibility. | V-004 visibility experiment |
| ST-005 | Extract only approved packet metadata; reject or count unsupported and malformed packets safely. | V-005 synthetic fixtures including truncation |
| ST-006 | Export versioned JSONL observations with deterministic ordering and explicit unknown values. | V-006 schema and round-trip tests |
| ST-007 | Do not persist payloads or credentials; raw capture disabled by default. | V-007 synthetic secret marker absent from outputs and logs |
| ST-008 | Bound runtime, memory and output size; handle cancellation and permission failures. | V-008 limits and failure tests |
| ST-009 | Provide independent probes and dated findings with commands and actual evidence. | V-009 independent execution and review |
| ST-010 | Produce reproducible offline fixtures and a requirements-to-tests matrix. | V-010 clean build and test run |
| ST-011 | Export an agreed observation contract for SecretModel without changing its card model. | V-011 compatibility test after contract approval |
| ST-012 | Operate locally without telemetry, cloud services, packet injection or automatic network changes. | V-012 dependency and runtime review |

## Scope
Initial capture is limited to whatever WSL2 sees. No VMware, port mirroring, wireless monitoring, Dell agent, active scanning, automatic blocking or HMM implementation in the initial release. Anomalies are not proof of intrusion.

## Proposed stack
.NET 10, C#, libpcap, JSONL, MSTest. Evaluate SharpPcap and PacketDotNet against a minimal native binding before approving dependencies. Pin approved versions. MIT license proposed, subject to owner approval.

## Acceptance
All applicable requirements must have recorded passing tests and meaningful negative controls. Unexecuted tests remain NOT RUN. See docs/VERIFICATION.md. README is authoritative; changes require owner approval.
