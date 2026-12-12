# Story 062: `apply` modes — `next_run` held and re-checked, `restart` never applied

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: L
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`, `TR-data-002`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `live` applies in the new revision; `next_run` is checked now with held changes in place, held, re-checked in order and applied as one revision at the next run launch or return home, and discarded when a join is accepted; `restart` is never applied in the session and shown pending until "keep" and a restart.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; run-launch, return-home and join events are faked.

**Control Manifest Rules (this layer)**:
- Required: live tuning goes only through the request queue; solo only

---

## Acceptance Criteria

*From GDD AC 37:*

- [ ] **GIVEN** a value marked `apply: next_run`, **WHEN** it is changed live, **THEN** it is not applied until the next run-launch event, and in a separate case not until the next return-home event (each trigger tested alone); **AND GIVEN** walk 5, sprint 8, `walk_speed ≤ sprint_speed`, `walk_speed` marked `next_run` and `sprint_speed` marked `live`, "walk → 7" queued (valid against sprint 8) and then "sprint → 6" applied live (valid against walk 5), **WHEN** the run launches, **THEN** "walk → 7" is refused with a check-9b record naming both keys and walk stays 5; **AND GIVEN** a held `next_run` change when a join is accepted, **THEN** it is discarded and the discard logged; **AND GIVEN** a value marked `apply: restart`, **THEN** it is never applied in the session: after 100 ticks, a run launch and a return home its value in use is unchanged and the panel model's pending flag is true; **AND** each refusal in this criterion writes exactly one structured log event with its failure record. *(Logic; R3, R12)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* the held-batch re-check at launch is the 9b check against the revision then current.

---

## Out of Scope

- Story 070: two `next_run` keys applied together. Story 069: `next_run` limits field. Story 074: reset by apply mode.

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevisionBuilder.cs`, `HeldChanges.cs`
- `StarHaul/Assets/Tests/EditMode/Core/ApplyModeTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN values with apply next_run and restart, WHEN changed live, THEN next_run applies only at the next run launch or return home (re-checked then, discarded on join) and restart is never applied in the session.
  Given: test-local set; fake run-launch, return-home and join-accepted events; tick stub; panel model; capturing log sink
  When/Then (one test per case):
    (a) next_run value changed, ticks advance -> unchanged; run-launch fires -> applied
    (b) same with return-home as the only trigger -> applied only at return-home
    (c) walk 5, sprint 8, walk_speed <= sprint_speed, walk next_run, sprint live; "walk -> 7" held, then "sprint -> 6" applied live; run launches -> walk 7 refused with check-9b naming both keys; walk stays 5
    (d) held next_run change, join accepted -> discarded; one discard event logged; next run launch applies nothing
    (e) restart value changed -> after 100 ticks, a run launch and a return home the value in use is unchanged and panel pending flag is true
    (f) each refusal writes exactly one structured event with its failure record
  Edge cases: two held next_run changes apply as one revision; a next_run change refused at queue time is never held

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/ApplyModeTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-060-change-applies-next-tick.md`, `production/epics/game-data-and-tuning/story-061-batched-changes-one-revision.md`
- Unlocks: stories 069, 070, 071, 074
