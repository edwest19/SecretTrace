# Claude Code instructions
Read README.md, docs/MANIFESTO.md, docs/ARCHITECTURE.md, docs/VERIFICATION.md and the current handoff before work. README is normative.

Start with prompts/02_CLAUDE_DISCOVERY.md. Do not implement the entire project in one session. Inspect existing files and git status; preserve owner changes. Present a plan and affected requirement IDs before implementation. Stop for approval at each milestone. Do not modify network configuration, install privileged software, grant capabilities, commit, push or merge without explicit approval. Never run capture on the Dell. Do not upload traces to AI services or GitHub. Use synthetic fixtures for shared tests.

For each requirement, write tests, demonstrate a meaningful failing case and passing case, record commands and actual results. Never manufacture findings. Record blockers and update PROJECT_HANDOFF.md. Do not silently change requirements or introduce dependencies. Prefer simple readable C# and small independent tools. Report AI authorship accurately.
