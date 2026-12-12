# Story 023: PlayerLoopInstaller removes every StarHaulFrame entry from every phase, then inserts one first in Update

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6)
**Requirement**: `TR-session-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D1); ADR-0014 D1 (records the entry as ADR-0001's tick-source answer)
**ADR Decision Summary**: A static `PlayerLoopInstaller` in `StarHaul.Authority` inserts one `PlayerLoopSystem` of type `StarHaulFrame` as the first subsystem of `Update`, before `ScriptRunBehaviourUpdate`, after removing every subsystem of that type from every phase; its statics reset at `SubsystemRegistration`; its delegate calls `FramePipeline.Run()`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `UnityEngine.LowLevel.PlayerLoop` get/set and inserting a custom `PlayerLoopSystem` are post-cutoff APIs verified by spikes S1 and S1-bis (stories 001 to 004 re-run them). With domain reload off a stale entry survives into the next Play Mode entry. The tree transformation is written as a pure function over `PlayerLoopSystem` values so it is testable in EditMode without entering Play Mode.

**Control Manifest Rules (this layer)**:
- Required: `PlayerLoopInstaller` resets statics at `SubsystemRegistration`; at `BeforeSceneLoad` removes every existing `StarHaulFrame` entry from every phase, inserts one — ADR-0005 D1
- Forbidden: a second custom PlayerLoop entry; game logic from `FixedUpdate` — ADR-0005, ADR-0014 D1
- Required: every static is reset at `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` — ADR-0005 D1, ADR-0004

---

## Acceptance Criteria

*From ADR-0005 Implementation Guidelines and D1 (no GDD AC):*

- [ ] **GIVEN** a player loop tree holding zero, one or three `StarHaulFrame` entries spread across several phases, **WHEN** the installer's transform runs, **THEN** the result holds exactly one `StarHaulFrame`, it is the first subsystem of `Update` (index 0, before `ScriptRunBehaviourUpdate`), and every other subsystem of every phase is unchanged and in its original order.

---

## Implementation Notes

*Derived from ADR-0005 D1:*

`[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` resets the installer's statics; `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` reads `PlayerLoop.GetCurrentPlayerLoop()`, applies the pure transform, and calls `PlayerLoop.SetPlayerLoop`. The entry's `updateDelegate` calls `FramePipeline.Run()`; its `type` is `typeof(StarHaulFrame)`. The editor exit hook is story 025; the `NetworkEarlyUpdate` check is story 024; the `DynamicsManager` Simulation Mode assertion that ADR-0008 D1 also puts in this installer belongs to `network-session-and-physics`.

---

## Out of Scope

- Story 024: the `NetworkEarlyUpdate` presence check. Story 025: remove on `ExitingPlayMode`.
- Story 031: the entry running once per frame in Play Mode.
- ADR-0008 D1's physics-mode assertion: `network-session-and-physics`.

---

## Files

- `StarHaul/Assets/Scripts/Authority/Tick/PlayerLoopInstaller.cs`
- `StarHaul/Assets/Scripts/Authority/Tick/StarHaulFrame.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/PlayerLoopInstallerTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a player loop tree holding zero, one or three StarHaulFrame entries spread across several phases, WHEN the installer's transform runs, THEN the result holds exactly one StarHaulFrame, it is the first subsystem of Update (index 0, before ScriptRunBehaviourUpdate), and every other subsystem of every phase is unchanged and in its original order.
  Given: constructed PlayerLoopSystem trees (no engine loop mutation): (a) a copy of the default loop with no StarHaulFrame; (b) one StarHaulFrame in PreLateUpdate; (c) three StarHaulFrame entries in EarlyUpdate, Update (not first) and PostLateUpdate
  When: the installer's pure transform is applied to each tree
  Then: a recursive count of type == typeof(StarHaulFrame) is 1; Update.subSystemList[0].type == typeof(StarHaulFrame) and [1] is ScriptRunBehaviourUpdate (or whatever was first originally); the sequence of non-StarHaulFrame types in every phase equals the input's sequence
  Edge cases: applying the transform twice is idempotent; nested StarHaulFrame inside a sub-subsystem is removed; a phase whose only subsystem was StarHaulFrame ends with an empty (not null) list; the inserted entry's updateDelegate is non-null

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/PlayerLoopInstallerTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-001-spike-s1bis-editor-head-of-update.md`, `production/epics/tick-and-determinism/story-003-spike-installer-one-entry-three-play-mode-entries.md`; `production/epics/game-data-and-tuning/story-087-assembly-skeleton-adr-0004-d4.md` (the assemblies)
- Unlocks: `production/epics/tick-and-determinism/story-024-installer-checks-network-early-update.md`, `production/epics/tick-and-determinism/story-025-installer-exit-play-mode-removal.md`, `production/epics/tick-and-determinism/story-031-entry-runs-once-per-frame-playmode.md`, `production/epics/tick-and-determinism/story-037-init-order-and-start-guard.md`
