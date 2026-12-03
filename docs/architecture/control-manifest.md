# Control Manifest

> **Engine**: Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, C#, Netcode for GameObjects 2.14.0, Input System 1.20.1, AI Navigation 2.0.16; target player Windows x64 IL2CPP
> **Last Updated**: 2026-12-03
> **Manifest Version**: 2026-12-03
> **ADRs Covered**: ADR-0001, ADR-0002, ADR-0003, ADR-0004, ADR-0005, ADR-0006, ADR-0007, ADR-0008, ADR-0009, ADR-0010, ADR-0011, ADR-0012, ADR-0013, ADR-0014, ADR-0015 (all 15 Accepted; amendments and dated Status notes through 2026-12-03 applied)
> **Status**: Active — regenerate with `/create-control-manifest update` when ADRs change

`Manifest Version` is the date this manifest was generated. Stories embed it when
they are written, and `/story-readiness` compares a story's version with this one
to find stories written against old rules. It always equals `Last Updated`: the
same date, for different readers.

This manifest is a programmer's quick reference taken from the Accepted ADRs, the
technical preferences and the engine reference docs. For the reason behind a rule,
read its ADR. **Where an ADR is amended, the amending ADR's wording is the one
written here** (ADR-0014 amends ADR-0001; ADR-0003, ADR-0015 amend ADR-0002;
ADR-0013 amends ADR-0003; ADR-0009 amends ADR-0006 §2). Code roots: game code
`StarHaul/Assets/`, tests `StarHaul/Assets/Tests/EditMode/` and `/PlayMode/`
(`project.yaml` `engine.code_root`, `engine.test_root`).

**Layers.** The four layers below are `architecture.md`'s System Layer Map.
ADR-0001's three code tiers (Simulation, Authority, Presentation) are orthogonal to
them; tier rules that bind every layer are under Global Rules → Cross-Cutting
Constraints. Each layer is split by the system or concern a rule governs.

---

## Foundation Layer Rules

*Applies to: Game Data & Tuning, Session & Authority (networking, tick driver, determinism primitives, physics mode), Input, Persistence store and save format, engine start-up, performance measurement*

### Required Patterns

**Session & Authority — networking and requests**
- **Every build runs a host-authoritative NGO session; solo is a host with one player started through `ISessionHost.StartSolo()` (assigns `SinglePlayerTransport`, then `StartHost()`), using the same request path as co-op** — source: ADR-0001, ADR-0014 D6
- **Only `ISessionHost`'s implementation may reference `NetworkManager`**; only `SessionLink`, the `Player` prefab's components and the mirror's feed may declare RPCs or network variables — source: ADR-0014
- **Every RPC uses the `[Rpc(SendTo.…)]` form**; client intents go through `SessionLink.SubmitRpc` (`[Rpc(SendTo.Server)]`, S&A envelope `(ushort intent, uint seq, args bytes)` + `RpcParams`) — source: ADR-0014 D3
- **The host binds `playerId` from `rpcParams.Receive.SenderClientId`** through the connection→player map; an id the client sends is ignored — source: ADR-0014 D3
- **Network handlers only enqueue**; the host-side `Try…` re-validates target id, range (from the reported position) and state — source: ADR-0014, ADR-0006
- **Exactly two network prefabs, `SessionLink` and `Player`**, both in `StarHaul/Assets/Network/NetworkPrefabs.asset`; network component on the prefab root; an EditMode test enforces the list — source: ADR-0014 D2, ADR-0001
- **The host reads a player's position from the owner's report variable** (position, yaw, pitch, sprinting/moving; one `INetworkSerializable` written once per frame at P4), never from `NetworkTransform`, which is for remote Presentation only — source: ADR-0014 D2
- **State reaches Presentation only as Results, change lists (model-revision stamped, reliable ordered), continuous values (tick-stamped, unreliable sequenced) and chunked full state, through one `PublishedStateMirror` on every peer, host included** — source: ADR-0014 D4
- **`NetworkConfig.TickRate` is set to `tick_rate_hz` (30)**; it drives transport cadence only — source: ADR-0014 D1
- **Once a session exists, scenes change only through the host's `NetworkManager.SceneManager.LoadScene(path, LoadSceneMode.Single)`**; completion is NGO's load-completed event for every client; every mirror asks for full state after each scene load — source: ADR-0014 D5
- **Bootstrap roots (NetworkManager, catalog, session, Input) are `DontDestroyOnLoad`; the `Player` object is spawned once per session and kept across loads** — source: ADR-0014 D5
- **Quit goes through the one quit bridge** (bootstrap MonoBehaviour: `Application.wantsToQuit`, `OnApplicationFocus`, `OnApplicationPause` → plain C# Authority); after the drain, `ISessionHost.Stop()` → `NetworkManager.Shutdown()`, polled in `FrameClock` until `ShutdownInProgress` and `IsListening` are false; 2 s bound starts at `Shutdown()` — source: ADR-0014 D7
- **The installed NGO version and the verified APIs are recorded in `docs/engine-reference/unity/modules/networking.md`** before networked stories rely on them — source: ADR-0001, ADR-0014
- **Network spike items 1–6 pass before the first networked story** — source: ADR-0014 Status, Verification

**Session & Authority — `IWorldQuery`**
- **`IWorldQuery` is declared in `StarHaul.Simulation`, implemented only by `HostWorldQuery` (`StarHaul.Authority`) on the host, passed by constructor**; facts only (no decision, reason code or tuning threshold); allocation-free; called only inside the tick after T0's sync; ADR-0014 is its one owner — source: ADR-0014 D8, ADR-0001
- **Physics and navigation facts that feed a rule go through `IWorldQuery`**; the Authority layer never turns a query result into a decision — source: ADR-0001, ADR-0008, ADR-0011
- **A new member or a changed meaning amends ADR-0014** — source: ADR-0014

**Tick driver and frame pipeline**
- **One PlayerLoop system, `StarHaulFrame`, at the head of `Update`, installed by `PlayerLoopInstaller`**: reset statics at `SubsystemRegistration`; at `BeforeSceneLoad` remove every existing `StarHaulFrame` entry from every phase, insert one, check `NetworkEarlyUpdate` is present; remove on `ExitingPlayMode` in the editor — source: ADR-0005 D1
- **`FramePipeline` runs slots P1 `FrameClock` → P2 `InputSnapshot` → P3 `FrameSync` → P4 `LocalMovement` → P5 `Targeting` → P6 `Drain` → P7 `Ticks` → P8 `FrameEnd`**; Presentation fills slots by registering an `IFrameStep`; each slot is wrapped in try/catch that logs and continues — source: ADR-0005 D2
- **Game logic runs only from `FramePipeline` slots**, or from MonoBehaviour `Update`/`LateUpdate` Presentation code that reads published state — source: ADR-0005
- **Tick order lives in `TickSequencer.RunTick(in TickContext)` as direct calls in D3's order**; changing it amends ADR-0005; an EditMode test asserts the order for the in-run and home ticks with recording fakes — source: ADR-0005 D3
- **Fixed tick: `tick_rate_hz` = 30 (`apply: restart`)**; `TickSequencer.RunTick` takes no frame `dt` — source: ADR-0005 D5, ADR-0014 D1
- **When a tick changes the session state, `TickLoop` stops the frame's remaining ticks and sets `acc = 0`** — source: ADR-0005
- **Systems read another system's state mid-tick only through the T1 view, a returned result, or the documented interface of a system earlier in the order** — source: ADR-0005
- **The H&D cause rule is EditMode-tested**: bite to 1 hp then suffocation to 0 in one tick → `Died`, cause `bite`; suffocation alone → `suffocation`; bite in N and suffocation in N+1 → `suffocation` — source: ADR-0005 D4

**Determinism primitives (`StarHaul.Core`)**
- **The one generator is `pcg32/1` (PCG-XSH-RR, state `[state, inc]` as two int64 words, `inc` odd)**; draws are `Next()`/`NextBelow(n)`; no floating-point draw — source: ADR-0005 D6
- **`hash64/1` (SplitMix64-based `Hash64(a,b)`) is the one 64-bit integer hash; FNV-1a 64 the one 64-bit string-id hash; `spotjitter32/1` only for Home Valley F5's regrow jitter** — source: ADR-0005 D6 (amended 2026-12-01)
- **Streams are seeded exactly as ADR-0005 D6's table says**; a new stream is added by amendment, never by reusing another's — source: ADR-0005 D6
- **Primitives use `unchecked` integer arithmetic and match their reference implementations' published outputs in the editor and an IL2CPP release player** — source: ADR-0005
- **Clocks, seeds, counters, ids and the health accumulator are `long`/`int`; oxygen is a `long` count of thousandths of a tick (`o_mt`)**; conversions once per run from the catalog's scaled decimals, half away from zero — source: ADR-0005 D7
- **Rules iterate in ascending id order**; rules that must replay exactly (Storms, seeds, clocks, health, oxygen) use integers — source: ADR-0005 D7
- **Geometry from draws uses integer or correctly rounded operations only (`+ − × ÷`, `Math.Sqrt`)** — source: ADR-0005 D6

**Physics mode (Session & Authority R9)**
- **`DynamicsManager.asset` Simulation Mode = Script**; `PlayerLoopInstaller` asserts it at `BeforeSceneLoad` and logs an error if not — source: ADR-0008 D1
- **`Physics.Simulate` is called only from `PhysicsWorldStep.Step`, once per tick, on the host; `Physics.SyncTransforms()` only from P3, T0 and placement** — source: ADR-0008
- **One physics scene: scenes load with `LocalPhysicsMode.None`** — source: ADR-0008 D1
- **`Physics.queriesHitTriggers = false` in project settings, and every query passes a `PhysicsLayers` mask and `QueryTriggerInteraction.Ignore`** — source: ADR-0008 D1, D4
- **Layers `World`, `Pieces`, `Player`, `Creature`, `Volume`, `ViewOnly`; masks `Static`, `Solid`, `Drill`, `PlayerMovement`, `InteractBlock`**; names are constants in one `PhysicsLayers` class (`StarHaul.Data`); the collision matrix allows only ADR-0008 D4's pairs plus `Player`×`Volume` (and `Creature`×`Volume` if a creature rule uses volumes) — source: ADR-0008 D4
- **A kinematic Rigidbody is allowed only where a trigger needs one** — source: ADR-0008 D1

**Game Data & Tuning**
- **Rules data is strict UTF-8 JSON under `StarHaul/Assets/Data/Rules/<owner_system>/`, named by D1's convention** (one file per tuning/limits/layout/set record named by record id; one file per kind for definitions); JSON numbers written as numbers — source: ADR-0004 D1
- **Display data is a `DisplayTable` ScriptableObject per kind in `StarHaul/Assets/Data/Display/`, keyed by the same ids** — source: ADR-0004 D1
- **Rules data is read only by `StrictJsonReader` with D1's scaled integers** — source: ADR-0004 D3
- **The catalog is reached through `Bootstrap.unity`'s direct references** (`StartupRoot` → `DataAssetList`); `Scenes/Bootstrap.unity` is build scene index 0, enforced by the release step and an `IPreprocessBuildWithReport` check — source: ADR-0004 D2
- **`ReleaseBuild.Run` checks the `BuildReport` result itself** (a preprocess refusal fails the build but exits 0) — source: ADR-0004 Status (spike V6)
- **Scene objects register with `CatalogRegistry` in `Awake` and unregister in `OnDestroy`**; they get the revision at Ready — source: ADR-0004 D2
- **`ISessionHost.StartSolo()` and `ISaveQueue.LoadAndWait()` are awaited behind `CatalogGuard`** (yes only in Ready) — source: ADR-0004 D2, ADR-0014 D6
- **Layout records are written only by `LayoutBake`** (explicit command; CI re-bake compare); a new record class, kind or unit is a GD&T change first — source: ADR-0004
- **Every validator rule has an EditMode test using factory-built `DataFile`s** (no asset loading) — source: ADR-0004
- **Release-candidate reaches the validator only as its `releaseCandidate` argument** (CI env var / `ReleaseBuild.Run`) — source: ADR-0004
- **SHA-256 is `new SHA256Managed()` behind `IHash256`** — source: ADR-0004 D7
- **Simulation systems with tuning implement `ITunable<TTuning>.Retune(TTuning next)`**; live tuning goes only through `ILiveTuningSink.Submit` into the request queue (development builds, solo only) — source: ADR-0004 D8
- **The Simulation receives tuning as plain config values passed in by the Authority layer; every tuning value comes from catalog data** — source: ADR-0001, ADR-0004
- **Every static is reset at `RuntimeInitializeOnLoadMethod(SubsystemRegistration)`** (domain reload is off: static initialisers do not rerun) — source: ADR-0004 Status (spike V1), ADR-0005 D1, ADR-0014 D7

**Persistence store and save format**
- **One profile save, owned by the host; only a process that has decided to host opens the store**; the lock is `Saves/save.lock` outside `current/`; a second hosting process is refused; the title screen reads nothing — source: ADR-0002, ADR-0015 D1, D7
- **Save root is `Application.persistentDataPath + "/Saves"`, read once on the main thread at store open**; `companyName` (`TameOtter`) and `productName` (`StarHaul`) equal committed constants (EditMode test); changing either needs a folder-moving migration story — source: ADR-0015 D1
- **The Simulation produces and consumes a plain `SaveModel` (no engine types)**; `SaveModel`, `SaveDocument`, migrations and run hooks live in `StarHaul.Simulation`; the file store, serializer and writer in `StarHaul.Persistence` — source: ADR-0002, ADR-0004 D4
- **JSON with an integer `formatVersion`; collections keyed by stable string ids** (piece ids as invariant decimal strings); a format change adds an `N → N+1` migration on `SaveDocument` and a test loading a stored sample of the previous version — source: ADR-0002, ADR-0013
- **Before an upgraded file is written, the original is copied to `save.v<N>.premigration`** (outside rotation, never overwritten, never deleted) — source: ADR-0002
- **Format 1 fields are ADR-0013's tables**; every part except `runMarker` is written, empty when there is no data; `valley` holds only non-Full spots — source: ADR-0013
- **Every 64-bit value (clocks, seed, counters, ids) is a C# `long` and a plain JSON integer literal, invariant culture; clocks are int64 ms of play time** — source: ADR-0013
- **Unsigned 64-bit words are written as `unchecked((long)u)` and read with `unchecked((ulong)l)`** — source: ADR-0013, ADR-0015
- **Int64 values are written by the writer's own digit loop and read by `SaveDocument.TryGetInt64` from token digits** — source: ADR-0015 D5
- **Edges are written only as `N` or `E`; the reader normalises `S`/`W` and refuses duplicates as Malformed** — source: ADR-0013
- **Output is UTF-8 without BOM, LF, deterministic member and key order** — source: ADR-0015
- **The serializer is ADR-0004's reader plus a streaming token writer (`ISaveWriter`)**; owners write from snapshots — source: ADR-0015 D5
- **A save point on the main thread only takes an immutable snapshot, copied into pooled flat buffer sets (three), and hands it to `ISaveQueue`**; the writer never reads live Simulation state — source: ADR-0003, ADR-0013 spike, ADR-0015
- **One writer: a dedicated `Thread` with `IsBackground = true`, one write at a time**; at most one main-save snapshot and one play-time note waiting, and neither may replace the other; "single writer" guaranteed by the writer's own loop — source: ADR-0003, ADR-0015 D6
- **While a waited write is pending, the clock and every home save point are held** — source: ADR-0003
- **If the run-start write fails or times out, the marker is removed from the model and a marker-free snapshot is written and waited for before play resumes; if that write fails too, it is retried and reported, with no home action accepted until it succeeds** — source: ADR-0003
- **Save & Load never depends on Run Flow, Building or Storms**; they produce the model and it stores it; a failed waited write is retried by the Authority layer — source: ADR-0003
- **The writer catches every error, fails every pending wait, reports on the main thread and stays alive**; a waited write has a time limit and fails closed — source: ADR-0003
- **Landing a save is `File.Replace(tmp, main, bak0)`, or `File.Move(tmp, main)` when no main exists**; `save.tmp` is flushed with `FileStream.Flush(true)` and closed first; backups rotate only after a successful landing (keep three) — source: ADR-0015 D2
- **Reconcile runs before every load and every write and is idempotent**; it promotes a parseable, consistent `save.tmp` only when `save.json` is missing and deletes it otherwise; after a failed `File.Replace` the writer decides from the files present, never from the exception's error code — source: ADR-0015 D4
- **Every file operation in one write shares one retry budget (`replace_retry_count`, `replace_retry_delay_s`); only sharing violations are retried** — source: ADR-0015
- **New game archives by one `Directory.Move` of `current/`** — source: ADR-0015 D7
- **Loading goes through `ISaveQueue.LoadAndWait()` on the writer**; no save is requested until it completes; `LoadAndWait` never times out — source: ADR-0003
- **Save points: run start (marker), run end (extraction or death), abandoned-run resolution, and every successful build, removal, repair, gather, stash move, craft and storm resolution at home**; home writes happen only after the marker is cleared — source: ADR-0002, ADR-0003
- **A run begins only after its marker write has finished and succeeded**; run-end and abandoned-run writes are waited for; a failed one is retried and reported and no home action is accepted until it succeeds — source: ADR-0002, ADR-0003
- **A found run marker resolves as a loss of the carried items** — source: ADR-0002
- **An action's cost and its result are in the same snapshot; every item is saved in exactly one place (a container or `carried`)** — source: ADR-0003
- **The play-time note holds only note format version, profile id, clock, `onRun` and `launchClockMs`**; written on its interval, on quit, after run-start/run-end/abandoned-run writes and when a storm passes during a run; a missing, unreadable, older or other-profile note is ignored without error — source: ADR-0003 as amended by ADR-0013
- **On quit the game only drains the queue and writes a final note, held by `wantsToQuit` without blocking the main thread**; editor Play Mode exit joins the writer within `quit_drain_timeout_s` and closes the lock; the writer is stopped with its owner's teardown and holds no static state — source: ADR-0003, ADR-0015 D8, ADR-0014 D7
- **Stored sample saves (and the format-1 sample note) of every released format version are kept under `StarHaul/Assets/Tests/`**; store and migration logic is unit-tested against `SaveDocument` values and the in-memory `ISaveFiles` fake — source: ADR-0002, ADR-0013
- **W1–W9 pass before the first save story** — source: ADR-0015 Status

**Input**
- **Input is Presentation code in `StarHaul.Presentation.Input`: a pure C# `InputCore` plus a thin `InputSystemSource` adapter that polls once per frame**; every peer runs Input for its own local player only; never replicated, never saved — source: ADR-0006 §1
- **The per-frame `InputSnapshot` (fixed-size struct array indexed by `ActionId`, reused) is the only read path**; the snapshot step runs before every listener (P2) with the Input System in dynamic update — source: ADR-0006 §2, ADR-0005 D2
- **One actions asset `StarHaulControls` with a generated C# class; keyboard-and-mouse bindings only under one `KeyboardMouse` scheme in the MVP** — source: ADR-0006 §3
- **Gameplay action maps stay enabled for the whole session (except while rebinding); context gating is Input's core from the R2 table held as data; only the `UI` map is enabled/disabled, by context** — source: ADR-0006 §3
- **Holds and arm-then-confirm are timed by the core with real time (`Time.realtimeSinceStartupAsDouble`) read once per frame** — source: ADR-0006 §4
- **Offering systems compete for Interact only via `IInteractArbiter.Offer`** (at most one candidate per frame, range/reach/actionability computed themselves) **and act only through `IInteractHandler.OnInteract`**; the arbiter ranking is §6's key, changed only by amendment — source: ADR-0006 §6
- **Every Interact target's blocking test uses `IInteractRay`'s one cast per frame against `InteractBlock`**; Building's targeting uses the same mask — source: ADR-0006
- **Bindings and R8 settings are stored by Menus & Settings in player settings (`SaveBindingOverridesAsJson`), keyed by stable binding id** — source: ADR-0006 §5
- **The binding conflict check is Input's own code and runs on every shipped default set in an EditMode test** — source: ADR-0006
- **The UI module reads only the pointer actions `Point`, `Click`, `AlternateClickPointer`**; Navigate, Confirm, QuickMove and keyboard Alternate Click are read from the snapshot — source: ADR-0009 §4 (amends ADR-0006 §2)

**Performance measurement**
- **Every performance AC is measured on the reference machine** (i9-10850K, RTX 5060 Ti, 64 GB, Windows 11 Pro), 1920×1080 for rendering ACs, VSync off and `Application.targetFrameRate = -1`, in the build type the AC names; evidence records CPU, GPU, RAM, OS, drive, build type, resolution — source: ADR-0007
- **Per-system budgets use a named `ProfilerMarker`; frame budgets `FrameTimingManager` or `ProfilerRecorder`; load/cold-start budgets `Stopwatch` timestamps inside the player** — source: ADR-0007
- **Managed allocation is measured with `ProfilerRecorder` "GC Allocated In Frame" or `GC.GetTotalMemory` deltas** — source: ADR-0005, ADR-0015, ADR-0011

### Forbidden Approaches

- **Never access the Netcode manager's singleton outside `ISessionHost`'s implementation** — one choke point for transport and lifetime — source: ADR-0001, ADR-0014
- **Never use `[ServerRpc]`/`[ClientRpc]`; never copy the samples in `docs/engine-reference/unity/modules/networking.md` as they stand** — they use old RPC attributes and legacy input — source: ADR-0001, ADR-0014
- **Never copy the Multiplayer sample in `current-best-practices.md`** — it uses `[ServerRpc]` — source: `current-best-practices.md` (Multiplayer), read against ADR-0014
- **Never make a piece, seam, creature, loose unit, stash or container a `NetworkObject`** — one data path with one revision stream (rejected Alternative 1) — source: ADR-0014, ADR-0003
- **Never let the host's views read the Simulation's objects in-process** — solo must exercise the wire path (rejected Alternative 2) — source: ADR-0014
- **Never turn NGO scene management off or call `SceneManager.LoadScene*` once a session exists** (rejected Alternative 3) — source: ADR-0014 D5
- **Never have network handlers call a Simulation `Try…`, publish or save**; never accept a client-supplied result, "in range" or "winner" — source: ADR-0014, ADR-0006, ADR-0001
- **Never add a second world-query or navigation interface** (rejected Alternative 4) — source: ADR-0014
- **Never build a separate "offline" code path for a rule** — source: ADR-0001
- **Never use UNet; never use a third-party netcode stack (Mirror, Photon) or a dedicated server** — source: ADR-0001 (Alternatives 2, 3)
- **Never tick the Simulation from `FixedUpdate`, a state-changing coroutine, Netcode's network tick, or a second custom PlayerLoop entry; never read Netcode network time** — source: ADR-0005, ADR-0014 D1
- **Never order frame logic with `[DefaultExecutionOrder]` MonoBehaviours** — the frame order is one testable object (rejected Alternative 2) — source: ADR-0005
- **Never use `System.Random`, `UnityEngine.Random`, `GetHashCode` (string or object), `DateTime`, `Stopwatch`, `Environment.TickCount`, `Time.*` or Netcode time in rules**; an EditMode architecture test scans `StarHaul.Simulation` — source: ADR-0005 D7, ADR-0013
- **Never iterate a `Dictionary` or `HashSet` where order can change a result** — source: ADR-0005 D7
- **Never use `Math.Sin`/`Cos`/`Atan2` for geometry derived from draws** — results differ between Mono and IL2CPP — source: ADR-0005 D6
- **Never use xoshiro generators, FNV-1a for run seeds, or double-seconds oxygen** (rejected Alternatives 3–5) — source: ADR-0005
- **Never read or set `Physics.autoSyncTransforms`** — obsolete in 6.3 (CS0618) — source: ADR-0008 D1
- **Never change `Physics.simulationMode` at run time** (tests may, restoring in `finally`); never keep `SimulationMode.FixedUpdate` — source: ADR-0008
- **Never use a dynamic (non-kinematic) Rigidbody, `NetworkRigidbody`, `FixedUpdate`, `OnCollision*` or a root-motion Animator in game code or prefabs**; an EditMode test scans prefabs and scenes — source: ADR-0008
- **Never call `Physics.*` from rules**: only Authority (`HostWorldQuery`, `PhysicsWorldStep`) and Presentation (Player Controller, targeting rays) call the physics API — source: ADR-0008
- **Never use `PhysicsScene.Simulate` per scene (local physics scenes)** — source: ADR-0008 Alternative 3
- **Never query with `~0` or a layer-number literal** — source: ADR-0008
- **Never make rules data a ScriptableObject, prefab field, scene value or code; never read it with `JsonUtility`, Unity serialization, `double.Parse` or any culture-dependent call** — Unity serialization drops unknown fields — source: ADR-0004
- **Never load the catalog through Addressables, `Resources`, a loose file, `StreamingAssets` or a download** — a player could change tuning and the fingerprint would lie — source: ADR-0004
- **Never add a JSON package (`com.unity.nuget.newtonsoft-json`) for rules data or saves; `Newtonsoft.Json.*`, `JsonUtility`, `System.Text.Json` are never referenced by Persistence, Simulation or Core for saves** — source: ADR-0004 Alternative 4, ADR-0015
- **Never bake layouts automatically on scene save or at build time; never hand-edit a layout record** — source: ADR-0004
- **Never read tuning in `Awake`, `OnEnable` or `Start`** — register with `CatalogRegistry` — source: ADR-0004
- **Never read release-candidate from a scripting define** — source: ADR-0004
- **Never call `SHA256.Create()` or `HashAlgorithm.Create(string)`** — stripping risk under IL2CPP — source: ADR-0004
- **Never serialize a `StarHaul.DevTools` type in a scene or prefab; no shipped assembly references `StarHaul.DevTools`** — source: ADR-0004
- **Never save run state** (the only exception is elapsed play time in the play-time note); never resume a run — source: ADR-0002, ADR-0003
- **Never use a binary save format, the engine's preferences store for progress, or continuous autosave during runs** (rejected alternatives) — source: ADR-0002
- **Never store game progress in `PlayerPrefs`** (settings, bindings and the `starhaul.dev.live_tuning` dev flag may use it) — source: ADR-0002, ADR-0004 D8, ADR-0006
- **Never write `save.json` in place; never shift a backup on a failed or retried write** — source: ADR-0015
- **Never overwrite or migrate a save with a newer `formatVersion`; never overwrite an existing pre-migration copy** — source: ADR-0002
- **Never offer backups to the player as a way to undo a loss** — source: ADR-0002
- **Never reuse a content id or piece id for different content** — source: ADR-0002, ADR-0003
- **Never pass a 64-bit save value through `double` or write it as a string; never call `double.Parse`, `long.Parse` with a culture, `Convert.ToInt64(double)` or `ToString()` on a number in save code** — source: ADR-0013, ADR-0015
- **Never add a double method to `ISaveWriter` while the format holds no double** — source: ADR-0015
- **Never let a serializer library type appear in an interface** — migrations work on `SaveDocument` — source: ADR-0002
- **Never use the source-generated serializer snippet in `current-best-practices.md` as save guidance** — unsourced, ECS-only — source: ADR-0002, ADR-0004
- **Never serialize or touch files on the main thread** (except where ADR-0003 says the game waits); **never block the main thread on a write** — source: ADR-0003
- **Never run save work on pooled tasks (`Task.Run`, `ThreadPool`)** — source: ADR-0015
- **Never call an engine API from the writer** — read the folder path on the main thread first — source: ADR-0003, ADR-0015
- **Never take a new snapshot on quit; correctness never depends on quit handling running** — source: ADR-0003
- **Never split a home save across files or an append-only log** (rejected alternatives) — source: ADR-0003
- **Never let the title screen read the save folder; never let a client-only process open the store** — source: ADR-0015, ADR-0002
- **Never use `GC.GetAllocatedBytesForCurrentThread()` to measure allocation** — reads 0 on Unity's Mono — source: ADR-0005, ADR-0015, ADR-0011
- **Never read a device, an `InputAction`, an action callback or `PlayerInput` outside `StarHaul.Presentation.Input`** (the UI module's pointer actions are the one exception) — source: ADR-0006, ADR-0009
- **Never use the legacy `Input` class** — source: ADR-0006, `deprecated-apis.md`
- **Never enable/disable gameplay action maps per context; never use callbacks or the `PlayerInput` component** (rejected Alternatives 1, 2) — source: ADR-0006
- **Never let Input change game state or send a request** — source: ADR-0006
- **Never put range maths, reason codes, owner branches or a request in the arbiter; never read Interact's press from the snapshot in On Foot from an offering system; never cast an owner's own interact ray** — source: ADR-0006
- **Never make Escape or main Enter rebindable or overridable** — source: ADR-0006
- **Never time holds with `Time.deltaTime` or an engine hold interaction** — source: ADR-0006
- **Never write bindings to the game save** — source: ADR-0006
- **Never judge a budget in the Editor, on another machine, or with wall-clock timing from outside the player** — source: ADR-0007

### Performance Guardrails

- **Frame pipeline driver**: 0 B allocated per frame and per tick — source: ADR-0005
- **Input snapshot + arbiter**: 0 B per frame; advisory ≤ 0.05 ms per frame — source: ADR-0006
- **Health & Damage**: < 0.01 ms every tick (max), four attackers — source: ADR-0007
- **Oxygen**: < 0.01 ms per tick on the host — source: ADR-0007
- **Save snapshot**: < 1 ms main thread at 2,000 pieces (spike: p95 0.07–0.17 ms pooled), 0 B — source: ADR-0003, ADR-0007, ADR-0013
- **Catalog load**: median ≤ 0.5 s, no start > 1 s, 5 cold starts — source: ADR-0004, ADR-0007
- **`LoadAndWait`**: median < 1,000 ms, 2,000-piece save, previous format — source: ADR-0007, ADR-0015
- **Containers**: 10,000 mixed `Add`/`Take`/`Move` on a 200-slot container after 1,000 warm-up calls allocate 0 B (blocking); < 10 ms total (advisory) — source: ADR-0007
- **Session publish/encode**: well under 0.1 ms per frame at MVP sizes (expected, to be measured) — source: ADR-0014

---

## Core Layer Rules

*Applies to: Player Controller, Asteroid World (layout record, route graph, navigation bake), Home Valley scene and camera, Save & Load mapping, Health & Damage, Perception, Pack, Ore & Item Economy*

### Required Patterns

**Player Controller**
- **Player Controller runs only from the `LocalMovement` slot (P4) and uses `min(Time.deltaTime, max_move_dt)` for every per-frame step** — source: ADR-0008, ADR-0005 D2
- **The player is a `CharacterController` on the `Player` prefab**; yaw on the body, pitch on the camera child — source: ADR-0008 D3, ADR-0014 D2
- **Every placement goes through `IBodyQueries.Place`**: disable the `CharacterController`, set position and facing, enable, then `Physics.SyncTransforms()` before any further `Move` or query; nothing else writes the player root's position — source: ADR-0008 D5
- **If `ComputePenetration` does not accept the `CharacterController`, use a `CapsuleCollider` child on a `QueryProxy` layer that collides with nothing** (D5 fallback) — source: ADR-0008 D5
- **The controller spike (Verification 1) runs before the first controller story; Verification 3 (S2 in an IL2CPP release player) and Verification 6 (triggers) run before the first movement story** — source: ADR-0008 Status

**Asteroid World — navigation and bake**
- **Creature navigation is Unity NavMesh (AI Navigation 2.0.16) baked per creature agent kind and shipped in the asteroid scene; queried on the host only, with the static `NavMesh` API, by `HostWorldQuery`** — source: ADR-0011 D1
- **`NavMesh.*` is called only by `HostWorldQuery` and the editor bake** — source: ADR-0011
- **One `NavMeshSurface` per agent kind (`layerMask` = `World`, physics colliders); one-way drops are `DropMarker`s baked as `NavMeshLink` with `bidirectional = false`** — source: ADR-0011 D2
- **`AgentKind.Value` is the index in the layout record's `nav_agents`; Unity agent types of the same name are created by hand in Navigation settings and resolved to `agentTypeID` once per run start** — source: ADR-0011 D2
- **Safe ground is baked with Not Walkable `ModifierBox` sources** (stripes circumscribing `safe_radius`) via `NavMeshBuilder.CollectSources` + `BuildNavMeshData`; the result is saved as an asset and assigned to `surface.navMeshData` — source: ADR-0011 D2 (spike N6)
- **A changed `safe_radius`, body size or player capsule value is followed by a re-bake** — source: ADR-0011
- **Bakes and the CI re-bake check run in the editor only (Mono); the route-graph compare is exact on that backend** — source: ADR-0011, spike N9
- **The route graph is read only from the layout record at run time** — source: ADR-0011
- **`HostWorldQuery`'s navigation members allocate 0 B per call after `BeginRun`**; filters, the `NavMeshPath` and the corner scratch are created once per run — source: ADR-0011
- **`FakeWorldQuery` offers deterministic grid navigation (blocked/safe cells, islands, 8-connected A*)** so Creature AI, Hunter and Run Flow logic tests run without a scene; `HostWorldQuery` is PlayMode-tested on a small navigation scene — source: ADR-0011
- **Navigation spike items N3–N5, N7, N8, N10, N11 pass before the first story that uses them** — source: ADR-0011 Engine Compatibility

**Home Valley scene and camera**
- **Only `CameraRig` may move or re-aim the camera; every camera shake goes through `CameraRig.AddShake`** — source: ADR-0010
- **The valley ground is Unity Terrain with mesh trees; grass comes from `GrassField`; one wind state written only by `WindState`** — source: ADR-0010 D4
- **Only `ValleyLightState` writes the sun, ambient, fog, sky, cloud wall, rain rate or the valley's Volume weights; it writes the trilight ambient only when the lighting state changes and owns the home reflection cubemap (`customReflectionTexture`, one per calm/storm look)** — source: ADR-0010 D5 (amended 2026-12-03)

**Core Simulation systems (Health & Damage, Perception, Pack, Economy, Save & Load mapping)**
- **Perception's sight ray and Creature AI's line of fire use `IWorldQuery.HasLineOfSight` (mask `Static`)**; drop points use `CastDown` (mask `Solid`) — source: ADR-0014 D8, ADR-0008 D4

### Forbidden Approaches

- **Never write the player root's position outside `IBodyQueries.Place`; never set it without the following `SyncTransforms()`** — a teleport without sync is lost (spike S2) — source: ADR-0008
- **Never build the player as a kinematic Rigidbody with custom sweeps** (rejected Alternative 2) — source: ADR-0008
- **Never reference `NavMeshAgent`, `NavMeshObstacle`, `OffMeshLink`, runtime `BuildNavMesh`/`UpdateNavMesh` or `UnityEngine.Experimental.AI` from a `StarHaul.*` runtime assembly** (EditMode scan) — source: ADR-0011
- **Never bake navigation data or the route graph in a player** — source: ADR-0011
- **Never ship the bake-only player route NavMesh** — source: ADR-0011
- **Never build safe ground as a closed prism mesh or collider** — Recast leaves an enclosed walkable island (spike N6) — source: ADR-0011 Alternative 6
- **Never exclude safe ground at query time instead of baking it** (rejected Alternative 4) — source: ADR-0011
- **Never write own A*/funnel navigation in plain C#** unless N1/N2 fail (rejected Alternative 1, fallback only) — source: ADR-0011
- **Never let creatures path on the player route graph** (rejected Alternative 2) — source: ADR-0011
- **Never measure navigation allocation in the editor or an EditMode test** — the editor allocates per query — source: ADR-0011
- **Never use Terrain trees or Terrain details** — source: ADR-0010
- **Never author the valley ground as hand-made meshes** (rejected Alternative 4) — source: ADR-0010

### Performance Guardrails

- **Movement maths**: average < 0.05 ms, worst < 0.2 ms over 600 frames — source: ADR-0007, ADR-0008
- **Zone and `IsSafe` queries**: < 0.05 ms per player per frame (max) — source: ADR-0007
- **`Perception.Tick`**: p95 < 0.1 ms per tick, 26 sleepers, IL2CPP release — source: ADR-0007
- **Recovery choice (`ChooseRecoveryPoint`)**: < 1 ms per call — source: ADR-0007, ADR-0011 D6
- **`RegrowTo` (48 spots) and `CheckFootprint` (8 boxes)**: median < 0.05 ms — source: ADR-0007
- **Navigation memory**: NavMesh a few MB; route graph < 1 MB; no per-tick allocation — source: ADR-0011

---

## Feature Layer Rules

*Applies to: Building, Stash, Crafting, Storms, Tools & Gear, Gathering, Oxygen, Creature AI, Mining, Run Flow, Hunter Escalation, and their in-world views (piece views, stash contents)*

### Required Patterns

**Building, Stash, Storms (home model)**
- **The home model and storm clock live in session-level Simulation state**; home views are built from the model when the home scene loads — source: ADR-0003
- **The shelter check is a pure function of the home model** — source: ADR-0003
- **Every change to the home model raises a revision number and returns a list of what changed** — source: ADR-0003
- **Pieces are plain value records in contiguous storage; piece ids are stable; piece types are saved by stable string id** — source: ADR-0003
- **Anchors are a lattice square (two ints) and a facing 0–3; every piece has a structure and a cell** — source: ADR-0013
- **The storm clock advances only from the Simulation's tick, accumulates tick time without per-tick rounding to ms, and pause is an explicit Simulation state** — source: ADR-0003
- **The next storm's time and strength, `previousStormAtMs` and the generator (`pcg32/1`, seeded from `profileSeed`) are saved** — source: ADR-0003, ADR-0013, ADR-0005 D6
- **Storms are resolved only by `AdvanceTo`, owned by Storms**; called by the Authority layer at start-up and once at run end, before the haul is placed, in the same snapshot as the outcome and marker clearing; storm-destroyed container contents are cleared by Storms inside `AdvanceTo` — source: ADR-0003
- **The run-end sequence is a plain C# method on the Authority side, EditMode-tested without Netcode** — source: ADR-0003
- **When a piece holding a container goes, the container entry is removed in the same Simulation step and snapshot** — source: ADR-0003
- **Building refuses removing a piece whose container is not empty, checked through the item-container contract** ("Empty it first") — source: ADR-0003, architecture.md QQ-09
- **`AdvanceTo`, the shelter check and the queue's ordering rules are EditMode-tested with no scene, thread or disk** — source: ADR-0003
- **Note interval, storm interval range and strength rules come from data** — source: ADR-0003

**Creature AI, Hunter Escalation, Run Flow (navigation use)**
- **Creature AI issues at most `path_requests_per_tick_max` (6) `TryPath` calls per tick, served by ticks-since-last-path (largest first) then creature id**; an EditMode test with `FakeWorldQuery` counts calls and checks order — source: ADR-0011 D4
- **A creature is due on `(tickIndex + creatureId) mod interval_ticks == 0`, target moved > `repath_move_m`, or no path / last corner reached** — source: ADR-0011 D4
- **When `TryPath` returns false, use D3's fallback (last path to the same target, else hold)** — source: ADR-0011
- **Creatures move only by the Simulation stepping along `PathBuffer` corners in `Vec3d`, re-grounded with `SampleNav`** — source: ADR-0011 D4
- **Run Flow issues at most `refusal_queries_per_tick_max` `HasPathTo` calls per tick in D7's round-robin, reusing Creature AI's fresh paths** — source: ADR-0011 D7
- **AI perception and decisions run on the host only** — source: ADR-0001
- **The Simulation raises `HunterRose{level}` in the change list on each hunter rise** — source: ADR-0014 D4 (amended 2026-12-03)

**Piece views and stash contents**
- **One pooled `PieceView` per piece in the mirror's home model; colliders on the `Pieces`-layer root at the final pose in the frame the change list is applied; settle animations move only the visual child** — source: ADR-0010 D2
- **Damage stages are mesh swaps (`MeshFilter.sharedMesh`)**; a stair flight has exactly one ramp collider; rubble (`RubbleView`, `ViewOnly`) has no collider — source: ADR-0010 D2
- **Full rebuild (load, scene load, full state) returns every view to its pool and rebuilds from the mirror; pools are pre-warmed during load** — source: ADR-0010 D2
- **Stash display models are drawn with `Graphics.RenderMeshInstanced` from cached `NativeArray<Matrix4x4>` chunks of ≤ 1,023 instances, shadows off; matrices rebuilt only for a stash whose container changed; every such material has GPU instancing enabled** — source: ADR-0010 D8

### Forbidden Approaches

- **Never let a scene object own the home model or storm clock; never read the model back from the scene** — source: ADR-0003
- **Never use physics, colliders or a loaded scene for the shelter check** — source: ADR-0003
- **Never read the wall clock or the engine's time scale for the storm clock** — source: ADR-0003
- **Never let storm results depend on anything not in the save or tuning data** — source: ADR-0003
- **Never add a second code path for storms (during a run or before a crash); never call `AdvanceTo` during a run; never apply storms during the run** (rejected Alternative 4) — source: ADR-0003
- **Never let Run Flow call Storms; never let Building or Stash depend on Storms; never let Building refer to Stash** — source: ADR-0003
- **Never let a container outlive its piece** — source: ADR-0003
- **Never save an action's cost and result in separate writes or files** — source: ADR-0003
- **Never let a creature transform be moved by a navigation component; never read partial corners** — source: ADR-0011
- **Never budget path requests in milliseconds (`Stopwatch`)** — breaks determinism (rejected Alternative 5) — source: ADR-0011
- **Never merge pieces into combined meshes** — breaks per-piece damage, repair and culling — source: ADR-0010 D2
- **Never draw stash display models as 4,800 pooled GameObjects** (R2 fallback only) — source: ADR-0010 Alternative 3
- **Never write a custom `BatchRendererGroup` renderer for pieces** — source: ADR-0010 Alternative 2

### Performance Guardrails

- **Creature logic**: p95 < 0.5 ms per tick, 26 creatures awake; navigation share ≤ 6 `TryPath` ≤ 0.3 ms (≤ 0.05 ms each) + ≤ 26 grounding `SampleNav` ≤ 0.13 ms (≤ 0.005 ms each) = ≤ 0.43 ms; roam points ≤ 5 `SampleNav` per draw inside it — source: ADR-0007, ADR-0011 D4 (amended 2026-12-03)
- **Hunter rise check**: ≤ 14 `SampleNav` in one due tick < 0.1 ms — source: ADR-0007, ADR-0011
- **Run Flow recovery refusal**: worst tick ≤ 0.35 ms (≤ 4 `HasPathTo`), p95 < 0.05 ms — source: ADR-0007, ADR-0011 D7
- **Mining**: one drill ray per drilling player per tick, < 0.02 ms per tick — source: ADR-0007
- **Gather targeting**: p95 < 0.05 ms per frame; `Gathering.Apply` p95 < 0.1 ms — source: ADR-0007
- **Tool select/cycle**: 0 B GC on every measured frame over 10,000 ticks after 100 warm-up, development player — source: ADR-0007
- **Building**: place/remove checks p95 < 1 ms; `IsSheltered` sweep p95 < 5 ms; `SimulateStorm(2)` p95 < 10 ms at 2,000 pieces — source: ADR-0007
- **`Storms.Preview`**: p95 < 5 ms, `home_2000` — source: ADR-0007
- **Stash**: whole frame p95 ≤ 16.6 ms with up to 4,800 stash display models and a 2,000-piece home at 1080p — source: ADR-0007
- **Home views**: steady frame ≤ 1.0 ms view work + ≤ 4.0 ms render submission; change or lighting-blend frames ≤ 2.0 ms (≤ 4.0 ms for a storm result); full rebuild ≤ 100 ms off the play path; 0 B GC per frame — source: ADR-0010 D9 (amended 2026-12-03)
- **Profiler markers**: `Nav.TryPath`, `Nav.HasPathTo`, `Nav.SampleNav`, `CreatureAI.Tick`, `RunFlow.RecoveryCheck`, `AsteroidWorld.ChooseRecovery`, plus each GDD's named marker (`Storms.Preview`, `Gathering.Apply`, `Perception.Tick`) and ADR-0010 D9's view markers — source: ADR-0007, ADR-0010, ADR-0011

---

## Presentation Layer Rules

*Applies to: Home HUD & Panels, Run HUD, Menus & Settings, Visual Feedback & Lighting, rendering pipeline, materials, VFX, audio views*

### Required Patterns

**All Presentation code**
- **Read game state only from `PublishedStateMirror` (and the display view), on the host as on a client; rebuild from the mirror after every scene load and full state** — source: ADR-0014 D4, ADR-0009, ADR-0010, ADR-0012
- **Requests are raised only through the owning system's Presentation code** — source: ADR-0009, ADR-0001

**UI (UI Toolkit)**
- **Every game screen is UI Toolkit in the one DDOL `UiRoot` panel with fixed layers** — source: ADR-0009 §1
- **Redraw only on the mirror's applied changes, a catalog revision, a settings or binding change, or a Decision 2 step-5 per-frame element** — source: ADR-0009 §2
- **`InputSystemUIInputModule` gets pointer actions only (`Point`, `Click`, `AlternateClickPointer`); `move`, `submit`, `cancel` stay unassigned** — source: ADR-0009 §4
- **`EventSystem.sendNavigationEvents = false` on `UiRoot`'s `EventSystem`** (spike U1: otherwise Tab moves focus) — source: ADR-0009 §4
- **`PanelHost` swallows `KeyDownEvent`/`KeyUpEvent` with a `TrickleDown` callback on the panel root** (verify at the first HUD story) — source: ADR-0009 §4
- **Each open panel has exactly one pure C# `FocusGraph`, the only Navigate handler**; elements are `focusable` with `tabIndex = -1` and mirror the graph with `Focus()`; pointer moves focus only on non-zero `deltaPosition` or a press — source: ADR-0009 §4 (spike U2)
- **Every HUD timer, blend, fade and animation runs on `IHudClock`** (unscaled real time, suspended in Menu and Paused) — source: ADR-0009 §5, ADR-0012 D1
- **A label is written with a new string only when its displayed value changes (timers at their displayed resolution); changing numbers use `DigitStrip`; the countdown uses the pre-built table; messages are formatted once via one reusable `StringBuilder` per formatter** — source: ADR-0009 §6
- **Panels are built once and shown with `display`; a panel opens in the frame the owner's acceptance arrives and closes (with the owner's notice) when its piece is removed** — source: ADR-0009 §8
- **Every player-visible string comes from a project string table through a whole-line template (CLDR plurals); every field leaves 30% room** — source: ADR-0009 §11
- **The text formatter lives in `StarHaul.Presentation.Text`** — source: ADR-0009
- **Notices raised from one change list keep the change list's order** — source: ADR-0009
- **UI tests: EditMode for clock, queues, focus graph, formatter, plurals, F1–F6, panel host with a fake mirror; PlayMode for pointer routing, 0 B GC, open-within-0.15 s, overflow** — source: ADR-0009

**Run look and VFX**
- **Exactly one `RunLookDirector` (`LateUpdate`) writes the sun, ambient probe, reflection cubemap, helmet lamp, run Volume profile and `RunScreenFx`** — source: ADR-0012 D1
- **Every look formula is called from `RunLookMath`/`RunHudMath`** (pure static, no `UnityEngine` type in signatures); Run HUD and the director call the same functions — source: ADR-0012 D1
- **`RenderSettings.ambientProbe` is written only when the blended fill changed; every run light rig supplies a custom reflection cubemap (`defaultReflectionMode = Custom`, `customReflectionTexture`)** — source: ADR-0012 D2 (spike R1/R10)
- **Run particle effects use VFX Graph (`com.unity.visualeffectgraph` at the URP-matching version) as pooled `VisualEffect`s triggered by `SendEvent` with a cached `VFXEventAttribute` per pool** — source: ADR-0012 D9
- **Spike R4 (VFX Graph in an IL2CPP player) passes before the first VFX or storm-show story; R2, R3, R5 before the first asteroid lighting or art story; R6, R7 before the first art story** — source: ADR-0012 Engine Compatibility

**Render pipeline and materials**
- **One Universal Renderer, Forward+ (`PC_Renderer`), shared by home and run; SRP Batcher on; GPU Resident Drawer on; dynamic batching off; static batching off; GPU occlusion culling off** — source: ADR-0010 D1
- **`GraphicsSettings` BatchRendererGroup Variants stays Keep All (`m_BrgStripping: 2`) while the GPU Resident Drawer is on** — with 0 every resident-drawer object is invisible in a player and the editor does not show it — source: ADR-0010 D1 (spike R1)
- **Every world material is URP Lit, or a Shader Graph Lit graph only where a vertex function is needed; every shader keeps all material properties in `UnityPerMaterial`; textures follow D7's packed mask; only ore materials may be smooth** — source: ADR-0010 D1, D7
- **Per-object variation comes from a shared material in the display table or a per-instance/per-player material instance (pack glow)** — source: ADR-0010
- **Bloom and tonemapping in the URP default Volume profile, bloom threshold above 1.0; HDR on, MSAA off, SMAA** — source: ADR-0010 D1, ADR-0012 D10
- **Renderer features on `PC_Renderer` are exactly SSAO, Render Objects for the hands, and `RunScreenFxFeature`**; custom passes use `RecordRenderGraph` only and are skipped (not enqueued) when inactive; URP Compatibility Mode stays off — source: ADR-0010 D1, ADR-0012 D6
- **Quality levels Low / Medium / High, each its own URP asset sharing `PC_Renderer`; High is the default; every preset keeps additional-light shadows on and ≥ 4 spot-shadow slots; the preset sets `RunLookQuality`'s starting step** — source: ADR-0010 D1, ADR-0012 D10
- **Every view and draw path carries a D9 `ProfilerMarker`; budgets are measured per ADR-0007 in a development IL2CPP player** — source: ADR-0010, ADR-0012

### Forbidden Approaches

- **Never compute a game value, write state, raise a request outside the owner's Presentation code, or hold a rule value in a view, HUD or run-look code** — source: ADR-0001, ADR-0009, ADR-0012
- **Never read the scene to decide what to draw** — source: ADR-0010
- **Never use UGUI for a game screen; IMGUI only for ADR-0004's data error screen and DevTools; no world-space UI in the MVP** — source: ADR-0009
- **Never use UI Toolkit runtime data binding** (rejected Alternative 2) — source: ADR-0009
- **Never rely on UI Toolkit's built-in navigation; never route Navigate/Confirm through the UI module** (rejected Alternative 3); a resting pointer never moves focus — source: ADR-0009
- **Never read a device or an `InputAction` in UI code** — source: ADR-0009
- **Never use LINQ, closures, boxing, `string.Format`, interpolation or `ToString()` on per-frame paths** — source: ADR-0009 §6
- **Never concatenate player-visible text from fragments** — source: ADR-0009
- **Never add the Unity Localization package; never use one UIDocument per screen with `sortingOrder`** (rejected Alternatives 4, 5) — source: ADR-0009
- **Never reference `StarHaul.Presentation.Text` from Core, Simulation or Authority** (IL architecture test) — source: ADR-0009
- **Never use USS transitions or the element animation scheduler for timed behaviour; never read `Time.time`, `Time.deltaTime` or `Time.timeScale` in UI or run-look code** — source: ADR-0009, ADR-0012
- **Never reimplement VFL F1–F5 or Run HUD F2/F3 in a view or HUD element** — source: ADR-0012
- **Never make emissive accents (ore, eye-points, pack, beacon) `Light` components; never use magenta as a light colour** — source: ADR-0012
- **Never lightmap or use baked probes on asteroid surfaces; never bake valley lighting (lightmaps or APV scenarios)** — source: ADR-0012, ADR-0010 Alternative 5
- **Never use the legacy Particle System in run scenes (or for rain)** — Particle System is the fallback by amendment only — source: ADR-0012, ADR-0010, `deprecated-apis.md`
- **Never put a `MaterialPropertyBlock` on a GPU-Resident-Drawer renderer, or a shader that is not SRP Batcher compatible** — it silently drops out of the drawer — source: ADR-0010 D1
- **Never write a per-asset custom HLSL shader** — source: ADR-0010
- **Never use `ScriptableRenderPass.Execute`, `CommandBuffer.DrawMesh`, `OnPreRender`/`OnPostRender` or `Camera.SetReplacementShader`** — source: ADR-0010, `deprecated-apis.md`
- **Never turn on a pipeline setting not in ADR-0010 D1 (screen-space reflections, TAA, deferred, extra renderer features) without amending ADR-0010** — source: ADR-0010
- **Never use camera stacking for the hands** (fallback only) — source: ADR-0010 Alternative 7
- **Never add a second quality setting** — source: ADR-0010 D1
- **Never carry the storm with a full-screen colour grade; never use one Volume per effect blended by weight** — source: ADR-0010 D1, ADR-0012 Alternative 3

### Performance Guardrails

- **Home UI**: ≤ 0.5 ms per frame with a panel open, ≤ 2 ms on a panel's first frame — source: ADR-0007, ADR-0009
- **Run UI**: ≤ 0.5 ms per frame, Deep, pack panel open — source: ADR-0007, ADR-0009
- **UI GC**: 0 B on any frame where no displayed text changes; a text-changing frame may allocate only through UI Toolkit's text regeneration — source: ADR-0007 (note 2026-12-01), ADR-0009 §6
- **`RunLookDirector`**: ≤ 0.1 ms p95 main thread, 0 B GC per frame — source: ADR-0012
- **The Deep**: holds 60 fps with every creature awake; world rendering ≤ 4.0 ms; run effects ≤ 3.0 ms (worst case) — source: ADR-0007, ADR-0012 D8
- **Storm show at home**: 1% low frame time ≤ 16.6 ms over 60 s, also with reduced weather — source: ADR-0007
- **Home GPU**: ≤ 12.0 ms p95 calm; 1% low ≤ 13.0 ms in the show at 1080p (proposed in D9) — source: ADR-0010
- **Ambient probe change frames**: ~+0.2 ms main thread at 7.6 k resident instances; write only on change — source: ADR-0010, ADR-0012 (spike R1)

---

## Global Rules (All Layers)

### Naming Conventions

| Element | Convention | Example | Source |
|---------|-----------|---------|--------|
| Classes | PascalCase | `PlayerController` | `naming.classes` in project.yaml |
| Variables | camelCase | `moveSpeed` | `naming.variables` in project.yaml (see note 1) |
| Signals/Events | PascalCase `On<Event>` | `OnOreMined` | `naming.signals` in project.yaml |
| Files | PascalCase, matching the class | `PlayerController.cs` | `naming.files` in project.yaml |
| Scenes | PascalCase | `Bootstrap.unity` | `naming.scenes` in project.yaml |
| Constants | **UNVERIFIED — not enforced** (project.yaml records `SCREAMING_SNAKE`, marked UNVERIFIED; technical-preferences.md says "PascalCase or UPPER_SNAKE_CASE") | — | `naming.constants` in project.yaml (see note 2) |

1. **Variables:** project.yaml (primary) says camelCase; `technical-preferences.md` (fallback) says public fields/properties PascalCase and private fields `_camelCase`. project.yaml governs; the designer should reconcile the two.
2. **Constants:** no convention is mandated until the designer confirms one. ADR-defined names that already exist (`PhysicsLayers` members, string ids such as `"pcg32/1"`, tuning keys such as `tick_rate_hz`) keep the form their ADR gives.
- **Rules-data ids and files:** dot-separated lower-case ids (`tuning.oxygen`, `ore.cobalt`); owner folders in snake_case (`ore_and_item_economy/`); file name = record id — source: ADR-0004 D1, ADR-0002

### Performance Budgets

| Target | Value | Source |
|--------|-------|--------|
| Framerate | 60 fps | `performance.target_framerate` in project.yaml; ADR-0007 |
| Frame budget | 16.6 ms | `performance.frame_budget_ms` in project.yaml; ADR-0007 |
| Simulation tick | 30 Hz (≈ 33.3 ms per tick) | ADR-0005 D5 |
| Draw calls | Not set (project.yaml leaves it unset on purpose; technical-preferences.md's 2,000 is "a starting guess, not measured") | project.yaml comment; technical-preferences.md |
| Memory ceiling | Not set | project.yaml; technical-preferences.md `[TO BE CONFIGURED]` |
| Reference machine | i9-10850K, RTX 5060 Ti, 64 GB, Windows 11 Pro; 1920×1080; VSync off, uncapped | ADR-0007 |

The rest of the 16.6 ms frame (gameplay views, VFX, audio, physics) is unallocated until ADR-0010/0012 measurement and the first profiling pass — source: ADR-0007.

### Approved Libraries / Addons

`technical-preferences.md` lists none. The packages and versions the Accepted ADRs adopt:
- Netcode for GameObjects 2.14.0 with Unity Transport and `SinglePlayerTransport` — networking — source: ADR-0001, ADR-0014
- Input System 1.20.1 — input — source: ADR-0006
- AI Navigation 2.0.16 — creature navigation bake and queries — source: ADR-0011
- URP 17.3.0 and Shader Graph 17.3.0 — rendering — source: ADR-0010
- VFX Graph at the URP-matching version (to add; spike R4) — run and storm effects — source: ADR-0012 D9, ADR-0010 D5
- `com.unity.ugui` 2.0.0 — only for `EventSystem` + `InputSystemUIInputModule` driving UI Toolkit — source: ADR-0009
- Unity Test Framework (NUnit) — tests — source: technical-preferences.md, `current-best-practices.md`
- **Not approved:** any JSON package (Newtonsoft is present only transitively; never referenced), Unity Localization, Addressables (catalog path), Mirror, Photon, UNet — source: ADR-0001, ADR-0004, ADR-0009, ADR-0015

### Forbidden APIs (Unity 6.3 LTS)

These APIs are deprecated for Unity 6.3 LTS and apply to what Star Haul builds:
- `Input.GetKey()`, `Input.GetKeyDown()`, `Input.GetMouseButton()`, `Input.GetAxis()`, `Input.mousePosition` (legacy Input Manager) — use the Input System, and only through Input's snapshot (ADR-0006)
- `Canvas` (UGUI), the `Text` and `Image` components for game screens — use UI Toolkit (ADR-0009)
- `CommandBuffer.DrawMesh()`, `OnPreRender()`/`OnPostRender()`, `Camera.SetReplacementShader()` — use Render Graph `RecordRenderGraph` (ADR-0010, ADR-0012)
- `Physics.RaycastAll()` — use non-allocating queries (`RaycastNonAlloc`), with a `PhysicsLayers` mask and `QueryTriggerInteraction.Ignore` (ADR-0008)
- `Rigidbody.velocity` — moot: no dynamic Rigidbody exists (ADR-0008)
- `Resources.Load()` — but **not** replaced by Addressables for the catalog: use `Bootstrap.unity`'s direct references (ADR-0004)
- Legacy Particle System — use VFX Graph (ADR-0012)
- When animating: the legacy `Animation` component and `Animation.Play()` — use an Animator (no root motion, ADR-0008)
- `WWW` — use `UnityWebRequest`; `Application.LoadLevel()` — and, once a session exists, not `SceneManager.LoadScene` either (ADR-0014 D5)
- `Physics.autoSyncTransforms` — obsolete in 6.3 (ADR-0008; spike S2)
- Source: `docs/engine-reference/unity/deprecated-apis.md` (verified 2026-02-13), spike `2026-11-30-engine-spikes.md`

Not carried over (do not apply): the DOTS/Entities rows (no ADR adopts ECS) and the WebGL row (Windows-only target).

### Cross-Cutting Constraints

- **Three code tiers, one-way: Simulation (plain C#) ← Authority (thin networked gates, writes on the host only) ← Presentation (reads published state, raises requests)**; game state changes only on the host, through the Authority layer calling the Simulation — source: ADR-0001
- **Assemblies per ADR-0004 D4**: `StarHaul.Core` and `StarHaul.Simulation` keep `noEngineReferences: true` and never reference Netcode, `MonoBehaviour` lifecycle or scene singletons; `StarHaul.Simulation` never references `StarHaul.Persistence`; Presentation's read-only use of Simulation is enforced by the IL architecture test — source: ADR-0001, ADR-0002, ADR-0004 D4
- **Simulation types never hold a `UnityEngine` type, a `CatalogRevision`, or a `float` where the GDD says double; `Mathf` never appears in Core or Simulation; maths is `System.Math` with `Vec3d`/`Vec2d`** — source: ADR-0004 D4
- **`Vec3d` is narrowed to `Vector3` only in `VecBridge` (`StarHaul.Data`)** — source: ADR-0004 D4
- **Presentation never calls a Simulation mutator or stores to a Simulation field** — source: ADR-0004
- **Simulation code is constructible in an EditMode test; tests sit under `StarHaul/Assets/Tests/EditMode/` or `PlayMode/` with their own assembly definition** (anywhere else reports "0 tests, Passed") — source: ADR-0001, ADR-0002, ADR-0006, ADR-0009, `current-best-practices.md`
- **Every tuning value comes from catalog data; no rule (threshold, cost, yield) in Presentation** — source: ADR-0001, ADR-0004, coding-standards.md
- **Enter Play Mode runs with domain reload off: every static is reset at `SubsystemRegistration`, and every service survives stop/start of Play Mode** — source: ADR-0004 (spike V1), ADR-0005, ADR-0014, spike `2026-11-30-engine-spikes.md`
- **Hot paths are zero-alloc and carry a named `ProfilerMarker`** — source: ADR-0005, ADR-0007, ADR-0009, ADR-0010, ADR-0012
- **Debug-only code is gated by `UNITY_EDITOR || DEVELOPMENT_BUILD`** (`StarHaul.DevTools` define constraint) — source: ADR-0004 D8, `current-best-practices.md`
- **The target player is Windows x64 IL2CPP, managed stripping `Minimal`**; engine behaviour an ADR relies on is verified in an IL2CPP player, not only the editor — source: ADR-0004, ADR-0005, ADR-0010, ADR-0015
- **An engine API not confirmed in `docs/engine-reference/unity/` or a recorded spike is unverified for 6000.3.29f1**: run the owning ADR's verification item before the first story that uses it — source: ADR-0001…ADR-0015 Engine Compatibility, VERSION.md
- **Doc comments on public APIs; dependency injection over singletons; Conventional Commits referencing the story or task ID** — source: `.claude/docs/coding-standards.md`
- **A player-observable story closes only after a launched build is observed, with a retained screenshot in `production/qa/evidence/`** — source: `.claude/docs/coding-standards.md`
