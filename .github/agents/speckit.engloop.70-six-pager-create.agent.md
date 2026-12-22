---
name: speckit.engloop.70-six-pager-create
description: Create a self-contained six-page narrative decision memo in Markdown and convert it to a validated Word document.
argument-hint: --subject <decision-or-strategy> --audience <decision-makers> --output <brief-title>
user-invocable: true
disable-model-invocation: true
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Write an original, evidence-backed decision narrative for the named audience. Separate
the six-page narrative from appendices, cite material claims and label estimates. Validate
the rendered Word document, not just the Markdown. Do not distribute it.

## Verification

the narrative body is exactly six rendered pages; every material fact/metric is sourced; appendices are separable; reviewer comments are resolved or recorded; the generated DOCX opens and renders without clipping or unresolved assets.

## Memory

numbered Markdown/DOCX, supporting assets, appendices, and validation record under `.engloop/six-pagers/`.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/70.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/70.md`).