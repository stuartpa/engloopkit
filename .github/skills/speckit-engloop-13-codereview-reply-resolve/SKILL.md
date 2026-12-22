---
name: speckit-engloop-13-codereview-reply-resolve
description: "Publish one exact approved campaign-bound reply and/or resolution through the explicit tracked provider adapter, with revision/principal revalidation, durable reconciliation evidence, and queue completion."
argument-hint: "--tracker <.engloop/out/code-review-response/campaigns/*/tracker.json> --item <sha256> --packet <.engloop/out/code-review-response/address/*.json> --operation <reply|resolve|reply-and-resolve> --adapter <.engloop/provider-adapters/*.json>"
disable-model-invocation: true
---

# speckit.engloop.13-codereview-reply-resolve

Run the `speckit.engloop.13-codereview-reply-resolve` workflow in this conversation.

1. Read `.github/agents/speckit.engloop.13-codereview-reply-resolve.agent.md` from the repository root and follow its
   instructions exactly. Ignore its YAML frontmatter.
2. Use the text supplied when this skill was invoked as that workflow's `$ARGUMENTS`
   (empty if none).
