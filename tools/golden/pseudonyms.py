# Written by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-12. AI-generated.
# Independent computation of the pseudonym known answers used by the tests (ST-007).
# Uses only the Python standard library, not the C# under test:
#   pseudonym = "p-" + first 8 bytes of HMAC-SHA256(key, address bytes), lowercase hex.
# The key is the synthetic test key 00 01 02 ... 1f. Run: python3 -I tools/golden/pseudonyms.py
import hashlib
import hmac
import ipaddress

KEY = bytes(range(32))
ADDRESSES = ["192.0.2.10", "198.51.100.20", "2001:db8::10", "2001:db8::20"]

for text in ADDRESSES:
    packed = ipaddress.ip_address(text).packed
    digest = hmac.new(KEY, packed, hashlib.sha256).digest()
    print(f"{text} p-{digest[:8].hex()}")
