# Story 023: Retired ids cannot be defined or referenced (checks 3 and 5)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-014`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake (with ADR-0002: Persistence)
**ADR Decision Summary**: `Data/Lists/retired-ids.txt` (shipped, `<id> <build>` per line) and `released-ids.txt` (CI only) back R14; a save carries no tuning and names ids that may be retired.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; lists are passed to the validator as fixtures.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s
- Required: the retired list is append-only (CI check, story 027)

---

## Acceptance Criteria

*From GDD AC 3:*

- [ ] **GIVEN** `ore.cobalt` is on the retired list, **WHEN** a definition uses that id, **THEN** there is a check-3 record; **AND WHEN** a recipe refers to `ore.cobalt`, **THEN** there is a check-5 record for the recipe's field. *(Logic; R9, R14)*

---

## Implementation Notes

*Derived from ADR-0004 D1/D5:* parse the retired list as one id plus build per line.

---

## Out of Scope

- Story 024 (AC51): the record's `retired_in` field. Story 025 (AC10): the Save & Load query.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/RetiredIdCheck.cs`, `Ids/RetiredList.cs`
- `StarHaul/Assets/Tests/EditMode/Core/RetiredIdTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: With ore.cobalt retired, a definition using it gives a check-3 record and a recipe referring to it gives a check-5 record for the recipe's field.
  Given: retired list containing ore.cobalt; fixture 1 defines ore.cobalt; fixture 2 has a recipe input ore.cobalt
  When: validated
  Then: fixture 1: one check-3 record; fixture 2: one check-5 record naming the recipe and field
  Edge cases: a non-retired id gives neither record

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/RetiredIdTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-012-id-grammar-and-kinds.md`, `production/epics/game-data-and-tuning/story-015-reference-and-kind-checks.md`
- Unlocks: stories 024, 025, 026, 027
