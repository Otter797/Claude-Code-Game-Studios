# Story 028: The committed game data reports no validation record (runs on every push)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Validation is one code path in four places; in CI an EditMode test over the real data folder runs checks 1 to 9 every push, and check 10 when `STARHAUL_RELEASE_CANDIDATE=1`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Reads committed files under `StarHaul/Assets/Data/Rules/` and `Data/Lists/`; no asset loading by `AssetDatabase` is required.

**Control Manifest Rules (this layer)**:
- Required: release-candidate reaches the validator only as the `releaseCandidate` argument (env var `STARHAUL_RELEASE_CANDIDATE=1`)

---

## Acceptance Criteria

*From GDD AC 8:*

- [ ] **GIVEN** the committed game data, **WHEN** the data validation test runs, **THEN** it reports no record. *(Integration (data); R9: this is the test that runs on every push)*

---

## Implementation Notes

*Derived from ADR-0004 D5:* the test reads the environment variable and passes `releaseCandidate: true` when set. With little or no committed data yet it passes trivially; it exists so every later data commit is checked. It also hosts the combined check (a) to (c) CI-only entry point (stories 026, 027, 049 add their parts).

---

## Out of Scope

- Story 049: the `DataAssetList` and Addressables manifest check.

---

## Files

- `StarHaul/Assets/Tests/EditMode/DataValidation/CommittedDataTests.cs`
- `StarHaul/Assets/Scripts/Data.Editor/CiEntryPoints.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: The committed game data validates with no record.
  Given: the committed data under Data/Rules/ as in the repository
  When: the data validation test runs (EditMode, on every push)
  Then: the record list is empty
  Edge cases: test fails (not skips) if the data folder is missing or empty

---

## Test Evidence

**Story Type**: Integration (data)
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DataValidation/CommittedDataTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-022-unreadable-asset-fails-catalog.md`, `production/epics/game-data-and-tuning/story-026-released-ids-list-check.md`, `production/epics/game-data-and-tuning/story-027-retired-list-append-only-ci.md`
- Unlocks: story 029, story 050
