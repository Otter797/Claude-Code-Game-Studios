# Epic: Player Controller

> **Layer**: Core
> **GDD**: design/gdd/player-controller.md
> **Architecture Module**: Player Controller
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories player-controller`
> **Manifest Version**: 2026-12-05
> **Milestone**: A (systems index: 1–15 are Milestone A, the valley home; 16–24 Milestone B, the asteroid run)

## Overview

This epic implements the Player Controller, the player's body in first person: walking, sprinting, looking, falling, bumping into rock and walls, and the camera at eye height that every other system aims through. Its few numbers (walk and sprint speed, how much a heavy pack slows you, how fast the view turns) decide most of how the game feels and set the stakes the run's other systems lean on. It runs on the owning client as ADR-0001 decided: movement is never a request and never waits for the host; the client reports its position and the host trusts it for range checks. It also supplies the view ray that Mining, Gathering, Building, Stash and Crafting use. Per the architecture's Module Ownership it owns the `CharacterController`, look, velocities, controller state and camera; exposes the view ray, the sprinting and moving flags and the position report; and consumes the Input snapshot, the frozen flag, the pack-load interface, the canister flag and the dead flag. It does not own the actions (Input), what tools do, health or death, or where the player may go (Home Valley and Asteroid World supply bounds and arrival points).

ADR-0008 fixes the engine shape: PhysX in script mode, `PlayerMotor` plain C# in `StarHaul.Presentation` (PC R3 steps, F1 to F6, timers and states) against an `IBodyQueries` seam with EditMode tests driving it through a fake body, a thin `CharacterControllerBody` adapter, the per-frame run from ADR-0005's P4 `LocalMovement` slot (after Input's snapshot and the frame sync, before targeting), `dt = min(Time.deltaTime, max_move_dt)` with the project Maximum Allowed Timestep left at 0.3333 s, the `PlayerMovement` query mask, and placement through `IBodyQueries.Place` only. ADR-0010 D3 supplies the `CameraRig`, FOV, hands pass and shake path (TR-player-011); ADR-0006 supplies contexts and raw look (TR-player-012); ADR-0004 supplies narrowed doubles and live reload (TR-player-005). It is placed in `StarHaul.Presentation` (ADR-0001, ADR-0004 D4) and reads the Simulation only through published state.

Engine risk is HIGH (ADR-0008 rates Physics HIGH because the script-mode calls are not in the engine reference). Verification that stories must run first, from ADR-0008: (1) the controller spike before the first controller story (`ComputePenetration` with a `CharacterController`, `SphereCast` start overlap, snap `Move` reporting `Below`, placement with and without the sync, the 0.4 m 60 degree wedge, `enableOverlapRecovery`), in editor Play Mode and an IL2CPP development player, with the D5 proxy-capsule fallback ready; (2) `Time.deltaTime` never above `Time.maximumDeltaTime` and the project value at least 0.2 s; (3) the S2 checks in an IL2CPP release player with the mode set in `DynamicsManager.asset` and (6) triggers in script mode, both before the first movement story; (4) ADR-0004 V7 repeated at Script mode; (5) AC46's timing. Also ADR-0006's Input spike (before the first input story), ADR-0010 R4 (hands pass under Render Graph, recorded PARTIAL) and R5 (vertical FOV) before the first camera story, and ADR-0014 Verification 7 (where NetworkTransform applies remote state relative to P3, co-op only). Three requirements, TR-player-006, TR-player-008 and TR-player-010, are pure rules the GDD fully specifies with no ADR (traceability ➖), so 10 of 13 are covered by Accepted ADRs.

Dependencies: `game-data-and-tuning`, `session-and-authority`, `input`, `home-valley`, `pack` and `asteroid-world` (the systems index Depends On; `pack` supplies the load interface, `home-valley` and `asteroid-world` supply bounds, arrival points and recovery choice). Built on it: `perception` (position and flags), and the later Feature epics Gathering, Building, Mining, Oxygen, Creature AI, Run Flow, Hunter Escalation and Run HUD.

**Milestone split (producer review PR-EPIC, 2026-12-12).** `asteroid-world` is a Milestone B epic. Milestone A builds the controller in the valley: its bounds, arrival point and recovery come from `home-valley`. Stories that read the asteroid's bounds, arrival points or recovery choice from `asteroid-world` are Milestone B and wait for that epic.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0008 | Physics runs in `SimulationMode.Script`, set in project settings; no Rigidbody dynamics; the player is a `CharacterController` driven once per frame from ADR-0005's `LocalMovement` slot (P4) on the owner client, with `PlayerMotor` as plain C# behind an `IBodyQueries` seam and `CharacterControllerBody` as the thin adapter. Fixes layers and query masks, placement (disable, set, enable, `SyncTransforms`) and the `ComputePenetration` fallback. | HIGH |
| ADR-0001 | Player movement and look belong to the owning client and are never a request; the host trusts the reported position for range checks. | HIGH |
| ADR-0004 | D4: tuning is held as `double` and narrowed to `float` only at the engine boundary; D8: live tuning applies on the next frame (readers outside the Simulation read the published revision at the start of their next update). | HIGH |
| ADR-0010 | D3: one scene camera per player owned by a `CameraRig` on the camera child; FOV from the player setting; every camera shake goes through `CameraRig.AddShake` (off under Reduce motion); a `Hands` layer drawn by a Render Objects feature with its own FOV (55 degrees). | HIGH |
| ADR-0006 | D2/D4: Input reads the Input System 1.20 actions once per frame into its own snapshot, gates contexts in its own code, owns raw look (F4) and the toggle clearing the controller calls (`ClearToggle`). | MEDIUM (HIGH where it touches UI Toolkit routing and the scripting runtime) |
| ADR-0007 | Reference machine and budgets; supplies the movement maths bar (at most 0.05 ms average, at most 0.2 ms worst over 600 frames, AC46). | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-player-001 | Owner-client CharacterController in Update after Input, before ray consumers (R1, R3) | ADR-0001, ADR-0008 ✅ |
| TR-player-002 | Fixed 12-step per-frame pipeline (R3) | ADR-0008 ✅ |
| TR-player-003 | Capsule/step/slope/skin values; custom SphereCast + Raycast ground check (R2) | ADR-0008 ✅ |
| TR-player-004 | dt clamp 0.1 s; maximum timestep ≥0.2 s (F6, OQ27) | ADR-0008 ✅ |
| TR-player-005 | Tuning held as double, narrowed at the engine boundary; live reload next frame (R1) | ADR-0004 D4 (double, narrowed at the engine boundary), D8 ✅ |
| TR-player-006 | Publishes view ray, sprinting/moving (later sneaking) flags every frame (R4, R7) | ➖ No ADR needed (pure rule; traceability ➖) |
| TR-player-007 | Reports feet, yaw, pitch, flags each tick; owner-authoritative (R8) | ADR-0001 ✅ |
| TR-player-008 | Reads only frozen flag, on-a-run, pack load, canister flag, dead (R4, R5, R10) | ➖ No ADR needed (pure rule; traceability ➖) |
| TR-player-009 | Placement and unstuck rules; penetration query; fade (R9) | ADR-0008 ✅ |
| TR-player-010 | Controller states incl. Inactive across scene change (R10) | ➖ No ADR needed (pure rule; traceability ➖) |
| TR-player-011 | First-person camera, FOV setting, separate hands layer, reduce motion (R11) | ADR-0010 D3 ✅ |
| TR-player-012 | Input contexts; raw look; pitch ±77° (R1, R6) | ADR-0006 D2/D4 (contexts, F4 look) ✅ |
| TR-player-013 | Movement maths ≤0.05 ms avg, ≤0.2 ms worst over 600 frames (AC46) | ADR-0007, ADR-0008 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/player-controller.md verified (63 ACs)
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)
