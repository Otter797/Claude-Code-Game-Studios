# Story 081: Readers outside the Simulation pick up a new revision on their next update

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `player-controller` provides what AC47 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-011`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Readers outside the Simulation (Input, Player Controller) read the published revision at the start of their next update; none reads the catalog.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# with fake readers; no engine API.

**Control Manifest Rules (this layer)**:
- Required: scene objects register with `CatalogRegistry` and get the revision at Ready
- Forbidden: reading tuning in `Awake`, `OnEnable` or `Start`

---

## Acceptance Criteria

*From GDD AC 47:*

- [ ] **GIVEN** the Authority layer's apply step with fake Player Controller and Input readers outside the tick, and Pack's `full_pack_slow` passed to Player Controller, **WHEN** a change to `walk_speed`, Input's `stick_deadzone` and `full_pack_slow` makes revision n+1, **THEN** each reader holds revision n+1's value on its own first update after the publish, Player Controller then holds the same `full_pack_slow` that Pack holds in revision n+1, and none of them reads the catalog. *(Logic; R10, R12 step 3; provisional on Player Controller's approval)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* builds the publish/subscribe of a new revision via `CatalogRegistry` (story 042).

---

## Out of Scope

- The real Player Controller and Input systems (their epics).

---

## Files

- `StarHaul/Assets/Scripts/Data/CatalogRegistry.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/ReaderPickupTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the apply step with fake Player Controller and Input readers outside the tick and Pack's full_pack_slow passed to Player Controller, WHEN a change to walk_speed, stick_deadzone and full_pack_slow makes revision n+1, THEN each reader holds n+1's value on its own first update after the publish, Player Controller holds the same full_pack_slow Pack holds in n+1, and none reads the catalog.
  Given: catalog at revision n via CatalogRegistry; fake Player Controller and fake Input readers subscribed to published revisions, each with an Update() the test calls; a fake Pack system in the Simulation; the catalog object wrapped so any direct read is recorded
  When: three requests (walk_speed, stick_deadzone, full_pack_slow) applied in one tick producing revision n+1; then each reader's Update() is called once
  Then: before its Update each reader still holds revision n values; after its first Update each holds n+1 values; Player Controller's full_pack_slow == Pack's full_pack_slow in n+1; recorded direct catalog reads == 0
  Edge cases: revision published mid-reader-update applies only from the next update; a reader that never updates keeps n values (no push mid-frame)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/ReaderPickupTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-042-catalog-registry-hub.md`, `production/epics/game-data-and-tuning/story-060-change-applies-next-tick.md`
- Unlocks: None
