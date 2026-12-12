# Story 055: A live change is lost at Play Mode exit unless kept; "keep" writes the file

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`, `TR-data-003`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Rules data is a JSON text asset; live changes live in the in-memory catalog only. "Keep" (`StarHaul.DevTools.Editor`) rewrites only the kept tokens, then `AssetDatabase.ImportAsset`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: EditMode `[UnityTest]` with `EnterPlayMode`/`ExitPlayMode` and `AssetDatabase.ImportAsset`; unverified on 6.3. The format is text, so the GDD's "text asset" branch is the one tested (file byte-identical; with keep the re-imported asset parses to 600); the ScriptableObject branch does not apply.

**Control Manifest Rules (this layer)**:
- Forbidden: rules data as a ScriptableObject
- Required: keep rewrites only the token span

---

## Acceptance Criteria

*From GDD AC 32 (text-asset branch, per ADR-0004):*

- [ ] **GIVEN** the editor in Play Mode with `oxygen_tank_s` 420 in its data asset, **WHEN** it is changed live to 600 and Play Mode ends without "keep", **THEN**, for the format ADR-0004 chooses: *text asset*: the file is byte-identical to before; **AND WHEN** the same is done with "keep", **THEN** the file holds 600 and (for text) the re-imported asset parses to 600. *(Integration, EditMode `[UnityTest]` using `EnterPlayMode`/`ExitPlayMode`; R8, R12; provisional on ADR-0004 for the format and the write-back)*

---

## Implementation Notes

*Derived from ADR-0004 D3/D8:* "keep" uses the reader's recorded token span; the test uses a scratch tuning set standing in for Oxygen's (oxygen's real set is its owner's). Build `StarHaul.DevTools.Editor` here. The ScriptableObject sub-bullets of the GDD AC are superseded by ADR-0004 D1.

---

## Out of Scope

- Story 056: "keep" refusal and "keep set". Story 060: the live-change application.

---

## Files

- `StarHaul/Assets/Scripts/DevTools.Editor/KeepWriter.cs`
- `StarHaul/Assets/Tests/EditMode/DevTools/PlayModeKeepTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the editor in Play Mode with oxygen_tank_s 420 in its data asset, WHEN it is changed live to 600 and Play Mode ends without "keep", THEN the text asset file is byte-identical to before; AND WHEN the same is done with "keep", THEN the file holds 600 and the re-imported asset parses to 600.
  Given: a scratch tuning set file in a scratch data folder standing in for tuning.oxygen with oxygen_tank_s 420; its bytes captured before Play Mode; EditMode [UnityTest]
  When: (case A) EnterPlayMode, a live request sets oxygen_tank_s to 600 and is applied, ExitPlayMode with no keep; (case B) same, then "keep" on oxygen_tank_s before ExitPlayMode
  Then: A: file bytes equal the captured bytes exactly; B: the file's oxygen_tank_s token reads 600, every other byte outside that token is unchanged, and after AssetDatabase.ImportAsset the parsed value is 600 (scaled integer equality, not double compare)
  Edge cases: keep of a value equal to the asset value writes no change; scratch file and folder removed in TearDown; Enter Play Mode Options restored in TearDown

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DevTools/PlayModeKeepTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-046-bootstrap-scene-playmode-lifecycle.md`, `production/epics/game-data-and-tuning/story-051-release-compile-excludes-devtools.md`, `production/epics/game-data-and-tuning/story-060-change-applies-next-tick.md`
- Unlocks: story 056
