<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-16, from the output of a capture the owner ran on BANK-MONITOR and pasted, and from commands Claude ran there afterwards. AI-generated. -->
# Finding: M1-02 / V-003, V-004, V-008 first capture on BANK-MONITOR (native, wired Ethernet)
Date / operator / commit / environment / requirement IDs: 2026-12-16, capture 23:02:09 to 23:02:39 UTC. The capture was run by the
owner (edwest19) by hand with sudo on BANK-MONITOR (Dell Inspiron 15-3567, FIOS-CCA-01, Kubuntu 26.04.1, kernel 7.0.0-48, .NET SDK
10.0.405, libpcap 1.10.6; finding 2026-12-16-ST-001), build published from `main` at 8097905. Claude (Claude Opus 5.5), in Claude
Code on the same machine, then read the session record and file modes, ran `symbols` and a count-only tally. Requirement IDs:
ST-003, ST-004, ST-005, ST-006, ST-007, ST-008, ST-013, ST-011.

Question and hypothesis: Does capture work natively on BANK-MONITOR's wired Ethernet (README 0.10), giving up root, writing owner-only
files, parsing Ethernet frames, and dropping nothing? Hypothesis (README ST-004): it sees BANK-MONITOR's own traffic plus other
devices' broadcast and multicast frames, not their unicast traffic.

Approved scope and commands (plan approved 2026-12-16, "yes, approved, go ahead with the probe and setup"):

```
sudo /home/e/.dotnet/dotnet /home/e/.local/lib/secrettrace/secrettrace.dll capture --interface enp2s0 --key /home/e/.config/secrettrace/pseudonym.key --out /home/e/.local/share/secrettrace --duration 30
dotnet ~/.local/lib/secrettrace/secrettrace.dll symbols --out ~/.local/share/secrettrace --capture c-20261216T230209Z-fd86b6b5
```

The owner was asked to browse a website or two during the 30 seconds. Claude never opened the observation or symbol files: capture
data is not sent to an AI service (CLAUDE.md). It read the session record (counters only, passed through an address mask) and ran a
local script that prints only counts per (ipVersion, transport, direction, source port class, destination port class).

Expected result: stopped by duration after about 30 s; privileges dropped; link type 1 (Ethernet); 0 dropped; owner-only files;
`symbols` uses every observation.

Actual sanitized output:
- Capture (owner's paste; one mistyped sudo password first): `Capture c-20261216T230209Z-fd86b6b5: stopped by duration; 145 observations;
  libpcap received 145, dropped 0, interface dropped 0. Only traffic that reached this one interface is included (not the whole network).`
- Session record (version 2): interface `enp2s0`, linkType 1, linkTypeSupported true, promiscuous false; limits 30 s, 1000 packets,
  128 bytes, 10,000,000 bytes; clock libpcap, microsecond; started 23:02:09.661980Z, ended 23:02:39.709619Z (30.05 s); stopReason
  duration; privilegesDropped true; 145 observations, 54,798 bytes; retentionDeleted 0; parse: 145 frames, 133 parsed, 12 notIp,
  0 truncated, 0 malformed, 0 unsupported link type, 0 later fragments; errors and warnings empty; visibility `selected-interface-only`.
- Files: trace folder `drwx------ e:e` (created by `capture` after giving up root); `.jsonl` 54,798 bytes and `.session.json` 754 bytes,
  both `-rw------- e:e`; 145 observation lines.
- `symbols`: `Wrote 1 sequences, 145 symbols, from 145 observations; 0 without a wire length were left out.` exit 0; symbol file
  `-rw------- e`, 541 bytes.
- Counts (ipVersion transport direction sourcePortClass destinationPortClass):

| Count | IP | Transport | Direction | Source port | Destination port |
|---|---|---|---|---|---|
| 52 | 6 | tcp | out | registered | well-known |
| 50 | 6 | tcp | in | well-known | registered |
| 12 | none | unknown | unknown | unknown | unknown |
| 6 | 4 | tcp | out | registered | well-known |
| 5 | 4 | tcp | in | well-known | registered |
| 4 | 6 | icmp | out | unknown | unknown |
| 3 | 6 | udp | in | well-known | dynamic |
| 3 | 6 | udp | out | dynamic | well-known |
| 2 | 4 | udp | in | dynamic | well-known |
| 2 | 4 | icmp | out | unknown | unknown |
| 2 | 6 | icmp | unknown | unknown | unknown |
| 1 | 6 | tcp | out | dynamic | well-known |
| 1 | 6 | tcp | in | well-known | dynamic |
| 1 | 6 | icmp | in | unknown | unknown |
| 1 | 4 | udp | unknown | registered | registered |

Negative control and result: none new in this run; the refusal of `any` and of a second key are in finding 2026-12-16-ST-001. The
counts contain no unicast exchange between two other machines (no TCP with unknown direction), as ST-004 predicts for a switch.

Limitations and alternative explanations:
- 30 seconds, one run. 115 TCP frames to and from well-known ports fit the owner's browsing; which sites is not recorded.
- The 15 frames with unknown direction (12 not IP, 2 ICMPv6, 1 IPv4 UDP between registered ports) are consistent with other devices'
  broadcast and multicast (ARP, neighbour discovery, discovery protocols) but could also include multicast that BANK-MONITOR sent;
  direction is unknown when neither end is a local address. Whether any came from BANK-VAULT is not known from counts.
- `promiscuous` false means the interface was not put in promiscuous mode by SecretTrace; another program could have done so.
- `retentionDeleted 0`: there was nothing to delete; live deletion is still not seen (ST-013).
- Steps after the capture were run by Claude, not by the owner.

Conclusion / status / next safe action: native capture works on BANK-MONITOR: Ethernet parsed, root given up, owner-only files, nothing
dropped, `symbols` complete. What it saw matches README ST-004 for wired Ethernet. Next (owner's choice): baseline hours on BANK-MONITOR,
then M5-02 with 50 and 10,000 iterations.

Owner approval: acceptance is the owner's merge of this finding's pull request.
