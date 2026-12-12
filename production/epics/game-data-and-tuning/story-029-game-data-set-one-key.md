# Story 029: `tuning.game_data` holds exactly one key

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Config/Data
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-001`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Each tuning set is one file `tuning.<set>.json` under `StarHaul/Assets/Data/Rules/<owner>/`, owned by one system; GD&T owns `tuning.game_data`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Data file plus an EditMode test reading it.

**Control Manifest Rules (this layer)**:
- Required: rules data is strict UTF-8 JSON named by D1's convention; numbers written as numbers

---

## Acceptance Criteria

*From GDD AC 21b:*

- [ ] **GIVEN** the committed game data, **WHEN** the data validation test reads `tuning.game_data`, **THEN** it holds exactly one key, `live_step_big_multiplier`, an `int` with min 2, max 50 and unit `count`. *(Integration (data); Tuning Knobs)*

---

## Implementation Notes

*Derived from ADR-0004 D1:* author the file from the GDD's Tuning Knobs section ("This system's own settings") for `live_step_big_multiplier`: its starting value, `apply` and `provisional` flag come from there (AC21 uses 10 only as an example). Owner folder is this system's snake_case name (`game_data_and_tuning/`).

---

## Out of Scope

- Story 032 (AC21): the multiplier's effect on a modifier click.

---

## Files

- `StarHaul/Assets/Data/Rules/game_data_and_tuning/tuning.game_data.json`
- `StarHaul/Assets/Tests/EditMode/DataValidation/GameDataSetTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: tuning.game_data holds exactly one key, live_step_big_multiplier, an int with min 2, max 50, unit count.
  Given: the committed game data
  When: the data validation test reads tuning.game_data
  Then: key count = 1; key name = live_step_big_multiplier; type int; min 2; max 50; unit count
  Edge cases: smoke check passes with the committed data

---

## Test Evidence

**Story Type**: Config/Data (with an EditMode test)
**Required evidence**: smoke check pass in `production/qa/smoke-*.md`, plus `StarHaul/Assets/Tests/EditMode/DataValidation/GameDataSetTests.cs`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-028-committed-data-validates.md`
- Unlocks: story 032
