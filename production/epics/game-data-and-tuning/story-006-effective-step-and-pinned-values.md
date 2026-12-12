# Story 006: Effective steps and pinned values (D1, R3)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-002`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Validation and step maths run on D1's scaled integers in `StarHaul.Core`; ties round half up.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s
- Forbidden: culture-dependent calls and `double.Parse` on the validation path

---

## Acceptance Criteria

*From GDD AC 13:*

- [ ] **GIVEN** min = max = 5 with no step, **WHEN** validated, **THEN** it passes and the Core tuning value's read-only flag is true; **AND GIVEN** the same with step 1, **THEN** it fails; **AND GIVEN** no step on an `int` range 0 to 16, a `float` range 0 to 200, an `int` range 0 to 1 and an `int` range 0 to 250, **THEN** the effective steps are 1, 2, 1 and 3 (round half up: 2.5 -> 3, not banker's 2) and all pass; **AND GIVEN** a written step equal to max - min, **THEN** it passes; **AND GIVEN** a float range 0.1 to 0.4 with no step, **THEN** it passes with effective step exactly 0.003 (E = 3 at scale 10^3); **AND GIVEN** a float range 0.1 to 0.3 with step 0.2, **THEN** it passes. *(Logic; D1, R3)*

---

## Implementation Notes

*Derived from ADR-0004 D8 and GDD D1/D2:*

The "panel model marks it read-only" part needs only the model flag (a plain-C# panel-model type in a development-only assembly is built in stories 057/058/080); here assert on the Core value's effective-step result and on a read-only flag that the Core tuning value exposes (true when min = max). The panel model's own read-only display is checked later by stories 057, 058 and 080, not here.

---

## Out of Scope

- Story 030 (AC19): D2 stepping from these effective steps.
- Story 080 (AC41): the panel screenshot.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/EffectiveStep.cs`
- `StarHaul/Assets/Tests/EditMode/Core/EffectiveStepTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: D1 effective step and pinned values (GDD AC 13) — pinned min = max = 5 passes and is read-only; with step 1 fails; default steps 1, 2, 1, 3; step = max - min passes; float 0.1..0.4 effective step exactly 0.003; float 0.1..0.3 step 0.2 passes. (parameterised, one case per clause)
  Given: factory-built tuning value fixtures for each clause
  When: each is validated and its effective step and read-only flag are read from the Core tuning value
  Then: min = max = 5, no step: zero records, `IsReadOnly` true; same with step 1: one failure record; int 0..16 -> 1, float 0..200 -> 2, int 0..1 -> 1, int 0..250 -> 3 (half up, not banker's 2), all zero records; written step = max - min: zero records; float 0.1..0.4, no step: zero records, effective step stored as E = 3 at scale 10^3 (scaled-integer equality, not a double compare); float 0.1..0.3 step 0.2: zero records
  Edge cases: `IsReadOnly` false for every non-pinned case; pinned float (min = max = 0.5) also read-only; int 0..1 must not round to 0; the panel model's read-only display is not asserted here (stories 057/058/080)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/EffectiveStepTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-005-tuning-value-invalid-cases-table.md`
- Unlocks: `production/epics/game-data-and-tuning/story-030-d2-step-positions.md`
