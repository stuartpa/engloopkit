---
name: speckit-engloop-09-debugger-walk-thru
description: "Recommend, prepare, and track an engineer-led line-by-line debugger walkthrough"
argument-hint: "--base <revision> [--debugger <explicit-choice>] [--trigger <test-command>]"
disable-model-invocation: true
---

# speckit.engloop.09-debugger-walk-thru

Run the `speckit.engloop.09-debugger-walk-thru` workflow in this conversation.

1. Read `.github/agents/speckit.engloop.09-debugger-walk-thru.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).

## Additional guidance

Prepare a debugger-neutral, engineer-led line-by-line walkthrough for every executable changed-code chunk and record only explicit per-chunk engineer attestations.
