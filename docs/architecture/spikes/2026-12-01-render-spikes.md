# Engine spikes 2026-12-01: home and run rendering (ADR-0010 R1–R4, R10; ADR-0012 R1)

**Engine:** Unity 6000.3.29f1, URP 17.3.0, Forward+ (`PC_Renderer`), Render Graph (compatibility define off,
`RenderGraphSettings.enableRenderCompatibilityMode` = false in the player).
**Machine:** Intel i9-10850K, NVIDIA GeForce RTX 5060 Ti (driver 621.01). This is the reference machine.
**Graphics API:** Direct3D12 (the project's automatic Windows default).
**Players:** Windows x64 **IL2CPP development** player `render-il2cpp-dev`, used for every measurement. There is also a
**Mono** control player `render-mono-dev-brg0`, built the same way but with BatchRendererGroup Variants left at the
project's value. Both are in `StarHaul/Builds/Spikes/` (gitignored). Both ran windowed at **1920×1080**
(`-screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -popupwindow`; the player reported `1920x1080 Windowed`).
**Frame settings (ADR-0007):** `QualitySettings.vSyncCount = 0` and `Application.targetFrameRate = -1`, set in `Awake`
and read back by the player (`env.vSyncCount = 0`, `env.targetFrameRate = -1`). `PlayerSettings.enableFrameTimingStats`
was on for the build, and `FrameTimingManager` GPU time was readable.
**Temporary settings, restored afterwards.** The build turned on the GPU Resident Drawer (`m_GPUResidentDrawerMode: 1`)
and set `m_BrgStripping: 2` (Keep All). It added a `HandsRenderObjects` Render Objects feature and removed layer 30
from the opaque and transparent masks of `PC_Renderer`, enabled frame timing stats and switched to IL2CPP. All of these
were restored with `git restore` on `StarHaul/Assets/Settings/*` and `ProjectSettings/{GraphicsSettings,ProjectSettings}.asset`.
The scripting backend went back to `Mono2x` in a `finally`. The `ProjectSettings/SceneTemplateSettings.json` that scene
creation added was deleted. `ProjectSettings` and `Assets/Settings` were checked byte-for-byte against a backup taken
before the spike: they are identical. The two files that were already modified (`EditorBuildSettings`,
`ShaderGraphSettings`) were not touched. `EditorSettings` (domain reload off) was not touched.
**Code:** throwaway, `StarHaul/Assets/Spikes/Render/` (asmdefs `Spikes.Render.Runtime`, `Spikes.Render.Editor`).
The scenes are `RenderHome.unity` and `RenderRun.unity`. **"Generate Lighting" was never run.**
**Raw:** `2026-12-01-render-spikes-raw/`: editor and build logs, the build and setup JSON, and per-player `home.json` or
`run.json` with the player log and screenshots.

**How GPU Resident Drawer (GRD) use was measured.** Three independent sources:
1. GRD's own instance count, read by reflection in the IL2CPP player: `GPUResidentDrawer.s_Instance` →
   `m_BatchersContext.GetAliveInstancesOfType(MeshRenderer)` and `activeLodGroupCount`. A `link.xml` preserves the assembly.
2. The `Batches Count` and `Draw Calls Count` `ProfilerRecorder` counters, with GRD on versus off.
3. A control player with BatchRendererGroup variants stripped, where everything GRD draws disappears.

GRD's culler debug stats (`GetDebugStats().instanceCullerStats`) were empty (`views=0`) in the player, so they were not
used. The Frame Debugger and Rendering Debugger were not used because this was a headless run.

## Summary

| Item | Result | Key numbers | Meaning for the ADR |
|---|---|---|---|
| **ADR-0010 R1** GRD with runtime-pooled pieces, IL2CPP; trilight | **PASS** | **7,603** GRD instances (2,000 pieces × 3 LOD renderers + 400 trees × 4 + bay), 2,400 LOD groups. Batches p50 **235** with GRD on, **2,802** with it off. Keep All = **2**. With 0, the build has 0 `DOTS_INSTANCING_ON` variants and every GRD renderer is invisible. Trilight changes indirect light **in the same frame** without `DynamicGI` | D1 and D2 hold. Keep All (2) is mandatory. GPU occlusion culling gains nothing on this proxy (render thread +0.48 ms p95), so it starts off (D9 step 4) |
| **ADR-0010 R2** `RenderMeshInstanced` beside GRD | **PASS** | 4,800 models in 5 chunks of 960: **0.048 ms** p95 main thread for all calls. 0 B on steady frames. Lit by the main light and a Forward+ point light. One call of 2,000 instances drew all 2,000 with no error | D8 holds |
| **ADR-0010 R3** `home_2000` proxy plus 4,800 models | **PASS** (proxy scope) | Frame p95 **4.25 ms**, p99 8.35 ms, worst-1% mean 11.1 ms (bar 16.6). CPU main p95 **1.38**, render thread **0.78**, GPU **1.17** ms. Rebuild **65 ms** | Large headroom. No grass, rain or storm show, and no real art. The frame interval is capped at the 240 Hz refresh in windowed mode (see R3) |
| **ADR-0010 R4** Render Objects hands with its own FOV, Render Graph | **PARTIAL** | The hands box is the same 517×382 px at camera FOV 60/70/80/90 (override 55°). With the override off it shrinks from 466 to 270 px. It draws over a wall 0.3 m away | FOV override and Render Graph pass. Position offset was not exercised. Depth test `Always` shows the hand's own back faces |
| **ADR-0010 R10** probes present with no baked lighting (home) | **PASS** | The scene's lighting data is `unity_builtin_extra`. Ambient SH L0 = (0.180, 0.226, 0.307). Default reflection is `Default-Skybox-Cubemap` 128², 8 mips. Gloss with the sun off has luma 177, not black | D5 holds. No "Generate Lighting" is needed for the home |
| **ADR-0012 R1** runtime `ambientProbe` writes; SSAO toggle; SSAO intensity path | **PASS** | Dim → bright → blue changes the GRD and instanced surfaces **in the same frame**, identically. Write cost **0.00005 ms**. GC 0 B on 234 of 235 frames. SSAO `SetActive(false)` makes a crease 104.9 → 119.0, and it returns to 104.8 when turned back on. **No public or Volume path to SSAO intensity** | D2 holds as written. Note the GRD cost per changed frame, below |
| **ADR-0010 R10 in a run-like dark scene** | **PARTIAL** | Not black, but **wrong**. With `skybox = null` and Custom ambient, the default reflection is still the built-in **Default-Skybox cubemap**, so gloss reflects a daylight blue (148, 172, 195) in the dark. That does not change after `DynamicGI.UpdateEnvironment`. A runtime-rendered `ReflectionProbe` had no effect. A **runtime custom cubemap works** (gloss 167 grey) | The run scene needs an explicit reflection source. The fallback that works is `defaultReflectionMode = Custom` plus `customReflectionTexture` set by the director (see below) |

## Settings verified

- **BatchRendererGroup Variants** is `GraphicsSettings.m_BrgStripping`. Its enum is
  `UnityEditor.Rendering.BatchRendererGroupStrippingMode`: **KeepIfEntitiesGraphics = 0** (the project's value),
  StripAll = 1, **KeepAll = 2**.
- The public `EditorGraphicsSettings.batchRendererGroupShaderStrippingMode` is **read-only**. The spike set it through
  `SerializedObject` on `ProjectSettings/GraphicsSettings.asset` (property `m_BrgStripping`, displayed as "Brg Stripping").
  After saving, the file read `m_BrgStripping: 2`.
- **The variants survive Keep All.** Variant counts from an `IPreprocessShaders` callback ordered last:

  | Stripping mode | URP Lit (`DOTS_INSTANCING_ON`) | URP Unlit (`DOTS_INSTANCING_ON`) | All `DOTS_INSTANCING_ON` |
  |---|---|---|---|
  | Keep All (2) | 114 (38) | 32 (16) | 58 |
  | 0 | 76 (0) | 16 (0) | 0 |

- **Control player with 0:** GRD still starts (7,603 instances). Every GRD-drawn renderer is invisible: pieces, trees
  and test spheres read as sky. The log shows *"Trying to render a BatchRendererGroup (or Entities Graphics) batch with
  wrong cbuffer setup. Missing DOTS_INSTANCING_ON variant?"*. Only the `RenderMeshInstanced` ore and the terrain draw
  (`player-home-mono-brg0-control/r3-A_grdOn_occlOff.png`). The editor does not catch this: URP's validator check
  happens only `#if UNITY_EDITOR`, and the player does not repeat it.

## ADR-0010 R1 — GRD in the IL2CPP player (`player-home/home.json`)

- **Pieces.** A pool of 2,000 inactive `Piece` prefabs is instantiated in 47.6 ms. Applying them (set transform, scale,
  material on 3 LOD renderers, `SetActive(true)`) takes 17.0 ms. The layout is 40 rooms, each with 25 floor tiles,
  20 walls (8 of them window-height) and 5 pillars. Each piece has a root `BoxCollider` and a 3-level `LODGroup`
  (768/108/12 tris), URP Lit with 4 shared materials, and casts main-light shadows (2048, 4 cascades). There are also
  400 trees (2-level LOD), 40 point lights (Forward+) and a Terrain.
- **GRD took every renderer.** It held 7,603 instances and 2,400 LOD groups (2,000 + 400). The test bay accounts for
  3 more. GRD was running in the player (`grd.enabledAfterBuild = True`).
- **Mesh swap and toggle**, on groups of 100 GRD cubes and on a real piece's LOD0:

  | Change | Change in GRD instances | Pixel |
  |---|---|---|
  | `MeshFilter.sharedMesh` swap | 0 | Still drawn |
  | Swap on a real piece's LOD0 | 0 | — |
  | `renderer.enabled = false` | −100 | Background |
  | Renderer re-enabled | +100 | Drawn again |
  | `SetActive(false)` / `SetActive(true)` | −100 / +100 | — |

- **What makes a renderer fall out** (100 cubes each, GRD instance change after 4 frames):

  | Case | Instances added to GRD |
  |---|---|
  | Plain | +100 |
  | **`MaterialPropertyBlock` set** | **+0** (not taken) |
  | **Not-SRP-Batcher-compatible shader** (`_Color` outside `UnityPerMaterial`) | **+0** (not taken) |
  | Runtime `StaticBatchingUtility.Combine` | No change; they stay counted after `isPartOfStaticBatch = True` |

  Build-time static batching of scene objects was not tested. D1's "static batching off" stays as a precaution.
- **Timing** (home view, 15 s of a 360° yaw sweep at 1.7 m between rooms, FOV 70; p50 / p95, ms):

  | Phase | CPU main | Render thread | GPU | Batches p50 | Triangles p50 |
  |---|---|---|---|---|---|
  | A GRD on, occlusion off | 1.08 / 1.38 | 0.58 / 0.78 | 1.06 / 1.17 | 235 | 850 k |
  | B GRD on, **GPU occlusion on** | 1.17 / 1.48 | 1.02 / 1.26 | 1.08 / 1.20 | 255 | 710 k |
  | C GRD off (SRP Batcher only) | 1.19 / 1.47 | 0.69 / 0.88 | 1.09 / 1.29 | 2,802 (max 6,297) | 788 k |
  | E GRD on again | 1.08 / 1.36 | 0.59 / 0.78 | 1.03 / 1.14 | 235 | 850 k |

  Toggling `gpuResidentDrawerMode` and the occlusion flag on the URP asset at runtime recreates the drawer in the player.
  `IsInstanceOcclusionCullingEnabled()` followed the flag.
- **Trilight** (bay, sun disabled). Setting `ambientMode = Trilight` and three colours updates
  `RenderSettings.ambientProbe` **synchronously** on assignment: red gives L0 (0.787, 0.020, 0.020). The URP Lit matte
  sphere drawn by GRD is (134, 27, 30) at the **end of the same frame**, where it was (76, 87, 100) before. The instanced
  sphere matches it: (134, 27, 29). Three distinct colours give top (23, 107, 96) and bottom (94, 134, 23).
  `DynamicGI.UpdateEnvironment()` changed nothing, so **no call is needed**. The gloss sphere does not change, because
  reflections do not follow ambient changes.

## ADR-0010 R2 — `Graphics.RenderMeshInstanced` beside GRD

- **Setup.** 40 stashes × 24 slots × 5 models = **4,800**, 80-tri ore, URP Lit with **Enable GPU Instancing**. They are
  in **5 chunks of 960**, grouped 8 stashes per chunk, with per-chunk `worldBounds`. `shadowCastingMode = Off`,
  `receiveShadows = true`. The matrices were built once (0.31 ms) and the calls run every `Update`.
- **Main-thread cost of all 5 calls** (Stopwatch around the loop): p50 0.035, **p95 0.048**, p99 0.072 ms. The bar is ≤ 0.2.
- **Allocation.** `GC Allocated In Frame` was 0 on every measured frame except one per phase. That frame carries
  1.31 MB from the spike's own `ScreenCapture`/PNG capture. Phase A, which ran straight after the fall-out test
  destroyed its objects, had 22 more non-zero frames; they were not attributed further. Phases B–E had none.
- **Lighting.** It is drawn in the GRD frame. The instanced sphere is lit by the main light (sun on 152, 155, 159; off
  74, 84, 97) and by a Forward+ point light (sun off, point on: 254, 220, 131).
- **One call above 1,023.** One `RenderMeshInstanced` with **2,000** instances threw no error. Instances #0, #1022,
  #1023 and #1999 are all drawn: orange pixels, against a sky of (108, 131, 160) above the grid. Draw calls rose by 9
  across the passes. Whether the engine split the call internally is **not identified**, only that it accepted and drew
  all 2,000. D8's ≤ 1,023 chunks remain fine.

## ADR-0010 R3 — `home_2000` proxy frame (phase A, GRD on, occlusion off)

- **Frame time** (`Time.unscaledDeltaTime`): p50 4.16, **p95 4.25**, **p99 8.35**, worst-1% mean **11.1 ms**.
  The 1% figure includes the screenshot frame, 104 ms max. The bar is 16.6 ms.
- **The frame interval is present-bound, not work-bound.** It sits exactly on 4.16 ms, the 240 Hz refresh, despite
  vSync 0 and target −1, because DX12 windowed presentation through the compositor still paces it. The work is far
  smaller: **CPU main p95 1.38, render thread 0.78, GPU 1.17 ms**. `FrameTimingManager` GPU time is readable
  (ADR-0007 Verification 1). Exclusive fullscreen was not tried.
- **D9 lines:**

  | Line | Measured | Allocation |
  |---|---|---|
  | `Stash.Contents` | 0.048 ms p95 | ≤ 1.0 |
  | Main + render thread (whole threads, not just submission) | ≈ 2.2 ms p95 | ≤ 4.0 |
  | GPU | 1.17 ms p95 | ≤ 12.0 |
  | Full rebuild (pool prewarm 47.6 + apply 17.0 + matrices 0.3) | ≈ 65 ms | ≤ 100 |

- **Not in the proxy:** grass, VFX rain or storm show, real art and textures, the mask texture, the hands mesh, and UI.
  The 400 trees are proxies. R3 has to be re-captured with those (D9's "storm show 1% low") before its bars are treated
  as final.

## ADR-0010 R4 — Render Objects hands under Render Graph

- **Feature.** `HandsRenderObjects`: event `AfterRenderingOpaques`, queue Opaque, layer mask `1 << 30` (an unnamed
  layer stands in for `Hands`). `PC_Renderer`'s opaque and transparent masks exclude layer 30. Depth override:
  test `Always`, write on. Camera override: FOV **55**, offset 0, restore on.
- **Result with the override on.** The green hands box (unlit) covers the identical box (517×382 px, centroid
  1456.5, 180.7) at camera FOV **60, 70, 80 and 90**.
- **Control with the override off.** The box shrinks with FOV: 466×397 → 385×331 → 321×276 → 270×232.
- **Walls.** With a wall 0.3 m in front of the camera (nearer than the hands) the hands are unchanged on top of it
  (`r4-hands-near-wall.png`).
- **Render Graph** was active: compatibility define off and the setting false.
- **Caveats (why PARTIAL):**
  1. The position `offset` was not exercised.
  2. Depth test `Always` draws the hand's own hidden faces over its front faces. This is visible in
     `r4-hands-near-wall.png`. A real hand mesh needs its own depth: for example, a first pass that clears or
     overwrites depth for the hand's screen area, or depth test `LessEqual` after a depth-only pass. **This was not tested.**

  If neither is acceptable, the ADR's fallback is an overlay camera.

## ADR-0010 R10 — environment probes without baked lighting

- **Home scene** (procedural default skybox, ambient Skybox, never baked). `Lightmapping.lightingDataAsset` is the
  built-in `unity_builtin_extra`, so Unity supplies default lighting data.
  - In the player: lightmaps 0, ambient SH L0 (0.180, 0.226, 0.307), default reflection `Default-Skybox-Cubemap`
    Cubemap 128×128, 8 mips (HDR decode 34.5, 2.2).
  - With the sun off, the matte GRD sphere is (76, 87, 100) from ambient. The **metallic 0.95-smoothness sphere is
    (167, 179, 183), luma 177**, so the reflection comes from the sky and is not black. **PASS.** No fallback is needed.
- **Run-like scene:** see the next section.

## ADR-0012 R1 — runtime ambient probe, SSAO (`player-run/run.json`)

- **Scene.** Dark: `skybox = null`, `ambientMode = Custom`, the directional light disabled ("deep"), camera solid black.
  It has rock boxes (floor, wall, block), a GRD matte sphere, a GRD gloss sphere and an instanced matte sphere.
  GRD held 5 instances.
- **Writes take effect in the same frame**, with no `DynamicGI` call. Each write builds a `SphericalHarmonicsL2` with
  `AddAmbientLight` and assigns it to `RenderSettings.ambientProbe`. The capture is at the end of the frame of the write:

  | Probe written | GRD matte | Instanced matte |
  |---|---|---|
  | Dim (0.03) | (30, 32, 36) | (30, 31, 36) |
  | Bright warm | (140, 127, 111) | (140, 127, 111) |
  | Blue | (73, 96, 141) | (73, 96, 141) |

  The next frame is identical.
- **Cost.** Build + `AddAmbientLight` + `AddDirectionalLight` + assign: **0.00005 ms** per write (mean of 10,000).
  The bar is < 0.02.
- **GC.** `GC Allocated In Frame` was 0 B on 234 of 235 frames with one write each. One frame read 376 B; it was not
  attributable to the write, and the write itself is a struct assignment.
- **GRD cost of a changed probe (new finding).** GRD re-uploads every instance's probe in `PostLateUpdate` when
  `RenderSettings.ambientProbe` differs from its cache (`RenderersBatchersContext.UpdateAmbientProbeAndGpuBuffer` →
  `UpdateAllInstanceProbes`). In the home with **7,604 GRD instances**, writing the probe every frame raised CPU main
  **p50 from 1.08 to 1.29 ms (+0.21 ms)** and p95 from 1.38 to 1.59 ms (phase D). D2's "write only when the blended
  value changes" therefore matters. During an F1 blend, budget about 0.2 ms per frame per ~7.6 k GRD instances, which
  scales with the asteroid's renderer count.
- **SSAO** (the existing feature on `PC_Renderer`, intensity 0.4, ambient probe bright). Measured at the block/floor crease:

  | State | Crease pixel |
  |---|---|
  | On | (104.9, 105.1, 105.4) |
  | `ScriptableRendererFeature.SetActive(false)`, next frame | (119.0, 119.4, 120.0) |
  | `SetActive(true)` | (104.8, 105.0, 105.0) |

  So the toggle works at runtime in the player, and SSAO works with the custom ambient. Whole-image mean difference
  on versus off is 0.22 per channel: SSAO is subtle at 0.4.
- **SSAO intensity: no public path in URP 17.3.**
  - `ScreenSpaceAmbientOcclusion` declares only `Create`, `AddRenderPasses` and its constructor as public.
    Its settings class and `Intensity` are `internal`.
  - The URP `VolumeComponent`s are Bloom, ChannelMixer, ChromaticAberration, ColorAdjustments, ColorCurves,
    ColorLookup, DepthOfField, FilmGrain, LensDistortion, LiftGammaGain, MotionBlur, PaniniProjection,
    ScreenSpaceLensFlare, ShadowsMidtonesHighlights, SplitToning, Tonemapping, Vignette and WhiteBalance. None is AO.
  - Writing the private `m_Settings.Intensity` by reflection does take effect (crease 104.9 → 55.2 at 4.0), but it is
    not a public API. D2's "toggle only" stands, and no amendment is warranted.
- **ADR-0010 R10 in the run scene: PARTIAL.** Probes are present, but they show the wrong sky.
  - At load, with no skybox and Custom ambient, the ambient probe is the built-in default **sky** SH (0.180, 0.226,
    0.307). That is harmless, because the director overwrites it.
  - The **default reflection is still `Default-Skybox-Cubemap`** (128², a blue daylight sky), so the gloss sphere reads
    **(148, 172, 195)** through every ambient write, dim included. The run's dark asteroid would show daylight glints on ore.
  - `DynamicGI.UpdateEnvironment()` did not change it.
  - **Fallback A**, a runtime `ReflectionProbe` (Realtime, `ViaScripting`, no time slicing, 30×20×30 box, `RenderProbe()`):
    **no effect** within 6 frames, and `IsFinishedRendering` was false. Not usable as tested.
  - **Fallback B**, `RenderSettings.defaultReflectionMode = Custom` plus `customReflectionTexture` set to a runtime
    16×16 cubemap: **takes effect within 3 frames**. The gloss sphere became (167, 167, 167) from a 0.5-grey cubemap.
  - "Generate Lighting" per scene was not tried, per the spike's no-bake brief.
  - **For ADR-0012:** each run light rig needs a reflection source, for example a small authored or generated cubemap
    per state assigned as `customReflectionTexture` when the state changes. Otherwise ore reflects the default daylight
    sky in the Deep.

## Not covered

- Grass, VFX rain or storm show (R9), and Terrain Lit mask maps (R6) were out of scope.
- Exclusive fullscreen was not tried.
- Frame Debugger and Rendering Debugger captures were not taken.
- The R4 position offset and hand self-occlusion were not tested.
- A runtime reflection probe was tested only in its simplest form.
