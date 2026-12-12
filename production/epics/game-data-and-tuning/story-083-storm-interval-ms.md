# Story 083: Storm interval draws convert seconds to ms within bounds, unrounded

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `the Storms epic (Feature, not yet written)` provides what AC44 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-015`, `TR-data-010`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Systems get tuning by constructor injection from a test factory; the seconds-to-ms conversion is D3.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; a seeded generator is injected (no `System.Random`; the project's own deterministic generator).

**Control Manifest Rules (this layer)**:
- Forbidden: `System.Random`, `UnityEngine.Random` in rules

---

## Acceptance Criteria

*From GDD AC 44:*

- [ ] **GIVEN** Storms built from a test factory with an interval of 3,000 to 4,200 s and a seeded generator, **WHEN** the generator returns 0.0 and then 1.0, **THEN** the intervals are exactly 3,000,000 and 4,200,000 ms; **AND WHEN** it schedules 1,000 storms from a fixed seed, **THEN** every interval lies within those bounds; **AND GIVEN** an interval of 3,000.1 to 4,200 s and the generator returning 0.5, **THEN** the interval is 3,600,050 ms within 10⁻⁶ ms, not rounded to a whole millisecond (D3). *(Logic; R10, D3; provisional on the Storms design doc's approval, and on Storms removing its rounding, Open conflicts)*

---

## Implementation Notes

*Derived from GDD D3:* the test is written in the Storms epic against Storms' system; this story owns D3's conversion and the test factory pattern.

---

## Out of Scope

- Story 033: the D3 conversion itself.

---

## Files

- `StarHaul/Assets/Tests/EditMode/Simulation/StormIntervalTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN Storms built from a test factory with interval 3,000 to 4,200 s and a seeded generator, WHEN the generator returns 0.0 then 1.0, THEN intervals are exactly 3,000,000 and 4,200,000 ms; 1,000 storms from a fixed seed all lie within bounds; with 3,000.1 to 4,200 s and generator 0.5 the interval is 3,600,050 ms within 1e-6 ms.
  Given: Storms system constructed by the test factory with injected tuning; (a,c) a fake generator returning a scripted sequence; (b) the project's deterministic generator with a fixed seed constant
  When: (a) two intervals drawn with 0.0 then 1.0; (b) 1,000 storms scheduled; (c) one interval drawn with 0.5 on range 3,000.1 to 4,200 s
  Then: (a) == 3,000,000 ms and == 4,200,000 ms exactly; (b) every interval >= 3,000,000 and <= 4,200,000 ms; (c) |interval - 3,600,050| <= 1e-6 ms and the value is a double (not rounded to an integer ms)
  Edge cases: same seed run twice gives identical sequences; min == max range gives that exact value

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Simulation/StormIntervalTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-033-seconds-to-ms.md`, and the Storms system's stories (epic not in this folder; Storms design doc not approved)
- Unlocks: story 084
