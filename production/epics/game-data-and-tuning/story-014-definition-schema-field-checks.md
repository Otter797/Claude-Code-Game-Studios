# Story 014: Definition fields checked against the kind's schema (checks 4 and 5)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Definition files are one file per kind (`ore.json`), mapped to records by hand-written code against the owner's schema, so missing, undeclared, wrongly typed and out-of-enum fields are reported (check 4); a reference of the wrong kind is check 5.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s
- Forbidden: Unity serialization or `JsonUtility` for rules data (it drops unknown fields)

---

## Acceptance Criteria

*From GDD AC 6:*

- [ ] **GIVEN** a definition missing a field its schema requires, one with a field its schema does not declare, one with a field of the wrong type, and one with an enum value outside its list, **WHEN** validated, **THEN** each gives one check-4 record; **AND GIVEN** a recipe whose `output` field holds an id of the wrong kind (`tool.drill.basic` where the schema expects `ore`, `material` or `item`), **THEN** one check-5 record. *(Logic; R9)*

---

## Implementation Notes

*Derived from ADR-0004 D1/D3:* use a test-local kind schema; the real owners' kind schemas belong to their epics.

---

## Out of Scope

- Story 015: reference resolution and retired references.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/DefinitionFieldCheck.cs`, `Schema/KindSchema.cs`
- `StarHaul/Assets/Tests/EditMode/Core/DefinitionFieldTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Definition schema field checks — missing required field, undeclared field, wrong type, out-of-list enum each give one check-4 record; recipe output of the wrong kind gives one check-5 record.
  Given: a fixture schema and four definitions each with one of the four faults; a recipe whose output is tool.drill.basic where the schema expects ore, material or item
  When: validated
  Then: each faulty definition gives exactly one check-4 record; the recipe gives exactly one check-5 record
  Edge cases: enum value differing only by case; int field holding a string

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/DefinitionFieldTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-012-id-grammar-and-kinds.md`
- Unlocks: stories 015, 016, 017
