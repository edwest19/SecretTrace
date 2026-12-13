<!-- Written by Claude (Claude Opus 5.5, Anthropic), recording a review by a separate Claude agent, 2026-12-12. AI-generated. -->
# Finding: ST-012 / V-012 runtime dependency review (independent, ST-009)
Date / operator / commit / environment / requirement IDs: 2026-12-12, about 23:30 UTC. The reviewer was a separate Claude agent
(Claude Opus 5.5, general-purpose) started fresh for this review, with no part in writing the code and without the author's notes.
The owner chose this kind of reviewer on a card in the project thread at 23:28 UTC. Working tree: main at beb2a4c plus the uncommitted M3
changes (output cap, retention), in Claude's cloud Linux workspace. Requirement IDs: ST-012, ST-009, part of ST-007.

Question and hypothesis: At runtime, does SecretTrace stay local: no telemetry, cloud services, packet injection or automatic
network changes? Is anything written or deleted beyond the owner's own paths, or printed that ST-007 forbids?

Approved scope and commands: read-only. The reviewer read every `.cs` file and project file under `src/` plus `Directory.Build.props`,
using only read and search commands, with no network and no edits. It was asked eight questions: packages, network APIs,
telemetry/cloud, the full list of native calls, system changes, privilege handling, the deletion boundary, and output text.

Expected result: PASS on all eight.

Actual result (summary of the reviewer's report, which cites file and line for each point):
1. Packages: PASS. No PackageReference in `src/`; only project references; native libraries are only `libc.so.6` and `libpcap.so.0.8`.
2. Network: PASS. No HTTP, socket or DNS use; `System.Net` is used only for `IPAddress`; URLs appear only in comments.
3. Telemetry/cloud: PASS. None. The only environment reads are `SUDO_UID` and `SUDO_GID`.
4. Native calls: PASS. libc: getuid, geteuid, setgroups, setgid, setuid. libpcap: findalldevs, freealldevs, create, set_snaplen,
   set_promisc (only ever 0), set_timeout, activate, datalink, next_ex, stats, close, breakloop. Nothing that injects packets, writes
   capture files, sets monitor mode or changes the network.
5. System changes: PASS. No process start, setcap or chmod; writes only to the key path and the trace directory, never overwriting.
6. Privileges: **CONCERN**. Capture gives up root before any file is touched, but `keygen` and `prune` had no check: run with
   `sudo`, they would create a root-owned key or delete as root.
7. Deletion: PASS. Prune is limited as designed (top level, own names only, no links, owner-only directory). Notes: a file error
   during deletion was not caught.
8. Output text: PASS, with a caveat: an unhandled file error would print .NET's exception text, which can include file paths
   (not addresses, MACs, payload or libpcap text).

Negative control and result: the reviewer's checklist covered calls that must be absent (pcap_inject, pcap_sendpacket, pcap_dump,
pcap_set_rfmon); none is bound.

Limitations and alternative explanations: a code review, not a run-time network trace; it covers `src/` only, not the .NET runtime
or libpcap themselves. The reviewer is a model of the same family as the author, which ST-009 allows but is weaker than an owner run.

Conclusion / status / next safe action: ST-012 PASS by review. The two actionable items were fixed in the same M3 change:
`keygen` and `prune` now refuse to run as root (test `CapturePrivilegeTests.KeygenAndPrune_RefuseToRunAsRoot`, break ROOT-a), and file
errors during a capture now end with exit 1 and a fixed `file-failed` message (test
`CapturePrivacyTests.FileErrors_StopWithAFixedMessageThatNamesNoPath`, break FILEERR-a). An I/O error inside `prune` run on its own
is still not caught (known limitation).

Owner approval:
