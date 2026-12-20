<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-19, from a capture the owner ran on BANK-MONITOR and commands Claude ran there afterwards. AI-generated. -->
# Finding: M1-03 / V-004 first capture on the new network (BANK-GATE in place)
Date / operator / commit / environment / requirement IDs: 2026-12-19, capture 22:39:15 to 22:39:45 UTC. Run by the owner (edwest19) by
hand with sudo on BANK-MONITOR (Dell Inspiron 15-3567, FIOS-CCA-01, Kubuntu 26.04, .NET SDK 10.0.405), build published from `main` at
2f55a39. Claude (Claude Opus 5.5), on the same machine, then read the session record through an address mask and ran a count-only script.
Requirement IDs: ST-003, ST-004, ST-005, ST-008.

Question and hypothesis: What does BANK-MONITOR see now that BANK-VAULT is behind BANK-GATE (README 0.12)? Hypothesis (ST-004): its own
traffic and other devices' broadcast and multicast, not their unicast traffic.

Approved scope and commands: the owner ran

```
sudo /home/e/.dotnet/dotnet /home/e/.local/lib/secrettrace/secrettrace.dll capture --interface enp2s0 --key /home/e/.config/secrettrace/pseudonym.key --out /home/e/.local/share/secrettrace --duration 30 --count 1000000
```

Claude did not read the observation file itself; a local script read it and printed only counts.

Expected result: stopped by duration, nothing dropped, own traffic labelled in and out, no TCP between other devices.

Actual sanitized output:
- `Capture c-20261219T223915Z-38d2014f: stopped by duration; 182 observations; libpcap received 182, dropped 0, interface dropped 0.`
- Session record: 30.1 s, privileges dropped, 176 parsed, 6 notIp, 0 malformed, 0 truncated, no errors or warnings. Files owner-only.
- Direction: 89 out, 85 in, 8 unknown.
- The 8 unknown: 6 non-IP frames (4 of 60 bytes, 2 of 42 bytes) and 2 ICMPv6 frames from one sender to one destination, neither of them
  an address of BANK-MONITOR. No TCP of unknown direction.

Negative control and result: none run. The old network's 30 s test (finding 2026-12-16-M1-02) had 15 unknown of 145 frames: 12 non-IP, 2
ICMPv6 and 1 UDP.

Limitations and alternative explanations:
- 30 seconds only. What FIOS-STB-01 and BANK-GATE send over hours is not known from this.
- The non-IP frames are probably ARP, and the two of 42 bytes probably BANK-MONITOR's own (its frames are seen before they are padded to
  60 bytes). The capture does not record enough to tell: schema version 1 gives non-IP frames no sender and no type.
- Seeing no BANK-VAULT traffic is expected behind BANK-GATE, and does not show that BANK-VAULT is quiet or clean. Traffic from
  BANK-VAULT to the internet does not reach BANK-MONITOR.
- BANK-MONITOR's own address did not change during the capture, so the direction fix (PR #25) was not exercised.

Conclusion / status / next safe action: agrees with README ST-004 on the new network, for 30 seconds. Because other devices are seen
mostly through non-IP frames, record ARP before a new baseline (README revision 0.13).

Owner approval: acceptance of this finding is the owner's merge of its pull request.
