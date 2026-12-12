# Story 039: Revisions are immutable; a held revision still reads its old value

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

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `CatalogRevision` is immutable; live changes build a new `CatalogRevision n+1` through `CatalogRevisionBuilder` (Core, plain C#).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Reflection over Core types; no engine API.

**Control Manifest Rules (this layer)**:
- Required: the catalog is immutable; rules-view types expose no public setter

---

## Acceptance Criteria

*From GDD AC 30:*

- [ ] **GIVEN** a Ready catalog at revision 1 and a reference held to it, **WHEN** a live change makes revision 2, **THEN** the held revision 1 still reads the old value, and the catalog's rules-view types expose no public setter (checked by reflection). *(Logic; R8)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* the builder is exercised directly here with an accepted change; the Authority hand-over is story 060.

---

## Out of Scope

- Story 060: the tick application. Story 061: batching.

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevisionBuilder.cs`
- `StarHaul/Assets/Tests/EditMode/Core/CatalogImmutabilityTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A held revision 1 still reads the old value after a live change makes revision 2, and rules-view types expose no public setter (reflection).
  Given: a Ready catalog at revision 1 holding value V1; a reference to revision 1
  When: CatalogRevisionBuilder applies a live change to V2, producing revision 2
  Then: revision 1 reads V1; revision 2 reads V2; reflection over all rules-view types finds no public property setter and no public non-readonly field
  Edge cases: collections exposed by rules-view types are read-only (no public Add/Set via IList<T>)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/CatalogImmutabilityTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-022-unreadable-asset-fails-catalog.md`
- Unlocks: stories 041, 059, 060
