<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-13, as an independent review (ST-009). AI-generated. -->
# Finding: ST-009 / V-009 independent review of main at 1d09047 (instructions, records, code and tests)

Date / operator / commit / environment / requirement IDs: 2026-12-13, 04:13 to about 04:50 UTC (the evening of 2026-12-12 on
Long Island). Reviewer: Claude (Claude Opus 5.5, Anthropic) in a new claude.ai conversation that the owner (edwest19) started for
this review. The reviewer wrote none of SecretTrace, saw no earlier session's notes beyond what is committed, and chose its own
questions; the owner asked for an evaluation of the project setup, the prompts and the instructions. Commit: `main` at 1d09047
(merge of PR #8), cloned from GitHub. Environment: Claude's cloud Linux workspace, Ubuntu 24.04.5 LTS, kernel 6.18.44 x86_64,
glibc 2.39. Installed in that workspace with apt: libpcap0.8t64 and libpcap0.8-dev 1.10.4-4.1ubuntu3.2, tcpdump
4.99.4-3ubuntu4.24.04.1, dotnet-sdk-10.0 10.0.116-0ubuntu1~24.04.1 (the same libpcap and SDK versions as win10dev). Python 3.13.18.
Nothing ran on win10dev, the Lenovo or the Dell. Requirement IDs: ST-009 (this review), ST-003, ST-005, ST-007, ST-008, ST-010,
ST-012, ST-013, and the instruction files (CLAUDE.md, prompts/, PROJECT_HANDOFF.md).

Question and hypothesis:
1. When a new Claude session reads this repository, do CLAUDE.md, prompts/ and PROJECT_HANDOFF.md send it to the current work,
   and do the docs agree with each other and with the owner's recorded decisions?
2. Do the build, tests, golden fixture and breaks reproduce outside the sessions that wrote them?
3. Does the capture path behave as documented when it calls the real libpcap instead of the fake one in the tests?

Hypothesis: 2 holds. 1 and 3 may not, because the instructions were written for M0 and every recorded capture test uses a fake
libpcap.

Approved scope and commands: the owner asked for the review in the conversation on 2026-12-13 at 04:13 UTC, and for this finding
and a draft CLAUDE.md at 04:40 UTC. Read-only on the repository: anonymous shallow clone, no commit, push or pull request. Break
results went to /tmp, not to docs/verification/break-run.json. Every file in the repository was read. Captures ran only in the
workspace, only on a temporary tun interface fed with synthetic frames (documentation addresses, RFC 5737). No real traffic was
captured.

Commands, in the workspace (the probe programs are listed below):

```
GIT_LFS_SKIP_SMUDGE=1 git clone --depth 1 https://github.com/edwest19/secrettrace
git fetch --depth=200 origin main                     # history: all 24 commits
apt-get install -y libpcap0.8t64 libpcap0.8-dev dotnet-sdk-10.0 tcpdump     # workspace only
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet test SecretTrace.slnx -c Release
python3 -I tools/golden/pseudonyms.py
python3 -I tools/breaks/run_breaks.py --repo . --work /tmp/st-breaks --breaks docs/verification/breaks.json \
    --record /tmp/st-break-sample.json --where "independent review sample, fresh cloud workspace" \
    --ids PARSE-a,PRIVS-e,OUT-a,RET-c,LEAK-a
gcc -O2 -o dlt dlt.c -lpcap && ./dlt                  # savefiles with LINKTYPE 101, 228, 1, 113, 276, 229
gcc -o tun tun.c -lpcap && ./tun                      # live tun interface: what pcap_datalink() returns
dotnet publish src/SecretTrace.Cli -c Release -o /opt/secrettrace
./tunfeed 12 &                                        # one 36-byte IPv4/UDP frame every 200 ms into sttest0
runuser -u ubuntu -- env HOME=/home/ubuntu dotnet /opt/secrettrace/secrettrace.dll keygen --key /home/ubuntu/st/pseudonym.key
dotnet /opt/secrettrace/secrettrace.dll interfaces
env SUDO_UID=1000 SUDO_GID=1000 HOME=/home/ubuntu dotnet /opt/secrettrace/secrettrace.dll capture --interface sttest0 \
    --key /home/ubuntu/st/pseudonym.key --out /home/ubuntu/st/traces --duration 5
grep -c SECRET /home/ubuntu/st/traces/*; stat -c '%a %U %n' /home/ubuntu/st/traces /home/ubuntu/st/traces/*
dotnet run -c Release                                 # control: one frame through ObservationBuilder as link type 101 and 12
```

The capture ran as root with `SUDO_UID` and `SUDO_GID` set by hand (uid 1000 is the workspace account `ubuntu`), not through
`sudo` itself.

<details><summary>Probe programs (not part of the repository)</summary>

`dlt.c`: writes a one-packet savefile with a given LINKTYPE, opens it with libpcap and prints `pcap_datalink()`.

```c
#include <pcap/pcap.h>
#include <stdio.h>
#include <stdint.h>
static void probe(uint32_t linktype, const char *path) {
  FILE *f = fopen(path, "wb");
  uint32_t gh[6] = {0xa1b2c3d4, 0x00040002, 0, 0, 65535, linktype};
  fwrite(gh, 4, 6, f);
  unsigned char ip[20] = {0x45,0,0,20, 0,0,0,0, 64,17,0,0, 10,0,0,1, 10,0,0,2};
  uint32_t ph[4] = {0, 0, 20, 20};
  fwrite(ph, 4, 4, f); fwrite(ip, 1, 20, f); fclose(f);
  char err[PCAP_ERRBUF_SIZE];
  pcap_t *p = pcap_open_offline(path, err);
  if (!p) { printf("open failed: %s\n", err); return; }
  printf("file LINKTYPE %u -> pcap_datalink() = %d (%s)\n", linktype, pcap_datalink(p), pcap_datalink_val_to_name(pcap_datalink(p)));
  pcap_close(p);
}
int main(void) {
  printf("%s\n", pcap_lib_version());
  probe(101, "raw101.pcap"); probe(228, "ipv4.pcap"); probe(1, "eth.pcap");
  probe(113, "sll.pcap"); probe(276, "sll2.pcap"); probe(229, "ipv6.pcap");
  return 0;
}
```

`tun.c`: creates the tun interface `sttest0`, activates it with libpcap and prints `pcap_datalink()`.

```c
#include <fcntl.h>
#include <linux/if.h>
#include <linux/if_tun.h>
#include <sys/ioctl.h>
#include <sys/socket.h>
#include <string.h>
#include <stdio.h>
#include <unistd.h>
#include <pcap/pcap.h>
int main(void) {
  int fd = open("/dev/net/tun", O_RDWR);
  if (fd < 0) { perror("open tun"); return 1; }
  struct ifreq ifr; memset(&ifr, 0, sizeof ifr);
  ifr.ifr_flags = IFF_TUN | IFF_NO_PI; strcpy(ifr.ifr_name, "sttest0");
  if (ioctl(fd, TUNSETIFF, &ifr) < 0) { perror("TUNSETIFF"); return 1; }
  int s = socket(AF_INET, SOCK_DGRAM, 0);
  if (ioctl(s, SIOCGIFFLAGS, &ifr) == 0) { ifr.ifr_flags |= IFF_UP; ioctl(s, SIOCSIFFLAGS, &ifr); }
  char err[PCAP_ERRBUF_SIZE];
  pcap_t *p = pcap_create("sttest0", err);
  int r = pcap_activate(p);
  if (r < 0) { printf("activate failed %d: %s\n", r, pcap_geterr(p)); return 1; }
  printf("live tun sttest0 -> pcap_datalink() = %d (%s)\n", pcap_datalink(p), pcap_datalink_val_to_name(pcap_datalink(p)));
  pcap_close(p); close(fd); return 0;
}
```

`tunfeed.c`: creates `sttest0`, brings it up and writes the same synthetic IPv4/UDP frame into it every 200 ms for N seconds:
192.0.2.1 port 50000 to 198.51.100.2 port 53, 8-byte payload `SECRET!!` (the marker).

```c
#include <fcntl.h>
#include <linux/if.h>
#include <linux/if_tun.h>
#include <sys/ioctl.h>
#include <sys/socket.h>
#include <string.h>
#include <stdio.h>
#include <stdlib.h>
#include <unistd.h>
int main(int argc, char **argv) {
  int seconds = argc > 1 ? atoi(argv[1]) : 8;
  int fd = open("/dev/net/tun", O_RDWR);
  struct ifreq ifr; memset(&ifr, 0, sizeof ifr);
  ifr.ifr_flags = IFF_TUN | IFF_NO_PI; strcpy(ifr.ifr_name, "sttest0");
  if (ioctl(fd, TUNSETIFF, &ifr) < 0) { perror("TUNSETIFF"); return 1; }
  int s = socket(AF_INET, SOCK_DGRAM, 0);
  ioctl(s, SIOCGIFFLAGS, &ifr); ifr.ifr_flags |= IFF_UP | IFF_RUNNING; ioctl(s, SIOCSIFFLAGS, &ifr);
  fprintf(stderr, "sttest0 up\n");
  unsigned char pkt[36] = {0x45,0,0,36, 0,1,0,0, 64,17,0,0, 192,0,2,1, 198,51,100,2,
                           0xC3,0x50, 0x00,0x35, 0,16, 0,0, 'S','E','C','R','E','T','!','!'};
  for (int i = 0; i < seconds * 5; i++) { write(fd, pkt, sizeof pkt); usleep(200000); }
  return 0;
}
```

Control program (`Program.cs` in a console project that references `src/SecretTrace.Core`):

```csharp
using SecretTrace.Core;
byte[] frame = [0x45,0,0,36, 0,1,0,0, 64,17,0,0, 192,0,2,1, 198,51,100,2,
                0xC3,0x50, 0x00,0x35, 0,16, 0,0, (byte)'S',(byte)'E',(byte)'C',(byte)'R',(byte)'E',(byte)'T',(byte)'!',(byte)'!'];
byte[] key = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();
using var pseudonymizer = new Pseudonymizer(key);
foreach (int linkType in new[] { 101, 12 })
{
    var builder = new ObservationBuilder("control", "sttest0", pseudonymizer, new DirectionResolver([]));
    var observation = builder.Build(new CapturedFrame(0, DateTimeOffset.UnixEpoch, linkType, frame.Length, frame));
    Console.WriteLine($"linkType {linkType}: supported={LinkTypes.IsSupported(linkType)} parsed={builder.Counters.Parsed} unsupported={builder.Counters.UnsupportedLinkType}");
    Console.WriteLine("  " + ObservationJsonl.Serialize(observation));
}
```

</details>

Expected result: 82 tests pass; the golden pseudonyms match the recorded values; each sampled break makes its named test fail. On a
raw-IP interface, which ST-005 lists as supported, frames are parsed. The capture writes owner-only files with no payload or
address and gives up root. CLAUDE.md sends a new session to the current milestone.

Actual sanitized output:

### Runs

- `git status --porcelain`: empty, so the break runner ran without `--allow-uncommitted`.
- `dotnet test SecretTrace.slnx -c Release`: `Passed!  - Failed: 0, Passed: 82, Skipped: 0, Total: 82, Duration: 14 s`.
- `tools/golden/pseudonyms.py`: `p-b6a72c4699145fe2`, `p-2c48683a3917db2e`, `p-4d90528a0456dd8e`, `p-0933e353ca8f3b4d`, the values
  in docs/verification/README.md.
- Breaks: `baseline: 82 test cases passed`, then:

  | Break | Requirement | Test seen failing | Expected failures seen |
  |---|---|---|---|
  | PARSE-a | ST-005 | HeaderParserTests.VlanTags_OneAndTwoAreSkipped_ThreeIsMalformed | true |
  | PRIVS-e | ST-008 | CapturePrivilegeTests.FailedDrop_StopsWithNothingWritten | true |
  | LEAK-a | ST-007 | CapturePrivacyTests.CaptureOutputs_NeverContainPayloadsAddressesOrMacs | true |
  | OUT-a | ST-008 | LimitsTests.Capture_StopsBeforeALineWouldCrossTheOutputCap | true |
  | RET-c | ST-013 | RetentionTests.Prune_NeverTouchesOtherNamesSubfoldersOrLinks | true |

- `./dlt`:
  ```
  libpcap version 1.10.4 (with TPACKET_V3)
  file LINKTYPE 101 -> pcap_datalink() = 12 (RAW)
  file LINKTYPE 228 -> pcap_datalink() = 228 (IPV4)
  file LINKTYPE 1 -> pcap_datalink() = 1 (EN10MB)
  file LINKTYPE 113 -> pcap_datalink() = 113 (LINUX_SLL)
  file LINKTYPE 276 -> pcap_datalink() = 276 (LINUX_SLL2)
  file LINKTYPE 229 -> pcap_datalink() = 229 (IPV6)
  ```
  `/usr/include/pcap/dlt.h`: `#define DLT_RAW 14` under `#ifdef __OpenBSD__`, otherwise `#define DLT_RAW 12`.
- `./tun`: `live tun sttest0 -> pcap_datalink() = 12 (RAW)`.
- `keygen`: `Created a new 32-byte pseudonym key, readable only by you. Keep it outside the repository.`
- `interfaces`: listed `sttest0  up,running`, `any  up,running  (not allowed)`, `lo  up,running,loopback`, the workspace's own
  `eth0` and down pseudo-devices. Names and state only, no addresses.
- `capture` on sttest0, exit 0:
  ```
  Capture c-20261213T041748Z-ddd7b65c: stopped by duration; 25 observations; libpcap received 25, dropped 0, interface dropped 0. Only traffic that reached this one interface is included (not the whole network).
  {"sessionSchemaVersion":2,"captureId":"c-20261213T041748Z-ddd7b65c","interfaceName":"sttest0","linkType":12,"linkTypeSupported":false,"promiscuous":false,"limits":{"durationSeconds":5,"packetCount":1000,"snapLength":128,"maxOutputBytes":10000000},"clock":{"source":"libpcap","precision":"microsecond"},"startedUtc":"2026-12-13T04:17:48.444536Z","endedUtc":"2026-12-13T04:17:53.482781Z","stopReason":"duration","privilegesDropped":true,"observationsWritten":25,"observationBytes":8890,"retentionDeleted":0,"parse":{"frames":25,"parsed":0,"truncated":0,"malformed":0,"unsupportedLinkType":25,"notIp":0,"laterFragments":0},"libpcapStats":{"received":25,"dropped":0,"interfaceDropped":0},"errors":[],"warnings":[],"visibility":"selected-interface-only"}
  ```
  First observation line (all 25 have the same unknowns):
  ```
  {"schemaVersion":1,"sequence":0,"timestampUtc":"2026-12-13T04:17:48.630970Z","captureId":"c-20261213T041748Z-ddd7b65c","interfaceId":"sttest0","direction":"unknown","ipVersion":null,"transport":"unknown","sourceId":null,"destinationId":null,"sourcePortClass":"unknown","destinationPortClass":"unknown","wireLength":36,"capturedLength":36,"tcpFlags":null}
  ```
  `grep -c SECRET`: 0 in the `.jsonl`, 0 in the `.session.json`. `stat`: trace directory `700 ubuntu`, both files `600 ubuntu`.
- Control program:
  ```
  linkType 101: supported=True parsed=1 unsupported=0
    {"schemaVersion":1,"sequence":0,"timestampUtc":"1970-01-01T00:00:00.000000Z","captureId":"control","interfaceId":"sttest0","direction":"unknown","ipVersion":4,"transport":"udp","sourceId":"p-1b7fac6f9fb86d0b","destinationId":"p-b22412d261feb871","sourcePortClass":"dynamic","destinationPortClass":"well-known","wireLength":36,"capturedLength":36,"tcpFlags":null}
  linkType 12: supported=False parsed=0 unsupported=1
    {"schemaVersion":1,"sequence":0,"timestampUtc":"1970-01-01T00:00:00.000000Z","captureId":"control","interfaceId":"sttest0","direction":"unknown","ipVersion":null,"transport":"unknown","sourceId":null,"destinationId":null,"sourcePortClass":"unknown","destinationPortClass":"unknown","wireLength":36,"capturedLength":36,"tcpFlags":null}
  ```
- History: 24 commits on `main`; all 15 commits by Claude carry a `Co-Authored-By: Claude Opus 5.5` trailer.

### Review items (owner decision needed)

Each item names the files involved and proposes a resolution. None is resolved here.

**D. Defects**

| # | Where | What | Proposed resolution |
|---|---|---|---|
| D1 | README.md ST-005 ("raw IP (101, 228, 229)"); src/SecretTrace.Core/LinkTypes.cs line 11 (`Raw = 101`); tests using `LinkTypes.Raw`: HeaderParserTests.cs lines 71, 72, 216, 251, PrivacyTests.cs line 47 | 101 is `LINKTYPE_RAW`, the number stored in savefiles. `pcap_datalink()` returns DLT values, and `DLT_RAW` is 12 on Linux (14 only on OpenBSD); CaptureHandle.cs line 37 already says the handle's link type is the DLT. For every other supported type the two numberings are equal (1, 113, 228, 229, 276 above). On a live raw-IP interface every frame is counted as `unsupportedLinkType` with all fields unknown (capture above), while the parser handles the same bytes correctly as 101 (control above). Tests pass because the fake libpcap returns whatever number a test gives it. No win10dev interface is raw IP today (interface list in 2026-12-12-M1-01), so no recorded data is affected; a VPN, WireGuard or other tun interface would be. | README revision of ST-005 naming the values `pcap_datalink()` returns: Ethernet 1, raw IP 12 (`DLT_RAW`), 228, 229, SLL 113, SLL2 276. Whether to also keep 101, which `pcap_datalink()` does not return on Linux, is the owner's choice. Then `LinkTypes.Raw` = 12, tests and a break. Until then, the coverage matrix could show ST-005 as FAIL for raw IP instead of PASS. |
| D2 | tests/SecretTrace.Tests/CaptureFakes.cs; docs/verification/coverage-matrix.md lines 11 to 13; docs/verification/README.md (no libpcap in the workspace that ran the recorded breaks) | No test touches the real libpcap. The fakes encode the author's model of libpcap, and the breaks change code, not that model, so D1 passed all 82 tests and all 105 breaks. Live checks on win10dev only see Ethernet. | A test lane that loads the real `libpcap.so.0.8` without privileges: the test writes a small synthetic savefile at run time (nothing committed; .gitignore ignores `*.pcap`), opens it with `pcap_open_offline` and checks `pcap_datalink()`, the packet header layout and the frames read through `CaptureHandle`. Reading a synthetic file in a test is not raw capture to file (ST-007). Owner decisions: a new native call (changes the list in docs/PACKET_CAPTURE.md and the ST-012 review), and where libpcap is missing the test must report NOT RUN, never PASS. |

**I. Instructions an AI session reads**

| # | Where | What | Proposed resolution |
|---|---|---|---|
| I1 | CLAUDE.md line 4; prompts/02_CLAUDE_DISCOVERY.md lines 4 and 61; PROJECT_HANDOFF.md line 8 | CLAUDE.md says "Start with prompts/02_CLAUDE_DISCOVERY.md". That prompt is M0: "discovery only", "You write no product code", "do not start M1". M0, M1 and M3 are approved. A new session that follows CLAUDE.md literally either repeats discovery or has to ignore its first instruction. | CLAUDE.md sends each session to PROJECT_HANDOFF.md "Next safe action" and to the prompt for the current milestone, and marks 02 as historical. A draft CLAUDE.md is delivered with this finding. |
| I2 | prompts/ | Only `02` exists: no `01`, no prompt for M1, M2, M3 or M4. Findings refer to instructions "as sent in the thread" (2026-12-12-M1-01 line 12) and chosen "on a card in the project thread" (2026-12-12-ST-012 line 5). The repository does not show how the M1 to M3 sessions were directed. | Commit each milestone's prompt before the milestone starts (for example `prompts/03_M4_CONTRACT.md`), and keep review prompts for ST-009 there too. |
| I3 | prompts/02_CLAUDE_DISCOVERY.md line 21 | "For each of ST-001 to ST-012": ST-013 was added in README revision 0.2. | Fix it if 02 is kept as a template; otherwise marking it historical (I1) covers it. |
| I4 | CLAUDE.md line 2; prompts/02 line 10; docs/MANIFESTO.md line 6; docs/OBSERVATION_SCHEMA.md lines 1, 2 and 30 | The order of authority is spread over several files: README "is normative"; the handoff "wins over anything you remember"; README "is the master specification". OBSERVATION_SCHEMA.md is normative through ST-005 and ST-006 but is titled "(draft)", and its first paragraph still lists "Proposed fields" with "interfaceId (opaque)", while session record v1 makes `interfaceName` "also the observations' interfaceId". | A precedence list in CLAUDE.md (in the draft). Retitle OBSERVATION_SCHEMA.md to say which versions are approved and that the SecretModel contract is not frozen, and mark the first paragraph as the original proposal. |
| I5 | docs/PACKET_CAPTURE.md line 2; docs/ARCHITECTURE.md lines 4 and 6; docs/MANIFESTO.md lines 4 and 6; docs/PRIVACY.md line 2; docs/NETWORK_TOPOLOGY.md line 9; docs/NETWORK_VISIBILITY.md line 2 | Background docs still give instructions that later decisions overrode: "do not write a native binding merely to avoid a package" (the owner chose an own binding, README "Proposed stack"); `tools/InterfaceProbe` and `tools/CaptureProbe` (not in the repository; tools/ holds `breaks/` and `golden/`); "must not duplicate HMM math" (open decision 1 in PROJECT_HANDOFF.md leans the other way); "The Lenovo is the research machine" and "ChatGPT plans and engineers prompts; Copilot creates the repository" (Claude wrote prompts/02 and the handoff); "Propose retention" (ST-013 is decided); topology and visibility name only the Lenovo, not win10dev. An AI reader weighs these like current rules. | One status line at the top of each background doc, for example "Background. Where this differs from README.md or PROJECT_HANDOFF.md, those win.", plus fixes to the specific lines. Alternatively, one decision log that these docs point to. |
| I6 | PROJECT_HANDOFF.md lines 12, 18 and 28 | Line 18 says tcpdump and libpcap "are not installed" and that README and docs/LINUX_ENVIRONMENT.md "still name the Lenovo T460 as the target and need updating"; line 28 says both are installed, and both docs now name win10dev. Line 12, "Last commit read: f8a6a6b", is behind `main` (29dfb80, merged as 1d09047). | Rewrite "Current state" in full each session, and keep dated history only in the session log. |
| I7 | README.md line 14; docs/findings/2026-12-13-M3-01-live-output-cap-and-prune.md | Dates are UTC but no file says so. README revision 0.4 and the M3 finding are dated 2026-12-13; commit 29dfb80 is 2026-12-13 02:06 UTC, which is 2026-12-12 21:06 on Long Island. The findings give times in UTC, but nothing says that dates and file names are UTC too. | "All dates and times are UTC" in CLAUDE.md (in the draft). |
| I8 | CLAUDE.md line 4; README.md line 14 | Since revision 0.4 the owner's merge of a milestone pull request is the owner's approval of that milestone. CLAUDE.md still says only "Stop for approval at each milestone". | CLAUDE.md states what counts as approval (in the draft). |
| I9 | headers of the files Claude wrote | Three authorship forms: "Claude (Opus 5.5)" (2026-12-12-ST-001), "Claude (Claude Opus 5.5, Anthropic)" (other findings), "Claude Opus 5.5 (Anthropic)" (code and verification records). The owner is "Gump" in one finding and "edwest19" elsewhere. Minor. | One form in CLAUDE.md (in the draft, the form the code already uses). |

**P. Records and process**

| # | Where | What | Proposed resolution |
|---|---|---|---|
| P1 | docs/VERIFICATION.md line 5; docs/findings/; README.md revision table; PROJECT_HANDOFF.md line 8 | VERIFICATION.md: each milestone "requires a findings document and updated handoff. Do not advance without owner approval." There is no M2 finding and no recorded M2 approval; the handoff says M2 "was allowed to run first and is merged (PR #1)". M3 was then approved. | The owner decides whether to record M2 with a finding (from the 2026-12-12 records in docs/verification/README.md and break-run.json) and an approval line, or to record that M2 was folded into M1 and M3. |
| P2 | docs/verification/coverage-matrix.md, "Requirement status"; tests/SecretTrace.Tests/VerificationTests.cs | The status table has no row for ST-001, ST-009 or ST-011. `CoverageMatrix_ListsEveryTestAndOnlyRealTests` checks tests against the matrix, not requirements. | Add the three rows (ST-001 met for win10dev per 2026-12-12-ST-001; ST-009 citing the independent findings; ST-011 deferred to M4) and an assertion that every README requirement ID has a status row. |
| P3 | docs/findings/2026-12-12-ST-012-runtime-review.md lines 3 to 5, 12, 36 and 44; docs/findings/2026-12-12-ST-004-visibility-experiment.md line 70 | The ST-012 reviewer was started by the session that wrote the code, which also wrote its eight questions; the finding itself calls this weaker than an owner run. Its "Owner approval" line is empty while the matrix shows ST-012 PASS. The ST-004 finding's approval line is also empty. | Record in every review who started the reviewer and who wrote its questions (in the draft CLAUDE.md). Whether ST-009 should require a reviewer that the owner starts from a prompt in prompts/ is a README change for the owner. |
| P4 | git history; docs/findings/2026-12-13-M3-01-live-output-cap-and-prune.md line 48 | From the first commit (a5d7cfe, 2026-12-12 17:26 UTC) to the recorded M3 approval (29dfb80, 2026-12-13 02:06 UTC) was about 8 h 40 min, covering M0 to M3. PR #7 was merged at 01:57 UTC and M3 approved at 02:05 UTC. The owner's approval is the project's main control (README, CLAUDE.md). Timestamps do not show how carefully anything was read; this is an observation, not a finding of fault. | Open every pull request with a short "What you are approving" list: decisions, requirement or schema changes, new dependencies or native calls, commands to run with sudo, and anything NOT RUN (in the draft CLAUDE.md). |
| P5 | global.json; docs/verification/README.md; docs/findings/2026-12-12-M1-01 | README says "Pin approved versions". global.json names 10.0.100 with `rollForward: latestFeature`, and results are recorded on SDK 10.0.405 (cloud workspace) and 10.0.116 (win10dev). This review reproduced 82 of 82 on 10.0.116. | The owner decides whether `latestFeature` counts as pinned or pins the feature band used on win10dev. |

### Confirmed

- V-010: clean Release build and full test run reproduced on SDK 10.0.116, 82 of 82, by a session that did not write the code.
- The golden pseudonyms reproduce from the Python standard library.
- The break harness works outside the sessions that wrote it: 5 of 5 sampled breaks made their named tests fail.
- On the synthetic interface, the capture path did what the docs say: root given up (`privilegesDropped: true`); directory 700 and
  files 600, owned by the account named in `SUDO_UID`; the payload marker absent from both files although it was inside the
  128-byte snap length; no address in the console output or the session record; session record version 2 with fields in the
  documented order; a 5 s capture ended after 5.04 s; libpcap counters reported as libpcap gave them; `interfaces` printed names and
  state only and marked `any` as not allowed.
- Commit metadata reports AI authorship (all Claude commits carry a Co-Authored-By trailer).

Negative control and result:
- The control program gives the same 36 bytes to `ObservationBuilder` twice. As link type 101 they parse as IPv4/UDP with
  pseudonyms and port classes; as link type 12 they are unsupported with every field unknown. The parser is correct; only the
  link-type number is wrong.
- The savefile probe shows only 101 changes on the way through libpcap; 1, 113, 228, 229 and 276 come back unchanged, so the other
  supported link types are not affected.
- The five breaks are negative controls for their tests: each test failed against the broken code and passed against `main`.
- The payload marker `SECRET!!` was present in every captured frame and absent from both output files.

Limitations and alternative explanations:
- The workspace is not win10dev: a different kernel (6.18.44, not the WSL2 6.18.40.1), the same libpcap and SDK packages. D1 does
  not depend on the kernel: the savefile probe uses no network interface, and `DLT_RAW` comes from libpcap's own definitions.
- `sudo` was simulated with `SUDO_UID` and `SUDO_GID` as root; sudo's own handling of the environment was not tested.
- Only 5 of the 105 breaks ran. Their record is in /tmp; docs/verification/break-run.json is unchanged.
- The reviewer is the same model as the author (Claude Opus 5.5). ST-009 allows this, and it is weaker than an owner run, but here the
  questions were chosen by the reviewer, not by the author.
- I1 to I9 are judgments about how an AI reader would act on the instructions. No new session was started against CLAUDE.md to
  test them.
- SecretBank, SecretModel and SecretPrinter were not read.

Conclusion / status / next safe action:
- V-009: this is an independent review by a fresh Claude session that did not write the code under review. It reproduced V-010 and
  confirmed the capture path's privacy and privilege behavior on a synthetic interface (workspace evidence, not win10dev).
- D1: ST-005 raw-IP support FAILS on a live raw-IP interface (link type 12). The recorded PASS for ST-005 holds for Ethernet, SLL,
  SLL2, 228 and 229 only.
- The instruction layer (I1 to I9) has fallen behind the project since M0. The main risk is I1: CLAUDE.md sends a new session to the
  finished M0 prompt.
- Next safe action: the owner decides D1 and D2, I1 to I9 and P1 to P5, and reviews the draft CLAUDE.md delivered with this finding.
  Then a session implements the agreed D1 fix with tests and a break, through a pull request. A useful check after the new
  CLAUDE.md is committed: start a fresh Claude Code session with only "Read CLAUDE.md and begin" and record where it goes.

Owner approval: accepted by the owner (edwest19) on 2026-12-13 at 17:54 UTC, in the project thread: ST-009 is PASS. D1, I1, I3, I4, I6 to I9 and P2 were addressed in PR #10 (merged 2026-12-13). D2, I2, I5, P1, P3, P4 and P5 are still open.
