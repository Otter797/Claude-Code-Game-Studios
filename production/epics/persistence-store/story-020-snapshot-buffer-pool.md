# Story 020: A pool of three snapshot buffer sets with single-owner hand-off and zero allocation per save point

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-008` (also `TR-save-014` for the snapshot budget)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: The pool holds three buffer sets (one being written, one pending, one being filled); a newer snapshot displaces the pending one, whose buffers go straight back to the pool; a buffer set has exactly one owner at a time (the main thread until handed to the queue, then the writer until it returns it).
**ADR Version**: 2026-11-30 (ADR-0003 2026-11-27 for the budget)

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Allocation measured with `ProfilerRecorder` "GC Allocated In Frame" or `GC.GetTotalMemory` deltas, never `GC.GetAllocatedBytesForCurrentThread()`.

**Control Manifest Rules (this layer)**:
- Required: a save point on the main thread only takes an immutable snapshot, copied into pooled flat buffer sets (three).
- Guardrail: save snapshot under 1 ms on the main thread at 2,000 pieces, 0 B.
- Forbidden: never measure allocation with `GC.GetAllocatedBytesForCurrentThread()`.

---

## Acceptance Criteria

*From ADR-0015 D6 and Validation Criteria:*

- [ ] A 2,000-piece snapshot taken 1,000 times through the pool allocates 0 bytes on the main thread (measured with `ProfilerRecorder` "GC Allocated In Frame" or `GC.GetTotalMemory` deltas), a buffer set never has two owners, taking a fourth set while three are out is refused (the pool returns no set at once and never waits, so the main thread never blocks), and a displaced pending set returns to the pool at once.

---

## Implementation Notes

*Derived from ADR-0015 D6 (strategy C of spike S6) and ADR-0003 Decision 10:*

Struct arrays such as `PieceRec[]`, shared immutable strings, no per-piece object. The pool and ownership rule are what this story builds; each owner's `Snapshot()` copy is that owner's story. Use the spike story 010's numbers as the budget reference.


Refused, not waits (2026-12-12 revision): ADR-0015 D6 gives three sets (writing, pending, filling) with a newer snapshot displacing the pending one, so a fourth request cannot arise in normal use; if it does, ADR-0003 ("the main thread never blocks on a write") and the one-owner rule rule out waiting, so the pool refuses. Doc value (ADR-0003, ADR-0015 D6). Allocation is measured with `ProfilerRecorder` or `GC.GetTotalMemory` deltas as ADR-0015 D6, ADR-0007 and ADR-0013 name, not `GC.GetAllocatedBytesForCurrentThread()` (spike S6: it returns 0 on Unity's runtime).
---

## Out of Scope

- Story 023: the queue's pending slots (uses this pool).
- Each Simulation owner's snapshot copy (their epics).

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SnapshotBufferPool.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/SnapshotBufferPoolTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: A 2,000-piece snapshot taken 1,000 times through the pool allocates 0 bytes on the main thread; a buffer set never has two owners; a fourth take while three are out is refused at once; a displaced pending set returns to the pool at once.
  Given: pool of three buffer sets sized for 2,000 struct pieces; `ProfilerRecorder` "GC Allocated In Frame" (a `[UnityTest]` that takes the 1,000 snapshots in one frame and reads the recorder's last value the next frame) or `GC.GetTotalMemory(false)` delta
  When: 1,000 take-fill-release cycles after warm-up; then three takes held and a fourth requested; then a newer pending set submitted while one is pending
  Then: allocation = 0 bytes; fourth take returns "no set" synchronously (no wait); displaced pending set's owner becomes the pool and pool available count rises by one immediately; no set is ever held by two owners (owner tag asserted on each transition)
  Edge cases: releasing a set not owned by the caller throws/refused; double release refused; `GC.GetAllocatedBytesForCurrentThread` not used

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/SnapshotBufferPoolTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-010-spike-snapshot-2000-pieces-under-1ms.md`, `production/epics/persistence-store/story-014-isavewriter-interface-in-simulation.md`
- Unlocks: `production/epics/persistence-store/story-023-queue-pending-slots-newest-wins.md`
