# Story 038: Rules view carries no display field; display view returns it by id

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-003`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake (with ADR-0001)
**ADR Decision Summary**: Rules data is JSON read into engine-free catalog types in Core; display data is a `DisplayTable` ScriptableObject per kind in `Data/Display/`, keyed by the same ids, not validated and not fingerprinted.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `DisplayTable` is a ScriptableObject (authoring API LOW risk); the test builds one in memory with `ScriptableObject.CreateInstance`.

**Control Manifest Rules (this layer)**:
- Required: display data is a `DisplayTable` ScriptableObject per kind keyed by the same ids
- Forbidden: rules data as a ScriptableObject

---

## Acceptance Criteria

*From GDD AC 31:*

- [ ] **GIVEN** a definition with display data, **WHEN** the catalog is built, **THEN** its rules-view entry carries no display field, and the display view returns the display data under the same id. *(Logic; R7, R8)*

---

## Implementation Notes

*Derived from ADR-0004 D1/D4:* `DisplayTable` lives in `StarHaul.Data`; the display view is a lookup by id and is not part of `CatalogRevision`.

---

## Out of Scope

- Story 039: immutability.

---

## Files

- `StarHaul/Assets/Scripts/Data/DisplayTable.cs`, `DisplayView.cs`
- `StarHaul/Assets/Tests/EditMode/Data/DisplayViewTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A definition with display data has no display field in its rules-view entry, and the display view returns its display data under the same id.
  Given: a fixture definition with rules fields and display data (e.g. icon, name)
  When: the catalog is built
  Then: the rules-view entry type/instance carries no display field (checked by reflection on the rules-view type and by value); display view lookup by the same id returns the fixture's display data
  Edge cases: a definition with no display data returns an empty/absent display entry without throwing

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Data/DisplayViewTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-022-unreadable-asset-fails-catalog.md`
- Unlocks: None
