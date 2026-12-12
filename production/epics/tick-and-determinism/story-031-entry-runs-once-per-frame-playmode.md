# Story 031: The production StarHaulFrame entry runs the pipeline once per frame, before every MonoBehaviour Update

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D1, D2); ADR-0014 D1
**ADR Decision Summary**: The entry's delegate calls `FramePipeline.Run()` once per frame at the head of `Update`; Presentation views and the HUD run afterwards in MonoBehaviour `Update`/`LateUpdate` and read published state only.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1), NGO 2.14.0 | **Risk**: HIGH
**Engine Notes**: This is the production-code counterpart of spike stories 001 and 002. Run in PlayMode (editor); the IL2CPP player runs belong to those spike stories and to story 036.

**Control Manifest Rules (this layer)**:
- Required: one `StarHaulFrame` at the head of `Update`; the entry's delegate calls `FramePipeline.Run()` — ADR-0005 D1
- Forbidden: game logic from `FixedUpdate`, Netcode's network tick or a second custom PlayerLoop entry — ADR-0005, ADR-0014 D1
- Guardrail: 0 B allocated per frame — ADR-0005

---

## Acceptance Criteria

*From ADR-0005 D1 and Validation Criteria (S1-bis passes: once per frame; no GDD AC):*

- [ ] **GIVEN** the production installer in Play Mode with a counting step in the `Ticks` slot and a MonoBehaviour whose `Update` records the pipeline's frame counter, **WHEN** 300 frames run, **THEN** the pipeline ran exactly once on each of the 300 frames (no doubled or missed frame), and on every frame its run was recorded before that MonoBehaviour's `Update`.

---

## Implementation Notes

*Derived from ADR-0005 D1, D2:*

Use a `[DefaultExecutionOrder(-32000)]` MonoBehaviour as the "earliest `Update`" probe, as the S1-bis harness did. The test must not rely on `FixedUpdate`. If NGO is not running (no session) the pipeline still runs; its absent slots are skipped.

---

## Out of Scope

- Stories 001 and 002: the spike runs. Story 036: allocation over 600 frames in a development player.
- The real slot participants.

---

## Files

- `StarHaul/Assets/Tests/PlayMode/Tick/StarHaulFrameEntryTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the production installer in Play Mode with a counting step in the Ticks slot and a MonoBehaviour whose Update records the pipeline's frame counter, WHEN 300 frames run, THEN the pipeline ran exactly once on each of the 300 frames (no doubled or missed frame), and on every frame its run was recorded before that MonoBehaviour's Update.
  Given: a PlayMode test scene with the real PlayerLoopInstaller; a counting step in the Ticks slot recording Time.frameCount per run; a [DefaultExecutionOrder(-32000)] probe MonoBehaviour recording, in Update, Time.frameCount and the pipeline's last-run frame
  When: yield 300 frames (frame-count based, not time based) after one warm-up frame
  Then: the pipeline's recorded frameCounts are 300 consecutive integers with no duplicate and no gap; for every frame the probe saw pipelineLastRunFrame == Time.frameCount
  Edge cases: no NGO session running (absent slots skipped, pipeline still runs); no FixedUpdate is used by the test; a frame with 0 ticks still counts as a pipeline run

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/PlayMode/Tick/StarHaulFrameEntryTests.cs` OR a documented playtest check.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-001-spike-s1bis-editor-head-of-update.md`, `production/epics/tick-and-determinism/story-002-spike-s1bis-il2cpp-players.md`, `production/epics/tick-and-determinism/story-023-installer-remove-then-insert-head-of-update.md`, `production/epics/tick-and-determinism/story-026-frame-pipeline-slot-order.md`
- Unlocks: `production/epics/tick-and-determinism/story-022-f1-real-unscaled-time-timescale-half.md`, `production/epics/tick-and-determinism/story-036-driver-zero-allocation-600-frames.md`, `production/epics/tick-and-determinism/story-039-fresh-install-start-to-home.md`
