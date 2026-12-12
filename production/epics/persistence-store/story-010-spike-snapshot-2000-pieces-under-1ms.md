# Story 010: Spike — a pooled 2,000-piece snapshot costs under 1 ms on the main thread

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R3); budget from ADR-0007
**Requirement**: `TR-save-014`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0007: Reference Machine and Performance Budgets
**ADR Decision Summary**: One reference machine and one budget table; a save snapshot is under 1 ms on the main thread at 2,000 pieces. ADR-0007 requires the 2,000-piece / 1 ms snapshot spike to run as a story before format 1 freezes; ADR-0013's freeze waits on it.
**ADR Version**: 2026-11-30 (ADR-0007; also ADR-0003 2026-11-27, ADR-0013 2026-11-30)

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Spike S6 (`docs/architecture/spikes/2026-11-30-engine-spikes.md`) already measured p95 0.07 to 0.17 ms with 0 bytes allocated for a pooled flat snapshot. This story repeats it as the formal pre-freeze spike on the reference machine, in a built player. Measure allocation with `ProfilerRecorder` ("GC Allocated In Frame") or `GC.GetTotalMemory` deltas, never `GC.GetAllocatedBytesForCurrentThread()`.

**Control Manifest Rules (this layer)**:
- Guardrail: save snapshot under 1 ms on the main thread at 2,000 pieces, 0 B.
- Forbidden: never use `GC.GetAllocatedBytesForCurrentThread()` to measure allocation.
- Required: every performance AC is measured on the reference machine, in the build type the AC names.

---

## Acceptance Criteria

*From ADR-0007 (budget table) and ADR-0003 Verification 1:*

- [ ] On the reference machine, in a built player, over at least 1,000 snapshots of a pooled flat 2,000-piece set, the p95 snapshot cost on the main thread is under 1.0 ms (ADR-0007 budget) and 0 bytes are allocated (measured with `ProfilerRecorder` "GC Allocated In Frame"), and the evidence records CPU, GPU, RAM, OS, drive, build type and resolution.

---

## Implementation Notes

*Derived from ADR-0015 D6 (strategy C: struct arrays such as `PieceRec[]`, shared immutable strings, no per-piece object) and ADR-0007:*

Use a representative piece record (id, type id string shared, three-int cell, rotation, condition) and a pool of three buffer sets. Time with a named `ProfilerMarker` or `Stopwatch` timestamps inside the player (ADR-0007: load budgets use `Stopwatch`; per-system budgets a `ProfilerMarker`). The real owners' snapshot code belongs to their own epics; this story only fixes the strategy and records the number that unfreezes format 1.


Sample size and allocation method (2026-12-12 revision): 1,000 is the count ADR-0015's Validation Criteria use ("0 bytes ... over 1,000 save points"); 1.0 ms is ADR-0007's budget. Allocation is measured with `ProfilerRecorder` ("GC Allocated In Frame") as ADR-0007, ADR-0013 and ADR-0015 D6 name; `GC.GetAllocatedBytesForCurrentThread()` is not used because spike S6 found it returns 0 on Unity's runtime (ADR-0015 D6).
---

## Out of Scope

- Story 020: the product buffer pool.

---

## Files

- `StarHaul/Assets/Spikes/SaveWritePath/` (throwaway spike code)
- `docs/architecture/spikes/<run-date>-save-snapshot-spike.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: On the reference machine in a built player, over >= 1,000 snapshots of a pooled flat 2,000-piece set, p95 main-thread snapshot cost < 1.0 ms and 0 bytes allocated (`ProfilerRecorder` "GC Allocated In Frame"); evidence records CPU, GPU, RAM, OS, drive, build type, resolution.
  Given: built player on the reference machine; struct-array `PieceRec[]` 2,000-piece set (shared type-id strings, three-int cell, rotation, condition); pool of three buffer sets; `ProfilerMarker` or `Stopwatch` timing; `ProfilerRecorder` on "GC Allocated In Frame"
  When: one snapshot per frame for >= 1,000 frames after warm-up
  Then: p95 of the timings < 1.0 ms; allocation in every snapshot frame attributable to the snapshot = 0 bytes; hardware and build fields recorded
  Edge cases: warm-up frames excluded and counted; `GC.GetAllocatedBytesForCurrentThread` not used (returns 0 on Unity, spike S6); frames with other allocating systems isolated (empty scene)

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: documented spike record with machine details in `docs/architecture/spikes/<run-date>-save-snapshot-spike.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/persistence-store/story-020-snapshot-buffer-pool.md`
