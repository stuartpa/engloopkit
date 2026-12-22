---
name: speckit-analyze
description: "Perform a non-destructive cross-artifact consistency and quality analysis across spec.md, plan.md, and tasks.md after task generation."
disable-model-invocation: true
---

# speckit.analyze

Run the `speckit.analyze` workflow in this conversation.

1. Read `.github/agents/speckit.analyze.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).
