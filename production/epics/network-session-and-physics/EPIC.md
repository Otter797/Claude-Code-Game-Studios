# Epic: Network Session & Physics

> **Layer**: Foundation
> **GDD**: design/gdd/session-and-authority.md
> **Architecture Module**: NGO session, `playerId` binding, `IWorldQuery` implementation, replication and physics mode (Foundation infrastructure, no GDD of its own)
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories network-session-and-physics`
> **Manifest Version**: 2026-12-05
> **Milestone**: A

## Overview

Every Star Haul build is a host-authoritative Netcode for GameObjects (NGO) session; solo play is a real one-player host on `SinglePlayerTransport`, with no offline path. This epic implements that networking layer and the physics mode the Simulation runs on. It is one of three epics split out of the Session & Authority module; the others are `tick-and-determinism` and `session-and-authority`.

Scope:
1. **NGO host and transport.** `ISessionHost.StartSolo()` starts the NGO host (guarded until the catalog is Ready); `SessionLink`, the quit bridge (`wantsToQuit`, `NetworkManager.Shutdown`, re-entry guard, ADR-0014 D7) and the `Shutdown()` then `StartHost()` return to the main menu. Only `SessionLink` and the player are networked objects; the RPC handlers only enqueue into `session-and-authority`'s request queue, so a remote client and the local caller reach the same method (GDD AC 21).
2. **`playerId` binding.** The Simulation-owned `playerId` is bound to the connection by the host and never taken from the NGO client id (R2); no snapshot field holds a client id.
3. **`IWorldQuery` implementation.** `HostWorldQuery` in `StarHaul.Authority` is the single implementation (ADR-0014 D8), declared in Simulation. Its navigation members use the static `NavMesh` path and sample queries on the host, with no `NavMeshAgent` and root motion off (ADR-0011).
4. **Replication.** Everything except `SessionLink` and the player is published as data (ADR-0014 D4): change lists stamped with the model revision, chunked full state on request, applied by `PublishedStateMirror` on the client side. The revision streams themselves belong to `session-and-authority`.
5. **Physics mode (ADR-0008 Foundation part).** PhysX in `SimulationMode.Script`, `Physics.SyncTransforms()` at the start of each tick and `Physics.Simulate(tick_dt_s)` at its end through `IWorldStep`, with no Rigidbody dynamics. The frame order is receive, frame `SyncTransforms`, `Move` and report, then the tick; trigger contacts during `Simulate` queue events for the next tick. The Player Controller part of ADR-0008 belongs to the Core epic for that system.

Engine risk is HIGH (ADR-0001, 0014, 0008 HIGH; ADR-0011 MEDIUM). NGO 2.14.0 is after the model's cutoff and the engine reference has nothing on NGO 2.x. Spikes passed (2026-11-30): S2 Script-mode physics (PASS, two findings), S4 `wantsToQuit` (PASS, Mono Windows player), S5 NGO `[Rpc(SendTo.Server)]` and `SinglePlayerTransport` (PASS). Open items that stories must run first: ADR-0014 network spike items 1 to 6 before the first networked story (host-local RPC delivery, ordered result and change-list RPCs, 256 KB chunked full state, `NetworkSceneManager.LoadScene(Single)` keeping DDOL roots and the player, `Shutdown()` then `StartHost()` within one Play Mode session, `NetworkConfig.TickRate`), item 7 (NetworkTransform apply order) before co-op Tier 2a, item 8 (`OnApplicationPause` on minimise in an exclusive-fullscreen IL2CPP player); ADR-0001 Verification 1 (no socket, no firewall prompt, no perceptible start-up cost) and 4 (record the NGO version and facts in `docs/engine-reference/unity/modules/networking.md`); ADR-0008 Verification items 2 to 4 (maximumDeltaTime, S2 in an IL2CPP release player, the layout bake in Script mode). Co-op is not shipped in the MVP, but a two-instance smoke test on one machine (GDD AC 61, a spike) is part of the definition of done (ADR-0001).

Build order: `game-data-and-tuning`, `tick-and-determinism`, `persistence-store`, `session-and-authority`, then this epic. It is last of the three because its RPC handlers enqueue into the request queue, `HostWorldQuery` is built by the session from the Simulation it assembles, and `IWorldStep` is a slot in the tick that `tick-and-determinism` owns. The session's rules are plain C# tested against fakes (GDD acceptance criteria), so they do not wait for NGO. At runtime the order differs (architecture.md section 5 step 6 starts the host before step 7 builds the Simulation), which this epic honours through the guard on `StartSolo`. Co-op epics and every presentation that reads published state build on it. The `StarHaul.Authority` assembly may reference Core, Simulation, Data, Persistence and NGO (ADR-0004 D4).

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0001 | Host-authoritative co-op on NGO; solo is a real one-player host; rules in plain C# apart from networking and presentation | HIGH |
| ADR-0014 | Amends ADR-0001: only `SessionLink` and the player are networked objects, all else published as data; scene flow under the host; single owner of `IWorldQuery`; quit bridge | HIGH |
| ADR-0008 | PhysX in `SimulationMode.Script`; `SyncTransforms` and `Simulate` inside the tick via `IWorldStep`; Player Controller part is for the Player Controller epic | HIGH |
| ADR-0011 | Creatures path on static `NavMesh` queries on the host, no `NavMeshAgent`; `IWorldQuery` navigation members behind `HostWorldQuery` | MEDIUM |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-session-001 | Solo = NGO host on single-player transport; no offline path (R1) | ADR-0001 ✅ |
| TR-session-002 | Simulation-owned `playerId`, never NGO client id (R2, R3) | ADR-0001 ✅ |
| TR-session-009 | `SimulationMode.Script`; SyncTransforms → queries → rules → Simulate; no Rigidbody dynamics (R9) | ADR-0008 ✅ |
| TR-session-010 | Static NavMesh path/sample queries on the host; no NavMeshAgent is used; root motion off (R9) | ADR-0014 D8 (shape); ADR-0011 D1, D3 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/session-and-authority.md assigned to this epic verified (6 ACs: 8, 15c, 21, 29, 61, 76). The other 75 are split between `session-and-authority` and `tick-and-determinism`
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)
