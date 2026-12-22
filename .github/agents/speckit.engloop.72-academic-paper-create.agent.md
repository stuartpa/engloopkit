---
name: speckit.engloop.72-academic-paper-create
description: Create an evidence-backed systems research paper in Markdown and convert it to a publication-quality PDF.
argument-hint: --title <paper-title> --audience <research-or-engineering-audience> [--venue <target>] [--output <brief-title>]
user-invocable: true
disable-model-invocation: true
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Write an original systems paper based on verified sources. Separate observations,
methods, results and limitations. No fabricated experiments or citations. Validate the
rendered PDF, bibliography and figures. No submission or publication.

## Verification

every material claim is supported by implementation/evidence/citation; architecture and mechanism figures are readable; experiments identify setup/baselines/metrics/results; bibliography resolves; Pandoc generates a non-empty PDF with no clipping or unresolved references.

## Memory

numbered Markdown/PDF/BibTeX, source figures/data, experiment provenance, and validation record under `.engloop/academic-papers/`.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/72.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/72.md`).