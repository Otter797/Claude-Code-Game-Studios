# Story 039: A valid main file loads and a stray `save.tmp` is deleted, never loaded (AC 36)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3, AC 36)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: Reconcile step 3: with the main present, a leftover `save.tmp` is deleted, never loaded (ADR-0002 D6 as written).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# on the fake.

**Control Manifest Rules (this layer)**:
- Required: reconcile deletes a leftover `save.tmp` when `save.json` exists.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 36:*

- [ ] GIVEN a valid main file and a stray temporary file, WHEN loaded, THEN the main file loads and the temporary file is deleted.

---

## Implementation Notes

*Derived from ADR-0015 D4 step 3:*

Include a stray tmp that is complete and newer-looking: it is still deleted when the main exists, because a tmp beside a main means the landing never happened.

---

## Out of Scope

- Story 038: the main-missing cases.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveReconciler.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/ReconcileStrayTempTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A valid main file loads and a stray save.tmp is deleted, never loaded.
  Given: a fake with valid save.json (marker M) and save.tmp (marker T, also valid)
  When: the store loads
  Then: the loaded snapshot carries M with source save.json; save.tmp no longer exists; T was never parsed into the model
  Edge cases: stray tmp unparseable (deleted); stray tmp delete blocked (logged, main still loads)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/ReconcileStrayTempTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-037-reconcile-finish-pending-rotation.md`
- Unlocks: `production/epics/persistence-store/story-040-reconcile-every-crash-row-and-idempotence.md`
