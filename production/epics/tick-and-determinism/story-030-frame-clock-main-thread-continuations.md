# Story 030: P1 runs main-thread continuations queued from other threads, in order, once each

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R10, R13: waited-write timeouts, F3 retry delays, quit drain)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D2 P1); ADR-0003 (the writer thread's completions)
**ADR Decision Summary**: P1 `FrameClock` also runs main-thread continuations queued by the save writer and real-time timers (waited-write time-outs, F3 retry delays, quit drain). Only the Persistence writer thread is off the main thread.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# with a thread-safe queue (`System.Collections.Concurrent`); no engine API. The queue is drained on the main thread in P1 only.

**Control Manifest Rules (this layer)**:
- Required: only the Persistence writer thread is off the main thread; everything else is main thread — architecture.md §5, ADR-0015
- Guardrail: 0 B allocated per frame when the queue is empty; allocation when a continuation is enqueued is the enqueuer's — ADR-0005
- Required: the writer holds no static state — ADR-0003, ADR-0015

---

## Acceptance Criteria

*From ADR-0005 D2 (no GDD AC; GDD R10 and R13 name the consumers):*

- [ ] **GIVEN** continuations A, B and C enqueued from another thread before a frame, **WHEN** P1 runs, **THEN** they run on the calling (main) thread in enqueue order, each exactly once, before any later slot; **GIVEN** a continuation that throws, **THEN** the exception is logged and B and C still run; **GIVEN** an empty queue, **THEN** P1 allocates nothing.

---

## Implementation Notes

*Derived from ADR-0005 D2 P1:*

The queue is drained fully each frame; a continuation enqueued while draining runs next frame (to avoid an unbounded loop) — the ADR is silent on this (see open question). The writer and timers that enqueue are `persistence-store` and `session-and-authority`; this story supplies the seam only (`IMainThreadQueue.Post(Action)`, shape provisional).

**Open question**: ADR-0005 names what is queued but not the queue's API or the re-entrant enqueue rule; the shape here is provisional and must match what `persistence-store` and `session-and-authority` need once their stories are written.

---

## Out of Scope

- Waited-write time-outs, retry delays and the quit drain themselves: `session-and-authority` and `persistence-store`.
- Story 029: the clock read.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/MainThreadQueue.cs`
- `StarHaul/Assets/Scripts/Authority/Tick/FrameClock.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/MainThreadQueueTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN continuations A, B and C enqueued from another thread before a frame, WHEN P1 runs, THEN they run on the calling (main) thread in enqueue order, each exactly once, before any later slot; GIVEN a continuation that throws, THEN the exception is logged and B and C still run; GIVEN an empty queue, THEN P1 allocates nothing.
  Given: a FramePipeline whose P1 drains an IMainThreadQueue; a worker Thread that Posts A, B, C (each recording ManagedThreadId and its name to a log) and is Joined before the frame (deterministic, no timing); a recording step in InputSnapshot
  When: one frame runs, then a second frame runs
  Then: frame 1 log [A, B, C, InputSnapshot]; each continuation recorded the test (main) thread id, not the worker's; frame 2 runs no continuation
  Edge cases: A throws: exception logged once (LogAssert.Expect), B and C still run in order; empty queue: GC.GetAllocatedBytesForCurrentThread delta across P1 == 0 after one warm-up frame; continuation enqueued while draining runs on the next frame, not this one (assert only once the open question is confirmed)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/MainThreadQueueTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-026-frame-pipeline-slot-order.md`, `production/epics/tick-and-determinism/story-029-frame-clock-one-realtime-read-per-frame.md`
- Unlocks: None
