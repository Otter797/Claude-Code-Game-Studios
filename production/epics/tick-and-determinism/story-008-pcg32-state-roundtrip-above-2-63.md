# Story 008: A Pcg32 saved with inc above 2^63 round-trips through its two int64 words and continues the same sequence

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (primitive; the saved shape is ADR-0013's `clock.generator`)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (no registry entry covers the determinism primitives; the save field belongs to the storms and save epics)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D6)
**ADR Decision Summary**: `clock.generator.state` is an array of exactly two int64 words, `[0]` = `state`, `[1]` = `inc`, each the two's-complement bit pattern of the unsigned word (`unchecked((long)u)`, read back with `unchecked((ulong)l)`); `inc` is always odd.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# integer arithmetic; no engine call.

**Control Manifest Rules (this layer)**:
- Required: the one generator is `pcg32/1`, state `[state, inc]` as two int64 words, `inc` odd — ADR-0005 D6
- Required: the unsigned-as-long rule for saved words — ADR-0013
- Forbidden: a change to the algorithm, constants or layout without a new name and a save-format change — ADR-0005 D6, ADR-0013

---

## Acceptance Criteria

*From ADR-0005 Validation Criteria (no GDD AC):*

- [ ] A generator whose `inc` word is above 2^63 is written with `WriteState` into two `long` words, restored through `TryRestore("pcg32/1", …)`, and continues the same sequence as the original for at least 1,000 further draws.

---

## Implementation Notes

*Derived from ADR-0005 D6 and Key Interfaces:*

`void WriteState(Span<long> into)` writes `[state, inc]`; `static bool TryRestore(string algorithm, ReadOnlySpan<long> state, out Pcg32 g)`. Seed with an `initSeq` whose `(initSeq << 1) | 1` exceeds 2^63 (for example `initSeq` above 2^62) so the negative-`long` path is exercised, and also test `state` above 2^63. `WriteState` and `TryRestore` allocate nothing.

---

## Out of Scope

- Story 009: `TryRestore` rejecting inconsistent input.
- The save document's `clock.generator` field and its handling of an inconsistent part: persistence and save epics.

---

## Files

- `StarHaul/Assets/Scripts/Core/Determinism/Pcg32.cs`
- `StarHaul/Assets/Tests/EditMode/Core/Pcg32Tests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A generator whose inc word is above 2^63 is written with WriteState into two long words, restored through TryRestore("pcg32/1", ...), and continues the same sequence as the original for at least 1,000 further draws.
  Given: a Pcg32 seeded with an initSeq above 2^62 so that inc = (initSeq << 1) | 1 > 2^63, advanced a few draws
  When: WriteState writes into a long[2]; TryRestore("pcg32/1", words, out g) is called
  Then: TryRestore returns true; words[1] is negative (two's-complement of the unsigned inc) and unchecked((ulong)words[1]) equals the original inc; original and g produce identical Next() values for 1,000 consecutive draws
  Edge cases: state word above 2^63 (words[0] negative) also round-trips; inc = ulong.MaxValue (all ones, odd) round-trips; round-trip of a restored generator (write -> restore -> write) gives identical words; WriteState/TryRestore allocate 0 bytes (GC.GetAllocatedBytesForCurrentThread delta == 0 after warm-up)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/Pcg32Tests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-006-pcg32-reference-outputs.md`
- Unlocks: `production/epics/tick-and-determinism/story-009-pcg32-restore-rejects-inconsistent.md`
