# Story 058: Panel grid coarsens a very fine range (credits 0 to 1,000,000)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: The panel builds requests; D1 accepts any in-range, in-step typed value even when the panel's click grid is coarser.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# panel model; no engine API.

**Control Manifest Rules (this layer)**:
- Required: no step-count cap in D1; the panel grid is separate

---

## Acceptance Criteria

*From GDD AC 72:*

- [ ] **GIVEN** a float range 0 to 1,000,000 with step 1 (`credits`), **WHEN** the panel model builds its grid, **THEN** it has a panel step of 10 and 100,001 positions, one click up from 0 gives 10, and typing 7 is accepted by D1. *(Logic; D1, D2)*

---

## Implementation Notes

*Derived from GDD D2 "panel grid coarsening":* read D2 by heading for the coarsening rule; the grid is a panel-model concern.

---

## Out of Scope

- Story 080: the panel's look.

---

## Files

- `StarHaul/Assets/Scripts/DevTools/PanelModel.cs`
- `StarHaul/Assets/Tests/EditMode/DevTools/PanelGridTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a float range 0 to 1,000,000 with step 1 (credits), WHEN the panel model builds its grid, THEN it has a panel step of 10 and 100,001 positions, one click up from 0 gives 10, and typing 7 is accepted by D1.
  Given: a panel model over a test-local key credits, min 0, max 1,000,000, step 1, value 0
  When: the grid is built; then one step up; separately the typed value 7 is submitted
  Then: panel step == 10; position count == 100,001; the step-up request value == 10; the typed 7 passes D1 and a request with value 7 is sent
  Edge cases: typing 1,000,000 accepted, 1,000,001 refused (above max); typing 7.5 refused (off step); a range small enough not to coarsen keeps panel step == data step

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DevTools/PanelGridTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-057-stepped-request-scaled-integer.md`
- Unlocks: story 080
