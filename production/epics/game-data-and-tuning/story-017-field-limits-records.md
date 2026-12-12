# Story 017: Field-limits records bound definition fields (checks 4, 6, 8)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-001`, `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `limits.*` records (one per kind, e.g. `limits.ore`) hold each definition field's type, min, max, step, unit and `apply`; a definition never writes its own limits.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s
- Forbidden: a limits field carrying a `value`

---

## Acceptance Criteria

*From GDD AC 56:*

- [ ] **GIVEN** fixtures, one per case, **WHEN** validated, **THEN**: no `limits.ore` entry for the ore field `toughness` → one check-6 record; an ore with `toughness` above the `limits.ore` max → one check-8 record naming the ore and the field; an ore definition writing its own `min` → one check-4 record; `stack_max` limited in `limits.holdable` only → no record (not a duplicate); a schema type for `toughness` that differs from the `limits.ore` type → one check-4 record; a limits record field with a `value` → one check-4 record. *(Logic; R1, R9)*

---

## Implementation Notes

*Derived from ADR-0004 D1 (`limits.ore.json` shape):* members `field`, `type`, `min`, `max`, `step`, `unit`, `apply`, plus `owner` on the record. Shared holdable fields live in `limits.holdable`. Use test-local schemas.

---

## Out of Scope

- Story 019 (AC67): `apply` rules on limits fields. Story 020 (AC71): `limits.layout`.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/LimitsCheck.cs`
- `StarHaul/Assets/Tests/EditMode/Core/FieldLimitsTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Field limits records (AC 56). (parameterised, one fixture per case)
  Given: fixtures: no limits.ore entry for toughness; an ore toughness above limits.ore max; an ore writing its own min; stack_max limited in limits.holdable only; schema toughness type differing from limits.ore type; a limits field carrying a value
  When: each is validated
  Then: respectively one check-6; one check-8 naming the ore and toughness; one check-4; zero records; one check-4; one check-4
  Edge cases: toughness exactly at the limits max gives zero records

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/FieldLimitsTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-014-definition-schema-field-checks.md`
- Unlocks: stories 019, 020, 063, 065, 067
