<!-- Rewritten by Claude Opus 5.5 (Anthropic) for SecretTrace, 2026-12-19, from the owner's description in the project thread (README revision 0.12). AI-generated. -->
# Network topology
Owner-described configuration, 2026-12-19 (replaces the 2026-12-16 record; the NETGEAR WNDR4300 access point is removed):

```text
Internet
  Verizon CR1000A (primary router), three wired connections
    |-- Ethernet: Dell XPS 8300 (FIOS-STB-01, Windows 10 Pro; a desktop PC, not a set-top box)
    |-- Ethernet: Dell Inspiron 15-3567 BANK-MONITOR (FIOS-CCA-01, Kubuntu 26.04; SecretTrace, interface enp2s0)
    `-- Ethernet: Netgate 1100 BANK-GATE (domain secretbank.home.arpa)
          `-- Ethernet: Lenovo T460 BANK-VAULT (FIOS-CCB-01, Windows 10 Pro; hardened SecretBank PC)
```
The host names are ones the owner chose. win10dev (a Surface Laptop, Windows 10, SecretTrace under WSL2 NAT) is the first run machine;
where it connects is not recorded here.

Measured on BANK-MONITOR, 2026-12-19: hostname FIOS-CCA-01, `enp2s0` up at 100 Mb/s with IPv4 and IPv6 default routes, `wlp1s0` down.
Everything else above is the owner's description, not measured. The owner says these three are all the devices on the router's
network (2026-12-19); BANK-GATE's router-side address is in the same subnet as BANK-MONITOR's, as expected. The subnet of BANK-GATE's
own LAN, where BANK-VAULT is, is not recorded; it must differ from the router's for BANK-VAULT's routing to be reliable.

BANK-MONITOR captures natively: it sees its own traffic and the broadcast and multicast frames that reach its router port, not other
devices' unicast traffic, and it is not expected to see BANK-VAULT's broadcasts (README ST-004). The first
capture on this network is in docs/findings/2026-12-19-M1-03-new-network-first-capture.md. Captures before 2026-12-19 describe the old network. No full-network capture requirement; no port mirroring. Never
capture on BANK-VAULT or BANK-GATE. SecretTrace changes nothing on BANK-VAULT, BANK-GATE or the router.
