# Story 022: With timeScale 0.5 the tick count over 10 s of real time is 300 (±1) at 30 Hz

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6, F1; Acceptance Criterion 78)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D2 P1/P7, D5)
**ADR Decision Summary**: P1 reads `Time.realtimeSinceStartupAsDouble` once to get `frame_dt_s`; the tick is driven by real, unscaled, double-precision time with its own cap, so nothing the engine's time scale or Maximum Allowed Timestep can bend it.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `Time.realtimeSinceStartupAsDouble` is listed unverified in ADR-0005's Post-Cutoff APIs (S1-bis recorded it increasing on every frame of every run, which is the evidence available); it is not `Time.unscaledDeltaTime` and not the engine's scaled frame time. The test runs in a development build or the editor, At Home or a fake of it.

**Control Manifest Rules (this layer)**:
- Required: fixed tick on real unscaled time; the tick and pause are independent of the engine's time scale and Netcode's network time — GDD R6, ADR-0005 D1/D5
- Forbidden: never read Netcode network time; no `Time.*` in rules (P1 is the only reader) — ADR-0005 D7
- Guardrail: 0 B allocated per frame and per tick — ADR-0005

---

## Acceptance Criteria

*From GDD `design/gdd/session-and-authority.md`, Acceptance Criterion 78 (Integration; [A]; R6, F1):*

- [ ] **GIVEN** `Time.timeScale` set to 0.5 in a development build At Home, **WHEN** a measured stretch of real time of about 10 s passes, **THEN** the tick count equals round(measured elapsed real seconds x 30) plus or minus 1 at 30 Hz; the run is invalid (repeat it) if any frame in it took longer than 0.25 s.

---

## Implementation Notes

*Derived from the GDD's R6 and ADR-0005 D2:*

PlayMode test: set `Time.timeScale = 0.5f`, run the real `FramePipeline` with a counting fake in the `Ticks` slot (real P1 clock, real accumulator), wait 10 s of real time, restore `timeScale` in `finally`. The epic's note: ACs 25 and 78 test F1 against fakes, so this can finish before the session exists.

**Moved clause**: GDD AC 78 also says "the clock advanced 10,000 ms (±34)". That is the play-time clock (F2, T11/H5), whose implementation belongs to the `session-and-authority` epic; the clause is removed from this criterion and is verified in `session-and-authority` (no story there yet, so it is not yet covered anywhere). Measure elapsed time with `Time.realtimeSinceStartupAsDouble` read at start and end, not by assuming 10.000 s. 0.25 s is `max_frame_dt_s` territory (ADR-0005 D5); a frame over it makes the cap, not the clock, decide the count. At Home may be the real state or a fake that reports it.

**Open question for the GDD owner**: GDD AC 78 should be split by its owner into a tick-count criterion (this story) and a play-time-clock criterion (`session-and-authority`); this story does not edit the GDD.

---

## Out of Scope

- The play-time clock F2 itself: `session-and-authority`.
- Story 017: the F1 examples with a fake clock.

---

## Files

- `StarHaul/Assets/Tests/PlayMode/Tick/TimeScaleIndependenceTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: With `Time.timeScale` = 0.5 in a development build At Home, over about 10 s of measured real time, tick count = round(measured elapsed real seconds x 30) +/- 1 at 30 Hz; run invalid if any frame > 0.25 s.
  Given: a PlayMode test running the real `FramePipeline` (real P1 clock, real accumulator) with a counting fake in the `Ticks` slot; state At Home (real or a fake reporting it); `Time.timeScale = 0.5f`; tick rate 30 Hz
  When: the test reads `Time.realtimeSinceStartupAsDouble` and the tick count at start, waits about 10 s of real time while recording each frame's real duration, then reads both again; `timeScale` restored in `finally`
  Then: ticks counted = round((end - start) x 30) +/- 1, i.e. about 300, not about 150 (scaled time ignored)
  Edge cases: any frame > 0.25 s marks the run `Assert.Inconclusive` (rerun), never pass or fail; read start/end at the same point of the frame as the P1 clock read so frame offsets cancel; `timeScale` restored even when the test throws; the play-time-clock clause of GDD AC 78 is out of scope (session-and-authority)

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/PlayMode/Tick/TimeScaleIndependenceTests.cs` OR a documented playtest check of the 10 s run.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-017-f1-sequence-stall-and-zero-frames.md`, `production/epics/tick-and-determinism/story-029-frame-clock-one-realtime-read-per-frame.md`, `production/epics/tick-and-determinism/story-031-entry-runs-once-per-frame-playmode.md`
- Unlocks: None
