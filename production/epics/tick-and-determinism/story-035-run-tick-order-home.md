# Story 035: A home tick calls T0, T1 and H2 to H5 in ADR-0005's order, and Storms.AdvanceTo follows the clock advance

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6, R7: the home tick order H2 to H5)
**Requirement**: `TR-session-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D3)
**ADR Decision Summary**: A home tick runs T0 and T1, then H2 Home Valley `RegrowTo(clock)`, H3 Tools & Gear (as T2, then the verb owner's step for a held home use), H4 world step (as T10), H5 clocks: play-time clock by S&A F2, then `Storms.AdvanceTo(playTimeMs)` (at most one storm per call), then F4's note rule. A resolved storm is a save point (P8).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# in `StarHaul.Simulation`; no engine API.

**Control Manifest Rules (this layer)**:
- Required: tick order as direct calls in `TickSequencer.RunTick`; an EditMode test asserts the order for the in-run and home ticks with recording fakes — ADR-0005 D3
- Required: `AdvanceTo` is called after the play-time clock advances in H5, at most one storm per call; no `AdvanceTo` during a run — ADR-0003, ADR-0005 D3
- Forbidden: a registration list, event bus or C# `event` inside the tick — ADR-0005 D3

---

## Acceptance Criteria

*From ADR-0005 Validation Criteria (no GDD AC; GDD R6 and R7 name the order):*

- [ ] **GIVEN** recording fakes for every home-tick system and a world step, **WHEN** one home tick runs, **THEN** the recorded calls are exactly, once each and in this order: T0 (queued tuning, then `SyncForQueries`), T1, H2 `RegrowTo(clock)`, H3 Tools & Gear then the verb owner's held-use step, H4 `World.Step(tick_dt_s)`, H5 play-time clock advance, then `Storms.AdvanceTo(playTimeMs)`, then the note rule; and no in-run step (T2 to T9, T11) is called.

---

## Implementation Notes

*Derived from ADR-0005 D3:*

Same test shape as story 034, with the home fakes. The tick chooses its order by session state At Home vs In Run, passed in or read from the context; the ADR does not say which, see open question.

**Open question**: how `RunTick` knows whether it is a home or an in-run tick (a `TickContext` field, a separate method, or the sequencer's state) is not set by ADR-0005 D3's `TickContext` list (index, `tick_dt_s`, `tick_rate_hz`, `IWorldStep`). Decide when implementing and amend the ADR's Key Interfaces note if a field is added.

---

## Out of Scope

- Story 034: the in-run order. The storm resolution itself and `AdvanceTo`'s rules: `session-and-authority` and the storms work.
- The single `AdvanceTo` on entering At Home (in the state transition, not a tick): `session-and-authority`.

---

## Files

- `StarHaul/Assets/Scripts/Simulation/Tick/TickSequencer.cs`
- `StarHaul/Assets/Tests/EditMode/Simulation/TickSequencerHomeOrderTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN recording fakes for every home-tick system and a world step, WHEN one home tick runs, THEN the recorded calls are exactly, once each and in this order: T0 (queued tuning, then SyncForQueries), T1, H2 RegrowTo(clock), H3 Tools & Gear then the verb owner's held-use step, H4 World.Step(tick_dt_s), H5 play-time clock advance, then Storms.AdvanceTo(playTimeMs), then the note rule; and no in-run step (T2 to T9, T11) is called.
  Given: a TickSequencer in home mode (mechanism per the open question's decision) with recording fakes for every seam, a recording IWorldStep and a fake play-time clock that advances to a known value (e.g. 33 ms from a fixture start)
  When: RunTick runs once
  Then: the call log equals exactly [T0.ApplyQueuedTuning, World.SyncForQueries, T1, H2.RegrowTo, H3.ToolsAndGear, H3.HeldUse, World.Step, H5.ClockAdvance, Storms.AdvanceTo, NoteRule]; Storms.AdvanceTo received the clock value after the H5 advance; RegrowTo received the clock value before it; World.Step received 1.0/TickRateHz
  Edge cases: none of T2..T9 or T11 fakes is called (count 0); switching the same sequencer from home to in-run mode between ticks changes the order on the next tick only

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Simulation/TickSequencerHomeOrderTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-033-tick-context-and-outcome-no-frame-dt.md`, `production/epics/tick-and-determinism/story-034-run-tick-order-in-run.md`
- Unlocks: `production/epics/tick-and-determinism/story-036-driver-zero-allocation-600-frames.md`
