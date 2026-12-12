# Story 034: An in-run tick calls T0 to T11 as direct calls in ADR-0005's order

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6: "its T0–T11 order in a run tick … is the order")
**Requirement**: `TR-session-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D3, Implementation Guidelines)
**ADR Decision Summary**: In a run tick, `TickSequencer.RunTick` calls directly, in order: T0 tick start (queued live tuning, `SyncForQueries`), T1 player inputs (immutable per-tick view), T2 Tools & Gear, T3 Mining, T4 Perception, T5 Creature AI, T6 Hunter Escalation, T7 Oxygen, T8 Health & Damage rate step, T9 Run Flow outcome, T10 world step, T11 clocks. There is no registration list, no event bus and no C# `event` inside the tick.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# in `StarHaul.Simulation`; no engine API. The systems called are other epics' (each Simulation system is built by `session-and-authority`); this story defines each step as an interface seam the sequencer calls and tests with recording fakes.

**Control Manifest Rules (this layer)**:
- Required: tick order lives in `TickSequencer.RunTick(in TickContext)` as direct calls in D3's order; changing it amends ADR-0005; an EditMode test asserts the order for the in-run and home ticks with recording fakes — ADR-0005 D3
- Required: systems read another system's state mid-tick only through the T1 view, a returned result, or the documented interface of a system earlier in the order — ADR-0005
- Forbidden: a registration list, an event bus or a C# `event` inside the tick — ADR-0005 D3, architecture.md event path

---

## Acceptance Criteria

*From ADR-0005 Validation Criteria (no GDD AC; GDD R6 names ADR-0005 D3's T0–T11 as the order):*

- [ ] **GIVEN** recording fakes for every in-run system and a world step, **WHEN** one in-run tick runs, **THEN** the recorded calls are exactly, once each and in this order: T0 (apply queued tuning, then `SyncForQueries`), T1, T2 Tools & Gear, T3 Mining, T4 Perception, T5 Creature AI, T6 Hunter Escalation, T7 Oxygen, T8 Health & Damage rate step, T9 Run Flow outcome, T10 `World.Step(tick_dt_s)`, T11 clocks, with no `AdvanceTo` call during the run tick.

---

## Implementation Notes

*Derived from ADR-0005 D3:*

Each step is a direct call on an injected interface in the order above; the sequencer holds no list. T0 applies queued live tuning changes in arrival order (GD&T R12; S&A R3) before `SyncForQueries`. T1 builds the immutable view that later steps read. T11: if the play-time advance takes the clock to or past `nextStormAtMs` during a run, a play-time note is requested then (S&A R7, F4); the logic of F2 and F4 is `session-and-authority`'s, only the call position is this story's. The seam names (`ITickPlayerInputs`, `IToolsAndGearStep`, …) are provisional.

**Open question**: the seam interfaces are provisional until the owning epics (mining, perception, creature AI, hunter escalation, oxygen, health and damage, run flow, tools and gear) define their `Tick` entry points. This story only fixes the call order; reconcile signatures when those stories are written.

---

## Out of Scope

- The systems' own behaviour (each owner's epic). The cause-of-death rule's EditMode test (D4): `health-and-damage`. The `o_mt` oxygen test: the oxygen work.
- Story 035: the home tick.

---

## Files

- `StarHaul/Assets/Scripts/Simulation/Tick/TickSequencer.cs`
- `StarHaul/Assets/Tests/EditMode/Simulation/TickSequencerRunOrderTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN recording fakes for every in-run system and a world step, WHEN one in-run tick runs, THEN the recorded calls are exactly, once each and in this order: T0 (apply queued tuning, then SyncForQueries), T1, T2 Tools & Gear, T3 Mining, T4 Perception, T5 Creature AI, T6 Hunter Escalation, T7 Oxygen, T8 Health & Damage rate step, T9 Run Flow outcome, T10 World.Step(tick_dt_s), T11 clocks, with no AdvanceTo call during the run tick.
  Given: a TickSequencer with recording fakes for every in-run seam, a recording IWorldStep and a recording Storms fake, all writing to one shared call log; context in in-run mode at 30 Hz
  When: RunTick runs once
  Then: the call log equals exactly [T0.ApplyQueuedTuning, World.SyncForQueries, T1, T2, T3, T4, T5, T6, T7, T8, T9, World.Step, T11] with no other entries; World.Step received tick_dt_s == 1.0/30; Storms.AdvanceTo call count == 0
  Edge cases: two consecutive ticks give the sequence twice with no interleaving; no home-only step (H2, H3 held-use, H5) is called; queued tuning with zero items still logs T0 before SyncForQueries

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Simulation/TickSequencerRunOrderTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-033-tick-context-and-outcome-no-frame-dt.md`
- Unlocks: `production/epics/tick-and-determinism/story-035-run-tick-order-home.md`, `production/epics/tick-and-determinism/story-036-driver-zero-allocation-600-frames.md`
