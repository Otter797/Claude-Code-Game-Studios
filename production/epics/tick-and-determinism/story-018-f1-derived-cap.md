# Story 018: F1's derived tick cap is 60 at 1 s and 60 Hz, and 2 when 0.1f is stored as a float at 20 Hz

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6, F1; Acceptance Criteria 25, fourth and fifth GIVENs)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D2 P7, D5)
**ADR Decision Summary**: F1 runs in P7 `Ticks`; the cap on ticks is derived from `max_frame_dt_s` and `tick_rate_hz`, not tuned, so a counted frame can never lose time at any legal knob values.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# doubles; no engine API. The 32-bit float knob case matters because the catalog stores `max_frame_dt_s` as a float and the tick reads it as double.

**Control Manifest Rules (this layer)**:
- Required: fixed tick, `tick_rate_hz` = 30 (`apply: restart`) — ADR-0005 D5
- Required: tick tuning values come from catalog data, never a literal in the driver — ADR-0004, coding standards
- Guardrail: 0 B allocated per frame and per tick — ADR-0005

---

## Acceptance Criteria

*From GDD `design/gdd/session-and-authority.md`, Acceptance Criterion 25 (Logic; [A]; F1), fourth and fifth GIVENs:*

- [ ] **GIVEN** `max_frame_dt_s` 1 and 60 Hz, **THEN** the derived cap is 60 and a 1 s frame runs 60 ticks with acc in [0, 1/60). **GIVEN** `max_frame_dt_s` stored as the float 0.1f and 20 Hz, **THEN** the derived cap is 2.

---

## Implementation Notes

*Derived from the GDD's F1 Variables:*

`max_ticks_per_frame = ceil(max_frame_dt_s × tick_rate_hz)`; knob values are read as double, and the product is rounded to 1e-9 before the `ceil`, so 0.1f (0.10000000149) at 20 Hz gives 2, not 3. Add the defaults row (0.25 s at 30 Hz gives 8) and the range corners (0.1 s at 20 Hz gives 2) as extra cases.

---

## Out of Scope

- Story 017: the sequence, stall and zero frames.
- The catalog record `tuning.session_and_authority` and its validation: `game-data-and-tuning`.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/TickAccumulator.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/TickAccumulatorTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN max_frame_dt_s 1 and 60 Hz, THEN the derived cap is 60 and a 1 s frame runs 60 ticks with acc in [0, 1/60). GIVEN max_frame_dt_s stored as the float 0.1f and 20 Hz, THEN the derived cap is 2.
  Given: a TickAccumulator built from knob values read as double
  When: (a) max_frame_dt_s 1.0, 60 Hz, one 1.0 s frame from acc 0; (b) max_frame_dt_s = (double)0.1f, 20 Hz
  Then: (a) derived cap == 60, ticks == 60, 0 <= acc < 1.0/60; (b) derived cap == 2 (not 3)
  Edge cases: defaults 0.25 s at 30 Hz give cap 8; range corner 0.1 s (double) at 20 Hz gives 2; a product exactly on an integer after 1e-9 rounding does not ceil up

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/TickAccumulatorTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-017-f1-sequence-stall-and-zero-frames.md`
- Unlocks: None
