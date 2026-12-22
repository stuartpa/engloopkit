---
name: speckit-engloop-31-token-efficiency-implement
description: "Implement only explicitly approved Agent 30 token-efficiency repair IDs."
argument-hint: "--analysis <.engloop/evidence/token-efficiency-analysis-*.json> --approve <TE-R001,...>"
disable-model-invocation: true
---

# speckit.engloop.31-token-efficiency-implement

Run the `speckit.engloop.31-token-efficiency-implement` workflow in this conversation.

1. Read `.github/agents/speckit.engloop.31-token-efficiency-implement.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).

## Additional guidance

Require the analysis artifact and explicit approved repair IDs, then implement only that scope with authoritative preflight and compact focused validation.
