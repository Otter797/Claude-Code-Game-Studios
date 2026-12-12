# Story 051: Release compile contains no live tuning assembly

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-009`, `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `StarHaul.DevTools` carries `defineConstraints: ["UNITY_EDITOR || DEVELOPMENT_BUILD"]`; no shipped assembly references it and no scene or prefab serializes its types.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `PlayerBuildInterface.CompilePlayerScripts` into a temporary folder, with a metadata reader (Mono.Cecil) or file list; the assemblies are never loaded. Unverified API on 6.3. The "provisional on ADR-0004 for the assembly names" note is resolved by D4.

**Control Manifest Rules (this layer)**:
- Forbidden: serializing a `StarHaul.DevTools` type in a scene or prefab; any shipped assembly referencing `StarHaul.DevTools`

---

## Acceptance Criteria

*From GDD AC 42:*

- [ ] **GIVEN** the release player scripts compiled as a release build would compile them (without the development option, for example through `PlayerBuildInterface.CompilePlayerScripts` into a temporary folder), **WHEN** the output is inspected (by file list, or with a metadata reader such as Mono.Cecil, never by loading the assemblies), **THEN** the live tuning assembly (the panel and change queue, Define Constraints `UNITY_EDITOR || DEVELOPMENT_BUILD`) is absent and no other assembly holds a type of it, **and** the compile succeeds (no shipped assembly references the live tuning assembly). *(Integration, automated build check; R11; provisional on ADR-0004 for the assembly names)*

---

## Implementation Notes

*Derived from ADR-0004 D4/D8:* creates the `StarHaul.DevTools` asmdef (`StarHaul.DevTools.Editor` follows with story 056). The change queue is Authority's `ILiveTuningSink` (ships in every build), so only the panel and request building are in DevTools.

---

## Out of Scope

- Story 052: the toggle. Story 056: keep.

---

## Files

- `StarHaul/Assets/Scripts/DevTools/StarHaul.DevTools.asmdef`
- `StarHaul/Assets/Scripts/Data.Editor/ReleaseCompileCheck.cs`
- `StarHaul/Assets/Tests/EditMode/DataValidation/ReleaseCompileTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the release player scripts compiled as a release build would compile them, WHEN the output is inspected without loading the assemblies, THEN the live tuning assembly is absent and no other assembly holds a type of it, and the compile succeeds.
  Given: PlayerBuildInterface.CompilePlayerScripts for the target platform without the development option, output to a temporary folder deleted in TearDown
  When: the output folder's file list is read and each assembly's type metadata is read with Mono.Cecil (never Assembly.Load)
  Then: the compile result reports success; no StarHaul.DevTools.dll (or StarHaul.DevTools.Editor.dll) is in the output; no assembly in the output defines a type in the StarHaul.DevTools namespace or references the StarHaul.DevTools assembly
  Edge cases: a development compile of the same scripts does contain StarHaul.DevTools (control case proving the check can fail); ILiveTuningSink (Authority) is present in the release output, as it ships in every build

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DataValidation/ReleaseCompileTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-001-spike-v6-build-profile-asset.md`, `production/epics/game-data-and-tuning/story-040-simulation-architecture-test.md`
- Unlocks: stories 052, 053
