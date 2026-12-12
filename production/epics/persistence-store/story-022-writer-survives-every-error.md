# Story 022: The writer catches every error, fails every pending wait, reports on the main thread and stays alive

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
**ADR Decision Summary**: The writer catches every error; a write that fails fails every wait on it and says so, never going quiet. After an error the writer stays alive and takes the next request; it never needs restarting. Log lines and results are queued to the main thread.
**ADR Version**: 2026-11-27

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# over the injected scheduler; no engine call on the writer.

**Control Manifest Rules (this layer)**:
- Required: the writer catches every error, fails every pending wait, reports on the main thread and stays alive.
- Forbidden: never call an engine API from the writer.

---

## Acceptance Criteria

*From ADR-0003 Decision 10 and Implementation Guidelines:*

- [ ] When a write throws any exception type (an `IOException`, an unexpected exception from a part writer, an out-of-memory-style failure injected through the fake), every wait on that write completes as failed, one failure notification is queued for the main thread, and the next request is still taken and written successfully by the same writer without restarting it.

---

## Implementation Notes

*Derived from ADR-0003 Decision 10, ADR-0015 D6:*

The failure notification is raised on the main thread when the owner polls (the queue never invokes callbacks from the writer thread). Log lines go through the same main-thread queue. Waited-write timeouts are Session & Authority's, not this story's.

---

## Out of Scope

- Story 036: retry with the whole model after a failure.
- Story 026: the Failed write state.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveQueue.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/WriterErrorHandlingTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: When a write throws any exception type, every wait on it fails, one failure notification is queued for the main thread, and the same writer takes and writes the next request.
  Given: a store on the in-memory fake with an inline/controlled scheduler and a RequestAndWait pending on the write
  When: the write throws, in separate cases, IOException from Replace, InvalidOperationException from a part writer, and an injected OutOfMemoryException; then a new snapshot is requested
  Then: the wait completes as failed exactly once; exactly one failure notification is in the main-thread queue; the writer's thread identity (or instance) is unchanged and the next snapshot lands successfully
  Edge cases: exception thrown during reconcile; exception during a note write (logged, no Failed write); two consecutive failures give two notifications

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/WriterErrorHandlingTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-021-writer-thread-lifecycle.md`
- Unlocks: `production/epics/persistence-store/story-036-failed-write-retry-with-whole-model.md`
