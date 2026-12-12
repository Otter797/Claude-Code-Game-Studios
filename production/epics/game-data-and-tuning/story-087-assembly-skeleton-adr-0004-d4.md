# Story 087: The ADR-0004 D4 assemblies exist with exactly their allowed references and flags

> **Epic**: Game Data & Tuning
> **Status**: In Progress
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: 2026-12-12
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (missing-reference and GUID clauses added; DevTools references pinned)
> **Added**: 2026-12-12 by `/sprint-plan` (goal prerequisite: every sprint 1 story compiles into a game assembly no story created; written under the designer's standing approval)

## Context

**GDD**: `design/gdd/game-data-and-tuning.md` (the assembly split is ADR-0004's answer to the GDD's open format and bootstrap questions)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (ADR-0004 D4 fixes the assembly set)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Data Catalog Format and Layout Bake (D4)
**ADR Decision Summary**: Nine game assemblies with a one-way reference graph: `StarHaul.Core` (no references, `noEngineReferences: true`), `StarHaul.Simulation` (Core, `noEngineReferences: true`), `StarHaul.Data`, `StarHaul.Data.Editor` (Editor only), `StarHaul.Persistence`, `StarHaul.Authority` (adds NGO), `StarHaul.Presentation`, `StarHaul.DevTools` (`UNITY_EDITOR || DEVELOPMENT_BUILD`), `StarHaul.DevTools.Editor` (Editor only).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: LOW (assembly definition files; the `noEngineReferences` flag was exercised by spike V1–V10)
**Engine Notes**: Each assembly is an `.asmdef` JSON file. References are by assembly name. NGO's runtime assembly is `Unity.Netcode.Runtime`. Folders follow `architecture.md` → Assemblies → Source folders: `StarHaul/Assets/Scripts/<Name>/`.

**Control Manifest Rules (this layer)**:
- Required: assemblies and their references exactly as ADR-0004 D4 — ADR-0004 D4
- Forbidden: a reference from Core or Simulation to any engine assembly — ADR-0004 D4

---

## Acceptance Criteria

*From ADR-0004 D4 (no GDD AC):*

- [ ] The nine assembly definitions exist under `StarHaul/Assets/Scripts/<Name>/` with exactly the references and flags of ADR-0004 D4's table, and an EditMode test that parses every `StarHaul.*.asmdef` fails, naming the assembly and the field, on any missing assembly, any missing reference, any reference not in the table, any reference written as a `GUID:` instead of by name, a missing `noEngineReferences: true` on Core or Simulation, a missing `includePlatforms: ["Editor"]` on the two Editor assemblies, or a missing `UNITY_EDITOR || DEVELOPMENT_BUILD` constraint on DevTools.

---

## Implementation Notes

*Derived from ADR-0004 D4:*

Create one folder and one `.asmdef` per row (`Scripts/Core`, `Scripts/Simulation`, `Scripts/Data`, `Scripts/Data.Editor`, `Scripts/Persistence`, `Scripts/Authority`, `Scripts/Presentation`, `Scripts/DevTools`, `Scripts/DevTools.Editor`), each with a placeholder `AssemblyInfo.cs` so it compiles. Add the assemblies the test assemblies need to `EditModeTests.asmdef` / `PlayModeTests.asmdef` as stories require; this story adds only `StarHaul.Core` and `StarHaul.Simulation` to `EditModeTests`. **DevTools' references** (ADR-0004 D4 says only "all of the above, one way"): pinned as `StarHaul.Core`, `StarHaul.Simulation`, `StarHaul.Data`, `StarHaul.Persistence`, `StarHaul.Authority`, `StarHaul.Presentation`, leaving out the Editor-only `StarHaul.Data.Editor` and the NGO package (not a listed assembly). Chosen 2026-12-12 under the designer's standing approval; provisional, for the ADR-0004 owner to confirm. References are written by assembly name (`useGUIDs` off).

The test holds the D4 table as a constant fixture (copied from the ADR, not computed) and compares each parsed file to it. A negative control: a fixture asmdef text with one extra reference must make the comparison fail.

---

## Out of Scope

- `game-data-and-tuning` story 040 (the Simulation architecture test) and story 051 (release compile excludes DevTools).
- The Presentation read-only IL test (ADR-0004 D4 second paragraph): written with the first Presentation epic's stories.

---

## Files

- `StarHaul/Assets/Scripts/Core/StarHaul.Core.asmdef`, `AssemblyInfo.cs`
- `StarHaul/Assets/Scripts/Simulation/StarHaul.Simulation.asmdef`, `AssemblyInfo.cs`
- `StarHaul/Assets/Scripts/Data/StarHaul.Data.asmdef`, `AssemblyInfo.cs`
- `StarHaul/Assets/Scripts/Data.Editor/StarHaul.Data.Editor.asmdef`, `AssemblyInfo.cs`
- `StarHaul/Assets/Scripts/Persistence/StarHaul.Persistence.asmdef`, `AssemblyInfo.cs`
- `StarHaul/Assets/Scripts/Authority/StarHaul.Authority.asmdef`, `AssemblyInfo.cs`
- `StarHaul/Assets/Scripts/Presentation/StarHaul.Presentation.asmdef`, `AssemblyInfo.cs`
- `StarHaul/Assets/Scripts/DevTools/StarHaul.DevTools.asmdef`, `AssemblyInfo.cs`
- `StarHaul/Assets/Scripts/DevTools.Editor/StarHaul.DevTools.Editor.asmdef`, `AssemblyInfo.cs`
- `StarHaul/Assets/Tests/EditMode/EditModeTests.asmdef` (adds StarHaul.Core, StarHaul.Simulation)
- `StarHaul/Assets/Tests/EditMode/Architecture/AssemblyGraphTests.cs` (14 tests, 22 cases)

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: The nine ADR-0004 D4 assembly definitions exist under StarHaul/Assets/Scripts/<Name>/ with exactly the references and flags of the D4 table (DevTools pinned to Core, Simulation, Data, Persistence, Authority, Presentation), and the EditMode test fails, naming assembly and field, on any deviation.
  Given: AssemblyGraphTests holds a constant fixture of the D4 table (copied from the ADR, not computed): Core {refs: none; noEngineReferences: true}; Simulation {Core; noEngineReferences: true}; Data {Core, Simulation}; Data.Editor {Data, Core, Simulation; includePlatforms: ["Editor"]}; Persistence {Simulation, Core}; Authority {Core, Simulation, Data, Persistence, Unity.Netcode.Runtime}; Presentation {Core, Simulation, Data, Authority}; DevTools {Core, Simulation, Data, Persistence, Authority, Presentation; defineConstraints: ["UNITY_EDITOR || DEVELOPMENT_BUILD"]}; DevTools.Editor {DevTools, Data.Editor; includePlatforms: ["Editor"]}. The comparison function takes asmdef text and its file path as input, so fixture texts can be fed to it without touching disk.
  When: The test enumerates every StarHaul.*.asmdef under StarHaul/Assets/Scripts/, parses each, and compares name, folder, references (as an unordered set), noEngineReferences, includePlatforms and defineConstraints with the fixture.
  Then: The real files produce zero mismatches. All nine fixture names are found, each at StarHaul/Assets/Scripts/<Name>/StarHaul.<Name>.asmdef, and no extra StarHaul.* asmdef exists. Each failure message names the assembly and the field.
  Edge cases (negative controls; each fixture text must produce exactly the named failure):
    - Delete the Persistence asmdef from the input set -> "missing assembly StarHaul.Persistence".
    - Data has an extra reference, StarHaul.Authority -> "StarHaul.Data references: unexpected StarHaul.Authority".
    - Data is missing StarHaul.Simulation -> "StarHaul.Data references: missing StarHaul.Simulation".
    - Core references "GUID:0123abcd..." -> "StarHaul.Core references: GUID reference not allowed".
    - Core or Simulation has noEngineReferences false or absent -> failure naming noEngineReferences on that assembly.
    - Data.Editor or DevTools.Editor has includePlatforms empty or absent -> failure naming includePlatforms.
    - DevTools has defineConstraints empty, or holds only "UNITY_EDITOR" -> failure naming defineConstraints.
    - DevTools references StarHaul.Data.Editor (the Editor-only assembly) -> rejected as an unexpected reference.
    - The same references in a different order -> no failure (compared as a set).
    - An asmdef in the wrong folder (e.g. Scripts/Core/Sub/) -> failure naming the path.
  Determinism: no randomness and no timing. The test reads only the checked-in asmdef files plus the constant fixture texts.

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Architecture/AssemblyGraphTests.cs` — must exist and pass.

**Status**: [x] Created 2026-12-12 — 22 cases pass headless (EditMode run, 27/27 suite)

---

## Dependencies

- Depends on: None
- Unlocks: every story that places code under `StarHaul/Assets/Scripts/` (sprint 1: `tick-and-determinism` stories 006–015, 017–021, 023, 024, 026, 032, 033)
