# Story 040: Simulation architecture test — no catalog or engine types, constructor injection

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-003`, `TR-data-010`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake (with ADR-0001)
**ADR Decision Summary**: `StarHaul.Core` and `StarHaul.Simulation` keep `noEngineReferences: true`; Simulation types never hold a `UnityEngine` type, a `CatalogRevision` or a `float` where the GDD says double; Simulation does not reference the loader assembly; tuning arrives by constructor injection.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Reflection (and the asmdef files as text) in an EditMode test. The "provisional on ADR-0004 for the assembly names" note is resolved by D4. This story also creates the asmdefs.

**Control Manifest Rules (this layer)**:
- Required: Simulation receives tuning as plain config values passed in by the Authority layer
- Forbidden: Mathf in Core or Simulation; `UnityEngine` types in Simulation

---

## Acceptance Criteria

*From GDD AC 29:*

- [ ] **GIVEN** the Simulation assembly named in ADR-0004, **WHEN** an architecture test reflects over it, **THEN** no constructor parameter, field or property has the catalog type, a `UnityEngine.Object` type or a `ScriptableObject` type, and the assembly does not reference the loader assembly; every Simulation system (every type implementing the marker interface `StarHaul.Simulation.ISimulationSystem`) has a constructor that takes its tuning set and definitions as parameters; **AND** a negative control: a fixture type implementing `ISimulationSystem` that holds a `ScriptableObject` field (or takes no tuning parameter) makes the same check fail.

---

## Implementation Notes

*Derived from ADR-0004 D4:* create `StarHaul.Core`, `StarHaul.Simulation`, `StarHaul.Data`, `StarHaul.Data.Editor` asmdefs per the D4 table. With no systems in Simulation yet the test passes trivially and then guards every system that is added.


Marker (2026-12-12 revision): ADR-0004 and ADR-0005 name no marker for "a Simulation system" (searched both and ADR-0001; no `ISimulationSystem` exists in any doc). Value chosen 2026-12-12 under the designer's standing approval; provisional, not in any design doc: the empty marker interface `ISimulationSystem` in `StarHaul.Simulation`, which every system implements; the test reflects over types implementing it. The negative-control fixture type lives in the EditMode test assembly (not in Simulation) and the check function is run against it directly, so the shipped Simulation assembly stays clean. With no systems in Simulation yet the real-assembly check passes trivially; the negative control is what proves the check can fail.
---

## Out of Scope

- The Presentation read-only IL scan (a separate architecture test, Authority/Presentation epics).

---

## Files

- `StarHaul/Assets/Scripts/Core/StarHaul.Core.asmdef`, `Simulation/StarHaul.Simulation.asmdef`, `Data/StarHaul.Data.asmdef`, `Data.Editor/StarHaul.Data.Editor.asmdef`
- `StarHaul/Assets/Tests/EditMode/Architecture/SimulationAssemblyTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: Architecture test over the Simulation assembly — no constructor parameter, field or property of the catalog type, a `UnityEngine.Object` type or a `ScriptableObject` type; no reference to the loader assembly; every `ISimulationSystem` type has a constructor taking its tuning set and definitions; negative control fails the check.
  Given: the compiled `StarHaul.Simulation` assembly; the marker `StarHaul.Simulation.ISimulationSystem` (provisional, 2026-12-12); a fixture type in the EditMode test assembly implementing it with a `ScriptableObject` field, and a second with no tuning parameter
  When: the check function reflects over all types (public and non-public, instance and static members) of the Simulation assembly, then is run against each fixture type
  Then: real assembly: zero violations and `GetReferencedAssemblies()` excludes the loader assembly (`StarHaul.Data`); each `ISimulationSystem` has a constructor with a tuning-set parameter and a definitions parameter; each fixture produces a violation naming the type and member
  Edge cases: generic and array forms (`List<ScriptableObject>`, `Texture2D[]`, `UnityEngine.Object` subclasses) count as violations; compiler-generated backing fields covered; with no systems yet the real check passes trivially — the negative controls are what prove it can fail; the marker interface itself not found = fail, not pass

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Architecture/SimulationAssemblyTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-039-catalog-immutable-revisions.md`
- Unlocks: None
