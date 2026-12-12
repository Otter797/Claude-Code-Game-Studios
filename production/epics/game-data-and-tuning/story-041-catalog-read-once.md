# Story 041: Each data asset is read exactly once; reset equals revision 1

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-003`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: The catalog is read once at load; "reset" builds requests back to revision 1's values per key, never re-reading assets.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; fake loader counts reads.

**Control Manifest Rules (this layer)**:
- Required: tests use a fake loader and read no asset

---

## Acceptance Criteria

*From GDD AC 49:*

- [ ] **GIVEN** a fake loader that counts reads, **WHEN** the catalog loads and then three live changes are applied and a set is reset, **THEN** each data asset was read exactly once, and the reset set equals revision 1's values. *(Logic; R8, R12 step 7, UI Requirements 2)*

---

## Implementation Notes

*Derived from ADR-0004 D2/D8:* uses the `CatalogRevisionBuilder` from story 039 for the live changes; the Authority tick is faked.

---

## Out of Scope

- Stories 072 to 075: reset semantics in detail.

---

## Files

- `StarHaul/Assets/Tests/EditMode/Data/CatalogReadOnceTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: With a counting fake loader, load + three live changes + one set reset read each data asset exactly once, and the reset set equals revision 1's values.
  Given: a fake loader counting reads per asset; a faked Authority tick
  When: the catalog loads, three live changes are applied via CatalogRevisionBuilder, then one set is reset
  Then: every asset's read count == 1; the reset set's values equal revision 1's values exactly
  Edge cases: the reset set was among the changed ones; other changed sets keep their changed values

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Data/CatalogReadOnceTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-022-unreadable-asset-fails-catalog.md`, `production/epics/game-data-and-tuning/story-039-catalog-immutable-revisions.md`
- Unlocks: None
