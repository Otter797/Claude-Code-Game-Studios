# Story 011: Hash64.Of(a, b) is Mix64(Mix64(a) ^ b) on bit patterns, and a fixed a gives distinct results for distinct b

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (primitive; consumer is Run Flow F1, `design/gdd/run-flow.md`)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (no registry entry covers the determinism primitives; consumer TR-runflow-004 belongs to the run-flow work)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D6)
**ADR Decision Summary**: `Hash64(a, b) = Mix64(Mix64(a) ^ b)` on the unsigned bit patterns of two int64 values; for a fixed `a`, distinct `b` give distinct results because `Mix64` is a bijection, so every run of a profile gets a different seed.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# integer arithmetic; no engine call.

**Control Manifest Rules (this layer)**:
- Required: `hash64/1` is the one 64-bit integer hash — ADR-0005 D6
- Required: run seed is `Hash64(profileSeed, runsStarted - 1)` (Run Flow F1); never reuse another stream's name — ADR-0005 D6

---

## Acceptance Criteria

*From ADR-0005 D6 (no GDD AC):*

- [ ] `Hash64.Of(a, b)` returns the bit pattern, as a `long`, of `Mix64(Mix64((ulong)a) ^ (ulong)b)` for negative, zero and positive inputs, and for one fixed `a` the results for 10,000 distinct consecutive `b` values are all different.

---

## Implementation Notes

*Derived from ADR-0005 D6 and Key Interfaces (`static long Of(long a, long b)`):*

Convert with `unchecked((ulong)a)` and `unchecked((long)result)`. The expected values for the formula check are computed from the story 010 `Mix64` in the test, not stored; a stored reference value for one pair may be added once derived independently of this code.

---

## Out of Scope

- Story 010: `Mix64` itself.
- The stream seeding table (run seed, den streams, hunter stream): applied by the consuming epics (run flow, creature AI, hunter escalation).

---

## Files

- `StarHaul/Assets/Scripts/Core/Determinism/Hash64.cs`
- `StarHaul/Assets/Tests/EditMode/Core/Hash64Tests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Hash64.Of(a, b) returns the bit pattern, as a long, of Mix64(Mix64((ulong)a) ^ (ulong)b) for negative, zero and positive inputs, and for one fixed a the results for 10,000 distinct consecutive b values are all different.
  Given: Hash64.Mix64 from story 010
  When: Of(a, b) is called for every pair from a, b in {long.MinValue, -1, 0, 1, long.MaxValue, a fixture seed}
  Then: each result equals unchecked((long)Mix64(Mix64(unchecked((ulong)a)) ^ unchecked((ulong)b))), computed in the test
  Edge cases: for a fixed a (fixture constant), b = 0..9,999 inserted into a HashSet<long> gives Count == 10,000; the same check with b starting at -5,000 (crossing zero) also gives 10,000 distinct; Of(a, b) != Of(b, a) is NOT asserted (not in the criterion)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/Hash64Tests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-010-splitmix64-mix64-reference.md`
- Unlocks: `production/epics/tick-and-determinism/story-016-primitives-reference-vectors-il2cpp-release.md`
