# Story 075: Reset a definition, then a whole kind, with no refusal

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC69 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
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
**ADR Decision Summary**: Reset applies to sets, definitions and kinds, per key following `apply`, never refused.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: reset requests are never refused

---

## Acceptance Criteria

*From GDD AC 69:*

- [ ] **GIVEN** `creature.burrower` with `speed` changed live from 4.4 to 5 and `creature.spitter` with `range_m` changed from 30 to 25, **WHEN** the panel resets `creature.burrower`, **THEN** at the next tick burrower speed is 4.4 and spitter range is still 25; **AND WHEN** the panel then resets the kind `creature`, **THEN** spitter range is 30 and the fingerprint equals revision 1's; no reset request is refused. *(Logic; R12 step 7)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* test-local creature schema.

---

## Out of Scope

- Story 073: the set-level fingerprint case.

---

## Files

- `StarHaul/Assets/Scripts/DevTools/PanelModel.cs`
- `StarHaul/Assets/Tests/EditMode/DevTools/ResetDefinitionKindTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN creature.burrower speed changed 4.4 -> 5 and creature.spitter range_m changed 30 -> 25, WHEN the panel resets creature.burrower, THEN next tick burrower speed is 4.4 and spitter range is still 25; AND WHEN the kind creature is reset, THEN spitter range is 30 and the fingerprint equals revision 1's; no reset is refused.
  Given: Ready catalog, test-local creature schema, both fields apply live, both changes applied; tick stub; capturing log sink
  When: panel resets definition creature.burrower, tick; then panel resets kind creature, tick
  Then: after first reset burrower.speed == 4.4 (scaled-integer compare), spitter.range_m == 25; after kind reset spitter.range_m == 30, Fingerprint == Revision1Fingerprint; zero refusal events
  Edge cases: resetting the kind when only one definition differs leaves others unchanged

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DevTools/ResetDefinitionKindTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-074-reset-by-apply-mode.md`, `production/epics/game-data-and-tuning/story-063-live-definition-field-change.md`
- Unlocks: None
