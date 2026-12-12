# Story 021: Unreadable tuning set asset gives check 1 and no check 6

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `DataAssetList` maps each file to the record id or kind it should hold (file names follow D1's convention), so an unreadable file is named by check 1 together with its set.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; the generated list is faked in this test (no asset loading).

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s

---

## Acceptance Criteria

*From GDD AC 55:*

- [ ] **GIVEN** an unreadable tuning set asset whose owner's schema declares five keys, and the generated data asset list mapping that asset to its set id, **WHEN** validated, **THEN** there is one check-1 record naming the asset and the set, and no check-6 record for that set. *(Logic; R9 check order)*

---

## Implementation Notes

*Derived from ADR-0004 D2/D5:* a set whose asset failed check 1 is excluded from check 6. The real `DataAssetList` is story 049's.

---

## Out of Scope

- Story 022: the loader reporting one unreadable asset and the Failed state.

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/CatalogValidator.cs`
- `StarHaul/Assets/Tests/EditMode/Core/UnreadableSetTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: An unreadable tuning set asset (schema declares five keys) gives one check-1 record naming the asset and set, and no check-6 record for that set.
  Given: a fixture loader reporting the asset unreadable; the generated data asset list mapping it to its set id; the owner schema declaring five keys
  When: validated
  Then: exactly one check-1 record naming the asset path and the set id; zero check-6 records for that set (not five "missing key" records)
  Edge cases: asset present but with invalid UTF-8 bytes is treated as unreadable (check 1)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/UnreadableSetTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-009-tuning-set-keys-and-duplicates.md`
- Unlocks: story 022
