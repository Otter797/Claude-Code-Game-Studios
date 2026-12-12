# Story 020: Layout record numbers checked against `limits.layout` (checks 6 and 8)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-001`, `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: A layout record is ordinary rules data, validated with D1 against `limits.layout` (≤ 3 decimals), fingerprinted and restart-only; start-up runs the same plain-C# layout record checks the bake runs.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: layout records are written only by `LayoutBake`
- Required: every validator rule has an EditMode test using factory-built `DataFile`s

---

## Acceptance Criteria

*From GDD AC 71 (the ADR-0004 D6 field list resolves the "provisional on ADR-0004" note):*

- [ ] **GIVEN** fixture layout records with, one per case, a spot position that is NaN, one that is +infinity, one outside the place's `limits.layout` bounds, one with 4 decimals, and a numeric layout field with no `limits.layout` entry, **WHEN** validated, **THEN** the first four each give one check-8 record naming the layout and the field and the last gives one check-6 record. *(Logic; R1, R9; provisional on ADR-0004 for the layout's field list)*

---

## Implementation Notes

*Derived from ADR-0004 D1/D6:* `limits.layout` is one record whose field names are `<place>.<name>`; `<place>.x/.y/.z` bound every position per axis; each entry has `apply: restart`, unit `m` or `deg`, and `step: 0.001` for metres. The layout field lists in D6 (valley, asteroid) are the starting lists; the owner's schema in `StarHaul.Simulation` is the authority. Baking itself (`LayoutBake`) belongs to the Home Valley and Asteroid World epics, not here.

---

## Out of Scope

- Story 068 (AC70): live requests naming a layout are refused.
- Layout bake command and CI re-bake compare (owner epics; ADR-0004 D6).

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/LayoutRecordCheck.cs`
- `StarHaul/Assets/Tests/EditMode/Core/LayoutNumberTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Layout numbers — NaN, +infinity, out-of-bounds and 4-decimal spot positions each give one check-8 record naming the layout and field; a numeric layout field with no limits.layout entry gives one check-6 record.
  Given: limits.layout with <place>.x/.y/.z bounds, unit m, step 0.001; layout fixtures one per case
  When: validated
  Then: the four position faults each give exactly one check-8 record naming the layout id and field; the unlisted field gives exactly one check-6 record
  Edge cases: a position exactly on the bound and one with 3 decimals give zero records; -infinity gives check 8

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/LayoutNumberTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-017-field-limits-records.md`
- Unlocks: stories 036, 068
