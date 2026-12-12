# Story 024: `Request` returns at once and does no file or serialization work on the calling thread

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0003: Home and Storm Persistence
**ADR Decision Summary**: On the main thread a save point only takes a snapshot and hands it to the queue; serializing and file work never run on the main thread except where the game waits; the queue takes its scheduler as a dependency so EditMode tests run it inline with no thread.
**ADR Version**: 2026-11-27

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Forbidden: never serialize or touch files on the main thread; never block the main thread on a write.
- Required: the queue takes its scheduler as a dependency.

---

## Acceptance Criteria

*From ADR-0003 Decision 10 and Implementation Guidelines:*

- [ ] With a scheduler that never runs queued work, `Request(snapshot)` and `NotePlayTime(ms)` return without any call to `ISaveFiles` or the part writers and without waiting; and with the inline (manual) scheduler the same calls produce the write through the scheduler, in a test with a recording `ISaveFiles` fake.

---

## Implementation Notes

*Derived from ADR-0003 Key Interfaces:*

The test uses a recording `ISaveFiles` fake and a manual scheduler.


Split (2026-12-12 revision): the criterion keeps the one clause that can be proved on the main thread with a scheduler that never runs queued work. The other two clauses are now notes covered by tests in the same file (`SaveQueueSchedulingTests.cs`), not separate criteria: (a) with the inline (manual) scheduler the same calls produce the write through the scheduler, observed on the recording `ISaveFiles` fake; (b) with the real writer thread, the thread id the fake records for each file call is not the caller's (main thread's) managed thread id (assert writer thread id != caller's thread id).
---

## Out of Scope

- Story 025: `RequestAndWait`, which the Authority layer polls without blocking.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveQueue.cs`
- `StarHaul/Assets/Scripts/Persistence/ISaveScheduler.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/SaveQueueSchedulingTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: With a scheduler that never runs queued work, `Request(snapshot)` and `NotePlayTime(ms)` return without calling `ISaveFiles` or part writers and without waiting; with the inline (manual) scheduler the same calls produce the write through the scheduler.
  Given: recording `ISaveFiles` fake and recording part writers; a never-run scheduler; a manual scheduler
  When: each call is made with the never-run scheduler (test under NUnit `[Timeout]`), then with the manual scheduler followed by running its queue
  Then: never-run: both calls return, fake and part writers record 0 calls; manual: 0 calls before the scheduler runs, the expected write sequence after it runs
  Edge cases: supporting test in the same file — with the real thread, each recorded file call's thread id != caller thread id; repeated Requests before the scheduler runs still record nothing. Note: notes say the inline-scheduler clause moved to notes but the AC still lists it; the spec covers both

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/SaveQueueSchedulingTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-021-writer-thread-lifecycle.md`
- Unlocks: `production/epics/persistence-store/story-025-request-and-wait-semantics.md`
