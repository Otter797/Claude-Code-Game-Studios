# Story 036: The driver and tick allocate 0 bytes per frame over 600 frames in a development player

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

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (Implementation Guidelines, Validation Criteria, Performance Implications)
**ADR Decision Summary**: The driver must allocate 0 bytes per frame and per tick, measured with ProfilerRecorder "GC Allocated In Frame" or `GC.GetTotalMemory` deltas; the spike found `GC.GetAllocatedBytesForCurrentThread()` returns 0 on Unity's Mono and cannot be used.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: The allocation check named in the epic Overview. Run in a development player on the reference machine (ADR-0007: i9-10850K, RTX 5060 Ti, 1920x1080, VSync off). `ProfilerRecorder` reading in an IL2CPP development player is itself an ADR-0007 Verification item (`health-and-damage` epic notes it); if the recorder reads wrongly there, fall back to `GC.GetTotalMemory` deltas and say so in the record.

**Control Manifest Rules (this layer)**:
- Guardrail: frame pipeline driver 0 B allocated per frame and per tick — ADR-0005
- Required: managed allocation is measured with `ProfilerRecorder` "GC Allocated In Frame" or `GC.GetTotalMemory` deltas — ADR-0005, ADR-0015, ADR-0011
- Forbidden: `GC.GetAllocatedBytesForCurrentThread()` — reads 0 on Unity's Mono — ADR-0005

---

## Acceptance Criteria

*From ADR-0005 Validation Criteria (no GDD AC):*

- [ ] Driver and tick allocate 0 bytes per frame over 600 frames in a development player (ADR-0007 machine), with the real `StarHaulFrame` entry, the real `FramePipeline`, the real accumulator, and `TickSequencer` running both an in-run and a home tick with fakes for the systems, after a warm-up of frames that is excluded and stated.

---

## Implementation Notes

*Derived from ADR-0005 Implementation Guidelines and Performance Implications:*

Memory is fixed: a slot table, one `TickContext`, no per-frame boxing of `in` structs, no captured-closure delegates built per frame, no `string` building in the hot path. Log lines only on failure. Include frames that run 0, 1 and several ticks (a long-frame burst) so the tick count does not change the answer. The result goes in a dated record under `production/qa/` or `docs/architecture/spikes/`, with the build and machine.

**Open question**: where the measurement record is kept (a spike record or `production/qa/`) is not set by ADR-0005; the story uses a dated record under `production/qa/` as a documented check.

---

## Out of Scope

- Per-system tick budgets (H&D < 0.01 ms, oxygen < 0.01 ms): ADR-0007, the owning epics.
- The IL2CPP stability of the entry: story 002.

---

## Files

- `StarHaul/Assets/Tests/PlayMode/Tick/TickDriverAllocationTests.cs`
- `production/qa/tick-driver-allocation-2026-12-XX.md` (measurement record; date set when run)

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

1. Build a development player (Mono or IL2CPP as stated in the record) containing a harness scene with the real StarHaulFrame entry, FramePipeline, accumulator and TickSequencer, with allocation-free fakes for all systems; run it on the ADR-0007 reference machine.
2. The harness alternates in-run and home ticks and includes frames that run 0, 1 and several ticks (a scripted long-frame burst up to the cap).
3. Run a stated warm-up (e.g. 120 frames; the number is recorded), then measure 600 consecutive frames with a ProfilerRecorder on "GC Allocated In Frame" (Memory category), logging per-frame bytes.
   Expected: every one of the 600 frames reports 0 bytes; the harness prints PASS with the max, the sum and the frame count.
4. Confirm in the log that in-run ticks, home ticks, 0-tick frames and multi-tick frames each occurred inside the measured window (counts printed).
5. Write the dated record under production/qa/ with build, machine, warm-up length, counts and result.
   Retain: a screenshot of the player log (or Profiler attached to the player, GC Alloc column) over the measured window, saved as production/qa/evidence/tick-and-determinism-036-zero-alloc.png.
Note: needs a player build on the reference machine; DEFERRED, not BLOCKED.

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/PlayMode/Tick/TickDriverAllocationTests.cs` OR the documented measurement record above.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-002-spike-s1bis-il2cpp-players.md`, `production/epics/tick-and-determinism/story-017-f1-sequence-stall-and-zero-frames.md`, `production/epics/tick-and-determinism/story-021-state-change-stops-remaining-ticks.md`, `production/epics/tick-and-determinism/story-031-entry-runs-once-per-frame-playmode.md`, `production/epics/tick-and-determinism/story-034-run-tick-order-in-run.md`, `production/epics/tick-and-determinism/story-035-run-tick-order-home.md`
- Unlocks: None
