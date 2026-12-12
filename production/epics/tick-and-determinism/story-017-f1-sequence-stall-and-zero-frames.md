# Story 017: F1 accumulator gives 1, 1, 2 ticks for the AC 25 frame sequence, 7 ticks for a 5 s stall and 0 ticks for a 0 s frame

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6, F1; Acceptance Criteria 25, first three GIVENs)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D2 P7, D5)
**ADR Decision Summary**: P7 `Ticks` runs F1 to get 0..`max_ticks_per_frame` ticks per frame; the tick rate is 30 Hz and a long frame counts as at most `max_frame_dt_s`, so the game never tries to catch up for seconds.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: The accumulator is plain C# in doubles and calls no engine API; the engine-facing clock read is story 029.

**Control Manifest Rules (this layer)**:
- Required: fixed tick, `tick_rate_hz` = 30 (`apply: restart`); `RunTick` takes no frame `dt` — ADR-0005 D5, ADR-0014 D1
- Forbidden: never tick the Simulation from `FixedUpdate`, Netcode's network tick or a second custom PlayerLoop entry — ADR-0005, ADR-0014 D1
- Guardrail: the driver allocates 0 B per frame and per tick — ADR-0005

---

## Acceptance Criteria

*From GDD `design/gdd/session-and-authority.md`, Acceptance Criterion 25 (Logic; [A]; F1), first three GIVENs:*

- [ ] **GIVEN** 30 Hz, `max_frame_dt_s` 0.25 and a frame sequence of 0.05, 0.04, 0.05 s from acc 0, **WHEN** F1 runs, **THEN** ticks are 1, 1, 2 and acc ends at 0.00667 (±1e-6). **GIVEN** a 5 s frame from acc 0, **THEN** 7 ticks run and acc ≈ 0.01667 (±1e-6). **GIVEN** 0 s, **THEN** 0.

---

## Implementation Notes

*Derived from the GDD's F1 and ADR-0005 D2 (P7):*

```
max_ticks_per_frame = ceil(max_frame_dt_s × tick_rate_hz)   (rounded to 1e-9 before the ceil)
acc   = acc + min(frame_dt_s, max_frame_dt_s)
ticks = min(floor(acc / tick_dt_s), max_ticks_per_frame)
acc   = clamp(acc − ticks × tick_dt_s, 0, below(tick_dt_s))
```

All in double precision; `tick_dt_s = 1 / tick_rate_hz`. Written against a fake clock and fake tick callback so no scene or Netcode is needed. The accumulator takes `frame_dt_s` as an argument; reading `Time.realtimeSinceStartupAsDouble` is P1's (story 029).

**Open question**: ADR-0005 D2 puts F1 in `Session.TickLoop()` (P7, `StarHaul.Authority`), but the Session class belongs to `session-and-authority`. Plan: a small plain-C# `TickAccumulator` in `StarHaul.Authority` that `Session.TickLoop()` will call; confirm the name and location when implementing.

---

## Out of Scope

- Story 018: the derived cap at the knob extremes and with a float-stored knob.
- Story 019: the `below()` bound under both API compatibility levels.
- Story 020: held states (`acc = 0`). Story 021: state change stops the frame's ticks.
- Story 022: GDD AC 78 (real unscaled time).

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/TickAccumulator.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/TickAccumulatorTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN 30 Hz, max_frame_dt_s 0.25 and a frame sequence of 0.05, 0.04, 0.05 s from acc 0, WHEN F1 runs, THEN ticks are 1, 1, 2 and acc ends at 0.00667 (±1e-6). GIVEN a 5 s frame from acc 0, THEN 7 ticks run and acc ~ 0.01667 (±1e-6). GIVEN 0 s, THEN 0.
  Given: a TickAccumulator configured with tick_rate_hz 30 and max_frame_dt_s 0.25 (values from a test tuning fixture), acc 0, and a counting fake tick callback
  When: (a) frames 0.05, 0.04, 0.05 are fed in order; (b) a fresh accumulator is fed one 5.0 s frame; (c) a fresh accumulator is fed one 0.0 s frame
  Then: (a) per-frame tick counts are 1, 1, 2 and final acc is within 1e-6 of 0.0066667 (intermediate acc 0.0166667 and 0.0233333 also checked); (b) 7 ticks and acc within 1e-6 of 0.0166667; (c) 0 ticks and acc 0
  Edge cases: 5 s frame is clamped to 0.25 s before accumulation (cap 8 is not reached); frame of exactly tick_dt_s gives 1 tick; the accumulator reads no Time.* (frame_dt_s is an argument)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/TickAccumulatorTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-087-assembly-skeleton-adr-0004-d4.md` (the assemblies)
- Unlocks: `production/epics/tick-and-determinism/story-018-f1-derived-cap.md`, `production/epics/tick-and-determinism/story-019-f1-acc-below-tick-dt-both-api-levels.md`, `production/epics/tick-and-determinism/story-020-f1-held-states-zero-acc.md`, `production/epics/tick-and-determinism/story-021-state-change-stops-remaining-ticks.md`, `production/epics/tick-and-determinism/story-022-f1-real-unscaled-time-timescale-half.md`
