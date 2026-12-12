# Story 036: A failed write is retried with the whole model by the next snapshot; a failed note never fails the store (AC 52)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3 outcome 4, R9, AC 52)
**Requirement**: `TR-save-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0003: Home and Storm Persistence
**ADR Decision Summary**: A failed write is reported to the player on the main thread and the next save point tries again with the whole model; a failed note write is logged only and never changes the store's state.
**ADR Version**: 2026-11-27

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# on the fake.

**Control Manifest Rules (this layer)**:
- Required: the store moves Writing to Failed write on a failed write and back to Writing on the next request, which writes the whole model.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 52:*

- [ ] GIVEN a write that failed, WHEN the next snapshot arrives, THEN the whole model is written and success is reported; AND GIVEN `replace_retry_count` 0 and a blocked replace, THEN one attempt, no delay, and one failure reported; AND GIVEN a note write that fails, THEN the store does not enter Failed write and no "Unsaved changes" is reported.

---

## Implementation Notes

*Derived from ADR-0003 Decision 10 and ADR-0015 D3:*

"Unsaved changes" is Session & Authority's indicator; the store's part is that it raises no write-failure notification for a note.

---

## Out of Scope

- Session & Authority's slower retry delays and blocking notice.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveQueue.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/FailedWriteRetryTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: After a failed write the next snapshot writes the whole model and reports success; count 0 with a blocked replace gives one attempt, no delay, one failure; a failed note never enters Failed write.
  Given: a store on the fake with replace_retry_count 3, then 0
  When: (a) a write fails (Replace blocked beyond budget), then the block is cleared and the next snapshot arrives; (b) count 0 and Replace blocked; (c) a note write blocked beyond its budget
  Then: (a) the written file equals the full serialization of the new snapshot and success is reported, state Writing -> Idle; (b) 1 attempt, delay log empty, 1 failure reported; (c) state unchanged (Idle), no failure reported to Session & Authority, one log entry
  Edge cases: two failed writes in a row then success; note failing while in Failed write leaves Failed write

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/FailedWriteRetryTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-022-writer-survives-every-error.md`, `production/epics/persistence-store/story-026-store-state-machine.md`, `production/epics/persistence-store/story-029-per-write-retry-budget.md`, `production/epics/persistence-store/story-041-play-time-note-write-path.md`
- Unlocks: None
