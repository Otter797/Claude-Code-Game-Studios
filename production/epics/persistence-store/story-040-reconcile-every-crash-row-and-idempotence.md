# Story 040: Reconcile from every row of the crash table ends in one stable state and loads the expected snapshot

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3 outcomes 1 to 3)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: "At every instant the newest complete snapshot is recoverable by reconcile." D4's crash table lists what each kill point leaves on disk and what the next start loads.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# on the fake; the real-process kill version is story 008 (spike).

**Control Manifest Rules (this layer)**:
- Required: reconcile is idempotent and runs before every load and every write.

---

## Acceptance Criteria

*From ADR-0015 Validation Criteria and D4's crash table:*

- [ ] Starting the fake from each row of D4's table (killed while writing `save.tmp`; after `Flush(true)` before landing; inside `File.Replace` in the "unable to move replacement" state; after landing before or during rotation; first write before `File.Move`; main present but unreadable) and from every partial rotation, reconcile then load ends in one stable state that loads the snapshot the table names, and running reconcile a second time changes nothing.

---

## Implementation Notes

*Derived from ADR-0015 D4:*

Drive the table as data. The last row (main unreadable, newest readable `bak1` to `bak3` loads) is the load order in story 043. The "run-start marker that never landed means the run never started" consequence is Session & Authority's and the note's (`onRun` false), not asserted here.

---

## Out of Scope

- Story 008: the process-kill harness.
- Story 042: the note's reconcile.

---

## Files

- `StarHaul/Assets/Tests/EditMode/Persistence/ReconcileCrashTableTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Reconcile from every row of D4's crash table and every partial rotation ends in one stable state that loads the snapshot the table names; a second reconcile changes nothing.
  Given: fake states for each D4 row: killed while writing save.tmp; after Flush(true) before landing; inside Replace in the "unable to move replacement" state; after landing before or during rotation; first write before Move; main present but unreadable; plus every partial-rotation state from story 037
  When: reconcile then load runs; then reconcile runs again
  Then: the loaded snapshot's marker equals the one the D4 row names; the second reconcile issues no mutating call and the file state is unchanged
  Edge cases: unreadable main with unreadable backups gives the table's named outcome; every row also checked with the note files present

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/ReconcileCrashTableTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-033-landing-decided-from-files-after-failed-replace.md`, `production/epics/persistence-store/story-038-reconcile-promote-or-delete-temp-when-main-missing.md`, `production/epics/persistence-store/story-039-reconcile-delete-stray-temp-when-main-present.md`, `production/epics/persistence-store/story-043-load-and-wait-read-order-no-timeout.md`
- Unlocks: None
