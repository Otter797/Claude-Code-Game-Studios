# Story 021: One dedicated background writer thread, owned by the store, with no static state

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-006`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0003: Home and Storm Persistence (with ADR-0015 D6)
**ADR Decision Summary**: One dedicated `System.Threading.Thread` (`IsBackground = true`, so a missed stop never keeps the process alive), created when the store opens, owned by the store object, with no static state; the single-writer guarantee comes from the writer's own loop. Pooled tasks never run save work.
**ADR Version**: 2026-11-27 (ADR-0003); ADR-0015 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Behaviour under IL2CPP and Play Mode exit is what story 006 recorded.

**Control Manifest Rules (this layer)**:
- Required: one writer, a dedicated `Thread` with `IsBackground = true`, one write at a time.
- Forbidden: never run save work on pooled tasks (`Task.Run`, `ThreadPool`).
- Required: the writer is stopped with its owner's teardown and holds no static state.

---

## Acceptance Criteria

*From ADR-0003 Implementation Guidelines and ADR-0015 D6:*

- [ ] Opening the store starts exactly one thread with `IsBackground = true` and the name `StarHaul.SaveWriter`, two stores in sequence leave no static state shared between them (the second starts clean after the first stops), disposing the store stops the thread (no thread named `StarHaul.SaveWriter` is alive afterwards), and the source contains no `Task.Run` or `ThreadPool` use in the save code.

---

## Implementation Notes

*Derived from ADR-0015 D6 and ADR-0003 Decision 10:*

The queue takes its scheduler as a dependency (ADR-0003 Key Interfaces) so EditMode tests run inline with no thread; this story's thread test is the one that starts the real thread (a PlayMode test is acceptable if EditMode cannot count threads reliably). Single-writer must hold by the writer's own loop, never by assuming which thread runs it.


Thread name (2026-12-12): no ADR or GDD names the writer thread. Value chosen 2026-12-12 under the designer's standing approval; provisional, not in any design doc. The name is `StarHaul.SaveWriter`, set when the thread is created, so it can be counted by name.
---

## Out of Scope

- Story 022: error handling in the loop.
- Story 048: the join on Play Mode exit.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveWriterThread.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/SaveWriterThreadTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: Opening the store starts exactly one background thread named `StarHaul.SaveWriter`; two stores in sequence share no static state; disposing stops the thread; save code has no `Task.Run` or `ThreadPool`.
  Given: store with the real writer thread on a recording `ISaveFiles` fake (PlayMode allowed if EditMode cannot count threads)
  When: open store A, queue a write, dispose; open store B, inspect, dispose; scan save source files
  Then: after open exactly one live `StarHaul.SaveWriter` thread with `IsBackground` true; after dispose zero; store B's initial state (pending count, queue, state machine) equals a fresh store's and contains nothing from A; reflection finds no mutable static fields in Persistence store/writer types; text scan finds no `Task.Run` or `ThreadPool`
  Edge cases: dispose twice is safe; dispose while a write is in flight still ends the thread; thread name provisional (2026-12-12)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/SaveWriterThreadTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-006-spike-w6-writer-thread-lifetime.md`, `production/epics/persistence-store/story-012-persistence-assembly-isavefiles-fake.md`
- Unlocks: `production/epics/persistence-store/story-022-writer-survives-every-error.md`, `production/epics/persistence-store/story-027-culture-invariant-write-test.md`, `production/epics/persistence-store/story-048-editor-writer-join-bound.md`
