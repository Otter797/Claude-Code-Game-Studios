# Story 015: References resolve to a defined id of the expected kind (check 5)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-003`, `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: The rules view refers to other records by id only (R7); the validator resolves every reference and checks its kind.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s

---

## Acceptance Criteria

*From GDD AC 4:*

- [ ] **GIVEN** a recipe whose input is `material.missing`, **WHEN** validated, **THEN** there is a check-5 record naming the recipe and the field; **AND GIVEN** a recipe whose output is `piece.wall.stick` while the recipe schema expects `ore`, `material` or `item`, **THEN** there is a check-5 wrong-kind record. *(Logic; R7, R9)*

---

## Implementation Notes

*Derived from ADR-0004 D5:* the record names the referring record and the field (and list index where there is one). Use a test-local recipe schema.

---

## Out of Scope

- Story 023: references to a retired id (check 5 for the recipe's field is asserted there).
- Story 016: no cascade from a badly formed id.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/ReferenceCheck.cs`
- `StarHaul/Assets/Tests/EditMode/Core/ReferenceCheckTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A recipe input material.missing gives a check-5 record naming the recipe and field; a recipe output piece.wall.stick where ore/material/item is expected gives a check-5 wrong-kind record.
  Given: fixture recipes as described; piece.wall.stick defined, material.missing not defined
  When: validated
  Then: one check-5 record naming the recipe id and the input field; one check-5 record identifying wrong kind for the output field
  Edge cases: an input referring to an existing id of an allowed kind gives zero records

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/ReferenceCheckTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-014-definition-schema-field-checks.md`
- Unlocks: stories 016, 023
