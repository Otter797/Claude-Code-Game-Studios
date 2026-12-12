# Story 076: A live change while paused shows "queued (paused)" and applies on unpause

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC53 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake (with ADR-0001)
**ADR Decision Summary**: Changes are applied by Authority at the first tick; the panel model reports pending state.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# with a paused tick stub.

**Control Manifest Rules (this layer)**:
- Required: live tuning goes only through the request queue

---

## Acceptance Criteria

*From GDD AC 53:*

- [ ] **GIVEN** the game paused, **WHEN** a live change is queued, **THEN** the panel model reports it as "queued (paused)" and it applies on the first tick after unpausing. *(Logic; R12 step 3)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* depends on S&A's pause semantics.

---

## Out of Scope

- Story 060: the unpaused case.

---

## Files

- `StarHaul/Assets/Scripts/DevTools/PanelModel.cs`
- `StarHaul/Assets/Tests/EditMode/DevTools/PausedChangeTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the game paused, WHEN a live change is queued, THEN the panel model reports it as "queued (paused)" and it applies on the first tick after unpausing.
  Given: tick stub in paused state (no ticks advance); panel model; a live key at value A
  When: a change to B is queued; the stub stays paused; then it unpauses and runs one tick
  Then: while paused, panel model status for the key == "queued (paused)" and value in use == A; after the first tick post-unpause value == B and status cleared
  Edge cases: two changes queued while paused apply as one revision; status is not "queued (paused)" when unpaused but waiting for the next tick

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DevTools/PausedChangeTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-060-change-applies-next-tick.md`
- Unlocks: story 080
