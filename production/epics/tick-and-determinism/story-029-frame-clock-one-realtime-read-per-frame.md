# Story 029: P1 FrameClock reads Time.realtimeSinceStartupAsDouble once per frame to give frame_dt_s

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6: `frame_dt_s` is the difference of successive `Time.realtimeSinceStartupAsDouble` readings; F1)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D2 P1)
**ADR Decision Summary**: P1 `FrameClock` reads `Time.realtimeSinceStartupAsDouble` once, giving `frame_dt_s` (real, unscaled, double); the engine's scaled frame time and `Time.unscaledDeltaTime` are not used for the tick.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `Time.realtimeSinceStartupAsDouble` is listed unverified in ADR-0005; S1-bis saw it increase on every frame in the editor and all four player builds. The read goes behind an injected clock interface (`IRealtimeClock`) so tests supply their own values; the real one is the only `Time.*` reader in `StarHaul.Authority`.

**Control Manifest Rules (this layer)**:
- Required: fixed tick on real unscaled time, `Time.realtimeSinceStartupAsDouble` — GDD R6, ADR-0005 D2
- Forbidden: `Time.*` in `StarHaul.Simulation` rules — ADR-0005 D7 (the clock lives in Authority)
- Required: dependency injection over singletons for testability — coding standards

---

## Acceptance Criteria

*From ADR-0005 D2 (no GDD AC; GDD R6 states the rule):*

- [ ] **GIVEN** an injected clock returning 10.000, 10.016, 10.050 and 10.050 on four successive frames, **THEN** the `FrameClock` slot publishes `frame_dt_s` of 0 on the first frame (no previous reading), then 0.016, 0.034 and 0 (to 1e-9), and calls the clock exactly once per frame.

---

## Implementation Notes

*Derived from ADR-0005 D2 P1:*

The first frame has no previous reading: its `frame_dt_s` is 0 (so no tick burst at start-up); the ADR does not say so (see open question). The slot is first in the pipeline so P2 to P8 see the same `FrameTime`.

**Open question**: the first-frame value (0) and a non-increasing clock reading (clamp to 0) are not stated in ADR-0005 or the GDD; they follow F1's "`frame_dt_s ≥ 0`". Confirm when implementing.

---

## Out of Scope

- Story 030: main-thread continuations also run in P1.
- Story 022: the time-scale independence check with the real clock.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/FrameClock.cs`
- `StarHaul/Assets/Scripts/Authority/Tick/IRealtimeClock.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/FrameClockTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN an injected clock returning 10.000, 10.016, 10.050 and 10.050 on four successive frames, THEN the FrameClock slot publishes frame_dt_s of 0 on the first frame (no previous reading), then 0.016, 0.034 and 0 (to 1e-9), and calls the clock exactly once per frame.
  Given: a FrameClock step with a fake IRealtimeClock returning the four values in sequence and counting reads; a recording step in InputSnapshot capturing the FrameTime it receives
  When: the pipeline runs four frames
  Then: published frame_dt_s per frame is 0, 0.016, 0.034, 0 each within 1e-9; the fake's read count is 1, 2, 3, 4 after each frame; the later step receives the same frame_dt_s value the FrameClock published
  Edge cases: frames with no step reading time still read the clock once; frame_dt_s is never negative; a non-increasing reading (clamp to 0) is NOT asserted until the open question is confirmed

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/FrameClockTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-026-frame-pipeline-slot-order.md`
- Unlocks: `production/epics/tick-and-determinism/story-022-f1-real-unscaled-time-timescale-half.md`
