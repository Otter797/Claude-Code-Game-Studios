# Story 025: After exiting Play Mode the editor's player loop holds no StarHaulFrame entry

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D1, Verification Required 3)
**ADR Decision Summary**: In the editor the installer also removes the entry on `ExitingPlayMode`, so Edit Mode never holds a stale entry; the removal runs from `EditorApplication.playModeStateChanged`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: ADR-0005 Verification Required item 3. S1-bis found that removal from a runtime assembly under `#if UNITY_EDITOR` works and that a stale entry was not called in Edit Mode; with domain reload off, the entry survives into the next Play Mode entry unless removed (S1 caveat).

**Control Manifest Rules (this layer)**:
- Required: remove on `ExitingPlayMode` in the editor — ADR-0005 D1
- Required: every static is reset at `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` — ADR-0005 D1

---

## Acceptance Criteria

*From ADR-0005 Verification Required 3 (no GDD AC):*

- [ ] **GIVEN** the production installer and three consecutive Play Mode entries with domain reload off, **THEN** the current player loop holds exactly one `StarHaulFrame` entry during each Play Mode run, and holds none in Edit Mode after each exit.

---

## Implementation Notes

*Derived from ADR-0005 D1 and the 2026-11-30 S1-bis record:*

Register the hook under `#if UNITY_EDITOR` inside the runtime assembly (`EditorApplication.playModeStateChanged`, state `ExitingPlayMode`), reset at `SubsystemRegistration` so it is not subscribed twice. Test as `S1bisTests` does, from EditMode with `EnterPlayMode(false)` and domain reload off, against the real installer instead of the spike's.

---

## Out of Scope

- Story 003: the throwaway-code spike of the same check. Story 023: the remove-then-insert transform.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/PlayerLoopInstaller.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/PlayerLoopInstallerPlayModeTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN the production installer and three consecutive Play Mode entries with domain reload off, THEN the current player loop holds exactly one StarHaulFrame entry during each Play Mode run, and holds none in Edit Mode after each exit.
  Given: Enter Play Mode Options enabled with domain reload off; an EditMode test (UnityTest coroutine) using the real PlayerLoopInstaller
  When: three times: EnterPlayMode(false), yield until playing, count StarHaulFrame entries in PlayerLoop.GetCurrentPlayerLoop(); ExitPlayMode(), yield until in Edit Mode, count again
  Then: count == 1 during each of the three runs and count == 0 after each of the three exits
  Edge cases: the playModeStateChanged hook is subscribed once (invocation count of the exit handler == 1 per exit); the Edit Mode loop's other subsystems equal the pre-test loop after the final exit; restore the original Enter Play Mode settings in teardown

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/PlayerLoopInstallerPlayModeTests.cs` OR a documented check.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-003-spike-installer-one-entry-three-play-mode-entries.md`, `production/epics/tick-and-determinism/story-023-installer-remove-then-insert-head-of-update.md`
- Unlocks: None
