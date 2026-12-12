# Story 027: Presentation fills a slot by registering an IFrameStep and stops by unregistering it

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6, R9)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D2, Key Interfaces)
**ADR Decision Summary**: Presentation code fills its slots by registering an `IFrameStep` for a named slot (Authority cannot reference Presentation, ADR-0004 D4): `IFramePipeline.Register(FrameSlot, IFrameStep)` and `Unregister(FrameSlot, IFrameStep)`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API. Registration and unregistration happen on scene or object lifetime, so the pipeline must tolerate a step unregistering itself during a frame; per-frame list traversal allocates nothing.

**Control Manifest Rules (this layer)**:
- Required: Presentation fills slots by registering an `IFrameStep` — ADR-0005 D2
- Guardrail: 0 B allocated per frame and per tick — ADR-0005
- Required: `StarHaul.Authority` may reference Core, Simulation, Data, Persistence and NGO, not Presentation — ADR-0004 D4

---

## Acceptance Criteria

*From ADR-0005 D2 and Key Interfaces (no GDD AC):*

- [ ] **GIVEN** two steps registered in one slot, **THEN** both run each frame in registration order; **GIVEN** one is unregistered, **THEN** it no longer runs and the other does; **GIVEN** a step that unregisters itself while running, **THEN** the frame completes without an exception and no other step in the slot is skipped or run twice.

---

## Implementation Notes

*Derived from ADR-0005 D2:*

Registration order within a slot is the call order. The ADR names `Register` and `Unregister` on `IFramePipeline`; it does not say what registering the same step twice does (see open question).

**Open question**: duplicate registration of one step in one slot (ignore, throw, or run twice) is not specified in ADR-0005. Choose when implementing and test it.

---

## Out of Scope

- Story 026: slot order. Story 028: exception isolation.
- Allocation over 600 frames: story 036.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/FramePipeline.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/FramePipelineRegistrationTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN two steps registered in one slot, THEN both run each frame in registration order; GIVEN one is unregistered, THEN it no longer runs and the other does; GIVEN a step that unregisters itself while running, THEN the frame completes without an exception and no other step in the slot is skipped or run twice.
  Given: a FramePipeline with recording steps S1 then S2 registered in the same slot (e.g. FrameEnd)
  When: (a) one frame runs; (b) S1 is unregistered and one frame runs; (c) fresh pipeline with S1, S2, S3 in one slot where S2 unregisters itself inside Run, then two frames run
  Then: (a) log [S1, S2]; (b) log [S2]; (c) frame 1 log [S1, S2, S3] with no exception, frame 2 log [S1, S3]
  Edge cases: self-unregister by the first and by the last step in the slot; unregistering a step that was never registered does not throw and changes nothing; re-registering after unregister appends at the end; duplicate registration behaviour is NOT covered until the open question is decided

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/FramePipelineRegistrationTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-026-frame-pipeline-slot-order.md`
- Unlocks: None
