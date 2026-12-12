# Story 010: Hash64.Mix64 reproduces the reference splitmix64.c outputs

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
**ADR Decision Summary**: `Mix64(v)` is the output of the reference SplitMix64 step taken with state `v`: `z = v + 0x9E3779B97F4A7C15; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9; z = (z ^ (z >> 27)) * 0x94D049BB133111EB; return z ^ (z >> 31)`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# integer arithmetic; no engine call.

**Control Manifest Rules (this layer)**:
- Required: `hash64/1` (SplitMix64-based `Hash64(a,b)`) is the one 64-bit integer hash — ADR-0005 D6
- Required: primitives use `unchecked` arithmetic and match their reference implementations' published outputs — ADR-0005 Implementation Guidelines

---

## Acceptance Criteria

*From ADR-0005 Validation Criteria (no GDD AC):*

- [ ] `Hash64.Mix64` reproduces the reference `splitmix64.c` outputs for state 0 (the published first outputs), with the expected numbers copied from the reference source into the test fixture, never from the ADR.

---

## Implementation Notes

*Derived from ADR-0005 D6:*

`static ulong Mix64(ulong v)` in `StarHaul.Core`. The reference's first output for state 0 is `Mix64(0)` (the add of the golden-gamma constant happens inside the step); the reference program advances state by that constant between outputs, so later published outputs equal `Mix64(k * 0x9E3779B97F4A7C15)`. Check the fixture against the reference source before trusting any number.

---

## Out of Scope

- Story 011: `Hash64(a, b)`.
- Story 016: the IL2CPP release-player run.

---

## Files

- `StarHaul/Assets/Scripts/Core/Determinism/Hash64.cs`
- `StarHaul/Assets/Tests/EditMode/Core/Hash64Tests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Hash64.Mix64 reproduces the reference splitmix64.c outputs for state 0 (the published first outputs), with the expected numbers copied from the reference source into the test fixture, never from the ADR.
  Given: a constant fixture holding the first published outputs of the reference splitmix64.c for x = 0, with a comment citing the source file and revision
  When: for k = 1..fixture length, Mix64 is applied as the reference step does (output k equals Mix64 of the state after k golden-gamma additions, i.e. the story's stated mapping verified against the reference source)
  Then: each computed value equals the fixture value at the same index (ulong equality)
  Edge cases: Mix64 is pure (same input twice gives same output); Mix64(ulong.MaxValue) and inputs whose golden-gamma addition wraps complete without exception; fixture length >= 5

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/Hash64Tests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-087-assembly-skeleton-adr-0004-d4.md` (the assemblies)
- Unlocks: `production/epics/tick-and-determinism/story-011-hash64-two-round-mix.md`, `production/epics/tick-and-determinism/story-016-primitives-reference-vectors-il2cpp-release.md`
