# ADR-0010: Home Rendering — Piece Views, Stash Contents Instancing, URP Feature Set

## Status
Accepted

> **Accepted 2026-12-01 by the designer** (`/architecture-decision accept ADR-0010`), after the technical director's review (2026-12-01; changes applied) and its before-acceptance engine spikes (results in its Status notes below). Designer choices confirmed 2026-12-01.

> **Designer 2026-12-01:** design choices (a)–(e) confirmed as recommended: hands FOV 55°, Low/Medium preset cuts as listed (D9's fallback order), SMAA, grass hidden under every ground-touching piece, and Home Valley's `menu_view.fov_vertical_deg` 60; the GDD syncs applied 2026-12-01. The art director's items (f) and (g) stay open for the first grey-box.

> **Spike 2026-12-01** (`spikes/2026-12-01-render-spikes.md`; Unity 6000.3.29f1, URP 17.3.0, Forward+, Render Graph, D3D12, IL2CPP development player, reference machine, 1920×1080 windowed): **R1 PASS** — the GPU Resident Drawer held all 7,603 runtime-pooled instances and 2,400 LOD groups; batches p50 235 with it on vs 2,802 off; BatchRendererGroup Variants must be **Keep All (`m_BrgStripping: 2`)**: with the project's 0 the player has no `DOTS_INSTANCING_ON` variants and every GRD renderer is invisible; runtime trilight changes indirect light in the same frame with no `DynamicGI` call; GPU occlusion culling cost +0.48 ms render thread p95 for no gain. **R2 PASS** — 4,800 models in 5 chunks of 960 cost 0.048 ms p95 main thread, 0 B on steady frames, lit by the sun and Forward+ point lights; one 2,000-instance call drew all 2,000. **R3 PASS (proxy scope)** — `home_2000` proxy + 4,800 models: frame p95 4.25 ms, worst-1% mean 11.1 ms vs the 16.6 ms bar (the frame interval is capped at the 240 Hz refresh in windowed mode; CPU main p95 1.38, render thread 0.78, GPU 1.17 ms; full rebuild ≈ 65 ms); grass, rain and the storm show were not in the proxy. **R4 PARTIAL** — the hands keep their size at FOV 60–90 and draw over a wall 0.3 m away under Render Graph; position offset untested; depth test `Always` shows the hand's back faces (D3 updated). **R10 home PASS** — with no baked lighting the ambient probe and default sky reflection are present (gloss luma 177, not black). D1, D3, D5 and D9 below carry the results.

> **Amended 2026-12-03, designer approved, pre-production gate fix** (review 2026-12-03 A2 and its LOW engine flag). D9's change-frame line now names lighting-blend frames, which D5 already counted against it ("A frame applying one change list, or a lighting-blend frame"); its 2.0 ms value is unchanged. D5's reflection cubemap swap stays unblended, and its one step inside the 4 s storm blend is recorded as art-director look item (h). No decision changed. Status stays Accepted.

> **Amendment 2026-12-03** (designer approved; architecture review r2, `architecture-review-2026-12-01-r2.md`). Status stays Accepted. (1) **ADR Dependencies:** ADR-0009, ADR-0011 and ADR-0012 moved out of Depends On (the row already said no input from them was needed) to Enables/Related, which breaks the declared ADR-0010 ↔ ADR-0012 cycle. (2) **D5, home ambient writes:** `ValleyLightState` writes the trilight ambient only when the lighting state changes, never every frame, matching ADR-0012 D2's rule; each changed frame costs about 0.2 ms main thread through the GPU Resident Drawer's probe re-upload. (3) **D5, home reflection:** `ValleyLightState` owns the home's reflection cubemap and supplies it through `customReflectionTexture` (one per calm/storm look), per ADR-0012 D2's per-rig rule, so the dark storm show does not reflect the daylight default sky.

## Date
2026-12-01

## Last Verified
2026-12-01

## Decision Makers
Designer (project owner), through the standing approval (recommended option taken at every choice); drafted with Claude (`/architecture-decision`, normal authoring). Engine-specialist validation (step 5.5) and the technical-director gate TD-ADR (step 5.6): **NOT ASSESSED** — skipped for this draft at the caller's direction (the parent session runs a review next); both should run before acceptance. **TD review 2026-12-01: CONCERNS; changes applied; engine spikes still required before acceptance** (D1 lists ADR-0012's `RunScreenFxFeature` on the shared `PC_Renderer`; BatchRendererGroup Variants = Keep All required and confirmed by R1 in an IL2CPP player; storm-show 1% low aligned to ADR-0007's 16.6 ms; one quality authority with ADR-0012; spike items added for probes, runtime trilight ambient and Render Objects under Render Graph; R9 merged with ADR-0012 R4). Design choices are sorted under "Choices taken on the designer's behalf": the designer's, the art director's at the first grey-box, and technical ones that need no designer call.

## Summary
The home must draw up to 2,000 built pieces and 4,800 stash display models at p95 ≤ 16.6 ms on ADR-0007's reference machine, show the valley with no day and night and a storm on one horizon, and give the first-person camera a separate hands pass; no ADR yet says how on URP 17.3. This ADR decides that **built pieces are pooled GameObjects with colliders and LOD groups drawn through the GPU Resident Drawer (SRP Batcher as the fallback)**, that **stash display models have no GameObjects and are drawn with `Graphics.RenderMeshInstanced` from cached matrices rebuilt only on change**, that the valley ground is **Unity Terrain** with authored-mesh trees, **project-owned instanced grass** and one global wind state, that lighting is **fully real-time** (one sun, ambient and fog blended by the storm state; no lightmaps), that storm rain is **VFX Graph** around the camera, that the hands are drawn by a **Render Objects feature with its own field of view**, and that every material uses one **packed mask** (R metallic, G occlusion, B height/reserved, A smoothness).

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0 (`com.unity.render-pipelines.universal`), Shader Graph 17.3.0 (resolved as a URP dependency), C#; target player Windows x64 IL2CPP |
| **Domain** | Rendering |
| **Layer** | Core (architecture.md layer map: Home Valley's "valley scene, menu view" and Player Controller's camera are Core; Building's piece views and Stash's in-world contents are Feature and build on this) |
| **Knowledge Risk** | HIGH — Unity 6.3 LTS is after the LLM knowledge cutoff (VERSION.md); architecture.md lists Rendering (URP) as a HIGH-risk domain: GPU Resident Drawer, VFX Graph on URP, URP terrain, grass and wind, mask-map layout and instancing are named there as unverified |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`; `modules/rendering.md` (RenderGraph, GPU Resident Drawer enable switch, SRP Batcher, `Graphics.RenderMeshInstanced` + `RenderParams`, Volume system, Rendering Debugger); `breaking-changes.md` (legacy Particle System → VFX Graph); `deprecated-apis.md` (Rendering: `CommandBuffer.DrawMesh`, `OnPreRender`/`OnPostRender`, `Camera.SetReplacementShader`; Particles); `current-best-practices.md` (GPU instancing); `docs/architecture/spikes/2026-11-30-engine-spikes.md` (no rendering item; "Project state" notes on `PC_RPAsset`); the project's `StarHaul/Assets/Settings/PC_RPAsset.asset`, `PC_Renderer.asset`, `ProjectSettings/GraphicsSettings.asset`, `QualitySettings.asset`, `Packages/manifest.json`, `packages-lock.json`; ADR-0004, ADR-0005, ADR-0006, ADR-0007, ADR-0008, ADR-0014; art bible Sections 2, 6 and 8 (by section) |
| **Facts read from the project (2026-12-01)** | `PC_Renderer`: `m_RenderingMode: 2` (Forward+), one renderer feature (`ScreenSpaceAmbientOcclusion`), native render pass on. `PC_RPAsset`: SRP Batcher on, dynamic batching off, `m_GPUResidentDrawerMode: 0` (off), GPU occlusion culling off, HDR on, MSAA 1, main light shadows 2048 / 4 cascades / 50 m, additional-light shadows on, light layers on, terrain holes on, default Volume profile with bloom. `GraphicsSettings`: `m_BrgStripping: 0`. Quality levels: `Mobile`, `PC` (current). Packages: no `com.unity.visualeffectgraph`; `com.unity.modules.terrain`, `terrainphysics`, `wind`, `particlesystem` present. |
| **Post-Cutoff APIs Used** | GPU Resident Drawer (URP asset setting, Unity 6+; only the enable switch is in the reference); `Graphics.RenderMeshInstanced` with `RenderParams` (in the reference; behaviour beside the GPU Resident Drawer and the per-call instance limit are not); URP 17 Render Graph renderer features (Render Objects with a camera override); VFX Graph 17.3 on URP; URP Terrain Lit. The GPU Resident Drawer, `RenderMeshInstanced` and Render Objects were spiked 2026-12-01 (R1, R2, R4 partial); VFX Graph and Terrain Lit are not yet verified (R6, R9). |
| **Verification Required** | **Before acceptance — the home render spike (R1–R4, R10), greybox meshes, IL2CPP development player on the reference machine at 1920×1080, VSync off, frame rate uncapped (ADR-0007):** **(R1)** With the GPU Resident Drawer on (URP asset), Forward+ (set) and `GraphicsSettings` **BatchRendererGroup Variants = Keep All** (the project's `m_BrgStripping: 0` may strip BRG variants from player builds; record the enum value Keep All serialises to and confirm the BRG draws **in the IL2CPP player, not the Editor**, where stripping does not apply), 2,000 runtime-instantiated, pooled piece GameObjects with URP Lit materials, a 3-level `LODGroup` and main-light shadows are drawn through it (Frame Debugger / Rendering Debugger show BRG draws, not one draw per renderer); swapping `MeshFilter.sharedMesh` (sound ↔ damaged) and toggling a renderer keep it drawn; record CPU main/render thread and GPU time with GPU occlusion culling on and off; record what makes a renderer fall out of it (a `MaterialPropertyBlock`, a non-SRP-Batcher-compatible shader, static batching). R1 also confirms that writing the **trilight ambient** (`RenderSettings.ambientMode = Trilight`, sky/equator/ground colours) at runtime visibly and immediately changes the indirect light of non-lightmapped URP Lit objects in the player, and records whether any call (e.g. `DynamicGI.UpdateEnvironment`) is needed (D5). **(R2)** `Graphics.RenderMeshInstanced(RenderParams, Mesh, 0, NativeArray<Matrix4x4>)` with `shadowCastingMode = Off`, a `worldBounds` per chunk and URP Lit with GPU instancing enabled draws 4,800 instances in chunks of at most 1,023 under Forward+ next to the GPU Resident Drawer, receives the main light and Forward+ additional lights, allocates 0 bytes per frame, and costs ≤ 0.2 ms main thread per frame for all chunks; record whether one call above 1,023 instances is split by the engine. **(R3)** `home_2000` (Save & Load's reference home, 40 stashes × 24 full slots, 4,800 display models) with terrain, trees and grass at the default preset: frame time p95 ≤ 16.6 ms (Stash AC 50's bar, with greybox art) and the allocations in D9 measured; `FrameTimingManager` GPU time readable (ADR-0007 Verification 1). **(R4)** a URP 17.3 Render Objects renderer feature filtered to a `Hands` layer with the camera override (field of view and position offset) draws the hands after opaques with depth cleared or tested as needed, **under Render Graph** (Compatibility Mode off), at any player field of view from 60° to 90°; fallback: an overlay camera in a camera stack. **(R10)** In an IL2CPP player of a scene with **no baked lighting** (never "Generate Lighting"), the ambient probe and the default reflection probe are present, so URP Lit gloss (ore) reflects the sky, not black; if not, the fallback is "Generate Lighting" once per scene (environment only, no lightmaps) or one runtime-rendered reflection probe (D5); record which. **Before the first camera story:** **(R5)** `Camera.fieldOfView` is vertical with the camera's default field-of-view axis, so a 60° menu view keeps its vertical frame at 16:9 and 4:3. **Before the first valley art story:** **(R6)** URP 17.3 Terrain: Terrain Lit with four layers, each with a mask map (record the channel order Terrain Lit reads); the terrain collider is hit by ADR-0004's Edit Mode bake raycasts (V7 with Script physics, ADR-0008 Verification 4); a heightmap at ≤ 1 m spacing holds the building ground within ±0.10 m after the bake. **(R7)** URP Lit reads metallic from R and smoothness from A of its Metallic map and occlusion from G of its Occlusion map, so one packed texture serves both slots (D7). **(R8)** A Shader Graph vertex-wind graph reading global shader properties is SRP Batcher compatible, is drawn by the GPU Resident Drawer for trees (LOD groups) and by `RenderMeshInstanced` for grass chunks. **Before the first storm-show story or ADR-0012's first VFX story, whichever comes first:** **(R9)** the **joint VFX Graph spike** (one spike, shared with ADR-0012 R4): `com.unity.visualeffectgraph` resolves to the version matching URP 17.3.0 and runs under URP Render Graph in an IL2CPP Windows player; camera-local rain, spawn rate from an exposed property, particles killed by the home mask bound as an **exposed `Texture2D` property** on the `VisualEffect` (D6); cost over the 60 s show; plus ADR-0012 R4's GPU event, 0 B `SendEvent` and lit-particle record; fallback: the built-in Particle System. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0007 (Accepted) — reference machine, measurement rules, whole-frame budgets this ADR splits; ADR-0005 (Accepted) — frame pipeline P1–P8, Presentation runs after P8; ADR-0014 (Accepted) — every view reads only `PublishedStateMirror`; change lists stamped with the model revision; ADR-0004 (Accepted) — assemblies (views in `StarHaul.Presentation`), display data as ScriptableObjects, `layout.valley` (`menu_view`, `storm_horizon`, ground) and the Edit Mode bake, Presentation's read-only Simulation allow-list; ADR-0008 (Accepted) — layer table (`Pieces`, `World`, `ViewOnly`) and `PhysicsLayers`; ADR-0003 (Accepted) — home model, views rebuilt from the model (D1/D7), 2,000-piece target; ADR-0006 (Accepted) — `InteractBlock` mask covers pieces and stashes (colliders this ADR places). (The HUD, navigation and run-presentation ADRs are not dependencies: this ADR assumes ADR-0007's 0.5 ms for the HUD; see Enables and Related.) |
| **Enables** | ADR-0009 and ADR-0011 (related, no dependency either way: the HUD keeps ADR-0007's 0.5 ms; navigation is independent); ADR-0012 (run scene presentation: works within the URP feature set fixed in D1 and the Volume rules in D5); Building's piece-view and ghost stories; Stash's in-world contents story; the storm show story; Home Valley's valley art and menu-view stories; Player Controller's camera story; Visual Feedback & Lighting's valley stories (Vertical Slice) |
| **Blocks** | The first Building view story (Required ADRs row 10); Stash AC 41/50 stories; Storms AC 21/24 stories; Home Valley R9 menu view story; Player Controller R11 camera/hands story; any story that adds a material, shader, terrain, vegetation or VFX asset to the home |
| **Ordering Note** | R1–R4 and R10 ran 2026-12-01 (greybox; R4 PARTIAL); R5, R4's position offset and the hands' depth approach before the first camera story; grass, rain and storm-show frame lines of R3 at their first stories; R6–R8 before the first valley art story; R9 (the joint VFX Graph spike with ADR-0012 R4) before the first storm-show or run VFX story. ADR-0012 is written against D1 (it must not change the pipeline asset's shared settings without amending this ADR); its `RunScreenFxFeature` is listed in D1. |

## Context

### Problem Statement
`architecture.md` lists Rendering (URP) as HIGH risk and routes "Render Graph, GPU Resident Drawer, VFX Graph on URP, URP terrain, grass and wind, mask-map layout, instancing for 4,800 stash models and 2,000 home pieces" to this ADR (Engine Knowledge Gap Summary; Required ADRs row 10; QQ-11). The 2026-12-01 architecture review flags it: TR-stash-007's 4,800 instanced models and 2,000 pieces at p95 ≤ 16.6 ms "rest on ADR-0010, unwritten. GPU Resident Drawer / instancing choice is unassessed". Seven home TRs are gaps and two are partial. ADR-0007 left "the rest of the 16.6 ms frame (gameplay views, VFX, audio, physics)" to "ADR-0010/0012 and the first profiling pass, not guessed". The art bible (Section 8, Technical view) asked for the same answers and asserted none: draw calls for a 2,000-piece home, batching conditions, vegetation and wind, storm weather on VFX Graph, the URP mask-map channel layout, LOD settings, terrain.

### Constraints
- **One truth on the host; views never write** (ADR-0001, ADR-0014): every view reads `PublishedStateMirror`, on the host as on a client, and is rebuilt from data, never from scene contents (ADR-0003 D1/D7).
- **Frame order** (ADR-0005 D2): requests drain in P6, change lists are published in P8, and Presentation views run afterwards in MonoBehaviour `Update`/`LateUpdate` of the same frame.
- **Physics** (ADR-0008): piece colliders are Presentation-owned objects on the `Pieces` layer and are what `IWorldQuery`, the player's movement and Input's `InteractBlock` ray hit; `SimulationMode.Script`; a moved collider is seen by queries only after `Physics.SyncTransforms()` (P3 / T0).
- **Budgets** (ADR-0007): whole frame p95 ≤ 16.6 ms with 4,800 display models and a 2,000-piece home at 1080p; the storm show's 1% low ≤ 16.6 ms, also with reduced weather (ADR-0007, aligned from 16.7 ms on 2026-12-01); home UI ≤ 0.5 ms; measured only in a player on the reference machine, VSync off.
- **Art bible**: standard URP Lit materials and shared texture sets so batching works (Section 8); one material per mesh; colour + normal + one packed mask per material; three LODs for pieces, trees, boulders; grass thins and fades with distance; storm grey from sky, fog and light, never a full-screen grade (Section 2); no day and night (Section 2 notes).
- **No package beyond need**: Addressables is not used (GD&T); a package is added only by the story that needs it.
- Hobby team of one: prefer engine features over custom renderers, but never stake a GDD AC on an unverified feature without a fallback.

### Requirements
- A built piece appears in the frame its placement is accepted (Building, Game Feel: "within 34 ms solo"); rubble has no collider; one ramp collider per stair flight (TR-building-014).
- Stash contents show in the world in the same tick as the change list (Stash R8, AC 41; TR-stash-006); up to 4,800 small models at p95 ≤ 16.6 ms (Stash F3, AC 50; TR-stash-007).
- A covered-cells read for interior light volumes (Building, Vertical Slice; TR-building-015).
- The valley: no day and night; the storm look on one horizon; terrain or meshes decided (Home Valley R1, R10, OQ 8; TR-valley-013).
- The menu view: a fixed camera at 60° vertical, live, framed at 16:9 and 4:3 (Home Valley R9; TR-valley-011).
- The first-person camera: player field of view 60°–90°, hands with their own fixed field of view, Reduce motion respected by every camera offset (Player Controller R11; TR-player-011).
- The pack glow from Pack F3, presentation only (TR-pack-008).
- The 60 s storm show with reduced weather at 1% low ≤ 16.6 ms (ADR-0007's bar; Storms R7, AC 21, AC 24; TR-storms-012, whose registry text still reads 16.7 ms).

## Decision

### D1. The URP feature set (one pipeline configuration for the whole game)
- **Renderer:** the existing Universal Renderer in **Forward+** (`PC_Renderer`, already set), **one renderer shared by the home and the run scene** (no separate run renderer). Forward+ removes the per-object additional-light limit (needed by interior fill lights, D8, and the helmet lamp, ADR-0012) and is required by the GPU Resident Drawer.
- **Batching:** **SRP Batcher on** (already), **GPU Resident Drawer on** ("Instanced Drawing"; R1 passed), which **requires** Forward+ (set) and **`GraphicsSettings` BatchRendererGroup Variants = Keep All, serialised as `m_BrgStripping: 2`** (enum `BatchRendererGroupStrippingMode`: KeepIfEntitiesGraphics = 0, StripAll = 1, KeepAll = 2). The project's current **0 (KeepIfEntitiesGraphics) makes every resident-drawer object invisible in a player** (R1: no `DOTS_INSTANCING_ON` variants built; the Editor does not show the fault). Set it in **Project Settings > Graphics** (or on `GraphicsSettings.asset` through `SerializedObject`); the editor scripting property `EditorGraphicsSettings.batchRendererGroupShaderStrippingMode` is read-only. **GPU occlusion culling starts off** (R1: +0.48 ms render thread p95 with no gain on the proxy; revisit with real walls and art, D9 step 4); **dynamic batching off** (already); **static batching off** in Player settings (a precaution: runtime `StaticBatchingUtility.Combine` did not pull renderers out in R1, build-time static batching was not tested).
- **Shading:** every opaque world material is **URP Lit** (pieces, rock, ore display models, trees' trunks, the ship) or a **Shader Graph Lit** graph only where a vertex function is needed (grass, leaves: D4; cloud wall: D5). No custom HLSL shader per asset. **What drops a renderer out of the GPU Resident Drawer (R1):** a **`MaterialPropertyBlock`** on it, or a shader that is **not SRP Batcher compatible** (a property outside `UnityPerMaterial`); either one is silently not taken. So no `MaterialPropertyBlock` on any world renderer, every shader keeps all material properties in `UnityPerMaterial`, and per-object variation is by **per-instance material variants** from the shared set (material instances, as D8's pack glow does) or SRP-Batcher-compatible material properties. **Mesh swaps (`MeshFilter.sharedMesh`), `renderer.enabled` toggles and `SetActive` are fine**: the renderer stays drawn or returns to the drawer (R1).
- **Post-processing:** the Volume framework only (`modules/rendering.md`): **bloom and tonemapping live in the URP asset's default Volume profile** (so every scene, home and run, gets them), with the **bloom threshold above 1.0** so only HDR emissives bloom (the pack glow, magenta points, ore; pairs with ADR-0012 R6); one global Volume profile per valley state blended by weight on top (D5); SSAO as the existing renderer feature. No full-screen colour grade carries the storm (art bible Section 2).
- **Custom passes:** only through Render Graph `RecordRenderGraph` (`modules/rendering.md`); `ScriptableRenderPass.Execute`, `CommandBuffer.DrawMesh`, `OnPreRender`/`OnPostRender` and `Camera.SetReplacementShader` are banned (`deprecated-apis.md`). The renderer features on the shared `PC_Renderer` are exactly: **SSAO** (present), **Render Objects for the hands** (D3), and **ADR-0012's `RunScreenFxFeature`** (its passes are enqueued only while the death drain or low-health edge is active, so the home pays nothing for it).
- **Quality levels:** the template's `Mobile` and `PC` levels are replaced by **Low / Medium / High**, each pointing to its own URP asset (sharing `PC_Renderer`), matching Menus & Settings' quality preset (low / medium / high: Visual Feedback & Lighting's fallbacks). **High is the default** and is the "default quality preset" Storms AC 24 and Stash AC 50 are measured at. What Low and Medium reduce is in D9's fallback order; those cuts, as listed, were **confirmed by the designer 2026-12-01** (Visual Feedback & Lighting owns its fallbacks, Accessibility & Options its reduced weather).
- **One quality authority:** the Low / Medium / High preset is the only player-facing quality control. In the run scene the selected preset also sets the **starting step of ADR-0012's `RunLookQuality` fallback** (a per-preset field; High starts at step 0); ADR-0012's `auto` only steps further down from there. No second quality setting exists. **Every preset, Low included, meets ADR-0012 D10**: additional-light shadows on and **≥ 4 spot-shadow slots** (the helmet lamp, co-op lamps later); Low cuts shadow resolution or distance, never these.
- **HDR on, MSAA off** (already 1 sample); anti-aliasing by the camera's post-process AA (**SMAA**, confirmed by the designer 2026-12-01 over FXAA; no TAA, which smears ore glints).

### D2. Built pieces: pooled GameObjects drawn by the GPU Resident Drawer
- **One `PieceView` per piece in the mirror's home model**, from a per-piece-type pool (prefabs referenced from Building's `DisplayTable`, ADR-0004 D1). Each prefab: a root on layer `Pieces` holding the piece's **colliders** (boxes, or one simplified convex mesh), and a visual child with `LODGroup` (3 levels, art bible Section 8) whose renderers use the tier's shared URP Lit material. Static between changes; no Rigidbody (ADR-0008).
- **Damage stages are mesh swaps** on the same renderers (sound ↔ damaged, `MeshFilter.sharedMesh` from the display table), never a material or colour change (art bible Section 3; Building AC 46). **Upgrade** (stick → amber) swaps mesh and material set in place.
- **Stair flights:** the visual child shows the steps; the root holds **one ramp `BoxCollider`** along the flight's slope and no step colliders (Building R2's "one smooth ramp collider per stair flight").
- **Rubble:** a `RubbleView` (one shared mound mesh, URP Lit, **no collider**, on `ViewOnly`) for each piece a `StormReport` lists as fallen, kept by the view layer only (not in the model, not saved: Building OQ 5), removed when a piece is placed in that socket, on the next accepted repair, or on reload (Building States).
- **Apply path:** `HomeView` subscribes to the mirror's home change list. In the frame a placement is accepted (P6) the change list is published (P8) and `HomeView` applies it in `Update` after the pipeline: take from the pool, set transform, mesh and material, enable. **The collider is at its final pose at once**; the 0.15 s settle drop and dust puff move only the visual child (Building Visual/Audio), so physics and `IWorldQuery` never see a moving piece. Queries see the new collider after the next P3/T0 `SyncTransforms` (ADR-0008), which is the first query after acceptance. Remove, repair and storm results apply the same way.
- **Full rebuild** (load, scene load, full state after a revision gap: ADR-0014 D4) clears every `PieceView` back to its pool and rebuilds from the mirror. Pools are pre-warmed during load to the save's piece counts per type, so play never instantiates in a frame that also applies a change list unless a type's pool is empty.
- **Fallback if R1 fails** (the GPU Resident Drawer cannot draw the pieces, or costs more than it saves): keep the GameObjects and draw them with the SRP Batcher alone; the shared material per tier keeps SRP Batcher batches large. Merging pieces into combined meshes is **not** a fallback: it breaks per-piece damage, repair and culling (art bible Section 8).

### D3. The first-person camera, the hands, and the menu view
- **One scene camera** per local player, owned by a `CameraRig` (`StarHaul.Presentation`) on the camera child of the player prefab (ADR-0008 D3: pitch on the camera child). Its vertical field of view is the player's **Field of view** setting (60°–90°, default `fov_vertical_deg` 70°: Player Controller R11; Menus & Settings F2), applied on change, never per frame. No field-of-view change on sprint, no roll (PC R11).
- **Camera offsets** (head bob, hand sway, landing dip, eye smoothing: PC F5, R11) are computed by Player Controller; `CameraRig` applies them. **Every camera shake in the game goes through `CameraRig.AddShake`**, which returns without effect while Reduce motion is on (PC R11: "every other system's camera shake (a storm, a hit) must read it"). No system moves the camera transform directly.
- **Hands and held tool** are on a render-only layer **`Hands`** (no colliders, in no physics mask, collides with nothing, like ADR-0008's `ViewOnly`; added to `PhysicsLayers` as a named constant). `PC_Renderer`'s opaque and transparent layer masks exclude `Hands`; a **Render Objects renderer feature** draws `Hands` after opaques with a **camera override field of view `hands_fov_vertical_deg`** so the hands are neither stretched by the player's setting nor clipped into walls (PC R11; R4). The value is a Player Controller tuning knob, default **55°** (confirmed by the designer 2026-12-01). **R4 (PARTIAL, 2026-12-01):** the FOV override holds the hands at the same size across camera FOV 60–90 and draws them over walls under Render Graph; but depth test `Always` shows the hand mesh's own back faces. So the hands **must not rely on depth `Always` alone**: hand meshes use **back-face culling**, and the hands get their own depth by a **depth-clear approach** (a first pass that clears or overwrites depth for the hands, then `LessEqual`), chosen and verified at the first camera story. The camera override's **position offset was not exercised; that check moves to the first camera story** (with R5). Fallback if either fails: an overlay camera for `Hands` in a camera stack.
- **The menu view** (Home Valley R9): the same camera, moved by `CameraRig.EnterMenuView()` to `layout.valley.menu_view` (position, `yaw_deg`, `pitch_deg`), with the player's body and `Hands` hidden and the field of view set to **60° vertical**. The 60° becomes a field of the menu view in Home Valley's layout schema (`menu_view.fov_vertical_deg`, value 60; confirmed by the designer 2026-12-01 and added to Home Valley's layout schema the same day) so the bake's framing check (ADR-0004 D6, Home Valley R9) and the camera read one number; until Home Valley's schema adds it, a named constant in `CameraRig` with a test asserting 60. The view is **live**: the valley renders exactly as in play (damage, storm on the way, storm show), with the menu's slight dim as a Volume weight (art bible Section 2, Menus row). Camera field-of-view axis stays vertical (R5), so 4:3 keeps the vertical frame the bake checked and narrows horizontally, which R9's 4:3 check already covers.

### D4. The valley: Unity Terrain, mesh trees, project-owned grass, one wind state (Home Valley OQ 8, QQ-11)
- **Ground: Unity Terrain** (one terrain, Terrain Lit, up to four layers: valley grass ground, dirt, stone, slope rock; 4K authored, 4K or 2K shipped per the art bible's measured decision), heightmap spacing ≤ 1 m over the building ground (R6). The terrain collider is on layer `World`. The host never reads it: ADR-0004 D6's bake samples it in Edit Mode into `layout.valley` (height grid, outline, slopes), and CI re-bakes it. Terrain trees and terrain detail (grass) are **not** used.
- **Trees, boulders, loose valley rock:** ordinary mesh prefabs with 3-level `LODGroup`s, static, layer `World`, URP Lit for bark and rock and one Shader Graph Lit leaf material with vertex wind; drawn by the GPU Resident Drawer (D1). Gather-spot piles are Home Valley/Gathering views of the same kind (one model per unit, Home Valley Visual/Audio), drawn like pieces.
- **Grass: `GrassField`**, a project-owned renderer: clump instances (art bible: "soft clumps", one shared atlas) scattered by an editor tool into a `GrassField` ScriptableObject (display data, ADR-0004 D1: not rules data, not fingerprinted), stored in **chunks of at most 1,023 instances on a 16 m grid**, each with its bounds, and drawn with `Graphics.RenderMeshInstanced` (no shadows cast; receives shadows). Per frame, `GrassField` draws only chunks whose bounds pass the camera's frustum and whose distance is within the preset's grass distance; density thins and clumps fade with distance in the shader, not by model swap (art bible Section 8). Grass is hidden under built pieces by the **home mask** (D6), so a foundation never has grass through it.
- **Wind:** one `WindState` (`StarHaul.Presentation`) sets global shader properties once per frame (`Shader.SetGlobalVector`/`SetGlobalFloat`: direction, strength, gust phase) from Visual Feedback & Lighting's state blend (its R6, F1, F6: calm breeze → rising wind on the way → strong storm sway). Grass and leaf graphs read them (R8). **Reduced weather** (Accessibility & Options) scales sway strength only (its row: "reduces rain density and wind sway only"). Unity's `WindZone` is not used (it drives terrain trees and SpeedTree, neither of which the valley uses).

### D5. Valley lighting, the storm look and the storm show (TR-valley-013, TR-storms-012)
- **Fully real-time lighting, no lightmaps, no Adaptive Probe Volumes:** one directional sun with shadows (calm: about 5,000 K, high; fixed direction, **no day and night**: Home Valley R1, R10), ambient as a **trilight gradient** (sky, equator, ground) set directly so no environment GI recompute is needed (R1 confirms runtime changes take effect in the player), URP fog, SSAO. With no baked lighting, the **ambient probe and default reflection probe** must still exist in the player or ore gloss reflects black; **R10 passed for the home (2026-12-01)**: Unity's built-in lighting data supplies the ambient probe and the default sky reflection cubemap, gloss reflects the sky, and no "Generate Lighting" is needed. (In a dark scene that default reflection is the wrong, daylight sky; a runtime reflection probe had no effect and a runtime custom reflection cubemap fixed it: ADR-0012 D2 makes each light rig, the home's included, supply its own.) The look without baked bounce light is flatter; **the art director confirms the flatter unbaked fill at the first grey-box**. The home is player-built and changes, and the storm changes the sky, so baked light would be wrong in both cases (Visual Feedback & Lighting's technical-artist note). The skybox is a sky material whose tint follows the state.
- **`ValleyLightState`** (`StarHaul.Presentation`) is the one writer of sun intensity, colour and shadow strength, ambient gradient, fog colour and density, sky tint, the home's reflection cubemap and the global Volume weights. It reads Storms' published state and countdown from the mirror and applies Visual Feedback & Lighting's R6 looks through its F1 blend and F6 approach (`p`, `wall`, `sun`). At Storm (no sun) the sun's intensity reaches 0 and its shadows are switched off, which also removes the shadow passes' cost during the show.
- **Ambient write rule (2026-12-03):** `ValleyLightState` writes the trilight colours **only when the lighting state changes** (the blended value differs from the last write by more than 1/1024 per channel, ADR-0012 D2's epsilon): on a storm-state change and through the F1/F6 blend that follows, **never every frame** in a steady state. Each changed frame recomputes `ambientProbe`, and the GPU Resident Drawer then re-uploads every instance's probe: about **+0.2 ms main thread per ~7.6 k resident instances** (render spike R1, `modules/rendering.md`), outside the view markers. That cost is a render spike on the blend's frames and is counted against D9's change-frame line ("A frame applying one change list, or a lighting-blend frame"), not the steady-frame line.
- **Home reflection cubemap (2026-12-03):** this ADR owns the home's rig, so `ValleyLightState` sets `RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom` and assigns `RenderSettings.customReflectionTexture` = the calm or the storm look's cubemap (one small cubemap per look), **when the look changes** (not blended), per ADR-0012 D2's rule that every light rig supplies its own. During the dark storm show the storm cubemap is in place, so gloss never reflects Unity's daylight default sky. Because the swap is not blended, the gloss reflection changes in one step inside F1's 4 s `storm_blend_s` trilight blend; this is **accepted as a look item for the art director** (h, below), judged at the storm-show story, where the swap's cost (whether it triggers a GPU Resident Drawer re-upload) is also measured.
- **The storm horizon:** a **cloud-wall mesh** (a curved band beyond the rim, Shader Graph unlit, alpha-blended, depth-tested) placed once at load on `layout.valley.storm_horizon.bearing_deg`, rising to F6's `wall` angle; nothing else in the sky moves to that side. "One horizon" is thus a placement fact from the layout, not an art convention.
- **Rain: VFX Graph** (`com.unity.visualeffectgraph` 17.3.0, added by the first storm-show story; R9), one effect parented to the **active camera** (player or menu view), spawning in a box around and above it, so rain cost does not scale with the valley. Spawn rate is an exposed property from `ValleyLightState` (0 outside the show; ramp in, hold, ramp out over `storm_show_s`); **reduced weather** lowers spawn rate. Particles die below the home cover mask's roof height (D6; the mask reaches the graph as an exposed `Texture2D` property), so it does not rain inside a roofed space. Splashes, if any, are the art lead's and are budgeted inside D9's VFX line. Fallback if R9 fails: the built-in Particle System with the same exposed parameters (`breaking-changes.md` lists it as deprecated, not removed).
- **The storm show's damage** (Storms R7: lean, fall to rubble, a stash emptying, within the first 10 s) arrives as ordinary change lists and `StormReport`s; D2 and D6 draw it. The show adds no rule.

### D6. The home mask: one small texture for grass and rain
`HomeMask` (`StarHaul.Presentation`) is a 2D texture over the building ground's bounding rectangle, **one texel per 3 m lattice cell** (about 27 × 20 for the target ground; Home Valley R1, Building R2), from the lattice datum corner in `layout.valley`. Channel R: 1 if any ground-touching piece occupies the cell (grass hidden there); channel G: the height of the lowest cover piece over the cell, or "none" (rain killed below it). It is rebuilt from the mirror's home model **only when a home change list arrives** (never per frame; at most one rebuild per frame), and bound with its origin and cell size **twice, explicitly**: as a global shader texture for the grass graph (D4), and as an **exposed `Texture2D` property (plus origin and cell-size properties) on the rain `VisualEffect`** (D5), not read from a global there (VFX Graph is not relied on to see global shader textures; R9). Grass and rain sample it; nothing else does. It is derived from piece positions only, so it needs no Simulation call.

### D7. Materials and the packed mask
- **Texture set per material:** base colour, normal, and **one packed mask: R metallic, G ambient occlusion, B height (terrain layers) or unused (0), A smoothness.** On URP Lit the same mask texture is assigned to the Metallic map slot (metallic from R, smoothness from A, "Metallic Alpha" source) and to the Occlusion map slot (occlusion from G); on Terrain Lit layers it is the layer's mask map. One layout for both, so one export preset serves every artist file (art bible Section 8: "Colour, normal and one packed mask per material"). R7 and R6 confirm the channel reads; if Terrain Lit's order differs, the terrain export preset differs and the mesh layout stays.
- **Smoothness rules** (art bible Sections 1 and 6): rock, ground, wood, built pieces and grass are matte (A low); only ore materials (seams and ore display models) are smooth. A material review check (an editor validation, not a runtime test) flags any non-ore material whose mask A average exceeds a threshold; **the matte/gloss threshold is the art director's, set at the first grey-box**.
- **Shared sets** (art bible Section 8): one rock-and-stick set, one set per run-material tier with the trim painted in, one grass atlas. Shelves and stash display models reuse the ore cluster meshes and ore materials at a smaller scale.

### D8. Stash contents, the pack glow, and interior fill
- **Stash display models (TR-stash-006, TR-stash-007): no GameObjects.** `StashContentsView` keeps, per (mesh, material) display key, `NativeArray<Matrix4x4>` chunks of at most 1,023 instances, **grouped by stash** so each chunk's bounds cover a few nearby stashes and off-screen chunks are culled by `RenderParams.worldBounds`. Each frame it calls `Graphics.RenderMeshInstanced` once per non-empty chunk with `shadowCastingMode = Off`, `receiveShadows = true`, layer `ViewOnly` (R2). Every material drawn with `RenderMeshInstanced` (display models, grass) has **Enable GPU Instancing** on, so its instancing variants are not stripped from the player. **Matrices are rebuilt only when a container change list for that stash arrives** (a slot op, an unpack pop, a storm emptying it), in the same frame, so the display updates in the tick of the change (Stash R8, AC 41). Models per slot come from Stash F3 (`shown = max(1, ceil(display_models_max × count / cap))`), called as a pure read-only function on the mirror's container data (ADR-0004 D4 allow-list: the function is marked `[ReadOnlyQuery]` in `StarHaul.Simulation`); the slot place comes from the crate layout in Stash's display table (4 × 6 for 24 slots). Overflow slots have no place (Stash R8).
- **The unpack arc** (one ore at a time from the pack to its slot place, Stash Visual/Audio) is a transient pooled GameObject per ore in flight; it lands, then the chunk is rebuilt so the instance appears where it landed. Reduce motion: the ore fades into the slot place (Stash Visual/Audio).
- **Why not GameObjects for display models:** 4,800 GameObjects buy nothing (no collider, no behaviour, no per-object state) and would make every unpack pop a GameObject toggle; the cached-matrix path costs one call per chunk per frame and nothing between changes. If R2 fails (instancing unusable beside the GPU Resident Drawer), the fallback is pooled GameObjects drawn by the GPU Resident Drawer (D2's path).
- **The pack glow (TR-pack-008):** `PackGlowView` reads the published pack container, computes Pack F3 `glow = ore_slots / pack_slots` (a `[ReadOnlyQuery]` function) and Visual Feedback & Lighting F4's `intensity` (0 at no ore, `glow_min` + glow × (`glow_max` − `glow_min`) otherwise), and writes the emission intensity on **that pack's own material instance** (one per player: a material instance, not a `MaterialPropertyBlock`, so the renderer stays batchable) **only when the value changes**. Bloom (D1) makes it read. No rule reads it (Pack R7).
- **Interior fill (TR-building-015, Vertical Slice):** `InteriorFillView` calls Building's `CoveredCells(structureId)` (a `[ReadOnlyQuery]` pure function over the home model, run on the mirror's copy) after each home change list, groups covered cells into enclosed spaces, and places **one non-shadow-casting point light per enclosed space** (Forward+, D1), intensity and colour from Visual Feedback & Lighting R7, active only during the storm state. Fallback (its R7): one light per structure. Never per frame; never from physics. This ADR fixes the mechanism; the effect ships with Visual Feedback & Lighting (Vertical Slice).

### D9. Home frame allocations, measurement and fallback order
ADR-0007's whole-frame bars stay the acceptance bars. This ADR splits the home frame so each owner has a line to measure against (**proposed allocations, unmeasured**; R3 measures them before acceptance, and they are revised here, not silently, if R3 says otherwise):

| Line (reference machine, 1080p, High preset, `home_2000` + 4,800 display models) | Allocation | Marker / tool |
|---|---|---|
| Home views, main thread, steady frame (no change list): `HomeView`, `StashContentsView` draw calls, `GrassField` culling and draws, `WindState`, `ValleyLightState`, `CameraRig` | ≤ 1.0 ms p95 | `ProfilerMarker` per view (`Home.Views`, `Stash.Contents`, `Grass.Draw`) |
| A frame applying one change list (one placement, one unpack pop, one storm result), or a lighting-blend frame (an ambient trilight write during F1's `storm_blend_s` or F6's approach, D5) | ≤ 2.0 ms on that frame, ≤ 4.0 ms for a storm result | same markers |
| Full rebuild of 2,000 pieces and 4,800 models (load or full state) | ≤ 100 ms, behind the load screen or the full-state resync | `Home.Rebuild` |
| Render submission (main + render thread) | ≤ 4.0 ms p95 | `ProfilerRecorder` (render thread) |
| GPU, including the storm show at full rain | ≤ 12.0 ms p95 calm, 1% low ≤ 13.0 ms in the show | `FrameTimingManager` GPU time |
| Home UI | ≤ 0.5 ms (ADR-0007; ADR-0009's) | — |

The bars are ADR-0007's: frame p95 ≤ 16.6 ms, and the storm show's 1% low ≤ 16.6 ms (not 16.7) with and without reduced weather.

**R3 measured (2026-12-01, proxy scope, phase A: GPU Resident Drawer on, occlusion off):** `home_2000` proxy + 4,800 models: frame p95 **4.25 ms**, p99 8.35 ms, worst-1% mean **11.1 ms** vs the 16.6 ms bar (the frame interval is capped at the 240 Hz refresh in windowed mode, so frame time is present-bound; the work is CPU main p95 1.38, render thread 0.78, GPU 1.17 ms). Against the lines: `Stash.Contents` 0.048 ms (≤ 1.0), main + render thread ≈ 2.2 ms (≤ 4.0), GPU 1.17 ms (≤ 12.0), full rebuild ≈ 65 ms (≤ 100). The allocations stand. **Grass, rain and the storm show were not in the proxy** (nor real art, the mask texture, the hands mesh or UI); each is measured at its first story (grass at the first valley art story, rain and the show's 1% low at the first storm-show story, after R9), and the bars are not final until then.

**Fallback order** when a preset misses its bar (applied by the quality level, before any frame drops: Visual Feedback & Lighting R10; the same preset sets the run's starting `RunLookQuality` step, D1, so there is one quality authority): (1) rain spawn rate; (2) grass distance, then density; (3) shadow distance and cascades (4 → 2; additional-light shadows and the ≥ 4 spot-shadow slots stay in every preset, ADR-0012 D10); (4) GPU occlusion culling (starts off per R1; turned on only if a later measurement with real walls shows it helps); (5) interior fill per structure (VS); (6) LOD bias. Display models and piece silhouettes are never culled by distance below the 10 m Stash AC 43 view, and damage shapes are never dropped (they carry rules information).

### Choices taken on the designer's behalf (standing approval, 2026-12-01)
Sorted per the TD review (2026-12-01). **Technical (no designer call):** items 1–8 below.
1. **GPU Resident Drawer for pieces, SRP Batcher as the fallback** (over GameObjects with SRP Batcher only, Alternative 1, and a custom BatchRendererGroup, Alternative 2).
2. **`RenderMeshInstanced` from cached matrices for display models** (over 4,800 GameObjects, Alternative 3).
3. **Unity Terrain for the ground, mesh trees, own grass** (over authored meshes, Alternative 4, and terrain details for grass).
4. **Fully real-time valley lighting** (over baked lightmaps / APV lighting scenarios, Alternative 5).
5. **VFX Graph rain around the camera** (over the Particle System as first choice, Alternative 6).
6. **Render Objects feature for hands** (over camera stacking as first choice, Alternative 7).
7. **One packed mask R metallic / G AO / B height / A smoothness** for meshes and terrain layers.
8. **Quality levels Low / Medium / High, High default**, one quality authority shared with ADR-0012 (what each preset cuts is the designer's, below).

**Design choices (designer's; player-facing, not settled by any GDD):** (a) `hands_fov_vertical_deg` default 55° (D3) — *Confirmed by the designer 2026-12-01.* (b) what Low and Medium presets cut: D9's fallback order as listed (D1; within ADR-0012 D10's floor) — *Confirmed by the designer 2026-12-01.* (c) the anti-aliasing method: SMAA (D1) — *Confirmed by the designer 2026-12-01.* (d) grass hidden under every ground-touching piece, including stairs' first cell and under stairs (D6) — *Confirmed by the designer 2026-12-01.* (e) the menu view's `menu_view.fov_vertical_deg` layout field, value 60 (D3) — *Confirmed by the designer 2026-12-01.*

**Art director, at the first grey-box (still open; not part of the designer's 2026-12-01 confirmation):** (f) the flatter unbaked fill of the real-time valley (D5); (g) the matte/gloss mask threshold for the material review check (D7); (h) the one-step reflection cubemap swap inside the 4 s storm blend (D5; added 2026-12-03, at the storm-show story rather than the first grey-box).

### Architecture Diagram

```
host P6 Drain ─► P8 Publish ─► PublishedStateMirror (every peer; host's own included, ADR-0014)
                                     │ change lists (model revision) · continuous values · full state
     ┌───────────────┬───────────────┼────────────────┬──────────────────┬───────────────────┐
     ▼               ▼               ▼                ▼                  ▼                   ▼
  HomeView      StashContentsView  PackGlowView   ValleyLightState    HomeMask        InteriorFillView (VS)
  PieceView pool  NativeArray chunks  material       sun/ambient/fog/    3 m texels:     CoveredCells →
  colliders(Pieces) ≤1,023, per stash  emission      sky/Volumes, F6     R ground,       point lights
  LODGroup, mesh  RenderMeshInstanced  on change     cloud wall, rain    G cover height  (Forward+)
  swap, RubbleView  (no shadows)                     spawn, WindState        │
     │               │                                      │           ┌────┴────┐
     ▼               ▼                                      ▼           ▼         ▼
  GPU Resident Drawer (BRG)   Instanced draws         global shader props   GrassField   VFX Graph rain
  [fallback SRP Batcher]      [fallback GO + GRD]     (wind, mask)          (instanced)  [fallback PS]
                         └──────────── URP 17.3 Forward+ · SRP Batcher · SSAO · Volumes · Bloom ─────────┘
  CameraRig: player FOV 60–90° · offsets · AddShake (Reduce motion) · menu view 60° · Render Objects(Hands, own FOV)
  Terrain (Terrain Lit, World layer) · trees/boulders (LODGroup, GRD) — baked into layout.valley by ADR-0004 D6
```

### Key Interfaces
All in `StarHaul.Presentation` (namespace `StarHaul.Presentation.Rendering`), reading only `PublishedStateMirror` and the catalog's display and layout data (ADR-0004, ADR-0014).

```csharp
/// Applies home change lists to pooled piece views; the only owner of piece colliders.
public sealed class HomeView : MonoBehaviour {
    public void Rebuild(IPublishedHome home);            // load, scene load, full state
    public void Apply(HomeChangeList changes);           // same frame as P8; collider at final pose
}

/// Draws stash display models from cached matrices; rebuilds a stash's chunks on its change only.
public sealed class StashContentsView : MonoBehaviour {
    public void Rebuild(IPublishedContainers containers);
    public void Apply(ContainerChangeList changes);      // Stash R8: same tick as the change list
    // LateUpdate: one Graphics.RenderMeshInstanced per non-empty chunk; 0 B GC
}

/// One camera per local player: player FOV, offsets, shake gate, menu view.
public sealed class CameraRig : MonoBehaviour {
    public void SetFieldOfView(float verticalDeg);       // 60..90, from the setting, on change only
    public void AddShake(in ShakeRequest shake);         // no effect while Reduce motion is on
    public void EnterMenuView(in MenuViewPose pose);     // layout.valley.menu_view, 60° vertical
    public void ExitMenuView();
}

/// Single writer of sun, ambient, fog, sky, cloud wall, rain rate and Volume weights.
public sealed class ValleyLightState : MonoBehaviour { /* reads Storms' published state + countdown */ }

/// Global wind for grass and leaf graphs; reduced weather scales strength.
public sealed class WindState { public void Apply(in WindSample sample, bool reducedWeather); }

/// 3 m-per-texel mask: R ground-touching piece, G lowest cover height. Rebuilt on home change only.
public sealed class HomeMask { public void Rebuild(IPublishedHome home); public Texture2D Texture { get; } }
```

Global shader property names (one `ShaderIds` static class, `Shader.PropertyToID` once): `_SH_WindDir`, `_SH_WindStrength`, `_SH_WindGust`, `_SH_HomeMask`, `_SH_HomeMaskOrigin`, `_SH_HomeMaskCell` (grass only). Rain `VisualEffect` exposed properties (cached `Shader.PropertyToID`): `HomeMask` (`Texture2D`), `HomeMaskOrigin`, `HomeMaskCell`, `SpawnRate`. Layer added: `Hands` (render-only) in `PhysicsLayers`. Simulation functions Presentation calls, each marked `[ReadOnlyQuery]` and on ADR-0004's allow-list: Stash F3 `ShownModels(count, cap, displayModelsMax)`, Pack F3 `Glow(oreSlots, packSlots)`, Building `CoveredCells(structureId)`.

### Implementation Guidelines
- Every home view **must** read game state only from `PublishedStateMirror` (ADR-0014) and **must never** read the scene to decide what to draw; views are rebuilt from the mirror after every scene load and full state.
- A view **must** do work only when its change list arrives or its published input changes; per-frame work is limited to draw submission, culling and global properties. No view **may** allocate managed memory per frame (0 B GC, ADR-0007 style; checked with `ProfilerRecorder` "GC Allocated In Frame").
- `HomeView` **must** place a piece's colliders at the final pose in the frame the change list is applied; settle animations **must** move only the visual child.
- Rubble **must never** have a collider; a stair flight **must** have exactly one ramp collider and no step colliders.
- Stash display models **must** be drawn with `Graphics.RenderMeshInstanced` from cached `NativeArray<Matrix4x4>` chunks of at most 1,023 instances, with shadows off; matrices **must** be rebuilt only for a stash whose container changed. Every material drawn with `RenderMeshInstanced` **must** have GPU instancing enabled (else its instancing variants are stripped).
- `GraphicsSettings` BatchRendererGroup Variants **must** stay Keep All while the GPU Resident Drawer is on.
- Renderers drawn by the GPU Resident Drawer **must never** use a `MaterialPropertyBlock`; per-object variation **must** come from a shared material in the display table, or (for the pack glow) a per-player material instance.
- Every world material **must** be URP Lit, or a Shader Graph graph where a vertex function is needed; no per-asset custom HLSL. Textures **must** follow D7's packed mask; only ore materials **may** be smooth.
- Custom passes **must** use Render Graph (`RecordRenderGraph`); the deprecated APIs in `deprecated-apis.md` (Rendering) **must never** be used.
- Only `CameraRig` **may** move or re-aim the camera; every camera shake **must** go through `CameraRig.AddShake`.
- Only `ValleyLightState` **may** write the sun, ambient, fog, sky, cloud wall, rain rate or the valley's Volume weights; only `WindState` **may** write wind globals.
- Terrain trees and terrain details **must not** be used; grass **must** come from `GrassField`.
- Every view and draw path **must** carry a `ProfilerMarker` named in D9, and every budget **must** be measured per ADR-0007 (player build, reference machine, VSync off).
- No story **may** turn on a pipeline-asset setting not listed in D1 (screen-space reflections, TAA, deferred, additional renderer features) without amending this ADR; ADR-0012's `RunScreenFxFeature` is the one run-scene feature D1 lists on the shared `PC_Renderer`.

## Alternatives Considered

### Alternative 1: Pieces as GameObjects drawn by the SRP Batcher only
- **Description**: Leave the GPU Resident Drawer off; every piece renderer is a draw the SRP Batcher makes cheap.
- **Pros**: No HIGH-risk feature; the SRP Batcher is already on and documented in the reference.
- **Cons**: About 2,000 pieces × LOD × shadow cascades means thousands of draws per frame on the CPU; the art bible already notes a full home alone "would reach the 2,000 draw-call guess".
- **Rejection Reason**: Kept as the fallback (D2), not the plan: the GPU Resident Drawer is the engine's own answer to exactly this count and costs one setting to try (R1).

### Alternative 2: A custom `BatchRendererGroup` renderer for pieces
- **Description**: Own the piece draw with the BRG API directly, with no GameObjects for visuals.
- **Pros**: Full control of culling and instance data.
- **Cons**: A large custom renderer for a hobby team; colliders still need GameObjects; LOD, shadows and culling re-implemented; BRG is not in the engine reference.
- **Rejection Reason**: The GPU Resident Drawer is BRG behind ordinary renderers; this would rebuild it by hand.

### Alternative 3: Stash display models as pooled GameObjects
- **Description**: 4,800 pooled `MeshRenderer`s toggled per slot, drawn by the GPU Resident Drawer.
- **Pros**: One draw path for everything; per-instance GPU culling.
- **Cons**: 4,800 transforms and renderers that carry no behaviour; every unpack pop toggles GameObjects; more memory; ties the stash AC to R1's outcome.
- **Rejection Reason**: Cached matrices cost nothing between changes and keep Stash AC 50 independent of the GPU Resident Drawer. Kept as R2's fallback.

### Alternative 4: Authored meshes for the valley ground (Home Valley OQ 8)
- **Description**: The ground and slopes as modelled meshes with LODs.
- **Pros**: No terrain system risk; the same material path as everything else.
- **Cons**: Hand-sculpting and re-exporting a 260 × 220 m valley for every level-design change; LOD seams; splat-style layer blending must be hand-built.
- **Rejection Reason**: Terrain gives sculpting, layer painting and distance LOD for the ground the level designer iterates on most; the host never reads it (ADR-0004 bake), so the only risk is rendering cost and the mask layout (R6), both spiked before the first valley art story.

### Alternative 5: Baked lighting (lightmaps or Adaptive Probe Volumes with calm and storm scenarios)
- **Description**: Bake the valley's light for calm and storm and blend.
- **Pros**: Cheaper per frame; soft bounce light.
- **Cons**: The home is player-built and changes every placement, so baked light is wrong on it; scenario blending is not in the reference; bake time for every layout change.
- **Rejection Reason**: Visual Feedback & Lighting already chose per-structure volumes over baked probes "because the home changes"; a fully real-time valley is consistent and leaves no stale bake.

### Alternative 6: The built-in Particle System for rain
- **Description**: CPU-simulated particles around the camera.
- **Pros**: Already in the project; well known.
- **Cons**: Listed as deprecated in favour of VFX Graph (`breaking-changes.md`); heavy rain is CPU-bound.
- **Rejection Reason**: VFX Graph is the engine's direction and runs on the GPU; the Particle System stays the fallback (R9) with the same parameters.

### Alternative 7: Camera stacking for the hands
- **Description**: An overlay camera renders `Hands` with its own field of view.
- **Pros**: Simple to set up; well known.
- **Cons**: A second camera repeats culling and per-camera setup every frame.
- **Rejection Reason**: A Render Objects pass with a camera override does the same inside one camera; stacking is the fallback (R4).

## Consequences

### Positive
- Every home requirement has one owner and one draw path, each with a named fallback, and every risky engine feature has a spike gated before the story that depends on it.
- Views apply change lists once and do no per-frame state work, so the home's CPU cost scales with changes, not with piece count.
- Display models, wind, grass and rain are independent of the GPU Resident Drawer, so Stash AC 50 and Storms AC 24 do not fail with R1.
- One packed mask and URP Lit everywhere keep every material batchable and every artist export identical.
- The storm horizon and the menu view come from `layout.valley`, so the bake's framing checks and the rendered frame cannot disagree.

### Negative
- Three draw paths to maintain (GPU Resident Drawer pieces, instanced display models and grass, VFX).
- `GrassField`, `HomeMask` and the scatter tool are project code the engine would otherwise provide (terrain details).
- Real-time lighting gives no baked bounce light; the valley's look relies on ambient gradient and SSAO.
- A new package (`com.unity.visualeffectgraph`) and a new layer (`Hands`).
- The allocations in D9 are unmeasured until R3.

## Risks
- **The GPU Resident Drawer does not draw runtime-pooled pieces, or drops renderers on mesh swap or LOD.** Mitigation: R1 before acceptance; SRP Batcher fallback (D2); a test scene `home_2000` kept for regressions.
- **BRG variants stripped from the player** (`m_BrgStripping: 0`), so the GPU Resident Drawer works in the Editor and silently not in the build. Mitigation: Keep All required (D1); R1 judged in the IL2CPP player only.
- **No ambient or default reflection probe in a player with no baked lighting** (gloss reflects black), or **runtime trilight ambient changes do not apply** without a GI update. Mitigation: R10 and R1 before acceptance; "Generate Lighting" once per scene or a runtime reflection probe (D5). **2026-12-01: both passed for the home** (trilight applies the same frame with no GI call; probes present). A runtime reflection probe did not work in the spike; the working fallback is a per-rig custom reflection cubemap (ADR-0012 D2).
- **Instancing variants stripped** for `RenderMeshInstanced` materials. Mitigation: GPU instancing enabled on every such material (D8, Implementation Guidelines); R2 in the player.
- **`RenderMeshInstanced` beside the GPU Resident Drawer misbehaves, or splits poorly above 1,023.** Mitigation: chunks are already ≤ 1,023; R2; GameObject fallback.
- **Terrain Lit's mask map order differs from D7.** Mitigation: R6/R7; the terrain export preset differs, the mesh layout stays.
- **Forward+ point lights for interior fill leak onto outside wall faces.** Mitigation: light layers (already supported by the asset) restrict them to an interior rendering layer if the art lead sees leaks; per-structure fallback (Vertical Slice, spiked then).
- **Rain overdraw near the camera** in a 60 s show. Mitigation: camera-local box, spawn-rate property, reduced weather and the Low/Medium presets (D9 order 1).
- **The hands' Render Objects camera override behaves differently under Render Graph in 17.3.** Mitigation: R4 before acceptance; overlay camera fallback.
- **VFX Graph on URP 17.3 in IL2CPP** (rain here, run effects in ADR-0012). Mitigation: one joint spike (R9 = ADR-0012 R4); Particle System fallback.
- **Shadow cost of 2,000 pieces over 4 cascades** at 50 m. Mitigation: D9 order 3; the storm show has no sun shadows at all (D5).
- **ADR-0012 shares the pipeline asset.** Mitigation: this ADR takes only ADR-0007's 0.5 ms for the HUD and fixes the shared pipeline settings ADR-0012 must work within (D1); conflicts go to the technical director.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| home-valley.md | **TR-valley-011** — Live menu view camera at 60° FOV, framing at 16:9 and 4:3 (R9) | D3: the same camera at `layout.valley.menu_view`, 60° vertical (layout field proposed), live valley, vertical FOV axis keeps the baked framing at 4:3 (R5) |
| home-valley.md | **TR-valley-013** — No day/night; storm look on one horizon; terrain vs meshes open (R1, OQ8) | D4: Unity Terrain + mesh trees + own grass (OQ 8 answered, pending R6); D5: fixed real-time sun, no cycle; cloud wall at `storm_horizon.bearing_deg` only |
| player-controller.md | **TR-player-011** — First-person camera, FOV setting, separate hands layer, reduce motion (R11) | D3: `CameraRig` (60°–90° setting, offsets, `AddShake` gated by Reduce motion), `Hands` layer drawn by Render Objects with its own FOV |
| pack.md | **TR-pack-008** — Glow fraction, presentation only (F3) | D8: `PackGlowView` from F3 and VF&L F4 to a per-player material's emission, on change; bloom; no rule reads it |
| building.md | **TR-building-014** — Piece appears on accepting tick ≤34 ms; rubble no collider; one ramp collider per flight | D2: applied the same frame as P8 with the collider at final pose; `RubbleView` with no collider; one ramp `BoxCollider` per flight |
| building.md | **TR-building-015** — `CoveredCells` for interior light/sound volumes (VS tier) | D8: `InteriorFillView` calls `CoveredCells` on the mirror's model after each home change and places one point light per enclosed space (Forward+); sound volumes are Audio's (Vertical Slice) |
| stash.md | **TR-stash-006** — Contents shown in world on the change tick (R8, AC49) | D8: a stash's matrix chunks rebuilt in the frame its container change list arrives; F3 per slot; 4 × 6 places; overflow not shown. (The same-tick AC is Stash AC 41; AC 49 is the slot-count validation.) |
| stash.md | **TR-stash-007** (partial: ADR-0007 holds the machine and bar) — Up to 4,800 instanced models at p95 ≤16.6 ms, 1080p, min spec (F3, AC50) | D8: `RenderMeshInstanced` chunks, no shadows, rebuilt on change only; D9 split and R2/R3 measurement before acceptance |
| storms.md | **TR-storms-012** (partial: ADR-0007 holds the machine and bar) — 60 s storm show; 1% low ≤16.7 ms incl. reduced weather (R7, AC21, AC24) — registry text; the bar is ADR-0007's 16.6 ms | D5: `ValleyLightState` show over `storm_show_s`, VFX Graph camera-local rain, sun shadows off in the show, reduced weather lowers rain rate and sway (D4); D9 GPU line and fallback order; damage arrives as change lists (D2) |

All 9 TR ids assigned to ADR-0010 in `requirements-traceability.md` are covered; none is left out.

GDD sync: checked the 6 referenced GDDs (home-valley, player-controller, pack, building, stash, storms) and visual-feedback-and-lighting.md; no interface name is renamed. Two follow-ups for owners, not renames: (1) Home Valley's layout schema gains `menu_view.fov_vertical_deg` (value 60) (D3; confirmed by the designer and applied 2026-12-01); (2) Visual Feedback & Lighting R7 says "local light volume"; this ADR implements it as point lights in Forward+ (same effect, mechanism named). The TR registry text of TR-stash-006 cites AC 49; the matching AC is 41.

## Performance Implications
- **CPU**: Steady home frame ≤ 1.0 ms of view work plus ≤ 4.0 ms render submission (D9, proposed); change frames ≤ 2.0 ms (≤ 4.0 ms for a storm result); full rebuild ≤ 100 ms off the play path. No per-frame managed allocation.
- **GPU**: ≤ 12.0 ms p95 calm, 1% low ≤ 13.0 ms in the show at 1080p (D9, proposed); shadows off during the show.
- **Memory**: about 2,000 piece GameObjects with colliders (pooled), 4,800 × 64 B of matrices (≈ 300 KB), the grass chunk data, a ≈ 27 × 20 mask texture; texture memory is the art bible's measured 4K/2K decision, not set here.
- **Load Time**: pool pre-warm and full rebuild ≤ 100 ms inside the load (within Save & Load's `LoadAndWait` budget, ADR-0007).
- **Network**: none; views read the mirror ADR-0014 already feeds.

## Migration Plan
No game rendering code exists yet; the project has the URP template settings. At the first story under this ADR: switch `PC_RPAsset` to the GPU Resident Drawer setting R1 confirms and `GraphicsSettings` BatchRendererGroup Variants to Keep All (`m_BrgStripping: 2`, set in Project Settings > Graphics; R1); leave GPU occlusion culling off; put bloom (threshold > 1.0) and tonemapping in the URP default Volume profile; replace the `Mobile`/`PC` quality levels with Low/Medium/High; add the `Hands` layer and its `PhysicsLayers` constant; exclude `Hands` from `PC_Renderer`'s layer masks and add the Render Objects feature (after R4); add `com.unity.visualeffectgraph` 17.3.0 at the first storm-show story (after R9); add Shader Graph as an explicit manifest dependency at the first graph (it is already resolved at 17.3.0 through URP). Each settings change is a reviewed diff of the `.asset` files (the 2026-11-30 spike showed builds rewrite them; keep line endings).

## Validation Criteria
- R1–R4 and R10 pass on the reference machine (R1, R2, R10 in the IL2CPP player, not the Editor) before acceptance, with numbers recorded in a spike report beside `2026-11-30-engine-spikes.md`; D9's allocations confirmed or revised in this ADR. **Done 2026-12-01** (`spikes/2026-12-01-render-spikes.md`): R1, R2, R3 (proxy scope), R10 home PASS; R4 PARTIAL, its position offset and hand depth (back-face culling, depth-clear) carried to the first camera story; R3's grass, rain and storm-show lines carried to their first stories.
- Stash AC 41 (same-tick display), AC 43 (8 px per slot place at 10 m) and AC 50 (p95 ≤ 16.6 ms, `home_2000`) pass with real art.
- Storms AC 21 (screenshots at 0, 30, 60 s, art-director sign-off) and AC 24 (1% low ≤ 16.6 ms per ADR-0007, default preset and reduced weather) pass.
- Building AC 46 (damage by silhouette, no hue change) and a PlayMode test: a placement accepted in P6 has its `PieceView` enabled and its collider hit by a raycast after the next `SyncTransforms`, in the same frame's `Update`; rubble is hit by no raycast; a stair flight has one collider.
- Home Valley R9: a screenshot from the menu view at 16:9 and 4:3 shows the outline and storm horizon in frame; Player Controller: hands are unchanged across the 60°–90° setting; with Reduce motion on, `AddShake` leaves the camera still (EditMode test on `CameraRig`'s gate).
- 0 B GC per frame in the home with a panel closed, measured with `ProfilerRecorder`.

## Related
- ADR-0007 (Accepted) — machine and whole-frame bars this ADR splits (it named ADR-0010 to set the rest of the frame)
- ADR-0005 (Accepted) — frame pipeline; Presentation after P8
- ADR-0014 (Accepted) — `PublishedStateMirror`, change lists, full state
- ADR-0004 (Accepted) — assemblies, display data, `layout.valley`, bake, `[ReadOnlyQuery]` allow-list
- ADR-0008 (Accepted) — layers and `PhysicsLayers`; this ADR adds the render-only `Hands` layer
- ADR-0003 (Accepted) — home model, 2,000-piece target, views rebuilt from the model
- ADR-0006 (Accepted) — `InteractBlock` hits the piece and stash colliders placed here
- ADR-0009, ADR-0011, ADR-0012 — Accepted 2026-12-01; related, not dependencies (moved from Depends On 2026-12-03); ADR-0012 works within D1 (`RunScreenFxFeature` on the shared `PC_Renderer`, `RunLookQuality` starting step set by the preset, D10's shadow floor in every preset, joint VFX Graph spike R9 = its R4)
- `design/art/art-bible.md` Sections 2, 6, 8; `design/gdd/home-valley.md` R1, R9, R10, OQ 8; `player-controller.md` R11; `pack.md` R7, F3; `building.md` R2, States, Game Feel, AC 46/51; `stash.md` R8, F3, AC 41/43/50; `storms.md` R7, AC 21/24; `visual-feedback-and-lighting.md` R4, R6–R10, F4, F6; `accessibility-and-options.md` (reduced weather); `menus-and-settings.md` (quality preset, field of view)
- `docs/architecture/architecture.md` — Engine Knowledge Gap Summary (Rendering), Required ADRs row 10, QQ-11
