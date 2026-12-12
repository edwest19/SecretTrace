# Packet capture background
libpcap provides interface enumeration, live capture, filtering and offline capture reading. On Windows, Npcap is a separate native capture option; not required for the initial WSL2 scope. Evaluate SharpPcap and PacketDotNet, including native library loading, license, version compatibility and maintenance. Prefer an existing reliable adapter if approved; do not write a native binding merely to avoid a package.

Use explicit interface, bounded duration, packet count and snap length. Snap length is not a privacy guarantee: headers vary and payload bytes can still enter memory. Never write payloads in the normal pipeline. Handle IPv4/IPv6, TCP/UDP, fragmentation, VLAN and unsupported link types conservatively. Report observed and dropped packet counters when available, not invented zeros. No promiscuous mode required for initial experiments.

References: https://www.tcpdump.org/manpages/pcap.3pcap.html ; https://github.com/dotpcap/sharppcap ; https://github.com/dotpcap/packetnet
