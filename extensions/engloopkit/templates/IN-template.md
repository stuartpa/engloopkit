# Incident IN<NNN>: <short title>

- **Started:** <timestamp>
- **Reported by:** <reporter or monitor>
- **Affected:** <components>
- **Status:** INVESTIGATING
- **Mitigation authority:** PENDING
- **Mitigation statement:** PENDING
- **Resolved at:** (fill when resolved)
- **Duration:** (fill when resolved)
- **Cause-class (preliminary):** (fill during diagnosis)

The ELK user's declaration is enough for `MITIGATED`. Record authority `USER`
and the user's statement, without requiring another confirmation or a watch window.
Do not infer this decision from an agent's recommendation. `STABILIZED` and
`RESOLVED` are separate technical claims requiring all three verification checks.

## Symptom

<What happened in the reporter's terms, the expected result and actual impact.
An unmet expectation or confusing experience is enough. Label unknowns.>

## Timeline of mitigation actions

> Number mitigations MIT001, MIT002, … within this incident. A mitigation is NOT a fix.

| Time | Action | MIT | Evidence / result |
|---|---|---|---|
| | | | |

## Snapshot bundle

<Logs, config dumps, system state captured at incident time. Path: <artifacts>.>

## Mitigations applied

- **MIT001** — <what was done, what improved>

## Verification (stability, not root-cause fix)

- [ ] Health checks passing: <evidence>
- [ ] User workflows unblocked: <evidence>
- [ ] No fresh errors in the watch window: <evidence>

## Direction and learning context

- **North Star SHA-256:** `<current-sha256>`
- **Learning context:** `<CONSULTED | DEFERRED>`
- **Rule IDs:** `<RULE:<card-slug>,... | NONE>`
- **Source IDs:** `<PMxxx/LEARNxxx,... | NONE>`
- **Deferral reason:** `<substantive emergency reason | NOT-REQUIRED>`

Read current `NORTHSTAR.md` before mitigation. Follow only immediately relevant
`LEARNINGS.md → card → source` cues when safe. `DEFERRED` is allowed to avoid delaying
stabilization. Start Stage 21 even with deferred evidence; resolve it before
claiming the PM is complete.

## Hand-off to Post-Mortem

- **Snapshot bundle:** <path>
- **Affected operations:** <what stopped working, for how long>
- **Cause-class hypothesis (preliminary):** <class>
- **Suggested PM title:** <specific, actionable>
