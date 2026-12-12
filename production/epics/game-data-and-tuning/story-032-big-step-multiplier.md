# Story 032: `live_step_big_multiplier` sets the modifier-click step and is range-checked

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
**ADR Decision Summary**: The panel (DevTools) reads this system's own `tuning.game_data` through the same catalog path as every other set.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every tuning value comes from catalog data; gameplay numbers are never hardcoded

---

## Acceptance Criteria

*From GDD AC 21:*

- [ ] **GIVEN** `live_step_big_multiplier` 10, **WHEN** a modifier click is made, **THEN** n = +10; **AND GIVEN** it is 50, **THEN** n = +50; **AND GIVEN** it is 51 or 1, **THEN** `tuning.game_data` fails D1 (check 8). *(Logic; D2, Tuning Knobs)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* the n computation belongs to the panel-model (plain C#); the range check uses the data from story 029.

---

## Out of Scope

- Story 080 (AC41): the panel's screenshot.

---

## Files

- `StarHaul/Assets/Scripts/DevTools/PanelModel.cs` (development-only assembly)
- `StarHaul/Assets/Tests/EditMode/DevTools/BigStepMultiplierTests.cs` (carries the DevTools define constraint)

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A modifier click gives n = live_step_big_multiplier; 10 -> +10, 50 -> +50; 51 or 1 fails tuning.game_data D1 check 8.
  Given: the plain-C# panel-model step computation with live_step_big_multiplier injected; tuning.game_data fixtures with values 10, 50, 51, 1
  When: a modifier (big-step) up click is computed; tuning.game_data is validated
  Then: 10 -> n = +10; 50 -> n = +50; 51 and 1 each give exactly one check-8 record
  Edge cases: 2 (min) passes; modifier down click gives n = -multiplier

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DevTools/BigStepMultiplierTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-029-game-data-set-one-key.md`, `production/epics/game-data-and-tuning/story-030-d2-step-positions.md`
- Unlocks: story 080
