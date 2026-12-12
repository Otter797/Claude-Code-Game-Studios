# Story 054: A data file saved above its max reports check 8 on import

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: The editor-import validation is an `AssetPostprocessor` on any file under `Data/Rules/`: checks 1 to 9 on the catalog with that file in place; records go to the console and the import is never blocked.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `AssetPostprocessor` and `AssetDatabase.ImportAsset` on 6.3 are unverified by the engine reference. Data is text (the ADR picks it), so the "ScriptableObject" half of the GDD wording does not apply. The "provisional on ADR-0004" note is resolved by D1/D5.

**Control Manifest Rules (this layer)**:
- Required: validation is one code path (editor import, CI, start-up, release)

---

## Acceptance Criteria

*From GDD AC 65:*

- [ ] **GIVEN** the editor and a data asset of the format ADR-0004 chooses, **WHEN** a value above its max is saved (ScriptableObject) or written and imported (text), **THEN** one check-8 record is reported from the save or import callback and the asset's file is still written. *(Integration, EditMode test; R8; provisional on ADR-0004)*

---

## Implementation Notes

*Derived from ADR-0004 D5:* write to a scratch copy of the data folder in the test; assert the file bytes are on disk after the import.

---

## Out of Scope

- Story 049: regenerating the `DataAssetList` in the same postprocessor.

---

## Files

- `StarHaul/Assets/Scripts/Data.Editor/DataImportValidator.cs`
- `StarHaul/Assets/Tests/EditMode/DataValidation/ImportValidationTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the editor and a data asset of the format ADR-0004 chooses, WHEN a value above its max is written and imported, THEN one check-8 record is reported from the import callback and the asset's file is still written.
  Given: a scratch copy of the Data/Rules folder inside the project (removed in TearDown); a captured validation-record sink or LogAssert expectation for the console
  When: a JSON data file in the scratch copy is rewritten with one value set to max + 1 step and AssetDatabase.ImportAsset is called on it
  Then: exactly one record with check number 8 naming the asset and key is reported from the AssetPostprocessor; no other check records; the file bytes on disk equal the bytes written; the import is not blocked (asset present in AssetDatabase)
  Edge cases: value exactly at max reports no record; a file outside Data/Rules triggers no validation; two values over max in one file give two check-8 records

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DataValidation/ImportValidationTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-049-ci-data-folder-manifest-check.md`, `production/epics/game-data-and-tuning/story-005-tuning-value-invalid-cases-table.md`
- Unlocks: None
