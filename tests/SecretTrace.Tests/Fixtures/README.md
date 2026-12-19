<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12; schema version 2 (ARP) 2026-12-19. AI-generated. -->
# Test fixtures

Synthetic only. Nothing here was captured from a network.

- `golden-v2.jsonl`: the expected JSONL (schema version 2) for the six synthetic frames in `JsonlTests.GoldenFrames`.
  Written by hand from the schema. The pseudonyms come from `tools/golden/pseudonyms.py` (Python standard
  library HMAC, not the C# under test), and one was cross-checked with `openssl dgst -sha256 -mac HMAC`.
  The synthetic key is the bytes 00 to 1f. Lengths: Ethernet 14 + IPv4 20 + TCP 20 + payload 41 = 95;
  Ethernet 14 + IPv6 40 + UDP 8 + payload 41 = 103; Ethernet 14 + ARP 28 = 42. The ARP frame
  is a request from the local address, so it has that address's pseudonym and direction out. The last frame is LLDP, which is
  neither IP nor ARP.
