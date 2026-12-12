# Story 044: `StartSolo` and `LoadAndWait` see Ready; one start-up event carries the fingerprint

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC26 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-006`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake (with ADR-0014 D6 for `LoadAndWait`)
**ADR Decision Summary**: Both `ISessionHost.StartSolo()` and `ISaveQueue.LoadAndWait()` are awaited behind `CatalogGuard`; the loader logs one structured start-up event with the fingerprint at Ready.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# with fakes; the fakes record the catalog's state at call time.

**Control Manifest Rules (this layer)**:
- Required: `ISessionHost.StartSolo()` and `ISaveQueue.LoadAndWait()` are awaited behind `CatalogGuard` (yes only in Ready)

---

## Acceptance Criteria

*From GDD AC 26:*

- [ ] **GIVEN** a valid catalog and fakes that record the catalog's state at the moment they are called, **WHEN** start-up runs, **THEN** both `StartSolo()` and `LoadAndWait()` see Ready, and one structured start-up event carrying the fingerprint is emitted at Ready. *(Logic; States ordering, R13)*

---

## Implementation Notes

*Derived from ADR-0004 D2/D7:* uses the real fingerprint from story 034 (not the stub). Close this story only when Session & Authority's interfaces exist.

---

## Out of Scope

- Story 045: the guard in each state.

---

## Files

- `StarHaul/Assets/Scripts/Data/CatalogStartup.cs`
- `StarHaul/Assets/Tests/EditMode/Data/CatalogReadyOrderingTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a valid catalog and fakes that record the catalog's state at the moment they are called, WHEN start-up runs, THEN both StartSolo() and LoadAndWait() see Ready, and one structured start-up event carrying the fingerprint is emitted at Ready.
  Given: a valid in-memory catalog built by the test factory (no asset loading); a fake ISessionHost whose StartSolo() records CatalogGuard/catalog state on entry; a fake ISaveQueue whose LoadAndWait() does the same; a fake log sink that records each structured event plus the catalog state at emission
  When: CatalogStartup runs to completion (awaited)
  Then: StartSolo recorded exactly one call with state == Ready; LoadAndWait recorded exactly one call with state == Ready; the log sink holds exactly one start-up event, recorded with state == Ready, whose fingerprint field equals the catalog's computed SHA-256 fingerprint (story 034 real implementation, compared to the golden value for the fixture)
  Edge cases: no start-up event emitted before Ready (sink records none in Unloaded/Loading/Validating); event not emitted twice if start-up is awaited twice; with an invalid catalog (one broken value) neither fake is called and no start-up event is emitted

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Data/CatalogReadyOrderingTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-043-failed-state-terminal.md`, `production/epics/game-data-and-tuning/story-034-golden-fingerprint-canonical-bytes.md`, and a story in the `session-and-authority` epic providing `ISessionHost.StartSolo()`/`ISaveQueue.LoadAndWait()` (not yet written)
- Unlocks: story 046
