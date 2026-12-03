# ADR-0008: Physics Simulation Mode and the Player Controller

## Status
Accepted

> **Accepted 2026-11-30 by the designer** (`/architecture-decision accept ADR-0008`), after the technical director's review (APPROVE WITH CHANGES). Verification 3 (IL2CPP) and 6 (triggers) run before the first movement story.

> Written 2026-11-30 under the designer's standing approval: at each design choice the recommended option was taken and is recorded under "Choices taken under standing approval". **Acceptance is the designer's** (`/architecture-decision accept ADR-0008`). Written together with ADR-0005 (tick entry and order) and ADR-0014 (ADR-0001 amendment), TD-ARCHITECTURE condition 2. The tick/physics engine spike that LP-FEASIBILITY concern 2 made a hard gate before this ADR has run (S2, 2026-11-30, PASS).

## Date
2026-11-30

## Last Verified
2026-11-30

## Decision Makers
Designer (project owner), through the standing approval of 2026-11-30 (recommended option at each choice). Drafted with Claude (`/architecture-decision`, normal authoring). Engine-specialist validation (step 5.5) and TD-ADR (step 5.6): **NOT ASSESSED** — the parent session runs them next. Engine facts from `docs/architecture/spikes/2026-11-30-engine-spikes.md` (S2). TD review 2026-11-30: APPROVE WITH CHANGES; changes applied.

## Summary
Session & Authority R9 requires that physics never moves anything the rules read on its own, that the host steps physics inside the Simulation tick, and that players move with a CharacterController on their own client; Player Controller fixes the body, the per-frame steps and the placement rules but leaves the engine calls to "the controller's ADR" (OQ27). This ADR decides that the project runs PhysX in **`SimulationMode.Script`** (set in the project's physics settings), that the host calls `Physics.SyncTransforms()` at the start of each tick and `Physics.Simulate(tick_dt_s)` at its end through ADR-0005's `IWorldStep`, that every peer calls `Physics.SyncTransforms()` once per frame before its local player moves, and that the player is a **`CharacterController` driven once per frame from ADR-0005's `LocalMovement` slot**, placed by disable → set → enable → `SyncTransforms`, with a fixed layer and query-mask convention and no Rigidbody dynamics anywhere.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, PhysX (built-in 3D physics), Windows x64 IL2CPP |
| **Domain** | Physics |
| **Layer** | Foundation (the physics mode is Session & Authority R9, a Foundation rule every Core system's queries depend on; the Player Controller part is Core and is built on it) |
| **Knowledge Risk** | HIGH — Unity 6.3 LTS is after the LLM knowledge cutoff (VERSION.md); architecture.md rates Physics MEDIUM, but the script-mode calls are not in `docs/engine-reference/unity/modules/physics.md` |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `modules/physics.md` (documents `SphereCast` and the `CharacterController` component; nothing on simulation mode, `Simulate`, `SyncTransforms` or `ComputePenetration`), `deprecated-apis.md`, `breaking-changes.md`; `docs/architecture/spikes/2026-11-30-engine-spikes.md` (S2, V7); `docs/architecture/architecture.md` (Engine Knowledge Gap Summary, Physics row; Module Ownership; Required ADRs row 8); ADR-0001, ADR-0004, ADR-0005, ADR-0006, ADR-0007 |
| **Post-Cutoff APIs Used** | **Verified by spike S2 on 6000.3.29f1 (editor Play Mode ×2, Mono dev and release players):** `Physics.simulationMode = SimulationMode.Script` takes effect, and a Rigidbody does not move without `Simulate`; `Physics.Simulate(float)` steps (1 s of gravity over 50 × 0.02) and accepts variable dt; `Physics.SyncTransforms()` is needed before a query sees a collider moved by `transform.position`; `Physics.ComputePenetration` returns direction and distance (two boxes); `CharacterController.Move` works in script mode without any `Simulate`, stops on walls (`CollisionFlags.Sides`), lands (`Below`, `isGrounded`), and is not moved by `Simulate`; **a CharacterController teleported by `transform.position` without `SyncTransforms()` loses the teleport**, and with `SyncTransforms()` first the teleport holds; `Physics.autoSyncTransforms` is **obsolete** in 6.3 (CS0618) and reads false. V7: Edit Mode raycasts need `SyncTransforms()` after a transform move (ran under `FixedUpdate` mode). **Unverified (not in the spike or the engine reference):** `SimulationMode.Script` set in `ProjectSettings/DynamicsManager.asset` rather than from code; `Physics.ComputePenetration` with a `CharacterController` as one of the colliders; `Physics.OverlapCapsule` with `QueryTriggerInteraction.Ignore`; `Physics.SphereCast` ignoring colliders its start sphere overlaps (Player Controller R2); `CharacterController.enableOverlapRecovery`; a teleport by disabling and re-enabling the controller **without** `SyncTransforms()`; the collision flags a second (snap) `Move` returns; `Physics.queriesHitTriggers`; `Time.maximumDeltaTime` (Project Settings "Maximum Allowed Timestep") capping `Time.deltaTime`; trigger callbacks between a CharacterController and a static trigger under script mode; V7 bake raycasts with the project in Script mode; IL2CPP players for all of S2 (S2 ran in Mono players only). |
| **Verification Required** | (1) **Controller spike** (Player Controller OQ27, before the first controller story), in editor Play Mode and an IL2CPP development player: `ComputePenetration(characterController, …)` gives the real capsule's depth into a box and a mesh collider, or the fallback (D5) is used; `SphereCast` from a start sphere already overlapping a collider ignores it (the raised start of R2 is then required, as written); the snap's second `Move` reports `Below`; placement by disable → set → enable → `SyncTransforms()` holds, and disable → set → enable alone (no sync) is recorded either way; a 0.4 m, 60° wedge does not hop the capsule (PC OQ27); centre (0, height ÷ 2, 0) and yaw-on-body / pitch-on-camera-child behave as R2/R6 need; `enableOverlapRecovery` exists and is on. (2) `Time.deltaTime` never exceeds `Time.maximumDeltaTime` and the project's value is ≥ 0.2 s (PC F6, OQ27). (3) S2 repeated in an IL2CPP release player with the mode set in `DynamicsManager.asset`. (4) ADR-0004 V7 repeated with the project's mode at Script. (5) The movement maths, `Move`, the casts and the overlap query fit Player Controller AC46 (≤ 0.05 ms average, ≤ 0.2 ms worst over 600 frames after 60 warm-up frames, development build, ADR-0007 machine). (6) **Triggers in script mode:** a `CharacterController` with no Rigidbody, moved into a static trigger collider on `Volume` (and a kinematic creature capsule on `Creature`, if creatures use volumes), raises `OnTriggerEnter`/`OnTriggerExit` inside `Physics.Simulate` with the project's D4 collision matrix, in editor Play Mode and an IL2CPP development player. If it does not, a kinematic Rigidbody is added to the player (D1 already allows one where a trigger needs it). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (Accepted) — owner-authoritative movement; rules query physics only through `IWorldQuery`. ADR-0005 (Accepted) — the `FrameSync`, `LocalMovement` slots and the tick's `IWorldStep` seam. ADR-0006 (Accepted) — Input's snapshot and the `InteractBlock` ray after look. ADR-0007 (Accepted) — AC46 measured on the reference machine. |
| **Enables** | ADR-0011 (navigation and host world queries: uses this ADR's layers and masks); ADR-0014 (`IWorldQuery`'s host implementation uses this ADR's masks and sync rule); Building's piece colliders and the ghost; Mining's host drill ray; Pack drop points |
| **Blocks** | The Player Controller epic (TR-player-001…004, 009, 013); the Session & Authority physics-step story (TR-session-009); any story that adds a collider, trigger or physics query to a rule |
| **Ordering Note** | ADR-0005 must be Accepted first (this ADR fills its slots). The controller spike (Verification 1) runs before the first controller story, not before acceptance: every item has a fallback in D5. |

## Context

### Problem Statement
Session & Authority R9 sets the rules (no Rigidbody dynamics, `SimulationMode.Script`, sync → queries → rules → `Simulate` in the tick, a frame sync before Player Controller's `Move` on every peer, CharacterController players, NavMesh-query creatures, root motion off) and hands the exact calls and placement to "the ADR-0001 amendment" and the controller's ADR. Player Controller fixes a 12-step frame pipeline (R3), a custom ground check (R2), placement and unstuck rules (R9) and a long-frame clamp (F6), and lists the engine calls it could not verify (OQ27). Architecture.md lists ADR-0008 as must-have before MVP code (Required ADRs row 8: Player Controller is built in Milestone A's first sprint) and LP-FEASIBILITY concern 2 made the tick/physics spike a hard gate before it. The spike has run (S2: PASS, two findings).

### Constraints
- **S&A R9 (binding):** rules read physics only through queries and triggers; the host steps physics only inside the tick, once with `tick_dt_s`; a frame with no tick only syncs; trigger callbacks only queue events; clients never step; no NetworkRigidbody; Presentation-only Rigidbodies (debris) are not used; creatures move by the tick, never by a NavMeshAgent; Animators have root motion off.
- **ADR-0001:** player movement and look are owner-authoritative and never requests; the host trusts the reported position.
- **ADR-0005:** the frame pipeline's `FrameSync` (P3) and `LocalMovement` (P4) slots, and the tick's `IWorldStep.SyncForQueries()` (T0) and `Step(dt)` (T10/H4).
- **Spike S2:** script mode, `Simulate`, `SyncTransforms`, `ComputePenetration` and `CharacterController.Move` verified; a teleport without `SyncTransforms()` is lost; `autoSyncTransforms` is obsolete.
- **ADR-0004 D4:** Player Controller lives in `StarHaul.Presentation`; its maths in doubles, narrowed to `Vector3` at `CharacterController`.

### Requirements
- Movement identical in feel at 30, 60 and 144 fps (PC R3 step 8, F2); a long frame moves at most `max_move_dt` (F6).
- No player-visible physics motion that the rules did not decide (paused frames show the world exactly as it stood, S&A R9).
- Every teleport (arrival, run start, out of bounds, stuck, deep overlap) holds.
- Movement maths, `Move`, the casts and the overlap query ≤ 0.05 ms average / ≤ 0.2 ms worst (PC AC46, ADR-0007).

## Decision

### D1. Physics runs in script mode, set in the project
- `ProjectSettings/DynamicsManager.asset` sets **Simulation Mode = Script**. `PlayerLoopInstaller` (ADR-0005 D1) asserts `Physics.simulationMode == SimulationMode.Script` at `BeforeSceneLoad` and logs an error if not; it never changes the mode at run time (the spike's set-and-restore was a test device).
- `Physics.autoSyncTransforms` is **never** read or set (obsolete in 6.3, S2 finding 2). Every sync is an explicit `Physics.SyncTransforms()`.
- **No Rigidbody dynamics.** No dynamic (non-kinematic) Rigidbody exists in any scene or prefab. A kinematic Rigidbody is allowed only where a trigger needs one. `FixedUpdate`, `OnCollision*` and `Rigidbody.velocity`/`linearVelocity` are not used by game code.
- **One physics scene.** Scenes load with `LocalPhysicsMode.None`; `PhysicsScene.Simulate` per scene is not used.
- `Physics.queriesHitTriggers = false` in the project settings, and every query also passes `QueryTriggerInteraction.Ignore` explicitly.

### D2. Where physics is synced and stepped (fills ADR-0005's slots)

| When | Who | Call | Why |
|---|---|---|---|
| ADR-0005 P3 `FrameSync`, every frame | every peer | `Physics.SyncTransforms()` | Colliders moved by the last tick (creatures) and by the network (remote players) are where the local `Move` sweeps (S&A R9) |
| P4 `LocalMovement`, every frame | owner client | `CharacterController.Move` (D3) | The player's own body; needs no `Simulate` (S2) |
| T0 `IWorldStep.SyncForQueries()`, every tick | host | `Physics.SyncTransforms()` | The tick's queries see this frame's player positions and last tick's creature positions |
| T10 / H4 `IWorldStep.Step(tick_dt_s)`, every tick | host | write creature poses, then `Physics.Simulate((float)tick_dt_s)` | One step per tick; trigger callbacks fire inside it and only queue events for the next tick |

A frame with no tick runs P3 only. Clients never call `Simulate`, so they never get trigger callbacks; Presentation must not rely on them (S&A R9). Creatures are kinematic transforms written by the tick's results (Creature AI owns positions): the Authority writes each creature's pose **once per tick, after T5 and before T10's `Simulate`** (in the `Step` call, ahead of `Physics.Simulate`), so that tick's triggers see the creatures where the tick left them and the next tick's T0 sync sees "creatures moved last tick" (ADR-0005 T0) even when a frame runs several ticks. `IWorldStep` is implemented by `PhysicsWorldStep` in `StarHaul.Authority`.

### D3. The Player Controller's engine shape
- **Components.** The player prefab root holds the `NetworkObject` (ADR-0014), a `CharacterController` and the Player Controller adapter; yaw rotates the root, pitch rotates a camera child at `eye_height` (PC R2, R6). The controller: `height` = `capsule_height`, `radius` = `capsule_radius`, `center` = (0, height ÷ 2, 0), `stepOffset` = `step_offset`, `slopeLimit` = `slope_limit_deg`, `skinWidth` = `skin_width_m`, `minMoveDistance` = 0, overlap recovery on (PC R2, R9). Values come from `tuning.player_controller` (doubles, narrowed to `float` here only).
- **Split.** `PlayerMotor` is plain C# (`StarHaul.Presentation`, no `MonoBehaviour`): PC R3 steps 1–6, 8 and 9's decisions, F1–F6, timers and states, against an `IBodyQueries` seam (`Move`, ground sphere cast, confirming ray, capsule overlap, penetration depth). `CharacterControllerBody` is the thin engine adapter implementing `IBodyQueries`. EditMode tests drive `PlayerMotor` with a fake body.
- **When it runs.** Once per frame from ADR-0005's `LocalMovement` slot (P4), after Input's snapshot (P2) and the frame sync (P3), before targeting (P5). It never runs from its own `Update` and never from `FixedUpdate`. This replaces PC R3's "set with the engine's script execution order" with the pipeline's slot (GDD sync).
- **Frame time.** `dt = min(Time.deltaTime, max_move_dt)` exactly as PC F6 (the engine's scaled frame time, which pause never changes, S&A decision 27). The project's **Maximum Allowed Timestep stays at Unity's default 0.3333 s** (≥ 0.2 s, so F6's clamp acts first; PC OQ27, Verification 2). Mouse look uses the snapshot's raw delta and is never clamped.
- **Queries.** The ground check (PC R2: sphere cast from the raised start, confirming ray), the snap probe and the deep-overlap query use the `PlayerMovement` mask (D4) and `QueryTriggerInteraction.Ignore`. The deep-overlap depth uses `Physics.ComputePenetration` with the `CharacterController` as collider A where Verification 1 shows it works; otherwise D5's fallback.
- **Publishing.** Step 12 writes the view ray, sprinting/moving flags and position report into the local player's published report, which the host reads at ADR-0005 T1 and which ADR-0014 replicates in co-op (PC R7, R8).

### D4. Layers and query masks (the project's convention)

| Layer | What is on it | Collides with the player's controller |
|---|---|---|
| `World` | terrain, rock, boulders, the ship and fixed set pieces (static) | yes |
| `Pieces` | built pieces, stashes, workbenches, the hammer rack (static between changes) | yes |
| `Player` | each player's CharacterController | (other players: yes) |
| `Creature` | creature capsules (kinematic, moved by the tick) | yes (PC R12; Creature AI collider taller than `step_offset`) |
| `Volume` | trigger volumes (exit, gather spots, safe ground markers if any) | no physical contact, but the pair is **enabled** in the matrix so triggers fire (see below) |
| `ViewOnly` | Presentation colliders used by no query (none planned) | no |

| Mask | Layers | Used by |
|---|---|---|
| `Static` | `World` | `IWorldQuery.HasLineOfSight` (Perception's sight ray, Creature AI's line of fire: "static geometry only", S&A R11) |
| `Solid` | `World`, `Pieces` | `IWorldQuery.CastDown`, Pack drop clearance, Mining drop point (ADR-0014) |
| `Drill` | `World`, `Pieces`, `Creature` | Mining's host drill ray (`IWorldQuery.DrillHit`) and the client's prompt ray |
| `PlayerMovement` | `World`, `Pieces`, `Creature` | The ground check, snap probe and deep-overlap query (PC R2, R9) |
| `InteractBlock` | defined by ADR-0006 (terrain, pieces, stashes, workbenches, rack, ship; players and triggers excluded) | Input's shared view ray |

The layer collision matrix allows only the "yes" pairs above, **plus `Player`×`Volume`** (and **`Creature`×`Volume`** if any creature rule uses a volume). The matrix filters trigger events as well as contacts, so a disabled pair would silently suppress D2's trigger callbacks; trigger colliders never block movement, so enabling these pairs adds events only (Verification 6). Layer and mask names are constants in one `PhysicsLayers` class (`StarHaul.Data`, next to `VecBridge`); no code writes a layer number. ADR-0011 may add navigation-only layers; it does not change these.

### D5. Placement (teleports) and the fallbacks
- **Placing the player** (arrival, load, run start, unstuck, out of bounds, kill height, deep overlap — PC R9): disable the `CharacterController`, set the root's position (capsule centre at point + up × (`capsule_height` ÷ 2 + `skin_width_m`)) and facing, enable it, then **`Physics.SyncTransforms()`** before any further `Move` or query (S2 finding 1: a position set without `SyncTransforms()` is lost). Both the toggle (PC R9) and the sync are done; only the sync is spike-verified.
- **Every other transform write a query must see** (a creature step written by the Authority, a piece placed by a request) is followed by the next P3 or T0 sync; nothing queries in between.
- **Fallback if `ComputePenetration` does not accept the CharacterController** (Verification 1): a `CapsuleCollider` child matching the real capsule (full radius), on a dedicated `QueryProxy` layer that collides with nothing and is in no mask, used only as collider A for the penetration call.
- **Fallback if `SphereCast` does not ignore a start overlap:** none needed; PC R2 already raises the start by `skin_width_m`.

### Choices taken under standing approval (recommended option each time)
1. **Script mode set in the project settings** (over setting it from code at boot), asserted at boot.
2. **The player is a CharacterController driven from the pipeline** (over a kinematic Rigidbody with custom sweeps, Alternative 2).
3. **One physics scene, no local physics scenes.**
4. **Engine-free `PlayerMotor` with an `IBodyQueries` seam** for EditMode tests.
5. **The layer and mask table in D4** (LP-FEASIBILITY 5's "layer-mask convention"; navigation layers left to ADR-0011).
6. **Teleport = toggle + `SyncTransforms()`**, both.
7. **Maximum Allowed Timestep left at the default 0.3333 s.**

### Architecture Diagram
```
 Every peer, each frame (ADR-0005 pipeline)
  P2 Input snapshot ──► P3 Physics.SyncTransforms() ──► P4 PlayerMotor.Step(dt = min(Time.deltaTime, max_move_dt))
                                                            │ IBodyQueries (CharacterControllerBody)
                                                            │   Move · SphereCast(ground) · Raycast(confirm)
                                                            │   OverlapCapsule · ComputePenetration   [mask PlayerMovement]
                                                            └► report {feet, yaw, pitch, sprinting, moving}, view ray
 Host only, each tick (0..n per frame)
  T0 IWorldStep.SyncForQueries() = Physics.SyncTransforms()
  T1…T9 rules  ── IWorldQuery (ADR-0014) ── Raycast/… [Static | Solid | Drill]
  T10 IWorldStep.Step(tick_dt) = write creature poses (kinematic, once per tick) → Physics.Simulate(tick_dt)  (triggers → queued events)
  next tick's T0 (same frame or next) and next frame's P3 see the creatures where this tick left them
 Physics.simulationMode = Script (DynamicsManager.asset); autoSyncTransforms never used
```

### Key Interfaces
Names are provisional until the controller story; the shapes are the contract.

```csharp
// StarHaul.Authority — fills ADR-0005's seam
public sealed class PhysicsWorldStep : IWorldStep {
    public void SyncForQueries();            // Physics.SyncTransforms()
    public void Step(double tickDtS);        // write this tick's creature poses, then Physics.Simulate((float)tickDtS)
}

// StarHaul.Presentation — Player Controller
public interface IBodyQueries {              // implemented by CharacterControllerBody; faked in tests
    MoveResult Move(in Vec3d displacement);  // CollisionFlags + position after
    bool GroundCast(in Vec3d start, double radius, double distance, out GroundHit hit); // mask PlayerMovement
    bool ConfirmRay(in Vec3d start, double distance, out Vec3d normal);
    double DeepestPenetration();             // largest real-capsule depth, 0 if none
    void Place(in Vec3d capsuleCentre, double yawDeg);   // toggle + SyncTransforms
}
public sealed class PlayerMotor {            // PC R3 steps, F1–F6, states; no UnityEngine reference
    public PlayerReport Step(in InputSnapshot input, in MotorFlags flags, double dt);
}

// StarHaul.Data
public static class PhysicsLayers { /* layer names and masks of D4, as constants */ }
```

### Implementation Guidelines
- `Physics.simulationMode` **must** be `Script` in `DynamicsManager.asset`; code **must never** change it at run time (tests may, restoring it in `finally`).
- `Physics.autoSyncTransforms` **must never** be used.
- `Physics.Simulate` **must** be called only from `PhysicsWorldStep.Step`, once per tick, on the host; `Physics.SyncTransforms` only from P3, T0 and placement.
- No dynamic Rigidbody, `NetworkRigidbody`, `FixedUpdate`, `OnCollision*` or root-motion Animator **may** exist in game code or prefabs; an EditMode test scans prefabs and scenes for dynamic Rigidbodies and root motion.
- Every placement **must** go through `IBodyQueries.Place`; nothing else **may** write the player root's position.
- Every physics query **must** use a mask from `PhysicsLayers` and `QueryTriggerInteraction.Ignore`; no query **may** use `~0` or a layer number literal.
- Rules **must never** call `Physics.*` directly: they ask `IWorldQuery` (ADR-0014). Only Authority (the `IWorldQuery` implementation, `PhysicsWorldStep`) and Presentation (Player Controller, targeting rays) call the physics API.
- Player Controller **must** run only from the `LocalMovement` slot and **must** use `min(Time.deltaTime, max_move_dt)` for every per-frame step.

## Alternatives Considered

### Alternative 1: Keep `SimulationMode.FixedUpdate` (Unity's default)
- **Description**: Let PhysX step in `FixedUpdate` at the fixed timestep.
- **Pros**: No step code; Unity's default.
- **Cons**: Physics would step on its own clock, during pause and saving, and on clients; S&A R9 forbids it; trigger callbacks would not line up with ticks.
- **Rejection Reason**: Contradicts S&A R9 and the fixed-tick determinism of ADR-0005.

### Alternative 2: A kinematic Rigidbody player with custom sweeps
- **Description**: Move a kinematic capsule with `Rigidbody.SweepTest`/`CapsuleCast` and resolve contacts in our own code.
- **Pros**: Full control over sliding and steps.
- **Cons**: Re-implements step offset, slope limit, sliding along walls and overlap recovery that `CharacterController.Move` already does (S2: walls and landing work in script mode with no `Simulate`); more code for a first first-person game.
- **Rejection Reason**: The CharacterController meets every PC rule; PC R2/R3 were written for it.

### Alternative 3: Local physics scenes per loaded place (`PhysicsScene.Simulate`)
- **Description**: The home and the asteroid each get their own physics scene.
- **Pros**: Isolation if both were ever loaded at once.
- **Cons**: Only one place is loaded at a time (ADR-0014 scene flow); queries would need the scene's `PhysicsScene` everywhere.
- **Rejection Reason**: No benefit at one loaded place; reconsider only if co-op ever loads two places at once.

## Consequences

### Positive
- Nothing moves while paused or saving; the world the rules see is exactly what the tick decided.
- Player Controller's rules are EditMode-testable through `IBodyQueries`; only the adapter needs Play Mode.
- One layer/mask table ends the per-system guessing LP-FEASIBILITY 5 flagged.

### Negative
- Physics-driven effects (debris, ragdolls) are unavailable; Presentation must animate them without Rigidbodies.
- Every transform write that a query must see depends on a sync slot; a missed sync is a silent bug (mitigated by placement going through one method).
- Five engine calls remain to verify before the controller story (Verification 1).

## Risks
- **`ComputePenetration` rejects the CharacterController.** Mitigation: D5's proxy capsule.
- **Toggle-only teleport also loses the position in 6.3.** Mitigation: the sync is always done (D5).
- **A peer's frame sync misses a remote player's network-applied transform** (co-op). Mitigation: where NGO's transform apply lands relative to P3 is determined by ADR-0014 Verification 7; deferred to the co-op ADR.
- **The collision matrix suppresses triggers** (a `Player`×`Volume` pair left off). Mitigation: D4 enables the trigger pairs; Verification 6.
- **Script mode breaks the Edit Mode layout bake** (ADR-0004 V7 ran in `FixedUpdate` mode). Mitigation: Verification 4; the bake already calls `SyncTransforms()`.
- **IL2CPP differs from Mono for S2.** Mitigation: Verification 3.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| session-and-authority.md | R9: `SimulationMode.Script`; SyncTransforms → queries → rules → Simulate; frame sync before `Move` on every peer; no Rigidbody dynamics (TR-session-009) | D1, D2 |
| session-and-authority.md | R11: a static-geometry-only ray, single hit | D4 `Static` mask (used by ADR-0014's `HasLineOfSight`) |
| player-controller.md | R1, R3: owner-client CharacterController in the frame update after Input, before ray consumers (TR-player-001); fixed per-frame pipeline (TR-player-002) | D3 `LocalMovement` slot between P2/P3 and P5 |
| player-controller.md | R2: capsule, step, slope, skin values; custom sphere-cast + ray ground check (TR-player-003) | D3 components and queries; D4 `PlayerMovement` mask |
| player-controller.md | F6, OQ27: dt clamp 0.1 s; maximum timestep ≥ 0.2 s (TR-player-004) | D3 frame time; Verification 2 |
| player-controller.md | R9, OQ27: placement and unstuck; penetration query (TR-player-009) | D5 placement and fallback |
| player-controller.md | AC46: movement maths ≤ 0.05 ms avg, ≤ 0.2 ms worst (TR-player-013) | Verification 5 (budget owned by ADR-0007) |

**GDD sync:** checked 2 referenced GDDs. ⚠️ **GDD SYNC REQUIRED** (not edited here): **player-controller.md** R3 says Player Controller's order is "set with the engine's script execution order"; it is now ADR-0005's `LocalMovement` slot (same order, different mechanism); OQ27 can be closed by reference to this ADR once Verification 1 runs. **session-and-authority.md** R9 says "the exact PlayerLoop placement or execution order is fixed by the ADR-0001 amendment"; it is fixed by ADR-0005 (P3–P7) and this ADR's D2, recorded by ADR-0014. No interface is renamed.

## Performance Implications
- **CPU**: One `SyncTransforms` per frame on every peer, one more and one `Simulate` per tick on the host (30 per second). With no dynamic bodies, `Simulate` cost is broad-phase and triggers only. Player movement within AC46 (Verification 5).
- **Memory**: No change beyond colliders the scenes already need; no per-frame allocation in `PlayerMotor` or the adapter (queries use non-allocating overloads).
- **Load Time**: None.
- **Network**: None here; replication of the report is ADR-0014's.

## Migration Plan
No code exists. On acceptance: set `DynamicsManager.asset` Simulation Mode to Script and `queriesHitTriggers` off, add the D4 layers and collision matrix (one project-settings commit), record OQ27's answers in the controller story and in `docs/engine-reference/unity/modules/physics.md` after Verification 1, update `docs/registry/architecture.yaml` (physics mode, layers, forbidden patterns) with the user's approval, regenerate the control manifest.

## Validation Criteria
- S2's checks pass in an IL2CPP release player with the mode set by the project settings (Verification 3).
- PlayMode: at 30, 60 and 144 fps a 45° wall slide at walk speed moves 2.687 m/s (PC R3 step 8); a 0.4 s hitch moves a sprinting player 0.62 m (F6).
- PlayMode: each placement reason leaves the player at the target after the next `Move`.
- EditMode: no dynamic Rigidbody or root-motion Animator in any prefab or scene; no physics query without a `PhysicsLayers` mask.
- A paused frame's screenshot equals the previous frame's for every rule-driven object (S&A R9).

## Related
- ADR-0005 (Accepted) — the slots and `IWorldStep` this ADR fills
- ADR-0014 (Accepted 2026-11-30) — `IWorldQuery`, which uses D4's masks; NetworkTransform apply order for co-op (its Verification 7; deferred to the co-op ADR)
- ADR-0006 (Accepted) — `InteractBlock` and the shared view ray after look
- ADR-0011 (planned) — navigation; adds nav-only layers if needed
- `docs/architecture/spikes/2026-11-30-engine-spikes.md` — S2, V7
- `design/gdd/session-and-authority.md` R9, R11; `design/gdd/player-controller.md` R1–R3, R7–R10, F6, OQ17, OQ27
