# Story 047: Data error screen and catalog work with Addressables failing

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: The catalog and the data error screen load by direct reference from the bootstrap scene, never through Addressables, `Resources`, a loose file or a download; the error screen is built in code with fixed English text.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Addressables is not yet in the project (CI trivially passes there); the documented check forces Addressables initialisation to fail by whatever means the package supplies once installed, or records that it is not installed. Unverified APIs.

**Control Manifest Rules (this layer)**:
- Forbidden: loading the catalog through Addressables, `Resources`, a loose file, `StreamingAssets` or a download

---

## Acceptance Criteria

*From GDD AC 28:*

- [ ] **GIVEN** a development player whose Addressables initialisation is made to fail, **WHEN** it starts with one broken value, **THEN** the data error screen still appears; **AND WHEN** it starts with valid data, **THEN** the catalog reaches Ready. *(Integration, documented check; R11)*

---

## Implementation Notes

*Derived from ADR-0004 D2:* record the check as a dated note in `production/qa/evidence/`.

---

## Out of Scope

- Story 048: the screen's look. Story 049: the CI manifest check.

---

## Files

- `production/qa/evidence/data-error-screen-no-addressables.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a development player whose Addressables initialisation is made to fail, WHEN it starts with one broken value, THEN the data error screen still appears; AND WHEN it starts with valid data, THEN the catalog reaches Ready. (Documented check, needs a full development build: DEFERRED to build time, not blocked.)
  Given: a development player build; Addressables initialisation forced to fail by the package's supported means (or, while Addressables is not installed, the note records "Addressables not installed" and the package list as of the check date)
  When: (a) the player starts with one value above its max in data; (b) the player starts with unmodified valid data
  Then: (a) the data error screen is shown with problem count 1 and the failing value's line; (b) the log shows the catalog reached Ready and the start-up event with the fingerprint; a dated note recording both runs, the build commit and how Addressables was made to fail is retained in production/qa/evidence/
  Edge cases: Addressables not installed (record it; criterion passes trivially, re-run once installed); player log contains no Addressables or Resources load for the catalog or error screen

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: documented check in `production/qa/evidence/data-error-screen-no-addressables.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-046-bootstrap-scene-playmode-lifecycle.md`
- Unlocks: None
