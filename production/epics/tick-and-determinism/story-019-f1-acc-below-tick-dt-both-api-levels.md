# Story 019: F1's acc never exceeds below(tick_dt_s) under either API compatibility level

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6, F1; Acceptance Criteria 25, last GIVEN)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D2 P7)
**ADR Decision Summary**: P7 runs F1, whose remainder `acc` stays in [0, tick_dt_s) using `below(x) = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(x) − 1)`, which works under either of Unity's API compatibility levels (`Math.BitDecrement` is not guaranteed under .NET Framework).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: "Both API compatibility levels" means .NET Standard 2.1 and .NET Framework, the two Unity offers. The project's setting is fixed in `ProjectSettings`; the test proves the code does not depend on `Math.BitDecrement`. How to run the suite under the other level is not given by the GDD or ADR (see open question).

**Control Manifest Rules (this layer)**:
- Required: F1 in double precision, `below()` in the `BitConverter` form — GDD F1, ADR-0005 D5
- Forbidden: `Math.BitDecrement` (not guaranteed under the .NET Framework profile) — GDD F1

---

## Acceptance Criteria

*From GDD `design/gdd/session-and-authority.md`, Acceptance Criterion 25 (Logic; [A]; F1), last GIVEN:*

- [ ] **GIVEN** any frame, **THEN** acc never exceeds F1's `below(tick_dt_s)` (the `BitConverter` form), tested under both API compatibility levels: .NET Standard 2.1 and .NET Framework, the second run as a CI matrix job that switches the project's Api Compatibility Level before running the same EditMode suite.

---

## Implementation Notes

*Derived from the GDD's F1:*

Property test over a fixed table of frame lengths (0, tiny, exactly `tick_dt_s`, exact multiples of it, just below a multiple, `max_frame_dt_s`, larger than it) at 20, 30, 45 and 60 Hz, asserting `0 <= acc <= below(tick_dt_s)` after every frame. No random frame lengths: tests are deterministic. For positive finite `x`, `below(x)` is the next double below `x`.

**CI matrix**: the two levels are named .NET Standard 2.1 and .NET Framework (Unity's `ApiCompatibilityLevel.NET_Standard` and `ApiCompatibilityLevel.NET_Unity_4_8`). The unity-test-runner workflow (`game-ci/unity-test-runner@v4`) runs this suite as a two-entry matrix, `api-level: [NET_Standard, NET_Unity_4_8]`, and the second entry sets the level with a `-executeMethod` build-setup step before the test run. Both entries must pass; the test evidence note records the two levels and the job names. The GDD and ADR do not give the method; the matrix is this story's.

---

## Out of Scope

- Story 017: the tick-count examples. Story 018: the cap.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/TickAccumulator.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/TickAccumulatorBoundTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: For any frame, acc never exceeds F1's `below(tick_dt_s)` (BitConverter form), under both .NET Standard 2.1 and .NET Framework API compatibility levels.
  Given: the F1 accumulator with real `below()`; a fixed table of frame lengths: 0, tiny (double.Epsilon and 1e-9), exactly `tick_dt_s`, exact multiples (2x, 3x), just below a multiple (`below(2*tick_dt_s)`), `max_frame_dt_s`, and above it; tick rates 20, 30, 45, 60 Hz
  When: each sequence of frames is fed to the accumulator
  Then: after every frame `0 <= acc <= below(tick_dt_s)`; the same EditMode suite passes in both CI matrix entries `api-level: [NET_Standard, NET_Unity_4_8]` (second set via `-executeMethod` before the run); the evidence note names both levels and job names
  Edge cases: `below(x)` equals the next double below x for positive finite x (check against `BitConverter.Int64BitsToDouble(bits - 1)`); a frame exactly `tick_dt_s` leaves acc 0, not `tick_dt_s`; frame above `max_frame_dt_s` is capped before accumulating; no random frame lengths

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/TickAccumulatorBoundTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-017-f1-sequence-stall-and-zero-frames.md`
- Unlocks: None
