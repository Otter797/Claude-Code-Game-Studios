# Story 008: Tuning record required fields (check 4)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-002`, `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Mapping a tree to records is hand-written per record class against the owner's schema, so missing and unknown members are reported as check 4 and check 6 records.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s
- Required: JSON file shapes per ADR-0004 D1 (`file_format`, `records`, `values`)

---

## Acceptance Criteria

*From GDD AC 15:*

- [ ] **GIVEN** tuning records with, one per case: no `type`; an `int` with no min; one with no max; one with no unit; an `apply` of `later`; `provisional` false and an empty rationale; and a set with no `owner`, **WHEN** validated, **THEN** each gives exactly one check-4 record (the owner-less set gives one record naming the set, not one per key). *(Logic; R3, R9)*

---

## Implementation Notes

*Derived from ADR-0004 D1:*

Tuning value members: `key`, `type`, `value`, `min`, `max`, `unit` (required); `step`, `apply` (optional); `provisional`, `rationale`. `apply` allows `live`, `next_run`, `restart`; `later` is invalid. The set requires `owner`.

---

## Out of Scope

- Story 009: undeclared and duplicate keys (check 6). Story 011: provisional in a release candidate (check 10).

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/TuningRecordSchemaCheck.cs`
- `StarHaul/Assets/Tests/EditMode/Core/TuningRecordFieldTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Missing or invalid record fields each give exactly one check-4 record; an owner-less set gives one record naming the set. (parameterised)
  Given: factory-built tuning records, one per case: no type; int with no min; no max; no unit; apply "later"; provisional false with empty rationale; a set of 3 keys with no owner
  When: validated
  Then: each case gives exactly one check-4 record; the owner-less set's single record names the set id and not any key
  Edge cases: provisional true with empty rationale (record expected or not per R3 — assert per GDD); owner present but empty string

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/TuningRecordFieldTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-007-unit-table-allowed-types.md`
- Unlocks: story 009
