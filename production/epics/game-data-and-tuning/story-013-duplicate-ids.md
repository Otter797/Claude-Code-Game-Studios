# Story 013: Duplicate ids across assets (check 2)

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
**ADR Decision Summary**: One validator in `StarHaul.Core` runs checks 1 to 10 in order and collects structured records.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s (no asset loading)

---

## Acceptance Criteria

*From GDD AC 1:*

- [ ] **GIVEN** two definitions in different fixture assets, both with id `piece.wall.stick`, **WHEN** validated, **THEN** there is exactly one check-2 record, naming both assets. *(Logic; R2, R9)*

---

## Implementation Notes

*Derived from ADR-0004 D5:* the record names both assets; produce one record per duplicated id, not per copy.

---

## Out of Scope

- Story 012: id grammar.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/IdCheck.cs`
- `StarHaul/Assets/Tests/EditMode/Core/DuplicateIdTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Two definitions with id piece.wall.stick in different fixture assets give exactly one check-2 record naming both assets.
  Given: fixture assets A and B each defining piece.wall.stick
  When: the catalog is validated
  Then: exactly one check-2 record; it names asset A and asset B
  Edge cases: three assets with the same id give one record naming all three; the same id twice in one asset

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/DuplicateIdTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-012-id-grammar-and-kinds.md`
- Unlocks: story 016
