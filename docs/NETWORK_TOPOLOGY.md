# Network topology
Owner-confirmed configuration, 2026-12-11:

```text
Internet
  Verizon CR1000A (primary router)
    NETGEAR WNDR4300 (NETGEAR12, access point; NOT v2)
      |-- Ethernet: Dell BANK-VAULT (hardened SecretBank PC)
      `-- Ethernet: Lenovo T460 BANK-MONITOR (Windows 10)
                       `-- WSL2 Ubuntu / SecretTrace
```
No wireless currently in use. WSL2 NAT networking is expected; actual interfaces and addresses remain unverified. No full-network capture requirement. No changes to Dell, router or access point. DHCP and gateway details must be measured, not assumed.
