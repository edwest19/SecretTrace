<!-- Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated. -->
# Test fixtures

Synthetic only. Nothing here was captured from a network.

- `golden-v1.jsonl`: the expected JSONL for the five synthetic frames in `JsonlTests.GoldenFrames`.
  Written by hand from the schema. The pseudonyms come from `tools/golden/pseudonyms.py` (Python standard
  library HMAC, not the C# under test), and one was cross-checked with `openssl dgst -sha256 -mac HMAC`.
  The synthetic key is the bytes 00 to 1f. Lengths: Ethernet 14 + IPv4 20 + TCP 20 + payload 41 = 95;
  Ethernet 14 + IPv6 40 + UDP 8 + payload 41 = 103; Ethernet 14 + ARP 28 = 42.
