<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-20, from a capture the owner ran on BANK-MONITOR and commands Claude ran there afterwards. AI-generated. -->
# Finding: M1-04 / V-005 first real capture with ARP recorded
Date / operator / commit / environment / requirement IDs: 2026-12-20, capture 01:41:17 to 01:41:47 UTC. Run by the owner (edwest19) by
hand with sudo on BANK-MONITOR (Dell Inspiron 15-3567, FIOS-CCA-01, Kubuntu 26.04, .NET SDK 10.0.405), build published from `main` at
d513c82. Claude (Claude Opus 5.5), on the same machine, then read the session record through an address mask, ran a count-only script and
ran `symbols`. Requirement IDs: ST-003, ST-004, ST-005, ST-006, ST-008, ST-011.

Question and hypothesis: Does README 0.13 work on real traffic? Hypothesis: ARP frames get the transport `arp`, two pseudonyms and a
direction, with BANK-MONITOR's own pseudonym the same as in its IPv4 traffic; `symbols` accepts the capture.

Approved scope and commands: the owner ran

```
sudo /home/e/.dotnet/dotnet /home/e/.local/lib/secrettrace/secrettrace.dll capture --interface enp2s0 --key /home/e/.config/secrettrace/pseudonym.key --out /home/e/.local/share/secrettrace --duration 30 --count 1000000
```

Claude ran `secrettrace symbols` on it without root. Claude did not read the observation file itself; a local script read it and printed
only counts.

Expected result: stopped by duration, nothing dropped, ARP recorded if any was seen, no TCP between other devices.

Actual sanitized output:
- `Capture c-20261220T014117Z-27f62266: stopped by duration; 215 observations; libpcap received 215, dropped 0, interface dropped 0.`
- Session record: 30.1 s, privileges dropped, 215 parsed, 0 notIp, 0 malformed, 0 truncated, no errors or warnings. Files owner-only.
- 9 ARP frames, all with sender and target pseudonyms, from 2 distinct senders: 2 out, 2 in, 5 unknown.
- Both outgoing ARP frames carry the one pseudonym BANK-MONITOR has in its outgoing IPv4 traffic. No ARP from another sender was marked out.
- The rest: 202 TCP (101 out, 101 in), 1 UDP in, 2 ICMPv6 (1 out, 1 unknown), 1 other IPv4 protocol (unknown). No TCP of unknown direction.
- `Wrote 1 sequences, 215 symbols, from 215 observations; 0 without a wire length were left out.`

Negative control and result: the 30 s capture of 2026-12-19 (finding 2026-12-19-M1-03), made before ARP was recorded, had 6 non-IP frames with
no sender; this one has none.

Limitations and alternative explanations:
- 30 seconds only. The one other ARP sender was not identified, and not every wired device was seen sending ARP.
- `unknown` on an ARP frame means that neither address is BANK-MONITOR's; it is not a fault.
- `train` and `score` were not run on version 3 symbols from a real capture. No address changed, so the direction fix was not exercised.
- BANK-VAULT's internet traffic is not visible here, so this says nothing about BANK-VAULT.

Conclusion / status / next safe action: ARP recording works on real traffic for 30 seconds. Start the new baseline in its own folder.

Owner approval: acceptance of this finding is the owner's merge of its pull request.
