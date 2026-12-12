# Story 033: D3 — seconds in data become milliseconds as a double

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-015`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake (with ADR-0005 D7 for clocks)
**ADR Decision Summary**: Clocks are `long` ms; conversions happen once per run from the catalog's scaled decimals, half away from zero (ADR-0005 D7); D3 is the data-side seconds-to-milliseconds step.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: seconds in data convert to ms as a double (D3); no `float`, `System.Random` or `DateTime` in rules

---

## Acceptance Criteria

*From GDD AC 22:*

- [ ] **GIVEN** durations of 3,612.5 s, 0 s, 4,200 s and 3,612.7 s, **WHEN** converted by D3, **THEN** the results are exactly 3,612,500 ms, 0 ms and 4,200,000 ms, and 3,612,700 ms within 10⁻⁶ ms. *(Logic; D3)*

---

## Implementation Notes

*Derived from GDD D3:* conversion from the scaled integer, not through culture-dependent parsing.

---

## Out of Scope

- Story 083 (AC44): the Storms interval draw using this conversion.

---

## Files

- `StarHaul/Assets/Scripts/Core/Numbers/TimeConversion.cs`
- `StarHaul/Assets/Tests/EditMode/Core/TimeConversionTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: D3 seconds to ms — 3612.5 s, 0 s, 4200 s give exactly 3,612,500, 0, 4,200,000 ms; 3612.7 s gives 3,612,700 ms within 1e-6 ms.
  Given: duration values as scaled decimals from their tokens
  When: converted by D3
  Then: exact equality for the first three; |result - 3612700| <= 1e-6 for the fourth
  Edge cases: 0.001 s -> 1 ms; storm max 4200 s does not overflow the ms type

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/TimeConversionTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-003-strict-json-reader-token-decimals.md`
- Unlocks: story 083
