# CORD002: Operations learning/gate conformance exploration

- **Created:** 2026-08-15
- **Targets model:** [MODEL002](../models/MODEL002_operations-learning-gates.md)
- **Script:** [`model/EngLoopKit.Model/Config.cord`](../../model/EngLoopKit.Model/Config.cord)
- **Status:** CURRENT

## Coverage goal

Exercise every legal ordered-v2 transition while generating illegal-action rejection
tests for direction consultation, learning consultation/deferral, PM pyramid validation,
and repair Rule-ID/executable-gate acceptance.

## Fresh generation contract

`scripts/generate-loop-tests.ps1` first builds the current SUT and model binaries, then
generates/replays a standalone portable suite. This prevents a stale DLL from being
reported as fresh source evidence.

## Exploration result

| Metric | Value |
|---|---:|
| States explored (SEK 0.1.4) | 290 |
| Transitions | 1,129 |
| Accepting states | 147 |
| Positive covering paths | 29 |
| Model-derived negative tests | 4,405 |
| Transition coverage | 1,129 / 1,129 |

All **4,434** generated tests pass against the snapshotted real `EngLoopKit.Core.Loop`
binding. Generated rejection evidence includes:

- absent demand even where a report with actual demand is legal;
- mitigation without an open incident;
- PM learning validation before mitigation;
- Postmortem without validated pyramid disposition/provenance;
- repair learning validation before Postmortem; and
- Repair without current Rule IDs/executable-gate acceptance.

## SEK compatibility resolution

The initial ELK exploration exposed two SEK engine gaps: parameter-specific negative edges
and per-path stateful SUT reset. Both were repaired upstream in **SEK v0.1.2**.
ELK now pins native .NET 10 **SEK v0.1.4**, regenerates through its published tool/Modeling package,
and records the tool hash in freshness evidence.