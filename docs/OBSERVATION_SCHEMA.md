# Observation contract (draft)
JSONL UTF-8, one metadata record per observed packet. Proposed fields: schemaVersion (1), sequence (integer), timestampUtc (ISO 8601), captureId (opaque), interfaceId (opaque), direction (in/out/unknown relative to WSL), ipVersion (4/6/null), transport (tcp/udp/icmp/other/unknown), sourceId and destinationId (local pseudonyms or null), sourcePortClass and destinationPortClass (well-known/registered/dynamic/unknown), wireLength and capturedLength (nonnegative integers or null), tcpFlags (integer or null). No payload, DNS names, URLs, MAC addresses or raw IPs in exported datasets. Keep pseudonym mapping private if needed. Record session metadata separately including capture limits, interface type, clock and drops.

Illustrative synthetic record (not a measured trace):
```json
{"schemaVersion":1,"sequence":1,"timestampUtc":"2026-12-11T00:00:00Z","captureId":"synthetic-1","interfaceId":"if-1","direction":"out","ipVersion":4,"transport":"tcp","sourceId":"device-a","destinationId":"device-b","sourcePortClass":"dynamic","destinationPortClass":"well-known","wireLength":60,"capturedLength":60,"tcpFlags":2}
```
Validate ranges and unknown handling. Freeze contract only after inspecting SecretModel's actual input format. No assumption that packet symbols match the card model.
