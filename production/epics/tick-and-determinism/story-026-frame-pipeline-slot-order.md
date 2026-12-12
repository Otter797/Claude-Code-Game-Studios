# Story 026: FramePipeline runs slots P1 to P8 in order every frame and skips a slot with no participant

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R4, R6, R9 frame order)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D2)
**ADR Decision Summary**: `FramePipeline` (`StarHaul.Authority`) runs a fixed list of slots every frame: P1 `FrameClock`, P2 `InputSnapshot`, P3 `FrameSync`, P4 `LocalMovement`, P5 `Targeting`, P6 `Drain`, P7 `Ticks`, P8 `FrameEnd`; a slot with no participant is skipped.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: The pipeline object is plain C# and takes its slot participants through an interface, so the order is testable in EditMode with recording fakes; Presentation cannot be referenced from Authority (ADR-0004 D4).

**Control Manifest Rules (this layer)**:
- Required: `FramePipeline` runs slots P1 `FrameClock` → P2 `InputSnapshot` → P3 `FrameSync` → P4 `LocalMovement` → P5 `Targeting` → P6 `Drain` → P7 `Ticks` → P8 `FrameEnd` — ADR-0005 D2
- Required: game logic runs only from `FramePipeline` slots, or from MonoBehaviour `Update`/`LateUpdate` Presentation code that reads published state — ADR-0005
- Forbidden: game logic from `FixedUpdate`, a state-changing coroutine, Netcode's network tick, or a second custom PlayerLoop entry — ADR-0005, ADR-0014 D1

---

## Acceptance Criteria

*From ADR-0005 D2 (no GDD AC; GDD R4 puts the drain before the ticks and R9 sets the frame order):*

- [ ] **GIVEN** a recording fake registered in every slot, **WHEN** the pipeline runs one frame, **THEN** the slots are called once each in the order `FrameClock`, `InputSnapshot`, `FrameSync`, `LocalMovement`, `Targeting`, `Drain`, `Ticks`, `FrameEnd`; **GIVEN** a slot with no participant, **THEN** it is skipped and the others still run in order.

---

## Implementation Notes

*Derived from ADR-0005 D2 and Key Interfaces:*

`enum FrameSlot { FrameClock, InputSnapshot, FrameSync, LocalMovement, Targeting, Drain, Ticks, FrameEnd }`, `IFrameStep { void Run(in FrameTime t); }`, `FrameTime` carrying the real-time `dt` and `Time.deltaTime`. The Ticks slot is filled by the session's `TickLoop()` (a participant, built by `session-and-authority`); in this epic a fake stands in. Two clocks, on purpose: P1's real-time double drives the tick; ADR-0008 P4 uses `Time.deltaTime` for movement; neither replaces the other.

---

## Out of Scope

- Story 027: register and unregister. Story 028: exception isolation.
- The slot participants (input snapshot, player controller, drain, publish): `input`, `player-controller`, `session-and-authority`.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/FramePipeline.cs`
- `StarHaul/Assets/Scripts/Authority/Tick/FrameSlot.cs`
- `StarHaul/Assets/Scripts/Authority/Tick/IFrameStep.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/FramePipelineTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a recording fake registered in every slot, WHEN the pipeline runs one frame, THEN the slots are called once each in the order FrameClock, InputSnapshot, FrameSync, LocalMovement, Targeting, Drain, Ticks, FrameEnd; GIVEN a slot with no participant, THEN it is skipped and the others still run in order.
  Given: a FramePipeline with an injected fake clock and one recording IFrameStep per FrameSlot, all appending their slot to a shared call log
  When: Run() is called once
  Then: the call log equals [FrameClock, InputSnapshot, FrameSync, LocalMovement, Targeting, Drain, Ticks, FrameEnd] exactly
  Edge cases: for each slot in turn left empty (8 cases, parameterised), the log equals the full order minus that slot; all slots empty: Run() completes with an empty log and no exception; two frames give the order twice (no slot runs twice per frame); registration order across slots (e.g. FrameEnd registered first) does not change call order

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/FramePipelineTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-004-spike-update-phase-order-recorded.md`, `production/epics/tick-and-determinism/story-005-spike-input-same-frame-visibility.md`
- Unlocks: `production/epics/tick-and-determinism/story-027-frame-pipeline-register-unregister.md`, `production/epics/tick-and-determinism/story-028-frame-pipeline-exception-isolation.md`, `production/epics/tick-and-determinism/story-029-frame-clock-one-realtime-read-per-frame.md`, `production/epics/tick-and-determinism/story-030-frame-clock-main-thread-continuations.md`, `production/epics/tick-and-determinism/story-031-entry-runs-once-per-frame-playmode.md`
