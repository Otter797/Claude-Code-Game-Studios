# Story 064: Definition structure is fixed — id, references, enums, list length, undeclared fields refused

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC38b tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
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
**ADR Decision Summary**: Live requests may change only a definition's numeric field values; structure (ids, references, enums, list lengths, item ids) is fixed.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: each refusal is one structured log event

---

## Acceptance Criteria

*From GDD AC 38b (parameterised):*

- [ ] **GIVEN** the same, **WHEN** requests name `ore.cobalt` with, one per case, its id, a reference field, an enum field, the length of a list field, an item's id inside a list, and an undeclared field `foo`, **THEN** each is refused with a structure-is-fixed result, logged once, and the revision is unchanged. *(Logic; R12; parameterised)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* "the same" is AC38's fixture (story 063).

---

## Out of Scope

- Story 065: limit checks. Story 063: the accepted path.

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevisionBuilder.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/DefinitionStructureFixedTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the story 063 fixture, WHEN requests name ore.cobalt with, one per case, its id, a reference field, an enum field, a list field's length, an item id inside a list, and an undeclared field foo, THEN each is refused with a structure-is-fixed result, logged once, and the revision is unchanged.
  Given: story 063 fixture (ore.cobalt with an id, a reference field, an enum field and a list field with item ids); capturing log sink; [TestCase] per structural target (6 cases)
  When: the request is queued and the tick runs
  Then: result is structure-is-fixed; exactly one log event for the request; revision number and fingerprint unchanged
  Edge cases: all 6 cases enumerated; a numeric field request in the same tick after a structural refusal still applies (refusal does not poison the batch)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/DefinitionStructureFixedTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-063-live-definition-field-change.md`
- Unlocks: None
