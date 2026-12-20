# Observation contract (draft)
JSONL UTF-8, one metadata record per observed packet. Proposed fields: schemaVersion (1), sequence (integer), timestampUtc (ISO 8601), captureId (opaque), interfaceId (opaque), direction (in/out/unknown relative to WSL), ipVersion (4/6/null), transport (tcp/udp/icmp/other/unknown), sourceId and destinationId (local pseudonyms or null), sourcePortClass and destinationPortClass (well-known/registered/dynamic/unknown), wireLength and capturedLength (nonnegative integers or null), tcpFlags (integer or null). No payload, DNS names, URLs, MAC addresses or raw IPs in exported datasets. Keep pseudonym mapping private if needed. Record session metadata separately including capture limits, interface type, clock and drops.

Illustrative synthetic record (not a measured trace):
```json
{"schemaVersion":1,"sequence":1,"timestampUtc":"2026-12-11T00:00:00Z","captureId":"synthetic-1","interfaceId":"if-1","direction":"out","ipVersion":4,"transport":"tcp","sourceId":"device-a","destinationId":"device-b","sourcePortClass":"dynamic","destinationPortClass":"well-known","wireLength":60,"capturedLength":60,"tcpFlags":2}
```
Validate ranges and unknown handling. Freeze contract only after inspecting SecretModel's actual input format. No assumption that packet symbols match the card model.

## Version 1 details (owner approved 2026-12-12)
Implemented in SecretTrace.Core (`ObservationJsonl`, `ObservationRules`); the contract with SecretModel is still not frozen (ST-011).
- Fields are always written in the order listed above, with no spaces. Unknown values are explicit `null` (or `"unknown"` for direction, transport and port classes), never left out.
- `timestampUtc` is UTC with exactly six fractional digits, e.g. `2026-12-11T00:00:00.000000Z`. Finer precision is dropped.
- Every frame gets a record, including non-IP frames such as ARP and frames on unsupported link types; those have `ipVersion` null and every IP and transport field unknown.
- `tcpFlags` is the 8-bit TCP flags byte (CWR to FIN), present only when `transport` is `tcp` and the TCP header was captured.
- `direction` is `out` when only the source is one of the machine's own addresses on the captured interface, `in` when only the
  destination is, and `unknown` otherwise. The own addresses are read when the capture starts and, from 2026-12-19, again before
  a frame is labelled once 10 s have passed since the last reading; addresses gained are added, and none is removed until the
  capture ends. Traffic on a new address can be `unknown` for up to about 10 s. Captures made by earlier builds read the addresses only
  once (finding 2026-12-19-M5-03).
- `sourceId`/`destinationId` are `p-` plus the first 8 bytes of HMAC-SHA256(local key, address bytes) in lowercase hex.
- `transport` is `other` for an IP protocol that is not TCP, UDP or ICMP (ICMPv6 inside IPv6), and `unknown` when it could not be read. Ports are `unknown` for non-first fragments, truncated transport headers and protocols without ports.
- `capturedLength` is never larger than `wireLength`. `sequence` is a nonnegative integer that strictly increases within a file.

## Observation schema version 2 (README revision 0.13, proposed 2026-12-19)
Written by Claude (Claude Opus 5.5) for ST-005 and ST-006, from finding 2026-12-19-M1-03. The fields, their order and every rule are
those of version 1, except:

| Change | Meaning |
|---|---|
| `schemaVersion` | `2` |
| `transport` | may also be `arp`, for every frame whose EtherType is ARP (0x0806). Then `ipVersion` and `tcpFlags` are null and both port classes are `unknown`. |
| `sourceId`, `destinationId` of ARP | pseudonyms of the sender's and target's IPv4 address, made as for IP, so one device has the same pseudonym in both. They are null when the frame is cut off (counted `truncated`) or is not ARP for IPv4 over Ethernet (counted `malformed`). |
| `direction` of ARP | from those two addresses, by the same rule |

Whether an ARP frame is a request or a reply is not recorded, and its MAC addresses are never read. A good ARP frame counts as `parsed`
in the session record, no longer as `notIp`, which now means neither IPv4, IPv6 nor ARP. The reader accepts only version 2, so
`symbols` refuses an earlier capture, naming the field `schemaVersion`.

```
{"schemaVersion":2,"sequence":3,"timestampUtc":"2026-12-11T00:00:01.000000Z","captureId":"synthetic-1","interfaceId":"if-1","direction":"out","ipVersion":null,"transport":"arp","sourceId":"p-b6a72c4699145fe2","destinationId":"p-2c48683a3917db2e","sourcePortClass":"unknown","destinationPortClass":"unknown","wireLength":60,"capturedLength":42,"tcpFlags":null}
```

## Session record version 1 (owner approved 2026-12-12, README revision 0.3)
Written by Claude (Claude Opus 5.5) for ST-004 and ST-006. Implemented in SecretTrace.Capture (`SessionRecord`).
Each capture writes `<captureId>.jsonl` (observations) and `<captureId>.session.json` (this record) into the trace
directory. Both files are created new (never overwritten) with mode 0600; the directory must be 0700.
The record is one line of UTF-8 JSON ended by one LF, fields in this order, no spaces, unknowns as explicit `null`:

| Field | Meaning |
|---|---|
| `sessionSchemaVersion` | `1` |
| `captureId` | `c-` + start time `yyyyMMddTHHmmssZ` + `-` + 8 random hex digits; also the `captureId` of every observation |
| `interfaceName` | the interface the owner named; also the observations' `interfaceId` |
| `linkType` | libpcap link type of the handle, `null` if the handle never opened |
| `linkTypeSupported` | whether ST-005 supports that link type, `null` if unknown |
| `promiscuous` | always `false` |
| `limits` | `{"durationSeconds","packetCount","snapLength"}` as used |
| `clock` | `{"source":"libpcap","precision":"microsecond"}` |
| `startedUtc`, `endedUtc` | UTC, six fractional digits, from the system clock |
| `stopReason` | `packet-count`, `duration`, `cancelled`, `ended` (the source ended) or `error` |
| `privilegesDropped` | `true` if root was given up for the sudo account after opening the device |
| `observationsWritten` | lines in the `.jsonl` file |
| `parse` | the parser's counters `{"frames","parsed","truncated","malformed","unsupportedLinkType","notIp","laterFragments"}`, `null` if nothing was read |
| `libpcapStats` | `{"received","dropped","interfaceDropped"}` exactly as `pcap_stats` returned them at the end, `null` if unavailable. Their meaning depends on the platform; see pcap_stats(3PCAP). Never filled with invented zeros. |
| `errors`, `warnings` | fixed codes only (`permission-denied`, `no-such-device`, `interface-not-up`, `activate-failed`, `create-failed`, `setup-failed`, `read-failed`; `activate-warning`). libpcap's own error text is never written, because it can name devices or addresses. |
| `visibility` | always `selected-interface-only`: the capture shows only what reached that one interface. On Windows 10, WSL2 uses NAT, so that is WSL's own traffic, not the Windows host's or other devices' (ST-004). |

## Session record version 2 (owner approved 2026-12-13, README revision 0.4)
Written by Claude (Claude Opus 5.5) for ST-008 and ST-013. Replaces version 1 for every new capture. The same as version 1
except:

| Change | Meaning |
|---|---|
| `sessionSchemaVersion` | `2` |
| `limits.maxOutputBytes` | new, after `snapLength`: the output cap used, in bytes (default 10,000,000; at most 1,000,000,000; 1 MB = 1,000,000 bytes) |
| `stopReason` | may also be `output-cap`: the next line would have made the `.jsonl` file larger than `maxOutputBytes`, so it was not written |
| `observationBytes` | new, after `observationsWritten`: the size of the `.jsonl` file in bytes |
| `retentionDeleted` | new, after `observationBytes`: how many expired capture files (ST-013) were deleted before this capture started |

Retention (ST-013, owner decision 2026-12-12: a rolling 7-day window, baseline captures included): before each capture, and with
`secrettrace prune --out DIR`, files named exactly `c-yyyyMMddTHHmmssZ-xxxxxxxx.jsonl` or `.session.json` (8 lower-case hex
digits), and from M4 `.symbols.jsonl`, directly inside the trace directory are deleted once the time in their name is more than 7 days ago. Nothing else is
deleted: not other names, subdirectories, symbolic links or files outside the directory. A trace directory that is a symbolic link
or that the group or others can use is refused.

## Symbol contract version 1 (owner approved 2026-12-13, README revision 0.6)
Superseded by version 2 (below) for how sequences are cut; the symbols are unchanged.

Written by Claude (Claude Opus 5.5) for ST-011, M4. Turns one observation into one symbol of an HMM alphabet of 240. It
uses only four fields of an observation, each one already privacy-safe: `transport`, `direction`, `destinationPortClass`
and `wireLength`. Pseudonyms, ports and times are not part of a symbol.

| Feature | Values, in index order | Count |
|---|---|---|
| transport (t) | tcp, udp, icmp, other, unknown | 5 |
| direction (d) | in, out, unknown | 3 |
| destinationPortClass (p) | well-known, registered, dynamic, unknown | 4 |
| wire-length bin (l) | 0: up to 100 bytes; 1: 101 to 300; 2: 301 to 1000; 3: more than 1000 | 4 |

`symbol = ((t * 3 + d) * 4 + p) * 4 + l`, from 0 to 239. Unknown values are symbols of their own; nothing is guessed.
Worked examples: tcp, in, well-known, 60 bytes = 0; tcp, out, well-known, 60 bytes = 16; udp, in, dynamic, 1500 bytes
= 59; icmp, out, unknown, 500 bytes = 126; unknown, unknown, unknown, 1500 bytes = 239. The length bins are a first
choice, made without real data, and can change in a later contract version.

An observation with no `wireLength` (null) has no symbol. It is left out and counted; the count is printed by
`secrettrace symbols`.

Sequences: the symbols of one capture, in file order, split wherever two symbols are more than 60 seconds apart (a gap of
exactly 60 s does not split). A new capture always starts a new sequence.

`secrettrace symbols --out DIR --capture ID` reads `DIR/ID.jsonl` and writes `DIR/ID.symbols.jsonl` (owner-only, mode
600, never overwritten), one sequence per line, UTF-8 without a byte-order mark, LF line ends, no spaces, fields in this
order:

```
{"symbolContractVersion":1,"captureId":"c-20261213T180756Z-0a0b0c0d","firstSequence":0,"startUtc":"2026-12-13T18:07:56.000000Z","symbols":[16,59]}
```

`firstSequence` and `startUtc` are the `sequence` and `timestampUtc` of the sequence's first symbol. The command runs
without sudo, as the owner, and refuses root. It writes nothing if any line breaks the observation schema, and its
messages name no path and repeat no value from the file. Retention (ST-013) deletes the symbol file with its capture.

## Symbol contract version 2 (README revision 0.11, owner approved 2026-12-19)
Written by Claude (Claude Opus 5.5) for ST-011, from finding 2026-12-18-M5-02. The 240 symbols, their formula, and the
handling of observations with no `wireLength` are exactly those of version 1. Sequences: the symbols of one capture, in file
order; a new sequence starts at a new capture, wherever two symbols are more than 60 seconds apart (a gap of exactly 60 s does
not split), and at the first symbol 300 seconds or more after the first symbol of the current sequence (exactly 300 s starts a
new sequence). So no sequence spans 300 s or more. The span is measured from the sequence's first symbol, not from the
previous one, and an observation with no symbol never starts a sequence.

`secrettrace symbols` writes the same line format as version 1, with `"symbolContractVersion":2`:

```
{"symbolContractVersion":2,"captureId":"c-20261213T180756Z-0a0b0c0d","firstSequence":0,"startUtc":"2026-12-13T18:07:56.000000Z","symbols":[16,59]}
```

`train` and `score` accept only version 2 lines; a version 1 symbol file is refused like any other bad line (the message names
the field `symbolContractVersion`). To use a capture whose symbol file is version 1, delete that symbol file and run `symbols`
again; the capture file itself is unchanged. A model file does not record the contract version; models trained on version 1
sequences use the same 240 symbols but were trained on sequences cut differently.

## Symbol contract version 3 (README revision 0.13, proposed 2026-12-19)
Written by Claude (Claude Opus 5.5) for ST-011, from finding 2026-12-19-M1-03. The formula and the features are those of version 1, with
`arp` added as the sixth transport (t = 5), after `unknown`. Symbols 0 to 239 keep their meaning; ARP has 240 to 287, so there are 288.
ARP has no ports and is short, so in practice three are used: in = 252, out = 268, unknown direction = 284. Sequences are cut exactly
as in version 2. `symbols` writes `"symbolContractVersion":3`; `train` and `score` accept only version 3 lines and 288-symbol models.

A symbol does not say which address an ARP frame asks for, so a model sees that there is more ARP than usual, not how many different
addresses are looked for.

## Baseline model and scores (owner approved plan 2026-12-13, README revision 0.7)
Written by Claude (Claude Opus 5.5) for ST-014 to ST-016, M5.

`secrettrace train --out DIR --model FILE [--until ID] [--iterations N]` reads every `c-yyyyMMddTHHmmssZ-xxxxxxxx.symbols.jsonl` directly in
the owner-only trace directory, in name order (time order), up to and including capture `ID` when `--until` is given. Each line
must be exactly what `symbols` writes (contract version 3, symbols 0 to 287, canonical form); otherwise no model is written and the
message names the file's position, the line number and the field, never the value. It trains one HMM from SplitMix64 seed 1, 5
states and 288 symbols, at most 50 Baum-Welch iterations (or at most N, 1 to 10,000, with `--iterations N`; README revision 0.9,
proposed 2026-12-15), stopping when the total log-likelihood rises by less than 1e-6. Any other `--iterations` value is refused
with exit code 2, without echoing it, and no model is written. Then
the emission floor: every emission row becomes `0.999 * b + 0.001 / 288`, so a symbol never seen in training keeps a small
probability. The model is written to `FILE` in the `secretmodel-hmm` version 1 format (docs/formats/hmm-model-v1.md), owner-only
(mode 600), never overwritten. Retention does not delete model files (owner choice 2026-12-13, "keep for now").

`secrettrace score --out DIR --model FILE --capture ID` scores each sequence of `DIR/ID.symbols.jsonl` as its natural-log
likelihood divided by its length (higher is more typical) and prints, with four decimals:

```
Sequence 1: 615 symbols, average log-likelihood per symbol -1.2345
Probe all-239: 60 symbols, average log-likelihood per symbol -12.3456
Probe alternating-239-0: 60 symbols, average log-likelihood per symbol -7.8901
Probe uniform-random: 60 symbols, average log-likelihood per symbol -9.0123
Summary: 1 sequences; lowest -1.2345, median -1.2345, highest -1.2345.
```

(The numbers above are an example of the form only.) The probes are fixed synthetic sequences of 60 symbols: all symbol 239;
239 and 0 alternating; and SplitMix64 seed 1, each output modulo 288. A threshold is chosen afterwards, as a percentile of
held-out scores, and reported in a finding; nothing alerts or blocks, and a low score is not proof of intrusion.

