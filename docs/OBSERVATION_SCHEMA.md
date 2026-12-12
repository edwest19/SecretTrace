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
- `sourceId`/`destinationId` are `p-` plus the first 8 bytes of HMAC-SHA256(local key, address bytes) in lowercase hex.
- `transport` is `other` for an IP protocol that is not TCP, UDP or ICMP (ICMPv6 inside IPv6), and `unknown` when it could not be read. Ports are `unknown` for non-first fragments, truncated transport headers and protocols without ports.
- `capturedLength` is never larger than `wireLength`. `sequence` is a nonnegative integer that strictly increases within a file.
