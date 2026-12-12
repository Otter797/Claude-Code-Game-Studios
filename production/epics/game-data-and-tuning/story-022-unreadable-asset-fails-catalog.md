# Story 022: Catalog loader — one unreadable asset fails the catalog without an exception

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: L
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-006`, `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `CatalogLoader` (plain C#) runs Loading, Validating, then Ready(1) or Failed synchronously on the main thread: it reads each `TextAsset.bytes`, decodes strict UTF-8 (a leading BOM is dropped; an invalid byte is check 1), parses, validates, builds the immutable `CatalogRevision` 1, computes the fingerprint and logs one structured start-up event.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `TextAsset.bytes` and bootstrap APIs are unverified by the engine reference; the loader takes an `IDataFileSource` so the test uses a fixture loader and reads no file. This is the first catalog story: take a first catalog-load measurement here (target median at most 0.5 s on the reference machine; the formal test is story 086).

**Control Manifest Rules (this layer)**:
- Required: rules data read only by `StrictJsonReader`; strict UTF-8, no culture-dependent calls
- Guardrail: catalog load median at most 0.5 s, no start over 1 s (5 cold starts) — ADR-0004, ADR-0007
- Required: every validator rule has an EditMode test using factory-built `DataFile`s

---

## Acceptance Criteria

*From GDD AC 7:*

- [ ] **GIVEN** a fixture loader that reports one asset as unreadable, **WHEN** the catalog loads, **THEN** there is one check-1 record naming the asset, the other assets are still validated and their mistakes reported, the catalog is Failed, and no exception escapes. *(Logic; R9, States)*

---

## Implementation Notes

*Derived from ADR-0004 D2/D3/D5:* build `CatalogLoader`, `CatalogRevision` (immutable, `Fingerprint` and `Revision1Fingerprint`), the state enum (Unloaded, Loading, Validating, Ready, Failed) and the start-up event shape. The fingerprint is computed by story 034; until then stub it behind the same method. The compact numeric route-graph encoding fallback (ADR-0004 Risks) applies if load time exceeds budget.

---

## Out of Scope

- Story 043 (AC25): Failed is terminal. Story 044 (AC26): Ready ordering. Story 046: the bootstrap scene driving the loader.

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevision.cs`, `CatalogState.cs`
- `StarHaul/Assets/Scripts/Data/CatalogLoader.cs`
- `StarHaul/Assets/Tests/EditMode/Data/CatalogLoaderTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A loader reporting one asset unreadable gives one check-1 record naming it, other assets are still validated, the catalog is Failed, no exception escapes.
  Given: a fake loader with three assets: one unreadable, one with a known mistake, one valid
  When: the catalog loads
  Then: exactly one check-1 record naming the unreadable asset; the mistake in the second asset is reported; catalog state is Failed; Assert.DoesNotThrow around the load
  Edge cases: all assets unreadable; the unreadable asset is first vs last in load order (same result)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Data/CatalogLoaderTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-016-no-cascade-record-count.md`, `production/epics/game-data-and-tuning/story-021-unreadable-set-asset-check-1.md`
- Unlocks: stories 028, 038, 039, 041, 043, 044
