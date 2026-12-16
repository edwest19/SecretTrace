<!-- Rewritten by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-16, from the owner's corrections in the project thread (README revision 0.10). AI-generated. -->
# Network topology
Owner-confirmed configuration, 2026-12-16 (corrects the 2026-12-11 record, which had the two machines reversed):

```text
Internet
  Verizon CR1000A (primary router)
    NETGEAR WNDR4300 (NETGEAR12, access point; NOT v2)
      |-- Ethernet: Lenovo T460 BANK-VAULT (FIOS-CCB-01, Windows 10 Pro; hardened SecretBank PC)
      `-- Ethernet: Dell Inspiron 15-3567 BANK-MONITOR (FIOS-CCA-01, Kubuntu 26.04; SecretTrace, interface enp2s0)
```
win10dev (a Surface Laptop, Windows 10, SecretTrace under WSL2 NAT) is the first run machine; where it connects is not recorded here.

No wireless currently in use (BANK-MONITOR's wlp1s0 was down on 2026-12-16). BANK-MONITOR captures natively: it sees its own
traffic and other devices' broadcast and multicast frames, not their unicast traffic (README ST-004). No full-network capture
requirement; no port mirroring. No changes to BANK-VAULT, router or access point. DHCP and gateway details must be measured, not
assumed.

Planned by the owner (2026-12-16), not yet in place: a Netgate 1100 in front of BANK-VAULT, with BANK-MONITOR on its router
side. That will need its own README change when it happens.
