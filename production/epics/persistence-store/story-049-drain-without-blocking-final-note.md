# Story 049: `Drain` writes what waits plus a final note, never blocks the main thread and never takes a new snapshot

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3, R7, States: Draining)
**Requirement**: `TR-save-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0003: Home and Storm Persistence (with ADR-0015 D8)
**ADR Decision Summary**: `Drain()` is always accepted and waits for whatever is in flight or pending. On an orderly quit the queue is drained and a final note is written; no new snapshot is taken on quit, and correctness never depends on this step. In a built player the quit is held by `wantsToQuit` and drained over following frames without blocking the main thread; the bounds are Session & Authority's.
**ADR Version**: 2026-11-27 (ADR-0003); ADR-0015 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Behaviour of `wantsToQuit` under IL2CPP is story 007. The quit bridge is ADR-0014 D7 (Session & Authority epic). This story is the store's side only.

**Control Manifest Rules (this layer)**:
- Required: on quit the game only drains the queue and writes a final note, held by `wantsToQuit` without blocking the main thread.
- Forbidden: never take a new snapshot on quit; never block the main thread on a write.

---

## Acceptance Criteria

*From ADR-0003 Decision 13 and ADR-0015 D8:*

- [ ] `Drain()` is accepted in Idle, Writing and Failed write; the caller polls a drained flag each frame without the call blocking; the pending snapshot (if any) and then the final note are written, the state goes Draining to Closed when the queue is empty and the note is written (or the caller's bound runs out), and no snapshot that was not already requested is created by `Drain`.

---

## Implementation Notes

*Derived from ADR-0003 Decision 13:*

The bounds (`waited_write_timeout_s`, `quit_drain_timeout_s`) are enforced by Session & Authority; the store offers "drained yet?" and keeps the writer alive until told to stop. The note's clock is the injected play-time clock (AC 39 belongs to `save-and-load`).

---

## Out of Scope

- The quit bridge, `NetworkManager.Shutdown()` ordering, the bounded waits (`session-and-authority`).
- Closing the window during a pending write in an IL2CPP player (validation criterion needing the quit bridge; belongs to `session-and-authority`'s integration story).

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveQueue.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/DrainTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Drain() is accepted in Idle, Writing and Failed write, never blocks, writes the pending snapshot then the final note, goes Draining to Closed when done or when the caller's bound runs out, and creates no new snapshot.
  Given: a store on the fake with a controlled scheduler and an injected clock, in Idle, Writing (fake holding a write) and Failed write in separate cases, with/without a pending snapshot
  When: Drain() is called and the test polls the drained flag once per simulated frame, releasing the fake
  Then: Drain returns immediately while the fake is held; the write order is pending snapshot then final note; state goes Draining -> Closed once both land; with the fake held past the caller's bound the state goes Closed with the flag set; the snapshot count taken equals the number requested before Drain
  Edge cases: Drain in Closed/Loading/Refused refused; Request during Draining refused; final note failure still ends in Closed

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/DrainTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-007-spike-w7-wantstoquit-il2cpp.md`, `production/epics/persistence-store/story-023-queue-pending-slots-newest-wins.md`, `production/epics/persistence-store/story-041-play-time-note-write-path.md`
- Unlocks: None in this epic (called by the `session-and-authority` quit bridge)
