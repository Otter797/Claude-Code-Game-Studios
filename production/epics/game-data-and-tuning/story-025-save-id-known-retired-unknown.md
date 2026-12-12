# Story 025: Catalog answers known, retired or unknown for a save's ids

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-014`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake (with ADR-0002: Persistence)
**ADR Decision Summary**: The retired list ships so Save & Load can ask it "known / retired / unknown"; a save carries no tuning and uses retired/released id lists.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s

---

## Acceptance Criteria

*From GDD AC 10:*

- [ ] **GIVEN** a catalog with `ore.cobalt` defined and `ore.glint` retired, **WHEN** Save & Load asks about `ore.cobalt`, `ore.glint` and `ore.nothing`, **THEN** the answers are known, retired and unknown. *(Logic; R14)*

---

## Implementation Notes

*Derived from ADR-0004 D1:* a query on the immutable catalog (an `IdStatus` result); Save & Load's own use is its epic's.

---

## Out of Scope

- Save & Load's overflow rules (owners' and Save & Load's design docs).

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevision.cs` (`GetIdStatus`)
- `StarHaul/Assets/Tests/EditMode/Core/IdStatusTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Save & Load id lookup returns known, retired, unknown for ore.cobalt, ore.glint, ore.nothing.
  Given: a Ready catalog with ore.cobalt defined and ore.glint on the retired list
  When: the id-status query is called for each id
  Then: ore.cobalt -> Known; ore.glint -> Retired; ore.nothing -> Unknown
  Edge cases: a malformed id (Ore.Cobalt) returns Unknown without throwing

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/IdStatusTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-023-retired-ids-checks.md`, `production/epics/game-data-and-tuning/story-022-unreadable-asset-fails-catalog.md`
- Unlocks: None
