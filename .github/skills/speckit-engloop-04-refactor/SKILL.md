---
name: speckit-engloop-04-refactor
description: "Implement one accepted SPEC, REFACT, or repair slice without re-planning or widening its scope."
argument-hint: "[accepted SPEC task slice, REFACT plan, or repair scope]"
disable-model-invocation: true
---

# speckit.engloop.04-refactor

Run the `speckit.engloop.04-refactor` workflow in this conversation.

1. Read `.github/agents/speckit.engloop.04-refactor.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).

## Additional guidance

Implement only the exact accepted slice. Do not select a refactor candidate, redesign the
architecture, or widen scope; route those needs back to Stage 40 Refactor Plan or Stage 03.
