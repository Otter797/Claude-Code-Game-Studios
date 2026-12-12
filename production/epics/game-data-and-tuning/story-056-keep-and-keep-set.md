# Story 056: "Keep" refuses a constraint-breaking value; "keep set" writes both

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: "Keep" runs D5 checks 1 to 9 on the catalog the files would give with the kept values in place, refuses with the records on any failure, otherwise rewrites only the kept tokens; "keep set" writes every changed value of a set at once.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `AssetDatabase.ImportAsset` and file byte comparison in an editor test; unverified on 6.3. The "provisional on ADR-0004 for the write-back" note is resolved by D8.

**Control Manifest Rules (this layer)**:
- Required: keep rewrites only the token span (a one-token diff)

---

## Acceptance Criteria

*From GDD AC 46:*

- [ ] **GIVEN** the asset values walk 5 and sprint 6 with the constraint `walk_speed ≤ sprint_speed`, and live values walk 7 and sprint 8, **WHEN** "keep" is used on walk alone, **THEN** it is refused naming the constraint and the asset's file is byte-identical to before; **WHEN** "keep set" is used, **THEN** both values are written. *(Integration, editor test or documented check; R12 step 6; provisional on ADR-0004 for the write-back)*

---

## Implementation Notes

*Derived from ADR-0004 D3/D8:* uses a scratch set; token written as exact decimal text from the scaled integer.

---

## Out of Scope

- Story 055: Play Mode loss and basic keep. Story 057: stepped value text.

---

## Files

- `StarHaul/Assets/Scripts/DevTools.Editor/KeepWriter.cs`
- `StarHaul/Assets/Tests/EditMode/DevTools/KeepSetTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN asset values walk 5 and sprint 6 with walk_speed <= sprint_speed, and live values walk 7 and sprint 8, WHEN "keep" is used on walk alone, THEN it is refused naming the constraint and the file is byte-identical; WHEN "keep set" is used, THEN both values are written.
  Given: a scratch set file with walk_speed 5, sprint_speed 6 and the constraint walk_speed <= sprint_speed; live revision holds walk 7, sprint 8; file bytes captured
  When: (1) "keep" on walk_speed; (2) "keep set" on the set
  Then: (1) refused with a record naming the constraint walk_speed <= sprint_speed and both keys; file bytes unchanged; (2) file now holds walk_speed 7 and sprint_speed 8, all other bytes unchanged, re-import parses to 7 and 8 and passes checks 1 to 9
  Edge cases: keep on sprint alone (sprint 8, walk 5 in file) succeeds since 5 <= 8; keep set where the resulting set would fail validation is refused and writes nothing

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DevTools/KeepSetTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-055-playmode-change-not-persisted.md`, `production/epics/game-data-and-tuning/story-010-set-constraints-9a-9b.md`
- Unlocks: story 057
