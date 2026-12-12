# Story 067: Live requests naming a `limits.*` record are refused

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`, `TR-data-001`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Requests naming a `limits.*`, `layout.*` or `set.*` record are refused (`limits_are_fixed`, `layout_is_fixed`, `set_is_fixed`) and the revision is unchanged.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: each refusal is one structured log event

---

## Acceptance Criteria

*From GDD AC 61:*

- [ ] **GIVEN** a Ready catalog, **WHEN** a live request names `limits.ore`/`toughness`, **THEN** it is refused with a limits-are-fixed result, the revision is unchanged, and one structured log event records the refusal. *(Logic; R1, R12 step 4)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* implements the `limits_are_fixed` result and the shared refusal for `set.*` (`set_is_fixed`); the layout case is story 068.

---

## Out of Scope

- Story 068: layout. Story 069: `next_run` field of a limits record (AC68).

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevisionBuilder.cs`
- `StarHaul/Assets/Tests/EditMode/Core/LimitsAreFixedTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a Ready catalog, WHEN a live request names limits.ore / toughness, THEN it is refused with a limits-are-fixed result, the revision is unchanged, and one structured log event records the refusal.
  Given: Ready catalog from the test factory containing limits.ore with a toughness entry and a set.* record; capturing log sink; tick stub
  When: request naming record limits.ore, key toughness, any in-range value, queued and the tick runs
  Then: result == limits_are_fixed; revision number and fingerprint unchanged; exactly one structured refusal event naming limits.ore and toughness
  Edge cases: request naming a set.* record returns set_is_fixed with the same unchanged-revision and one-event assertions; ore.cobalt toughness (the definition field) is not affected by the refusal

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/LimitsAreFixedTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-059-live-request-refusals.md`, `production/epics/game-data-and-tuning/story-017-field-limits-records.md`
- Unlocks: story 068
