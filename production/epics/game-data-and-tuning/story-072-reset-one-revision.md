# Story 072: Resetting a set raises the revision by exactly one

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Accepted requests in one tick become one new immutable revision.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# panel model and builder.

**Control Manifest Rules (this layer)**:
- Required: one revision per tick of accepted requests

---

## Acceptance Criteria

*From GDD AC 52:*

- [ ] **GIVEN** the panel's "reset" for one set with two changed `live` keys, **WHEN** it is used, **THEN** the catalog revision rises by exactly one. *(Logic; UI Requirements 2)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* the panel's reset issues two requests that the builder folds into one revision.

---

## Out of Scope

- Story 073: the fingerprint's modified flag.

---

## Files

- `StarHaul/Assets/Scripts/DevTools/PanelModel.cs`
- `StarHaul/Assets/Tests/EditMode/DevTools/ResetRevisionTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the panel's "reset" for one set with two changed live keys, WHEN it is used, THEN the catalog revision rises by exactly one.
  Given: test-local set with two live keys changed from their revision 1 values (catalog now at revision N); panel model; revision builder; tick stub
  When: panel model reset for the set, then one tick
  Then: catalog revision == N + 1; both keys hold revision 1 values
  Edge cases: reset of a set with no changed keys produces no new revision

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DevTools/ResetRevisionTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-071-reset-mixed-apply.md`, `production/epics/game-data-and-tuning/story-061-batched-changes-one-revision.md`
- Unlocks: story 073
