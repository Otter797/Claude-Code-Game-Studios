# Story 074: Reset follows each key's apply mode (`live`, `next_run`, `restart`)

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
**ADR Decision Summary**: "Reset" builds requests back to revision 1's values per key, following each key's `apply`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: reset requests are never refused

---

## Acceptance Criteria

*From GDD AC 60:*

- [ ] **GIVEN** a set with one `live`, one `next_run` and one `restart` key, each changed, **WHEN** the set is reset, **THEN** the `live` key reverts at the next tick, the `next_run` key at the next run launch, and the `restart` key only loses its pending mark. *(Logic; R12 step 7)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* the `restart` key's "pending" is a panel-model flag; its written file value is the keep path (story 056).

---

## Out of Scope

- Story 071: constraint interplay on reset.

---

## Files

- `StarHaul/Assets/Scripts/DevTools/PanelModel.cs`
- `StarHaul/Assets/Tests/EditMode/DevTools/ResetByApplyModeTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a set with one live, one next_run and one restart key, each changed, WHEN the set is reset, THEN the live key reverts at the next tick, the next_run key at the next run launch, and the restart key only loses its pending mark.
  Given: test-local set with keys L (live), N (next_run), R (restart); L changed and applied; N changed and applied at an earlier launch; R changed (pending, never applied); fake run-launch; tick stub; panel model
  When: the set is reset; one tick; then run launch
  Then: after the tick L == revision 1 value, N unchanged; after launch N == revision 1 value; R's value in use unchanged throughout and its panel pending flag == false after reset
  Edge cases: no reset request refused; R's file value untouched (no write)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DevTools/ResetByApplyModeTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-071-reset-mixed-apply.md`, `production/epics/game-data-and-tuning/story-062-apply-modes.md`
- Unlocks: story 075
