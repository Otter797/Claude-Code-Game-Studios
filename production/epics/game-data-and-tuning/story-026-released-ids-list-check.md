# Story 026: Released ids must be defined or retired (CI data check)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-014`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: CI-only check (c): every id on `released-ids.txt` is in the data or on the retired list; the released list is read by CI only and never referenced by the build.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: EditMode test reading the committed list files (Integration (data), kept apart from Logic tests).

**Control Manifest Rules (this layer)**:
- Forbidden: referencing `released-ids.txt` from the build

---

## Acceptance Criteria

*From GDD AC 9:*

- [ ] **GIVEN** a released ids list containing `item.canister` and data with neither that definition nor a retired entry for it, **WHEN** the data validation test runs, **THEN** it fails naming `item.canister`; **AND GIVEN** an empty released ids list, **THEN** that check passes. *(Integration (data); R14)*

---

## Implementation Notes

*Derived from ADR-0004 D5:* the failing case uses a temporary data folder or fixture copy, never the committed data, so the committed-data test (story 028) stays green.

---

## Out of Scope

- Story 027: append-only retired list.

---

## Files

- `StarHaul/Assets/Scripts/Data.Editor/ReleasedIdsCheck.cs`
- `StarHaul/Assets/Tests/EditMode/DataValidation/ReleasedIdsTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A released ids list containing item.canister with neither a definition nor a retired entry fails the data validation test naming item.canister; an empty released ids list passes.
  Given: fixture data folder and released ids list (["item.canister"], then [])
  When: the data validation test's released-ids check runs against the fixtures
  Then: first case fails with a message naming item.canister; second case passes
  Edge cases: item.canister present as a definition passes; present only on the retired list passes

---

## Test Evidence

**Story Type**: Integration (data)
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DataValidation/ReleasedIdsTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-023-retired-ids-checks.md`
- Unlocks: story 028
