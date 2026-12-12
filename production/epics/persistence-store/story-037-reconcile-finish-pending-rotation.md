# Story 037: Reconcile finishes a pending rotation from wherever it stopped

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3 outcome 2)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: Reconcile step 1: if `bak0` exists, run the rotation from wherever it stopped; each move only if its source exists and its target is free; `bak3` is deleted only if `bak2` exists. Re-running after a crash at any point gives the same result. A `bak0` cannot survive reconcile.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# on the fake.

**Control Manifest Rules (this layer)**:
- Required: reconcile runs before every load and every write and is idempotent.

---

## Acceptance Criteria

*From ADR-0015 D4 step 1 and Validation Criteria:*

- [ ] Starting from every partial-rotation state on the fake (after the `bak3` delete, after `bak2` to `bak3`, after `bak1` to `bak2`, after `bak0` to `bak1`, and combinations with missing backups), `SaveReconciler.Run` ends with no `bak0`, backups in newest-first order with none lost beyond the one `bak3` that rotation discards, and a second `Run` changes nothing.

---

## Implementation Notes

*Derived from ADR-0015 D4:*

Generate the starting states from the rotation's own step list rather than hand-writing a few. `SaveReconciler.Run(ISaveFiles f)` is idempotent and run only by the writer holding the lock.

---

## Out of Scope

- Stories 038 and 039: the temp-file steps of reconcile.
- Story 040: the full crash-table matrix.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveReconciler.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/ReconcileRotationTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: From every partial-rotation state, SaveReconciler.Run ends with no bak0, backups newest-first with none lost beyond the discarded bak3, and a second Run changes nothing.
  Given: fake states for each rotation stop point (after bak3 delete; after bak2->bak3; after bak1->bak2; after bak0->bak1) crossed with every present/absent combination of bak1..bak3 before rotation (2^3 x 4 cases), each file holding a distinct marker
  When: SaveReconciler.Run executes, then executes again
  Then: bak0 is absent; bak1..bak3 hold markers in newest-first order; the only marker missing is the pre-rotation bak3; the second Run's call log contains no mutating call and the file state is unchanged
  Edge cases: no backups at all with bak0 present; only bak0 present; a rotation move that throws during reconcile leaves a state the next Run finishes

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/ReconcileRotationTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-034-rotation-only-after-successful-landing.md`
- Unlocks: `production/epics/persistence-store/story-038-reconcile-promote-or-delete-temp-when-main-missing.md`, `production/epics/persistence-store/story-039-reconcile-delete-stray-temp-when-main-present.md`
