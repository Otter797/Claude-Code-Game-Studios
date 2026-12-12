# Story 007: Pcg32.NextBelow(n) is floor(Next() x n / 2^32) with no floating-point draw

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (primitive; the draw form is Storms F1 and F2's, `design/gdd/storms.md`)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (no registry entry covers the determinism primitives; consumer TR-storms-002/003 belongs to the storms epic)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D6)
**ADR Decision Summary**: `NextBelow(n)` is `(uint)(((ulong)Next() * n) >> 32)` for `n >= 1`, exactly Storms F1's `floor(r * (span + 1) / 2^32)` and F2's `floor(r * W / 2^32)`; the small bias is the GDD's accepted form; no floating-point draw exists.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# integer arithmetic; no engine call. Knowledge risk is the ADR's.

**Control Manifest Rules (this layer)**:
- Required: draws are `Next()`/`NextBelow(n)`; no floating-point draw — ADR-0005 D6
- Required: geometry from draws uses integer or correctly rounded operations only (`+ - * /`, `Math.Sqrt`), never `Math.Sin`/`Cos`/`Atan2` — ADR-0005 D6
- Forbidden: `System.Random`, `UnityEngine.Random` — ADR-0005 D7

---

## Acceptance Criteria

*From ADR-0005 D6 (no GDD AC):*

- [ ] For `n >= 1`, `NextBelow(n)` equals `(uint)(((ulong)r * n) >> 32)` for the generator's next `r`, always lies in `[0, n)`, and `NextBelow(1)` is always 0; the type exposes no floating-point draw.

---

## Implementation Notes

*Derived from ADR-0005 D6:*

Add `NextBelow` to `Pcg32` (story 006). Test against a second `Pcg32` run in lock-step, so the expected value comes from `Next()` and the formula, not from a stored number. Include `n = uint.MaxValue` and `n = 2` as boundary cases (boundary values may be inline: the exact number is the point). `n = 0` is outside the contract (`n >= 1`); how a caller misuse is reported is not set by the ADR (see Open Questions).

**Open question**: the ADR does not say what `NextBelow(0)` does (throw, assert or return 0). Decide when implementing and record it; never leave it undefined.

---

## Out of Scope

- Story 006: seeding and `Next()`.
- Storms' use of the draws (F1, F2) is the storms epic.

---

## Files

- `StarHaul/Assets/Scripts/Core/Determinism/Pcg32.cs`
- `StarHaul/Assets/Tests/EditMode/Core/Pcg32Tests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: For n >= 1, NextBelow(n) equals (uint)(((ulong)r * n) >> 32) for the generator's next r, always lies in [0, n), and NextBelow(1) is always 0; the type exposes no floating-point draw.
  Given: two Pcg32 instances A and B seeded with the same fixture seed (from the story-006 fixture), run in lock-step
  When: for each n in {1, 2, 3, 7, 1000, 2^31, uint.MaxValue}, A.NextBelow(n) is called and B.Next() gives r, repeated 1,000 times per n
  Then: A.NextBelow(n) == (uint)(((ulong)r * n) >> 32) on every draw; every result is < n; for n = 1 every result is 0
  Edge cases: n = 2 and n = uint.MaxValue as inline boundary values; r = 0 and r = uint.MaxValue reached via a constructed/restored state give 0 and n-1 respectively; reflection over Pcg32's public members finds no method, property or field whose return/field type is float, double or decimal; NextBelow(0) behaviour is NOT in this criterion — test it only once the open question is recorded

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/Pcg32Tests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-006-pcg32-reference-outputs.md`
- Unlocks: None
