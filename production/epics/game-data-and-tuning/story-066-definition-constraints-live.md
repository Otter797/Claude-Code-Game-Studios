# Story 066: A live definition change breaking an in-definition constraint is refused

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC38d tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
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
**ADR Decision Summary**: Each request is checked against set or in-definition constraints in the candidate revision.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: refused requests log one structured event

---

## Acceptance Criteria

*From GDD AC 38d:*

- [ ] **GIVEN** `creature.burrower` with `see_m` 20, `leash_m` 25 and the schema constraint `see_m ≤ leash_m`, **WHEN** `see_m → 30` is requested, **THEN** it is refused with a check-9b record naming the definition and both fields, and the revision is unchanged. *(Logic; R12 step 2)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* reuses story 018's definition-constraint evaluator on the live path. Test-local creature schema.

---

## Out of Scope

- Story 018: the load-time check.

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevisionBuilder.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/DefinitionConstraintLiveTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN creature.burrower with see_m 20, leash_m 25 and schema constraint see_m <= leash_m, WHEN see_m -> 30 is requested, THEN it is refused with a check-9b record naming the definition and both fields, and the revision is unchanged.
  Given: Ready catalog from the test factory with a test-local creature schema carrying the constraint see_m <= leash_m; creature.burrower see_m 20, leash_m 25; tick stub; capturing log sink
  When: request {creature.burrower, see_m, 30} queued and the tick runs
  Then: refused with a check-9b record naming creature.burrower, see_m and leash_m; revision number and fingerprint unchanged; see_m in use still 20
  Edge cases: see_m -> 25 (equal) accepted; leash_m -> 19 refused with the same record shape; one log event per refusal

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/DefinitionConstraintLiveTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-018-definition-constraints-and-9a-9b.md`, `production/epics/game-data-and-tuning/story-063-live-definition-field-change.md`
- Unlocks: None
