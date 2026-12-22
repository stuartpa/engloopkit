---
name: speckit-engloop-30-token-efficiency-analyze
description: "Analyze VS Code Copilot chat speed and context/token waste without implementing repairs."
argument-hint: "--session <id|current|recent> [--window-days <n>] [--focus <symptom>]"
disable-model-invocation: true
---

# speckit.engloop.30-token-efficiency-analyze

Run the `speckit.engloop.30-token-efficiency-analyze` workflow in this conversation.

1. Read `.github/agents/speckit.engloop.30-token-efficiency-analyze.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).

## Additional guidance

Analyze the selected VS Code Copilot chat for speed and context/token waste. Write only the compact analysis JSON; do not implement repairs.
