# Story 028: An exception thrown by one pipeline step is caught and logged, and the remaining steps run that frame

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R4, R6)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D2, Risks, Verification Required 5)
**ADR Decision Summary**: Each slot is wrapped in a `try/catch` that logs and continues, so one failing view cannot stop the session's tick.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: ADR-0005 Verification Required item 5. The 2026-11-30 spike found Unity logs an exception from a custom `updateDelegate` and continues the frame (NGO's `Update`, MonoBehaviour `Update` and `PreLateUpdate` all ran), and that a per-slot `try/catch` inside the entry let slot C run after slot B threw; plain C#, in every run.

**Control Manifest Rules (this layer)**:
- Required: each slot is wrapped in try/catch that logs and continues — ADR-0005 D2
- Required: a tick rule that throws is handled by S&A's Edge Cases (the session's, not the pipeline's) — ADR-0005 Risks

---

## Acceptance Criteria

*From ADR-0005 Verification Required 5 and D2 (no GDD AC):*

- [ ] **GIVEN** steps A, B and C registered in three slots, with B throwing on a given frame, **WHEN** that frame runs, **THEN** B's exception is logged once with the slot name, C still runs that frame, and A, B and C all run on the next frame.

---

## Implementation Notes

*Derived from ADR-0005 D2:*

Catch per step (not only per slot) so one step's failure inside a slot with several steps does not skip the rest of that slot. Assert the log with `LogAssert.Expect`. A thrown exception must not leave `acc` or the pipeline's frame state half-updated: the `Ticks` slot is the session's, and its own handling is `session-and-authority`'s.

---

## Out of Scope

- What a throwing tick rule does to the session: `session-and-authority` Edge Cases.
- Story 031: Unity's handling of an exception leaving the whole entry.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/FramePipeline.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/FramePipelineExceptionTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN steps A, B and C registered in three slots, with B throwing on a given frame, WHEN that frame runs, THEN B's exception is logged once with the slot name, C still runs that frame, and A, B and C all run on the next frame.
  Given: recording steps A (InputSnapshot), B (Drain, throws InvalidOperationException on frame 1 only), C (FrameEnd)
  When: frame 1 then frame 2 run
  Then: frame 1: LogAssert.Expect(LogType.Exception or Error) matching the exception and the text "Drain" exactly once; log [A, B, C]; frame 2: log [A, B, C] and no further error (LogAssert.NoUnexpectedReceived)
  Edge cases: two steps in the same slot where the first throws: the second still runs that frame; a step that throws every frame logs once per frame and never stops the pipeline; the FrameClock step throwing does not prevent P2..P8

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/FramePipelineExceptionTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-026-frame-pipeline-slot-order.md`
- Unlocks: None
