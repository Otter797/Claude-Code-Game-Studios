# Story 023: The queue holds at most one pending snapshot and one pending note, newest wins within each kind

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3, States and Transitions)
**Requirement**: `TR-save-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0003: Home and Storm Persistence
**ADR Decision Summary**: The queue holds at most one pending main-save snapshot and one pending note. Neither replaces the other; newest-wins applies only within each kind.
**ADR Version**: 2026-11-27

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# over the injected scheduler; EditMode runs it inline.

**Control Manifest Rules (this layer)**:
- Required: at most one main-save snapshot and one play-time note waiting, and neither may replace the other.
- Required: one write at a time, guaranteed by the writer's own loop.

---

## Acceptance Criteria

*From ADR-0003 Decision 10 and Implementation Guidelines:*

- [ ] With a write in flight, requesting snapshots A, B and C and notes N1 and N2 leaves exactly one pending snapshot (C) and one pending note (N2); A or B never reach the disk after C was requested; the snapshot slot and the note slot never displace each other; and a displaced snapshot's buffers return to the pool.

---

## Implementation Notes

*Derived from ADR-0003 Decision 10 and ADR-0015 D6:*

`ISaveQueue.Request(SaveModel)` returns at once; `NotePlayTime(playTimeMs)` has its own pending slot. The order in which the writer picks the next item (load, then pending snapshot and notes) is ADR-0003's ordering; a write finishing with another waiting goes straight to Writing (the GDD's Writing to Writing transition).

---

## Out of Scope

- Story 025: `RequestAndWait`.
- Story 024: `Request` returning at once.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveQueue.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/SaveQueuePendingSlotTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: With a write in flight, snapshots A, B, C and notes N1, N2 leave one pending snapshot (C) and one pending note (N2); A and B never reach disk; slots never displace each other; displaced buffers return to the pool.
  Given: a store whose fake blocks the in-flight write until released, and a snapshot pool with a known free count
  When: Request(A), Request(B), Request(C), NotePlayTime(N1), NotePlayTime(N2) are called, then the fake is released and the queue runs dry
  Then: pending slots hold C and N2 before release; the files written after release contain C and N2 only; the pool free count after A and B are displaced equals the starting count minus in-flight minus C
  Edge cases: only notes requested; only snapshots requested; request after the queue drains is written normally

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/SaveQueuePendingSlotTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-020-snapshot-buffer-pool.md`, `production/epics/persistence-store/story-022-writer-survives-every-error.md`
- Unlocks: `production/epics/persistence-store/story-025-request-and-wait-semantics.md`, `production/epics/persistence-store/story-049-drain-without-blocking-final-note.md`
