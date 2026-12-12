# Story 079: An unkept live change is gone after a restart

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Live changes live in memory only; only "keep" writes a data file.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: A documented check in a development build.

**Control Manifest Rules (this layer)**:
- Required: live changes never persist except through "keep"

---

## Acceptance Criteria

*From GDD AC 40b:*

- [ ] **GIVEN** a development build where a value was changed live and not kept, **WHEN** the game is restarted, **THEN** the value is back to its data asset value. *(Integration, documented check; R12)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* record the check in `production/qa/evidence/`.

---

## Out of Scope

- Story 055: the editor's Play Mode exit.

---

## Files

- `production/qa/evidence/unkept-change-restart.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a development build where a value was changed live and not kept, WHEN the game is restarted, THEN the value is back to its data asset value. (Documented check, needs a development build: DEFERRED to build time.)
  Given: development player build; a live tuning value with known asset value A (e.g. a test-visible key)
  When: open the panel, change the value to B (applied, revision 2), do not keep, quit, start the game again, open the panel
  Then: the value reads A, catalog revision is 1, fingerprint not marked modified; logged start-up fingerprint equals the first start's; dated note with build commit, key, A and B retained in production/qa/evidence/
  Edge cases: data file on disk unchanged (keep is editor-only, so the player cannot write it)

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: documented check in `production/qa/evidence/unkept-change-restart.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-060-change-applies-next-tick.md`, `production/epics/game-data-and-tuning/story-080-panel-ui-screenshot.md`
- Unlocks: None
