# Story 010: Set constraints — checks 9a and 9b

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-002`, `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Set constraints are ASCII-operator strings (`<`, `<=`, `=`, `>=`, `>`) in the tuning record; check 9a validates a constraint's own form, check 9b evaluates it against values.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s
- Forbidden: `=` between floats (rejected by check 9a); culture-dependent comparison

---

## Acceptance Criteria

*From GDD AC 17:*

- [ ] **GIVEN** a set with the constraint `walk_speed ≤ sprint_speed`, **WHEN** walk speed is 7 and sprint speed 6, **THEN** a check-9b record names both keys; **AND WHEN** both are 6, **THEN** it passes; **AND GIVEN** each of the five operators, **THEN** its equal-values case passes or fails as the operator says; **AND GIVEN** a constraint between keys of different units, a constraint using `=` between floats, or one naming a key of another set, **THEN** each gives one check-9a record and no 9b record. *(Logic; R3, R9)*

---

## Implementation Notes

*Derived from ADR-0004 D1 (`"constraints": ["oxygen_low_share <= oxygen_full_share"]`) and D5:*

The GDD writes `≤`; data files use ASCII operators. A constraint naming a key that failed check 6 is skipped (story 018 / AC57 asserts that). Evaluation uses scaled integers at a common scale, not doubles.

---

## Out of Scope

- Story 018 (AC57): the same rules for in-definition (creature) constraints and the check-6 skip.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/SetConstraintCheck.cs`
- `StarHaul/Assets/Tests/EditMode/Core/SetConstraintTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Set constraints — 9b holds/fails, the five operators' equal-values cases, 9a malformed constraints. (parameterised)
  Given: a set with constraint "walk_speed <= sprint_speed" (both m_per_s); int keys a, b of unit count for the operator cases; malformed constraints: keys of different units, "=" between two floats, a key of another set
  When: validated with walk 7 / sprint 6, then both 6; then for each operator <, <=, =, >=, > with a = b
  Then: 7/6 gives one check-9b record naming walk_speed and sprint_speed; 6/6 gives none; equal values pass for <=, =, >= and give one 9b record for < and >; each malformed constraint gives exactly one check-9a record and zero 9b records
  Edge cases: the "=" operator case uses int keys (float "=" is a 9a error); a constraint naming the same key twice

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/SetConstraintTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-009-tuning-set-keys-and-duplicates.md`
- Unlocks: stories 018, 061
