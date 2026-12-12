# Architecture
Pipeline: selected WSL2 interface -> capture adapter -> bounded packet parser -> metadata normalization -> JSONL writer -> offline observation exporter -> SecretModel.

Proposed projects: SecretTrace.Core (pure parsing/schema), SecretTrace.Capture (libpcap adapter), SecretTrace.Cli (operator controls), tests, tools/InterfaceProbe and tools/CaptureProbe. Add projects only as justified. Separate capture privileges from offline processing. No database or service required. Use an injected packet source and clock for deterministic tests. Preserve raw packet order using a sequence number. Handle unsupported link types explicitly. Never assume Ethernet framing on every interface.

SecretModel owns quantization/training/scoring; SecretTrace may export agreed features but must not duplicate HMM math. SecretBank owns deployment and security policy.
