# Story 026: The store state machine: Closed, Loading, Idle, Writing, Failed write, Draining, Refused

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (States and Transitions)
**Requirement**: `TR-save-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0003: Home and Storm Persistence
**ADR Decision Summary**: One writer, one write at a time; a failed write is reported and the next request tries again with the whole model; an orderly quit drains the queue.
**ADR Version**: 2026-11-27

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: one writer; at most one snapshot and one note waiting.
- Required: loading goes through `ISaveQueue.LoadAndWait()`; no save is requested until it completes.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, States and Transitions table:*

- [ ] Every transition in the GDD table happens on its trigger and no other does: Closed to Loading on `LoadAndWait`; Loading to Idle on a non-Refused result; Loading to Refused; Idle to Writing on a snapshot or note; Writing to Idle, Writing to Writing, Writing to Failed write; Failed write to Writing on the next request; Idle, Writing or Failed write to Draining on quit; Draining to Closed; Refused to Closed or to Loading (new game); a request in Closed, Loading or Refused (except R8's archive) is refused.

---

## Implementation Notes

*Derived from the GDD States and Transitions table:*

A table-driven EditMode test walks each row. Which load results count as Refused (newer version, locked, unreadable) is `save-and-load`'s R4; here the state machine takes the result as an input.

---

## Out of Scope

- Load result classification and notices (`save-and-load` epic).
- The run-level states of Session & Authority.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveStoreState.cs`
- `StarHaul/Assets/Scripts/Persistence/SaveQueue.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/SaveStoreStateMachineTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Every transition in the GDD States and Transitions table happens on its trigger and no other does; requests in Closed, Loading or Refused (except R8's archive) are refused.
  Given: a store on the in-memory fake with a controlled scheduler and injected clock
  When: each trigger is applied from each state: LoadAndWait; load results New/Loaded/Refused (newer, locked, unreadable); snapshot and note arrival; write success with and without waiting work; write failure after budget; next request after failure; Drain; queue empty plus final note; drain bound expiry; quit or new game from Refused
  Then: the state after each trigger matches the table row; every (state, trigger) pair not in the table leaves the state unchanged and the request is refused
  Edge cases: Request in Closed, Loading and Refused returns refused and makes no ISaveFiles call; New game archive accepted in Refused (unreadable); Drain in Closed refused

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/SaveStoreStateMachineTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-022-writer-survives-every-error.md`, `production/epics/persistence-store/story-023-queue-pending-slots-newest-wins.md`
- Unlocks: `production/epics/persistence-store/story-036-failed-write-retry-with-whole-model.md`, `production/epics/persistence-store/story-046-store-opens-only-by-load-and-wait.md`
