# Story 070: Two `next_run` requests are held, not refused, and apply together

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
**ADR Decision Summary**: `next_run` changes are checked against the catalog with held changes in place, held, re-checked in order and applied as one revision at the next run launch.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: live tuning goes only through the request queue

---

## Acceptance Criteria

*From GDD AC 62:*

- [ ] **GIVEN** walk 5, sprint 6, `walk_speed ≤ sprint_speed`, both keys `apply: next_run`, **WHEN** "sprint → 8" and then "walk → 7" are requested, **THEN** both are held (neither refused); **AND WHEN** the run launches, **THEN** one new revision holds walk 7 and sprint 8. *(Logic; R12 step 4)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* the held batch is judged against the other held values, not only the current revision.

---

## Out of Scope

- Story 062: the case where a live change invalidates a held one.

---

## Files

- `StarHaul/Assets/Tests/EditMode/Core/HeldBatchTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN walk 5, sprint 6, walk_speed <= sprint_speed, both apply next_run, WHEN "sprint -> 8" then "walk -> 7" are requested, THEN both are held; AND WHEN the run launches, THEN one new revision holds walk 7 and sprint 8.
  Given: test-local set with walk_speed 5, sprint_speed 6, constraint walk_speed <= sprint_speed, both next_run; fake run-launch event; capturing log sink
  When: "sprint -> 8" requested, then "walk -> 7" requested; then run launches
  Then: no refusal recorded at request time; both marked held/pending; at launch exactly one new revision (revision + 1) holding walk 7, sprint 8
  Edge cases: reverse order ("walk -> 7" first) refused at request time since 7 > 6 with no held sprint; ticks between request and launch do not apply either value

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/HeldBatchTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-062-apply-modes.md`
- Unlocks: story 071
