# Story 065: Definition field limits and list-item counts are checked live

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC38c tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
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
**ADR Decision Summary**: A live request is checked against the `limits.*` entry for its field, including list-item parts such as `inputs[].count`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: limits are fixed data; a request never changes them

---

## Acceptance Criteria

*From GDD AC 38c:*

- [ ] **GIVEN** the same, **WHEN** 101 is requested for `toughness`, **THEN** it is refused with a check-8 record naming `ore.cobalt` and `toughness`; **AND GIVEN** `recipe.drill.better` with input 1 count 5 (`limits.recipe` `inputs[].count` 1 to 50), **WHEN** count 8 is requested for input index 1, **THEN** it applies at the next tick, and **WHEN** 0 is requested, **THEN** it is refused with a check-8 record naming the recipe, the field and index 1. *(Logic; R1, R12)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* the request carries definition id, field and list index.

---

## Out of Scope

- Story 064: structure. Story 067: requests naming `limits.*`.

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevisionBuilder.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/DefinitionLimitsLiveTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the story 063 fixture, WHEN 101 is requested for toughness, THEN it is refused with a check-8 record naming ore.cobalt and toughness; AND GIVEN recipe.drill.better input index 1 count 5 (limits.recipe inputs[].count 1 to 50), WHEN 8 is requested for index 1, THEN it applies at the next tick, and WHEN 0 is requested, THEN it is refused with a check-8 record naming the recipe, the field and index 1.
  Given: story 063 fixture plus recipe.drill.better with at least two inputs, inputs[1].count 5, local limits.recipe inputs[].count 1 to 50 apply live
  When: (1) toughness 101 requested; (2) inputs[1].count 8 requested; (3) inputs[1].count 0 requested; tick runs after each
  Then: (1) check-8 record naming ore.cobalt and toughness, revision unchanged; (2) inputs[1].count == 8 from the next tick, inputs[0] unchanged; (3) check-8 record naming recipe.drill.better, inputs[].count and index 1, revision unchanged
  Edge cases: count 1 and 50 accepted, 51 refused; index out of range is refused (structure, not limits)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/DefinitionLimitsLiveTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-063-live-definition-field-change.md`
- Unlocks: None
