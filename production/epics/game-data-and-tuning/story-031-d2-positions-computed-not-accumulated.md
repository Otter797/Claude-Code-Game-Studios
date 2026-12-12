# Story 031: D2 positions are computed, not accumulated

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Values are exact scaled integers over 10^d; the double is scaled integer divided by 10^d, so a thousand steps do not drift.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Forbidden: culture-dependent calls and floating-point accumulation for rules values

---

## Acceptance Criteria

*From GDD AC 20:*

- [ ] **GIVEN** min 0, max 200, step 0.1, starting at 0, **WHEN** D2 is applied with n = +1 one thousand times, **THEN** after the third call the result equals the double literal 0.3 exactly, after every call k it equals `(double)k / 10` exactly, and after the last it equals 100 exactly. *(Logic; D2: positions are computed, not accumulated)*

---

## Implementation Notes

*Derived from GDD D2:* compute each position from its index; never add the step to a running double.

---

## Out of Scope

- Story 030: the position grid cases.

---

## Files

- `StarHaul/Assets/Scripts/Core/Tuning/LiveStep.cs`
- `StarHaul/Assets/Tests/EditMode/Core/LiveStepAccumulationTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: D2 positions are computed, not accumulated — 1000 calls of n=+1 from 0 in (0,200,0.1) give (double)k/10 exactly after each call.
  Given: min 0, max 200, step 0.1, start 0
  When: D2 is applied with n=+1 1000 times, each from the previous result
  Then: after call 3 result == 0.3 exactly; after every call k result == (double)k/10 exactly; after call 1000 result == 100 exactly
  Edge cases: the same holds stepping back down with n=-1 from 100 to 0

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/LiveStepAccumulationTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-030-d2-step-positions.md`
- Unlocks: None
