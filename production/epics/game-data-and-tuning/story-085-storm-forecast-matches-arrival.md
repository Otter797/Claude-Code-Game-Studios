# Story 085: A forecast storm arrives exactly as forecast despite live changes

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `the Storms epic (Feature, not yet written)` provides what AC74 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`, `TR-data-010`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: A storm already forecast keeps its strength and effect values; the Storms system owns the exception (its own criteria); this is the GD&T-side documented check.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: A documented check with a screenshot of the run console's forecast against the arrival.

**Control Manifest Rules (this layer)**:
- Required: live changes go only through the request queue

---

## Acceptance Criteria

*From GDD AC 74:*

- [ ] **GIVEN** a storm already scheduled with strength `storm.strong`, and a development session in which `tuning.storms` and other definitions' `live` fields were changed between the forecast and the arrival, **WHEN** the storm arrives, **THEN** its strength and every effect value equal those shown on the run console's forecast. *(Integration, documented check with screenshot; Edge Cases, Player Fantasy; provisional on the Storms design doc's approval)*

---

## Implementation Notes

*Derived from the GDD Edge Cases and Player Fantasy:* record the check with one retained screenshot in `production/qa/evidence/`.

---

## Out of Scope

- Story 084: the schedule logic.

---

## Files

- `production/qa/evidence/storm-forecast-matches-arrival.md`, `storm-forecast-matches-arrival.png`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Manual test: storm forecast matches arrival (Integration documented check; needs a development build, DEFERRED)
1. Start a development solo session and begin a run; wait until the run console forecasts a storm with strength storm.strong.
2. Capture the forecast: Retain production/qa/evidence/storm-forecast-matches-arrival.png (run console showing strength and every effect value).
3. Before the storm arrives, use the panel to change at least one live key in tuning.storms and at least one live field of another definition used by storm effects; confirm the revision rises.
4. Wait for the storm to arrive.
   Expected: the arrived storm's strength is storm.strong and every effect value in the arrival log equals the value shown in the step 2 screenshot.
5. Write production/qa/evidence/storm-forecast-matches-arrival.md with build commit, the changes made, forecast values and arrival log values side by side.

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: documented check with a retained screenshot in `production/qa/evidence/`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-084-live-storm-interval-reschedule.md`, `production/epics/game-data-and-tuning/story-080-panel-ui-screenshot.md`
- Unlocks: None
