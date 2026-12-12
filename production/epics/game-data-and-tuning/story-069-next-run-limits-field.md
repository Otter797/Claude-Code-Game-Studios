# Story 069: A `next_run` definition field changed live applies at the next run launch

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC68 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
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
**ADR Decision Summary**: A definition field's `apply` comes from its limits entry; `next_run` changes are held and applied as one revision at the next run launch.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: live tuning goes only through the request queue

---

## Acceptance Criteria

*From GDD AC 68:*

- [ ] **GIVEN** `toughness` marked `apply: next_run` in `limits.ore`, **WHEN** it is changed live, **THEN** it is not applied at the next tick and is applied as one new revision at the next run launch. *(Logic; R12 step 4)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* uses story 062's held-change machinery on a limits-governed definition field.

---

## Out of Scope

- Story 062: set values with `next_run`.

---

## Files

- `StarHaul/Assets/Tests/EditMode/Authority/NextRunDefinitionFieldTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN toughness marked apply: next_run in limits.ore, WHEN it is changed live, THEN it is not applied at the next tick and is applied as one new revision at the next run launch.
  Given: Ready catalog with ore.cobalt toughness 40 and limits.ore toughness 1 to 100 apply next_run; fake Mining system; tick stub; fake run-launch event
  When: request toughness 60 queued; next tick runs; then run-launch fires
  Then: after the tick, toughness in use == 40 and revision unchanged; after run launch, toughness == 60 and revision rose by exactly 1
  Edge cases: return-home also counts as a trigger only per story 062 (not asserted here); a join before launch discards the held change

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/NextRunDefinitionFieldTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-062-apply-modes.md`, `production/epics/game-data-and-tuning/story-019-limits-apply-rules.md`, `production/epics/game-data-and-tuning/story-063-live-definition-field-change.md`
- Unlocks: None
