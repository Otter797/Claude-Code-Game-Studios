# Story 016: Independent mistakes give one record each, with no cascade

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
**ADR Decision Summary**: The validator runs the 10 ordered checks and collects every failure as one structured record; a later check does not re-report what an earlier check already failed on.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s

---

## Acceptance Criteria

*From GDD AC 5:*

- [ ] **GIVEN** a catalog with three unrelated mistakes (a badly formed id, a value above its max, an undeclared key), **WHEN** validated, **THEN** there are exactly 3 records; **AND GIVEN** a badly formed id `Ore.X` that two recipes refer to, **THEN** there is exactly 1 record (no cascade). *(Logic; R9)*

---

## Implementation Notes

*Derived from ADR-0004 D5:* an id that fails check 2 is excluded from later reference resolution (check 5), so the two recipes add no record.

---

## Out of Scope

- Stories 012, 014, 015: the individual checks.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/CatalogValidator.cs`
- `StarHaul/Assets/Tests/EditMode/Core/ValidatorCascadeTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Three unrelated mistakes give exactly 3 records; a bad id Ore.X referenced by two recipes gives exactly 1 record (no cascade).
  Given: catalog fixture 1 with a badly formed id, a value above its max and an undeclared key; catalog fixture 2 with definition id Ore.X and two recipes referring to Ore.X
  When: each is validated
  Then: fixture 1 gives exactly 3 records (checks 2, 8, 6); fixture 2 gives exactly 1 record (check 2) and no check-5 records for the recipes
  Edge cases: record count is compared with Assert.AreEqual on the list length, not "at least"

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/ValidatorCascadeTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-013-duplicate-ids.md`, `production/epics/game-data-and-tuning/story-015-reference-and-kind-checks.md`
- Unlocks: story 022
