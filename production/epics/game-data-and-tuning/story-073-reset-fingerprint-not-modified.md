# Story 073: After a full reset the fingerprint is "not modified" and equals revision 1's

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`, `TR-data-013`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `CatalogRevision` carries `Fingerprint` and `Revision1Fingerprint`; `Modified` is true only while they differ.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: fingerprint through `IHash256`; `Modified` derived, not stored

---

## Acceptance Criteria

*From GDD AC 59:*

- [ ] **GIVEN** a set whose `live` keys were changed and then reset to their loaded values, **WHEN** the reset is applied, **THEN** the panel model reports the fingerprint as not modified and it equals revision 1's, though the revision number has risen; **AND GIVEN** a definition field changed live and then its definition reset, **THEN** the same holds. *(Logic; States, UI Requirements 2)*

---

## Implementation Notes

*Derived from ADR-0004 D7:* compares `Fingerprint` with `Revision1Fingerprint`.

---

## Out of Scope

- Story 075: resetting a definition or kind in detail.

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevision.cs`
- `StarHaul/Assets/Tests/EditMode/DevTools/FingerprintModifiedTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a set whose live keys were changed then reset to loaded values, WHEN the reset is applied, THEN the panel model reports the fingerprint not modified and equal to revision 1's, though the revision number has risen; AND the same holds for a definition field changed live and its definition reset.
  Given: Ready catalog at revision 1 (Revision1Fingerprint recorded); case A: a set's live keys changed (revision 2); case B: a definition's live field changed (revision 2)
  When: A: the set is reset and a tick runs; B: the definition is reset and a tick runs
  Then: revision == 3; Fingerprint == Revision1Fingerprint; panel model Modified == false
  Edge cases: while at revision 2 Modified == true; resetting only one of two changed keys leaves Modified == true

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DevTools/FingerprintModifiedTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-072-reset-one-revision.md`, `production/epics/game-data-and-tuning/story-034-golden-fingerprint-canonical-bytes.md`, `production/epics/game-data-and-tuning/story-063-live-definition-field-change.md`
- Unlocks: story 080
