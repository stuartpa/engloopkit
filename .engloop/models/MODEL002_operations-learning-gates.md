# MODEL002: Direction- and pyramid-bound operations behavior

- **Created:** 2026-08-15
- **Models:** the stateful Stage 20→21→22 operations vertical
- **Model source:** [`model/EngLoopKit.Model/Model.cs`](../../model/EngLoopKit.Model/Model.cs)
- **SUT binding:** `EngLoopKit.Core.Loop`
- **Status:** CURRENT

## Purpose

The 1.21 revision models **evidence acceptance**, not permission to enter an agent.
A report can interrupt delivery before readiness or even before initial setup. It
does not establish mitigation. Completion of a PM still requires a selected incident
and consultation. Routing a permanent repair requires a current Rule-ID/gate contract.

## Operations state

- delivery and interrupted setup cursors, explicit incident mitigation;
- `DirectionConsulted` and `LearningsConsulted`;
- `PostmortemLearningValidated` and `RepairLearningValidated`;
- learning refresh/repair demand plus direction/architecture branches.

## Evidence actions

- `Loop.ConsultDirection`
- `Loop.ConsultLearnings`
- `Loop.Mitigate`
- `Loop.ValidatePostmortemLearning`
- `Loop.ValidateRepairLearning`

The actions are explicit because evidence acquisition/validation is real behavior, not a
Boolean guessed by a later stage. The model rejects duplicate consultation/validation and
validation outside its legal lifecycle context.

## Stage guards

- `Incident` requires demand. `incident-missing-demand` records the illegal `false`
  argument even in states where `true` is enabled. It resets previous PM authority.
- `Mitigate` records the user's decision only for an active, unmitigated incident.
- `Postmortem` completion requires a mitigated or technically stabilized selection plus direction, pyramid consultation,
  and passing PM learning validation.
- `Repair` requires a concrete repair item plus passing current Rule-ID/gate acceptance.

## Granularity

See [observable behavior](../learnings/cards/model-observable-behavior.md)
([PM003/LEARN001-002](../postmortems/PM003_selfmodel-behavior-granularity.md#learnings))
and [adequate models](../learnings/cards/adequate-models-prove-rejection.md)
([PM004/LEARN001-003](../postmortems/PM004_selfmodel-negative-conformance-and-richness.md#learnings)).

This is behavior-level modelling of the end-to-end operations cycle. Markdown parsing,
hash algorithms, and individual validator branches receive direct tests; the model proves
legal ordering and model-derived rejection at the public `Loop` boundary.