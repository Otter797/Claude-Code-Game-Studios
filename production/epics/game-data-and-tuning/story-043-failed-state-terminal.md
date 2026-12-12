# Story 043: Failed catalog is terminal; no session or save starts

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-006`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: On Failed, the data error screen covers everything and the only exit is quit; the guard answers yes only in Ready.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# with fake `ISessionHost` and `ISaveQueue` that count calls (the interfaces' real implementations belong to the session-and-authority and persistence epics).

**Control Manifest Rules (this layer)**:
- Required: `ISessionHost.StartSolo()` and `ISaveQueue.LoadAndWait()` are awaited behind `CatalogGuard`

---

## Acceptance Criteria

*From GDD AC 25:*

- [ ] **GIVEN** a catalog with one broken value and fake `ISessionHost` and `ISaveQueue` that count calls, **WHEN** start-up runs, **THEN** the catalog is Failed and both call counts are 0; **AND WHEN**, from Failed, a load, a validation, a live change and a reset are each requested, **THEN** each is refused and the state is still Failed after each. *(Logic; States)*

---

## Implementation Notes

*Derived from ADR-0004 D2:* start-up code lives in `StarHaul.Data`; the fakes are test doubles declared against the interfaces Authority/Persistence will own (define minimal interfaces if those epics have not landed, flagged for hand-over).

---

## Out of Scope

- Story 044: Ready ordering. Story 048: the error screen's look.

---

## Files

- `StarHaul/Assets/Scripts/Data/CatalogLoader.cs`, `CatalogStartup.cs`
- `StarHaul/Assets/Tests/EditMode/Data/CatalogFailedStateTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A broken catalog goes Failed with zero ISessionHost and ISaveQueue calls; from Failed a load, validation, live change and reset are each refused and the state stays Failed.
  Given: a catalog fixture with one broken value; fake ISessionHost and ISaveQueue counting calls
  When: start-up runs; then each of load, validate, live change, reset is requested
  Then: state Failed; both call counts == 0; each request is refused (returns a refusal, no exception) and state == Failed after each
  Edge cases: the call counts remain 0 after the four refused requests

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Data/CatalogFailedStateTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-022-unreadable-asset-fails-catalog.md`
- Unlocks: stories 044, 045, 048
