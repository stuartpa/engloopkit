---
name: speckit-engloop-11-codereview-campaign
description: "Fetch every current review conversation for one explicit PR into a persistent private campaign queue, refresh provider state, and require human selection, classification, and priority before remediation."
argument-hint: "--provider <id> --repository <id> --pr <id> --adapter <.engloop/provider-adapters/*.json>"
disable-model-invocation: true
---

# speckit.engloop.11-codereview-campaign

Run the `speckit.engloop.11-codereview-campaign` workflow in this conversation.

1. Read `.github/agents/speckit.engloop.11-codereview-campaign.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).
