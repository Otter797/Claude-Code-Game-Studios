# ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake

## Status
Accepted

> **Accepted 2026-11-30 by the designer** (`/architecture-decision accept ADR-0004`), after the technical director's review (APPROVE WITH CHANGES; changes applied in `cbe4ca7`) and the V1–V10 engine spike (all PASS).

> **Spike run 2026-11-30: V1–V10 all PASS on 6000.3.29f1** (editor, Mono players, IL2CPP development and release players at `Minimal` stripping; evidence `docs/architecture/spikes/2026-11-30-engine-spikes.md`). Findings to carry into stories: static field initializers do not rerun with domain reload off, so every static needs an explicit reset (V1); a refusal from `IPreprocessBuildWithReport` fails the build but exits 0, so `ReleaseBuild.Run` must check the `BuildReport` result itself (V6); `GetActiveBuildProfile()` returns null in this project, and refusing a build from a saved profile asset was not tried (V6, partial). V10 fingerprinted the fixture's raw bytes only; the parser-level golden test runs once the reader exists. Acceptance now waits only on the designer.

> **Amended 2026-12-03, designer approved, pre-production gate fix.** The drafting note below no longer says acceptance is pending; it points to the 2026-11-30 acceptance. No decision changed. The ADR stays Accepted.

> Written 2026-11-30 under the designer's standing approval: at each design choice the recommended option was taken and is recorded below. The designer accepted it 2026-11-30 (`/architecture-decision accept ADR-0004`; note above).

## Date
2026-11-30

## Last Verified
2026-11-30

## Decision Makers
Designer (project owner), through the standing approval of 2026-11-30 (recommended option taken at every choice; listed under "Choices taken on the designer's behalf"); drafted with Claude (`/architecture-decision`, normal authoring mode). Technical-director gate TD-ADR (step 5.6), 2026-11-30: **APPROVE WITH CHANGES**. Both blocking fixes (release-candidate as an explicit validator argument, D5/V6; V1–V10 everywhere, V10 in the pre-acceptance spike) and all six recommended changes (D7 built-in `SHA256Managed` behind a hashing seam, Alternative 7; reader rationale and the scaled-integer/`double.Parse` test, D3; exact non-float compare in the re-bake, D6; player boot path without Bootstrap at index 0, D2; Presentation read-only architecture test, D4; this record) are applied in this revision. Acceptance remains the designer's.

## Summary
Every Star Haul system takes its definitions, tuning, field limits, layouts and `set` records from one immutable game data catalog, and Game Data & Tuning (GD&T) left the file format, parser, bootstrap code, assembly split, `Vec3d` scope and layout bake to this ADR. Rules data is **strict JSON text in `StarHaul/Assets/Data/Rules/`**, reached by direct reference from a bootstrap scene (no Addressables, no `Resources`), read by a **hand-written strict JSON reader that keeps every number as its text token**; the engine-free `StarHaul.Core` and `StarHaul.Simulation` assemblies (`noEngineReferences: true`, own `Vec3d`) hold the catalog, validator and SHA-256 fingerprint (the built-in `SHA256Managed` behind a hashing seam); layouts are **baked by an editor command into ordinary JSON layout records**, which CI re-bakes and compares; live tuning lives in a `UNITY_EDITOR || DEVELOPMENT_BUILD` assembly that only calls in.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, C#, Netcode for GameObjects 2.14.0 (installed 2026-11-30; ADR-0001 as amended by ADR-0014) |
| **Domain** | Core (scripting runtime, asset import, build pipeline) |
| **Layer** | Foundation (architecture.md layer map: Game Data & Tuning) |
| **Knowledge Risk** | HIGH — Unity 6.3 LTS is after the LLM knowledge cutoff (VERSION.md), and `docs/engine-reference/unity/` has no core, scripting, asset-import or build page: **no API this ADR names is confirmed by the engine reference** |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md`, `deprecated-apis.md`, `current-best-practices.md` (its `[GenerateSerializer]` snippet is ECS-only and unsourced; ADR-0002 already bans it as save guidance, and it is not used here), `plugins/addressables.md` ("assets needed immediately at startup: use direct references"); `StarHaul/Packages/manifest.json` (no Addressables, no JSON package; `com.unity.modules.jsonserialize` is present, i.e. `JsonUtility`); `docs/architecture/architecture.md` (Engine Knowledge Gap Summary, Assemblies, Initialisation order, QQ-06, LP-FEASIBILITY 5) |
| **Post-Cutoff APIs Used** | None that is new in Unity 6. Every engine API used is long-standing but **unverified on 6000.3.29f1** (Verification Required). The parser, catalog and validator are plain C# with no engine call; SHA-256 is .NET Standard 2.1's `System.Security.Cryptography.SHA256Managed` (no engine call; its IL2CPP behaviour is checked by V10). |
| **Verification Required** | Run **V1–V10** as one engine spike before acceptance (TD-ARCHITECTURE condition 3); V10 runs in the spike itself, not only in the later nightly job. **(V1)** `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` and `(BeforeSceneLoad)` both fire with Enter Play Mode Options' domain reload off, and statics reset each entry. **(V2)** `SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive)` called from `BeforeSceneLoad` loads the bootstrap scene; `SceneManager.sceneCount`/`GetSceneAt(i).path` sees it when already open; `Object.DontDestroyOnLoad` on its roots, `SceneManager.UnloadSceneAsync` and `SceneManager.SetActiveScene` behave as R11 needs. **(V3)** A `.json` file under `Assets/` imports as a `TextAsset`, and `TextAsset.bytes` returns the file's exact bytes in the editor and in an IL2CPP Windows player. **(V4)** Assembly definition `noEngineReferences: true` makes any `UnityEngine` use a compile error; `defineConstraints` accepts `UNITY_EDITOR \|\| DEVELOPMENT_BUILD` (GD&T flags `\|\|` as unverified); `includePlatforms: ["Editor"]` keeps editor assemblies out of players. **(V5)** `AssetPostprocessor.OnPostprocessAllAssets` runs after a text asset under `Data/` is imported; `AssetDatabase.ImportAsset` re-imports a file "keep" wrote. **(V6)** The release step: `ReleaseBuild.Run` reads its release-candidate switch from the command line / environment (`-starhaulReleaseCandidate` or `STARHAUL_RELEASE_CANDIDATE=1`) in a `-batchmode -executeMethod` editor and passes it to the validator as an argument; `BuildPipeline.BuildPlayer` is not reached when the pre-build validation fails (`BuildFailedException` or the script returning first); how 6.3 Build Profiles expose each profile's scene list to an editor script, and that a build whose profile does not list `Scenes/Bootstrap.unity` at index 0 can be refused before `BuildPlayer` (D2). No scripting define is involved: `extraScriptingDefines` reaches only the player compile, never the editor or CI where check 10 runs. **(V7)** `Physics.Raycast` against scene colliders works in Edit Mode in a batch-mode editor (`-batchmode -executeMethod`) after `Physics.SyncTransforms()`, for the bake. **(V8)** IMGUI (`OnGUI`) draws in an IL2CPP development player with no asset references (the live tuning panel). **(V9)** The GameObject tag `EditorOnly` strips layout marker objects from player builds. **(V10)** GD&T AC24: the golden fixture parses and fingerprints identically in an IL2CPP Windows player (managed stripping at the project's setting), including the published SHA-256 test vectors through `SHA256Managed` (D7). Part of the pre-acceptance spike; afterwards it repeats as the nightly IL2CPP job (D5 (g)). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (Accepted) — three tiers; Simulation gets plain tuning passed in, never reads an asset. ADR-0002 (Accepted, amended by ADR-0003) — stable string ids, never reused; migrations are pure functions on `SaveDocument`. ADR-0003 (Accepted) — model first, scene second; storm interval and note interval are tuning data. ADR-0007 (Accepted) — catalog load ≤ 0.5 s median on the reference machine (GD&T AC33). ADR-0013 (Accepted) — gather-spot ids from `layout.valley` are saved; `writtenBy` carries the fingerprint as a diagnostic. |
| **Enables** | ADR-0005 (its determinism primitives can sit in `StarHaul.Core`, named here); the ADR-0002 amendment (it may reuse this ADR's strict JSON reader and token writer for `ISaveSerializer`, Save & Load OQ17); ADR-0006 (Input receives `tuning.input` through the registration hub defined here); ADR-0009 (the display view's shape); ADR-0011 (fills the asteroid record's route graph and decides the nav data, into the slots fixed here); the co-op ADR (compares the fingerprint at join) |
| **Blocks** | Every story that loads data: the Game Data & Tuning epic (catalog, validator, fingerprint, bootstrap, error screen, live tuning); the first Home Valley story (GD&T OQ10, Valley OQ4); the Asteroid World layout stories (TR-asteroid-001/004); the first story of every system that is built from tuning |
| **Ordering Note** | Accept only after the engine spike runs V1–V10 (TD-ARCHITECTURE condition 3). It does not wait on ADR-0005: the tick at which live changes apply is Session & Authority's request drain, already fixed by its GDD (R4). |

## Context

### Problem Statement
GD&T (Approved) fixes what the catalog holds and how it is checked, and hands the "how" to ADR-0004 (GD&T OQ1 and OQ10; Dependencies, "ADR-0004 must also decide"; ACs 23b, 24, 29, 32, 42, 43, 50, 54, 65, 71 are provisional on it). Home Valley OQ4 asks how `layout.valley` is baked and stored; Asteroid World R9 needs the same for its record. The lead programmer's feasibility review (LP-FEASIBILITY 5) lists the serializer choice and `Vec3d` scope as undefined, and architecture.md routes QQ-06 (engine-free Simulation with its own `Vec3d`, or engine maths) here. GD&T says this must exist "before the first data story", the first sprint of Milestone A.

### Constraints
- **From GD&T (binding):** read once into immutable plain values; authoring assets are never written at run time except by the editor's "keep" (R8). The catalog is an instance, never static (R8). Catalog and data error screen reached through a bootstrap scene with no Addressables and no `Resources` (R11). Numbers are parsed from text tokens into exact scaled integers (D1); "a serialized double has lost the digits D1 counts". SHA-256 over canonical bytes written with explicit shifts (D4). The parser must report unknown and missing fields (R9 checks 4 and 6). Tuning sets are lists of key records (Dependencies, Parser). Release builds read only their own build content (R11). Live tuning is compiled only into editor and development builds, solo only, and the gated assembly references the core, never the reverse (R11, R12).
- **From the registry:** `simulation_references_netcode` (Simulation never reads assets), `simulation_file_io` (Simulation never touches files), `home_state_in_scene_or_physics` (host decides with no scene).
- **From the project:** no JSON package and no Addressables in the manifest; one hobby developer; Windows 64-bit; IL2CPP players (GD&T AC24).

### Requirements
- One format for rules data that keeps the authored number text, rejects unknown, missing and duplicate fields, and diffs cleanly in git.
- A load path that cannot fail for want of a loader, runs whichever scene Play Mode starts in, and survives domain reload off.
- An assembly split in which the compiler enforces R10 and the gating of R11.
- A layout record per place, baked from its authored scene, that the host reads with no scene, that is fingerprinted, and that CI proves current.
- A fingerprint identical in the editor (Mono) and an IL2CPP player.
- Catalog load ≤ 0.5 s median on the reference machine (ADR-0007).

## Decision

### D1. Rules data is strict JSON text; display data is ScriptableObjects
- **Rules data** (definitions, tuning sets, `limits.*`, `layout.*`, `set.*`) is UTF-8 JSON (RFC 8259) in `StarHaul/Assets/Data/Rules/<owner_system>/`, one file per record for tuning, limits, layout and set records (file name = record id, `tuning.oxygen.json`, `layout.valley.json`) and one file per kind for definitions (`ore.json` holds every `ore.*`). Owner folders use the systems index name in snake_case (`ore_and_item_economy/`).
- **JSON numbers are written as JSON numbers** (`"value": 0.35`), not strings. JSON's number grammar is exactly D1's token grammar (`-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?`), and the reader (D3) keeps each number's text, so D1 counts decimals from what the author wrote.
- **Display data** (names, descriptions, icons, meshes, sounds: R7) is a `DisplayTable` ScriptableObject per kind in `StarHaul/Assets/Data/Display/`, keyed by the same ids. It is not rules data, not validated by R9, not fingerprinted, and may later be served by Addressables (R11 allows it).
- **Committed id lists** (R14): `StarHaul/Assets/Data/Lists/retired-ids.txt` (shipped; Save & Load asks it "known / retired / unknown") and `StarHaul/Assets/Data/Lists/released-ids.txt` (never referenced by the build; read by CI only). Plain text, one id per line, `<id> <build>` on the retired list.

File shapes (every member listed is required unless marked optional; any other member is an error). The `//` notes below are annotations for this ADR only; data files hold no comments (D3):

```text
// tuning.oxygen.json
{ "file_format": 1,
  "records": [ { "id": "tuning.oxygen", "owner": "oxygen",
    "constraints": ["oxygen_low_share <= oxygen_full_share"],          // optional; ASCII ops < <= = >= >
    "values": [ { "key": "oxygen_tank_s", "type": "float", "value": 420, "min": 120, "max": 1200,
                  "step": 10, "unit": "s", "apply": "live",            // step and apply optional (R3)
                  "provisional": true, "rationale": "Prototype carry-over" } ] } ] }

// ore.json (definitions of one kind)
{ "file_format": 1,
  "records": [ { "id": "ore.cobalt",
    "fields": { "stack_max": 20, "worth": 35, "family": "teal", "tier": 1, "toughness": 1.5 } } ] }

// limits.ore.json
{ "file_format": 1,
  "records": [ { "id": "limits.ore", "owner": "ore_and_item_economy",
    "fields": [ { "field": "toughness", "type": "float", "min": 0.5, "max": 10, "step": 0.1,
                  "unit": "level", "apply": "next_run" } ] } ] }
```

`file_format` is a constant (R6), not rules data and not fingerprinted. `limits.layout` is one record whose field names are `<place>.<name>`: `<place>.x`, `<place>.y`, `<place>.z` bound every position of that place per axis, and `<place>.<field>` bounds each other numeric layout field (`valley.kill_height_m`); each entry carries its own `owner` (the place's owner), `apply: restart`, unit `m` or `deg`, and `step: 0.001` for metres.

### D2. Bootstrap, lifecycle and hand-over (GD&T R8, R11, States)
Implemented exactly as GD&T R11 fixes it; this ADR names the parts:

1. `CatalogBootstrap` (static, `StarHaul.Data`): `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)] ResetStatics()` clears every static of the bootstrap and the registration hub; `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)] Boot()` checks every loaded scene by path and, if `Scenes/Bootstrap.unity` is not open, loads it additively.
2. `StartupRoot` (MonoBehaviour in the bootstrap scene) holds direct serialized references to the `DataAssetList` and the data error screen; in `Awake` it destroys itself if a second copy exists, moves its roots to `DontDestroyOnLoad`, unloads the emptied bootstrap scene and makes a gameplay scene active.
3. `CatalogLoader` (plain C#, driven by `StartupRoot`) runs **Loading → Validating → Ready(1) | Failed** synchronously on the main thread: read each `TextAsset.bytes`, decode with a strict UTF-8 decoder (a leading BOM is dropped; an invalid byte is a check-1 failure), parse (D3), validate (D5), build the immutable `CatalogRevision` 1, compute the fingerprint (D7), log one structured start-up event.
4. `CatalogGuard : ICatalogGuard` answers "may a session start / may a save load" (yes only in Ready); `ISessionHost.StartSolo()` and `ISaveQueue.LoadAndWait()` are awaited behind it.
5. `CatalogRegistry` (static registration hub, reset at `SubsystemRegistration`): scene objects register in `Awake` and unregister in `OnDestroy`; registrants get the current revision at Ready, or at once if Ready already; never after Failed.
6. On Failed, the data error screen (built in code: fixed English text, no localisation, no Addressables) covers everything; the only exit is quit.

**Boot path when `Bootstrap` is not build scene 0.** In a player, `Scenes/Bootstrap.unity` must be scene index 0 of the build profile's scene list. This is enforced before any player exists: the release step and the `IPreprocessBuildWithReport` check in `StarHaul.Data.Editor` (every build, release or not) refuse the build with a named error if the active profile's list lacks it or has it elsewhere than index 0 (V6), and CI check (a) fails a profile that omits it. In the editor, where Play Mode may start in any open scene, the `BeforeSceneLoad` hook (step 1) loads Bootstrap additively when it is not already open, so the player-only rule never blocks iteration. If a player were still somehow built without it at index 0, `Boot()` loads it additively from the build list as in the editor; if it is not in the build at all, `Boot()` logs a fatal start-up event and quits, since the catalog and the error screen both live in that scene.

`DataAssetList` is a ScriptableObject at `StarHaul/Assets/Data/DataAssetList.asset` holding `TextAsset` references to every file under `Data/Rules/` plus the retired list. It is generated by an editor command and regenerated by an `AssetPostprocessor` whenever a file under `Data/Rules/` changes; because file names follow D1's convention, an unreadable file is mapped to the record id or kind it should hold (check 1 names it, GD&T AC55).

### D3. Serializer: a hand-written strict JSON reader and token writer (no package)
`StrictJsonReader` and `JsonTokenWriter` live in `StarHaul.Core` (plain C#, no reflection, no engine reference):
- Produces a small tree (`JsonNode`: object, array, string, number, true, false, null) in which **a number is its exact source text** plus its byte span, and every node records line and column.
- Rejects: malformed JSON, trailing commas, comments, `NaN`/`Infinity`, numbers outside the token grammar, a duplicate member name in one object, non-UTF-8 bytes. Malformed text is a **check-1** record (file, line, column); a duplicate member is a **check-4** record.
- Never culture-dependent: numbers are never parsed by `double.Parse` for validation; D1's scaled integers are built from the token's digits, and the double is produced as scaled integer ÷ 10^d (exact by D1's magnitude bound). Mapping a tree to records is hand-written per record class against the owner's schema, so unknown and missing members are reported (R9 checks 4 and 6).
- **"Keep" rewrites only the token span** of each kept value (the reader recorded it), so a kept change is a one-token diff and the rest of the file, including the author's formatting, is untouched.
- **Why hand-written (kept after TD review):** Newtonsoft (`com.unity.nuget.newtonsoft-json`) converts numbers to `double`/`decimal` on read and loses the exact number text D1 counts (Alternative 4); `System.Text.Json` is not shipped in Unity's .NET Standard 2.1 profile, would be a vendored DLL, and its errors give no line/column usable for check-1 records. A strict single-purpose reader is smaller than either workaround.
- **Unit test (required):** for a table of tokens (integers, decimals up to D1's maximum scale, negatives, exponents, values near D1's magnitude bound), the double produced as scaled integer ÷ 10^d equals `double.Parse(token, NumberStyles.Float, CultureInfo.InvariantCulture)` bit for bit. `double.Parse` appears only in this test, as the oracle; it is still banned on the validation path.
- `JsonUtility` and Unity serialization are **banned for rules data** (they fill missing fields and drop unknown ones). No package is added. **The save serializer is not decided here**: it stays the ADR-0002 amendment's (Required ADRs row 5); this reader and writer are offered to it for reuse.

### D4. Assemblies, `Vec3d` and QQ-06
**QQ-06 is answered: the Simulation is engine-free (`noEngineReferences: true`) and uses the project's own double-precision maths.**

| Assembly | Contents | References | Flags |
|---|---|---|---|
| `StarHaul.Core` | ids, `Vec3d`, `Vec2d`, scaled decimals (D1), `StrictJsonReader`/`JsonTokenWriter`, catalog rules-view types, `CatalogRevision`, revision builder (live changes), validator (R9 checks 1–10), schema descriptor types, canonical bytes and the `IHash256` seam over `SHA256Managed` (D7), layout record types and layout record checks; later ADR-0005's determinism primitives | none | `noEngineReferences: true` |
| `StarHaul.Simulation` | every Simulation system; each owner's schemas (tuning set, kinds, layout) and typed tuning records; `SaveModel`, `SaveDocument`, migrations (ADR-0002) | Core | `noEngineReferences: true` |
| `StarHaul.Data` | `CatalogBootstrap`, `StartupRoot`, `CatalogLoader`, `CatalogGuard`, `CatalogRegistry`, data error screen, `DataAssetList`, `DisplayTable`, layout marker components, `VecBridge` (`Vec3d`↔`Vector3`) | Core, Simulation | — |
| `StarHaul.Data.Editor` | `DataAssetList` generator, import-time validation, layout bake, CI entry points, release step | Data, Core, Simulation | `includePlatforms: [Editor]` |
| `StarHaul.Persistence` | file store, serializer, writer thread (ADR-0002) | Simulation, Core | — |
| `StarHaul.Authority` | `ISessionHost`, request queue, tick driver, catalog apply interface `ILiveTuningSink`, `IWorldQuery` impl | Core, Simulation, Data, Persistence, NGO | — |
| `StarHaul.Presentation` | Input, Player Controller, views, HUD | Core, Simulation (read-only use of its types; see below), Data (display view, registry), Authority (published state) | — |
| `StarHaul.DevTools` | live tuning panel (IMGUI, built in code), request building | all of the above, one way | `defineConstraints: ["UNITY_EDITOR \|\| DEVELOPMENT_BUILD"]` |
| `StarHaul.DevTools.Editor` | "keep" (write-back), registered into DevTools through an interface at editor load | DevTools, Data.Editor | `includePlatforms: [Editor]` |
| Tests | `StarHaul/Assets/Tests/EditMode`, `/PlayMode` | as needed; tests touching DevTools carry its define constraint | — |

**Presentation's read-only use of Simulation is enforced by a test, not by the asmdef.** An asmdef reference is all-or-nothing, so the compiler cannot stop Presentation calling a Simulation mutator. An EditMode architecture test does: it scans the IL of every method in `StarHaul.Presentation` (`MethodBody.GetILAsByteArray` resolved through `Module.ResolveMethod`/`ResolveField`, or Mono.Cecil if already present) and fails, naming caller and callee, on any call into a `StarHaul.Simulation` type that is not on the read-only allow-list (property getters, methods marked `[ReadOnlyQuery]`, constructors of value types) and on any store to a Simulation field. State changes go through Authority's request queue only (ADR-0001).

**`Vec3d` scope.** `Vec3d` (and `Vec2d` for outlines) is a `readonly struct` of `double` in `StarHaul.Core` with only what a GDD rule uses: `+`, `-`, scale, `Dot`, `Cross`, `Length`, `LengthSquared`, `Distance`, `Normalized`, equality. Angles in data are degrees (R5); a facing is `yaw_deg`/`pitch_deg`, so no quaternion or matrix type exists. Maths is `System.Math`, never `UnityEngine.Mathf`. It is narrowed to `Vector3` only at the engine boundary (`VecBridge` in `StarHaul.Data`, used by Authority and Presentation). An added operation needs a GDD rule that reads it and a unit test; a general maths library is not added. Cross-peer bit-exactness is not promised for `Vec3d` maths (transcendentals may differ between Mono and IL2CPP); rules that must replay exactly use integers per ADR-0005. Other types LP-FEASIBILITY 5 lists (`PathBuffer`, `AgentKind`, `DrillHitResult`, layer masks, `RequestArgs`/`IntentId`) are routed to ADR-0011 and the ADR-0001 amendment; when defined, value types among them go in `Core` or `Simulation` per this table.

### D5. Validation runs one code path in four places
The validator in `StarHaul.Core` implements GD&T R9 checks 1–10 in order, collecting every failure as a structured record. It runs:

| Where | Checks | Effect of a failure |
|---|---|---|
| Start-up (`CatalogLoader`) | 1–9 | Failed; data error screen; game does not start |
| CI, EditMode test over the real data folder, every push | 1–9; 10 when the CI job sets the environment variable `STARHAUL_RELEASE_CANDIDATE=1` (the test reads it and passes `releaseCandidate: true`) | CI fails |
| Editor import (`AssetPostprocessor` on any file under `Data/Rules/`) | 1–9 on the catalog with that file in place | Records shown in the console; never blocks the import (GD&T R8: text is checked on import, which can be late) |
| "Keep" before writing; the release step before `BuildPlayer` | 1–9 (keep); 1–10 (release step) | Keep refused, file untouched; release build fails before producing a player |

Two kinds are restart-only besides limits and layouts: **`storm`** fields may not be `live` (GD&T check 4), and **`set`** records (`set.rebuild`, `set.onboarding`, GD&T R2 "restart-only") require every `limits.set` field to be `apply: restart`, enforced at check 4.

**CI-only checks** (EditMode tests or CI scripts; none ships in a player): (a) `DataAssetList` regenerated equals the committed one, every file under `Data/Rules/` follows the naming convention, none is in an Addressables group or duplicated into a bundle (trivially passes while Addressables is not installed), and the bootstrap scene is in every build profile's scene list (GD&T AC50); (b) the retired list is append-only against the merge base (git diff); (c) every id on the released list is in the data or on the retired list; an id a save can hold (including a layout spot id) added to the retired list needs a Save & Load migration step (R14); (d) layout bake is current (D6); (e) owners' cross-set CI tests (R3), advisory where the owner says; (f) a log of each set's count of `restart` keys (R3); (g) the golden fingerprint tests (GD&T AC23, 23b, 23c), the SHA-256 published test vectors through the hashing seam (D7), and, in a nightly IL2CPP player job, AC24 (first proven by spike item V10 before acceptance); (h) a release build compiles with `StarHaul.DevTools` absent (AC42).

**Release-candidate is a validator argument, not a scripting define.** Check 10 runs in the editor and in CI, and a scripting define set through `BuildPlayerOptions.extraScriptingDefines` (or a build profile) reaches only the player compile, so it could never switch check 10. The switch is therefore the explicit `releaseCandidate` parameter of `CatalogValidator.Validate` (Key Interfaces): CI sets it from the environment variable `STARHAUL_RELEASE_CANDIDATE=1`; `ReleaseBuild.Run` passes `true` itself; start-up and import pass `false`. The player has no use for the flag (start-up runs checks 1–9 only), so **no `STARHAUL_RELEASE_CANDIDATE` define exists**; if a later story needs release-only player behaviour it adds its own define then, in that story.

**The release step** is a batch-mode editor method `StarHaul.Data.Editor.ReleaseBuild.Run`: it calls the validator with `releaseCandidate: true`, runs checks 1–10, checks the bootstrap scene is build index 0 (D2), and returns a non-zero exit code before calling `BuildPipeline.BuildPlayer` if any fails. A release-candidate build is recognised as one built by this method (V6). External playtest builds go through it too.

### D6. Layouts: baked JSON layout records, checked in two parts
A layout record is an ordinary rules-data file, `Data/Rules/<owner>/layout.<place>.json`, read, validated (D1 of every number against `limits.layout`, ≤ 3 decimals), fingerprinted and restart-only like any other record. The Simulation receives it as plain values (`ValleyLayout`, `AsteroidLayout` in `Simulation`), never reads a scene.

**Authoring.** The place's scene holds `LayoutMarker` components (in `StarHaul.Data`; one subtype per marker kind: spot, arrival point, seam, den, recovery point, zone area, bounds) on objects tagged `EditorOnly` so they do not ship (V9). Ids are typed on the marker.

**Who bakes, and when.** The bake is an **explicit editor command** ("Star Haul ▸ Bake Layout" for the open scene, and `LayoutBake.BakeAll` for `-batchmode -executeMethod`), never an automatic step on scene save. On scene save, a cheap staleness check hashes the bake inputs (marker transforms and fields, collider geometry under the layout root) and warns in the console and the scene view if the committed record is stale; it never blocks the save. The bake:
1. reads markers and samples geometry (`Physics.Raycast` in Edit Mode after `Physics.SyncTransforms`, V7) to build the record;
2. rounds every number half away from zero to 3 decimals with decimal arithmetic and writes it as a token (so the file is exact and stable);
3. runs the **scene checks** (GD&T: "need the scene's geometry"): Home Valley R1–R6 and R9 framing, Asteroid World R5 beacon line of sight, R6 edges, drops and traps, each seam's reach; then runs the **record checks** (the same plain-C# layout checks start-up runs); refuses to write on any failure, naming the rule and id;
4. writes the record with a `"bake"` header (scene path and GUID, editor version, bake tool version, input hash) that is metadata: not rules data, not fingerprinted.

**CI check that a bake matches its scene.** A batch-mode job re-bakes every layout to a temporary folder and compares it with the committed file: structure, ids and enums exactly; numbers within 0.001 (one unit of the last decimal), because physics sampling on another machine can land on the other side of a rounding edge. Any other difference fails CI, so a moved rock cannot ship with a stale layout. Builds always ship the committed file, never a re-bake.

**When a rounding edge flips a non-float field.** The tolerance covers float fields only. A value derived from a sampled float by a threshold (e.g. a `ground_types` tag or slope classification, whether a sample is walkable, a route edge's presence or `one_way`, a list's length) is compared **exactly**: if the re-bake lands on the other side of the threshold, CI fails with a record naming the layout, the id or index and the field, and the two values. The fix is the author's: re-bake on their machine, review, commit. CI never auto-accepts or rewrites the file. If the same field flips repeatedly, the author moves the marker off the edge or the Risks fallback (input-hash compare on a pinned runner) applies.

**Record contents (MVP).** The owner's schema in `Simulation` is the authority for each field list; the starting lists, from the GDDs, are:

| `layout.valley` (Home Valley R1–R9) | `layout.asteroid.<world>` (Asteroid World R2–R9) |
|---|---|
| `ground`: outline (`Vec2d` list), `h_ref_m`, lattice datum (`Vec3d`), height grid (`origin` `Vec2d`, `spacing_m` ≤ 1, `cols`, `rows`, `heights` list, row-major) | `zones`: zone id, outline (`Vec2d` list), `y_min_m`, `y_max_m`, `priority` |
| `arrivals` (first is primary): clearance centre, spawn position, `yaw_deg`, `pitch_deg` | `zone_entrances`: zone id, position, route node |
| `spots`: spot id (`layout.valley.spot.<material>.<nn>`), gatherable id, position | `seams`: seam id, ore id, `pieces`, position, `facing_deg`, drilling point, route node |
| `bounds`: min, max (`Vec3d`); `kill_height_m`; `lowest_walkable_m` | `dens`: den id, creature id, position, route node |
| `slope_samples`: position, `slope_deg` | `ship`: position, `yaw_deg`; `landing_point`; `exit_volume` (centre, half extents, `yaw_deg`); `beacon_points` |
| `storm_horizon`: `bearing_deg`, point (`Vec3d`) | `recovery_points`: id, route node |
| `menu_view`: position, `yaw_deg`, `pitch_deg` | `bounds_outline` (`Vec2d` list), `kill_height_m` |
| `ground_types`: outline, tag (enum; Audio footsteps) | `route_nodes`: position, `exit_distance_m`; `route_edges`: `a`, `b`, `one_way` |
| `d_hop_m`, `d_home_m` (F4, measured at bake) | — |

Positions are `Vec3d` records `{x, y, z}` written as `[x, y, z]`; route nodes are referenced by index. **How the route graph and creature navigation are built is ADR-0011's** (TR-asteroid-002/003, QQ-07); this ADR fixes only their slots in the record and that they are baked, checked and fingerprinted like the rest. Spot ids obey R2's six-segment limit (owners keep names flat), are unique across the catalog, and fall under R14.

### D7. Fingerprint and the co-op join check
- Exactly GD&T D4: `first_8_bytes(SHA256(canonical_bytes(rules_view)))`, big-endian, shown as 16 lowercase hex. `canonical_bytes` and the hashing seam are in `StarHaul.Core`. SHA-256 is **the built-in `System.Security.Cryptography.SHA256Managed`** (.NET Standard 2.1, usable from a `noEngineReferences` assembly), constructed with `new SHA256Managed()` and **never `SHA256.Create()`**, which resolves through `CryptoConfig` by name and is what IL2CPP managed stripping can break. It sits behind a one-method seam, `IHash256` (`Sha256ManagedHash` the only production implementation), so a fallback can replace it without touching the fingerprint code. It is proven by the golden fingerprint test and the FIPS 180-4 / NIST published test vectors (empty input, `"abc"`, the 448-bit and 896-bit messages, one million `a`), run in EditMode (Mono) in CI and in the IL2CPP player (V10, then nightly). The hand-written SHA-256 of the earlier draft is dropped (Alternative 7): the built-in class is less code to own, and the tests above catch exactly the failure the hand-written one guarded against. Integers are written byte by byte with shifts, never `BitConverter`.
- Rules view = every definition, tuning value, limits record, layout record and `set` record. Excluded: display data, `rationale`, `provisional`, `owner`, schema author defaults, `file_format`, a layout's `"bake"` header, development settings.
- Layout fields become records by the definition rule: a record-typed field (a `Vec3d`, a spot) is written as its parts in declared order; a list is tag 5 in data order. This **fixes the layout part of D4** that GD&T left provisional (AC23b's last row, AC71).
- `CatalogRevision` carries `Fingerprint` and `Revision1Fingerprint`; `Modified` is true only while they differ.
- **Co-op (Tier 2a):** the joining client sends its revision-1 fingerprint in the join request; the host refuses the join with reason `catalog_mismatch` when it differs from the host's revision-1 fingerprint, **or** when the host's current fingerprint differs from its revision 1 (live-modified, GD&T Edge Cases). Because layouts are fingerprinted, a layout mismatch blocks the join. The message and transport are the co-op ADR's; in the MVP the fingerprint is logged, shown on the error screen and the panel, and written to `writtenBy` (ADR-0013) as a diagnostic.

### D8. Live tuning (development builds, solo only)
- `StarHaul.DevTools` (define constraint `UNITY_EDITOR || DEVELOPMENT_BUILD`) holds the panel and builds requests; it starts itself from its own `RuntimeInitializeOnLoadMethod`, builds its UI entirely in code (IMGUI), and no scene or prefab serializes any of its types. A development setting outside the catalog (`PlayerPrefs` key `starhaul.dev.live_tuning`, default on) can switch it off.
- It calls only `ILiveTuningSink.Submit(LiveTuningRequest)`, defined in `StarHaul.Authority` (ships in every build) and implemented by Session & Authority's request queue, so the change queue is the one request path (ADR-0001: no second path).
- A request names a tuning set and key, or a definition id, field and list index, with the value as its text token or as exact scaled integer and scale `d` (GD&T R12 step 1).
- At the first tick in At Home or In Run, Authority hands the queued requests to `CatalogRevisionBuilder` (Core, plain C#): each is checked against the revision built from the requests accepted before it (D1, set or in-definition constraints); accepted ones become **one** new immutable `CatalogRevision n+1`; refusals carry check records for the panel and log.
- **`apply` values:** `live` → applied in that revision; `next_run` → checked now against the catalog with held changes in place, held, re-checked in order and applied as one revision at the next run launch or return home, discarded when a join is accepted; `restart` → never applied in the session, shown pending until "keep" writes it and the game restarts. Requests naming a `limits.*`, `layout.*` or `set.*` record are refused (`limits_are_fixed`, `layout_is_fixed`, `set_is_fixed`) and the revision is unchanged.
- Hand-over: each Simulation system with a tuning set implements `ITunable<TTuning>.Retune(TTuning next)` (its typed, immutable tuning record built by its schema); readers outside the Simulation (Input, Player Controller) read the published revision at the start of their next update (R10). A revision never crosses the network.
- "Reset" builds requests back to revision 1's values per key, following each key's `apply` (R12 step 7).
- **"Keep"** (`StarHaul.DevTools.Editor`, editor only): runs D5 on the catalog the files would give with the kept values in place; refuses with the records on any failure; otherwise rewrites only the kept tokens (D3), writing the token as exact decimal text from the scaled integer, then `AssetDatabase.ImportAsset`. "Keep set" writes every changed value of a set at once.
- Every accepted, held, applied and refused change is one structured log event (R12 step 5).
- **Storm reschedule** (GD&T Dependencies): allowed as a development-only request through this same gated path, implemented by Storms itself (no rule outside Storms) and specified by the first Storms story.

### Architecture Diagram

```
 Edit time                                         Run time (every build)
 ─────────                                         ──────────────────────
 Data/Rules/**/*.json ──► AssetPostprocessor ──► validator (Core) ─► console
        ▲     │                                   BeforeSceneLoad
        │     └──► DataAssetList.asset ◄──────── Bootstrap.unity ─► StartupRoot (DontDestroyOnLoad)
        │          (generated, direct refs)                              │
  LayoutBake ◄── place scene + LayoutMarkers            TextAsset.bytes ─┤
  (editor cmd)   scene checks + record checks                            ▼
        │                                         StrictJsonReader ─► validator ─► CatalogRevision 1
  layout.<place>.json                              (Core, no engine)    (R9 1–9)     + fingerprint (D4)
                                                                            │ Failed ──► data error screen
 CI: EditMode validator · golden fingerprint ·                       Ready │
     re-bake compare · manifest · retired/released                         ▼
     lists · release-without-DevTools compile        CatalogGuard ─► StartSolo / LoadAndWait
                                                     Authority builds Simulation systems (typed tuning, R10)
 Dev builds only:                                    CatalogRegistry ─► Input, Player Controller, views
 DevTools panel ─► ILiveTuningSink ─► S&A request queue ─► tick: CatalogRevisionBuilder ─► revision n+1
                                                         ─► ITunable.Retune / published revision
 Editor only: "keep" ─► validator ─► rewrite token span ─► ImportAsset
```

### Key Interfaces

```csharp
// ── StarHaul.Core (noEngineReferences) ─────────────────────────────────────
public readonly struct Vec3d { public readonly double X, Y, Z; /* +, -, *, Dot, Cross, Length, Distance, Normalized */ }
public readonly struct Vec2d { public readonly double X, Z; }

public interface ICatalog { long Revision { get; } ulong Fingerprint { get; } }     // architecture.md, unchanged
public sealed class CatalogRevision : ICatalog {                                     // immutable; no public setters (AC30)
    public long Revision { get; } public ulong Fingerprint { get; } public ulong Revision1Fingerprint { get; }
    public bool Modified => Fingerprint != Revision1Fingerprint;
    public RulesView Rules { get; }                                                  // plain values only
    public IdStatus Lookup(string id);                                               // Known | Retired | Unknown (R14)
}
public sealed class ValidationRecord {                                               // R9: structured, compared by tests
    public int Check; public IReadOnlyList<string> Assets, Ids, Fields; public string Message; /* + typed extras */ }
public interface ISchemaSource { IReadOnlyList<TuningSetSchema> Sets { get; }
    IReadOnlyList<KindSchema> Kinds { get; } IReadOnlyList<LayoutSchema> Layouts { get; } }
public static class CatalogValidator {                                               // releaseCandidate: explicit argument,
    public static IReadOnlyList<ValidationRecord> Validate(IReadOnlyList<DataFile> files, ISchemaSource schemas,
                                                           RetiredList retired, bool releaseCandidate); }  // never a define (D5)
public interface IHash256 { byte[] Hash(byte[] data); }                              // seam; prod impl wraps new SHA256Managed()
public sealed class CatalogFingerprint { public CatalogFingerprint(IHash256 hash);
                                         public ulong Of(RulesView rules);
                                         public static byte[] CanonicalBytes(RulesView rules); }
public sealed class CatalogRevisionBuilder {
    public RevisionResult Apply(CatalogRevision current, IReadOnlyList<LiveTuningRequest> batch, HeldChanges held); }

// ── StarHaul.Simulation ────────────────────────────────────────────────────
public interface ITunable<TTuning> where TTuning : class { void Retune(TTuning next); }

// ── StarHaul.Data (engine) ─────────────────────────────────────────────────
public enum CatalogState { Unloaded, Loading, Validating, Ready, Failed }
public interface ICatalogGuard { bool MayStartSession(string caller, out string error);
                                 bool MayLoadSave(string caller, out string error); }
public interface ICatalogConsumer { void OnCatalog(CatalogRevision revision); }       // handed at Ready / at once
public static class CatalogRegistry { public static void Register(ICatalogConsumer c);
                                      public static void Unregister(ICatalogConsumer c); }  // reset at SubsystemRegistration
public interface IDisplayView { bool TryGet(string id, out DisplayEntry entry); }

// ── StarHaul.Authority (ships in every build) ──────────────────────────────
public interface ILiveTuningSink { void Submit(in LiveTuningRequest request); }       // implemented by S&A's queue
```

### Implementation Guidelines
- Rules data **must** be JSON text under `StarHaul/Assets/Data/Rules/`, named by D1's convention; it **must never** be a ScriptableObject, a prefab field, a scene value or code.
- Rules data **must never** be read with `JsonUtility`, Unity serialization, `double.Parse` for validation, or any culture-dependent call; only `StrictJsonReader` and D1's scaled integers.
- The catalog **must** be reached through `Bootstrap.unity`'s direct references; it **must never** load through Addressables, `Resources`, a loose file or a download.
- `StarHaul.Core` and `StarHaul.Simulation` **must** keep `noEngineReferences: true`; Simulation types **must never** hold a `UnityEngine` type, a `CatalogRevision`, or a `float` where the GDD says double (AC29).
- `Vec3d` **must** be narrowed to `Vector3` only in `VecBridge`; `Mathf` **must never** appear in Core or Simulation.
- No scene object **may** read tuning in `Awake`, `OnEnable` or `Start`; it **must** register with `CatalogRegistry`.
- No type of `StarHaul.DevTools` **may** be serialized in a scene or prefab, and no shipped assembly **may** reference it.
- Layout records **must** be written only by `LayoutBake`; a hand edit fails the CI re-bake compare.
- A new record class, kind or unit **must** be a GD&T change first; this ADR only encodes them.
- Every validator rule **must** have an EditMode test using factory-built `DataFile`s (no asset loading, R10).
- Release-candidate **must** reach the validator only as its `releaseCandidate` argument (CI environment variable, `ReleaseBuild.Run`); it **must never** be read from a scripting define.
- SHA-256 **must** be created with `new SHA256Managed()` behind `IHash256`; `SHA256.Create()` and `HashAlgorithm.Create(string)` **must never** be used.
- Presentation **must never** call a Simulation mutator or store to a Simulation field; the architecture test (D4) enforces it.

### Choices taken on the designer's behalf (standing approval, 2026-11-30)
1. Rules data as JSON text, display data as ScriptableObjects (Alternatives 1–3).
2. A hand-written reader and writer; no JSON package (Alternative 4).
3. QQ-06: engine-free Simulation and Core with an own `Vec3d`/`Vec2d` (Alternative 5).
4. Bake by explicit command, staleness warning on save, CI re-bake compare with a 0.001 tolerance (Alternative 6).
5. Live tuning panel in IMGUI built in code; on/off setting in `PlayerPrefs` (allowed for settings, registry `progress_in_engine_preferences`).
6. `set` records enforced restart-only at check 4; live requests on `set.*` refused.
7. A development storm-reschedule request is allowed, owned by Storms.

## Alternatives Considered

### Alternative 1: ScriptableObject assets for rules data
- **Description**: One ScriptableObject per set or kind, numbers held as strings (GD&T D1 allows it), edited in the inspector, checked by `OnValidate` and a save callback.
- **Pros**: Inspector editing; Unity tracks references; checks run as the asset is edited.
- **Cons**: Unity serialization silently drops unknown fields and fills missing ones, defeating R9 checks 4 and 6 (GD&T Dependencies, Parser); Play Mode edits persist into the asset unless guarded (AC32); YAML diffs are noisy; "keep" goes through `SerializedObject`.
- **Rejection Reason**: Checks 4 and 6 would need a second parser over the YAML anyway.

### Alternative 2: Both — ScriptableObjects for authoring, JSON exported for the build
- **Description**: Author in the inspector, export text for loading.
- **Pros**: Inspector editing plus a strict text load.
- **Cons**: Two sources of truth; an export step that can be forgotten; the fingerprint is over the export, not what the designer sees.
- **Rejection Reason**: Two truths for one number is what GD&T exists to prevent.

### Alternative 3: Text read from `StreamingAssets` or beside the executable
- **Description**: Load JSON files from disk at start-up.
- **Pros**: Editable without a rebuild.
- **Cons**: Breaks R11 (a player could change tuning; fingerprint no longer identifies the build); file I/O at boot can fail before the error screen exists.
- **Rejection Reason**: R11.

### Alternative 4: A JSON package (`com.unity.nuget.newtonsoft-json`)
- **Description**: Add Newtonsoft and read with `JsonTextReader`.
- **Pros**: Mature, well known.
- **Cons**: Not in the manifest; numbers are converted to double or decimal on read, so the exact token (exponents, trailing zeros) is lost unless worked around; reflection-based paths need IL2CPP stripping care; a ~400-line strict reader is smaller than the workaround.
- **Rejection Reason**: Needs a package for a worse fit to D1.

### Alternative 5: Allow engine value types (`Vector3`, `Mathf`) in the Simulation (QQ-06)
- **Description**: Simulation references `UnityEngine.CoreModule`; AC29 bans only `UnityEngine.Object` types.
- **Pros**: No own maths type; no conversions.
- **Cons**: 32-bit floats where GD&T R3 demands doubles; EditMode tests still run, but nothing stops a `MonoBehaviour` or asset read creeping in; `IWorldQuery` already takes `Vec3d` (architecture.md).
- **Rejection Reason**: The compiler check is cheap and R3's doubles need it.

### Alternative 6: Bake automatically on scene save, or at build time
- **Description**: Re-bake on every save, or in a pre-build step.
- **Pros**: The record can never be stale on disk.
- **Cons**: The asteroid bake (route graph, scene checks) can be slow; a save that fails a scene check would leave a half-written state; a build-time bake ships an artefact nobody committed or reviewed.
- **Rejection Reason**: An explicit, reviewable bake plus a CI comparison gives the same guarantee with committed files.

### Alternative 7: The project's own hand-written SHA-256 (the earlier draft's choice)
- **Description**: Implement FIPS 180-4 SHA-256 in plain C# in `StarHaul.Core`, instead of the .NET class.
- **Pros**: No dependence on the runtime's crypto classes or on IL2CPP stripping keeping them; identical code on Mono and IL2CPP by construction.
- **Cons**: ~150 lines of security-flavoured code to own and test. The stripping concern applies to `SHA256.Create()`, which looks the algorithm up by name through `CryptoConfig`; `new SHA256Managed()` is a direct, statically visible constructor call that the linker keeps, and `System.Security.Cryptography` is part of .NET Standard 2.1, so it is available to a `noEngineReferences` assembly. The published test vectors and the golden fingerprint test, run under both Mono and IL2CPP, detect any divergence either way.
- **Rejection Reason** (TD review 2026-11-30): no stronger reason than stripping was recorded, and `new SHA256Managed()` avoids it. Use the built-in class behind `IHash256`; if V10 or the nightly job ever shows it missing or divergent under IL2CPP, a hand-written implementation drops in behind the same seam.

## Consequences

### Positive
- One strict parser, one validator, one fingerprint function, used in the editor, CI, start-up and the release step: they cannot disagree.
- The compiler enforces R10 (Simulation cannot see assets or the loader) and R11 (release builds cannot reach live tuning).
- Numbers keep their authored text end to end, so D1, the panel and "keep" are exact, and "keep" produces one-token diffs.
- Layouts are reviewable text in git, fingerprinted, and proven current by CI.
- No package added; nothing is reflection-based, and SHA-256 is constructed directly (`new SHA256Managed()`), so IL2CPP stripping has nothing name-based to break.
- SHA-256 is the runtime's own, behind a seam: no hashing code to own, and a fallback can replace it without touching the fingerprint.

### Negative
- Designers edit JSON by hand (no inspector) until a dedicated editor window is written.
- The project owns a JSON reader and a small maths type, each with its own tests; SHA-256 needs only its test vectors and the golden test.
- `SHA256Managed` is marked obsolete in modern .NET (SYSLIB0021). It is supported in Unity's .NET Standard 2.1 profile today; a future CoreCLR-based Unity may warn on it, at which point the seam's implementation changes to `SHA256.HashData` or a hand-written one (Alternative 7), proven by the same tests.
- Presentation's read-only use of Simulation rests on an IL-scanning architecture test and an allow-list that must be kept current.
- `Vec3d`↔`Vector3` conversions at every engine boundary.
- An import-time check is late when automatic refresh is off (GD&T R8 accepts this).
- Re-baking is a manual step; forgetting it fails CI rather than being prevented.

## Risks
- **Engine behaviour on 6.3 differs from long-standing Unity (V1–V10).** Mitigation: one spike before acceptance; each item has a fallback (V4 `||`: two assemblies with one define each, or a project-wide `STARHAUL_DEV` define; V6: if the command-line argument is awkward in the CI image, the environment variable alone, both read by `ReleaseBuild.Run`; V9: markers removed by the bake's own build preprocessor; V10: if `SHA256Managed` is stripped or diverges under IL2CPP, a `link.xml` entry, else the hand-written implementation behind `IHash256`).
- **Catalog load exceeds 0.5 s** with a large asteroid route graph and the valley height grid. Mitigation: the reader is single-pass and allocation-light; measure in the first catalog story on the reference machine (ADR-0007); if needed, the route graph moves to a compact numeric list encoding inside the same JSON (still tokens, still fingerprinted).
- **CI re-bake flakes on rounding edges.** Mitigation: the 0.001 tolerance; the bake rounds with decimal arithmetic; if it still flakes, compare the input hash instead and re-bake on a pinned runner.
- **Hand-edited JSON errors frustrate the designer.** Mitigation: import-time check with line and column; every failure reported in one pass.
- **`DataAssetList` drifts from the folder.** Mitigation: regenerated on import and checked in CI.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| game-data-and-tuning.md | R1–R2: four record classes plus `set`; kinds; `limits.*` with required `apply`; layouts restart-only and fingerprinted (TR-data-001) | D1 file shapes; D5 check 4 (storm, set); D6; D7 |
| game-data-and-tuning.md | R3, R5, D1: full tuning record; 64-bit floats; numbers from text tokens (TR-data-002) | D1 (JSON numbers keep their text), D3 |
| game-data-and-tuning.md | R7, R8: immutable catalog; rules view vs display view; read once; never static (TR-data-003) | D1 (display ScriptableObjects), `CatalogRevision`, D2 |
| game-data-and-tuning.md | R8, R11: bootstrap scene, `BeforeSceneLoad`, statics reset at `SubsystemRegistration`, registration hub, nothing reads tuning in `Awake`/`Start` (TR-data-004, 005) | D2 |
| game-data-and-tuning.md | States: catalog guard blocks `StartSolo` and `LoadAndWait` until Ready (TR-data-006) | D2 step 4, `ICatalogGuard` |
| game-data-and-tuning.md | R9: ten ordered checks, structured records, CI test, editor check (TR-data-007) | D5 |
| game-data-and-tuning.md | R11: no Addressables or `Resources`; generated asset list; CI manifest check; release reads shipped content only (TR-data-008, 009) | D1, D2, D5 (a) |
| game-data-and-tuning.md | R10: constructor injection; readers outside the Simulation pick up a new revision next frame (TR-data-010, 011) | D4, D8 hand-over |
| game-data-and-tuning.md | R12: live tuning, dev-gated assembly, change queue, revision n+1, `apply` semantics, keep, reset, solo only (TR-data-012) | D8 |
| game-data-and-tuning.md | R13, D4: SHA-256 fingerprint, IL2CPP-safe, golden test, co-op join refused on mismatch (TR-data-013) | D7 |
| game-data-and-tuning.md | R14: retired and released id lists, CI checks (TR-data-014) | D1, D5 (b), (c) |
| game-data-and-tuning.md | AC33: load ≤ 0.5 s median (TR-data-015) | Performance Implications; measured per ADR-0007 |
| game-data-and-tuning.md | Dependencies: SHA-256 under IL2CPP; assemblies; parser; editor checks per format; build gating; release-candidate recognition; layout baking | D3, D4, D5, D6, D7 |
| home-valley.md | R7, OQ4: baked `layout.valley`, host never reads the scene; validator names rule and id (TR-valley-001, 002) | D6 |
| asteroid-world.md | R9: baked record with zones, seams, dens, ship, recovery points, route graph; two-part validator (TR-asteroid-001, 004) | D6 (route graph build itself: ADR-0011) |
| architecture.md | QQ-06; LP-FEASIBILITY 5 serializer choice and `Vec3d` scope; Assemblies table | D3, D4 |

## Performance Implications
- **CPU**: Start-up only: one pass over every rules file (expected well under 100 ms for a few MB of JSON; unmeasured), validation and one SHA-256. Live tuning builds a revision at most once per tick when requests are queued, development builds only.
- **Memory**: The rules view plus each file's text during load; the text and trees are dropped at Ready. Revisions held by live tuning are development-only.
- **Load Time**: Inside GD&T AC33's ≤ 0.5 s median, ≤ 1 s worst (ADR-0007); first measured by the first catalog story.
- **Network**: None in the MVP. From Tier 2a, 8 bytes (the fingerprint) in the join request.

## Migration Plan
No game code exists. GD&T's "slimming" note (Dependencies) can move D1/D2/D4 implementation detail and R11's hook into references to this ADR once it is accepted; that is a GD&T edit for its owner, not part of this ADR.

## Validation Criteria
- The engine spike passes V1–V10 on 6000.3.29f1, V10 in an IL2CPP Windows player.
- The SHA-256 published test vectors and the golden fingerprint pass through `IHash256`/`SHA256Managed` in EditMode and in the IL2CPP player.
- The reader test shows scaled integer ÷ 10^d equals `double.Parse(…, CultureInfo.InvariantCulture)` for every token in its table.
- CI validation with `STARHAUL_RELEASE_CANDIDATE=1` runs check 10 and without it does not; `ReleaseBuild.Run` runs check 10 with no define set and refuses a profile without Bootstrap at index 0.
- A re-bake that flips a non-float layout field fails CI with the layout, id and field named.
- The Presentation architecture test fails on a seeded call to a Simulation mutator and passes on the real code.
- GD&T ACs 23, 23b (including the layout row), 23c, 24, 25–33, 42, 43, 50, 54, 55, 65, 70, 71 pass with the format, assemblies and names fixed here.
- An architecture test proves `StarHaul.Core` and `StarHaul.Simulation` reference no engine assembly and no shipped assembly references `StarHaul.DevTools`.
- Moving one valley rock marker without re-baking fails CI; re-baking passes.
- The catalog loads in ≤ 0.5 s median on the reference machine with MVP content.

## Related
- ADR-0001 (Accepted) — tiers; tuning passed in; Simulation assembly
- ADR-0002 (Accepted) — ids, migrations, `SaveDocument`; its amendment owns the save serializer and may reuse D3
- ADR-0003 (Accepted) — model first; storm and note intervals as tuning
- ADR-0007 (Accepted) — reference machine; catalog load budget
- ADR-0013 (Accepted) — `writtenBy` fingerprint; saved gather-spot ids
- ADR-0005 (to write) — determinism primitives in `StarHaul.Core`; tick at which live changes apply
- ADR-0011 (to write) — route graph and navigation baked into the asteroid record
- `design/gdd/game-data-and-tuning.md`, `design/gdd/home-valley.md`, `design/gdd/asteroid-world.md`
- `docs/architecture/architecture.md` — Required ADRs row 1, QQ-06, Assemblies, Initialisation order
