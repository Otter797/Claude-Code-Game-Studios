# Story 020: While the tick is stopped or held, F1 runs no ticks and holds acc at 0

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6, F1 "While the tick is stopped or held…")
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D2 P7)
**ADR Decision Summary**: P7 `Ticks` is skipped, with `acc = 0`, outside At Home / In Run, while paused, with a waited write pending, or after P6 changed the session state. Pause is a flag that skips ticks, never `timeScale`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: pause is an explicit flag, never `timeScale` (TR-session-011, owned by `session-and-authority`) — ADR-0005 P7
- Required: when a tick changes the session state, `TickLoop` stops the frame's remaining ticks and sets `acc = 0` — ADR-0005
- Guardrail: 0 B allocated per frame and per tick — ADR-0005

---

## Acceptance Criteria

*No GDD criterion covers this alone; the rule is F1's prose and R6 (GDD `design/gdd/session-and-authority.md`), restated as a testable criterion without adding behaviour:*

- [ ] **GIVEN** any state but At Home and In Run, **or** a paused flag, **or** a waited write pending, **WHEN** a frame of any length is given to F1, **THEN** zero ticks run and `acc` is 0; **GIVEN** a nonzero `acc` when such a hold begins, **THEN** `acc` is 0 afterwards and the first frame after the hold starts from 0.

---

## Implementation Notes

*Derived from the GDD's F1 and ADR-0005 D2 (P7):*

The accumulator takes a "may tick" input from the session (state is At Home or In Run, not paused, no waited write pending); the session itself is the `session-and-authority` epic, so the test uses a fake. Do not touch `Time.timeScale` anywhere.

**Open question**: the GDD criterion that covers the pause flag and waited write holds (R9/R10 criteria) belongs to `session-and-authority`; this story only proves the accumulator's behaviour when told to hold. Confirm no AC of the 3 assigned to this epic (1, 25, 78) is expected to cover it.

---

## Out of Scope

- Setting the pause flag, focus auto-pause, the waited-write state: `session-and-authority`.
- Story 021: a state change inside a frame.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/TickAccumulator.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/TickAccumulatorHoldTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN any state but At Home and In Run, or a paused flag, or a waited write pending, WHEN a frame of any length is given to F1, THEN zero ticks run and acc is 0; GIVEN a nonzero acc when such a hold begins, THEN acc is 0 afterwards and the first frame after the hold starts from 0.
  Given: a TickAccumulator driven by a fake session gate exposing state, paused and waitedWritePending (30 Hz, max_frame_dt_s 0.25)
  When: for each hold cause (each non-ticking session state value, paused = true, waitedWritePending = true) frames of 0, 0.02, 0.25 and 5.0 s are fed
  Then: zero ticks for every frame and acc == 0 after every frame
  Edge cases: acc pre-loaded to 0.03 (from a 0.03 s ticking frame) then a hold begins: acc == 0 after the first held frame; after the hold ends, a 0.02 s frame gives 0 ticks and acc == 0.02 (started from 0, not 0.05); At Home and In Run with no flags tick normally (control case); Time.timeScale is never written (assert unchanged)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/TickAccumulatorHoldTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-017-f1-sequence-stall-and-zero-frames.md`
- Unlocks: None
