---
name: speckit-converge
description: "Assess the current codebase against the feature's spec, plan, and tasks, then append any remaining unbuilt work as new tasks to tasks.md so implement can complete it."
disable-model-invocation: true
---

# speckit.converge

Run the `speckit.converge` workflow in this conversation.

1. Read `.github/agents/speckit.converge.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).
