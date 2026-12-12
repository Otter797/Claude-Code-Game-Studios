# Story 046: Bootstrap scene survives domain-reload-off Play Mode, scene loads and double-load cases

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: L
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-004`, `TR-data-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `CatalogBootstrap.Boot()` (`BeforeSceneLoad`) loads `Scenes/Bootstrap.unity` additively if not open; `StartupRoot` holds direct references to the `DataAssetList` and error screen, destroys itself if a second copy exists, moves its roots to `DontDestroyOnLoad`, unloads the emptied bootstrap scene and makes a gameplay scene active.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `RuntimeInitializeOnLoadMethod` (HIGH), `DontDestroyOnLoad`, additive scene loading and Enter Play Mode Options with domain reload off are unverified by the engine reference (spike V1 passed). The test sets the Enter Play Mode Options it needs and restores them in TearDown. Needs spike story 001's scene-list finding for the build-index half.

**Control Manifest Rules (this layer)**:
- Required: bootstrap roots are `DontDestroyOnLoad`; every static reset at `SubsystemRegistration`
- Forbidden: reading tuning in `Awake`, `OnEnable` or `Start`; loading the catalog through Addressables, `Resources` or a loose file

---

## Acceptance Criteria

*From GDD AC 48:*

- [ ] **GIVEN** an EditMode `[UnityTest]` that opens the valley scene (not the start-up scene) and turns domain reload off in Enter Play Mode Options, **WHEN** it calls `EnterPlayMode` and `ExitPlayMode` twice, **THEN** the catalog reaches Ready both times, as a new instance with revision 1; **AND** a probe: in session 1 the test makes a live change to `tuning.player_controller.walk_speed` (the asset value 3.8 changed to 4.0, so the catalog is at revision 2), and in session 2 the catalog shows `walk_speed` at the asset value 3.8 at revision 1, so no value from the first session is present in the second; **AND** a test object in the valley scene that registers for tuning records that it was handed its values only after Ready and read none before; **AND WHEN** the test then loads another scene in Single mode, **THEN** the catalog is still Ready and the same instance; **AND GIVEN** Play Mode started in the bootstrap scene itself, or with the valley and the bootstrap scene both open (multi-scene editing, bootstrap not active), **THEN** exactly one bootstrap scene is loaded, and after start-up the emptied bootstrap scene is unloaded; **AND GIVEN** the same with one broken value in data, **THEN** both times the data error screen's GameObject is active and its model holds the failure records (reached through the bootstrap scene, R11; the look is AC27's). The test sets the Enter Play Mode Options it needs and restores them in TearDown. *(Integration, EditMode `[UnityTest]`; R8, R11, States)*

---

## Implementation Notes

*Derived from ADR-0004 D2:* builds `Bootstrap.unity`, `StartupRoot`, `CatalogBootstrap.Boot()`. The "valley scene" is a throwaway test scene in `Assets/Tests`; the real Home Valley scene belongs to its epic. In the editor, where Play Mode may start in any open scene, the `BeforeSceneLoad` hook loads the bootstrap scene by path check.


Named change (2026-12-12 revision): `tuning.player_controller.walk_speed` is a `live` key (default 3.8, range 2 to 8, step 0.1; `player-controller.md` Tuning Knobs), so one live request moves the catalog from revision 1 to revision 2 in session 1; 4.0 is within range and on the step. Doc value for the key and its range; the 4.0 target is this story's.
---

## Out of Scope

- Story 048: the error screen's look. Story 047: Addressables failure. Story 049: build profile scene index.

---

## Files

- `StarHaul/Assets/Scenes/Bootstrap.unity`, `StarHaul/Assets/Scripts/Data/StartupRoot.cs`, `CatalogBootstrap.cs`
- `StarHaul/Assets/Tests/EditMode/Data/BootstrapLifecycleTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: Bootstrap scene Play Mode lifecycle (GDD AC 48) — catalog Ready as a new instance at revision 1 on each of two entries with domain reload off; live change does not survive; registrant handed values only after Ready; survives Single scene load; exactly one bootstrap scene, unloaded after start-up; broken data shows the error screen both times.
  Given: an EditMode `[UnityTest]`; throwaway valley test scene in `Assets/Tests` opened (not `Bootstrap.unity`); Enter Play Mode Options set with domain reload off (saved and restored in TearDown); a registrant test object in the valley scene that logs when values are handed and any read before Ready
  When: EnterPlayMode -> live change `tuning.player_controller.walk_speed` 3.8 -> 4.0 -> ExitPlayMode -> EnterPlayMode -> read catalog -> load another scene Single -> ExitPlayMode; repeat start-up variants: Play from `Bootstrap.unity` itself, and valley + bootstrap both open (bootstrap not active); repeat twice with one broken data value
  Then: session 1 Ready at revision 1, then revision 2 with walk_speed 4.0; session 2 a different instance (reference not equal), Ready at revision 1, walk_speed 3.8; registrant handed values after Ready and read 0 before; after the Single load the catalog is still Ready and the same instance; in each variant exactly one bootstrap scene loaded and it is unloaded after start-up; broken data: both times the data error screen GameObject is active and its model holds the failure records
  Edge cases: Enter Play Mode Options restored even on failure; catalog instance compared by reference, not by revision; no Addressables needed on the error path; the error screen's look is AC27's, not asserted here

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Data/BootstrapLifecycleTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-042-catalog-registry-hub.md`, `production/epics/game-data-and-tuning/story-043-failed-state-terminal.md`, `production/epics/game-data-and-tuning/story-001-spike-v6-build-profile-asset.md`
- Unlocks: stories 047, 048
