# ADR-0014: Amendment to ADR-0001 — Tick Entry, Scene Flow, Replication, and the Single Owner of `IWorldQuery`

## Status
Accepted

> **Accepted 2026-11-30 by the designer** (`/architecture-decision accept ADR-0014`), after the technical director's review (APPROVE WITH CHANGES). Network spike items 1–6 run before the first networked story.

> Written 2026-11-30 under the designer's standing approval: at each design choice the recommended option was taken and is recorded under "Choices taken under standing approval". **Acceptance is the designer's** (`/architecture-decision accept ADR-0014`). It amends ADR-0001 (Accepted) by a new ADR, as ADR-0013 amends ADR-0003; ADR-0001's decision text is not edited. Written together with ADR-0005 and ADR-0008 (TD-ARCHITECTURE condition 2); it is the one owner of `IWorldQuery` (TD-ARCHITECTURE condition 4).

> **Amendment 2026-12-03** (designer approved; architecture review r2, `architecture-review-2026-12-01-r2.md`, TR-hunter-007). Status stays Accepted. D4's published run events gain **`HunterRose{level}`**: the Simulation raises it in the change list on each hunter rise (Hunter Escalation R3), carrying the new threat level. ADR-0012 D4 (the fill dim step) and the Run HUD rise notice (ADR-0009 D7) consume it. The continuous "hunter rise progress" value is unchanged; the event marks the rise itself, reliable and ordered like the other run events.

## Date
2026-11-30

## Last Verified
2026-11-30

## Decision Makers
Designer (project owner), through the standing approval of 2026-11-30 (recommended option at each choice), and decision 6 of 2026-11-30 (Netcode for GameObjects from day one; ADR-0001 stands; no in-process solo host). Drafted with Claude (`/architecture-decision`, normal authoring). Engine-specialist validation (step 5.5) and TD-ADR (step 5.6): **NOT ASSESSED** — the parent session runs them next. Netcode facts are from the installed package, NGO **2.14.0**, as exercised by the engine spike of 2026-11-30 (S1, S4, S5), not from the 3.2 manual ADR-0001 cited. TD review 2026-11-30: APPROVE WITH CHANGES; changes applied.

## Summary
ADR-0001 deferred three choices "to the first gameplay story" and required that they be recorded as an amendment (where the Simulation is ticked from, whether seams are networked objects, how the home-to-run scene change runs under a host), and its `IWorldQuery` sketch no longer matches what Perception, Creature AI, Mining, Pack and Hunter Escalation ask of it. This ADR amends ADR-0001 against the installed NGO 2.14.0: the Simulation is ticked from the host's **frame update through ADR-0005's PlayerLoop entry** (after NGO's `EarlyUpdate` receive; never `FixedUpdate` or the network tick); only two prefabs are networked objects (a `SessionLink` and the player), and **everything else — pieces, seams, creatures, containers — is published as data** (change lists stamped with the model revision, chunked full state on request, per-frame continuous values), read by every peer's Presentation, the host's own included, through one mirror; **scenes change by the host's `NetworkSceneManager.LoadScene(…, Single)`**; and **`IWorldQuery` is owned here**, with seven fact-only members (`HeardNoise` and `PathDistance` retired) that ADR-0011 implements for navigation but may not reshape.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, C#, **Netcode for GameObjects 2.14.0** (installed, with Unity Transport), Windows x64 IL2CPP |
| **Domain** | Networking |
| **Layer** | Foundation (architecture.md layer map: Session & Authority) |
| **Knowledge Risk** | HIGH — Unity 6.3 LTS and NGO 2.x are after the LLM knowledge cutoff (VERSION.md); `docs/engine-reference/unity/modules/networking.md` shows only the older `[ServerRpc]`/`[ClientRpc]` and has nothing on NGO 2.x |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `modules/networking.md`, `modules/navigation.md`, `deprecated-apis.md`; `docs/architecture/spikes/2026-11-30-engine-spikes.md` (S1, S3/V2, S4, S5); `docs/architecture/architecture.md` (ADR Audit row ADR-0001, Module Ownership, API Boundaries `IWorldQuery`, Data Flow 1/3/5, Required ADRs row 3, LP-FEASIBILITY 5); ADR-0001, ADR-0003, ADR-0004, ADR-0005, ADR-0008, ADR-0013 |
| **Post-Cutoff APIs Used** | **Verified on NGO 2.14.0 / 6000.3.29f1 by the spike:** NGO's receive is `NetworkUpdateLoop+NetworkEarlyUpdate` in `EarlyUpdate` (S1); `[Rpc(SendTo.Server)] void XRpc(…, RpcParams rpcParams = default)` compiles through NGO's ILPP and runs **synchronously inside the call** on the host, sender id 0 (S5); `Unity.Netcode.Transports.SinglePlayer.SinglePlayerTransport` exists, host only, in-memory static queue, no socket in its source (S5); `NetworkManager.StartHost()` → true, `IsHost`/`IsServer` true, 37–40 ms in Mono players, 1.8 ms on a second editor Play Mode entry (S5); a registered network prefab spawns, a runtime-created `NetworkObject` is refused (`GlobalObjectIdHash` 0) (S5); `Shutdown()` → `IsListening` false (S5); `Application.wantsToQuit` delays and cancels a quit (S4); additive bootstrap, `DontDestroyOnLoad`, `SetActiveScene` (S3/V2). **Unverified on 2.14.0** (each a Verification item): `[Rpc(SendTo.ClientsAndHost)]`/`SendTo.SpecifiedInParams` and whether a host-targeted RPC runs locally and synchronously; RPC default delivery being reliable and ordered across RPCs of one object; `NetworkDelivery.ReliableFragmentedSequenced` / `UnreliableSequenced` (or RPC delivery attributes) for large and continuous messages; `NetworkManager.SceneManager.LoadScene(name, LoadSceneMode.Single)`, its `SceneEventProgressStatus` return and `OnLoadEventCompleted`; `NetworkObject.DestroyWithScene` and the player object surviving a Single load; `NetworkManager.ShutdownInProgress` and `OnServerStopped`; `NetworkConfig.TickRate`; `NetworkTransform`'s owner-authority setting in 2.x and the PlayerLoop stage where it applies received state; NGO's generated `DefaultNetworkPrefabs.asset` setting; `OnApplicationPause(true)` for a minimised exclusive-fullscreen window with Run In Background on (S&A R9, OQ1). |
| **Verification Required** | **Network spike, before the first networked story** (ADR-0001's guideline), in the editor and an IL2CPP development player: (1) a `[Rpc(SendTo.ClientsAndHost)]` (or `SpecifiedInParams` to the host's id) called on the host runs on the host before the call returns; (2) a result RPC and a change-list RPC sent in that order from one `SessionLink` arrive in that order on a remote client (two-instance smoke test, real transport); (3) a 256 KB full state crosses in fragments or chunks with the chosen delivery; (4) `NetworkSceneManager.LoadScene(Single)` from the host loads a place scene, keeps the DDOL bootstrap roots and the player object, raises a completion signal, and reports a missing scene as a failed start; the "skipping duplicate scene path entry" log seen in S5 is explained; (5) `Shutdown()` then `StartHost()` again **within one Play Mode session** (quit to menu, Play) succeeds, and the shutdown completion condition used in D7 becomes true within 2 s; (6) `NetworkConfig.TickRate` can be set to `tick_rate_hz`; (7) co-op only, before Tier 2a: where NetworkTransform applies a remote owner's state relative to ADR-0005's P3, and whether owner authority is a `NetworkTransform` setting in 2.14.0; (8) `OnApplicationPause(true)` on minimising an exclusive-fullscreen IL2CPP player (S&A OQ1). The installed version and every fact above **must** be recorded in `docs/engine-reference/unity/modules/networking.md` (ADR-0001 Verification 4). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (Accepted) — the ADR this amends. ADR-0005 (Accepted) — the PlayerLoop entry and frame pipeline this ADR records as ADR-0001's tick source. ADR-0008 (Accepted) — the physics layers and masks `IWorldQuery`'s host implementation uses. ADR-0003 (Accepted) — pieces as data; run sequences; quit drain. ADR-0004 (Accepted) — assemblies (`IWorldQuery` in `StarHaul.Simulation`, implementation in `StarHaul.Authority`), bootstrap scene at index 0, `Vec3d`. |
| **Enables** | ADR-0011 (asteroid navigation and host world queries: implements `TryPath`, `HasPathTo`, `SampleNav` and fills `AgentKind`, `PathBuffer` capacity and the path-request cadence, referencing this interface); the co-op ADR (wire byte layout, join, chunk tuning, remote position tolerance, S&A OQ7) |
| **Blocks** | The Session & Authority stories for `ISessionHost`, the request path, publishing and full-state resync, quit/shutdown, and the home-to-run scene change; Building's view stories (they read the published model); Pack's client copy (TR-pack-009); every story that implements or calls `IWorldQuery` (Perception sight, Creature AI line of fire and paths, Mining's host drill ray and drop point, Pack drop point, Hunter rise points, Run Flow recovery refusal) |
| **Ordering Note** | ADR-0005 is Accepted first (D1 refers to its entry). The network spike (Verification 1–6) runs before the first networked story, not before acceptance; item 7 runs before Tier 2a. It amends ADR-0001 without replacing it: ADR-0001 stays Accepted and in force except for the clauses listed under "What this changes in ADR-0001". |

## Context

### Problem Statement
ADR-0001 left three answers for "the first gameplay story" and said they "must be recorded as an amendment to this ADR". Since then the Session & Authority GDD fixed the tick's arithmetic and frame order and asked the amendment to choose the entry and verify the package (S&A R6, R9, R13, OQ1); Building (OQ2) and Ore & Item Economy (OQ11) need the home and containers replicated as data; Player Controller (OQ5) lists co-op items for the amendment; and five GDDs now need more of `IWorldQuery` than ADR-0001's four members, with LP-FEASIBILITY 5 listing its types (`PathBuffer`, `AgentKind`, `DrillHitResult`, the layer-mask convention) as undefined. TD-ARCHITECTURE condition 4 makes this amendment the single owner of `IWorldQuery`, with ADR-0011 referencing it. ADR-0001 read the NGO 3.2.1 manual; the installed package is **2.14.0**, and the spike checked the APIs this ADR leans on (S5).

### Constraints
- **ADR-0001 (stands):** host-authoritative; solo is a one-player host on `SinglePlayerTransport`; no offline rule path; the Simulation never references Netcode; only `ISessionHost`'s implementation touches `NetworkManager`; `[Rpc(...)]` attribute form only; rules ask facts through `IWorldQuery`.
- **ADR-0003:** built pieces are data, never one networked object each; run sequences are plain C# on the Authority side.
- **S&A R3, R4, R8:** one request envelope `{playerId, intent, args, seq:u32}` on a reliable ordered channel; handlers only enqueue; exactly one result per request, on the same ordered channel as the change list it produced; full state on a gap or scene load, possibly in chunks; continuous values stamped by tick, never buffered.
- **S&A R12, R13:** the waiting state lasts until the scene load reports complete; a failed load is retried or cancels the launch; every path to Off calls `NetworkManager.Shutdown()` and waits for completion, logging an anomaly after 2 s.
- **Spike S5:** spawnables must be registered prefab assets; the host's own server RPC runs synchronously.
- **Designer decision 6 (2026-11-30):** NGO from day one; no in-process solo host.

### Requirements
- Solo exercises the same request and state paths co-op uses (ADR-0001), at no perceptible cost (StartHost ~40 ms, S5).
- A late joiner (Tier 2a) can be brought up to date from a full state without a NetworkObject per piece, seam or creature.
- One `IWorldQuery` definition, fact-only, zero allocation on the hot members, fakeable in EditMode.

## Decision

### D1. Tick entry (ADR-0001 deferred choice 3)
The Simulation is ticked from the **host's frame update**, through the single PlayerLoop system `StarHaulFrame` at the head of `Update` that ADR-0005 D1 defines; it runs after NGO's receive (`NetworkEarlyUpdate`, `EarlyUpdate`, spike S1). It is **never** ticked from `FixedUpdate` or from Netcode's network tick, and never reads Netcode's network time. `IRunSimulation.Tick(dt)` in ADR-0001 is replaced by ADR-0005's `TickSequencer.RunTick(in TickContext)`, which takes no frame `dt` (fixed ticks). Netcode's own tick rate (`NetworkConfig.TickRate`) is set to `tick_rate_hz` (30) so owner position reports arrive at the Simulation's cadence (PC R8, OQ5 c); it drives transport cadence only.

### D2. Networked objects: two prefabs
- **`SessionLink`** — one per session, spawned by the host after `StartHost()`, owned by the server. It carries every RPC of D3–D5. It is the only object Session & Authority's Authority code uses to talk to clients.
- **`Player`** — one per player, spawned by the host for each connection (solo: the host's own), owned by that player's client. It carries the `CharacterController` and Player Controller (ADR-0008), and the owner's movement report. The **report** — position, yaw, pitch and the sprinting/moving flags — is one owner-writable network variable (a single `INetworkSerializable` struct, written once per frame at P4 by the owner; PC OQ5 c). If the co-op ADR needs a different cadence or delivery, an owner-to-server RPC carrying the same struct replaces the variable; either way the host's T1 (ADR-0005) reads **that report's latest received value**, never `NetworkTransform`'s interpolated transform (S&A R3). An owner-authoritative `NetworkTransform` also replicates position and yaw, **for remote Presentation only** (smooth display of other players); the Simulation never reads it. On the host's own player (solo) the report is written and read locally.
- **Likely one-frame lag (co-op).** Owner-authority sends (the report variable and `NetworkTransform`) are sampled at NGO's network tick, which runs in NGO's own PlayerLoop stages, not inside ADR-0005's pipeline; a value written at P4 is likely sent on the next frame's NGO tick, so the host sees a remote player's report about one frame later than the owner moved. This is accepted (position is owner-authoritative and the host trusts it, ADR-0001); the co-op ADR records the measured lag with Verification 7.
- **Nothing else is a `NetworkObject`**: not pieces (ADR-0003), not seams (answering ADR-0001's deferred choice 1: seams are one replicated collection), not creatures, loose units, stashes or containers. They are published data (D4).
- Both prefabs are listed in **one project-owned network prefab list asset** (`StarHaul/Assets/Network/NetworkPrefabs.asset`) assigned to the `NetworkManager`; an EditMode test fails if any prefab with a `NetworkObject` is missing from it or any other prefab holds a `NetworkObject`. The spike's generated `DefaultNetworkPrefabs.asset` is deleted with the spikes.
- The `NetworkManager` lives in the bootstrap scene (DDOL, ADR-0004 D2), with no transport chosen until `ISessionHost.StartSolo()` assigns `SinglePlayerTransport` (solo) or Unity Transport (two-instance smoke test, later co-op) and calls `StartHost()`.

### D3. The request path
- Clients send every intent through **`SessionLink.SubmitRpc`**, declared `[Rpc(SendTo.Server)]` and taking the S&A envelope as an `INetworkSerializable` struct `(ushort intent, uint seq, args bytes)` plus `RpcParams`. On the host the handler binds `playerId` from `rpcParams.Receive.SenderClientId` through the session's connection→player map (S&A R3: an id the client sends is ignored; unknown connection → Unknown player) and **only enqueues** (S&A R4).
- The host's own player uses the same RPC; it runs synchronously inside the call (S5), so a request raised in ADR-0005's `Targeting` slot (P5) is in the queue before that frame's `Drain` (P6).
- Live tuning changes and the full-state ask are not intents (S&A R3, R4): the first is a host-local call into the queue; the second is `SessionLink.AskFullStateRpc` (`SendTo.Server`), which skips the sequence checks.

### D4. Replication of the data models (ADR-0001 deferred choice 1; S&A R8; Building OQ2; Economy OQ11)
Presentation on **every** peer, the host's own included, reads game state only from a `PublishedStateMirror` (`StarHaul.Authority`, read API for Presentation) fed by three message kinds from `SessionLink`. The host does not let its own views read the Simulation's objects directly: its mirror is fed by the same messages, delivered locally (Verification 1), so solo exercises the wire path every frame.

| Kind | Content | Stamp | Delivery | When |
|---|---|---|---|---|
| **Result** | the one result for a request: seq, accepted/refused, reason, model revision | seq | reliable, ordered, same channel as change lists | P6, per handled request, to the requester only |
| **Change list** | discrete changes in publish order: pieces (ADR-0003 home model), seams (id, stage), containers (pack, stashes, `salvage`; slot ops), loose units, run events (`Damaged`, `Died`, `Woke`, `Stirred`, `HunterRose{level}` (added 2026-12-03), "use ended", run end), `StormReport`s, catalog revision | model revision | reliable, ordered | P8, once per frame with changes, to every client |
| **Continuous** | latest per-tick values: oxygen and hp per player, creature position/facing/state/`stir_step`, hunter rise progress | last tick index | unreliable, sequenced (latest wins; a gap never asks for full state) | P8, once per frame in which a tick ran |

**Full state.** On an ask (a revision gap, a scene load, a join), the host builds the full state at drain time, stamped with model and catalog revision, and sends it as numbered chunks of at most `full_state_chunk_bytes` (a co-op tuning knob added to `tuning.session_and_authority` by the co-op ADR; MVP default 32 KB) on the reliable ordered channel; the mirror buffers change lists until the last chunk arrives, then applies the rest above the stamp (S&A R4). Continuous values appear in it as their latest values only.

**Encoding.** MVP messages are `INetworkSerializable` structs written with NGO's buffer writer. The byte layout, its versioning and join-time compatibility are the co-op ADR's before Tier 2a (S&A R3); nothing in the save or the catalog depends on them.

**Pack and per-player state.** Each player's pack and tools are published containers in the change list; every client keeps its own copy in the mirror (TR-pack-009). A remote client sees other players' containers only as Building/Stash rules allow (co-op ADR).

### D5. Scene flow under the host (ADR-0001 deferred choice 2; S&A R12, TR-session-015)
- NGO scene management is **on**. Only the host loads place scenes, with `NetworkManager.SceneManager.LoadScene(path, LoadSceneMode.Single)`; clients follow NGO's scene events. Nothing else calls `SceneManager.LoadScene*` once a session exists (the bootstrap's additive load in ADR-0004 D2 happens before any session).
- The bootstrap roots (NetworkManager, catalog, session, Input) are `DontDestroyOnLoad` (ADR-0004 D2, S3/V2) and survive every Single load. The `Player` object is spawned once per session, **not destroyed with a scene**, and kept across loads; while no place is loaded its body is Inactive (PC R10) and on completion the new place places it (PC R9, ADR-0008 D5).
- **Completion.** S&A leaves Launching Run / Ending Run (and Resolving → At Home at start-up) when NGO reports the load event completed for every client in the session (solo: the host). A `LoadScene` that does not start, or a completion that names a client that failed, is a failed load: S&A R12 cancels the launch or retries (F3).
- Place scenes are in the build profile's scene list after `Bootstrap` at index 0 (ADR-0004 D2).
- Every peer's `PublishedStateMirror` asks for the full state after each scene load (S&A R4), so views are rebuilt from data, never from scene contents (ADR-0003 D1/D7).

### D6. Starting the session (start-up order 6–8)
`ISessionHost.StartSolo()` (guarded until the catalog is Ready, ADR-0004 D2): assign `SinglePlayerTransport`, `StartHost()`, spawn `SessionLink` and the host's `Player`, then S&A builds the Simulation (R11) and goes to Loading. A `StartHost()` that returns false is S&A's "could not start" Refused screen. The ~40 ms `StartHost` (S5) is inside the start-up load and is not shown.

### D7. Quitting and shutdown (S&A R13, TR-session-016)
- **This ADR owns the quit bridge**; ADR-0015 D8 (the save store's quit and Play Mode exit) points here and defines no bridge of its own. A bridge MonoBehaviour in the bootstrap scene registers `Application.wantsToQuit` (S4 verified), `OnApplicationFocus` and `OnApplicationPause`, and forwards them to the plain C# Authority. The quit handler returns false until the drain and shutdown are done, then the Authority calls `Application.Quit()` and the handler returns true (re-entry guarded); in the editor it ends Play Mode instead.
- After the drain, every path to Off calls `ISessionHost.Stop()` → `NetworkManager.Shutdown()` and polls, in ADR-0005's `FrameClock` slot, until **`ShutdownInProgress` is false and `IsListening` is false** (the latter verified by S5; the former is Verification 5). The 2 s shutdown bound **starts when `Shutdown()` is called, i.e. after the drain** (at worst after `waited_write_timeout_s` and `quit_drain_timeout_s` have run out, ADR-0015 D8), so the worst-case quit is the drain bounds plus 2 s. After those 2 s of real time it is logged as an anomaly; to the main menu, Play stays held; to the desktop, the application quits anyway (S&A R13).
- The `NetworkManager` object survives shutdown (DDOL) and is reused by the next `StartSolo()`; its static state is reset at `SubsystemRegistration` like every other static (S3/V1).

### D8. `IWorldQuery` — owned by this ADR
`IWorldQuery` is declared in `StarHaul.Simulation` (the Simulation owns its questions, ADR-0001) and implemented on the host only by `HostWorldQuery` in `StarHaul.Authority`, built by Session & Authority at R11 and passed by constructor to each Simulation system that needs it. It answers **facts only**: no member returns a decision, a reason code or a tuning-dependent threshold. Every member is called only inside the tick, after ADR-0005 T0's sync, uses one of ADR-0008's masks, ignores triggers, and allocates nothing.

```csharp
// StarHaul.Simulation — the single definition (TD-ARCHITECTURE condition 4)
public interface IWorldQuery {
    // Static geometry only (ADR-0008 mask Static: rock, boulders, terrain; never players, creatures or pieces).
    // True when the segment from→to hits nothing. Perception sight (eye → chest), Creature AI line of fire.
    bool HasLineOfSight(in Vec3d from, in Vec3d to);

    // First hit along the ray within range (mask Drill), classified. Mining's host drill ray (Mining R2–R3).
    DrillHitResult DrillHit(in Vec3d origin, in Vec3d direction, double range);

    // First hit straight down (mask Solid). Mining R7 drop point; Pack drop point.
    bool CastDown(in Vec3d from, double maxDistance, out Vec3d hitPoint, out Vec3d hitNormal);

    // First solid hit on the segment from→to (mask Solid), for "the nearest open ground between
    // the player and the drop point" (Pack, dropping edge case).
    bool FirstSolidHit(in Vec3d from, in Vec3d to, out Vec3d hitPoint);

    // Navigation (implemented by ADR-0011; shape fixed here). Safe ground is excluded for creature agents.
    bool TryPath(in Vec3d from, in Vec3d to, AgentKind agent, PathBuffer into);   // false: no complete path or buffer too small
    bool HasPathTo(in Vec3d from, in Vec3d to, AgentKind agent);                  // Creature AI R8, Run Flow R11
    bool SampleNav(in Vec3d point, double maxDistance, AgentKind agent, out Vec3d onNav); // roam and rise points
}

public enum DrillHitKind : byte { None, Rock, Seam, Creature, Piece }
public readonly struct DrillHitResult {          // value type, no allocation
    public readonly DrillHitKind Kind; public readonly long TargetId;   // seam or creature id; 0 for Rock/None
    public readonly Vec3d Point; public readonly double Distance;
}
public readonly struct AgentKind { public readonly byte Value; }     // values defined by ADR-0011 from the catalog
public sealed class PathBuffer {                 // caller-owned, preallocated, reused
    public PathBuffer(int capacity);             // capacity from limits (ADR-0011)
    public int Count { get; } public Vec3d this[int i] { get; }
}
```

- **Retired from ADR-0001's sketch:** `HeardNoise(listener, source, loudness)` (Perception hears by straight 3D distance through rock, its R1/R12, with no query) and `PathDistance(from, to)` (replaced by `TryPath`/`HasPathTo`).
- **Ids from hits.** Colliders that a rule identifies (seams, creatures, pieces) carry an id component registered with `HostWorldQuery` in a map from collider to Simulation id at spawn/build time; a hit is resolved through the map, never by `GetComponent` per hit. The map's key type is the engine's collider identity (instance id today; ADR-0006 records the 6.4+ `EntityId` change for the same purpose).
- **Implementation split.** The ray members are implemented with `Physics` queries in this ADR's scope; the navigation members are ADR-0011's (scene-loaded NavMesh or baked data, path-request cadence for 26 creatures, LP-FEASIBILITY 4). ADR-0011 implements and budgets them; **changing a member's signature or meaning requires amending this ADR**.
- **Tests** use `FakeWorldQuery` (EditMode), as ADR-0001 required.

### What this changes in ADR-0001

ADR-0001 remains Accepted. The clauses below are amended; everything else stands.

| ADR-0001 | Amended by this ADR |
|---|---|
| Engine Compatibility, Post-Cutoff APIs: NGO read from the 3.2.1 manual; "the version that actually resolves in this project is NOT ASSESSED" | The installed version is **2.14.0**; the APIs this design uses are listed in this ADR's Post-Cutoff row, verified or marked unverified. ADR-0001's guideline to record them in `modules/networking.md` stands |
| Decision, deferred: "whether the Simulation is ticked from the host's frame update, fixed update or the network tick" | Frame update, through ADR-0005's PlayerLoop entry after NGO's `EarlyUpdate` receive (D1) |
| Decision, deferred: "whether each ore seam is its own networked object or seams are one replicated collection" | One replicated collection in the published data; no networked object per seam, piece, creature or container (D2, D4) |
| Decision, deferred: "how the home-to-run scene change is driven under a host" | The host's `NetworkSceneManager.LoadScene(…, Single)`; DDOL bootstrap; player kept; completion by NGO's load-completed event (D5) |
| Key Interfaces, `IRunSimulation`: `TryMine(playerId, seamId, dt)`, `TryPickUp(…)`, `Tick(dt)` | Player intents are requests through Session & Authority's queue to each owner's `Try…` (S&A R3–R4); the tick is `TickSequencer.RunTick(in TickContext)` with no frame `dt` (ADR-0005) |
| Key Interfaces, `IWorldQuery`: `HasLineOfSight`, `HeardNoise`, `PathDistance`, `DrillHit` | The seven members in D8; `HeardNoise` and `PathDistance` retired; **this ADR is its one owner** |
| Key Interfaces, request path: "a client-to-host call per player intent" | One `[Rpc(SendTo.Server)]` on `SessionLink` carrying the S&A envelope; the host binds `playerId` (D3) |
| Key Interfaces, state path: "replicated values or host-to-client events" | Results, change lists (model revision), continuous values (tick) and chunked full state, read through one mirror on every peer (D4) |
| Verification Required (1) solo host: no socket, no firewall prompt, no perceptible start-up | Partly met by S5: in-memory transport with no socket in its source; `StartHost` 37–40 ms in players. The absence of a firewall prompt was observed but not tested deliberately |
| Verification Required (5) stop and start again without a domain reload | Partly met by S5 (a second Play Mode entry starts in 1.8 ms; `Shutdown` → `IsListening` false); stop-and-start within one Play Mode session is this ADR's Verification 5 |

It supersedes no ADR. ADR-0011 (planned) references D8 rather than defining its own world-query interface.

### Choices taken under standing approval (recommended option each time)
1. **Two networked prefabs; everything else as data** (over NetworkObjects per seam or creature, Alternative 1).
2. **The host's own views read through the same mirror and messages** (over reading the Simulation in-process on the host, Alternative 2).
3. **NGO scene management, Single loads by the host** (over each peer loading its own scenes on an RPC, Alternative 3).
4. **The player object is kept across loads** (PC OQ5 b, first option).
5. **`IWorldQuery` gains `CastDown`, `FirstSolidHit`, `TryPath`, `HasPathTo`, `SampleNav`; loses `HeardNoise`, `PathDistance`.**
6. **Shutdown complete = `ShutdownInProgress` false and `IsListening` false**, polled per frame.
7. **`NetworkConfig.TickRate` = `tick_rate_hz`.**

### Architecture Diagram
```
 Bootstrap (DDOL): NetworkManager[SinglePlayerTransport | UTP] · Session (Authority) · Catalog · Input · PublishedStateMirror
                                   │ spawns (registered prefabs only)
                    ┌──────────────┴──────────────┐
               SessionLink (server-owned)      Player × n (owner: its client)
                    │                             report variable {pos, yaw, pitch, flags} → host T1
                    │                             NetworkTransform (owner auth) → remote views only
  client ── SubmitRpc [SendTo.Server] ──► host handler → bind playerId → enqueue (R4)
  host P6 Drain ─► Result (reliable, ordered) ──► requester's mirror
  host P8 FrameEnd ─► ChangeList(revision) (reliable, ordered) ──► every mirror (host's own included)
                  └─► Continuous(tick) (unreliable, sequenced) ──► every mirror
  mirror gap / scene load ─► AskFullStateRpc ─► FullState chunks ─► mirror
  Launch / End run: host NetworkSceneManager.LoadScene(place, Single) → load completed → S&A state
  Host tick (ADR-0005 T0–T11) ── IWorldQuery (HostWorldQuery: Physics masks of ADR-0008; nav by ADR-0011)
```

### Implementation Guidelines
- Only `ISessionHost`'s implementation **may** reference `NetworkManager`; only `SessionLink`, the `Player` prefab's components and the mirror's feed **may** declare RPCs or network variables.
- Every RPC **must** use the `[Rpc(SendTo.…)]` form; `[ServerRpc]`/`[ClientRpc]` **must never** be used.
- Network handlers **must** only enqueue; they **must never** call a Simulation `Try…`, publish or save.
- No piece, seam, creature, loose unit, stash or container **may** be a `NetworkObject`; an EditMode test enforces the two-prefab list.
- Presentation **must** read game state only from `PublishedStateMirror`, on the host as on a client.
- Once a session exists, scenes **must** be changed only through the host's `NetworkSceneManager`.
- `IWorldQuery` **must** stay fact-only and allocation-free; its members **must** be called only inside the tick; a new member or a changed meaning **must** amend this ADR.
- The installed NGO version and the verified APIs **must** be recorded in `docs/engine-reference/unity/modules/networking.md` before the control manifest mandates them (ADR-0001).

## Alternatives Considered

### Alternative 1: A `NetworkObject` per seam, creature and loose unit
- **Description**: Let NGO spawn and replicate each with `NetworkTransform`/network variables.
- **Pros**: Uses NGO's built-in spawn and late-join; less custom code for creatures.
- **Cons**: Hundreds of objects on the asteroid; runtime-created objects cannot be spawned (S5), so every kind needs a registered prefab; creature motion would be replicated by NGO's interpolation rather than published per tick; mixes two state paths (objects and change lists) with different ordering guarantees.
- **Rejection Reason**: One data path with one revision stream (S&A R4/R8) is simpler to reason about and test; pieces are already data (ADR-0003).

### Alternative 2: The host's views read the Simulation's published objects in-process
- **Description**: Serialize only for remote clients.
- **Pros**: No per-frame encode/decode in solo.
- **Cons**: Solo would never exercise the wire format; the first co-op test would find encoding and ordering bugs the MVP hid (ADR-0001's bolt-on risk).
- **Rejection Reason**: ADR-0001 requires one path; the cost at MVP sizes is a few KB per frame.

### Alternative 3: NGO scene management off; each peer loads scenes itself on an RPC
- **Description**: `EnableSceneManagement = false`, plain `SceneManager` calls triggered by a host RPC.
- **Pros**: No NGO scene events to learn; simpler solo.
- **Cons**: Late join and in-flight scene changes must be synchronised by hand at Tier 2a; network-spawned objects and scene unloads need custom handling.
- **Rejection Reason**: The package already solves co-op scene sync; solo pays only Verification 4.

### Alternative 4: Keep ADR-0001's `IWorldQuery` and add a second navigation interface in ADR-0011
- **Description**: Two interfaces, two owners.
- **Pros**: ADR-0011 is free to shape navigation.
- **Cons**: TD-ARCHITECTURE condition 4 asks for one owner; systems would take two seams for one kind of question.
- **Rejection Reason**: One interface, one owner; ADR-0011 implements and budgets the nav members.

## Consequences

### Positive
- ADR-0001's three deferred answers are recorded; Session & Authority OQ1's choices are closed except the co-op verifications.
- Solo runs the co-op request and state paths every frame, so Tier 2a starts from tested code.
- `IWorldQuery` is defined once with its types; LP-FEASIBILITY 5's `DrillHitResult`, `AgentKind`, `PathBuffer` and the mask convention (with ADR-0008) now exist.

### Negative
- A custom published-state protocol (change lists, full state, chunks, mirror) must be built and tested before the first view.
- Per-frame encode/decode on the host in solo (small, but real).
- More NGO 2.14.0 APIs to verify than the spike covered (Verification 1–8).

## Risks
- **A host-targeted RPC is not delivered locally or synchronously** (Verification 1). Mitigation: the mirror's feed takes a local-delivery path on the host that still encodes and decodes the message; the views are unchanged.
- **NGO's Single load destroys the player object or the DDOL roots.** Mitigation: Verification 4; fallback is despawn/respawn of `Player` per place (PC OQ5 b, second option).
- **Shutdown completion has no reliable signal in 2.14.0.** Mitigation: `IsListening` false (S5) plus a frame's wait; the 2 s anomaly rule keeps the quit bounded.
- **Full-state size grows with the home** (2,000 pieces). Mitigation: chunking (D4); sizes measured at the first Building view story.
- **ADR-0011 needs a different navigation shape.** Mitigation: it amends D8 explicitly; no second interface.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| session-and-authority.md | R4, R8: model vs catalog revision; full resync on gap; chunking (TR-session-006) | D4 |
| session-and-authority.md | R6, OQ1: tick entry after network receive; not FixedUpdate or network tick (TR-session-007, ADR-0001 part) | D1 |
| session-and-authority.md | R12, OQ1: run start/end sequences; scene change under host (TR-session-015) | D5 |
| session-and-authority.md | R13: `wantsToQuit`, drain, `NetworkManager.Shutdown`, completion, re-entry guard (TR-session-016) | D7 |
| session-and-authority.md | R3, R4: envelope, host-bound `playerId`, handlers only enqueue | D3 |
| session-and-authority.md | R11: `IWorldQuery` on the host, facts only, static-geometry single-hit ray | D8 |
| building.md | R13, OQ2: pieces as data, never NetworkObjects; guests need the replicated model (TR-building-010) | D2, D4 |
| pack.md | R11: pack published and replicated; client keeps a copy (TR-pack-009) | D4 |
| perception.md | R3 / OQ4: sight ray eye → chest against static geometry on the host | D8 `HasLineOfSight` |
| creature-ai.md | R8: `HasPathTo`, path stepping, line of fire | D8 `HasPathTo`, `TryPath`, `HasLineOfSight` |
| mining.md | R2–R3, R7: host drill ray; drop point by downward cast | D8 `DrillHit`, `CastDown` |
| player-controller.md | OQ5 (b, c): player object across loads; network tick = `tick_rate_hz`; position/yaw on NetworkTransform, pitch and flags in one owner variable | D1, D2 (position and yaw also in the owner report, which the host reads; NetworkTransform is display only), D5 |

**GDD sync:** checked 7 referenced GDDs. ⚠️ **GDD SYNC REQUIRED** (not edited here): **session-and-authority.md** R6, R9, R12, R13 and OQ1 defer the tick entry, frame placement, scene change and shutdown signal to "the ADR-0001 amendment" — now ADR-0014 (D1, D5, D7) with ADR-0005/0008; OQ1's NavMeshAgent-drift item moves to ADR-0011. **architecture.md** API Boundaries still shows the sketch of `IWorldQuery` with `in Vec3d` parameters and no `FirstSolidHit`; D8 is the definition. No GDD uses a renamed member name (`HeardNoise` and `PathDistance` appear only in ADR-0001).

## Performance Implications
- **CPU**: Host encodes change lists and continuous values once per frame and decodes them locally; at MVP sizes (one player, ≤ 26 creatures) well under 0.1 ms, to be measured with ADR-0007's markers. `IWorldQuery` ray members are single raycasts; navigation cost is ADR-0011's budget.
- **Memory**: The mirror holds one copy of the published model per peer (the host holds the Simulation's and the mirror's: about 2× the home model, under 1 MB at 2,000 pieces). Pooled message buffers; no per-frame allocation.
- **Load Time**: `StartHost` ~40 ms (S5) inside start-up; each place load is one NGO scene event.
- **Network**: None in solo (in-memory transport). Co-op bandwidth is the co-op ADR's; continuous values at 30 Hz for 26 creatures are about 25 KB/s before compression.

## Migration Plan
No networked code exists. On acceptance: add a note under ADR-0001's Status pointing to this ADR and its amended clauses (as ADR-0003 carries for ADR-0013); record NGO 2.14.0 and the verified APIs in `modules/networking.md`; close S&A OQ1's tick, scene and shutdown parts and Building OQ2's replication part; point architecture.md's API Boundaries `IWorldQuery` sketch to D8; delete `StarHaul/Assets/DefaultNetworkPrefabs.asset` with the spikes; update `docs/registry/architecture.yaml` (`IWorldQuery` owner, networked-object rule, scene-change rule) with the user's approval; regenerate the control manifest.

## Validation Criteria
- Network spike items 1–6 pass in an IL2CPP development player; item 7 before Tier 2a.
- EditMode: the two-prefab rule; `FakeWorldQuery` drives Perception, Creature AI and Mining tests with no scene.
- PlayMode (solo): a request raised in P5 gets its result in the same frame; the host's HUD reads only the mirror (an architecture test scans Presentation for direct Simulation reads beyond ADR-0004's allow-list).
- Two-instance smoke test (ADR-0001): a second instance joins on Unity Transport and sees the same pieces, seams and creature positions from a full state.
- Launch → run scene → end → home completes through `NetworkSceneManager` with the player kept and placed; a missing scene cancels the launch per S&A R12.
- Quit to menu, Play again within one Play Mode session starts a new host.

## Related
- ADR-0001 (Accepted) — amended by this ADR, clauses listed above
- ADR-0005 (Accepted) — the PlayerLoop entry (D1) and frame slots this ADR refers to
- ADR-0008 (Accepted) — physics masks used by `HostWorldQuery`; player placement
- ADR-0003 (Accepted) — pieces as data, run sequences; ADR-0013 (Accepted) — the precedent for amending by a new ADR
- ADR-0011 (planned) — implements `IWorldQuery`'s navigation members against D8
- `docs/architecture/spikes/2026-11-30-engine-spikes.md` — S1, S3/V2, S4, S5
- `design/gdd/session-and-authority.md` R3, R4, R6, R8, R9, R11–R13, OQ1; `building.md` R13, OQ2; `pack.md` R11; `perception.md`; `creature-ai.md` R8; `mining.md` R2, R3, R7; `player-controller.md` OQ5
