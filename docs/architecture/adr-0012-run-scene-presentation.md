# ADR-0012: Run Scene Presentation — Lighting Zones, Hunter Light Dim, Low-Health Post Weight

## Status
Accepted

> **Accepted 2026-12-01 by the designer** (`/architecture-decision accept ADR-0012`), after the technical director's review (2026-12-01; changes applied) and its before-acceptance engine spikes (results in its Status notes below). Designer choices confirmed 2026-12-01.

> Written 2026-12-01 under the designer's standing approval: at each design choice the recommended option was taken and is recorded under "Choices taken on the designer's behalf". Three player-facing choices no GDD settles are marked **a design choice awaiting the designer**, and one look is the art director's to confirm at the first grey-box (both listed in that section; the rest are technical). **Acceptance is the designer's** (`/architecture-decision accept ADR-0012`); nothing here is accepted automatically. The before-acceptance spike has run (note below); **acceptance now waits only on the designer**.

> **Designer 2026-12-01:** design choices 1–3 confirmed as recommended (the helmet lamp casts shadows; no distance fog on the asteroid; the hit chevron follows the current view yaw); the Visual Feedback & Lighting and Run HUD wording for them applied 2026-12-01. Item 4 (the flatter unbaked fill) and ADR-0010's matte/gloss mask threshold stay open for the art director at the first grey-box. Status stays Proposed.

> **Spike 2026-12-01** (`spikes/2026-12-01-render-spikes.md`; Unity 6000.3.29f1, URP 17.3.0, Forward+, Render Graph, D3D12, IL2CPP development player, reference machine): **R1 PASS** — with `AmbientMode.Custom`, runtime `RenderSettings.ambientProbe` writes change the indirect light of GPU-Resident-Drawer and instanced URP Lit surfaces **in the same frame**, identically, with no `DynamicGI` call; **0.00005 ms per write**, 0 B GC; but the GPU Resident Drawer re-uploads every instance's probe on a frame where the probe changed, **about +0.2 ms main thread per changed frame at 7.6 k resident instances** (D2, D8). SSAO `SetActive(false/true)` works at runtime in the player; **no public or Volume path to SSAO intensity** exists in URP 17.3 (only private reflection), consistent with D2's toggle-only. **ADR-0010 R10 in a dark run-like scene: PARTIAL** — probes are present, but with no skybox the default reflection is still Unity's daylight-blue sky cubemap, so ore gloss reflected blue in the dark; a runtime reflection probe had no effect, and a **runtime custom reflection cubemap** fixed it. D2 now makes a reflection cubemap part of every light rig.

## Date
2026-12-01

## Last Verified
2026-12-01

## Decision Makers
Designer (project owner), through the standing approval (recommended option taken at every choice); drafted with Claude (`/architecture-decision`, normal authoring). Engine-specialist validation (step 5.5) and the technical-director gate TD-ADR (step 5.6): **NOT ASSESSED** — skipped for this draft at the caller's direction (a TD/specialist review runs next); both should run before acceptance. **TD review 2026-12-01: CONCERNS; changes applied; engine spikes still required before acceptance** (one shared `PC_Renderer`, no run renderer; SSAO only toggled with `SetActive`, no per-rig intensity blend unless R1 proves a public path; `RunScreenFxPass` sets `requiresIntermediateTexture = true` and asserts `!isActiveTargetBackBuffer`, added to R2; `auto` fallback on GPU time; the 4 ms reading flagged; D10's ≥ 4 spot-shadow slots in every preset; R4 merged with ADR-0010 R9).

## Summary
The asteroid has to carry depth, hunter escalation and death in light (Visual Feedback & Lighting R1–R5, R8–R10), hold 60 fps in the Deep with rendering at most 4 ms (TR-asteroid-008), dim its fill one step per hunter rise (TR-hunter-007), and drive the low-health edge weight and death drain in step with the Run HUD (TR-runhud-005), but no decision says how in URP 17.3. This ADR decides: the asteroid is lit by **one real-time sun, a runtime ambient fill written as a spherical-harmonics probe (no lightmaps), one helmet spot lamp and emissive-only accents** (beacon, eye-points, ore, pack), all driven by one Presentation `RunLookDirector` from the published state; screen effects use **one runtime Volume profile plus one Render Graph renderer feature** (`RunScreenFxFeature`: low-health edge desaturation/blur and the stencil-free, mask-based death drain that keeps the pack coloured last); run particle effects use **VFX Graph** (package to add); and it splits the Deep's GPU budget into ≤ 4.0 ms world lighting and ≤ 3.0 ms run effects, with an ordered quality fallback.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0 (`com.unity.render-pipelines.universal`), C#; target player Windows x64 IL2CPP |
| **Domain** | Rendering (lighting, post-processing, custom render passes, VFX) |
| **Layer** | Presentation (architecture.md layer map: Visual Feedback & Lighting and Run HUD are Presentation; the Asteroid World budget half of TR-asteroid-008 is measured, not owned, here) |
| **Knowledge Risk** | HIGH — Unity 6.3 LTS is after the LLM knowledge cutoff (VERSION.md); architecture.md's Engine Knowledge Gap Summary lists Rendering (URP) as HIGH and names "Asteroid lighting, Hunter light dim, Run HUD low-health post weight" among its systems; the 2026-11-30 engine spikes ran **no rendering item** |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md` (6.3 LTS pin; URP Compatibility Mode removed in 6.4 in favour of Render Graph); `docs/engine-reference/unity/modules/rendering.md` (RenderGraph `RecordRenderGraph`/`AddRasterRenderPass` sample, Volume `TryGet`, real-time additional lights, SRP Batcher, GPU Resident Drawer, Frame Debugger, Rendering Debugger); `docs/engine-reference/unity/breaking-changes.md` (Renderer Feature API: `Execute` → `RecordRenderGraph`; legacy Particle System → VFX Graph); `docs/engine-reference/unity/deprecated-apis.md` (Rendering: `CommandBuffer.DrawMesh`, `OnPreRender`/`OnPostRender`; Particles: legacy Particle System); `docs/engine-reference/unity/current-best-practices.md` (Rendering: Render Graph for custom passes); `docs/architecture/spikes/2026-11-30-engine-spikes.md` (no rendering coverage; S1-bis frame order); `StarHaul/Packages/manifest.json` (URP 17.3.0; **no** `com.unity.visualeffectgraph`); ADR-0004, ADR-0005, ADR-0007, ADR-0008, ADR-0014; `design/art/art-bible.md` Sections 2, 4 (Temperature by area), 5 (Reading against the rock, Detail at distance), 6 (Texture philosophy), 8 (Technical view) |
| **Post-Cutoff APIs Used** | URP 17 Render Graph: `ScriptableRendererFeature`, `ScriptableRenderPass.RecordRenderGraph(RenderGraph, ContextContainer)`, `RenderGraph.AddRasterRenderPass<T>`, `IRasterRenderGraphBuilder.UseTexture/SetRenderAttachment/SetRenderAttachmentDepth/UseRendererList`, `UniversalResourceData`, `UniversalCameraData`, `RenderGraph.CreateRendererList`, `Blitter.BlitTexture` (only `RecordRenderGraph` and `AddRasterRenderPass` appear in the reference, by sample). Volume framework with a project-defined `VolumeComponent` (`VolumeComponentMenu`, `ClampedFloatParameter`). VFX Graph 17.x on URP (`VisualEffect.SendEvent`, `VFXEventAttribute`) — not in the reference beyond "replaces the legacy Particle System". `RenderSettings.ambientMode = AmbientMode.Custom` with `RenderSettings.ambientProbe` (`SphericalHarmonicsL2`) written at runtime (pre-6 API; its behaviour under URP 17.3 is unverified). `FrameTimingManager` GPU time (ADR-0007 Verification 1). |
| **Verification Required** | Spike **R1–R7** below (Verification Required detail, under Validation Criteria). **Before acceptance:** R1 (runtime ambient probe lights URP Lit surfaces, the whole fill/dim design rests on it; SSAO toggles with `SetActive`), with ADR-0010 R10 (ambient and default reflection probe present in a player with no baked lighting) passing for the run scene too. **Before the first asteroid lighting or art story:** R2 (Render Graph renderer feature after post-processing, renderer-list mask, Compatibility Mode off), R3 (Volume parameter writes are allocation-free), R5 (Deep grey-box budget capture). **Before the first VFX story or ADR-0010's first storm-show story, whichever comes first:** R4 (the joint VFX Graph spike with ADR-0010 R9: package at the URP-matching version in an IL2CPP player). **Before the first art story:** R6 (bloom threshold isolates HDR emissives from matte rock), R7 (spot-lamp shadow cost). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (Accepted) — Presentation never writes state; ADR-0004 (Accepted) — display data as ScriptableObjects, rules tuning (`tuning.visual_feedback`, `tuning.run_hud`) from the catalog, `StarHaul.Presentation` read-only use of Simulation via the `[ReadOnlyQuery]` allow-list (zone lookup); ADR-0005 (Accepted) — Presentation runs in `Update`/`LateUpdate` after `FramePipeline` publishes (P8); ADR-0007 (Accepted) — reference machine, measurement rules, and the Deep budget row this ADR splits; ADR-0008 (Accepted) — layer/mask table (the lamp's sun-visibility ray uses its static-rock mask); ADR-0014 (Accepted) — every view reads `PublishedStateMirror` only (D4: change-list run events `Damaged`, `Died`; continuous hp, oxygen, creature state). **Proposed (being drafted):** ADR-0009 (UI Toolkit HUD framework) — the HUD clock this ADR's blends run on, the chevron element and the HUD's own drain; ADR-0010 (Home rendering, URP feature set) — the project URP asset, Universal Renderer, global post profile (tonemapping, bloom) and first-person camera rig this ADR's run layer sits on. |
| **Enables** | The first asteroid art / lighting story; the hunter-rise light step story (TR-hunter-007); the Run HUD low-health and death-drain stories (TR-runhud-005, with ADR-0009); the Deep performance AC (Asteroid World AC 17, TR-asteroid-008); VFX stories for creature stir, hunter rise and drilling |
| **Blocks** | Asteroid World AC 17/18 evidence; Visual Feedback & Lighting AC 1–6, 10–12 (run side); Hunter Escalation AC 12; Run HUD AC 5, 6, 11 (post side) |
| **Ordering Note** | Must be Accepted, and spike R1 passed, before the first asteroid lighting story; R2–R7 before the stories named above. If ADR-0010 lands a different renderer configuration (rendering path, HDR off, additional-light limits below D7's requirements), this ADR is amended, not ADR-0010. If ADR-0009 lands a different HUD clock, D2's clock follows it. ADR-0014 D4's run-event list names no hunter-rise event; this ADR consumes one (D4) and records it as a follow-up for ADR-0014's next amendment, not an edit to ADR-0014. |

## Context

### Problem Statement
Required ADRs row 12 in `architecture.md` assigns three requirements to this ADR: TR-asteroid-008 (the Deep at 60 fps with every creature awake, terrain, rock and lighting rendering ≤ 4 ms; ADR-0007 holds the budget row but left "gameplay views, VFX" unallocated "to ADR-0010/0012"), TR-hunter-007 (each rise dims the fill light one step, with the notice), and TR-runhud-005 (hit chevron from the Damaged direction, the low-health post weight, the death drain in sync with the world). Behind them sits the whole run side of Visual Feedback & Lighting (VFL), a Vertical Slice GDD with no registered TRs: three light states blended by zone, a helmet lamp with hysteresis, the pack glow, the death drain with the pack last, screen-edge effects, "never hue for mood", and a 60 fps budget with fallbacks. The art bible's technical view (Section 8) says the lamp's shadow cost and the runtime dim are unmeasured, and that VFX Graph on URP is unverified. The first asteroid art story cannot start without knowing what the "fill" is in URP terms, how a per-level change reaches it, where the screen effects are drawn, and how the 4 ms is measured.

### Constraints
- **Presentation only.** No rule reads what this draws (VFL Overview; registry `presentation_writes_game_state`). Every input comes from `PublishedStateMirror` (ADR-0014 D4), the catalog, or the local Player Controller's view.
- **Art bible.** Light and value, never hue; rock ≤ 20% saturation in every state; magenta only on living threats and warnings and **never a light colour** (VFL R9); ore glints and never lights the rock; gloss belongs to ore; temperatures per Section 2's table (landing sun ~5,500 K, lamp ~4,000 K, Deep cold fill); creatures findable in 2 s from 15 m at the level-3 dim (Section 5).
- **Engine.** URP 17.3 on 6.3: custom passes must use Render Graph (`RecordRenderGraph`); Compatibility Mode is removed in 6.4 (VERSION.md), so nothing may depend on it. VFX Graph is not in the manifest. No rendering spike has been run.
- **Budget.** ADR-0007: 60 fps (16.6 ms) on the reference machine (i9-10850K, RTX 5060 Ti), 1080p, VSync off, uncapped, measured in a development player, never in the Editor. Run UI ≤ 0.5 ms (TR-runhud-007) is separate and ADR-0009's.
- **Scope split with ADR-0010** (drafted in parallel): the project URP asset, renderer, rendering path, global post (tonemapping, bloom), camera rig and the valley/storm/interior-fill looks (VFL R6, R7; TR-storms-012, TR-building-015) are ADR-0010's. This ADR owns only what the run scene adds.
- One hobby developer; standard URP Lit materials (art bible Section 8: SRP Batcher and GPU Resident Drawer only help standard materials).

### Requirements
- R-a. Three asteroid light states (`landing`, `mid`, `deep`) selected by the local player's zone and blended over `light_blend_s` (VFL R1, F1).
- R-b. The fill dims and cools by F2 per threat level up to `dim_cap_level`, in the frame the rise is published, alongside the rise notice (TR-hunter-007; VFL R2; Hunter Escalation R5, AC 12).
- R-c. One warm helmet spot lamp following the view, switched by F3 with hysteresis (VFL R3).
- R-d. Emissive-only accents: pack glow F4, creature eye-points, ore glints, the cream ship beacon — none a light source.
- R-e. Low-health edge desaturation and blur by Run HUD F3's weight; low-oxygen edge darkening at Empty (VFL R8; Run HUD R6).
- R-f. Death drain: world saturation by F5 from the frame Died arrives, the dropped pack last, the HUD on the same curve and start (VFL R5; Run HUD R8, AC 11).
- R-g. Hit chevron direction by Run HUD F2 from the Damaged event's source (Run HUD R6, AC 5).
- R-h. The Deep holds 60 fps with every creature awake and the lamp on; world rendering ≤ 4 ms (TR-asteroid-008); this system's effects ≤ 3 ms GPU (VFL Game Feel, AC 11); a fallback per costly effect, applied by a quality setting (VFL R10).
- R-i. Every effect is a function of a published state and a blend time, testable with a fake state (VFL Core Rules, systems-designer lens).

## Decision

### D1. One director, one clock, pure look functions

A single `RunLookDirector` (`StarHaul.Presentation`, MonoBehaviour in the run scene) owns every run-look output: the sun light, the ambient probe, the reflection cubemap (D2), the helmet lamp, the run Volume profile's parameters, the `RunScreenFxFeature` settings and the pack/eye-point emissive drivers. It runs in `LateUpdate` (after ADR-0005's P8 publish and after the camera moved in P4), reads only `PublishedStateMirror`, the catalog's `tuning.visual_feedback` and `tuning.run_hud`, the display data `RunLightRig` assets (D2) and the local player's position and view ray. No other component writes those outputs.

All arithmetic lives in two **pure static classes** with no `UnityEngine` type in their signatures (floats/doubles and plain structs), so EditMode tests drive them with fake state (R-i):
- `RunLookMath` — VFL F1 (blend weight, restart-from-current), F2 (dim factor and temperature shift), F3 (lamp hysteresis), F4 (pack glow intensity), F5 (world and pack saturation).
- `RunHudMath` — Run HUD F2 (chevron angle and screen position) and F3 (low-health edge weight).

Run HUD (ADR-0009) and `RunLookDirector` call the **same** functions; neither recomputes a formula of its own. Formulas that VFL calls "light states" are display data (D2); formulas' knobs come from the catalog.

**One clock.** Every blend, the lamp fade and the death drain advance on the **HUD clock** (Home HUD & Panels R15: unscaled real time, suspended in Menu and Paused; implemented by ADR-0009). This satisfies VFL's "real time; unpaused" (F1, Edge Cases: "blends pause") and makes the HUD's drain and the world's drain read one time base (R-f).

### D2. The asteroid lighting model (TR-asteroid-008, VFL R1)

| Element | URP form | Driven by |
|---|---|---|
| **Sun (key)** | The scene's one Directional light (URP main light), real-time, soft shadows (distance per ADR-0010's URP asset; art bible: 50 m), Mode **Realtime** | State's sun colour (Kelvin via `Light.useColorTemperature`) and intensity, blended by F1. Intensity 0 in `deep` → the light component is **disabled**, so the Deep pays no main-light shadow pass |
| **Fill (ambient)** | `RenderSettings.ambientMode = Custom`; the director builds a `SphericalHarmonicsL2` from the blended fill (sky colour above, ground colour below, both from the state's fill colour and temperature × F2's dim) and writes `RenderSettings.ambientProbe` **only when the blended value changes** (epsilon 1/1024 per channel): that is, on a rig/zone change or a hunter dim step and through the F1 blend that follows, **never every frame** in a steady state. R1: the write takes effect the same frame with no `DynamicGI` call, but each changed frame makes the GPU Resident Drawer re-upload every instance's probe (~0.2 ms main thread per 7.6 k instances; D8) | State fill × F2 (D4) |
| **Reflection** | **Each light rig supplies its own reflection cubemap.** `RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom` and `RenderSettings.customReflectionTexture` = the rig's cubemap (a small authored or generated cubemap), assigned by the director **when the rig changes** (not blended; written once per rig/zone change). Never left to Unity's default: with no skybox that default is the daylight-blue sky cubemap, so ore gloss reads daylight in the Deep (ADR-0010 R10 in the run scene, 2026-12-01). A runtime `ReflectionProbe` is **not** used (it had no effect in the spike) | Rig change (D2 "Selecting the state") |
| **No lightmaps** on the asteroid | Asteroid rock and terrain are **not** lightmapped (Contribute GI off; no baked light probes) | — |
| **Contact shadowing** | URP Screen Space Ambient Occlusion renderer feature (built-in), already on the shared `PC_Renderer` (ADR-0010 D1), plus each rock material's own occlusion map. Its settings are not public or Volume-driven in URP 17.3 (R1 confirmed 2026-12-01: `Intensity` is internal and no URP `VolumeComponent` is AO), so nothing blends its intensity: the director only toggles the feature with `ScriptableRendererFeature.SetActive`, which R1 showed takes effect at runtime in the player | Constant settings; on/off by fallback step 1 (D8) |
| **Helmet lamp** | One URP Spot light, Realtime, ~4,000 K, soft cone, parented to the first-person camera rig (ADR-0010), **casts shadows** (*confirmed by the designer 2026-12-01*, see below) | F3 (D5) |
| **Accents** | Emissive HDR colour on standard URP Lit materials, made visible by the global bloom (ADR-0010): ore (Economy colours, glint), creature eye-points (magenta), pack (Haul Amber, F4), ship beacon and ramp edge (Beacon Cream). **None is a `Light` component.** | Pack glow, creature state events, constant |
| **Fog** | Off on the asteroid; darkness comes from light, not fog (*confirmed by the designer 2026-12-01*) | — |

**Why the fill is the ambient probe and nothing is lightmapped.** A lightmapped surface takes its indirect light from the lightmap and ignores the runtime ambient probe, so a baked fill could not be dimmed per hunter level or blended per zone without re-baking or lighting scenarios. Writing the ambient SH is a CPU-side constant update with no GPU cost, so the per-level dim (TR-hunter-007) is effectively free and VFL R2's fallback is not expected to trigger. The cost — flatter fill without baked bounce — is answered by SSAO and per-material occlusion maps, inside the 4 ms (D8). This departs from VFL's technical-artist note "baked lightmaps for the static asteroid where possible" (GDD sync below).

**Light states are display data.** Each of `landing`, `mid`, `deep` is a `RunLightRig` ScriptableObject (ADR-0004 D1 display data): sun colour temperature and intensity, sun direction, fill sky/ground colours and intensity, fill temperature, exposure bias, and its **reflection cubemap** (no SSAO intensity: D2's contact-shadowing row). The rule "every light rig supplies its own reflection cubemap" covers the home too (its rig is ADR-0010's `ValleyLightState`, ADR-0010 D5), the run zones (`landing`, `mid`) and the Deep, so no scene ever falls back to Unity's default sky reflection. Values follow art bible Section 2 and its Temperature table. A validator (EditMode test over the three assets) refuses a rig whose fill or key colour, at its stated temperature, would push rock above 20% saturation in a reference swatch render — no hue tint is expressible except through temperature (VFL R9).

**Selecting the state.** Each frame the director asks the asteroid layout record for the local player's zone (Asteroid World's zone lookup, a `[ReadOnlyQuery]` on the baked record per ADR-0004 D4; ≤ 0.05 ms per TR-asteroid-005) and maps the zone's `light` field to a rig. A change of rig starts an F1 blend **from the currently drawn values** (VFL F1). Every drawn parameter (sun intensity/temperature, fill SH coefficients via the two fill colours, exposure bias) is `lerp(from, to, w)`; SSAO is not blended. Lighting is per peer: each peer shows its own local player's zone (co-op: each player sees their own depth; threat level is shared).

### D3. Run Volume profile (screen-edge effects, exposure, VFL R8)

One global run `Volume` (priority above ADR-0010's global profile, weight 1) with a **runtime-instantiated profile** holding:
- `Vignette` — low-oxygen edge darkening while the local player's oxygen is Empty (Oxygen's Visual/Audio). Its intensity and fade time are look values in the run look data (no GDD knob names them); the fade uses F1. Colour black only.
- `ColorAdjustments.postExposure` — the rig's exposure bias, and the R2 fallback carrier (D8 step 5).
- `RunScreenFx` — a project `VolumeComponent` (D6's parameters: `edgeWeight`, `worldSaturation`, `packSaturation`, `blurRadius`).

The director writes parameter values directly (`parameter.value = x`, `overrideState` set once at creation); it never creates profiles, components or parameters after scene load. This realises VFL R8's "Volumes blended by weight from their owners": each owner's weight (Run HUD F3, Oxygen Empty, F5) becomes one parameter value of one profile, which keeps the run's post stack in one place and avoids per-Volume weight evaluation. Reduce motion has no effect on these (they do not move).

### D4. The hunter light dim (TR-hunter-007, VFL R2, F2)

- **Input.** The threat level, read from the mirror. ADR-0014 D4's run-event list names `Damaged`, `Died`, `Woke`, `Stirred`, "use ended" and run end; Hunter Escalation (Interactions) publishes "threat level (light step), rise events" to Presentation. This ADR consumes a change-list run event **`HunterRose { level }`** (and the threat level in full state), and records it as a follow-up for Hunter Escalation's first story and ADR-0014's next amendment. The Run HUD's rise notice reads the same event; the dim and the notice therefore start in the **same frame** (VFL Game Feel: "the dim uses the same threat level as the rise notice").
- **Effect.** `k = min(level, dim_cap_level)`; the drawn fill becomes `fill_state × (1 − dim_step × k)` and its temperature `temp_state + temp_step × k` (F2), blended over `dim_blend_s`. It multiplies the zone state (VFL Edge Cases: both apply during a zone blend). The sun is untouched (the Deep has none). Shadows deepen as a consequence: with less ambient fill, the lamp's and sun's shadowed regions are darker — the art bible's "shadows deepen" falls out of the model with no second control.
- **What it never does.** It never changes hue beyond the temperature shift, never touches emissive accents (eye-points and the beacon stay at full HDR, so creatures stay findable: art bible Section 5's 2 s / 15 m test, VFL AC 12), never applies past the cap, and never reads a rule value it could change.
- **Validation.** `dim_step × dim_cap_level < 1` and `dim_cap_level == scale_cap_level` are catalog validation (VFL Tuning, `restart`); this ADR adds no check of its own.

### D5. The helmet lamp (VFL R3, F3)

- One spot light per local player, on the first-person camera rig, following the view ray every frame (ADR-0010's rig; ADR-0008's P4 view).
- **Ambient sample.** F3's `ambient` is computed, not probed: `ambient = fill_level(state, k) + sun_level(state) × sunVisible`, where `fill_level` and `sun_level` are each rig's relative luminances (0–1, in the `RunLightRig`) and `sunVisible` is one `Physics.Raycast` per frame from the lamp origin towards the sun (length 200 m, ADR-0008's static-rock layer mask, `QueryTriggerInteraction.Ignore`), run in `LateUpdate` against the transforms ADR-0008's P3 synced. With no baked probes (D2) there is nothing to sample; the result keeps F3's meaning (relative luminance where the player stands) and its thresholds (GDD sync below).
- **Switch.** F3 with hysteresis (`lamp_on_level`, `lamp_off_level`); `deep` always on, `landing` and home always off; on/off fades over `lamp_fade_s`. The lamp drains with the world on death (it is in the desaturated image, D6).
- **Shadows.** The lamp casts real-time shadows at ADR-0010's additional-light shadow resolution (D7 requirement); fallback step 2 turns them off (D8). Remote players' lamps in co-op are the co-op ADR's (recommended there: no shadows).

### D6. `RunScreenFxFeature` — the one Render Graph renderer feature (TR-runhud-005, VFL R5, R8)

A `ScriptableRendererFeature` added to the **shared `PC_Renderer`** (the one Universal Renderer ADR-0010 D1 uses for home and run, which lists this feature; its passes are enqueued only when needed, so the home pays nothing), with two `ScriptableRenderPass`es that implement **only** `RecordRenderGraph`:

1. **`PackMaskPass`** (`RenderPassEvent.AfterRenderingOpaques`; enqueued **only while the death drain is active**): draws renderers on the `PackMask` rendering layer (the dropped pack's renderers; set by the pack view on death) with an override unlit white material into a transient `R8_UNorm` texture created with `renderGraph.CreateTexture` at camera size, depth-tested against the camera depth attachment (`SetRenderAttachmentDepth`, read-only) so occluded pack pixels are not masked. Output texture handle passed to pass 2 via a `ContextItem` stored in the frame data.
2. **`RunScreenFxPass`** (`RenderPassEvent.AfterRenderingPostProcessing`, so after tonemapping and bloom and before the UI Toolkit overlay; enqueued **only while `edgeWeight > 0` or the drain is active**): the pass sets **`requiresIntermediateTexture = true`** (so URP keeps an intermediate colour target after post rather than rendering straight to the back buffer) and, in `RecordRenderGraph`, **asserts `!resourceData.isActiveTargetBackBuffer`** (logs once and skips the pass if violated) before reading the final colour; it reads `UniversalResourceData.activeColorTexture`, writes a transient copy, and blits back with one fullscreen material that:
   - desaturates by `saturation = lerp(worldSaturation, packSaturation, mask)` (F5; mask 0 when pass 1 did not run);
   - applies the low-health edge: an elliptical edge mask (inner radius from the look data) × `edgeWeight` (Run HUD F3) mixes towards a desaturated, blurred sample. The blur is a half-resolution downsample plus one 4-tap Kawase pass, created as transient Render Graph textures **only when `edgeWeight > 0`**; fallback step 3 drops the blur and keeps the desaturation (D8).

Rules for this and any later run pass:
- **Must** implement `RecordRenderGraph` with `AddRasterRenderPass` (or `AddUnsafePass` only if a spike shows a raster pass cannot express it); **must never** override `Execute`, `Configure` or `OnCameraSetup`, or use `CommandBuffer.DrawMesh`, `OnPreRender`/`OnPostRender` (deprecated-apis.md); URP Compatibility Mode **must** stay off.
- Materials are created in `Create()` and destroyed in `Dispose()`; no `RTHandle`, `Material` or `RendererList` descriptor is allocated per frame on the managed heap.
- Each pass runs only for `CameraType.Game` cameras and only while its effect is active (in practice only in a run); Scene view and preview cameras skip it, and home cameras on the same `PC_Renderer` enqueue nothing.
- Each pass has a named `ProfilingSampler` (`RunFx.PackMask`, `RunFx.Screen`) so it appears in the Frame Debugger, Render Graph Viewer and profiler (ADR-0007 Key Interfaces: one named marker per budget owner).

**Death drain sync (R-f).** `DeathDrainState` (`StarHaul.Presentation`) records the HUD-clock time of the frame in which the mirror delivers the local player's `Died` (Run HUD R8: "starting in the frame Died arrives"). The director feeds `RunLookMath.WorldSaturation(t)` / `PackSaturation(t)` into `RunScreenFx`; Run HUD (ADR-0009) reads the **same** `DeathDrainState` and `RunLookMath.WorldSaturation(t)` for its own UI Toolkit drain. One start stamp, one curve, one clock: the HUD and the world agree to the frame (Run HUD AC 11's 0.5 ± 0.05 at 0.5 s). No colour returns until the run ends (VFL R5): `DeathDrainState` resets only on the next run's scene load.

**Low-health weight (R-e).** The director computes `edgeWeight = RunHudMath.LowHealthEdge(hp, low_hp, edge_floor, edge_max)` from the mirror's continuous hp and Health & Damage's `low_hp` (catalog), blended in no time (F3 is a level, not a transition; the hit itself is the cue). At hp 0 the drain takes over (Run HUD F3 output range): `edgeWeight` is forced to 0 while `DeathDrainState` is active.

> **Note (designer, 2026-12-01):** the helmet crack line shown while health is Low (Health & Damage R7, Run HUD R2) is assigned to this feature; how it is drawn is settled at its story.

### D7. Hit chevron (TR-runhud-005, Run HUD R6, F2)

The chevron is a Run HUD element (ADR-0009's UI Toolkit component set; one sprite, magenta, art bible Section 3). This ADR fixes only its input: on each mirror `Damaged` event for the local player that carries a source position, Run HUD stores `{sourcePos, playerPosAtHit, startTime}` per source (same source refreshes, Run HUD Edge Cases) and each frame computes `RunHudMath.ChevronAngle(source, playerAtHit, currentYaw)` and the ellipse position at `chevron_inset`, for `hit_cue_s`. Positions are those at the hit (F2: "Positions at the hit"); the yaw is the current view yaw, so the chevron keeps pointing to where the hit came from as the player turns (*confirmed by the designer 2026-12-01*). Suffocation (no source) shows none; distance 0 uses the creature's facing reversed, which Health & Damage's event must carry (F2 Output Range). Yaw convention: `atan2(dx, dz)`, 0 = +z, clockwise from above; Player Controller's published yaw is converted at the boundary if it differs (F2).

### D8. Budgets, measurement and the quality fallback (TR-asteroid-008, VFL R10)

**Budgets set by this ADR** (the share of ADR-0007's frame it left "to ADR-0010/0012"; reference machine, 1920×1080, development IL2CPP player, VSync off, `targetFrameRate = -1`, the Deep, all 26 creatures awake, lamp on, level-3 dim):

| Budget | Value | Contents | Measured with |
|---|---|---|---|
| Whole frame | p95 ≤ 16.6 ms over a 60 s capture | Asteroid World AC 17's "holds 60 fps", read as p95 like Stash AC 50 (this ADR's interpretation, recorded) | `FrameTimingManager` (ADR-0007) |
| **Asteroid world rendering (GPU)** | **≤ 4.0 ms** | Opaque terrain and rock, sun (off in the Deep) and lamp lighting and shadows, ambient, SSAO | GPU frame time A/B: full capture minus the same view with terrain/rock layers culled (per-pass GPU timers are unverified on DX12 + Render Graph; R5) |
| **Run look effects (GPU)** | **≤ 3.0 ms** | Global bloom as used on the asteroid, `RunScreenFxFeature` at worst case (drain + edge blur), Vignette/exposure, all VFX Graph run effects at their caps, emissive accents | A/B: effects on vs. `RunLookQuality.Minimum` + effects off; plus `RunFx.*` samplers in the Frame Debugger |
| `RunLookDirector` main thread | p95 ≤ 0.1 ms, **0 bytes GC per frame** | Zone lookup, blends, SH build, one raycast, parameter writes | `ProfilerMarker` `RunLook.Director` + `ProfilerRecorder` "GC Allocated In Frame" |
| Draw calls, Deep | ≤ 2,000 (technical preferences' unmeasured guess) | Whole camera | Frame Debugger / Rendering Debugger |

**Ambient writes on changed frames (R1, 2026-12-01).** The write itself is free (0.00005 ms), but on every frame where the ambient probe differs from the last, the GPU Resident Drawer re-uploads every resident instance's probe in `PostLateUpdate`: about **+0.2 ms main thread per ~7.6 k resident instances** (scales with the asteroid's renderer count), outside the director's 0.1 ms marker. So the probe is written only on a rig/zone change or a dim step and through its F1 blend, never every frame; budget that cost for the blend's frames only. The reflection cubemap is assigned once per rig change.

Creatures, hands, ship and UI (Run UI 0.5 ms, ADR-0009) are outside both GPU rows and stay unallocated until the first profiling pass, as ADR-0007 intends. **Flagged:** reading ADR-0007's row "terrain, rock and lighting rendering ≤ 4 ms" as excluding creatures and hands is a **narrow reading** of that row; R5 records creatures' and hands' GPU cost separately so the technical director can confirm or widen it. The 4.0 ms and 3.0 ms are additive (7.0 ms GPU worst case for world + effects), leaving > 9 ms for the rest.

**Quality fallback (`quality_fallback`: off / auto / forced; VFL Tuning).** `RunLookQuality` holds an ordered list of steps, each a `RunLookDirector` switch with the state it carries shown by another cue (VFL Edge Cases):

| Step | Switch | The state stays readable by |
|---|---|---|
| 1 | SSAO off (feature `SetActive(false)`) | Sun and lamp shadows |
| 2 | Lamp shadows off (lamp stays on: Asteroid World OQ 8, "the lamp stays") | Lamp light, fill |
| 3 | Low-health edge blur off, desaturation kept | Edge desaturation, health arc |
| 4 | VFX Graph run effects at half spawn rate and capacity | Sound, creature motion |
| 5 | Hunter dim via `postExposure` instead of the ambient (VFL R2 note (c)); then dim off | Eye-points, deeper shadows (VFL R2 fallback) |

**One quality authority:** the run starts at the step the player's Low / Medium / High preset sets (ADR-0010 D1; High starts at step 0); there is no separate run quality setting. `auto`: when the rolling p95 of `FrameTimingManager` **GPU** frame time over 120 frames exceeds 16.6 ms, apply the next step (every step saves GPU time, so a CPU-bound frame must not trigger them); never step back up during a run (no oscillation); reset to the preset's starting step at the next run's start. `forced`: all steps on (VFL AC 11's "fallback forced"). The thresholds and window are display data in a `RunLookQuality` ScriptableObject, not rules. Steps 1–5 are run-scene steps; VFL R7's valley fallback is ADR-0010's.

### D9. VFX Graph for run effects

- **Add `com.unity.visualeffectgraph` at the version matching URP (17.3.0 on 6000.3.29f1; R4 confirms the resolved version).** Run effects — creature stir dust, burrow/hunter rise burst, drill sparks and ore chips, pack pick-up lift, ore glint sparkle — are VFX Graph assets. The legacy Particle System is not used for run effects (breaking-changes.md and deprecated-apis.md list VFX Graph as its replacement; one system, one pipeline).
- Each effect kind is a pooled `VisualEffect` instance (pool size per kind in the look data), triggered from mirror events by `VisualEffect.SendEvent(id, attr)` with a **cached** `VFXEventAttribute` per pool (created once with `CreateVFXEventAttribute`) and cached `ExposedProperty`/int ids; no per-event allocation.
- Fixed capacity per graph; particles unlit (or Simple Lit where R4 shows URP support), opaque or alpha-blended, no per-particle lights. Colours follow the art bible: dust in rock values; magenta only on threat cues; nothing raises environment saturation.
- Storm rain and valley weather are ADR-0010's ("Storm VFX/sky technique" deferred there); they use the same package.

### D10. Engine assets and requirements handed to ADR-0010

This ADR needs, and ADR-0010's URP asset/renderer must provide (or this ADR is amended): HDR rendering on; bloom and tonemapping in the URP default Volume profile, bloom threshold above 1.0 so only HDR emissives bloom (ADR-0010 D1; R6); real-time main-light shadows; per-pixel additional lights ≥ 4 with additional-light shadows enabled and **≥ 4 spot-shadow slots in every quality preset, Low included** (the lamp now, co-op lamps later; ADR-0010 D1 and D9 keep this floor); `RunScreenFxFeature` on the shared `PC_Renderer` beside the SSAO feature already there (ADR-0010 D1); the preset setting the starting `RunLookQuality` step (ADR-0010 D1); Render Graph (non-compatibility) path; rendering layers enabled (for `PackMask`).

### Architecture Diagram

```
 PublishedStateMirror (ADR-0014)        Catalog (ADR-0004)              Display data (SO)
  zone via layout record [ReadOnlyQuery]  tuning.visual_feedback          RunLightRig ×3
  HunterRose{level}, Damaged, Died        tuning.run_hud                  RunLookQuality
  hp, oxygen (continuous)                 H&D low_hp                      look/VFX pools
          │                                   │                               │
          └──────────────┬────────────────────┴───────────────────────────────┘
                         ▼          LateUpdate, HUD clock (ADR-0009)
                 RunLookDirector ── RunLookMath / RunHudMath (pure, EditMode-tested)
        ┌────────────┬───────────┼─────────────┬──────────────────┬──────────────┐
        ▼            ▼           ▼             ▼                  ▼              ▼
   Sun light   ambientProbe  Helmet lamp   Run Volume profile  RunScreenFxFeature  VFX pools
   (key, off   (fill × F2)   (F3, ray)     Vignette, exposure, (Render Graph:     (SendEvent)
    in Deep)                               RunScreenFx params   PackMask, Screen)
                                                  ▲
 DeathDrainState ─── same start, same curve ──────┴──────► Run HUD drain + chevron (ADR-0009 UI)
```

### Key Interfaces

```csharp
// StarHaul.Presentation — pure, no UnityEngine types in signatures
public static class RunLookMath {
    public static float BlendWeight(float t, float blendS);                 // F1 smoothstep
    public static (float fillFactor, float tempShiftK) HunterDim(int level, int capLevel,
                                                                 float dimStep, float tempStep); // F2
    public static bool LampOn(bool wasOn, LightState s, float ambient, float onLvl, float offLvl); // F3
    public static float PackGlow(float glow, float min, float max);         // F4
    public static float WorldSaturation(float t, float drainS);             // F5
    public static float PackSaturation(float t, float drainS, float delayS);// F5
}
public static class RunHudMath {
    public static float ChevronAngle(Vec3d source, Vec3d playerAtHit, double yawRad);   // F2, −π..π
    public static (float x, float y) ChevronScreen(float theta, float inset, float halfW, float halfH);
    public static float LowHealthEdge(int hp, int lowHp, float edgeFloor, float edgeMax); // F3
}
public sealed class DeathDrainState {            // one per local player; read by director and Run HUD
    public bool Active { get; }
    public double StartHudTime { get; }          // HUD clock time of the frame Died arrived
    public float Elapsed(double hudNow);
}
public enum LightState { Landing, Mid, Deep }

// StarHaul.Presentation — engine side
[VolumeComponentMenu("Star Haul/Run Screen Fx")]
public sealed class RunScreenFx : VolumeComponent {
    public ClampedFloatParameter edgeWeight, worldSaturation, packSaturation, blurRadius;
}
public sealed class RunScreenFxFeature : ScriptableRendererFeature { /* PackMaskPass, RunScreenFxPass */ }
```

### Implementation Guidelines
- Run-look code **must** read game state only from `PublishedStateMirror` and **must never** write state, raise a request, or hold a rule value (registry `presentation_writes_game_state`).
- Exactly one component (`RunLookDirector`) **must** write the sun, the ambient probe, the lamp, the run Volume profile and `RunScreenFx`; views and HUD code **must never** touch them.
- Every formula **must** be called from `RunLookMath`/`RunHudMath`; a view or HUD element **must never** reimplement F1–F5 or Run HUD F2/F3.
- Every blend, fade and the drain **must** advance on the HUD clock; **never** `Time.time`, `Time.deltaTime` or `Time.timeScale`.
- Emissive accents (ore, eye-points, pack, beacon) **must never** be `Light` components; magenta **must never** be a light colour (VFL R9).
- No asteroid surface **may** be lightmapped or use baked probes while the fill is the runtime ambient (D2).
- `RenderSettings.ambientProbe` **must** be written only when the blended fill changed (not every frame).
- Custom render passes **must** use `RecordRenderGraph` only and **must** be skipped (not enqueued) when inactive; URP Compatibility Mode **must** stay off.
- The director **must** allocate nothing per frame (0 B GC; ADR-0007 tool rules); VFX events **must** reuse cached `VFXEventAttribute`s.
- Budgets **must** be measured per D8 on the reference machine in a development IL2CPP player, never in the Editor (ADR-0007).
- Run particle effects **must** use VFX Graph; the legacy Particle System **must never** be added to run scenes.

### Choices taken on the designer's behalf (standing approval, 2026-12-01)
Sorted per the TD review (2026-12-01). **Technical (no designer call):** items 1–8 below. What the Low and Medium presets cut (including their starting `RunLookQuality` step) is the designer's, recorded in ADR-0010 D1.
1. Fill = runtime ambient SH probe; asteroid not lightmapped (over baked lightmaps, Alternative 1, and Adaptive Probe Volume lighting scenarios, Alternative 2).
2. One director and one runtime Volume profile with direct parameter writes (over one Volume per effect blended by Volume weight, Alternative 3).
3. One Render Graph renderer feature with a renderer-list pack mask for the drain (over a stencil-based exclusion or drawing the pack after post, Alternative 4).
4. Lamp ambient from a sun-visibility ray plus the rig's fill level (over baked light probes for sampling only).
5. VFX Graph for run effects (over the legacy Particle System, Alternative 5).
6. Budget split 4.0 ms world / 3.0 ms effects, additive; "holds 60 fps" read as p95 ≤ 16.6 ms.
7. Fallback order SSAO → lamp shadows → edge blur → VFX density → dim via exposure → dim off; `auto` steps down only, on GPU time, from the preset's starting step.
8. Blends and drain on the HUD clock.

### Design choices (player-facing, no GDD settled them)
Items 1–3 are the designer's and were **confirmed by the designer 2026-12-01** as recommended; item 4 is the art director's, at the first grey-box, and **stays open**. (ADR-0010 holds the other designer choices: hands FOV 55°, Low/Medium preset cuts, SMAA vs FXAA, grass under stairs/pieces, the menu FOV field; and the art director's matte/gloss mask threshold, which also governs asteroid rock and ore.)
1. **The helmet lamp casts shadows** (recommended: yes, fallback step 2 removes them). The art bible names it as a possible second shadow caster without deciding. *Confirmed by the designer 2026-12-01.*
2. **No distance fog on the asteroid** (recommended: none; the Deep's dark is light, and the beacon stays visible from every zone entrance). No GDD or art bible row said whether the Deep is foggy. *Confirmed by the designer 2026-12-01.*
3. **The chevron turns with the view** (recommended: positions at the hit, current yaw each frame, so it keeps pointing to the source while it shows). Run HUD F2 fixed the positions but not whether yaw is sampled once or per frame. *Confirmed by the designer 2026-12-01.*
4. **Asteroid look without baked bounce light — art director at the first grey-box** (recommended: real-time sun, runtime fill, SSAO and material occlusion). This trades VFL's "baked lightmaps … where possible" for a dimmable fill; the art director should confirm the flatter fill is acceptable at the first grey-box. *Open: the art director's, at the first grey-box.*

## Alternatives Considered

### Alternative 1: Baked lightmaps for the asteroid, dim by post exposure
- **Description**: Bake sun and sky into lightmaps (VFL technical-artist note); carry zone states and the hunter dim with `ColorAdjustments.postExposure` and grading.
- **Pros**: Richest static GI and bounce; cheapest per-pixel lighting.
- **Cons**: Exposure darkens everything, emissive eye-points and the lamp included, so the dim stops being "fill dims, threats stay readable" (art bible Section 2); a bake cannot differ per zone state as the player moves; lightmap memory and bake time; every layout change re-bakes.
- **Rejection Reason**: It cannot express TR-hunter-007's "fill dims" without dimming the threat cues; kept only as fallback step 5.

### Alternative 2: Adaptive Probe Volumes with lighting scenarios
- **Description**: URP 17 probe-volume GI, baked per scenario (landing/mid/deep, dim levels) and blended at runtime.
- **Pros**: Baked bounce with runtime blending.
- **Cons**: Not in the engine reference; scenario blending, streaming and memory on 6.3 URP are unverified; up to 3 states × 4 dim levels of bakes; heavy authoring for one developer.
- **Rejection Reason**: Highest engine risk for a gain the ambient probe plus SSAO mostly covers; a candidate for a later art pass, by amendment.

### Alternative 3: One Volume per effect, blended by Volume weight
- **Description**: Separate global Volumes for drain, low health, low oxygen and exposure, each weight set by its owner.
- **Pros**: Literal reading of VFL R8; designers tweak each profile in the Inspector.
- **Cons**: The drain's pack-last exclusion and the edge blur are not expressible by built-in overrides anyway (they need D6's pass); several writers to the post stack; weight interpolation of overlapping overrides is harder to test.
- **Rejection Reason**: One profile with one writer is simpler and testable; the custom component keeps per-effect weights as parameters.

### Alternative 4: Pack-last drain by stencil, or by drawing the pack after post-processing
- **Description**: (a) Pack writes a stencil bit; the drain pass tests it. (b) A built-in Render Objects feature draws the pack after post so it escapes the desaturation; its material fades itself.
- **Pros**: (a) No extra texture. (b) No custom code.
- **Cons**: (a) Whether the depth-stencil is bound after post-processing under Render Graph on 17.3 is unverified, and URP Lit writes no stencil, so a second draw is needed anyway. (b) The pack loses bloom and depth-correct compositing after tonemapping, and needs a custom pack shader to fade saturation.
- **Rejection Reason**: The renderer-list mask is explicit Render Graph, runs only during the drain, and keeps the pack's bloom.

### Alternative 5: Legacy Particle System (Shuriken) for run effects
- **Description**: Use the built-in Particle System module (already in the manifest).
- **Pros**: No package to add; CPU particles suit small counts; long-known API.
- **Cons**: The engine reference lists it as replaced by VFX Graph; two particle systems would split tooling once the valley storm needs GPU rain at volume.
- **Rejection Reason**: One GPU particle pipeline for run and valley; R4 must pass first, and if it fails this alternative is the fallback by amendment.

## Consequences

### Positive
- The hunter dim and zone blends cost no GPU time (an SH constant), so the riskiest GDD effect (VFL OQ 1, Hunter Escalation OQ 2) is cheap by construction.
- One writer, one clock and shared pure functions make the HUD and the world agree on the drain and the low-health weight to the frame, and make VFL AC 2–7 and Run HUD AC 5, 6, 11 EditMode tests.
- Custom passes cost nothing when inactive; the Deep at rest pays only for SSAO, the lamp and bloom.
- Emissive-only accents keep magenta off every light and keep threat cues at full strength at the deepest dim.

### Negative
- No baked bounce light: the asteroid fill is flatter than a bake; SSAO costs GPU time inside the 4 ms.
- A new package (VFX Graph) and a project `VolumeComponent` and renderer feature to own.
- Lighting is per peer (each player's own zone), which co-op screenshots will show as different light for two players in different zones (intended by VFL, but visible).
- The HUD clock, the URP asset and the chevron component sit in two ADRs still being drafted (0009, 0010); a divergence there forces an amendment here.

## Risks
- **Runtime ambient probe does not light URP Lit surfaces as expected on 6.3 (no effect, or only after a GI update call).** Mitigation: spike R1 before acceptance; fallback is Alternative 1's exposure path for the dim and a per-state fill directional light (no shadows) for zone fill.
- **Render Graph after-post injection or renderer-list masks behave differently on 17.3.** Mitigation: R2 before the first drain/low-health story; fallback (b) of Alternative 4 for the pack, and built-in Vignette plus `ColorAdjustments.saturation` (no pack-last, no blur) as a minimum.
- **Lamp shadows blow the 4 ms.** Mitigation: R7; fallback step 2.
- **SSAO has no public or Volume-driven intensity in URP 17.3.** Mitigation: no per-rig blend; on/off with `SetActive` only (D2); R1 records any public path.
- **`RunScreenFxPass` reads the back buffer** (no intermediate texture after post), so the read fails or is undefined. Mitigation: `requiresIntermediateTexture = true` and an `!isActiveTargetBackBuffer` assert (D6); R2 (f).
- **No ambient or default reflection probe in a player with no baked lighting** (ore gloss reflects black). Retired by the 2026-12-01 spike: probes are present, but in the dark run scene the default reflection is the **wrong** (daylight) sky, and a runtime reflection probe did not fix it. Mitigation: each light rig supplies its own reflection cubemap via `customReflectionTexture` (D2), which the spike showed works.
- **Ambient writes cost main-thread time through the GPU Resident Drawer** (~0.2 ms per changed frame per 7.6 k instances). Mitigation: write only on rig/zone change or dim step and its blend, never every frame (D2, D8).
- **VFX Graph package version or IL2CPP issues.** Mitigation: R4 (the joint VFX Graph spike with ADR-0010 R9) before the first VFX story; Alternative 5 by amendment.
- **Budgets unmeasured.** Mitigation: R5 on the first Deep grey-box (VFL OQ 1, Asteroid World OQ 8).
- **Hunter rise event absent from the published list.** Mitigation: named as a follow-up (D4); Hunter Escalation's first story publishes it.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| asteroid-world.md | **TR-asteroid-008** — Deep at 60 fps on the reference machine with every creature awake; terrain, rock and lighting rendering ≤ 4 ms (AC 17, Performance budget) | D2 lighting model (sun off in the Deep, no lightmaps, runtime fill, one lamp); D8 budget split (world ≤ 4.0 ms GPU, effects ≤ 3.0 ms, director ≤ 0.1 ms / 0 GC), measurement method and the ordered fallback. Completes the ADR-0007 half (row "The Deep holds 60 fps … ≤ 4 ms"). |
| hunter-escalation.md | **TR-hunter-007** — each rise dims the fill light one step; notice event (R5, Visual/Audio, AC 12) | D4: `HunterRose{level}` drives F2 on the ambient fill in the same frame as the Run HUD notice; capped; emissive eye-points untouched; fallback step 5 |
| run-hud.md | **TR-runhud-005** — hit chevron from the Damaged direction; low-health post weight; death drain sync (R6, R8, F2, F3; AC 5, 6, 11) | D7 chevron input and `RunHudMath.ChevronAngle`; D6 `edgeWeight` from `RunHudMath.LowHealthEdge` into `RunScreenFx`; `DeathDrainState` + `RunLookMath.WorldSaturation` shared by world and HUD on the HUD clock |
| visual-feedback-and-lighting.md | R1 light states, F1 blends (no TR id; Vertical Slice GDD not in the TR registry) | D1, D2 |
| visual-feedback-and-lighting.md | R2 hunter dim, F2 | D4 |
| visual-feedback-and-lighting.md | R3 helmet lamp, F3 | D5 |
| visual-feedback-and-lighting.md | R4 pack glow, F4 | D2 accents (emissive, F4 via `RunLookMath.PackGlow`) |
| visual-feedback-and-lighting.md | R5 death drain, F5, pack last | D6 |
| visual-feedback-and-lighting.md | R8 screen-edge effects | D3, D6 |
| visual-feedback-and-lighting.md | R9 never hue; magenta never a light | D2 (rig validator, emissive-only accents), Implementation Guidelines |
| visual-feedback-and-lighting.md | R10 budget and fallbacks (run side); Game Feel 3 ms | D8 |
| visual-feedback-and-lighting.md | R6, R7 (valley storm looks, interior fill) | **Not here** — ADR-0010 (TR-storms-012, TR-building-015) |

TR ids covered: **3 of 3** assigned by the traceability index (TR-asteroid-008, TR-hunter-007, TR-runhud-005). None left uncovered.

**GDD sync:** checked 4 referenced GDDs (asteroid-world, hunter-escalation, run-hud, visual-feedback-and-lighting). No interface is renamed. Four wording mismatches for the GDD owners (not edited here):
- `visual-feedback-and-lighting.md` F3, `ambient` Source: "light probe sample at the player" → this ADR computes it from the rig's fill level plus a sun-visibility ray (D5); range and thresholds unchanged.
- `visual-feedback-and-lighting.md` Core Rules, technical-artist lens: "baked lightmaps for the static asteroid … where possible" → the asteroid is not lightmapped (D2); the valley is ADR-0010's.
- `visual-feedback-and-lighting.md` R8: "URP Volumes, blended by weight from their owners" → owners' weights become parameters of one run profile written by one director (D3).
- `hunter-escalation.md` Interactions / ADR-0014 D4: the "rise events" Presentation reads need a named change-list event (`HunterRose{level}`, D4).

## Performance Implications
- **CPU**: Director ≤ 0.1 ms p95 main thread (zone lookup ≤ 0.05 ms per TR-asteroid-005, one raycast, an SH build only on change, a handful of parameter writes); render-thread cost of two optional passes and SSAO. 0 B GC per frame.
- **GPU**: World rendering ≤ 4.0 ms and run effects ≤ 3.0 ms in the Deep worst case (D8); passes not enqueued when inactive.
- **Memory**: No lightmaps for the asteroid (saves lightmap textures); transient Render Graph textures (one R8 mask, one half-res blur pair) only while active; VFX pools of fixed capacity.
- **Load Time**: No lightmap or probe data to load for the asteroid; VFX Graph assets compile at build time.
- **Network**: None added beyond the `HunterRose{level}` run event (a few bytes per rise) already implied by Hunter Escalation's outputs.

## Migration Plan
No run-scene rendering code exists yet. On acceptance: add `com.unity.visualeffectgraph` at the URP-matching version (after R4); create the `RunLightRig` ×3, `RunLookQuality` and look-data assets; add `RunScreenFxFeature` to the shared `PC_Renderer` (SSAO is already on it; ADR-0010 D1); ask the Hunter Escalation story to publish `HunterRose{level}`; hand the four GDD sync items to their owners; register the stances below in `docs/registry/architecture.yaml` with the user's approval.

## Validation Criteria

**Engine spike R1–R7** (on 6000.3.29f1, URP 17.3.0, development IL2CPP Windows player unless stated):
- **R1 — before acceptance.** With `AmbientMode.Custom`, writing `RenderSettings.ambientProbe` (a `SphericalHarmonicsL2` built with `AddAmbientLight`/`AddDirectionalLight`) at runtime visibly and immediately changes the indirect lighting of non-lightmapped URP Lit objects with no baked probes, without calling `DynamicGI.UpdateEnvironment`; record whether any call is needed. Cost of one write < 0.02 ms main thread, 0 B GC. Confirm SSAO on the shared `PC_Renderer` works with it, that toggling the SSAO feature with `ScriptableRendererFeature.SetActive` at runtime takes effect in the player, and record whether any public or Volume path to SSAO intensity exists in 17.3 (only then may a per-rig blend be added, by amendment). ADR-0010 R10 (ambient and default reflection probe present in a player with no baked lighting) passes for a run grey-box scene as well. **Done 2026-12-01** (`spikes/2026-12-01-render-spikes.md`): R1 PASS (same-frame effect, no `DynamicGI` call, 0.00005 ms per write, ~+0.2 ms main thread per changed frame at 7.6 k GRD instances, SSAO `SetActive` works, no public SSAO intensity path); R10 in the run scene PARTIAL, resolved by D2's per-rig reflection cubemap. The first asteroid lighting story checks that each rig's cubemap is assigned and ore gloss matches the rig.
- **R2 — before the first drain/low-health story.** A `ScriptableRendererFeature` whose passes implement only `RecordRenderGraph`: (a) a raster pass at `AfterRenderingPostProcessing` reads `activeColorTexture` and writes it back via a transient copy, before the UI Toolkit overlay; (b) a renderer-list draw of one rendering layer into an `R8_UNorm` transient texture depth-tested against the camera depth; (c) the passes appear named in the Render Graph Viewer and Frame Debugger; (d) Compatibility Mode is off and no `Execute` path is hit; (e) not enqueuing a pass costs nothing measurable, including on home cameras sharing `PC_Renderer`; (f) with `requiresIntermediateTexture = true` the after-post pass sees `isActiveTargetBackBuffer == false` in the IL2CPP player at 1080p (the assert never fires) and reads the final colour correctly.
- **R3 — before the first lighting story.** Writing `ClampedFloatParameter.value` on a runtime-instantiated profile's `Vignette`, `ColorAdjustments` and a project `VolumeComponent` every frame allocates 0 B (`ProfilerRecorder` "GC Allocated In Frame").
- **R4 — before the first VFX story or ADR-0010's first storm-show story; one joint VFX Graph spike with ADR-0010 R9 (rain, exposed `Texture2D` home mask).** `com.unity.visualeffectgraph` resolves to the version matching URP 17.3.0 for 6000.3.29f1; a graph with a GPU event renders under URP Render Graph in the IL2CPP player; `SendEvent` with a cached `VFXEventAttribute` allocates 0 B; record the lit-particle options available on URP.
- **R5 — first Deep grey-box story.** Capture per D8: 60 s, 26 creatures awake, lamp on, level-3 dim; record p95 frame time, GPU A/B for world and effects, creatures' and hands' GPU cost separately (the flagged 4 ms reading, D8), draw calls; and whether per-pass GPU timers work on DX12 with Render Graph (if yes, they replace A/B).
- **R6 — first art story.** With ADR-0010 D1's bloom threshold (above 1.0, in the URP default Volume profile), HDR emissives (eye-points, ore, pack, beacon) bloom and matte rock never does; eye-points pass the 2 s / 15 m test at the level-3 dim (VFL AC 12).
- **R7 — first art story.** GPU cost of the lamp's spot shadow at ADR-0010's shadow resolution in the Deep (feeds fallback step 2).

**Acceptance checks owned by stories:** VFL AC 2–7 as EditMode tests of `RunLookMath`; Run HUD AC 5, 6 as EditMode tests of `RunHudMath`; Run HUD AC 11 as a PlayMode test that the HUD and world saturations read the same value each frame of the drain; Hunter Escalation AC 12 and VFL AC 1, 10, 12 as retained captures in `production/qa/evidence/`; Asteroid World AC 17 by R5's capture; an architecture test that no run view other than `RunLookDirector` writes `RenderSettings.ambientProbe`, the sun, the lamp or the run profile.

**Registry candidates (for approval, not written here):** state ownership `run_look_outputs → RunLookDirector`; interface `death_drain_state` (one start stamp, shared curve, HUD clock); performance budgets `asteroid_world_rendering 4.0 ms GPU`, `run_look_effects 3.0 ms GPU`, `run_look_director 0.1 ms CPU`; API decisions `run_custom_passes → URP Render Graph RecordRenderGraph`, `run_particles → VFX Graph`; forbidden patterns `emissive_accent_as_light`, `lightmapped_asteroid_with_runtime_fill`, `renderer_pass_execute_override`.

## Related
- ADR-0007 (Accepted) — reference machine and the Deep budget row this ADR splits.
- ADR-0014 (Accepted) — `PublishedStateMirror`, run events; follow-up for `HunterRose{level}`.
- ADR-0004 (Accepted) — display data, catalog tuning, `[ReadOnlyQuery]` allow-list.
- ADR-0005 (Accepted) — Presentation after P8; ADR-0008 (Accepted) — layer masks.
- ADR-0009 (Accepted) — HUD clock, chevron element, HUD drain.
- ADR-0010 (Accepted) — URP asset, the shared `PC_Renderer` (lists `RunScreenFxFeature`), default-profile bloom and tonemapping, the Low/Medium/High preset that sets `RunLookQuality`'s starting step, camera rig, valley looks (VFL R6, R7); joint VFX Graph spike (its R9 = R4 here) and probe spike R10.
- `design/gdd/visual-feedback-and-lighting.md`, `asteroid-world.md`, `hunter-escalation.md`, `run-hud.md`; `design/art/art-bible.md` Sections 2, 5, 6, 8.
