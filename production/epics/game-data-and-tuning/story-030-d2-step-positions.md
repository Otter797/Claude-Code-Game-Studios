# Story 030: D2 live tuning step — positions, clamping and ties

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Live tuning is a development-only assembly (`StarHaul.DevTools`, `UNITY_EDITOR || DEVELOPMENT_BUILD`); step maths is plain C# on scaled integers in Core so the Authority and the panel share it.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: live tuning goes only through `ILiveTuningSink.Submit` (development builds, solo only)
- Forbidden: no shipped assembly references `StarHaul.DevTools`; step maths that Authority needs lives in Core

---

## Acceptance Criteria

*From GDD AC 19:*

- [ ] **GIVEN** min 10, max 300, step 5, **WHEN** D2 is applied, **THEN**: from 45 with n = −1 the result is 40; from 295 with n = +10, 300; from 300 with n = +1, 300; from 10 with n = −1, 10; from 47 with n = 0, 45; **AND GIVEN** min 0, max 10, step 3, **THEN** from 9 with n = +1 the result is 10 and from 10 with n = −1 it is 9; **AND GIVEN** a float range min 0, max 10, step 1, **THEN** from 2.5 with n = 0 the result is 3 (ties go up); **AND GIVEN** min 0, max 1, step 0.1, **THEN** from 0.15 with n = 0 the result is 0.2 (a tie on the integers goes up); **AND GIVEN** min 0, max 0.3, step 0.1, **THEN** P has exactly 4 positions, the last exactly 0.3; **AND GIVEN** a float range 0 to 1 with no step, **THEN** P has 101 distinct positions and one click up from 0 gives exactly 0.01. *(Logic; D2)*

---

## Implementation Notes

*Derived from GDD D2 (read its Formulas section by heading):* P is the position grid between min and max by the effective step (story 006), with the last position the max.

---

## Out of Scope

- Story 031: no accumulation. Story 058: panel grid coarsening.

---

## Files

- `StarHaul/Assets/Scripts/Core/Tuning/LiveStep.cs`
- `StarHaul/Assets/Tests/EditMode/Core/LiveStepTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: D2 step positions (AC 19). (parameterised)
  Given: ranges (10,300,5), (0,10,3), float (0,10,1), (0,1,0.1), (0,0.3,0.1), float (0,1) no step
  When: D2 is applied with the stated start and n
  Then: 45,-1 -> 40; 295,+10 -> 300; 300,+1 -> 300; 10,-1 -> 10; 47,0 -> 45; (0,10,3) 9,+1 -> 10 and 10,-1 -> 9; 2.5,0 -> 3; 0.15,0 -> 0.2; (0,0.3,0.1) has exactly 4 positions, last == 0.3 exactly; (0,1) no step has 101 distinct positions and 0,+1 -> exactly 0.01
  Edge cases: equality asserts are exact (Assert.AreEqual with no delta) on doubles

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/LiveStepTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-006-effective-step-and-pinned-values.md`
- Unlocks: stories 031, 032, 057, 058
