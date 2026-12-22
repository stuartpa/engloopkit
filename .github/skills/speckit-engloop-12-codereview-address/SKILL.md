---
name: speckit-engloop-12-codereview-address
description: "Address one exact human-triaged current campaign item in the author checkout, validate the response, and prepare a private immutable reply/resolve candidate without provider, commit, or push mutation."
argument-hint: "--tracker <.engloop/out/code-review-response/campaigns/*/tracker.json> --item <sha256> --packet <.engloop/out/code-review-response/address/*.json>"
disable-model-invocation: true
---

# speckit.engloop.12-codereview-address

Run the `speckit.engloop.12-codereview-address` workflow in this conversation.

1. Read `.github/agents/speckit.engloop.12-codereview-address.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).
