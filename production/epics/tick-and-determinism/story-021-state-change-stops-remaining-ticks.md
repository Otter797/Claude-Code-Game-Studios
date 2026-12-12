# Story 021: A session-state change in tick 1 of a 3-tick frame runs no tick 2 and sets acc to 0

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R4, R6, F1 "If a request changes the session state, the frame's remaining ticks are not run")
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D3 "After a tick", Implementation Guidelines)
**ADR Decision Summary**: If a tick raises a session-state change (Run Flow's run end → Ending Run), the frame's remaining ticks are not run and `acc = 0`; `TickSequencer.RunTick` reports it through a `TickOutcome` `StateChanged` flag.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: when a tick changes the session state, `TickLoop` stops the frame's remaining ticks and sets `acc = 0` — ADR-0005
- Required: `TickSequencer.RunTick` takes no frame `dt` — ADR-0005 D5

---

## Acceptance Criteria

*From ADR-0005 Validation Criteria (no GDD AC; GDD F1 states the rule):*

- [ ] **GIVEN** a frame for which F1 asks for 3 ticks and a fake `RunTick` that reports `StateChanged` on its first call, **THEN** exactly 1 tick runs, no second or third tick runs, and `acc` is 0 afterwards.

---

## Implementation Notes

*Derived from ADR-0005 D3 and Key Interfaces (`TickOutcome`):*

The loop calls `RunTick` up to `ticks` times and breaks on `StateChanged`. Add the negative case (no `StateChanged`: all 3 run, `acc` as F1 gives) and a state change on tick 2 (2 ticks run). The real `TickOutcome` type arrives in story 033; this story may use a minimal struct with the same shape and swap it then.

---

## Out of Scope

- Story 033: `TickContext` and `TickOutcome` types.
- The state machine itself (Ending Run, At Home) and "on entering At Home the single `AdvanceTo` runs before the first drain": `session-and-authority`.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/TickAccumulator.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/TickLoopStateChangeTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a frame for which F1 asks for 3 ticks and a fake RunTick that reports StateChanged on its first call, THEN exactly 1 tick runs, no second or third tick runs, and acc is 0 afterwards.
  Given: a TickAccumulator at 30 Hz from acc 0 and a 0.11 s frame (F1 gives 3 ticks; avoid 0.1 s, which sits on a floating-point tick boundary), and a fake RunTick recording each call
  When: the frame is run with the fake returning StateChanged on call 1
  Then: fake call count == 1 and acc == 0
  Edge cases: fake never reports StateChanged: 3 calls and acc as F1 computes; StateChanged on call 2: 2 calls and acc == 0; StateChanged on call 3: 3 calls and acc == 0; the tick index passed to each call increments by 1

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/TickLoopStateChangeTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-017-f1-sequence-stall-and-zero-frames.md`, `production/epics/tick-and-determinism/story-033-tick-context-and-outcome-no-frame-dt.md`
- Unlocks: `production/epics/tick-and-determinism/story-036-driver-zero-allocation-600-frames.md`
