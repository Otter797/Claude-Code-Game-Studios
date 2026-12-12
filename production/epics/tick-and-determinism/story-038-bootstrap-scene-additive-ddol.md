# Story 038: Play loads the bootstrap scene additively and its roots survive in DontDestroyOnLoad

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R1)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (no registry entry covers the bootstrap mechanics; architecture.md §5 and ADR-0014 D5 are the sources)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0014: Amendment to ADR-0001 — Tick Entry, Scene Flow, Replication, and the Single Owner of `IWorldQuery` (D5); ADR-0005 D1 (the `BeforeSceneLoad` hook)
**ADR Decision Summary**: Bootstrap roots (NetworkManager, catalog, session, Input) are `DontDestroyOnLoad`; the `Player` object is spawned once per session and kept across loads. `Scenes/Bootstrap.unity` is build scene index 0 (ADR-0004 D2), so the catalog is reached through the bootstrap scene's direct references.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `RuntimeInitializeOnLoadMethod(BeforeSceneLoad)` fires on every Play Mode entry with domain reload off; scene loading from it is additive (`SceneManager.LoadSceneAsync(…, LoadSceneMode.Additive)`). Once a session exists the project does not use `SceneManager.LoadScene` (ADR-0014 D5); the scene change under the host belongs to `network-session-and-physics`.

**Control Manifest Rules (this layer)**:
- Required: bootstrap roots are `DontDestroyOnLoad` — ADR-0014 D5
- Required: `Scenes/Bootstrap.unity` is build scene index 0, enforced by the release step and an `IPreprocessBuildWithReport` check (owned by `game-data-and-tuning`) — ADR-0004 D2
- Forbidden: `Application.LoadLevel()`; `SceneManager.LoadScene` once a session exists — ADR-0014 D5

---

## Acceptance Criteria

*From architecture.md §5 step 2 and ADR-0014 D5 (no GDD AC of its own):*

- [ ] **GIVEN** a Play Mode entry from any scene, **WHEN** `BeforeSceneLoad` has run and the first frame has rendered, **THEN** the bootstrap scene is loaded additively (the entry scene is still loaded), every root object of the bootstrap scene lives in the `DontDestroyOnLoad` scene, and after a second Play Mode entry with domain reload off there is exactly one set of bootstrap roots.

---

## Implementation Notes

*Derived from architecture.md §5 and ADR-0005 D1:*

Step 1 (`SubsystemRegistration`) resets statics, step 2 (`BeforeSceneLoad`) loads the scene additively and moves its roots. The "no duplicate roots after a second entry" check mirrors the stale-entry problem the installer has with domain reload off (S1 caveat): a root that survives from the previous entry must be found and not duplicated.

**Open question**: ADR-0014 D5 names which roots are `DontDestroyOnLoad` but not whether the roots are found by a marker component or by name; `StartupRoot` (ADR-0004 D2) is the catalog's root. Decide with `game-data-and-tuning`'s `StartupRoot` story.

---

## Out of Scope

- Story 037: the step order. The catalog and its `StartupRoot`: `game-data-and-tuning`. The scene change under the host: `network-session-and-physics`.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Bootstrap/BootstrapLoader.cs`
- `StarHaul/Assets/Tests/PlayMode/Tick/BootstrapSceneTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a Play Mode entry from any scene, WHEN BeforeSceneLoad has run and the first frame has rendered, THEN the bootstrap scene is loaded additively (the entry scene is still loaded), every root object of the bootstrap scene lives in the DontDestroyOnLoad scene, and after a second Play Mode entry with domain reload off there is exactly one set of bootstrap roots.
  Given: domain reload off; two different entry scenes (an empty test scene and the home scene) in the build list; an EditMode UnityTest driving EnterPlayMode/ExitPlayMode
  When: for each entry scene: enter Play Mode, yield until the first frame has rendered (WaitForEndOfFrame), inspect; exit; enter again from the same scene, inspect
  Then: the entry scene is still loaded; every bootstrap root object (identified per the open question's marker/name decision) has gameObject.scene.name == "DontDestroyOnLoad"; the bootstrap scene holds no remaining roots; after the second entry the count of each bootstrap root is exactly 1
  Edge cases: entering from the bootstrap scene itself does not load it twice; a third entry still gives one set; no root is left in the entry scene

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/PlayMode/Tick/BootstrapSceneTests.cs` OR a documented playtest check.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-037-init-order-and-start-guard.md`
- Unlocks: `production/epics/tick-and-determinism/story-039-fresh-install-start-to-home.md`
