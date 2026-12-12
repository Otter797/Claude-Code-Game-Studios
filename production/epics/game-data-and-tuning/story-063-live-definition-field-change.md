# Story 063: A live definition field change (`ore.cobalt` toughness) applies next tick

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC38 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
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
**ADR Decision Summary**: A request may name a definition id, field and list index; the field is checked against its `limits.*` entry and applied in the next revision if `apply: live`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# with a fake Mining system.

**Control Manifest Rules (this layer)**:
- Required: live tuning goes only through the request queue

---

## Acceptance Criteria

*From GDD AC 38:*

- [ ] **GIVEN** a Ready catalog with `ore.cobalt` `toughness` 40 (`limits.ore` 1 to 100, `apply: live`) and a fake Mining system, **WHEN** a request for 60 is queued during tick 100, **THEN** Mining's definitions show 40 during tick 100 and 60 from tick 101, the revision rises by exactly 1, the fingerprint changes, and one structured event records `ore.cobalt`, `toughness`, 40, 60 and the revision. *(Logic; R12 "What can change live", step 5)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* extends story 060's apply step to definition fields; the test fixture's limits record is local.

---

## Out of Scope

- Stories 064, 065, 066: refused cases.

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevisionBuilder.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/LiveDefinitionFieldTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN ore.cobalt toughness 40 (limits.ore 1 to 100, apply live) and a fake Mining system, WHEN a request for 60 is queued during tick 100, THEN Mining sees 40 during tick 100 and 60 from tick 101, revision rises by exactly 1, fingerprint changes, and one structured event records ore.cobalt, toughness, 40, 60 and the revision.
  Given: Ready catalog from the test factory with ore.cobalt toughness 40 and a local limits.ore record (1 to 100, live); fake Mining system recording definitions seen per tick; tick stub; capturing log sink
  When: request {definition ore.cobalt, field toughness, value 60} queued during tick 100; tick 101 starts
  Then: tick 100 toughness == 40; tick 101 toughness == 60; revision == previous + 1; fingerprint differs; exactly one event with ore.cobalt, toughness, 40, 60, new revision
  Edge cases: boundaries 1 and 100 accepted; other definitions' fields unchanged in the new revision

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/LiveDefinitionFieldTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-060-change-applies-next-tick.md`, `production/epics/game-data-and-tuning/story-017-field-limits-records.md`
- Unlocks: stories 064, 065, 066, 075
