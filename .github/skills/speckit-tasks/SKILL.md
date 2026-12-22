---
name: speckit-tasks
description: "Generate an actionable, dependency-ordered tasks.md for the feature based on available design artifacts."
disable-model-invocation: true
---

# speckit.tasks

Run the `speckit.tasks` workflow in this conversation.

1. Read `.github/agents/speckit.tasks.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).
