# Story 009: Pcg32.TryRestore rejects a wrong algorithm name, a wrong array length and an even inc

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (primitive; the handling of an inconsistent part is Save & Load's)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (no registry entry covers the determinism primitives)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D6)
**ADR Decision Summary**: A loaded `clock.generator` whose algorithm is not `"pcg32/1"`, whose array length is not 2, or whose `inc` word is even is inconsistent; `TryRestore` returns false and Save & Load handles the inconsistent part.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# integer arithmetic; no engine call.

**Control Manifest Rules (this layer)**:
- Required: `inc` is always odd; "/1" versions the layout, and any change is a new name and a save-format change — ADR-0005 D6, ADR-0013
- Required: the one generator is `pcg32/1` — ADR-0005 D6

---

## Acceptance Criteria

*From ADR-0005 D6 (no GDD AC):*

- [ ] `TryRestore` returns false for an algorithm other than `"pcg32/1"`, for a state array whose length is not 2 (0, 1 and 3 words), and for an even `inc` word, and returns true for a consistent state; it does not throw for any of these inputs.

---

## Implementation Notes

*Derived from ADR-0005 D6 and Key Interfaces (`TryRestore(string algorithm, ReadOnlySpan<long> state, out Pcg32 g)`, false = inconsistent):*

On false, `g` is the default value and callers must not use it. A null algorithm string is treated as a wrong name (report false rather than throw). Compare the algorithm ordinally.

---

## Out of Scope

- Story 008: the round-trip of a consistent state.
- What Save & Load does with an inconsistent part: the save-and-load epic.

---

## Files

- `StarHaul/Assets/Scripts/Core/Determinism/Pcg32.cs`
- `StarHaul/Assets/Tests/EditMode/Core/Pcg32Tests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: TryRestore returns false for an algorithm other than "pcg32/1", for a state array whose length is not 2 (0, 1 and 3 words), and for an even inc word, and returns true for a consistent state; it does not throw for any of these inputs.
  Given: a consistent long[2] written by WriteState from a seeded Pcg32
  When: TryRestore is called with (a) "pcg32/2", "PCG32/1", "" and null as the algorithm; (b) state spans of length 0, 1 and 3; (c) the consistent words with inc's low bit cleared; (d) the consistent words with "pcg32/1"
  Then: (a), (b), (c) each return false with g == default(Pcg32); (d) returns true; no call throws (Assert.DoesNotThrow around each)
  Edge cases: comparison is ordinal (case-variant name rejected); even inc with the high bit set (negative long) rejected; inc = 0 rejected; length-3 array whose first two words are consistent still rejected

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/Pcg32Tests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-008-pcg32-state-roundtrip-above-2-63.md`
- Unlocks: None
