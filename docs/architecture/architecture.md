# Star Haul — Master Architecture

## Document Status
- Version: 1.1
- Last Updated: 2026-12-03 (pre-production gate fix, designer approved: ADR Audit resynced to 15 Accepted ADRs and 62 edges, stale ADR-0001/0006 notes removed, 2026-12-03 amendments listed; ADRs Referenced line no longer calls ADR-0009–0012 drafts; no decision changed here); 2026-12-03 (architecture review r2 fixes, designer approved: the Required ADRs status line, QQ-07 and QQ-11 marked answered by ADR-0011 D1 and ADR-0010 D4/D5); 2026-12-01 (resync after `architecture-review-2026-12-01.md`, designer approved: Document Status, NGO version, Assemblies, `IWorldQuery` sketch, ADR Audit, Traceability counts, Open Questions; no decision changed here); 2026-11-30 (version 1)
- Engine: Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, C#, PhysX; Netcode for GameObjects **2.14.0** (installed in `StarHaul/Packages/manifest.json` 2026-11-30; ADR-0001 as amended by ADR-0014)
- GDDs Covered: the 24 Approved MVP GDDs, systems-index rows 1–24: game-data-and-tuning, session-and-authority, input, ore-and-item-economy, home-valley, player-controller, save-and-load, pack, tools-and-gear, gathering, building, stash, crafting, storms, home-hud-and-panels, asteroid-world, health-and-damage, perception, oxygen, creature-ai, mining, run-flow, hunter-escalation, run-hud. Rows 25–35 are context only.
- ADRs Referenced (2026-12-03; all 15 Accepted): **Accepted** — ADR-0001 (network model; amended by ADR-0014), ADR-0002 (persistence; amended by ADR-0003 and ADR-0015), ADR-0003 (home and storm persistence; amended by ADR-0013), ADR-0004 (data catalog, bootstrap, assemblies, layout bake), ADR-0005 (tick entry, tick order, determinism primitives; D6 amended 2026-12-01), ADR-0006 (input and interact arbiter), ADR-0007 (reference machine and budgets; amended 2026-12-01), ADR-0008 (physics mode and player controller), ADR-0013 (save format v1), ADR-0014 (ADR-0001 amendment: tick entry, scenes, replication, `IWorldQuery`), ADR-0015 (save write path and serializer), ADR-0009 (UI Toolkit HUD framework), ADR-0010 (home rendering and URP feature set), ADR-0011 (asteroid navigation and host world queries), ADR-0012 (run scene presentation); ADR-0009–0012 Accepted 2026-12-01
- Designer decisions, 2026-11-30 ("Your recommendations", seven decisions): (1) the ADR-0003 save-format amendment records every approved format-1 field plus integer anchors, the gather spots and a named generator (QQ-01; ADR-0013); (2) each ADR is brought to the designer as it is written and none is accepted automatically; (3) the reference machine is the designer's PC (QQ-02; ADR-0007); (4) a same-tick bite and suffocation: the bite is the cause of death, and a play-time note is written when a storm passes during a run (S5) (QQ-04, in part); (5) removing a stash that holds items is refused, "Empty it first" (QQ-09); (6) Netcode for GameObjects from day one, ADR-0001 stands, no in-process solo host (LP-FEASIBILITY 1); (7) systems 25–28 are out of Milestone A and `/estimate` counts the ADR and engine-spike work (QQ-10, LP-FEASIBILITY 6)
- Inputs also read: `design/gdd/systems-index.md`, `design/registry/entities.yaml` (header only), cross-GDD reviews r1–r3, gate report `production/gate-checks/2026-11-30-systems-design-to-technical-setup-r2.md` (Accepted Risks 1–5)
- How this was authored: `/create-architecture` at `review_mode: full`, `workflow: full`, `docs.density: thorough`, `automation: collaborative`, run under the designer's standing approval (the recommended option was taken at each ask and is recorded in `production/session-state/active.md`). **No ADR was accepted, written or changed by this run, and no save-format decision was made.** Every save-format item below is a question for the designer.
- TD-ARCHITECTURE: 2026-11-30 — CONCERNS (accepted). No blockers. Conditions: (1) no Foundation/Core story starts until its ADR is Accepted (169 of 272 TRs wait on unwritten ADRs or amendments); (2) write ADR-0005 (tick order), ADR-0008 (physics mode) and the ADR-0001 tick-entry amendment together, or 0005 first, so they describe one pipeline; (3) engine spikes before acceptance: PlayerLoop insertion, `SimulationMode.Script`/`Physics.Simulate`, `RuntimeInitializeOnLoadMethod` with domain reload off, `Application.wantsToQuit`, and NGO added to the manifest with `[Rpc(SendTo.Server)]` compiling on 6000.3.29f1; (4) `IWorldQuery` gets one owning ADR (the ADR-0001 amendment), with ADR-0011 referencing it; (5) the ADR-0003 save-format amendment is first on the designer's queue; (6) ADR-0007 names one machine and replaces "dev PC"/"target PC"/"min-spec" in the twelve ACs. **Interact arbiter owner confirmed: Input** (`StarHaul.Presentation`; offering systems only call `IInteractArbiter.Offer`; no rules; winner becomes a normal host-validated request; tie-break order written in ADR-0006 with an EditMode test).
- LP-FEASIBILITY: 2026-11-30 — CONCERNS (accepted). No blockers. Concerns: (1) solo through NGO costs a hobby solo developer co-op plumbing early — an in-process host behind `ISessionHost` first is possible but would revisit Accepted ADR-0001 (**decided 2026-11-30 by the designer: keep Netcode for GameObjects from day one; ADR-0001 stands; no in-process solo host**); (2) make the tick/physics spike a hard gate before ADR-0008; (3) the ≤1 ms immutable 2,000-piece snapshot needs copy-on-write or pooled buffers — measure before the save format freezes; (4) zero-alloc `TryPath` for 26 creatures needs a path-request cadence budget in ADR-0011; (5) undefined: `PathBuffer`, `AgentKind`, `DrillHitResult`, layer-mask convention, `RequestArgs`/`IntentId` payload contract, serializer choice, `Vec3d` scope (QQ-06, settle in ADR-0004); (6) ADR and spike work is likely a few months of non-feature time — include it in `/estimate` (**decided 2026-11-30 by the designer: `/estimate` counts it; systems 25–28 are out of Milestone A**). Suggested order: name the reference machine, run the tick/physics and snapshot spikes, then finalise the ADR-0003 amendment.

---

## Engine Knowledge Gap Summary

The model's training covers Unity to about 2022.3. Unity 6.0–6.3 are past that, and the
project's engine reference (`docs/engine-reference/unity/`, last verified 2026-02-13) is
generic: its module pages are mostly 2022-era patterns. Several APIs the GDDs already depend
on are **not in the reference at all**. Each is a verification item, not an assumption.

### HIGH risk domains

| Domain | What changed or is unknown | Systems touching it | Consequence for the architecture |
|---|---|---|---|
| Networking | Netcode for GameObjects **2.14.0** is installed (2026-11-30). ADR-0001 read the NGO 3.2.1 docs; ADR-0014 re-verified on 2.14.0 (spike S1, S5): `[Rpc(SendTo.Server)]` attribute form, `SinglePlayerTransport`, receive in `EarlyUpdate`; NetworkTransform applies remote state in `PreLateUpdate` (S1-bis) and is display-only (ADR-0014 D2). The reference module's samples use the older `[ServerRpc]`/`[ClientRpc]` and legacy `Input` and must never be copied; `modules/networking.md` does not yet record 2.14.0 (ADR-0001 Verification 4). | Session & Authority, every Authority part, Player Controller (owner-auth movement) | Only `ISessionHost`'s implementation touches `NetworkManager`. Tick entry after NGO's receive: ADR-0005 D1 / ADR-0014 D1. |
| Core / scripting runtime | PlayerLoop insertion (S&A tick entry "after NGO receive"), `Application.wantsToQuit`, `RuntimeInitializeOnLoadMethod(SubsystemRegistration/BeforeSceneLoad)` with domain reload off, `ProfilerRecorder` "GC Allocated In Frame", `Time.realtimeSinceStartupAsDouble`, background threads and Play Mode exit. None is in the reference. | Game Data & Tuning (bootstrap), Session & Authority (tick, quit), Save & Load (writer thread, lock, quit drain), all zero-alloc ACs | Tick driver and bootstrap are Foundation code with an engine spike before the first story. |
| UI | UI Toolkit runtime is "production-ready" per the reference, but focus graphs, navigation events, text overflow, safe area, `PanelSettings` scale and allocation-free label updates in 6.3 are unverified (Home HUD OQ13). | Home HUD & Panels, Run HUD, (Menus, Accessibility later) | One UI framework ADR before the first HUD story; zero-GC HUD AC is binding. |
| Rendering (URP) | Render Graph for custom passes; GPU Resident Drawer; VFX Graph on URP; URP terrain, grass and wind; mask-map layout; instancing for 4,800 stash models and 2,000 home pieces. Reference covers RenderGraph only by sample. | Building views, Stash in-world contents, Storms show, Asteroid lighting, Hunter light dim, Run HUD low-health post weight | Rendering decisions go to a home-rendering ADR and a technical-artist spike; Simulation is unaffected. |

### MEDIUM risk domains

| Domain | Notes | Systems |
|---|---|---|
| Physics | PhysX 5.1, solver default changed. **Not in the reference:** `Physics.simulationMode = SimulationMode.Script`, `Physics.Simulate`, `Physics.SyncTransforms`, `Physics.ComputePenetration`, SphereCast start-overlap behaviour, maximum allowed timestep (Player Controller OQ27). Reference sample still writes `rb.velocity` (renamed in Unity 6; the project uses no Rigidbody dynamics). | Player Controller, Session & Authority (R9), Gathering, Mining, Perception, Building ghost |
| Navigation | `com.unity.ai.navigation` 2.0.16 is in the manifest. Reference shows `NavMeshAgent` patterns that S&A R9 and Creature AI R8 forbid for movement; static `NavMesh.CalculatePath` / `SamplePosition` / area masks and per-agent-type baking are not documented there. | Creature AI, Asteroid World, Hunter Escalation, Run Flow recovery |
| Input | Input System 1.20.1 in manifest. Scroll delta units, raw mouse counts, cursor-lock loss on Windows, UI Toolkit routing through the Input System UI module are open (Input OQ5). | Input, Player Controller, all panels |

### LOW risk domains
Audio (AudioSource/Mixer; MVP uses cues only), Animation (Animator, root motion off), Cinemachine 3.1.8 is in the manifest but the first-person camera needs none of it (recommendation: a plain camera; Cinemachine only if a later system needs blends).

### Facts checked in the project
- `StarHaul/Packages/manifest.json`: URP 17.3.0, Input System 1.20.1, AI Navigation 2.0.16, Test Framework 1.6.0, Cinemachine 3.1.8, `com.unity.pipeline` 1.0.1, Netcode for GameObjects 2.14.0 (added 2026-11-30 for the engine spike). **Absent:** Addressables, any JSON package.
- `project.yaml`: `engine.rendering: URP`, `code_root: StarHaul/Assets`; a `performance` block (`target_framerate: 60`, `frame_budget_ms: 16.6`, the reference machine in a comment) per ADR-0007.

---

## System Layer Map

The layers below are the systems index's Dependency Map, kept as it is (the technical
director judged it fit to order layers from at the gate). ADR-0001's three tiers —
Simulation, Authority, Presentation — are **orthogonal** to these layers: a layer says
which *systems* may depend on which; a tier says which *code* may reference which. Most
systems have parts in two or three tiers.

```
┌──────────────────────────────────────────────────────────────────────────────┐
│ PRESENTATION   Home HUD & Panels · Run HUD                                     │
│                (VS/Alpha later: Visual Feedback & Lighting, Audio, Menus &     │
│                 Settings, First-Run Guidance, Accessibility & Options)         │
├──────────────────────────────────────────────────────────────────────────────┤
│ FEATURE        Tools & Gear · Gathering · Building · Stash · Crafting ·        │
│                Storms · Oxygen · Creature AI · Mining · Run Flow ·             │
│                Hunter Escalation                                               │
├──────────────────────────────────────────────────────────────────────────────┤
│ CORE           Ore & Item Economy · Home Valley · Asteroid World ·             │
│                Save & Load · Pack · Player Controller · Health & Damage ·      │
│                Perception                                                      │
├──────────────────────────────────────────────────────────────────────────────┤
│ FOUNDATION     Game Data & Tuning · Session & Authority · Input                │
│                + infrastructure with no GDD: Persistence store (ADR-0002/3),   │
│                  tick driver, bootstrap, determinism primitives (PRNG, hash)   │
├──────────────────────────────────────────────────────────────────────────────┤
│ PLATFORM       Unity 6.3 LTS · URP 17.3 · PhysX 5 · AI Navigation 2.0 ·        │
│                Input System 1.20 · NGO (to add) · UI Toolkit · Windows 64-bit  │
└──────────────────────────────────────────────────────────────────────────────┘
```

**Why Input sits in Foundation although it is Presentation-tier code.** Every request and
every movement starts from Input's per-frame action snapshot, and menus are built on it;
nothing in it depends on a gameplay system. It reads Session & Authority's frozen flag
(published state), which is a read, not a dependency in the index's sense.

**Why Save & Load is Core, not Foundation.** Its mapping and load-result rules depend on
Ore & Item Economy and Home Valley (index row 7). The file store and writer thread that wrap
the OS are Foundation infrastructure in their own assembly (ADR-0002 Decision 2).

### Tier × system matrix

| System | Layer | Simulation (plain C#) | Authority (host, NGO) | Presentation (every client) |
|---|---|---|---|---|
| Game Data & Tuning | Foundation | rules view, validation, fingerprint | catalog load, guard, live-tuning apply | data error screen, dev tuning panel |
| Session & Authority | Foundation | session state machine, play-time clock, run sequences | `ISessionHost`, request gate, tick driver, `IWorldQuery` impl, save calls | frozen flag consumers |
| Input | Foundation | — | — | action snapshot, contexts, rebinding, Interact arbiter (recommended) |
| Ore & Item Economy | Core | containers, ops, ledger | — | — |
| Home Valley | Core | layout record, spots, `CheckFootprint`, `PlacementFor` | — | valley scene, menu view |
| Asteroid World | Core | layout record, `IsSafe`, zones, route graph lookups | nav/physics answers via `IWorldQuery` | asteroid scene, zone lighting |
| Save & Load | Core | save model mapping, migrations, `SaveDocument` | `ISaveQueue` caller is S&A only | load notices |
| Pack | Core | pack container rules, load interface | pick-up requests | pack panel, glow |
| Player Controller | Core | — (owner-authoritative, ADR-0001) | position/look report | CharacterController, camera |
| Health & Damage | Core | `Damage`, rate accumulator | — | chevrons, death drain |
| Perception | Core | noise, sight cadence, stir | sight rays via `IWorldQuery` | stir cues |
| Tools & Gear | Feature | equip/use state, stow | select/use intents | hotbar, tool views |
| Gathering | Feature | `TryGather` | request | targeting, prompt |
| Building | Feature | home model, support, shelter, storm damage | requests, home model publish | piece views, ghost |
| Stash | Feature | containers on pieces, `ClearStash`, `ExposedStashes` | requests | in-world crate contents, panel |
| Crafting | Feature | `Craft`, recipe knowledge | requests | bench panel |
| Storms | Feature | clock, schedule, PRNG, `AdvanceTo`, `Preview` | call sites owned by S&A | storm show, forecast |
| Oxygen | Feature | `o`, drain/refill | canister request | gauge |
| Creature AI | Feature | state machines, kinematic path stepping | nav queries via `IWorldQuery` | creature views, anims |
| Mining | Feature | progress, breaks, emits | host drill ray | prompt, VFX |
| Run Flow | Feature | run state machine, outcome | raises run end | death screen, launch prompt |
| Hunter Escalation | Feature | schedule, rise points | — | rise notice, light dim |
| Home HUD & Panels | Presentation | — | — | UI Toolkit HUD, panels |
| Run HUD | Presentation | — | — | UI Toolkit run HUD |

### Engine awareness — Foundation and Core systems on HIGH/MEDIUM domains
- **Session & Authority → Networking/Core (HIGH), Physics (MEDIUM).** S&A R9 sets `SimulationMode.Script` and the order "SyncTransforms → queries → rules → `Physics.Simulate(tick_dt)`". None of these calls is in `modules/physics.md`; the reference only documents Fixed Timestep, which S&A explicitly does not use. NEEDS VERIFICATION.
- **Game Data & Tuning → Core runtime (HIGH).** Bootstrap via `RuntimeInitializeOnLoadMethod(BeforeSceneLoad)` and statics reset at `SubsystemRegistration` with domain reload off: not in the reference. NEEDS VERIFICATION.
- **Input → Input (MEDIUM), UI (HIGH).** `modules/input.md` covers generated action classes, callbacks and rebinding (`SaveBindingOverridesAsJson` pattern). UI Toolkit routing via the Input System UI module is not covered.
- **Player Controller → Physics (MEDIUM).** CharacterController is documented; `ComputePenetration`, `SyncTransforms` after teleport, and maximum timestep are not (OQ27).
- **Perception, Asteroid World → Physics/Navigation (MEDIUM).** Static-geometry-only rays need a layer mask convention; baked nav per agent type is not documented in the reference.
- **Save & Load → Core runtime (HIGH).** Writer thread, per-user save folder and Windows atomic replace are NOT SOURCEABLE (ADR-0002/0003 say so already).

---

## Module Ownership

Ownership follows the GDDs. Where two docs disagree, the conflict is listed under ADR Audit
or Open Questions rather than resolved here.

### Foundation

| Module | Owns | Exposes | Consumes | Engine APIs (risk) |
|---|---|---|---|---|
| Game Data & Tuning | immutable catalog (definitions, `tuning.*`, `limits.*`, `layout.*`), catalog revision, fingerprint, validation results | rules view + display view by id; constructor-injected config; catalog guard; apply-revision (dev only) | authoring assets | ScriptableObject authoring (LOW), `RuntimeInitializeOnLoadMethod` (HIGH), managed SHA-256 (LOW) |
| Session & Authority | session state machine, frozen flag + reason, on-a-run flag, model revision, request queue, play-time clock, tick accumulator, `playerId` binding | `ISessionHost`, request envelope + results, published state + change lists, `IHomeSimulation` façade (it assembles it), `IWorldQuery` impl, run sequences | catalog, every Simulation system, `ISaveQueue` (sole caller) | NGO `NetworkManager`, `[Rpc]`, `SinglePlayerTransport` (HIGH), PlayerLoop (HIGH), `Physics.Simulate/SyncTransforms` (MEDIUM), `NavMesh` queries (MEDIUM), `Application.wantsToQuit` (HIGH) |
| Input | binding overrides (player settings), context stack, per-frame snapshot, toggles, holds, cursor lock | snapshot read API, `ClearToggle`, `Disarm`, busy event; recommended: Interact arbiter + `InteractBlock` mask | frozen flag, Presentation context flags, `tuning.input` | Input System 1.20 actions, UI input module (MEDIUM/HIGH) |
| Persistence store (infra) | save files, backups, lock file, note file, writer thread | `ISaveStore`, `ISaveFiles`, `ISaveSerializer`, writer behind `ISaveQueue` | snapshots from S&A | file I/O, thread (HIGH, NOT SOURCEABLE) |

### Core

| Module | Owns | Exposes | Consumes | Engine APIs |
|---|---|---|---|---|
| Ore & Item Economy | container model, the closed op set, reason codes, conservation ledger (session-only), worth maths | `Add/AddAll/Take/TakeSlot/Move/TakeCost/Exchange/Clear/Remove`, ledger hooks | catalog | none (pure C#) |
| Home Valley | `layout.valley` record (baked), gather-spot state | `CheckFootprint`, `PlacementFor`, `TakeFromSpot`, `RegrowTo` | catalog, play-time ms | bake tool only (editor) |
| Asteroid World | `layout.asteroid` record (baked): zones, seams, dens, route graph, recovery points | `IsSafe`, zone lookup, recovery choice, seam/den data | catalog, Creature AI chasing set | bake tool; NavMesh bake (MEDIUM) |
| Save & Load | `SaveModel` framing, `formatVersion`, migrations, retired-id handling, load results | per-system mappers' contract, `LoadAndWait` results | Economy, Valley mappers; `ISaveQueue` (via S&A) | none in Simulation |
| Pack | `carried.<playerId>.pack` rules, drop target, loose world units | `PickUp/Drop/Discard`, pack-load interface (`Fill`, `SprintSlow`, `WalkSlow`), glow fraction | Economy | none |
| Player Controller | CharacterController, look, velocities, controller state, camera | view ray, sprinting/moving flags, position report | Input snapshot, frozen flag, pack load, canister flag, dead | CharacterController, SphereCast, ComputePenetration (MEDIUM) |
| Health & Damage | per-player `hp`, rate accumulator, dead flag | `Damage`, `SetDamageRate`, `IsDead`, `ResetForRun`; events `Damaged`, `Died`, `LowHealth` | catalog | none |
| Perception | per-sleeper alert/seen/stir, noise queue, sight cache | `Emit`, `CanSee`; events `Woke`, `Stirred` | player positions/flags, `IsSafe`, `IWorldQuery` ray | none (via `IWorldQuery`) |

### Feature

| Module | Owns | Exposes | Consumes | Engine APIs |
|---|---|---|---|---|
| Tools & Gear | tool container, `equippedSlot`, `readyTick`, `useActive`, `pendingBegin` | select/cycle/begin/end intents, "use ended" event | Economy, Input, PC/Oxygen flags | none |
| Gathering | per-player busy lock | `Gather(spotId)` / `TryGather`, Gather result | Valley, Pack, Economy | client raycast (MEDIUM) |
| Building | home model (structures, lattice anchors, cells, sockets, pieces, condition, `nextPieceId`, `nextStructureId`), paid-cost record | `TryPlace/TryRemove/TryUpgrade/TryRepairAll`, `IsSheltered`, `IsCellCovered`, `IsHomeReady`, `IStructureDamage` (`ApplyStorm`, `SimulateStorm` → `StormResult`), `CoveredCells` | Valley footprint, Economy, Tools (hammer) | none in Simulation; views need instancing (HIGH) |
| Stash | containers on stash pieces, `salvage` crate | `Move`, `Unpack`, `ClearStash(id, remove)`, `ExposedStashes` | Building, Economy, Pack | in-world contents instancing (HIGH) |
| Crafting | recipe knowledge (`recipes` save part) | `Craft(recipeId, benchId, count)` | Economy ledger hook, Building benches, Stash | none |
| Storms | play-time-driven schedule, PRNG state, `previousStormAtMs`/`nextStormAtMs`/strength, `stormsWeathered` | `AdvanceTo(playTimeMs)` → `StormReport`, `Preview()` | Building `IStructureDamage`, Stash `ClearStash`/shelter results | none; storm show is Presentation (HIGH) |
| Oxygen | per-player `o`, canister refill | Use Canister request, canister-in-use flag, Low event | Pack (canisters), H&D `SetDamageRate` | none |
| Creature AI | creatures, states, per-den RNG, positions, globs | `HasPathTo`, hunter raise API, Gone, chasing set | Perception `Woke`, H&D `Damage`, `IWorldQuery` nav | NavMesh queries via `IWorldQuery` (MEDIUM) |
| Mining | seam state, use progress | begin/end use handling, `DrillHit` use | Tools, Pack/Economy, Perception `Emit`, Creature contact | host ray via `IWorldQuery` |
| Run Flow | run state machine, run clock, outcome, run seed | raises run-end; `BeginRun/EndRun` hooks for S&A | H&D `Died`, Oxygen, Asteroid, Creature `HasPathTo` | none |
| Hunter Escalation | threat level, schedule | raise requests to Creature AI | run clock, `IWorldQuery` rise-point tests | none |

### Presentation

| Module | Owns | Exposes | Consumes | Engine APIs |
|---|---|---|---|---|
| Home HUD & Panels | UI state, notice queue, statement queue, HUD clock, shared component set | shared components to Run HUD | published state, change lists, `Preview()` HUD form | UI Toolkit `UIDocument`/`PanelSettings` (HIGH) |
| Run HUD | run notice line, chevrons, death drain | — | H&D, Oxygen, Pack, Storms, Run Flow events | UI Toolkit (HIGH), URP Volume weight (HIGH) |

### Dependency diagram (Hard edges, simplified; every system also reads Game Data & Tuning and Session & Authority)

```
                    ┌────────────── Home HUD & Panels ◄──── Run HUD
                    │                     ▲   ▲               ▲
 Crafting ──► Stash ──► Building ──► Tools & Gear       Run Flow ◄── Hunter Escalation
    │          │          │   │            │          ▲  ▲  ▲  ▲
    │          ▼          │   ▼            │   Oxygen─┘  │  │  └── Creature AI ◄── Mining
    │       Storms ───────┘  Gathering     │     │       │  │          ▲  │
    ▼                          │           │     ▼       │  │   Perception ◄┘
  Pack ◄───────────────────────┴───────────┴── Health & Damage   │
    ▲                                              Player Controller ──► Asteroid World
    │                                                  │   ▲             │
 Save & Load ──► Home Valley        Ore & Item Economy ◄┘   └── Pack      │
    │               ▲                      ▲                             │
    └───────────────┴──────────────────────┴─────────────────────────────┘
                     Game Data & Tuning · Session & Authority · Input   (Foundation)
```
The authoritative edge list is the systems index's "Depends On" column; this sketch only
shows the shape: Building is the hub at home, Run Flow the hub on a run.

### Assemblies (fixed by ADR-0004 D4; contents added by ADR-0005, ADR-0006, ADR-0014, ADR-0015)

The authoritative table is ADR-0004 D4; this is its summary.

| Assembly | Contents | May reference |
|---|---|---|
| `StarHaul.Core` | ids, `Vec3d`/`Vec2d`, scaled decimals, `StrictJsonReader`/`JsonTokenWriter`, catalog rules-view types, validator, canonical bytes and the `IHash256` seam, layout record types; ADR-0005 D6's determinism primitives (`pcg32/1`, `hash64/1`, FNV-1a 64, `spotjitter32/1`) | none (`noEngineReferences: true`) |
| `StarHaul.Simulation` | every Simulation system, `TickSequencer` (ADR-0005 D3), owners' schemas and typed tuning, `SaveModel`, `SaveDocument`, migrations, `ISaveWriter` (ADR-0015), `IWorldQuery` and its value types (ADR-0014 D8) | Core (`noEngineReferences: true`) |
| `StarHaul.Data` | `CatalogBootstrap`, `StartupRoot`, catalog loader/guard/registry, data error screen, `DataAssetList`, `DisplayTable`, layout markers, `VecBridge` | Core, Simulation |
| `StarHaul.Data.Editor` | `DataAssetList` generator, import-time validation, layout bake, CI entry points, release step | Data, Core, Simulation (Editor only) |
| `StarHaul.Persistence` | file store, serializer over `JsonTokenWriter`, writer thread (ADR-0002, ADR-0015) | Simulation, Core |
| `StarHaul.Authority` | `ISessionHost`, request queue, `FramePipeline`/`StarHaulFrame` tick driver (ADR-0005), `ILiveTuningSink`, `HostWorldQuery` (ADR-0014 D8), `SessionLink`, `PublishedStateMirror` (ADR-0014 D2, D4), quit bridge (ADR-0014 D7) | Core, Simulation, Data, Persistence, NGO |
| `StarHaul.Presentation` | Input (`StarHaul.Presentation.Input`, ADR-0006), Player Controller (ADR-0008), views, HUD, audio, VFX | Core, Simulation (read-only, enforced by an IL test, ADR-0004 D4), Data, Authority (published state) |
| `StarHaul.DevTools` / `.Editor` | live tuning panel, debug views (`UNITY_EDITOR || DEVELOPMENT_BUILD`); "keep" write-back (Editor only) | all, one way |
| Tests | `StarHaul/Assets/Tests/EditMode`, `/PlayMode` | as needed |

**Source folders** (decided 2026-12-12 under the designer's standing approval, when the first stories were written; no ADR fixed them): one folder per assembly at `StarHaul/Assets/Scripts/<Name>/`, holding the assembly definition `StarHaul.<Name>` (`Scripts/Core`, `Scripts/Simulation`, `Scripts/Data`, `Scripts/Data.Editor`, `Scripts/Persistence`, `Scripts/Authority`, `Scripts/Presentation`, `Scripts/DevTools`). Rules data stays in `StarHaul/Assets/Data/` (ADR-0004), tests in `StarHaul/Assets/Tests/`, throwaway spike code in `StarHaul/Assets/Spikes/`.

---

## Data Flow

### 1. Frame update path (every peer; solo = host + its own client)

```
PlayerLoop (summary; the authoritative order is ADR-0005 D2's pipeline P1–P8 in StarHaulFrame)
 1  Input.Snapshot()                       real time; contexts from frozen flag (prev frame)
 2  NGO receive                            (engine, EarlyUpdate) host: request queue filled by handlers only
 3  (no NetworkTransform step)             remote owners' movement reports arrive with the receive; the host's
                                           tick reads the report, NetworkTransform is display-only and NGO applies
                                           it in PreLateUpdate, after the entry (ADR-0014 D2, spike S1-bis)
 4  PlayerController.Step(dt≤0.1)          owner client; CharacterController.Move; writes the movement report;
                                           publish view ray, flags, pose
 5  Session.DrainRequests()                host: Unknown→Duplicate→Malformed→Saving→Paused→state cell→owner Try…
 6  Session.TickLoop()                     host: 0..n fixed ticks at tick_rate_hz (30), real unscaled time,
                                           double accumulator, cap from max_frame_dt_s 0.25; only At Home / In Run,
                                           unpaused, no waited write pending
      per tick: Physics.SyncTransforms → queries via IWorldQuery → Simulation rules (tick order below)
                → Physics.Simulate(tick_dt) → play-time clock += tick ms → Storms.AdvanceTo (home only)
 7  Session.Publish()                      change lists stamped with model revision → replicated state
 8  Session.FrameEndSnapshot()             host: ≤1 home snapshot per frame → ISaveQueue.Request (≤1 ms)
LateUpdate / render
 9  Presentation views                     read published state + change lists; never write state
10  HUD (UI Toolkit)                       redraw on change only; zero GC per frame
```
Gathering and Mining client targeting run after step 4 (camera look applied). Data on steps
5→7 is synchronous on the main thread; nothing in the Simulation crosses a thread.

### 2. Proposed fixed tick order (input to ADR-0005; decided in ADR-0005, Accepted 2026-11-30)

Stated already by GDDs (S&A R6, Tools R8.6, Perception R11, Creature AI R11, Valley R5):
Player Controller published state → Mining → Perception → Creature AI; Tools stow and
`pendingBegin` before the verb owner; Valley `RegrowTo` at tick start.

Proposed full in-run order for the ADR to ratify:
1. Read published player positions and flags (owner reports).
2. Tools & Gear: stow evaluation, `pendingBegin` promotion.
3. Mining (progress, breaks, `Emit` queued, contact time).
4. Perception (sprint noise, emits, due sight checks, `Woke`/`Stirred`).
5. Creature AI (acts on this tick's `Woke`; steps in creature-id order; `Damage` calls in order).
6. Hunter Escalation (rises; new hunters act next tick).
7. Oxygen (drain → refill → cap → Low/Empty; sets/clears damage rate).
8. Health & Damage rate step (last of the damage sources — H&D OQ9's recommendation; this
   settles S2-ADR's cause-of-death tie in favour of the bite).
   **Cause rule decided 2026-11-30 by the designer: when a bite and suffocation land in the
   same tick, the bite is the cause of death.** ADR-0005 must give that result, by applying
   creature damage before the oxygen/rate step (this order does) or by a cause rule that says
   the bite wins; the order of steps 5–8 is otherwise still the ADR's to ratify.
9. Run Flow outcome check (first of extraction / `Died` wins; one end event).
10. Run clock and play-time clock advance; if this advance takes the clock to or past
    `nextStormAtMs` during a run (the storm enters Passed), request a play-time note (S5,
    decided 2026-11-30).

Home tick: requests already drained → Valley `RegrowTo(clock)` → play-time clock advance →
`Storms.AdvanceTo(playTimeMs)` → `Preview()` recompute if the home changed this frame.

S5 (note lag after "Storm hit home" on a run): **decided 2026-11-30 by the designer, option
(a): a play-time note is requested when a storm passes during a run** (enters Passed), so
the note never lags "Storm hit home". It uses the existing note fields, so it needs no
save-format change; ADR-0005 places the request in the tick (step 10 above).

### 3. Event / signal path
- **Within the Simulation:** synchronous calls and returned result values in tick order; events
  (`Damaged`, `Died`, `Woke`, `Stirred`, "use ended", run end) are appended to the tick's
  change list in publish order. No C# `event` multicast inside the Simulation (determinism,
  testability).
- **Simulation → Presentation:** the change list + model revision, published once per frame
  (step 7). On a revision gap or scene load a view requests full state and buffers lists
  (S&A R8, Home HUD R2).
- **Client → host:** request envelope `{playerId, intent, args, seq:u32}` on one reliable
  ordered channel; exactly one result per request (S&A R3–R4).
- **Run Flow never calls Storms or Stash.** It raises run end; S&A's Ending Run sequence calls
  `AdvanceTo`, places the haul, calls `EndRun(outcome)`, snapshots and waits (ADR-0003 D6).

### 4. Save / load path

```
Start-up: Bootstrap → Catalog Loading→Validating→Ready ─► S&A Loading
          S&A ─► ISaveQueue.LoadAndWait()  ──(writer thread: main→backups, migrations, note)──►
          main thread: later clock wins (F1) → resolve run marker (abandoned → Clear(death),
          AdvanceTo, waited write) → Resolving → At Home
Home:     accepted request → Simulation step → change list → frame-end Snapshot() (immutable)
          → ISaveQueue.Request (newest wins) → writer: SaveDocument → text → temp, flush, replace,
          rotate backups
Run:      BeginRun(carried) + marker + runsStarted → RequestAndWait → scene load → In Run
          note every note_interval_s (30 s) → NotePlayTime
          run end → AdvanceTo → haul → EndRun → snapshot → RequestAndWait → home load
```
Each system maps its own part to and from `SaveDocument`; Save & Load frames, versions and
checks ids. The writer thread makes no engine call; path, build version and fingerprint are
captured on the main thread at open.

### 5. Initialisation order
1. `SubsystemRegistration`: reset statics (domain reload off).
2. `BeforeSceneLoad`: additively load the bootstrap scene; roots to DontDestroyOnLoad.
3. Game Data catalog: Loading → Validating → Ready (or data error screen, terminal). No Addressables on this path.
4. Input (needs `tuning.input`), Presentation registration hub hands out values at Ready.
5. Persistence store opens (lock file) — see Save & Load OQ13c: whether the title screen reads without the lock.
6. `ISessionHost.StartSolo()` (guarded until catalog Ready) → NGO host on `SinglePlayerTransport`.
7. S&A builds every Simulation system by constructor injection, then `LoadAndWait`.
8. Resolving (abandoned run, storms) → home scene load → views built from the model → At Home.

Thread boundaries: only the Persistence writer thread. Everything else is main thread.

---

## API Boundaries

Names are provisional where the ADRs say so; signatures are C# sketches of the GDD contracts,
not new decisions. Integers are used wherever a GDD demands exactness.

```csharp
// ── Foundation ────────────────────────────────────────────────────────────
public interface ISessionHost {               // ADR-0001, ADR-0014 D6/D7; only impl touches NetworkManager
    void StartSolo();                         // blocked until catalog Ready
    SessionState State { get; }
    FrozenReason Frozen { get; }              // None, NotInPlay, Paused, Saving, LaunchingRun, EndingRun
    bool OnARun { get; }
}
public readonly struct Request { public readonly PlayerId Player; public readonly IntentId Intent;
                                 public readonly RequestArgs Args; public readonly uint Seq; }
public readonly struct RequestResult { public readonly uint Seq; public readonly bool Accepted;
                                       public readonly ReasonCode Reason; public readonly long ModelRevision; }
// Invariant: handlers only enqueue; exactly one result per request; drain once per frame before ticks.

public interface IWorldQuery {                // ADR-0014 D8 is the one definition; declared in Simulation,
                                              // implemented on the host by HostWorldQuery (Authority)
    // Facts only; called inside the tick after T0's sync; ADR-0008 masks; zero allocation.
    // HeardNoise and PathDistance are retired (Perception hears by straight distance; TryPath/HasPathTo).
    bool HasLineOfSight(in Vec3d from, in Vec3d to);                              // mask Static
    DrillHitResult DrillHit(in Vec3d origin, in Vec3d direction, double range);   // mask Drill
    bool CastDown(in Vec3d from, double maxDistance, out Vec3d hitPoint, out Vec3d hitNormal); // mask Solid
    bool FirstSolidHit(in Vec3d from, in Vec3d to, out Vec3d hitPoint);           // mask Solid
    // Navigation: shape fixed by ADR-0014, implemented by ADR-0011 (safe ground excluded for creatures).
    bool TryPath(in Vec3d from, in Vec3d to, AgentKind agent, PathBuffer into);
    bool HasPathTo(in Vec3d from, in Vec3d to, AgentKind agent);
    bool SampleNav(in Vec3d point, double maxDistance, AgentKind agent, out Vec3d onNav);
}   // DrillHitResult, AgentKind, PathBuffer: ADR-0014 D8. A signature change amends ADR-0014.

public interface ICatalog { long Revision { get; } ulong Fingerprint { get; } }  // injected as plain config per system

// ── Core ──────────────────────────────────────────────────────────────────
public interface IContainers {                // Ore & Item Economy; only inside an accepted request
    OpResult Add(ContainerId c, ItemId id, int n, SourceId src);
    OpResult Take(ContainerId c, ItemId id, int n, SinkId sink);
    OpResult Move(ContainerId from, int slot, ContainerId to, int n);
    OpResult TakeCost(ReadOnlySpan<CostLine> cost, ReadOnlySpan<ContainerId> sources, SinkId sink);
    OpResult Exchange(ReadOnlySpan<CostLine> cost, ReadOnlySpan<ContainerId> sources,
                      ItemId outId, int outN, ContainerId target);   // atomic
    OpResult Clear(ContainerId c, SinkId sink);
    OpResult Remove(ContainerId c);                                   // refuses not_empty
}   // zero managed allocation (Economy AC34); OpResult = (count, reason)

public interface IHealth {
    DamageOutcome Damage(PlayerId p, int amount, in DamageCause cause); // Applied/Lethal/IgnoredDead/RefusedNoRun/Malformed
    void SetDamageRate(PlayerId p, int hpPerSecond, in DamageCause cause);
    bool IsDead(PlayerId p);
}
public interface INoise { void Emit(NoiseKind kind, in Vec3d at, PlayerId by); }   // Perception
public interface IPackLoad { double Fill { get; } double SprintSlow { get; } double WalkSlow { get; } }
public interface IValleyLayout {
    FootprintResult CheckFootprint(ReadOnlySpan<OrientedBox> boxes, bool touchesGround);
    Placement PlacementFor(in Vec3d position, PlacementReason reason);
}

// ── Feature ───────────────────────────────────────────────────────────────
public interface IStructureDamage {           // Building → Storms only (ADR-0003)
    StormResult SimulateStorm(int strength);  // pure, scratch overlay
    StormResult ApplyStorm(int strength);     // simulate + commit; lists ascending by id
}
public interface IShelter { bool IsSheltered(PieceId id); bool IsHomeReady(); }
public interface IStashClearing { void ClearStash(PieceId id, bool remove); ExposedSummary ExposedStashes(); }
public interface IStorms {
    StormReport AdvanceTo(long playTimeMs);   // ≤1 storm per call; called only by S&A
    StormPreview Preview();                   // never touches generator, clock, stats or model
}
public interface IRunFlow { RunEndEvent? Pending { get; } }  // raises only; S&A runs Ending Run
public interface IHomeSimulation {            // façade assembled by S&A; holds no rules
    RequestOutcome Handle(in Request r);
    SaveModel Snapshot();                     // immutable; ≤1 ms at 2,000 pieces
}

// ── Persistence (ADR-0003 Key Interfaces, unchanged) ───────────────────────
public interface ISaveQueue {
    Task<LoadResult> LoadAndWait();           // no time-out
    void Request(SaveModel snapshot);         // newest wins
    Task<WriteOutcome> RequestAndWait(SaveModel snapshot);
    void NotePlayTime(long playTimeMs);
    Task Drain();
    event Action<WriteFailure> Failed;        // raised on main thread
}

// ── Presentation ─────────────────────────────────────────────────────────
public interface IInteractArbiter {           // client-side; owned by Input (ADR-0006)
    void Offer(in InteractOffer offer);       // owner, id, distance, inRange, surface|volume
    InteractOffer? Winner { get; }            // in range first, then nearest, surface beats volume
}
```

**Invariants callers must respect**
- Every state change goes through an accepted request on the host; Presentation never writes.
- Simulation types never hold a `UnityEngine.Object`, a Netcode type, or a float where the GDD says double/int.
- `AdvanceTo` has exactly the call sites ADR-0003 D6 / Storms R6 list; never during a run.
- Container ops run only inside one Simulation step; one step equals one snapshot.

**Guarantees modules give**
- Deterministic results from saved state + tuning (Storms, Perception, Creature AI per den, Hunter per seed).
- Result lists sorted ascending by id; reason codes from closed sets in documented precedence.
- Zero managed allocation in the hot paths the GDDs mark binding (Economy AC34, Tools AC40, Home HUD AC28).

**Engine-type check:** `Task` here is plain .NET (main-thread continuation via the queue's injected scheduler, ADR-0003). No `MonoBehaviour`, `Vector3` or NGO type crosses a Simulation boundary; `Vec3d` is the project's own double struct, narrowed to `Vector3` at the engine boundary (Player Controller R1).

---

## ADR Audit

### Quality check (resynced 2026-12-03 from `architecture-review-2026-12-03.md` and the pre-production gate fixes)

Every ADR below has an Engine Compatibility section naming editor 6000.3.29f1, a GDD Requirements Addressed table and an ADR Dependencies section; all 15 are Accepted; the dependency graph has no cycle (`adr-dep-graph.sh`, 15 ADRs, 62 edges, 2026-12-03).

| ADR | Status | Amended by / amends | Notes |
|---|---|---|---|
| ADR-0001 Network model | Accepted | amended by ADR-0014 | Its Engine Compatibility row cites the NGO 3.2.1 manual; the installed version is 2.14.0 and ADR-0014 governs (note under its Status, 2026-12-01). |
| ADR-0002 Persistence | Accepted | amended by ADR-0003, ADR-0015 | Write path and serializer now ADR-0015's. |
| ADR-0003 Home & storm persistence | Accepted | amended by ADR-0013 | Format-1 fields now ADR-0013's. |
| ADR-0004 Data catalog, bootstrap, assemblies, layout bake | Accepted | note 2026-12-03 | V1–V10 PASS; NGO row updated to 2.14.0 (2026-12-01); stale "acceptance is the designer's" drafting note updated (2026-12-03). Advisory: `SHA256Managed` is obsolete in modern .NET; the `IHash256` seam allows a fallback. |
| ADR-0005 Tick entry, tick order, determinism | Accepted | D6 amended 2026-12-01 | S1-bis PASS; D6 adds `spotjitter32/1` for Home Valley F5 (TR-valley-007). |
| ADR-0006 Input and interact arbiter | Accepted | — | Input spike pending. |
| ADR-0007 Reference machine and budgets | Accepted | amended 2026-12-01, 2026-12-03 | Budgets added for TR-economy-011, TR-tools-012, TR-mining-008, TR-oxygen-007; `tick_rate_hz` no longer called provisional; storm 1% low aligned to 16.6 ms. 2026-12-03: ADR-0011's navigation rows added and `Nav.*` markers named; grounding `SampleNav` ceiling ≤ 0.005 ms so the Creature AI nav share sums to 0.43 ms of 0.5 ms. Verification 1 (`ProfilerRecorder`/`FrameTimingManager` on IL2CPP) open. |
| ADR-0008 Physics mode and player controller | Accepted | — | Controller spike V1–V6 (incl. IL2CPP) open. |
| ADR-0013 Save format v1 | Accepted | amends ADR-0003 | — |
| ADR-0014 Network amendment: tick, scenes, replication, `IWorldQuery` | Accepted | amends ADR-0001 | Network spike items 1–6 before the first networked story; 7 (NetworkTransform apply stage, owner authority) before Tier 2a. S&A R9 revised to match D2 (2026-12-01). Amended 2026-12-03: D4's run events gain `HunterRose{level}`. |
| ADR-0015 Save write path and serializer | Accepted | amends ADR-0002 | W1–W9 spike (IL2CPP) open. |
| ADR-0009 UI Toolkit HUD framework | Accepted 2026-12-01 | — (spiked 2026-12-01) | Covers its gap TRs (architecture review 2026-12-01). |
| ADR-0010 Home rendering and URP feature set | Accepted 2026-12-01 | amended 2026-12-03 (spiked 2026-12-01) | Covers its gap TRs (architecture review 2026-12-01). 2026-12-03: dependency cycle with ADR-0012 removed; D5 home ambient write rule and reflection cubemap owner; D9's change-frame line names lighting-blend frames; the one-step reflection swap is art-director look item (h). |
| ADR-0011 Asteroid navigation and host world queries | Accepted 2026-12-01 | implements ADR-0014 D8's nav members; amended 2026-12-03 | Spiked 2026-12-01 (N1, N2, N6, N9). 2026-12-03: D4's grounding `SampleNav` ceiling ≤ 0.005 ms (6 × 0.05 + 26 × 0.005 = 0.43 ms of 0.5 ms); D8's `rise_sample_m` has a value (Hunter Escalation, 1.0 m). |
| ADR-0012 Run scene presentation | Accepted 2026-12-01 | note 2026-12-03 (spiked 2026-12-01) | Covers its gap TRs (architecture review 2026-12-01). 2026-12-03: `HunterRose{level}` named via ADR-0014 D4; stale follow-up lines updated. |

No Accepted ADR is invalid for the pinned engine, and no two conflict. The 2026-12-03 review's advisories A1–A4 are fixed (A1 and ADR-0008's status text in `3a14e50`; A2–A4 by the 2026-12-03 pre-production gate fixes above).

### Traceability coverage (summary; per-TR detail in `requirements-traceability.md`)

Counts from `architecture-review-2026-12-03.md` (272 TRs, registered in `tr-registry.yaml`; 15 Accepted ADRs, after the 2026-12-03 amendments). Updated 2026-12-03 by `/architecture-review`; the counts only, no decision changed here.

| Coverage | Count | Notes |
|---|---|---|
| Covered by an Accepted ADR | 240 | ADR-0001–0015 |
| No ADR needed (rule fully specified by its GDD) | 32 | |
| Partial | 0 | TR-hunter-007 closed by the ADR-0014 D4 `HunterRose{level}` amendment (2026-12-03) |
| Gap (no ADR) | 0 | |
| **Total** | **272** | |

---

## Required ADRs

Numbers are suggestions; `/architecture-decision` assigns them. Every new ADR is written as
**Proposed**; acceptance is the designer's. **Decided 2026-11-30 by the designer: each ADR is
brought to the designer as it is written; none is accepted automatically.** The ADR-0003
save-format amendment (row 4) is written as its own ADR, ADR-0013, because numbers 0004–0012
are held by this list.

### Must have before MVP code starts (Foundation & Core)

| # | ADR | Covers | Why first |
|---|---|---|---|
| 1 | **ADR-0004 Game data catalog: format, bootstrap, assemblies, layout bake** (GD&T OQ1/OQ10, Valley OQ4, Asteroid layout record). **Accepted 2026-11-30 (designer); drafted 2026-11-30 as `adr-0004-data-catalog-format-and-layout-bake.md`, Proposed** (strict JSON rules data, hand-written reader, engine-free Core/Simulation with own `Vec3d`, explicit layout bake with CI re-bake check) | TR-data-001…015, TR-valley-001/002, TR-asteroid-001/004 | Every system takes its config from it; GD&T says "before the first data story". |
| 2 | **ADR-0005 Simulation tick: entry point, fixed tick order, determinism primitives** (S2-ADR, S5, H&D OQ9, Oxygen OQ8, Storms OQ2 PRNG, hash64/FNV) — *Accepted Risk 4*. S2-ADR and S5 decided 2026-11-30 by the designer (the bite is the cause of death; a note when a storm passes during a run); the ADR records them in the order. **Accepted 2026-11-30 (designer); drafted 2026-11-30 as `adr-0005-simulation-tick-order-and-determinism.md`, now Accepted** (one PlayerLoop entry at the head of `Update` after NGO's `EarlyUpdate` receive; frame pipeline P1–P8; tick order T0–T11 / H2–H5; bite cause rule; 30 Hz; generator `pcg32/1`, `hash64/1`, FNV-1a 64; oxygen in integer thousandths of a tick) | TR-session-007/008, TR-health-003/004, TR-oxygen-002, TR-perception-001, TR-creature-006/007, TR-tools-005, TR-storms-002/003, TR-runflow-004/006 | Accepted Risk: "the tick-order ADR … before Pre-Production". Fixes cause-of-death ties. |
| 3 | **ADR-0001 amendment: tick entry stage, scene flow under host, replication of data models, revised `IWorldQuery`** (S&A OQ1, Building OQ2, Economy OQ11). **Accepted 2026-11-30 (designer); drafted 2026-11-30 as ADR-0014, `adr-0014-network-model-amendment-tick-scenes-replication-world-query.md`, now Accepted** (amends ADR-0001 against NGO 2.14.0: tick from ADR-0005's entry; only `SessionLink` and `Player` are networked objects, everything else published as data through one mirror; host `NetworkSceneManager` Single loads; owns `IWorldQuery`, seven members) | TR-session-006/009/015/016, TR-building-010, TR-pack-009 | ADR-0001 itself says these "must be recorded as an amendment". |
| 4 | **ADR-0003 amendment: save-format v1 fields** (profileSeed, previousStormAtMs, int64-ms clocks, note `onRun`/`launchClockMs`, `salvage`, lattice anchors as ints, `nextStructureId`, canonical edge key, gather spots, PRNG named) — *Accepted Risk 4*. **Decided 2026-11-30 by the designer; drafted as `adr-0013-save-format-v1-amendment.md`, now Accepted** | TR-save-002/003/013, TR-storms-002/010, TR-building-002/003, TR-valley-009, TR-stash-010, TR-runflow-004 | "before the first note story"; format v1 freezes at the first save story. |
| 5 | **ADR-0002 amendment: Windows write path and serializer** (Save & Load OQ13 a, c, d, e; OQ1; OQ17 hand-written JSON writer) — *Accepted Risk 4*. **Accepted 2026-11-30 (designer); drafted 2026-11-30 as `adr-0015-save-write-path-and-serializer.md`, now Accepted** (save root `persistentDataPath/Saves`; temp → `Flush(true)` → `File.Replace` to `bak0` → rotate; idempotent reconcile; ADR-0004 reader + streaming writer, no Newtonsoft; spike W1–W9 still to run) | TR-save-002/005/006/007/015 | "before the first save story". |
| 6 | **ADR-0006 Input architecture and Interact arbiter ownership** (Input OQ15/OQ16, Gathering OQ7) — *Accepted Risk 4* | TR-input-001…012, TR-gathering-001/002, TR-pack-005 | Owner must be named "before epics". Recommendation: Input owns the arbiter and the `InteractBlock` mask (it is client-side, per-frame, and already owns contexts); offering systems register offers. TD to confirm. **Owner confirmed by TD 2026-11-30 (Input); drafted as `adr-0006-input-and-interact-arbiter.md`, Accepted 2026-11-30** |
| 7 | **ADR-0007 Reference machine and performance budgets** — *Accepted Risk 4*. **Machine named 2026-11-30 by the designer (the designer's PC); drafted as `adr-0007-reference-machine-and-performance-budgets.md`, now Accepted** | every "min-spec"/"dev PC" AC: TR-building-008, TR-storms-008, TR-stash-007, TR-creature-009, TR-perception-008, TR-health-007, TR-valley-012, TR-gathering-014, TR-homehud-004, TR-runhud-007, TR-data-015, TR-save-014, TR-player-013 | Twelve GDD ACs cite an unnamed machine; GDDs disagree between "dev PC", "target PC" and "min-spec". Names the machine, frame budget split, and the 2,000-piece / 1 ms snapshot spike as stories. |
| 8 | **ADR-0008 Physics simulation mode and player controller** (S&A R9, Player Controller OQ27/OQ17). **Accepted 2026-11-30 (designer); drafted 2026-11-30 as `adr-0008-physics-mode-and-player-controller.md`, now Accepted** (`SimulationMode.Script` in project settings; frame sync on every peer, sync + `Simulate` per host tick; CharacterController from ADR-0005's `LocalMovement` slot; teleport = toggle + `SyncTransforms`; layer/mask table) | TR-session-009, TR-player-001…004/009 | Player Controller is Core and built in Milestone A's first sprint; engine calls unverified. |

### Should have before the relevant system is built

| # | ADR | Covers | Before |
|---|---|---|---|
| 9 | **ADR-0009 UI Toolkit HUD framework** — **Accepted 2026-12-01 (designer)** (Home HUD OQ13/OQ8/OQ6: focus graph, zero-GC text, shared components, localisation tables, UI scale) | TR-homehud-001…013, TR-runhud-001…007, TR-input-002 | first HUD story (Milestone A) |
| 10 | **ADR-0010 Home rendering: piece views, stash contents instancing, URP feature set** — **Accepted 2026-12-01 (designer)** (art director's URP list, Stash F3 4,800 models, Building views) | TR-stash-006/007, TR-building-014/015, TR-storms-012, TR-valley-011/013 | first Building view story |
| 11 | **ADR-0011 Asteroid navigation and host world queries** — **Accepted 2026-12-01 (designer)** (Asteroid OQ1, Creature AI OQ2, Perception OQ4: scene-loaded nav vs baked data; route graph build) | TR-asteroid-002/003/006, TR-creature-003/004/009, TR-hunter-003, TR-runflow-010, TR-perception-003/005 | first Creature AI story (Milestone B) |
| 12 | **ADR-0012 Run scene presentation: lighting zones, hunter light dim, low-health post weight** — **Accepted 2026-12-01 (designer)** | TR-asteroid-008, TR-hunter-007, TR-runhud-005 | first asteroid art story |

ADR-0009–0012 were all Accepted 2026-12-01 by the designer.

### Can defer to implementation
Storm VFX/sky technique; audio mixer layout and cue routing (Audio is Vertical Slice);
localisation pipeline details beyond the string-table contract; co-op replication chunking,
per-player `carried`, co-op pause (Tier 2a, co-op ADR); Addressables (not in the manifest and
not needed for MVP content — GD&T forbids it on the catalog path).

---

## Architecture Principles

1. **One truth, on the host, in plain C#.** Rules live in `StarHaul.Simulation`, which compiles
   without the engine or Netcode; the Authority tier only gates, applies and publishes;
   Presentation never writes (ADR-0001). Solo is a one-player host — there is no offline path.
2. **Model first, scene second.** The home, the valley and the asteroid are data records; the
   host decides placement, shelter and storms without a loaded scene, and views are rebuilt
   from the model (ADR-0003 D1/D7, Building lenses, Valley R7).
3. **Deterministic and integer where it matters.** Fixed tick on real unscaled time, play time
   in int64 ms, named PRNGs with saved state, ascending-id ordering, no `Time.timeScale`, no
   engine RNG or hash in rules. Replays from a save give identical reports.
4. **One step, one snapshot, one writer.** Every accepted change is one Simulation step and at
   most one snapshot per frame; one background writer owns the disk; waited writes fail closed
   (ADR-0002/0003).
5. **Data-driven and validated at boot.** Every number is catalog data, validated by the same
   checks in CI and at start-up; a failing catalog stops the game rather than running wrong.
6. **Budgets are measured, not assumed.** Hot paths are zero-alloc and carry profiler markers;
   every perf AC is measured on one named reference machine (ADR-0007).

---

## Open Questions

Resynced 2026-12-01: QQ-01–06 and QQ-08 are settled by Accepted ADRs; QQ-09 and QQ-10 by designer decisions; QQ-12 stays open. Resynced 2026-12-03: QQ-07 and QQ-11 are answered by ADR-0011 D1 and ADR-0010 D4/D5.

| ID | Question | Priority | Resolution path |
|---|---|---|---|
| QQ-01 | Save-format v1 fields missing from ADR-0003 (profileSeed, previousStormAtMs, int64 ms, note `onRun`/`launchClockMs`, salvage, lattice anchors, `nextStructureId`, edge key, gather spots, PRNG algorithm). **Decided 2026-11-30 by the designer: every field already approved for format 1, plus integer anchors, the gather spots and a named generator, written as plain JSON integers for 64-bit values.** The generator's algorithm itself is still the first Storms story's (or ADR-0005's) pick, before format 1 freezes. **ADR-0005 (Accepted, 2026-11-30) names it: `pcg32/1`, state `[state, inc]` as two int64 words.** | High | **Settled:** ADR-0013 (Accepted 2026-11-30) |
| QQ-02 | Which machine is the reference / minimum spec? GDDs say "dev PC", "target PC" and "min-spec". **Decided 2026-11-30 by the designer: the designer's PC (Intel Core i9-10850K, NVIDIA GeForce RTX 5060 Ti, 64 GB RAM, Windows 11 Pro) is the single reference machine; a lower minimum spec is a later decision.** | High | **Settled:** ADR-0007 (Accepted 2026-11-30, amended 2026-12-01); budgets measured later |
| QQ-03 | Who owns the client-side Interact arbiter and `InteractBlock` mask? (recommended: Input) **Named by the technical director 2026-11-30: Input; ADR-0006 Accepted 2026-11-30.** | High | **Settled:** ADR-0006 (Accepted 2026-11-30) |
| QQ-04 | Tick order for Oxygen, H&D rate step, Hunter, Run Flow; S2-ADR tie (recommended: rate step last, bite wins); S5 (recommended: note on storm Passed during a run). **S2-ADR and S5 decided 2026-11-30 by the designer: the bite is the cause of death; a play-time note is written when a storm passes during a run.** The rest of the order stays open. **Decided 2026-11-30 (Accepted) in ADR-0005 D3/D4:** T5 Creature AI → T6 Hunter → T7 Oxygen → T8 rate step → T9 Run Flow, plus a cause rule (a non-lethal bite then lethal suffocation in one tick still names the bite); the note on storm Passed is T11. | High | **Settled:** ADR-0005 (Accepted 2026-11-30) |
| QQ-05 | Windows atomic replace when no main file exists; title screen reading without the lock; archive atomicity; drain timeout owner. **Answered in ADR-0015 (Accepted, 2026-11-30): first write by `File.Move`, every crash point repaired by reconcile; the title screen reads nothing and only a hosting process opens the store; archive by one `Directory.Move` of `current/`; S&A's `quit_drain_timeout_s` owns the drain.** | High | **Settled:** ADR-0015 (Accepted 2026-11-30) |
| QQ-06 | Simulation assembly with `noEngineReferences: true` and an own `Vec3d` type, or engine maths allowed? **Decided in ADR-0004 (D4), Accepted 2026-11-30: engine-free `StarHaul.Core` and `StarHaul.Simulation`, own `Vec3d`/`Vec2d` (double), narrowed to `Vector3` only at the engine boundary.** | Medium | **Settled:** ADR-0004 (Accepted 2026-11-30) |
| QQ-07 | Host navigation: query Unity NavMesh with the asteroid scene loaded (solo-true), or baked scene-independent data? **Answered by ADR-0011 D1 (Accepted 2026-12-01): Unity NavMesh queried on the host with the run scene loaded; no scene-independent data.** | Medium (Milestone B) | **Settled:** ADR-0011 D1 (Accepted 2026-12-01) |
| QQ-08 | Oxygen `o` as integer thousandths or double with tolerance (Oxygen OQ8). **Decided 2026-11-30 (Accepted) in ADR-0005 D7: integer, `long` thousandths of a tick (`o_mt`); seconds only for display.** | Medium | **Settled:** ADR-0005 (Accepted 2026-11-30) |
| QQ-09 | Stash OQ2: removing a non-empty stash — refuse, or move contents to the pack (ADR-0003 allows either). **Decided 2026-11-30 by the designer: refused, "Empty it first" (moving the contents to the pack could overflow it).** | Medium | Done (Stash OQ2, Building OQ9) |
| QQ-10 | Systems 25–28 in or out of the MVP estimate (Accepted Risk 3) — affects whether Audio/Visual Feedback ADRs move up. **Decided 2026-11-30 by the designer: systems 25–28 are out of Milestone A; `/estimate` counts the ADR and engine-spike work (likely a few months).** | Medium | `/estimate` (scope fixed) |
| QQ-11 | Unity Terrain vs authored meshes for the valley (Valley OQ8); VFX Graph on URP; grass wind at 60 fps. **Answered by ADR-0010 (Accepted 2026-12-01): D4 Unity Terrain with mesh trees, project-owned instanced grass and one global wind state; D5 rain on VFX Graph. Engine checks R6–R9 stay gated before their first stories.** | Low | **Settled:** ADR-0010 D4/D5 (Accepted 2026-12-01) |
| QQ-12 | Stale line: Stash R5 says the HUD hides the forecast during unpacking; HUD R3/R11 say dimmed, never hidden. | Low | Stash GDD one-line fix |

---

## Appendix A: Technical Requirements Baseline

Extracted from 24 GDDs | 272 total requirements | 272 registered in `tr-registry.yaml` by `/architecture-review` 2026-12-01
(The "Covered by" column below is the 2026-11-30 baseline; current coverage per TR is in
`requirements-traceability.md`.)

Coverage key: **A1/A2/A3** = ADR-0001/0002/0003 as Accepted; **A1+ / A2+ / A3+** = needs that
ADR's amendment; **P4–P12** = proposed ADR number from Required ADRs; **—** = implementation
detail, no ADR needed.

### Game Data & Tuning (data)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-data-001 | Four record classes: definitions, `tuning.<system>`, `limits.*`, `layout.*` (R1–R4) | Core | P4 |
| TR-data-002 | Tuning record schema; set constraints; floats are 64-bit everywhere (R3, R5) | Core | P4 |
| TR-data-003 | Immutable catalog; rules view (no engine types) vs display view (R7, R8) | Core | A1, P4 |
| TR-data-004 | Instance catalog; `BeforeSceneLoad` bootstrap scene; statics reset at `SubsystemRegistration` (R8, R11) | Core | P4 |
| TR-data-005 | Registration hub; nothing reads tuning in Awake/OnEnable/Start (R8) | Core | P4 |
| TR-data-006 | Catalog lifecycle; guard blocks `StartSolo` and `LoadAndWait` until Ready | Core | P4 |
| TR-data-007 | 10 ordered validation checks, structured failures, CI EditMode test, editor OnValidate (R9) | Core | P4 |
| TR-data-008 | Catalog and error screen load with no Addressables; CI data-asset list (R11) | Core | P4 |
| TR-data-009 | Release reads shipped content only; no rules in remote content (R11) | Core | P4 |
| TR-data-010 | Constructor injection; test factories; no asset loading in tests (R10) | Core | A1 |
| TR-data-011 | Out-of-Simulation readers pick up a new revision next frame (R10) | Core | P4 |
| TR-data-012 | Live tuning: dev-gated assembly, change queue, revision n+1, solo only (R12) | Core | P4 |
| TR-data-013 | Fingerprint: SHA-256 of canonical bytes, IL2CPP-safe, golden test (R13) | Core/Networking | P4 |
| TR-data-014 | Save carries no tuning; retired/released id lists with CI checks (R12.6, R14) | Save | A2, P4 |
| TR-data-015 | Seconds→ms as double; catalog load ≤0.5 s median on reference machine (AC33) | Core | P4, P7 |

### Session & Authority (session)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-session-001 | Solo = NGO host on single-player transport; no offline path (R1) | Networking | A1 |
| TR-session-002 | Simulation-owned `playerId`, never NGO client id (R2, R3) | Networking | A1 |
| TR-session-003 | Request envelope with u32 seq; reliable ordered; duplicate/unknown/malformed (R3, R5) | Networking | A1+ |
| TR-session-004 | Handlers enqueue; one drain per frame before ticks; check order; one result per request (R4) | Core | A1+ |
| TR-session-005 | Closed session state machine and intent×state matrix; frozen and on-a-run flags (R3, R5) | Core | A1+ |
| TR-session-006 | Model vs catalog revision; full resync on gap; chunking TBD (R4, R8) | Networking | A1+ |
| TR-session-007 | Fixed tick on real unscaled time, 30 Hz, cap; not FixedUpdate/NGO tick (R6, F1) | Core | P5, A1+ |
| TR-session-008 | In-run tick order partly fixed; rest pending tick-order ADR (R6) | Core | P5 |
| TR-session-009 | `SimulationMode.Script`; SyncTransforms → queries → rules → Simulate; no Rigidbody dynamics (R9) | Physics | P8 |
| TR-session-010 | NavMesh path/sample queries; agent never moves; root motion off (R9) | Navigation | P11 |
| TR-session-011 | Pause is an explicit flag, never timeScale; runInBackground; focus auto-pause (R9) | Core | A3, P5 |
| TR-session-012 | Play-time clock int ms; `AdvanceTo` after each home tick; note every interval (R7, F2) | Core | A3+ |
| TR-session-013 | Sole `ISaveQueue` caller; ≤1 snapshot/frame; waited writes, retry F3, unsaved-changes block (R10) | Save | A3 |
| TR-session-014 | Builds Simulation from catalog; `IHomeSimulation`; implements `IWorldQuery` (R11) | Core | A1, A3 |
| TR-session-015 | Run start/end sequences; plain-C# testable; scene change under host deferred (R12) | Core | A3, A1+ |
| TR-session-016 | Quit: `wantsToQuit`, drain, `NetworkManager.Shutdown`, re-entry guard (R13) | Networking | A1+, A2+ |

### Input (input)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-input-001 | Named actions only; Input System; per-frame snapshot is the only read path (R1) | Input | P6 |
| TR-input-002 | UI actions via UI module only in Panel/Run Pack/Menu; custom UI map (R1, R2, R10) | Input/UI | P6, P9 |
| TR-input-003 | Context stack recomputed per frame; Locomotion group stays live (R4) | Input | P6 |
| TR-input-004 | Release held buttons on context change/focus loss; busy cue throttle (R5) | Input | P6 |
| TR-input-005 | Processed in Update before listeners; press delivered once (R3) | Input | P5, P6 |
| TR-input-006 | Positional bindings with layout-localised names (R6) | Input | P6 |
| TR-input-007 | Rebinding with conflict check; overrides as player settings (prefs), never the save (R7) | Input/Save | A2, P6 |
| TR-input-008 | Settings applied pre-delivery; `ClearToggle`, `Disarm` (R8) | Input | P6 |
| TR-input-009 | Holds timed in real time with grace; arm-then-confirm (R9) | Input | P6 |
| TR-input-010 | KB+M only in MVP; gamepad ignored without error (R10) | Input | P6 |
| TR-input-011 | Cursor lock in On Foot/Build; first delta discarded (R11) | Input | P6 |
| TR-input-012 | Reads `tuning.input` every frame; raw mouse counts; scroll step cap (F4, F5) | Input | P4, P6 |

### Ore & Item Economy (economy)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-economy-001 | Holdable fields `stack_max`, `worth`, `family`, `tier`; slot = id + count (R1, R3, R5) | Core | P4 |
| TR-economy-002 | Container model: ids, owner, slots, stack scale, accepts, overflow (R4) | Core | A3 |
| TR-economy-003 | Closed op set with (count, reason) results and reason precedence (R6) | Core | A1 |
| TR-economy-004 | Ops only inside an accepted request; one step = one snapshot (R6) | Core/Save | A1, A3 |
| TR-economy-005 | Session conservation ledger, never saved (R7) | Core | — |
| TR-economy-006 | Named faucet/sink table incl. death, storm, left-in-world, removed-at-load (R8, R10) | Core | A3 |
| TR-economy-007 | Request touches only own carried + shared containers (R4, OQ10) | Networking/Save | A1 |
| TR-economy-008 | Save slot shape by stable id; load order; salvage for overflow (R4, R6, R8) | Save | A2, A3+ |
| TR-economy-009 | 64-bit integer worth maths; at-risk worth computed at catalog load (R9) | Core | P4 |
| TR-economy-010 | Blocking EditMode catalog test + advisory ore pacing report (R13) | Core | P4 |
| TR-economy-011 | Zero allocation over 10,000 ops on a 200-slot container; <10 ms advisory (AC34–35) | Core | P7 |
| TR-economy-012 | Rules are plain C#, unit-testable without Unity | Core | A1 |
| TR-economy-013 | Container replication: absolute slot values, snapshot on join, no prediction (OQ11) | Networking | A1+ |

### Home Valley (valley)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-valley-001 | Baked `layout.valley` record; host never reads the scene (R7) | Core | P4 |
| TR-valley-002 | Authoring-time validator naming rule and id (R7, AC1–3, AC39) | Core | P4 |
| TR-valley-003 | `CheckFootprint` from baked data: oriented box vs clearance cylinder (R2) | Core/Physics | A3, P4 |
| TR-valley-004 | `PlacementFor(position, reason)` with fallback to nearest clear arrival point (R3) | Core | P4 |
| TR-valley-005 | Gather-spot model and `TakeFromSpot` (R4, R5) | Core | — |
| TR-valley-006 | `RegrowTo(clock)` at tick start, on load and on return; no Storms dependency (R5) | Core | P5 |
| TR-valley-007 | Deterministic regrow jitter: FNV-1a + murmur3 fmix32 (F5) | Core | P5 |
| TR-valley-008 | Lifecycle Not loaded / At home / Dormant; state kept in session during a run | Core | A3 |
| TR-valley-009 | Save only non-Full spots in format v1 (R8) | Save | A3+ |
| TR-valley-010 | Bounds box, kill height, rim-wall collider, steep slopes (R6) | Physics | — |
| TR-valley-011 | Live menu view camera at 60° FOV, framing at 16:9 and 4:3 (R9) | Rendering/UI | P10 |
| TR-valley-012 | `RegrowTo` (48 spots) and `CheckFootprint` (8 boxes) <0.05 ms median, min spec | Core | P7 |
| TR-valley-013 | No day/night; storm look on one horizon; terrain vs meshes open (R1, OQ8) | Rendering | P10 |

### Player Controller (player)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-player-001 | Owner-client CharacterController in Update after Input, before ray consumers (R1, R3) | Physics/Core | A1, P8 |
| TR-player-002 | Fixed 12-step per-frame pipeline (R3) | Core | P8 |
| TR-player-003 | Capsule/step/slope/skin values; custom SphereCast + Raycast ground check (R2) | Physics | P8 |
| TR-player-004 | dt clamp 0.1 s; maximum timestep ≥0.2 s (F6, OQ27) | Core | P8 |
| TR-player-005 | Tuning held as double, narrowed at the engine boundary; live reload next frame (R1) | Core | P4 |
| TR-player-006 | Publishes view ray, sprinting/moving (later sneaking) flags every frame (R4, R7) | Core | — |
| TR-player-007 | Reports feet, yaw, pitch, flags each tick; owner-authoritative (R8) | Networking | A1 |
| TR-player-008 | Reads only frozen flag, on-a-run, pack load, canister flag, dead (R4, R5, R10) | Core/Input | — |
| TR-player-009 | Placement and unstuck rules; penetration query; fade (R9) | Physics/UI | P8 |
| TR-player-010 | Controller states incl. Inactive across scene change (R10) | Core | — |
| TR-player-011 | First-person camera, FOV setting, separate hands layer, reduce motion (R11) | Rendering | P10 |
| TR-player-012 | Input contexts; raw look; pitch ±77° (R1, R6) | Input | P6 |
| TR-player-013 | Movement maths ≤0.05 ms avg, ≤0.2 ms worst over 600 frames (AC46) | Core | P7 |

### Save & Load (save)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-save-001 | One JSON document; host's writer only; separate play-time note (R1) | Save | A2, A3 |
| TR-save-002 | Culture-invariant numbers; lossless int64 literals; int64 ms clocks (R1, OQ11, OQ17, AC44) | Save | A2+, A3+ |
| TR-save-003 | v1 top-level parts incl. profileSeed, previousStormAtMs, salvage, nextStructureId (R2) | Save | A3+ |
| TR-save-004 | Each system maps its part to `SaveDocument`; Save & Load frames and versions (R2) | Core | A2 |
| TR-save-005 | Temp, flush, replace, 3 backups, lock; recovery outcomes 1–4 (R3) | Save | A2+ |
| TR-save-006 | Writer thread calls no engine API; path/version/fingerprint captured at open (R3) | Core | A3 |
| TR-save-007 | Lock held Loading→Closed; Play Mode exit release; static reset (R3, AC51) | Core | A2+ |
| TR-save-008 | Store state machine; ≤1 snapshot + 1 note pending; retry with whole model | Save | A3 |
| TR-save-009 | Per-write retry budget; constraint vs waited-write timeout, CI-checked (R9, F4) | Save | A3 |
| TR-save-010 | `LoadAndWait` results and notice order (R4) | Save/UI | A2, A3 |
| TR-save-011 | Retired/unknown ids per field; recovered copy; nothing destroyed (R5) | Save | A2 |
| TR-save-012 | Pure N→N+1 migrations with sample saves; a throwing migration refuses (R6) | Save | A2 |
| TR-save-013 | Note fields incl. `onRun`, `launchClockMs`; later clock wins (R7) | Save | A3+ |
| TR-save-014 | `LoadAndWait` <1 s and file <1,024 KB at 2,000 pieces (AC25, F3) | Save | P7 |
| TR-save-015 | New game archives files and draws a new profileSeed (R8) | Save | A2+ |

### Pack (pack)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-pack-001 | Pack is container `carried.<playerId>.pack`, 16 slots; saved at home only (R1) | Core/Save | A3 |
| TR-pack-002 | Every change is an Economy op in an accepted request (R2–R4) | Core/Networking | A1 |
| TR-pack-003 | `PickUp/Drop/Discard` with refusal order (R4, R5) | Networking | A1 |
| TR-pack-004 | Loose world units with ids; left-in-world sink at scene end (R5) | Core/Physics | — |
| TR-pack-005 | Pick-up targeting nearest to crosshair ray, regrab grace (R4) | Physics/Input | P6 |
| TR-pack-006 | Deterministic drop target shown before the press (R5) | Core/UI | — |
| TR-pack-007 | Injected pack-load interface; speed factor on a run only (R6, F1, F2) | Core | — |
| TR-pack-008 | Glow fraction, presentation only (F3) | Rendering | P10 |
| TR-pack-009 | Pack published and replicated; client keeps a copy (R11) | Networking | A1+ |
| TR-pack-010 | Pack states and panel modality by session state (R9) | UI/Input | P9 |
| TR-pack-011 | Overflow slots kept; lowered caps through salvage (Tuning) | Save | A3+ |
| TR-pack-012 | CI tests for escape-check constraints (Tuning) | Core | P4 |

### Tools & Gear (tools)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-tools-001 | Tool definition fields; per-kind CI test; drill-ladder warning (R2, F2) | Core | P4 |
| TR-tools-002 | Tool container 3 slots; `gear` reserved (R3, R12) | Core | A3 |
| TR-tools-003 | Host owns equip/use state; client predicts hotbar only (R5) | Networking | A1 |
| TR-tools-004 | Equip timing in integer ticks (R6, R7, F3) | Core | P5 |
| TR-tools-005 | Fixed per-tick host order: flags, stow, pendingBegin, verb owner (R8.6) | Core | P5 |
| TR-tools-006 | Begin/end intents carry no tool data; end idempotent; one "use ended" (R8.2, R8.5) | Networking | A1 |
| TR-tools-007 | Stow reasons host vs client; `ClearToggle(UseTool)` (R9) | Input/Networking | P6 |
| TR-tools-008 | Presentation never rolls back: generic raise, then follow-through (R8.1, R8.7) | Animation | — |
| TR-tools-009 | Equip/use state not saved (R7) | Save | A3 |
| TR-tools-010 | Hammer rack one-slot container by piece id, cleared like a stash (R13) | Core/Save | A3 |
| TR-tools-011 | Re-make hints from the cheapest recipe, never hardcoded (R11) | UI | — |
| TR-tools-012 | Zero GC per frame over 10,000 select/cycle ticks; `ProfilerRecorder` unverified (AC40) | Core | P7 |

### Gathering (gathering)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-gathering-001 | Client targeting: analytic spot test + one `InteractBlock` raycast behind an interface (R2) | Physics | P6 |
| TR-gathering-002 | Client-side Interact arbiter ranking offers; owner unassigned (R2, OQ7) | Input/Core | P6 |
| TR-gathering-003 | Host checks spot, range with slack; no line-of-sight re-check (R2) | Networking | A1 |
| TR-gathering-004 | `Gather(spotId)` / `TryGather` plain C#, check order (R4) | Core | A1 |
| TR-gathering-005 | `TakeFromSpot` and `Add` both apply or both roll back (R4) | Core/Save | A3 |
| TR-gathering-006 | Accepted reply carries a Gather result (R4) | Networking | A1+ |
| TR-gathering-007 | Busy lock in integer ticks, per player, not saved (R6, F4) | Core | P5 |
| TR-gathering-008 | Client lock on simulation time; in-flight ends on any reply (R6) | Networking | P5 |
| TR-gathering-009 | Reach horizontal + height from feet; host slack 0.6 m (F3) | Physics | — |
| TR-gathering-010 | Client reads replicated pack copy for "Pack full" (R3) | Networking | A1+ |
| TR-gathering-011 | Repeat-while-held latch; per-frame order lock→retarget→send (R6) | Input | P6 |
| TR-gathering-012 | Whole-line localised templates with plurals (R5) | UI | P9 |
| TR-gathering-013 | Ray-reach check in catalog validation (F5) | Core | P4 |
| TR-gathering-014 | `Gathering.Apply` p95 <0.1 ms; targeting p95 <0.05 ms, min spec (AC21) | Core | P7 |

### Building (building)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-building-001 | Per-structure integer cell grid, 3 m cells, levels 0–2, sockets (R1) | Core | A3 |
| TR-building-002 | Anchors on a world 3 m lattice as ints with facing 0–3; one structure per column (R2) | Core/Save | A3+ |
| TR-building-003 | Canonical edge key; monotonic `nextPieceId`/`nextStructureId` (R2, OQ16) | Save | A3+ |
| TR-building-004 | `TryPlace` 11 ordered checks (R4) | Core | A3 |
| TR-building-005 | Placement from model + baked layout, never colliders; ghost reruns checks (R4) | Core/Physics | A3 |
| TR-building-006 | Local support and shelter cascade; order-independent (R5, R8) | Core | A3 |
| TR-building-007 | `SimulateStorm` pure on overlay; `ApplyStorm` = simulate + commit (R7) | Core | A3 |
| TR-building-008 | 2,000 pieces: place/remove p95 <1 ms, shelter sweep <5 ms, storm sim <10 ms; BLOCKING benchmark (AC45) | Core | P7 |
| TR-building-009 | Each change one step, one snapshot, change list; fault injection both-or-neither (R4, R13) | Save/Core | A3 |
| TR-building-010 | Pieces as data, never NetworkObjects; guests need replicated model (R13, OQ2) | Networking | A3, A1+ |
| TR-building-011 | Per-session paid-cost record for refunds (R6) | Core | — |
| TR-building-012 | Load-time repair pass before first frame (AC43) | Save | A2 |
| TR-building-013 | Deterministic partial repair order; cost sources pack then stashes ≤12 m (R10) | Core | — |
| TR-building-014 | Piece appears on accepting tick ≤34 ms; rubble no collider; one ramp collider per flight | Physics/Rendering | P10 |
| TR-building-015 | `CoveredCells` for interior light/sound volumes (VS tier) | Rendering/Audio | P10 |

### Stash (stash)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-stash-001 | Container keyed by piece id, created/removed with it; `AdvanceTo` exception (R1) | Core | A3 |
| TR-stash-002 | 24 slots, stack scale 10, shared (R2) | Core/Save | A3 |
| TR-stash-003 | Each move one Economy `Move`; re-check exists and reach (R3, R4) | Core/Networking | A1 |
| TR-stash-004 | `Unpack` one request, one change list, one snapshot (R5) | Core/Save | A3 |
| TR-stash-005 | Unpacking sequence presentation-only; never skipped (R5, F2) | UI/Input | P9 |
| TR-stash-006 | Contents shown in world on the change tick (R8, AC49) | Rendering | P10 |
| TR-stash-007 | Up to 4,800 instanced models at p95 ≤16.6 ms, 1080p, min spec (F3, AC50) | Rendering | P10, P7 |
| TR-stash-008 | Panel drawn ≤0.15 s after Interact (AC51) | UI | P9 |
| TR-stash-009 | `ClearStash` called only by Storms; shelter from `shelteredAtStart` (R7) | Core | A3 |
| TR-stash-010 | `salvage` crate: non-piece container, take-only, saved, never cleared (R11) | Save/Core | A3+ |
| TR-stash-011 | `ExposedStashes` count plus rack flag for Run Flow (R12) | Core | — |
| TR-stash-012 | Open panel redraws live; closes if piece removed | UI | P9 |

### Crafting (crafting)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-crafting-001 | Recipe definitions; CI catalog test rules (R1, R6) | Core | P4 |
| TR-crafting-002 | `Craft(recipeId, benchId, count)` host request; instant (R4) | Core/Networking | A1 |
| TR-crafting-003 | Batch up to 10; one atomic save point (R4, AC24) | Save | A3 |
| TR-crafting-004 | Output target order chosen before each exchange (R5) | Core | — |
| TR-crafting-005 | Cost sources; range equals Building's (constraint) | Core | P4 |
| TR-crafting-006 | Recipes learned via ledger hook; saved in `recipes` (R3) | Core/Save | A2 |
| TR-crafting-007 | "New" marker session-only (OQ4) | UI | — |
| TR-crafting-008 | Panel stays open, live states, closes on bench fall | UI | P9 |
| TR-crafting-009 | Item shown 0.8 s, never blocks next craft (AC26) | Animation/Rendering | — |
| TR-crafting-010 | Second station type later; recipe station matched to bench type | Core | — |

### Storms (storms)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-storms-001 | `playTimeMs` int64, tick-driven only; no wall clock/timeScale/floats (R1) | Core | A3 |
| TR-storms-002 | Named versioned PRNG with saved state, seeded from profileSeed (R2) | Core/Save | A3+, P5 |
| TR-storms-003 | Integer schedule maths; identical in Mono and IL2CPP (R2, F1, F2) | Core | P5 |
| TR-storms-004 | `AdvanceTo` fixed internal order; ≤1 storm per call (R6) | Core | A3 |
| TR-storms-005 | Call sites owned by Authority; never during a run (R5, R6) | Core/Networking | A3 |
| TR-storms-006 | Crash replay gives identical report; `stormsWeathered` once (AC29) | Save | A3 |
| TR-storms-007 | `Preview()` pure; recomputed after every home change (R5, AC27, AC32) | Core | A3 |
| TR-storms-008 | Preview p95 <5 ms at 2,000 pieces / 40 chests, min spec (AC23) | Core | P7 |
| TR-storms-009 | Two preview forms, severity-sorted (R5) | UI | P9 |
| TR-storms-010 | Saved `clock` part incl. `previousStormAtMs` (R2) | Save | A3+ |
| TR-storms-011 | Forecast and presentation state machines; cue once per storm | Core/Audio | — |
| TR-storms-012 | 60 s storm show; 1% low ≤16.7 ms incl. reduced weather (R7, AC21, AC24) | Rendering/Audio | P10, P7 |
| TR-storms-013 | Catalog validation of storm definitions; `storm.*` never live-tunable (R3, F3) | Core | P4 |

### Home HUD & Panels (homehud)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-homehud-001 | All screen UI in UI Toolkit; world dim is one UI element | UI/Rendering | P9 |
| TR-homehud-002 | Pure view of published state; resync on revision gap (R2, R15.3) | UI/Networking | A1, P9 |
| TR-homehud-003 | Zero per-frame GC from home UI, binding (R15.2, AC28) | UI | P9, P7 |
| TR-homehud-004 | ≤0.5 ms/frame with panel open, ≤2 ms first frame (advisory) | UI | P7 |
| TR-homehud-005 | One HUD clock on unscaled real time; countdown on play time (R15.1) | Core/UI | P9 |
| TR-homehud-006 | Shared panel frame; custom focus graph; one Navigate handler (R10) | UI/Input | P9 |
| TR-homehud-007 | UI scale via PanelSettings; safe area; 16 px floor (R1, F1) | UI | P9 |
| TR-homehud-008 | Localisation tables, plurals, +30% room, pseudo-loc CI (AC27, AC29) | UI | P9 |
| TR-homehud-009 | Notice and statement queues (R7, R8) | UI | — |
| TR-homehud-010 | Unpacking overlay records held controls; consumes presses (R11) | UI/Input | P6, P9 |
| TR-homehud-011 | Live redraw on storm-resolve change list; close on piece removal (R12) | UI | P9 |
| TR-homehud-012 | Component set shared with Run HUD and launch prompt | UI | P9 |
| TR-homehud-013 | Busy cue and save status from S&A; failed-save dialog in Menu; reduce motion (R13) | UI | P9 |

### Asteroid World (asteroid)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-asteroid-001 | Baked layout record with zones, seams, dens, ship, recovery points, route graph (R9) | Core | P4 |
| TR-asteroid-002 | Route graph with baked walk distance to exit (R6, R9) | Navigation | P11 |
| TR-asteroid-003 | NavMesh baked per creature body; safe ground non-walkable (R2, R9) | Navigation | P11 |
| TR-asteroid-004 | Two-part validator: scene checks at bake, record checks in plain C# (R9) | Physics/Core | P4 |
| TR-asteroid-005 | `IsSafe` and zone lookup <0.05 ms per player per frame (AC17) | Core | P7 |
| TR-asteroid-006 | Recovery-point choice from walk distance and chasing set (R7) | Core | P11 |
| TR-asteroid-007 | Fresh load each run; nothing saved; no own randomness (R8) | Save | A2 |
| TR-asteroid-008 | Deep at 60 fps on dev PC, all creatures awake; rendering ≤4 ms (AC17) | Rendering | P12, P7 |

### Health & Damage (health)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-health-001 | Integer `hp` per player, host state, run-only, never saved (R1, R2) | Core | A1 |
| TR-health-002 | Single death path `Damage(...)` with synchronous outcomes (R3) | Core | — |
| TR-health-003 | Applied in arrival order within the tick; one `Died` (R4, R5) | Core | P5 |
| TR-health-004 | `SetDamageRate` integer-thousandths accumulator (R4a, F3) | Core | P5 |
| TR-health-005 | CI checks of max single hit and low threshold (R6, R7) | Core | P4 |
| TR-health-006 | Published signals and death strings table (R7) | UI/Networking | P9 |
| TR-health-007 | <0.01 ms per tick with 4 attackers, min spec (AC17) | Core | P7 |
| TR-health-008 | Dev-only warning for damage on safe ground (R9) | Core | — |

### Perception (perception)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-perception-001 | `Emit` queued and consumed in the same tick; late emits next tick (R1, R11) | Core | P5 |
| TR-perception-002 | Hearing by distance from den anchor through rock; no physics (R2, F1) | Core | A1+ (retire `HeardNoise`) |
| TR-perception-003 | Sight: one static-geometry ray via `IWorldQuery` every 3 ticks (R3, R4) | Physics | A1, P11 |
| TR-perception-004 | Per-sleeper alert/seen/stir; `stir_step` replicated (R6, R8) | Networking/Core | A1+ |
| TR-perception-005 | `CanSee` ray-only, cached per pair (R9) | Physics | P11 |
| TR-perception-006 | Deterministic, host only (R10) | Networking | A1 |
| TR-perception-007 | Safe-ground silence (R7) | Core | — |
| TR-perception-008 | `Perception.Tick` p95 <0.1 ms, 26 sleepers, IL2CPP, min spec (AC21) | Core | P7 |
| TR-perception-009 | Owns `senses` block via listener view (R5) | Core | P4 |

### Oxygen (oxygen)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-oxygen-001 | Per-player `o`, host state, run-only, never saved (R1) | Core | A1 |
| TR-oxygen-002 | Intra-tick order drain → refill → cap → judge (F1) | Core | P5 |
| TR-oxygen-003 | At o=0 set damage rate; death only via H&D (R4) | Core | — |
| TR-oxygen-004 | Canister request with refusals; refill over integer ticks (R5) | Core | A1, P5 |
| TR-oxygen-005 | Low event every entry; published share and state (R3) | UI | P9 |
| TR-oxygen-006 | No drain/refill while paused or Frozen (AC19) | Core | P5 |
| TR-oxygen-007 | <0.01 ms per tick; CI pacing checks (F2, F4) | Core | P4, P7 |

### Creature AI (creature)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-creature-001 | Data-driven creature definitions with load checks (R1) | Core | P4 |
| TR-creature-002 | Per-kind state machines; globs independent (States) | Core | — |
| TR-creature-003 | Kinematic path stepping inside the tick; no NavMeshAgent movement; repath rules (R8) | Navigation | P11, A1+ |
| TR-creature-004 | `HasPathTo` with safe ground excluded (R8) | Navigation | P11, A1+ |
| TR-creature-005 | Spitter line of fire via `IWorldQuery` ray (R6, R8) | Physics | A1 |
| TR-creature-006 | One RNG stream per den from run seed + den id; id order (R2, R11) | Core | P5 |
| TR-creature-007 | Runs after Mining and Perception; acts on same-tick `Woke` (R11) | Core | P5 |
| TR-creature-008 | Replicate positions, yaw, state, stir cue (R11) | Networking/Animation | A1+ |
| TR-creature-009 | 26 creatures; logic p95 <0.5 ms per tick on min spec (AC15) | Core/Navigation | P7, P11 |
| TR-creature-010 | Calls `Damage`; receives contact time; handles hunter raises | Core | — |

### Mining (mining)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-mining-001 | Client prompt ray per frame; host ray per tick from reported eye, +0.5 m grace (R1) | Physics/Networking | A1 |
| TR-mining-002 | Target classes; sleeping creature counts as rock (R3.3) | Physics | — |
| TR-mining-003 | Progress `drill_power×tick_dt` with tolerance; one break per tick (F1, R4) | Core | P5 |
| TR-mining-004 | Break same tick: pieces−1, `Emit(break)`, `Add` or drop via down-ray (R4, R7) | Core/Physics | A1+ |
| TR-mining-005 | Seam state host-owned, run-only, replicated (R5) | Networking | A1+ |
| TR-mining-006 | Per-tick `Emit(drill)` and contact time to Creature AI (R3) | Core | P5 |
| TR-mining-007 | Sends "use ended"; refusal once per press (R3) | Core | — |
| TR-mining-008 | One ray per drilling player per tick, <0.02 ms | Physics | P7 |

### Run Flow (runflow)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-runflow-001 | Run state machine nested in session states | Core | — |
| TR-runflow-002 | `BeginRun` marker + runsStarted in one waited snapshot (R4) | Save | A2, A3 |
| TR-runflow-003 | Ordered start step in one Simulation step before first In Run tick (R4) | Core | P5 |
| TR-runflow-004 | `run_seed = hash64(profile_seed, runsStarted−1)`; profileSeed saved (F1) | Core/Save | P5, A3+ |
| TR-runflow-005 | Run clock in ticks; stops while paused (R5) | Core | P5 |
| TR-runflow-006 | One outcome per run; first processed wins (R8) | Core | P5 |
| TR-runflow-007 | Raises run end only; S&A Ending Run order; no result before write (R9) | Save/Core | A3 |
| TR-runflow-008 | Death screen 3–12 s in ticks; fresh press; quit raises outcome (R7) | UI/Input | P9 |
| TR-runflow-009 | Abandoned run resolved at next start (R10) | Save | A2, A3 |
| TR-runflow-010 | Recovery refusal: awake creature ≤20 m with `HasPathTo` (R11) | Navigation | P11 |

### Hunter Escalation (hunter)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-hunter-001 | Schedule on the run clock: 90 s, then 45 s, retry 6 s (R1) | Core | P5 |
| TR-hunter-002 | Threat level; speed and bite share the H&D cap function (R2, R6) | Core | P4 |
| TR-hunter-003 | Seeded rise point; on nav, outside safe ground; ≤14 candidates per tick (R3) | Navigation/Physics | P11 |
| TR-hunter-004 | Pool cap 8; no rise while safe or dead (R4) | Core | — |
| TR-hunter-005 | Raises via Creature AI; receives Gone (R5, R6) | Core | — |
| TR-hunter-006 | Deterministic for same seed and path (R8) | Core | P5 |
| TR-hunter-007 | Each rise dims the fill light one step; notice event | Rendering/UI | P12 |

### Run HUD (runhud)
| ID | Requirement | Domain | Covered by |
|---|---|---|---|
| TR-runhud-001 | Views only; redraw on change (R10) | UI | A1, P9 |
| TR-runhud-002 | Reuses Home HUD components | UI | P9 |
| TR-runhud-003 | One ranked notice line; same-tick events keep publish order (R4, F4) | UI | P9 |
| TR-runhud-004 | Timers on HUD clock; stop in Menu (R4) | UI | P9 |
| TR-runhud-005 | Hit chevron from Damaged direction; low-health post weight; death drain sync (R6, R8, F3) | Rendering/UI | P12 |
| TR-runhud-006 | Safe area; UI scale 2.0 at 1280×720; reduce motion (AC12–13) | UI | P9 |
| TR-runhud-007 | All run UI ≤0.5 ms/frame on dev PC, Deep, pack open (AC14) | UI | P7 |
