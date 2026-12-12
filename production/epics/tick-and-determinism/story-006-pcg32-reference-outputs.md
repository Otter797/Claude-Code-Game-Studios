# Story 006: Pcg32 seeding and Next() reproduce the pcg-c-basic reference outputs

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (the primitives have no GDD of their own; consumers: Storms F1/F2, Run Flow F1, Creature AI R11)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (no registry entry covers the determinism primitives; consumer entries such as TR-storms-002/003 and TR-creature-006 belong to other epics)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D6)
**ADR Decision Summary**: The one generator is `pcg32/1`, PCG-XSH-RR with 64-bit state and 32-bit output exactly as the reference `pcg32_random_r` / `pcg32_srandom_r`, in `unchecked` integer arithmetic, in `StarHaul.Core`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: ADR-0005's knowledge risk is HIGH; this story calls no engine API (plain C# integer arithmetic). Mono-vs-IL2CPP agreement is checked in story 016.

**Control Manifest Rules (this layer)**:
- Required: the one generator is `pcg32/1` (PCG-XSH-RR, state `[state, inc]` as two int64 words, `inc` odd); draws are `Next()`/`NextBelow(n)`; no floating-point draw — ADR-0005 D6
- Required: primitives use `unchecked` arithmetic and match their reference implementations' published outputs — ADR-0005 Implementation Guidelines
- Forbidden: `System.Random`, `UnityEngine.Random`, `GetHashCode`, `DateTime`, `Time.*` in rules — ADR-0005 D7

---

## Acceptance Criteria

*From ADR-0005 Validation Criteria (no GDD AC; the epic's determinism pieces have none):*

- [ ] `Pcg32.Seed(42, 54)` produces the first outputs listed in the reference `pcg-c-basic` demo's printed output for that seed and sequence; the expected numbers are copied from the reference source into the test fixture, never from the ADR.

---

## Implementation Notes

*Derived from ADR-0005 D6 and Key Interfaces:*

`struct Pcg32` in `StarHaul.Core` (`noEngineReferences: true`), `AlgorithmId = "pcg32/1"`. Step: `old = state; state = old × 6364136223846793005 + inc` (mod 2^64); `xorshifted = (uint)(((old >> 18) ^ old) >> 27)`; `rot = (int)(old >> 59)`; output `(xorshifted >> rot) | (xorshifted << ((-rot) & 31))`. `Seed(initState, initSeq)`: `state = 0; inc = (initSeq << 1) | 1; Next(); state += initState; Next()`. The reference outputs go into a constant fixture file or factory, not inline in each test.

---

## Out of Scope

- Story 007: `NextBelow`.
- Stories 008 and 009: state words, `WriteState`, `TryRestore`.
- Story 016: the IL2CPP release-player run.

---

## Files

- `StarHaul/Assets/Scripts/Core/Determinism/Pcg32.cs`
- `StarHaul/Assets/Tests/EditMode/Core/Pcg32Tests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Pcg32.Seed(42, 54) produces the first outputs listed in the reference pcg-c-basic demo's printed output for that seed and sequence; the expected numbers are copied from the reference source into the test fixture, never from the ADR.
  Given: a constant fixture (e.g. Pcg32ReferenceVectors.cs) holding the first outputs printed by pcg-c-basic's pcg32-demo for initstate 42, initseq 54, with a comment citing the reference source file and revision they were copied from
  When: a fresh Pcg32 is seeded with Seed(42, 54) and Next() is called once per fixture entry
  Then: each output equals the fixture value at the same index, in order (uint equality, no tolerance)
  Edge cases: two generators seeded identically produce identical sequences (no hidden shared state); a generator seeded (42, 55) diverges from the fixture at the first output; Seed() called twice on the same instance restarts the same sequence; fixture length >= 6 values (the demo's first round)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/Pcg32Tests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-087-assembly-skeleton-adr-0004-d4.md` (the assemblies)
- Unlocks: `production/epics/tick-and-determinism/story-007-pcg32-next-below.md`, `production/epics/tick-and-determinism/story-008-pcg32-state-roundtrip-above-2-63.md`, `production/epics/tick-and-determinism/story-016-primitives-reference-vectors-il2cpp-release.md`
