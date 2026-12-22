---
name: speckit-engloop-10-codereview-prepare
description: "Minimize the readiness-approved current PR diff, validate it, and prepare"
argument-hint: "--provider <github|azure-devops> --pr <url-or-id>"
disable-model-invocation: true
---

# speckit.engloop.10-codereview-prepare

Run the `speckit.engloop.10-codereview-prepare` workflow in this conversation.

1. Read `.github/agents/speckit.engloop.10-codereview-prepare.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).

## Additional guidance

Prepare the explicitly selected current PR only after a complete engineer-attested debugger walkthrough exists for the same HEAD.
