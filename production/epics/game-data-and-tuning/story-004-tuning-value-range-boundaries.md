# Story 004: Tuning value range boundaries (D1)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-002`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: The validator lives in `StarHaul.Core` and implements R9 checks 1 to 10 in order, collecting every failure as a structured record; numbers use D1's scaled integers, floats are 64-bit everywhere.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# in `StarHaul.Core`; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s (no asset loading) — ADR-0004
- Required: rules data read only by `StrictJsonReader` with D1's scaled integers
- Forbidden: `double.Parse` or culture-dependent calls on the validation path

---

## Acceptance Criteria

*From GDD AC 11:*

- [ ] **GIVEN** a float value 420 with min 120 and max 1200, **WHEN** validated, **THEN** it passes, and so do 120 and 1200; 119.9 and 1200.1 fail; **AND GIVEN** an int `count` with min 0 and max 16, **THEN** 0 and 16 pass and 17 fails; **AND GIVEN** a float range 0 to 1 with step 0.1, **THEN** the value 0.12345678901 (11 decimals) passes. *(Logic; D1 boundaries)*

---

## Implementation Notes

*Derived from ADR-0004 D5 and GDD D1:*

Introduces `CatalogValidator.Validate(DataFile[], ..., releaseCandidate)` and the structured failure record (check number, asset, id or set, field or key) that every later validator story asserts on; tests assert on records, not message wording. Test fixtures are made by factory functions, reading no file. Failures here are check 8 (value outside range).

---

## Out of Scope

- Story 005: the per-case invalid-value table (AC12).
- Story 006: effective steps and pinned values (AC13).

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/CatalogValidator.cs`, `ValidationRecord.cs`, `TuningValueCheck.cs`
- `StarHaul/Assets/Tests/EditMode/Core/TuningValueRangeTests.cs`, `StarHaul/Assets/Tests/EditMode/Core/DataFileFactory.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: D1 range boundaries — float 420/120/1200 pass in [120,1200], 119.9 and 1200.1 fail; int 0 and 16 pass and 17 fails in [0,16]; 0.12345678901 passes in float [0,1] step 0.1.
  Given: factory-built tuning values: float unit s min 120 max 1200; int unit count min 0 max 16; float unit share min 0 max 1 step 0.1
  When: each value is validated by D1
  Then: 420, 120, 1200 give no record; 119.9 and 1200.1 each give exactly one check-8 record; int 0 and 16 give no record, 17 gives exactly one check-8 record; 0.12345678901 gives no record
  Edge cases: exact boundary equality uses scaled integers (no epsilon); -1 in [0,16] gives one check-8 record

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/TuningValueRangeTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-003-strict-json-reader-token-decimals.md`
- Unlocks: stories 005 to 011
