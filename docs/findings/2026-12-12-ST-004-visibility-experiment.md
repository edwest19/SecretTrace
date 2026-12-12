<!-- Written by Claude (Claude Opus 5.5, Anthropic) from output the owner ran and pasted, 2026-12-12. AI-generated. -->
# Finding: ST-004 / V-004 first visibility experiment on win10dev (tcpdump)
Date / operator / commit / environment / requirement IDs: 2026-12-12, 19:25 to 19:41 UTC. Commands run by the owner (edwest19) by hand on win10dev
(Surface Laptop, Windows 10 build 19045, WSL 3.0.1.0, Ubuntu 24.04.5 under WSL2; see 2026-12-12-ST-001-environment-probe.md).
Recorded by Claude (Claude Opus 5.5), which saw only the pasted text below. Repository at d589eef (main). No SecretTrace code was used.
Requirement IDs: ST-004 (visibility), ST-012 (owner-run install), ST-002/ST-003 background.

Question and hypothesis: What does a short, passive capture on WSL2's `eth0` on win10dev see? Hypothesis (docs/NETWORK_VISIBILITY.md):
with Windows 10 NAT networking, WSL's own traffic appears; the Windows host's own traffic and other devices' traffic do not.

Approved scope and commands: M1 plan approved by the owner 2026-12-12 19:25 UTC. Install (owner-run, step 1):
`sudo apt update`, `sudo apt install tcpdump`. Then, in Ubuntu:

```
tcpdump --version
ldconfig -p | grep libpcap
ip -br link | awk '{print $1, $2}'
sudo timeout 30s tcpdump -i eth0 -p -nn -q -c 100 | awk '{p=""; for(i=3;i<=NF;i++) if($i ~ /:$/){p=$(i+1); break}; sub(/,$/,"",p); c[$2" "p]++} END{for(k in c) print c[k], k}'
```

During that one capture: `curl -sI https://example.com -o /dev/null -w '%{http_code}\n'` in a second Ubuntu window, and
`Invoke-WebRequest -Method Head https://example.com -UseBasicParsing` in Windows PowerShell (owner confirmed both ran
inside the same 30-second capture). `-p` keeps promiscuous mode off; no file was written; the awk filter prints only
protocol counts, so no address, MAC or name left win10dev.

Expected result: libpcap 1.10.x present; `eth0` up; a few dozen packets including the curl's TCP and DNS (UDP).

Actual sanitized output:

```
tcpdump version 4.99.4
libpcap version 1.10.4 (with TPACKET_V3)
OpenSSL 3.0.13 30 Jan 2024
        libpcap.so.0.8 (libc6,x86-64) => /lib/x86_64-linux-gnu/libpcap.so.0.8

lo UNKNOWN
eth0 UP

tcpdump: verbose output suppressed, use -v[v]... for full protocol decode
listening on eth0, link-type EN10MB (Ethernet), snapshot length 262144 bytes
31 packets captured
31 packets received by filter
0 packets dropped by kernel
2 ARP,
1
23 IP tcp
6 IP UDP
```

curl printed `200`; `Invoke-WebRequest` returned StatusCode 200.

Negative control and result: none in this run. The capture stopped at 30 s (31 < 100 packets), so the timeout bound worked.

Limitations and alternative explanations:
- Both requests ran during the same capture, and the output is counts only, so this run cannot say which packets came from
  the curl and which (if any) from the Windows request. Whether Windows host traffic is visible in WSL is therefore
  **not answered** by this run.
- One line (`1` with an empty key) did not match the summary's pattern; it is counted as unclassified, not guessed at.
- No IPv6 packets were counted in this window; that says nothing about IPv6 in general.
- tcpdump's own snapshot length (262144) was used here; SecretTrace's default is 128 bytes.

Conclusion / status / next safe action: libpcap 1.10.4 and tcpdump 4.99.4 are installed (ST-012 install step done, owner-run).
`eth0` is up and sees WSL traffic: ST-004 partial, Windows-host visibility NOT RUN. Next: repeat with SecretTrace's own
capture (session record with libpcap counters), once with only a Windows-host request and once with only an Ubuntu
request, so the two can be told apart.

Update, 2026-12-12 22:41 UTC: done with SecretTrace's own capture; see 2026-12-12-M1-01-live-capture-checks.md (Ubuntu-only
run: 22 TCP; Windows-only run: 0 TCP).

Owner approval:
