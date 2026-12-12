# Story 061: Batched requests in one tick — one revision, ordered checks

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC36 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Each request is checked against the revision built from the requests accepted before it; accepted ones become one new immutable revision.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; the request queue and tick are S&A's (fake here).

**Control Manifest Rules (this layer)**:
- Required: live tuning goes only through the request queue

---

## Acceptance Criteria

*From GDD AC 36:*

- [ ] **GIVEN** two valid changes queued in one tick, **WHEN** the tick starts, **THEN** the revision rises by exactly 1; **AND GIVEN** both change the same key, **THEN** the later value is in use; **AND GIVEN** walk 5 and sprint 6 with the constraint `walk_speed ≤ sprint_speed`, and "sprint → 5" then "walk → 6" queued in one tick, **THEN** "sprint → 5" applies, "walk → 6" is refused with a check-9b record naming both keys, and revision 2 holds walk 5 and sprint 5; **AND GIVEN** walk 5, sprint 6 and "sprint → 8", "walk → 7", "sprint → 6" in one tick, **THEN** the third is refused (walk 7 > sprint 6) and the new revision holds walk 7, sprint 8; **AND GIVEN** two queued requests that are both refused, **THEN** the revision number and fingerprint are unchanged; **AND** each refused request in this criterion writes exactly one structured log event naming the set, the key, the requested value and the failure record. *(Logic; R12)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* requests are checked in queue order against the running candidate revision.

---

## Out of Scope

- Story 062: `next_run` and `restart` apply modes.

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevisionBuilder.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/BatchApplyTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN changes queued in one tick, WHEN the tick starts, THEN they are checked in queue order against the running candidate revision and produce at most one new revision, with refusals logged.
  Given: catalog revision 1, a set with walk_speed 5, sprint_speed 6 and constraint walk_speed <= sprint_speed (plus an unconstrained key for the first cases); fake request queue and tick; capturing log sink
  When/Then (one test per case):
    (a) two valid changes to different keys -> revision 2 exactly (rises by 1)
    (b) two changes to the same key -> the later value is in use in revision 2
    (c) "sprint -> 5", "walk -> 6" -> sprint applies; walk refused with check-9b naming walk_speed and sprint_speed; revision 2 holds walk 5, sprint 5
    (d) "sprint -> 8", "walk -> 7", "sprint -> 6" -> third refused; revision 2 holds walk 7, sprint 8
    (e) two requests both refused -> revision number and fingerprint unchanged
    (f) every refusal above writes exactly one structured event naming set, key, requested value and failure record
  Edge cases: empty queue produces no revision; refusal events count equals refused-request count in each case

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/BatchApplyTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-060-change-applies-next-tick.md`, `production/epics/game-data-and-tuning/story-010-set-constraints-9a-9b.md`
- Unlocks: stories 062, 070
