---
name: speckit.engloop.71-powerpnt-create
description: Create a Markdown-first PowerPoint deck explaining the North Star, layered architecture, Spec Explorer behavior models, and generated test paths.
argument-hint: --audience <audience> --output <deck-name> [--model-evidence <paths>]
user-invocable: true
disable-model-invocation: true
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Build a Markdown-first presentation for the named audience. Use sourced claims and
readable architecture and behavior graphs. Render and check every graph slide for collisions,
clipping and legibility before claiming success. Do not distribute the deck.

## Verification

slide order, graph, and collision constraints pass; every diagram traces to source evidence; Marp produces a non-empty PPTX; every graph slide rendered from that PPTX is visually inspected.

## Memory

numbered Markdown, PPTX, diagram source/assets, rendered slide images, and validation record under `.engloop/presentations/`.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/71.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/71.md`).