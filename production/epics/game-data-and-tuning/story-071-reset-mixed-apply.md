# Story 071: Reset of a set with mixed `live` and `next_run` keys is never refused

> **Epic**: Game Data & Tuning
> **Status**: Ready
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
**ADR Decision Summary**: "Reset" builds requests back to revision 1's values per key, following each key's `apply`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: reset requests are never refused

---

## Acceptance Criteria

*From GDD AC 63:*

- [ ] **GIVEN** sprint `live` and walk `next_run`, with walk 7 and sprint 8 applied (constraint `walk_speed ≤ sprint_speed`, loaded values walk 5, sprint 6), **WHEN** the set is reset, **THEN** no request is refused, at the next tick sprint is still 8, and at the next run launch walk 5 and sprint 6 apply together in one revision. *(Logic; R12 step 7)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* the reset's live part is held back by the pending `next_run` part so the constraint never breaks mid-way (the GDD expected result: sprint stays 8 until the launch).

---

## Out of Scope

- Story 074: reset of live, `next_run` and `restart` keys together.

---

## Files

- `StarHaul/Assets/Tests/EditMode/Core/ResetMixedApplyTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN sprint live and walk next_run, with walk 7 and sprint 8 applied (walk_speed <= sprint_speed, loaded walk 5, sprint 6), WHEN the set is reset, THEN no request is refused, at the next tick sprint is still 8, and at the next run launch walk 5 and sprint 6 apply together in one revision.
  Given: test-local set at revision 1 walk 5, sprint 6; walk 7 and sprint 8 applied via earlier revisions; fake run-launch event; tick stub; capturing log sink
  When: the panel model resets the set; a tick runs; then run launches
  Then: zero refusal events; after the tick sprint == 8, walk == 7; at launch exactly one new revision holds walk 5, sprint 6
  Edge cases: constraint walk <= sprint holds in every revision produced

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/ResetMixedApplyTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-070-next-run-held-batch.md`
- Unlocks: stories 072, 073, 074
