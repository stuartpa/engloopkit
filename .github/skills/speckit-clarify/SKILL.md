---
name: speckit-clarify
description: "Identify underspecified areas in the current feature spec by asking up to 5 highly targeted clarification questions and encoding answers back into the spec."
disable-model-invocation: true
---

# speckit.clarify

Run the `speckit.clarify` workflow in this conversation.

1. Read `.github/agents/speckit.clarify.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).
