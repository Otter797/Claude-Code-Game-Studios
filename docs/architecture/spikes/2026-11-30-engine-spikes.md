# Engine Spikes — 2026-11-30 (Unity 6000.3.29f1)

TD-ARCHITECTURE condition 3 and ADR-0004 V1–V10, run headless on the designer's PC
(Intel i9-10850K, Direct3D12). Throwaway code is in `StarHaul/Assets/Spikes/` (own asmdefs:
`Spikes.Core` noEngineReferences, `Spikes.Runtime`, `Spikes.DevOnly`, `Spikes.Editor`,
`Spikes.Tests.EditMode`). Raw result files are in `2026-11-30-engine-spikes-raw/` next to this page.

**Environment.** Editor `C:/Unity/Editor/6000.3.29f1`, URP 17.3.0, Input System 1.20.1,
Netcode for GameObjects **2.14.0** (with Unity Transport, Collections, Burst pulled in), Test
Framework 1.6.0. Players: Windows x64, **Mono** (`Mono2x`, managed stripping `Disabled`), one
development and one non-development build (`StarHaul/Builds/Spikes/`, gitignored). **IL2CPP**
(added the same day, after the Windows IL2CPP module and Visual Studio 18 / MSVC 14.51 were
installed): Windows x64 IL2CPP dev and release players, managed stripping at the project's setting
for IL2CPP, which resolves to **`Minimal`**; built by `SpikeCli.BuildPlayersIl2cpp`, which switches
the Standalone backend to IL2CPP only for the build and restores `Mono2x` in a `finally`. The
players also ran S1, S2, S4, S5 and V9 with the same results as Mono (0 error logs).

**How it was driven.**
1. `-batchmode -executeMethod Spikes.EditorSpikes.SpikeCli.CreateScenes` (spike scenes + network prefab).
2. `-executeMethod SpikeCli.EditorChecks -starhaulReleaseCandidate` (V3, V4 editor side, V5, V6, V7, V10).
3. `STARHAUL_RELEASE_CANDIDATE=1 … -executeMethod SpikeCli.ReleaseGate` (V6 refusal).
4. `-runTests -testPlatform EditMode -assemblyNames Spikes.Tests.EditMode` — 3/3 passed. One test
   enters Play Mode **twice** with `EnterPlayMode(false)` / `ExitPlayMode` (domain reload off);
   the second entry has the bootstrap scene already open in the hierarchy.
5. `-executeMethod SpikeCli.BuildPlayers` (dev + release Mono players), `SpikeCli.PreprocessRefusal`,
   `SpikeCli.BuildPlayersIl2cpp` (dev 300.7 s, release 242.2 s, both Succeeded, 0 errors).
6. Each player run as `SpikePlayer.exe -spike -spikeOut <json> -logFile <log> -screen-fullscreen 0`
   (windowed, not batchmode, so IMGUI repaints); each quits itself through the S4 sequence, exit 0.
7. V4 negative: a temporary `noEngineReferences` asmdef using `UnityEngine`, compiled, then removed
   and the project recompiled clean (0 errors).

## Summary

| Spike | Result | Settles |
|---|---|---|
| S1 PlayerLoop tick after NGO receive | **PASS** (one caveat: idempotent install) | TD-ARCH cond. 3; ADR-0005 / ADR-0001 tick-entry amendment |
| S2 Script-mode physics, CharacterController | **PASS** (two findings) | TD-ARCH cond. 3; ADR-0008; architecture Physics row |
| S3 V1 RuntimeInitializeOnLoadMethod, domain reload off | **PASS** | ADR-0004 V1; architecture init order 1 |
| S3 V2 Additive bootstrap scene, DDOL, Unload, SetActive | **PASS** (notes) | ADR-0004 V2 / D2 |
| S4 `Application.wantsToQuit` | **PASS** (Mono Windows player) | TD-ARCH cond. 3; ADR-0003 Decision 13 (quit drain) |
| S5 NGO `[Rpc(SendTo.Server)]`, `SinglePlayerTransport` | **PASS** | TD-ARCH cond. 3; ADR-0001 (item 1 partly) |
| S6 2,000-piece immutable snapshot < 1 ms | **PASS for pooled flat copy; naive object copy misses at p95 in the Mono player** (IL2CPP: all three under 1 ms at p95) | ADR-0003 V1, ADR-0013 Ordering Note (b), ADR-0007 |
| V3 TextAsset.bytes exact | **PASS** editor, Mono, IL2CPP | ADR-0004 V3 |
| V4 asmdef rules | **PASS** | ADR-0004 V4 |
| V5 AssetPostprocessor / ImportAsset | **PASS** | ADR-0004 V5 |
| V6 Release switch, refusal before BuildPlayer, Build Profiles | **PASS / PARTIAL** (profile-asset path not exercised) | ADR-0004 V6 |
| V7 Edit Mode raycast in batch mode | **PASS** | ADR-0004 V7 |
| V8 IMGUI in a development player | **PASS** Mono and IL2CPP | ADR-0004 V8 |
| V9 EditorOnly stripping | **PASS** | ADR-0004 V9 |
| V10 golden fixture + SHA-256 vectors | **PASS** editor, Mono, IL2CPP (`Minimal` stripping; raw-bytes fingerprint only) | ADR-0004 V10 / D7 |

Nothing FAILED. The one item not settled is the V6 sub-item that needs a real Build Profile asset;
V10 also still needs the real parser and `canonical_bytes` (AC24 proper).

---

## S1 — PlayerLoop insertion after NGO's network receive — PASS

**What NGO 2.14.0 does** (source, `Runtime/Core/NetworkUpdateLoop.cs`): at
`RuntimeInitializeOnLoadMethod(SubsystemRegistration)` it unregisters and re-registers its own
systems. In `EarlyUpdate` it inserts `Unity.Netcode.NetworkUpdateLoop+NetworkEarlyUpdate`
**before** `EarlyUpdate.ScriptRunDelayedStartupFrame`. `NetworkManager.NetworkUpdate(EarlyUpdate)`
is the receive: `NetworkTransport.EarlyUpdate()`, `PollAndHandleNetworkEvents()`,
`MessageManager.ProcessIncomingMessageQueue()`.

**Run.** From `BeforeSceneLoad` the spike found NGO's system by type name and inserted a
`SpikeTickSystem` right after it, then counted per frame (an `INetworkUpdateSystem` probe at
`NetworkUpdateStage.EarlyUpdate` marked NGO's stage; a MonoBehaviour marked `Update`).

| Run | NGO index → tick index | Frames ticked | Double / missed | NGO→tick order | tick→Update order |
|---|---|---|---|---|---|
| Editor, entry 1 | 24 → 25 | 121 of 121 | 0 / 0 | 121 ok, 0 bad | 121 ok, 0 bad |
| Editor, entry 2 | 24 → 25 | 121 of 121 | 0 / 0 | 121 ok, 0 bad | 121 ok, 0 bad |
| Mono dev player | 24 → 25 | 121 of 121 | 0 / 0 | 121 ok, 0 bad | 121 ok, 0 bad |
| Mono release player | 24 → 25 | 121 of 121 | 0 / 0 | 121 ok, 0 bad | 121 ok, 0 bad |

`EarlyUpdate` after insertion: `…,UpdateInputManager,ProcessRemoteInput,NetworkEarlyUpdate,SpikeTickSystem,ScriptRunDelayedStartupFrame,…`.
Top level in 6.3: `TimeUpdate,Initialization,EarlyUpdate,FixedUpdate,PreUpdate,Update,PreLateUpdate,PostLateUpdate`
(note the `TimeUpdate` phase ahead of `Initialization`).

**Caveat (domain reload off).** On the second Play Mode entry the tick system from the first
entry was **still in the loop** (`s1.staleTickSystemsRemoved = 1`): the editor does not reset
custom PlayerLoop entries between entries. The installer must remove its own type before
inserting it, or remove it on exit. NGO's own re-registration at SubsystemRegistration did not
disturb the spike's entry.

## S2 — Script-mode physics — PASS

Run in editor Play Mode (twice) and both Mono players; identical results.

- `Physics.simulationMode = SimulationMode.Script` takes effect (`Script` read back). A Rigidbody
  at y = 10 did not move over 15 frames without `Simulate`.
- `Physics.Simulate(0.02f)` × 50: y = 4.996901, vy = −9.81 (1 s of gravity). The transform follows
  the body. `Simulate(0.1f)` and `Simulate(0.001f)` were accepted (variable dt, no error).
- `Physics.SyncTransforms`: a collider moved by `transform.position` was still hit at its **old**
  place and not at the new one until `SyncTransforms()`; after it, the reverse.
- `Physics.ComputePenetration` (two unit boxes overlapping 0.25 on x): `true`, direction
  (−1, 0, 0), distance 0.2500.
- `CharacterController.Move` under script mode: works immediately with no `Simulate` call. Moving
  +5 x into a wall face at x = 2.5 stopped at x = 1.9200 with `CollisionFlags.Sides`; moving down
  landed at y = 1.0800 with `Below`, `isGrounded = true`. 10 `Simulate` calls did not move it.
- **Finding 1: a CharacterController teleported by `transform.position` without
  `SyncTransforms()` loses the teleport.** Set to z = −20, then `Move` → ended at z = −10.0000 (its
  old physics position); with `SyncTransforms()` first, z = −30 was kept. Any teleport (respawn,
  extraction, recovery) must call `SyncTransforms()` or toggle the controller before `Move`.
- **Finding 2: `Physics.autoSyncTransforms` is obsolete in 6.3** — compile warning CS0618:
  "Physics.autoSyncTransforms has been deprecated please use Physics.SyncTransforms instead…". It
  reads `False` here. Explicit `SyncTransforms()` is the supported path.
- The spike set the mode back to `FixedUpdate` in a `finally` (`s2.restoredMode = FixedUpdate`);
  `DynamicsManager.asset` is unchanged (hash compared before/after).

## S3 / V1 — RuntimeInitializeOnLoadMethod with domain reload off — PASS

`EditorSettings` read in the test: `enterPlayModeOptionsEnabled = True`,
`enterPlayModeOptions = DisableDomainReload`.

| | SubsystemRegistration fired | BeforeSceneLoad fired | entry counter (never reset) | game static seen before reset | value after reset | field initialiser seen |
|---|---|---|---|---|---|---|
| Editor entry 1 | yes (frame 0) | yes | 1 | 0 | 0 | 7 |
| Editor entry 2 | yes (frame 0) | yes | **2** | **42** (set during entry 1) | 0 | **99** (set during entry 1) |
| Mono players | yes | yes | 1 | 0 | 0 | 7 |

Both hooks fire on every entry with domain reload off; a static survives into the next entry
(counter 2, value 42) and a `SubsystemRegistration` reset clears it. **Static field initialisers
do not rerun** (99, not 7): every static must be reset explicitly in `SubsystemRegistration`.

## S3 / V2 — Additive bootstrap scene — PASS

From `BeforeSceneLoad`, `SceneManager.sceneCount`/`GetSceneAt(i).path` were read, then
`LoadSceneAsync(BootstrapPath, LoadSceneMode.Additive)` if not already open; on `sceneLoaded` the
roots went to `DontDestroyOnLoad`, the scene was unloaded and the main scene made active.

- Entry 1 / players: at `BeforeSceneLoad`, `sceneCount = 1`, `SpikeMain.unity[notloaded]`;
  `LoadSceneAsync` returned an operation; bootstrap loaded `Additive` in frame 0.
- Entry 2 (bootstrap already open in the editor hierarchy): `sceneCount = 2`, both paths listed
  `[notloaded]`, `bootstrapAlreadyOpen = True`, so no second load was issued; it still arrived via
  `sceneLoaded`.
- `DontDestroyOnLoad` on its 1 root: marker in scene `DontDestroyOnLoad`, 0 roots left;
  `UnloadSceneAsync` completed (frame 0), `sceneCount` 1, marker survives, active scene
  `SpikeMain.unity` (all runs).
- `SetActiveScene(bootstrap)` → `true`, active `SpikeBootstrap`; `SetActiveScene(main)` → `true`,
  active `SpikeMain`.
- Notes: `SetActiveScene` on the scene that is **already active returns `false`** (do not treat
  `false` as failure there). The first scene's `sceneLoaded` mode reported a raw value **4** in the
  editor and **2** in the player — not a `LoadSceneMode` member; do not branch on it. In the editor
  the spike scenes were in the build scene list during the test; loading by path without that
  was not tried.

## S4 — `Application.wantsToQuit` — PASS (Mono Windows player, dev and release)

`Application.Quit()` at frame 157 → `wantsToQuit` called at frame 158, returned `false`; the player
kept running (30 frames checked), then waited 503 ms (a stand-in bounded drain), set allow and
called `Quit()` again at frame 297 → `wantsToQuit` at frame 298 returned `true`, `Application.quitting`
fired at frame 298, process exit code 0. Quit can be delayed and cancelled.

## S5 — NGO 2.14.0 — PASS

- `NgoSpikeBehaviour : NetworkBehaviour` with `[Rpc(SendTo.Server)] public void PingServerRpc(int value, RpcParams rpcParams = default)`
  compiles through NGO's ILPP with no errors (asmdef referencing `Unity.Netcode.Runtime`).
- **`SinglePlayerTransport` exists in 2.14.0**: `Unity.Netcode.Transports.SinglePlayer.SinglePlayerTransport`
  (`Runtime/Transports/SinglePlayer/SinglePlayerTransport.cs`), "you can only start as a host".
  It passes messages through a static in-memory queue (no socket in its source).
- Runtime (editor ×2 and both players): `NetworkManager` + `SinglePlayerTransport` added at runtime,
  `StartHost()` → `true`, `IsHost`/`IsServer` true. `StartHost` took **37–40 ms** in the players,
  **140–148 ms** on the first editor entry and **1.8 ms** on the second. A registered network prefab
  spawned; `PingServerRpc(1234)` ran **synchronously inside the call** on the host (frame delay 0,
  sender id 0). `Shutdown()` → `IsListening = false`.
- A `NetworkObject` created at runtime (not a prefab asset) is refused at spawn:
  `[Netcode] … Detected NetworkObject GlobalObjectIdHash value of 0! … runtime generated network prefab assets which are not supported.`
  Spawnables must be prefab assets registered with the NetworkManager.
- Not verified: the absence of a firewall prompt (none appeared during the runs, but this was not
  tested deliberately). ADR-0001 cites NGO 3.2.1 docs; the installed package is 2.14.0 and both
  APIs it names exist there.
- Side effect: NGO generated `StarHaul/Assets/DefaultNetworkPrefabs.asset` listing the spike prefab.

## S6 — 2,000-piece immutable home snapshot on the main thread — PASS (pooled flat copy)

Model shaped like ADR-0013 `home`: 40 structures (id, anchor x/y, facing) and 2,000 pieces keyed by
int64 id (type string, structure id, cell x/y/level, edge N/E or none, rotation, condition), plus
`nextPieceId`/`nextStructureId`. Strings are shared (immutable), not copied. Stopwatch per
snapshot, 200 warm-up + 2,000 timed iterations. Allocation = median per-snapshot delta of
`GC.GetTotalMemory(false)` over iterations without a GC.

Strategies: **A** new `Dictionary<long, PieceSnap>` of new immutable objects; **B** a new
`PieceRec[]` struct array per snapshot; **C** two pooled `PieceRec[]` buffers reused alternately.

| Strategy | Run | mean ms | p95 ms | p99 ms | max ms | bytes/snapshot | gen0 GCs in 2,000 |
|---|---|---|---|---|---|---|---|
| A objects | Mono editor, Edit Mode | 0.403 | 0.565 | — | 16.5 | 196,608 | 2 |
| A objects | Mono editor, Play Mode | 0.508 | 0.546 | — | 32.7 | 196,608 | 2 |
| A objects | Mono dev player | 0.440 | **1.135** | 1.929 | 2.92 | 196,608 | 364 |
| A objects | Mono release player | 0.424 | **1.193** | 1.642 | 2.42 | 196,608 | 443 |
| B new struct array | Mono editor, Edit Mode | 0.144 | 0.150 | — | 14.1 | 98,304 | 1 |
| B new struct array | Mono dev player | 0.205 | 0.802 | 1.318 | 2.28 | 98,304 | 175 |
| B new struct array | Mono release player | 0.195 | 0.683 | 1.304 | 2.13 | 98,304 | 205 |
| **C pooled** | Mono editor, Edit Mode | 0.127 | 0.161 | — | 0.205 | **0** | 0 |
| **C pooled** | Mono editor, Play Mode | 0.169 | 0.207 | — | 0.328 | **0** | 0 |
| **C pooled** | Mono dev player | 0.129 | **0.166** | 0.216 | 0.806 | **0** | 0 |
| **C pooled** | Mono release player | 0.132 | **0.167** | 0.220 | 0.262 | **0** | 0 |
| A objects | IL2CPP dev player | 0.272 | 0.638 | 1.375 | 1.87 | 233,472 | 364 |
| A objects | IL2CPP release player | 0.255 | 0.552 | 1.070 | 1.65 | 233,472 | — |
| B new struct array | IL2CPP dev player | 0.100 | 0.387 | 0.481 | 1.43 | 98,304 | 151 |
| B new struct array | IL2CPP release player | 0.102 | 0.349 | 0.470 | 1.01 | 98,304 | — |
| **C pooled** | IL2CPP dev player | 0.073 | **0.088** | 0.103 | 0.289 | **0** | 0 |
| **C pooled** | IL2CPP release player | 0.070 | **0.072** | 0.099 | 0.156 | **0** | — |

Observations: copying into pooled flat buffers is ~0.13 ms mean / 0.17 ms p95 with no steady-state
allocation, well inside 1 ms. Copying into new objects allocates ~192 KB per snapshot and its p95
passes 1 ms in both players. The ADR-0013 JSON shape (`pieces` keyed by id) is unaffected — it is
the in-memory snapshot copy that must be flat and pooled (LP-FEASIBILITY concern 3). Under IL2CPP
every strategy is faster (pooled 0.07 ms mean, 0.07–0.09 ms p95) and even the object copy stays
under 1 ms at p95, but it still allocates ~228 KB per snapshot and passes 1 ms at p99 (1.07–1.38 ms).

**Measurement finding:** `GC.GetAllocatedBytesForCurrentThread()` exists on Unity's Mono but
returned **0** for every strategy (first run), including the one that allocates ~192 KB — it cannot
back the zero-allocation ACs. Use `ProfilerRecorder` ("GC Allocated In Frame") or
`GC.GetTotalMemory` deltas instead.

## V3 — `.json` as TextAsset, exact bytes — PASS (editor, Mono, IL2CPP)

Fixture `Assets/Spikes/Data/golden.json`, 194 bytes, LF endings, UTF-8 non-ASCII (`é`, `★`),
tab/quote escapes, `0.1`, `1e-7`, `-0`, `9007199254740993`, `12345678901234567890`; on-disk SHA-256
`5850a597319b90cb6d4200fae990d6ce01ba51a6d07679e9658fd81b368705cd`.
Editor: imported by `UnityEditor.TextScriptImporter` as a `TextAsset`; `TextAsset.bytes` equals
`File.ReadAllBytes` (True). Editor Play Mode, Mono dev and release players (TextAsset by direct
scene reference): length 194, same SHA-256, `exactBytes = True`. **IL2CPP dev and release players:
length 194, SHA-256 `5850a597…05cd`, `exactBytes = True`.**

## V4 — Assembly definitions — PASS

- `noEngineReferences: true`: the temporary assembly failed to compile with
  `error CS0246: The type or namespace name 'UnityEngine' could not be found` and
  `error CS0103: The name 'UnityEngine' does not exist in the current context`; batch mode aborted
  ("Scripts have compiler errors", exit 1). `Spikes.Core` compiled with 0 `UnityEngine*` references
  (control `Spikes.Runtime`: 80). `System.Security.Cryptography.SHA256Managed` and
  `System.Diagnostics.Stopwatch` are usable from it.
- `defineConstraints: ["UNITY_EDITOR || DEVELOPMENT_BUILD"]` is accepted: `Spikes.DevOnly` present
  in the editor and the development player (`Spikes.DevOnly.dll` in `Managed/`), **absent** from the
  non-development player (no DLL, type lookup null).
- `includePlatforms: ["Editor"]`: `Spikes.Editor` and `Spikes.Tests.EditMode` absent from both
  players' `Managed/` folders and not loadable; `CompilationPipeline` lists only
  `Spikes.Core, Spikes.Runtime` as player assemblies (DevOnly is added by the dev define).

## V5 — AssetPostprocessor and ImportAsset — PASS

Wrote `Assets/Spikes/Data/probe-keep.json` (`{"v":1}`), `AssetDatabase.ImportAsset(path,
ForceSynchronousImport | ForceUpdate)`: `OnPostprocessAllAssets` saw the path; TextAsset text
`{"v":1}`. Rewrote it (`{"v":2}`) and imported again: postprocessor saw it again, text `{"v":2}`.
Probe deleted afterwards.

## V6 — Release step — PASS / PARTIAL

- Switch: `-starhaulReleaseCandidate` on the command line was read by an `-executeMethod` editor
  (`fromArg = True`); `STARHAUL_RELEASE_CANDIDATE=1` in the environment was read in another run
  (`releaseCandidate = True`).
- Refusal before `BuildPipeline.BuildPlayer`: with the project's scene list
  (`Assets/Scenes/SampleScene.unity` at index 0) the gate threw `BuildFailedException:
  [SpikeGate] refused: Bootstrap scene is not at index 0 (rc=True)`; Unity printed
  "Aborting batchmode due to failure: executeMethod method … threw exception." and exited **1**;
  `buildPlayerReached = False`.
- Refusal from inside `BuildPlayer` (`IPreprocessBuildWithReport` throwing `BuildFailedException`):
  report result `Failed`, no exe written, but `BuildPlayer` **returned normally and the editor exited
  0**. A release script must check `report.summary.result` and fail itself.
- Build Profiles in 6.3: `UnityEditor.Build.Profile.BuildProfile` (UnityEditor.CoreModule) has public
  `EditorBuildSettingsScene[] scenes {get;set}`, `bool overrideGlobalScenes {get;set}`,
  `string[] scriptingDefines {get;set}`, `GetScenesForBuild()`, and static
  `GetActiveBuildProfile()` / `SetActiveBuildProfile(BuildProfile)`. In this project
  `GetActiveBuildProfile()` returns **null** (no profile assets; the classic platform profile is in
  use, so `EditorBuildSettings.scenes` is the list). An in-memory profile round-tripped a scene list.
  **Not exercised:** a saved profile asset with `overrideGlobalScenes = true`, and refusing a build
  started from such a profile.

## V7 — Edit Mode raycast in batch mode — PASS

`-batchmode -executeMethod`, new empty scene, `isPlaying = False`, `simulationMode = FixedUpdate`:
a newly created cube was hit at (0, 0.5, 0) (even before `SyncTransforms`); after moving it by
transform to x = 5, a ray at x = 5 **missed without** `SyncTransforms()` and **hit after** it;
`scene.GetPhysicsScene().Raycast` also hit.

## V8 — IMGUI in a development player — PASS (Mono, IL2CPP)

`OnGUI` with `GUI.Box`/`Label`/`Button`, no asset references: 146 Repaint events in the Mono dev
player (also in the release player); screenshot `2026-11-30-engine-spikes-raw/player-dev-imgui.png`
shows the panel. In batch-mode editor Play Mode there are no repaints (expected). **IL2CPP
development player: 146 Repaint and 146 Layout events** (release player also 146); screenshot
`2026-11-30-engine-spikes-raw/player-il2cpp-dev-imgui.png`.

## V9 — EditorOnly tag — PASS

`LayoutMarker_EditorOnly` (tag `EditorOnly`) present in editor Play Mode, **absent** in both
players; the untagged `ControlMarker` present everywhere.

## V10 — Golden fixture and SHA-256 vectors — PASS (editor, Mono, IL2CPP)

Through `new SHA256Managed()` (never `SHA256.Create()`), FIPS 180-4 vectors — empty, `"abc"`,
448-bit, 896-bit, one million `a` — **5/5** in the batch editor, the EditMode test, editor Play Mode
and both Mono players. Golden fixture fingerprint (first 8 bytes, hex) `5850a597319b90cb`
everywhere. This fingerprints the fixture's raw bytes: the real parser and `canonical_bytes` do not
exist yet, so AC24 proper is still open. **IL2CPP dev and release players (managed stripping
`Minimal`, the project's setting): vectors 5/5, fingerprint `5850a597319b90cb`** — `new
SHA256Managed()` survives IL2CPP stripping at this level with no `link.xml`. Higher stripping levels
(Low/Medium/High) were not tried.

---

## Other facts observed

- `com.unity.nuget.newtonsoft-json` is now resolved into `Library/PackageCache` (it appears in
  `com.unity.pipeline` 1.0.1's `package.json`). architecture.md "Facts checked" says no JSON
  package is present; it is present as a transitive dependency, not referenced by game code.
- NGO logged `NetworkSceneManager is skipping duplicate scene path entry …` in editor Play Mode
  while the spike scenes were in the build list; cause not isolated.

## Project state after the spikes

- **Left set on purpose:** `ProjectSettings/EditorSettings.asset` `m_EnterPlayModeOptions: 0 → 1`
  (Enter Play Mode with domain reload off, scene reload on) — architecture.md initialisation order
  step 1 and ADR-0003's risk note assume domain reload off.
- **Restored:** the build scene list (the test's restore did not stick; reverted by hand,
  byte-identical); build side effects in `ProjectSettings.asset` (Input System actions in
  `preloadedAssets`, `m_BuildTargetBatching`), URP `PC_RPAsset` prefilter flags,
  `DefaultVolumeProfile` reserialisation, line-ending rewrites of `GraphicsSettings` and the URP
  global settings (all restored again after the IL2CPP builds, which also wrote an explicit
  `Standalone: 0` scripting-backend entry; backend confirmed back on `Mono2x`); `SceneTemplateSettings.json` removed. `DynamicsManager.asset` never changed.
- **To delete with the spikes:** `StarHaul/Assets/Spikes/` and `Spikes.meta`,
  `StarHaul/Assets/DefaultNetworkPrefabs.asset` (+ `.meta`, generated by NGO for the spike prefab),
  `StarHaul/Builds/Spikes/` (~3.2 GB with the IL2CPP builds, gitignored).

---

## S1-bis (ADR-0005 Verification 1–3) — PASS

Run 2026-11-30 on the same PC, editor 6000.3.29f1, Input System 1.20.1, NGO 2.14.0. Code:
`StarHaul/Assets/Spikes/Runtime/S1bisSpike.cs` (own gate: env `STARHAUL_S1BIS=1` or player arg
`-spikeS1bis`; independent of S1's `-spike`), test `Spikes/Tests/EditMode/S1bisTests.cs`, build
method `SpikeCli.BuildS1bisPlayers` (players contain only `SpikeBootstrap.unity`; the driver is
spawned from `AfterSceneLoad`). Raw files: `2026-11-30-engine-spikes-raw/s1bis/`.

**What the spike installs** (from `BeforeSceneLoad`, after removing every spike type from every
phase): `StarHaulFrame` at index 0 of `Update`; a probe right after it that throws once (frame 51);
a probe at the fallback spot (right after `NetworkEarlyUpdate`); head/tail markers on
`Initialization`, `EarlyUpdate`, `FixedUpdate`, `PreUpdate`, `Update`, `PreLateUpdate`; NGO
`INetworkUpdateSystem` probes at NGO's `EarlyUpdate`, `PreUpdate` and `Update` stages;
`InputSystem.onAfterUpdate` (records `InputState.currentUpdateType`); a
`[DefaultExecutionOrder(-32000)]` MonoBehaviour for `Update`/`LateUpdate`. It runs 300 frames after
the driver's `Start`.

**How it was driven.**
1. `-batchmode -runTests -testPlatform EditMode -assemblyNames Spikes.Tests.EditMode -testFilter Spikes.Tests.S1bisTests`
   — 1/1 passed (`editmode-results.xml`). The test enters Play Mode **three times** with
   `EnterPlayMode(false)` (domain reload off: `epmo.options = DisableDomainReload`). Entries 1–2 run
   **without** the `ExitingPlayMode` removal hook, so entries 2–3 meet a stale entry; entry 3 runs
   with the hook. (An EditMode-driven Play Mode test, as for S1, because Verification 3 needs
   control across entries and back in Edit Mode.)
2. `-executeMethod SpikeCli.BuildS1bisPlayers -s1bisBackend mono` (dev 71.3 s, release 50.4 s,
   Succeeded, stripping `Disabled`) and `-s1bisBackend il2cpp` (dev 199.6 s, release 213.3 s, Succeeded, stripping `Minimal`; a first attempt was killed from outside mid-build before its `finally` ran, leaving the backend on IL2CPP, which the settings restore below undid).
3. Each player: `SpikePlayer.exe -spikeS1bis -spikeOut <json> -logFile <log> -screen-fullscreen 0`;
   each wrote its JSON and quit itself, exit 0. No process left running.

### Verification 1 — head of `Update`, once per frame — PASS

| Run | Entry calls / frames | Double / missed | NGO `EarlyUpdate` before entry | Input dynamic update before entry | Entry before NGO `Update` stage | Entry before MB `Update` |
|---|---|---|---|---|---|---|
| Editor, entry 1 | 301 / 301 | 0 / 0 | 301 ok, 0 bad | 301 ok, 0 bad | 301 ok, 0 bad | 301 ok, 0 bad |
| Editor, entry 2 | 301 / 301 | 0 / 0 | 301 / 0 | 301 / 0 | 301 / 0 | 301 / 0 |
| Editor, entry 3 | 301 / 301 | 0 / 0 | 301 / 0 | 301 / 0 | 301 / 0 | 301 / 0 |
| Mono dev player | 301 / 301 | 0 / 0 | 301 / 0 | 301 / 0 | 301 / 0 | 301 / 0 |
| Mono release player | 301 / 301 | 0 / 0 | 301 / 0 | 301 / 0 | 301 / 0 | 301 / 0 |
| IL2CPP dev player | 301 / 301 | 0 / 0 | 301 / 0 | 301 / 0 | 301 / 0 | 301 / 0 |
| IL2CPP release player (`Minimal` stripping) | 301 / 301 | 0 / 0 | 301 / 0 | 301 / 0 | 301 / 0 | 301 / 0 |

The per-frame runtime trace (markers, probes and callbacks in call order) was identical on every
compared frame (199 of 199 per run, 0 different; the comparison ignores the 0..n `FixedUpdate`
steps), in the editor and the players:

`Initialization.head > EarlyUpdate.head > NGO.EarlyUpdate > FallbackProbe > EarlyUpdate.tail > [FixedUpdate 0..n] > PreUpdate.head > NGO.PreUpdate > Input.after(Dynamic) > PreUpdate.tail > StarHaulFrame > NGO.Update > MB.Update > Update.tail > PreLateUpdate.head > PreLateUpdate.tail`

`Time.realtimeSinceStartupAsDouble` read in the entry increased on every frame of every run
(0 non-increasing frames; editor max dt 364 ms on the first Play Mode frames, Mono release
0.15–82 ms).

### The whole `Update` phase and what runs before the entry

`Update` with the entry installed (identical in all runs):

`StarHaulFrame, [S1bisThrowProbe], Unity.Netcode.NetworkUpdateLoop+NetworkUpdate, ScriptRunBehaviourUpdate, ScriptRunDelayedDynamicFrameRate, ScriptRunDelayedTasks, DirectorUpdate`

Without spike entries it is `NetworkUpdate, ScriptRunBehaviourUpdate, ScriptRunDelayedDynamicFrameRate, ScriptRunDelayedTasks, DirectorUpdate`.
NGO 2.14.0 inserts its `NetworkUpdate` immediately **before** `ScriptRunBehaviourUpdate`
(`NetworkUpdateLoop.cs`, `LoopSystemPosition.Before`), so the entry at index 0 runs **before NGO's
`Update` stage** and before every MonoBehaviour `Update`. `NetworkManager` registers no work at the
`Update` stage (it uses EarlyUpdate, FixedUpdate, PreUpdate, PreLateUpdate, PostScriptLateUpdate,
PostLateUpdate), so nothing of NGO's is skipped by being ahead of it.

**Nothing in `Update` runs before the entry.** Before it in the frame: `TimeUpdate`
(`WaitForLastPresentationAndUpdateTime`), all of `Initialization`, `EarlyUpdate`, `FixedUpdate`
(0..n steps) and `PreUpdate`. The phases as found (NGO's entries included, spike entries removed):

- `Initialization`: `NativeInputRuntime+InputSystemPlayerLoopRunnerInitializationSystem, ProfilerStartFrame, UpdateCameraMotionVectors, DirectorSampleTime, AsyncUploadTimeSlicedUpdate, SynchronizeInputs, SynchronizeState, XREarlyUpdate, NetworkUpdateLoop+NetworkInitialization`
- `EarlyUpdate`: `PollPlayerConnection, GpuTimestamp, AnalyticsCoreStatsUpdate, InsightsUpdate, UnityWebRequestUpdate, ExecuteMainThreadJobs, ProcessMouseInWindow, ClearIntermediateRenderers, ClearLines, PresentBeforeUpdate, ResetFrameStatsAfterPresent, UpdateAsyncInstantiate, UpdateAsyncReadbackManager, UpdateStreamingManager, UpdateTextureStreamingManager, UpdatePreloading, UpdateContentLoading, RendererNotifyInvisible, PlayerCleanupCachedData, UpdateMainGameViewRect, UpdateCanvasRectTransform, XRUpdate, UpdateInputManager, ProcessRemoteInput, NetworkUpdateLoop+NetworkEarlyUpdate, ScriptRunDelayedStartupFrame, UpdateKinect, DeliverIosPlatformEvents, ARCoreUpdate, DispatchEventQueueEvents, Physics2DEarlyUpdate, PhysicsResetInterpolatedTransformPosition, SpriteAtlasManagerUpdate, PerformanceAnalyticsUpdate, TilemapRendererEarlyUpdate`
- `FixedUpdate`: `ClearLines, NewInputFixedUpdate, DirectorFixedSampleTime, AudioFixedUpdate, NetworkUpdateLoop+NetworkFixedUpdate, ScriptRunBehaviourFixedUpdate, DirectorFixedUpdate, LegacyFixedAnimationUpdate, XRFixedUpdate, PhysicsFixedUpdate, Physics2DFixedUpdate, PhysicsClothFixedUpdate, DirectorFixedUpdatePostPhysics, ScriptRunDelayedFixedFrameRate`
- `PreUpdate`: `NetworkUpdateLoop+NetworkPreUpdate, PhysicsUpdate, Physics2DUpdate, PhysicsClothUpdate, CheckTexFieldInput, IMGUISendQueuedEvents, NewInputUpdate, InputForUIUpdate, SendMouseEvents, AIUpdate, WindUpdate, UpdateVideo`
- after `Update`, `PreLateUpdate` ends: `…, PhysicsLateUpdate, NetworkUpdateLoop+NetworkPreLateUpdate, ScriptRunBehaviourLateUpdate, NetworkUpdateLoop+NetworkPostScriptLateUpdate`

Full lists per run: `loop.clean.*` and `loop.installed.*` in the raw JSON.

**Source facts for ADR-0014 (read, not measured):** NGO's `NetworkPreUpdate` (before the entry)
runs `NetworkTimeSystem.UpdateTime()` and, on a new network tick, `NetworkTransform.UpdateNetworkTick`;
NetworkTransform's per-frame apply (`OnUpdate`, interpolation) runs in `PreLateUpdate`'s
`NetworkPreLateUpdate`, i.e. **after** the entry. S&A R9's "NetworkTransform applies → … → tick" is
therefore not the default order on a remote client; ADR-0005 Risks already gives that to ADR-0014.

### Verification 2 — Input System, same-frame visibility — PASS

`InputSystem.settings.updateMode = ProcessEventsInDynamicUpdate` (the package default; the project
has no Input settings asset, `isAsset = False`). The dynamic update is `PreUpdate.NewInputUpdate`:
`Input.after(Dynamic)` fires between `NGO.PreUpdate` and `PreUpdate.tail` every frame, and 301 of
301 entry frames had a dynamic input update earlier in the same frame (all runs).
`EarlyUpdate.UpdateInputManager` is the legacy Input Manager; `FixedUpdate.NewInputFixedUpdate` does
not process events in this mode (no `Fixed` update type was seen in any trace).

Test: a virtual keyboard (`InputSystem.AddDevice<Keyboard>`); every 3 frames the driver's
`LateUpdate` in frame N−1 calls `InputSystem.QueueStateEvent` (Space down, then up: 20 presses,
20 releases). Identical in every run listed above:

| Observed at | Press seen in frame N | Press seen later | `wasPressedThisFrame` in N | Release seen in N |
|---|---|---|---|---|
| Head of `Update` (`StarHaulFrame`) | **20 / 20** | 0 | 20 / 20 | 20 / 20 |
| Fallback spot (after `NetworkEarlyUpdate`) | 0 / 20 | **20 / 20** (frame N+1) | — | — |

The head of `Update` sees an event queued before the frame **in the same frame**; the fallback spot
sees it one frame late, as ADR-0005 D1 predicted. **Caveat:** for the run the spike set
`backgroundBehavior = IgnoreFocus` and `editorInputBehaviorInPlayMode = AllDeviceInputAlwaysGoesToGameView`
(restored after), so synthetic events were neither dropped nor routed to editor updates while the
batch-mode Game View had no focus (`Application.isFocused` False in the editor, True in the
players). Neither setting changes the update mode. A real OS key press was not tested.

### Verification 3 — remove-then-insert, domain reload off — PASS

| Entry | Spike entries found at install | Removed | `StarHaulFrame` after install | Edit Mode count after exit |
|---|---|---|---|---|
| 1 (no exit hook) | none | 0 | 1 | **1** (stale, as S1 found) |
| 2 (no exit hook) | `StarHaulFrame` 1, probes 2, markers 10 | 13 | 1 | 1 |
| 3 (exit hook on) | `StarHaulFrame` 1, probes 2, markers 10 | 13 | 1 | **0** (hook removed 13 at `ExitingPlayMode`) |

Removing from `EditorApplication.playModeStateChanged` (`ExitingPlayMode`) works from a runtime
assembly under `#if UNITY_EDITOR`. A stale entry left in the loop was **not called** in Edit Mode
(0 calls over 30 editor updates after entries 1 and 2).

### Also run

- **Exception thrown by a custom `updateDelegate`** (probe right after the entry, frame 51): Unity
  logs it and **continues the frame**: NGO's `Update` stage, MonoBehaviour `Update`, the `Update` tail
  marker and `PreLateUpdate` all ran that frame, and the entry ran on the next frame. Same in every run.
- **Verification 5 shape:** per-slot `try/catch` inside the entry; slot B threw on frame 61 and slot C
  ran the same frame (every run). Plain C#, recorded for completeness.
- Verification 4 (PCG32 / SplitMix64 / FNV-1a vectors) was **not** run.

### Project state after S1-bis

The builds rewrote `ProjectSettings.asset`, `GraphicsSettings.asset`, URP `PC_RPAsset`,
`UniversalRenderPipelineGlobalSettings` and `DefaultVolumeProfile`; all were restored byte-for-byte
from a snapshot taken before the runs (`EditorBuildSettings.asset` and `ShaderGraphSettings.asset`
to their pre-run state, which was already modified). Scripting backend back on `Mono2x`;
`EditorSettings.asset` keeps domain reload off. Added spike files (delete with `Assets/Spikes`):
`Runtime/S1bisSpike.cs`, `Tests/EditMode/S1bisTests.cs`, `SpikeCli.BuildS1bisPlayers`;
`Spikes.Runtime` and `Spikes.Tests.EditMode` now reference `Unity.InputSystem`. Builds:
`StarHaul/Builds/Spikes/s1bis-*` (gitignored).
