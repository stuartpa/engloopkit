---
name: speckit-engloop-40-refactor-plan
description: "Work with the user to plan one North-Star- and architecture-aligned refactor; no product code is changed."
argument-hint: "--scope <path-or-topic> [--profile <point|bounded|deep>] [desired outcome and constraints]"
disable-model-invocation: true
---

# speckit.engloop.40-refactor-plan

Run the `speckit.engloop.40-refactor-plan` workflow in this conversation.

1. Read `.github/agents/speckit.engloop.40-refactor-plan.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).

## Additional guidance

Read the configured North Star, applicable `.engloop/architecture/ARCH*.md`, the Component Pattern, and relevant learnings before proposing options. Omitted means `point`; never infer model capability. Work with the user to confirm one profile-bounded REFACT plan focused on architecture conformity and extracting generic/non-vertical code into components. Record ordered Stage 04 slices; do not implement or widen scope.
