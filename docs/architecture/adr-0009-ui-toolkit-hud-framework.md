# ADR-0009: UI Toolkit HUD Framework — One Panel, Change-Driven Presenters, a Snapshot-Driven Focus Graph, and Project String Tables

## Status
Accepted

> **Accepted 2026-12-01 by the designer** (`/architecture-decision accept ADR-0009`), after the technical director's review (2026-12-01; changes applied) and its before-acceptance engine spikes (results in its Status notes below). Designer choices confirmed 2026-12-01.

> Written 2026-12-01 under the designer's standing approval: at each design choice the recommended option was taken and is recorded under "Choices taken under standing approval". Player-facing choices no GDD settles are marked **design choice awaiting the designer**. **Acceptance is the designer's** (`/architecture-decision accept ADR-0009`); nothing here is accepted automatically.

> **Designer 2026-12-01:** design choices A–D confirmed as recommended (see "Design choices" below); the GDD syncs they and the Ordering Note call for (Input R1 and R4, Storms R5, Run Flow R7, Home HUD & Panels, Accessibility & Options, Menus & Settings) applied 2026-12-01. Status stays Proposed until the U1–U3 spike passes and the designer accepts.

> **Technical director's review 2026-12-01: APPROVE WITH CHANGES; changes applied** in this revision (the ADR-0006 partial amendment and Verification 7 closure, Decision 4's latch scope, the text formatter moved to an engine-free Presentation-side assembly, engine risks added to U1–U4, design choices sorted into designer and technical). **Spikes U1–U3 must pass before acceptance**, with results recorded in `docs/engine-reference/unity/modules/ui.md`.

> **Spike results 2026-12-01** (`docs/architecture/spikes/2026-12-01-ui-nav-spikes.md`; Unity 6000.3.29f1, Mono and IL2CPP development players): **U2 PASS** — `Focus()` on a `tabIndex = -1` element works with nothing selected, `:focus` applies, a layout change under a resting cursor sends no `PointerMoveEvent` (caveat: the pointer's first move onto the panel can report delta 0). **U1 PARTIAL** — the module and InputForUI deliver 0 keyboard and gamepad events, but OS keys reach the focused element through `PanelEventHandler` as `KeyDownEvent`/`KeyUpEvent`, and Tab becomes a `NavigationMoveEvent(Next)` that moves focus unless `EventSystem.sendNavigationEvents = false` (verified to remove it); Decision 4 now requires both that setting and a root KeyDown/KeyUp swallow. **U3 PARTIAL** — idle frames and same-string `Label.text` sets 0 B; a realistic HUD 0 B in Mono and 384 B on 1 of 299 frames in IL2CPP; all 146 labels changing every frame allocate on some frames (24 of 299, up to 21,024 B, inside the engine's text regeneration); Decision 6's rule is revised to match (taken under the designer's standing approval 2026-12-01). With U1–U3 run and their findings folded in, **acceptance waits only on the designer**; the KeyDown/KeyUp swallow (not exercised by the spike) is a check at the first HUD story.

## Date
2026-12-01

## Last Verified
2026-12-01

## Decision Makers
Designer (project owner), through the standing approval (recommended option taken at every choice); drafted with Claude (`/architecture-decision`, normal authoring, `docs.density: thorough`). Engine-specialist validation (step 5.5): **NOT ASSESSED** — the U1–U3 spike stands in for it before acceptance. **TD review 2026-12-01: APPROVE WITH CHANGES; changes applied** (technical-director gate TD-ADR, step 5.6; spikes U1–U3 required before acceptance).

## Summary
Every screen the player reads — the Home HUD and its four panels, the Run HUD, the Run Pack panel, the death screen, the pause menu, the failed-save dialog and, later, Menus & Settings and Accessibility & Options — needs one UI framework, one way to route UI input, one way to bind to published state without per-frame garbage, and one text and localisation contract, and none of these is in the engine reference (Home HUD OQ13, Input OQ5/OQ15, ADR-0006's Navigate-repeat hand-over). This ADR decides: all screen UI is **UI Toolkit** on **one `PanelSettings` panel** hosted by a DDOL `UiRoot` with fixed layers (the world dim is one element in it); views are **hand-written presenters** driven once per frame in `LateUpdate` by the `PublishedStateMirror`'s applied changes (no runtime data binding, no polling for layout); pointer input reaches UI Toolkit through **`EventSystem` + `InputSystemUIInputModule` fed pointer actions only**, while **Navigate, Confirm, Quick Move and keyboard Alternate Click are read from Input's snapshot by one pure C# focus graph per panel** (so Navigate never repeats and the latch applies by construction); every HUD timer runs on **one HUD clock** of unscaled real time suspended in Menu/Paused; text comes from **project-owned JSON string tables with CLDR plural categories and whole-line templates** (no Localization package), with changing numbers drawn by cached-glyph digit strips so a frame without a change allocates 0 bytes.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, C#, Input System 1.20.1, `com.unity.ugui` 2.0.0 (in the manifest; holds `EventSystem`), UI Toolkit (built-in module `com.unity.modules.uielements`), NGO 2.14.0, Windows x64 IL2CPP |
| **Domain** | UI (with Input routing) |
| **Layer** | Presentation (architecture.md layer map: Home HUD & Panels, Run HUD; Menus & Settings and Accessibility & Options later) |
| **Knowledge Risk** | **HIGH** — Unity 6.3 is after the LLM cutoff (VERSION.md) and `architecture.md`'s Engine Knowledge Gap Summary rates UI HIGH: focus graphs, navigation events, text overflow, safe area, `PanelSettings` scale and allocation-free label updates are unverified for 6.3. Input routing into UI Toolkit is MEDIUM/HIGH (ADR-0006). |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `modules/ui.md`, `modules/input.md`, `breaking-changes.md` (UGUI → UI Toolkit), `deprecated-apis.md` (UI), `current-best-practices.md` (UI); `docs/architecture/spikes/2026-11-30-engine-spikes.md` (S1-bis: the `Update` phase order; Verification 2: Input System dynamic update in `PreUpdate.NewInputUpdate`, `PreUpdate.InputForUIUpdate` present); `docs/architecture/architecture.md` (Engine Knowledge Gap Summary, Module Ownership: Presentation, Assemblies, Data Flow 1, Required ADRs row 9, Can-defer list, Appendix A homehud/runhud); `docs/architecture/requirements-traceability.md`, `architecture-review-2026-12-01.md`, `tr-registry.yaml`; `docs/registry/architecture.yaml`; ADR-0001, ADR-0002, ADR-0004, ADR-0005, ADR-0006, ADR-0007, ADR-0014; GDDs: home-hud-and-panels (R1–R15, F1–F6, Game Feel, UI Requirements, AC21/28/29/30/36/37, OQ5/6/13), run-hud (R1–R10, F4, AC12–15), input (R1, R2, R10), pack (R9), gathering (R5), stash (R5, AC51), crafting (panel close on bench fall), storms (R5), run-flow (R7), health-and-damage (R7), oxygen (R3) |
| **Post-Cutoff APIs Used** | **Confirmed in the engine reference** (`modules/ui.md`, `deprecated-apis.md`, `current-best-practices.md`): UI Toolkit is the recommended runtime UI; `UIDocument` with UXML source and USS; `rootVisualElement`, `Q<T>(name)`; `Label.text`; `Button.clicked`; `VisualElement.style.*` writes (`width`, `opacity`); dynamic element creation (`new VisualElement`, `Add`); USS flexbox. **Unverified (not in the reference; each is a Verification item):** `PanelSettings` (`scaleMode = ScaleWithScreenSize`, `referenceResolution`, `screenMatchMode`/`match`, `scale`, `sortingOrder`, text settings, overlay over a URP camera with no render texture); `EventSystem` + `InputSystemUIInputModule` driving UI Toolkit runtime panels (and its `point`/`leftClick`/`rightClick`/`move`/`submit`/`cancel` action references, `moveRepeatDelay`/`moveRepeatRate`); whether Unity 6's InputForUI path (`PreUpdate.InputForUIUpdate`, seen in S1-bis) sends events in parallel when an `EventSystem` is present; `Focusable.focusable`, `tabIndex`, `Focus()`, `:focus` pseudo-class, `FocusController`, `NavigationMoveEvent`/`NavigationSubmitEvent` and suppressing built-in navigation; `PointerDownEvent`/`PointerMoveEvent`/`ClickEvent` and `deltaPosition`; `style.display`, `style.translate`, `style.scale` struct writes; `Label.text` assignment cost (TextCore text generation, dynamic font atlas growth); USS `text-overflow: ellipsis`, `white-space`, `-unity-text-overflow-position`; `TextElement.MeasureTextSize` in batch mode; `Screen.safeArea` and `RuntimePanelUtils.ScreenToPanel`; `generateVisualContent` + `Painter2D` arcs; `[UxmlElement]`/`[UxmlAttribute]` custom controls (UxmlFactory/UxmlTraits replacement); USS `filter` (grayscale) for the death drain; engine profiler marker names for UI Toolkit's panel update and render; `ProfilerRecorder` "GC Allocated In Frame" (ADR-0007 Verification 1). |
| **Verification Required** | **UI spike U1–U13** in the editor and an IL2CPP development player on 6000.3.29f1, results recorded in `docs/engine-reference/unity/modules/ui.md`. **Before acceptance (they decide the mechanism and the binding AC):** **U1** a UI Toolkit runtime panel receives pointer events (move, down, up, click, right button) through `EventSystem` + `InputSystemUIInputModule` assigned the project's `StarHaulControls` pointer actions only; with `move`, `submit` and `cancel` unassigned, holding an arrow key, pressing Enter or Tab produces **no** `NavigationMoveEvent`/`NavigationSubmitEvent`/`NavigationCancelEvent` at any panel; no second event stream arrives from InputForUI; a connected gamepad produces no UI event (Input R10; this closes ADR-0006 Verification 7, Decision 4). *Engine risk:* with an `EventSystem` present, Tab and other keyboard input may still reach the panel through UI Toolkit's own `PanelEventHandler` or the InputForUI provider rather than through the module's action references; U1 presses Tab, arrows, Enter and Escape with a panel focused and records every event that arrives and by which path. **U2** focus can be set only from code: elements made `focusable` with `tabIndex = -1` take focus by `Focus()`, show the `:focus` styling, and are never moved by any built-in navigation; a `PointerMoveEvent` with zero `deltaPosition` (layout change under a resting cursor) is distinguishable from a real move. *Engine risk:* `Focus()` on a `tabIndex = -1` element may do nothing (or not show `:focus`) unless the panel itself is selected/focused in the `EventSystem`; U2 records what selecting the panel needs and whether it must be repeated after a pointer click outside it. **U3** 0 bytes of managed allocation per frame over 300 frames with a 24-row panel open, the countdown ticking and the prompt changing between cached strings: `Label.text` set to pre-built strings, `style.opacity`/`translate`/`display` writes, digit-strip cell updates (depends on ADR-0007 Verification 1). *Engine risk:* assigning `Label.text` may regenerate TextCore text (glyph layout, mesh) and allocate even when the string is cached; U3 measures a changing assignment and a same-string assignment separately. **U1–U3 results are recorded in `docs/engine-reference/unity/modules/ui.md` before acceptance.** **Before the first HUD story:** **U4** `ScaleWithScreenSize` at 1920×1080 matched on height multiplied by `PanelSettings.scale` yields F1's sizes at 720p, 1080p, 1440p and 2160p for `ui_scale` 1.0, 1.5, 2.0; *engine risk:* how `PanelSettings.scale` combines with `ScaleWithScreenSize` is unverified (it may multiply, be ignored, or apply only in `ConstantPixelSize`); if it does not multiply, `UiScaleMath` sets `referenceResolution` to 1920×1080 ÷ `ui_scale` instead; **U5** `Screen.safeArea` mapped to panel space pads the root correctly in windowed and exclusive-fullscreen modes; **U6** `text-overflow: ellipsis` on single-line HUD fields and two-line wrap with a max height on panel text; `TextElement.MeasureTextSize` (or a layout pass) works in an EditMode/batch-mode test for the AC29 CI check, or a dev-player test is the fallback; **U7** a static font atlas for the shipped glyph set (English + pseudo-locale accents) never grows at runtime; **U8** element changes made in `LateUpdate` render the same frame (UI Toolkit's panel update runs after `ScriptRunBehaviourLateUpdate`), and a panel built once and shown by `display` draws its first frame in ≤ 2 ms; **U9** a `Painter2D` arc redrawn on `MarkDirtyRepaint` allocates 0 B after warm-up, or the ring falls back to pre-built segment elements; **U10** `[UxmlElement]` custom controls compile and load from UXML under IL2CPP `Minimal` stripping; **U11** the engine profiler markers that carry UI Toolkit's per-frame main-thread cost are named, so the 0.5 ms budget (ADR-0007) can include engine time, not only the project's `UI.*` markers; **U12** USS `filter: grayscale()` (or the colour-lerp fallback) for Run HUD R8's drain, shared with ADR-0012; **U13** the panel draws as a screen overlay after URP's camera with no camera stack, and the world-dim element covers the 3D view at the configured opacity. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (Accepted) — Presentation never writes; requests go to the host. ADR-0002 (Accepted) — player settings (UI scale, reduce motion, locale, solid backing) may use the preferences store, never the save. ADR-0004 (Accepted) — assemblies (`StarHaul.Core` engine-free, `StarHaul.Data` display data, `StarHaul.Presentation`), `StrictJsonReader`, `DisplayTable`, `tuning.home_hud`/`tuning.run_hud` records, catalog revisions. ADR-0005 (Accepted) — frame pipeline P1–P8; Presentation and the HUD run after it in MonoBehaviour `Update`/`LateUpdate`; P1's real-time `frame_dt_s`. ADR-0006 (Accepted) — the snapshot is the only read path, the `UI` map's content and gating, `IInteractArbiter.TryGetWinner`, `IInputBindings.BindingDisplayName`, the busy flag; it hands Navigate repeat to this ADR. ADR-0007 (Accepted) — 0.5 ms per frame home and run UI, ≤ 2 ms panel first frame, 0 B GC per frame (binding). ADR-0014 (Accepted) — `PublishedStateMirror` is the only source of game state for views; change lists stamped with model revision, continuous values stamped with tick index, full-state resync. |
| **Enables** | ADR-0012 (Accepted) — Run HUD R8's death drain and low-health edges: the HUD side (HUD clock, the drain applied to the panel) is fixed here, the post weight and sync are ADR-0012's. ADR-0010 (Accepted) — target rims are world rendering, not UI (Decision 9). The Menus & Settings and Accessibility & Options GDDs (Vertical Slice / Alpha), which build on this panel frame, focus graph and settings hooks. |
| **Blocks** | The first HUD story (Milestone A) and every story with a screen: Home HUD layout, forecast block and preview line, interaction prompt and feedback line, notice cards and statements, the build bar, the four home panels and the unpacking sequence, the Run HUD, the Run Pack panel, the death screen, the pause menu and the failed-save dialog. They stay Blocked until this ADR is Accepted. |
| **Ordering Note** | U1–U3 run before acceptance (results in `docs/engine-reference/unity/modules/ui.md`); U4–U13 before the first HUD story. **Partial amendment of ADR-0006 Decision 1** (the UI-map exception; its text sits in ADR-0006 §2, "the UI map (Point, Navigate, Click, Confirm, Alternate Click), which the UI module reads directly", and the matching Implementation Guideline): on acceptance of this ADR the UI module reads **pointer actions only** — `Point`, `Click` and a new pointer-only `AlternateClickPointer` (right mouse) — and Navigate, Confirm, Quick Move and keyboard Alternate Click (G) are read from Input's snapshot like every other action, so the snapshot must carry the `UI` map's actions (ADR-0006 §2 "polls every action"). ADR-0006 carries a dated note under its Status saying so, taking effect when this ADR is accepted; its decision text is otherwise unchanged. **ADR-0006 Verification 7 is closed here**: its three questions (a project UI map drives runtime UI Toolkit; Navigate repeat off on the UI side; a gamepad reaches no UI) are answered by Decision 4 and verified by U1, so the Input spike does not test them. GDD wording to sync (not player-facing; both applied 2026-12-01): Input R1 ("UI actions go to the engine's UI module" becomes "pointer actions go to the UI module; Navigate and Confirm reach panels through Input's snapshot"); Storms R5 ("`Preview()` also returns a second form of the line" becomes "`Preview()` returns ordered preview items; Home HUD & Panels' templates draw the line form and the HUD form"). |

## Context

### Problem Statement
`architecture.md` schedules ADR-0009 "before the first HUD story (Milestone A)" (Required ADRs row 9). The 2026-12-01 review lists 20 gaps and 7 partials that wait on it, including one Core gap (TR-pack-010) and one Foundation partial (TR-input-002). The GDDs fix the HUDs' behaviour in detail but leave the mechanism open: Home HUD OQ13 asks for focus graphs, navigation events, text overflow, safe area, `PanelSettings` scale and allocation-free text to be verified and decided; Input OQ15 leaves "the UI input module given this project's UI map with Navigate repeat off" to the ADR; ADR-0006 hands Navigate repeat to this ADR explicitly; Home HUD UI Requirements ask for localisation tables with plurals and a pseudo-loc CI check; and a 0-byte-per-frame AC (Home HUD AC28) is binding. Without one decision, each screen would pick its own binding style, focus handling and text path, and the zero-GC AC would be unprovable.

### Constraints
- **ADR-0001 / ADR-0014:** views read only the `PublishedStateMirror`, on the host too; Presentation never writes; a button sends a request through the owning system's Presentation code and nothing changes until the change list returns.
- **ADR-0005:** the pipeline (input snapshot P2, targeting P5, publish P8) runs at the head of `Update`; views and the HUD run after it in MonoBehaviour `Update`/`LateUpdate`.
- **ADR-0006:** no code outside Input reads a device, an `InputAction` or a callback; the `UI` map (Point, Navigate, Click, Confirm, Alternate Click, Quick Move; no cancel action) is enabled only in Panel, Run Pack and Menu; keyboard and mouse only; the HUD prompt reads `TryGetWinner`.
- **ADR-0007:** home UI ≤ 0.5 ms per frame with a panel open, ≤ 2 ms on a panel's first frame; run UI ≤ 0.5 ms with the pack panel open in the Deep; **0 B GC on any frame where no displayed text changes (binding; reworded 2026-12-01 after U3, Decision 6)**; measured on the reference machine in a development player, never in the Editor.
- **ADR-0004:** `StarHaul.Core` and `StarHaul.Simulation` are engine-free; display data is `DisplayTable` ScriptableObjects in `StarHaul.Data`; Addressables are not on the manifest and not needed for MVP content.
- **Home HUD:** UI Toolkit for all screen-space UI; screen-space only in the MVP (no world-space panels); the world dim is one full-screen UI element, not a post step or a second camera (decision 7, 2026-11-29); F1 text size with a 16 px floor; panels built once; one HUD clock (R15.1).
- One hobby developer: the framework must be small, testable without a scene, and readable.

### Requirements
- All screen UI in UI Toolkit; one panel frame and focus model for every panel; the Run HUD reuses the Home HUD's components (TR-homehud-001/006/012, TR-runhud-002).
- Views of published state that redraw on change, resync on a revision gap, and allocate 0 B in a frame without a change (TR-homehud-002/003, TR-runhud-001).
- UI input through Input: pointer to the UI, Navigate without repeat, latch respected, gamepad ignored (TR-input-002, TR-homehud-006).
- One HUD clock, a countdown on play time, timers stopping in Menu (TR-homehud-005, TR-runhud-004).
- UI scale via `PanelSettings`, safe area, 16 px floor, reduced motion (TR-homehud-007, TR-runhud-006).
- Localised whole-line templates with plurals, 30% room, pseudo-loc CI (TR-homehud-008, TR-gathering-012, TR-health-006).
- Live panels that close when their piece goes (TR-homehud-011, TR-stash-012, TR-crafting-008); panel modality by session state (TR-pack-010); panel drawn ≤ 0.15 s after Interact (TR-stash-008).
- Notice ranking with publish order kept (TR-runhud-003), busy cue and save status (TR-homehud-013), the unpacking overlay (TR-stash-005, TR-homehud-010), the two preview forms (TR-storms-009), the oxygen HUD half (TR-oxygen-005), the death screen (TR-runflow-008).

## Decision

### 1. One UI Toolkit panel, hosted by a DDOL `UiRoot`, with fixed layers
- **All screen-space UI is UI Toolkit.** UGUI is not used for any game screen (`com.unity.ugui` stays in the manifest only for `EventSystem`). IMGUI stays limited to ADR-0004's data error screen and the development tuning panel. **No world-space UI in the MVP.**
- **One `PanelSettings` asset** (`StarHaul/Assets/UI/StarHaulPanel.asset`) and **one `UIDocument`**, on a `UiRoot` object in the bootstrap scene, moved to `DontDestroyOnLoad` with the other bootstrap roots (ADR-0004 D2), so the UI survives every Single scene load (ADR-0014 D5). One panel means one layout, one event dispatch and one draw order; no cross-document `sortingOrder` rules.
- **Layers** are fixed children of the root, in draw order (later on top):

| # | Layer | Holds |
|---|---|---|
| L0 | `HudBase` | crosshair, prompt, feedback line, hotbar / build bar, pack box, hint strip, statements, toggle markers, Run HUD ring, chevrons |
| L1 | `WorldDim` | **the one** full-screen slate element at opacity `world_dim` (Home HUD R10.1). Shown in Panel; in Menu the **same element** is moved to L4 (just under the menu) by `PlaceBehind`, never duplicated |
| L2 | `HudAboveDim` | forecast block, notice cards / notice line, save status, busy cue (shown in Panel mode above the dim, Home HUD States table) |
| L3 | `Panels` | the shared panel frame and the panel bodies (stash, workbench, home pack, Repair; Run Pack; death screen) |
| L4 | `Overlay` | the unpacking sequence's flying ore and count-up |
| L5 | `Menu` | pause menu, failed-save dialog, later Menus & Settings and Accessibility & Options |

- **Built once.** Every component and every panel body is instantiated when `UiRoot` initialises (after catalog Ready, ADR-0004 D2) and hidden with `style.display = None`; opening a panel refills and shows it (Home HUD R15.4). The Home and Run layouts are two arrangements of the same components in L0/L2, switched on the session's place (At Home / In Run) when the scene load completes.

### 2. Presenters driven by the mirror's applied changes; no runtime data binding
- **Every view is a presenter** (plain C# class, `StarHaul.Presentation.UI`) that owns a component's elements and writes them. Presenters never compute a game value (Home HUD R2/R14, Run HUD R10): worth, preview, have counts, countdown target and health/oxygen shares come from the mirror or the display view.
- **One `HudDriver` MonoBehaviour** on `UiRoot` runs in `LateUpdate` (after ADR-0005's pipeline and every view's `Update`). Each frame, in this order:
  1. **Clock.** `HudClock.Advance(frame_dt_s, context, frozenReason)` (Decision 5).
  2. **Resync.** If the mirror reports a full state applied this frame (scene load, revision gap, join; ADR-0014 D4), every presenter runs `RefreshAll()` from the mirror's state; change dispatch is skipped for that frame because the full state already includes it.
  3. **Changes.** Otherwise the driver walks the mirror's change entries applied this frame **in publish order** and routes each by kind to the presenters registered for that kind (a fixed array indexed by change kind, built at initialisation; no LINQ, no per-frame lists). A catalog revision change re-reads display names, icons, tier marks and `tuning.home_hud`/`tuning.run_hud`, re-runs F1 and redraws (Home HUD R15.3).
  4. **Continuous values.** Presenters of continuous values (oxygen share, health share; ADR-0014 D4, stamped with tick index, latest wins) compare the new value's *displayed quantum* (ring segment, pixel of arc) with the last drawn one and write only on a change.
  5. **Per-frame elements** (the only ones that may write every frame, Home HUD R15.2): the interaction prompt (reads `IInteractArbiter.TryGetWinner`), fades (F3, F4), card and line slides, panel open/close animations, the unpacking show, chevrons, the death drain.
- **The mirror's read API this needs** (ADR-0014 names the mirror as "read API for Presentation" without listing its members; these are its consumer contract, not a change to ADR-0014's decision): `bool FullStateAppliedThisFrame`, `int AppliedChangeCount` with `ref readonly ChangeEntry GetAppliedChange(int i)` in publish order, `long ModelRevision`, `long CatalogRevision`, typed read-only views of each published model, and continuous values with their tick index. The mirror owns gap detection and buffering (ADR-0014 D4); presenters never ask for full state themselves.
- **No UI Toolkit runtime data binding** (`dataSource`, `DataBinding`) and no per-frame polling for layout. A button's action goes to the owning system's Presentation code (`IStashActions.Move`, `ICraftActions.Craft`, …), which builds the request; the panel shows the result only when the change list or refusal returns (Home HUD R2, Game Feel "same-frame feedback").

### 3. Shared components (Home HUD and Run HUD use one set)
- Components are custom elements declared with `[UxmlElement]` (U10), each with one presenter: `ForecastBlock` (normal and large variant for Run Flow's launch prompt, by USS class), `PreviewLine`, `InteractionPrompt`, `FeedbackLine`, `NoticeCards` (home) / `NoticeLine` (run; same queue type, Decision 7), `Statement`, `Hotbar`, `BuildBar`, `PackBox`, `HintStrip`, `SaveStatus`, `BusyCue`, `ToggleMarkers`, `PanelFrame`, `OxygenRing` (run), `HitChevrons` (run), `DigitStrip` (Decision 6).
- Home HUD & Panels **defines** them; Run HUD and Run Flow **place** them (Home HUD Interactions table; Run HUD R1, R5, R7). A run-only behaviour is a presenter option, not a fork of the component.
- Styling: one USS theme (`StarHaul/Assets/UI/Theme/`) with the art bible's tokens as USS variables (slate, cream, amber for worth only, magenta for warning/threat only, grey for statements and the drain). Three type sizes from `tuning.home_hud` `design_px` (labels 16, values 22, worth 32).

### 4. UI input: pointer through the UI module, keyboard UI actions through Input's snapshot, one focus graph per panel
- **Pointer path.** An `EventSystem` with an `InputSystemUIInputModule` lives on `UiRoot`. Its action references are the `StarHaulControls` asset's **pointer actions only**: `Point` (cursor position), `Click` (left mouse) and a pointer-only `AlternateClickPointer` (right mouse). Its `move`, `submit`, `cancel`, `scrollWheel`, `middleClick` and tracked-device references are **left unassigned**. The module's actions come only from the project asset, which has keyboard-and-mouse bindings only, so a gamepad drives no UI (Input R10). The `UI` map is enabled and disabled by Input by context (ADR-0006 §3); when it is disabled the module receives nothing.
- **Keyboard path.** `Navigate`, `Confirm`, `QuickMove` and the keyboard binding of `AlternateClick` (G in Panel) are read **from Input's snapshot** (`Pressed`, `Axis2`), never from the module. Input's snapshot already applies the latch (a Navigate or Confirm held when a panel opens does nothing until released and pressed again, Input R1/R5) and delivers each press once (Input never repeats a press, Input R2).
- **What the latch covers.** Only the snapshot-read actions go through Input's latch. **`Click` (and `AlternateClickPointer`) on the UI module is not latched**: a mouse button held when a panel opens produces no `ClickEvent` (a click needs a down and an up on the same element, and the down happened before the panel existed), so the case the latch exists for does not arise; a fresh click acts at once.
- **Amends ADR-0006 in part.** ADR-0006's UI-map exception (its §2: "Point, Navigate, Click, Confirm, Alternate Click … the UI module reads directly"; the TD review cites it as Decision 1) is narrowed to **Point, Click and `AlternateClickPointer`**; `AlternateClickPointer` is a new action in the `UI` map (right mouse only), separate from `AlternateClick` (G), one action for the player and two in the asset. This takes effect when this ADR is accepted (ADR-0006's Status note) and closes ADR-0006 Verification 7 (Ordering Note).
- **Navigate repeat (ADR-0006 hand-over) is off by construction.** Navigate never reaches the UI module, so `moveRepeatDelay`/`moveRepeatRate` have nothing to repeat and are left at their defaults; UI Toolkit's own navigation never runs because no navigation event is sent to the panel. One arrow press moves focus one step; holding it 60 frames moves it once (Input AC36).
- **Keeping OS keys out of the panel (U1, spike 2026-12-01).** Real OS key presses still reach the panel through `PanelEventHandler` (from IMGUI events, not the module), so two guards are **required**:
  - **`EventSystem.sendNavigationEvents = false`** on `UiRoot`'s `EventSystem`. Verified by U1 to remove the Tab → `NavigationMoveEvent(Next)` that otherwise moves engine focus to any `tabIndex >= 0` element; it gates nothing the design needs (the module has no move/submit/cancel).
  - **A root KeyDown/KeyUp swallow:** `PanelHost` registers `KeyDownEvent` and `KeyUpEvent` callbacks with `TrickleDown.TrickleDown` on the **panel root** (`UiRoot`'s root `VisualElement`) and stops propagation, so every key still delivered as `KeyDownEvent`/`KeyUpEvent` to the focused element dies at the root and no element (a `TextField`, a `Button`'s Enter/Space handling) acts on a key. Not exercised by the spike: **it must be verified at the first HUD story** (OS Tab, arrows, Enter, Space, Escape to a focused element produce no element reaction and no focus change).
- **`FocusGraph` (pure C#, one instance per open panel, `StarHaul.Presentation.UI`).** It holds the panel's column-and-row graph (drawn per panel in its UX spec, Home HUD R10.3) as data: nodes with up/down/left/right neighbours, column and tab membership, and an enabled/focusable flag per node. It is the **only** Navigate handler (Home HUD R10.3, TR-homehud-006):
  - `Step(direction)`: moves within a column, across columns at the edges, and in the stacked layout (UI scale 2.0 at 1280×720) across tabs at the edges exactly as across columns (R10.3, AC37).
  - Nodes flagged *non-focusable* (a disabled Repair button) are skipped and never take focus; nodes flagged *focusable-greyed* (Stash's greyed Unpack, which announces its reason) take focus and route Confirm to the owner's "show reason" handler (Stash R5 table).
  - When the focused slot empties, focus stays on that position; when a row list shrinks below it, focus moves to its last row (R10.3).
  - Initial focus is the owner's choice (Stash: Unpack when the pack holds ore or materials) or the first focusable node.
  - The engine element mirrors the graph's focus with `Focus()` for `:focus` styling (U2); elements are `focusable` with `tabIndex = -1` so no engine navigation moves them.
- **Pointer events move focus only on real movement or a click** (R10.3, AC37): the panel's `PointerMoveEvent` handler moves focus to the hovered node only when `deltaPosition` is non-zero (U2); `PointerDownEvent` moves focus to the pressed node. A resting pointer never takes focus back from the keyboard.
- **Activation.** `Confirm` (snapshot) acts on the focused node. `ClickEvent` (module) acts on the clicked node; if the snapshot reports `QuickMoveModifierHeld` it is a Quick Move instead (Input R2). `QuickMove` (snapshot, F) acts on the focused node. Alternate Click acts on the right-clicked node (pointer) or on the focused node (G, snapshot). Every activation calls the owner's handler; the panel never decides a game rule.
- **Back and the close-only actions** (Pause / Back; Interact and Open Pack in Panel, Input R4) are read from the snapshot by `PanelHost` and close the panel without a request (R10.4). Back during the open animation closes it (Game Feel).
- **Statements and the death screen** read their dismiss presses (Confirm, Interact, Back; Run Flow R7: Confirm, Interact, Click) from the snapshot as **dismiss-only readers**, which ADR-0006 §6 allows; the press still does its own action (Home HUD R8).

### 5. One HUD clock
- `HudClock` (pure C#) advances by ADR-0005 P1's real-time `frame_dt_s` (unscaled, from `Time.realtimeSinceStartupAsDouble`; the engine time scale is never read) and is **suspended** while Input's context is Menu or Session & Authority's frozen reason is Paused (Home HUD R15.1; Run HUD R4 "stop with it in Menu").
- **Every HUD timer runs on it:** F2 message and card times, F3/F4 fades, F6 statements, `statement_min_read_s`, `busy_show_s`, `repeat_merge_s`, notice staleness, the unpacking show, panel open/close animations, chevrons (`hit_cue_s`), the death drain.
- **Animations are code-driven from the HUD clock**, writing `style.opacity`, `style.translate` and `style.scale`. **USS transitions and the engine's element animation scheduler are not used for timed behaviour**: they run on engine time and would not stop under the pause menu.
- **The countdown is on play time** (F5), read from the mirror (`nextStormAtMs`, `playTimeMs`); it redraws only when F5's `s` changes, from a string table of every `m:ss` value from 1 s to `interval_max_s` plus "Due", built once per catalog revision (R15.2). Run HUD's "Passed" form is a separate string.
- **Death screen times are in ticks** (Run Flow R7): the screen reads the Died event's tick and the mirror's latest tick index; `death_screen_min_s` gates when a dismiss press is accepted on screen, and the request it sends is judged by Run Flow on the host (min/max in ticks, so they stop while paused). Quit from the pause menu on the death screen first sends that same end-of-run request, then follows S&A's quit path (Run Flow R7, cross-GDD S2).

### 6. Zero GC per frame: the allocation rule and how text changes
- **The rule** (TR-homehud-003, ADR-0007; revised 2026-12-01 after U3, under the designer's standing approval): **0 B on any frame where no displayed text changes; a frame that changes text may allocate only through UI Toolkit's text regeneration, and number and text updates are throttled to when the displayed value changes** (no label changes every frame; a timer updates at its displayed resolution, e.g. the countdown once per displayed second). UI code itself allocates only at a change (a change list, catalog revision, settings, locale or binding change, or a player UI action), bounded (one string per shown message, never per frame). Why: U3 measured idle frames and same-string sets at 0 B and a realistic HUD at 0 B in Mono, but 384 B on 1 of 299 frames in IL2CPP, and every label changing every frame up to 21,024 B on 24 of 299 frames, all inside the engine's text regeneration, which script cannot avoid. This changes the wording of Home HUD & Panels AC28 / R15.2 and Run HUD's 0 B rule (synced 2026-12-01) and ADR-0007's UI row (dated note).
- **Pre-built strings** for everything that changes often without new content: the countdown table (Decision 5), prompt lines per (verb, binding display name) rebuilt only when bindings or the catalog change, the hint strip per (context, equipped tool), the busy cue, save status words.
- **`DigitStrip`** draws every number that changes often (worth, at risk, fill, the count-up and its "+N", have/need counts) as fixed-width cells, each a `Label` whose text is one of ten cached one-character strings plus a cached group separator. Updating a number writes cells only, so it allocates nothing and its digits never jitter (Home HUD Game Feel "stable anchors"). "999,999+" is the strip's overflow form (Home HUD edge case).
- **Messages** (feedback line, notices, statements, panel message lines) are formatted once when raised, through one reusable `StringBuilder` per formatter, into one string each.
- **No LINQ, closures, boxing, `string.Format`, interpolation or `ToString()` on per-frame paths**; callbacks are registered once at build time. A per-frame element (prompt, fades, slides) writes structs and cached strings only.
- **Proof** (Home HUD AC28): a PlayMode test in a development player with a fake mirror holds a panel open for 300 frames with countdown ticks and reads `ProfilerRecorder` "GC Allocated In Frame" (the value read in frame N+1 covers frame N, including UI Toolkit's update and render): **0 B on every frame where no displayed text changed**; a frame that changed text may be non-zero only when no UI-code allocation is attributable (UI code's own per-frame paths are checked separately for 0 B), and no label is written with a new string more than once per change of its displayed value (U3).

### 7. Notices, statements, busy cue and save status
- **`NoticeQueue`** (pure C#, one type for both HUDs): the home form (Home HUD R7: at most `notice_queue_max` waiting, drop the oldest waiting, never the showing one; "Storm on the way" to the front; held while the unpacking show plays) and the run form (Run HUD R4/F4: rank 1–3, a higher rank replaces the showing one at once, one queue ordered by rank then arrival, staleness for ranks 2–3). **Arrival order is the order of entries in the mirror's change list**, so notices raised in the same tick keep their publish order (TR-runhud-003).
- **`StatementQueue`** (pure C#): Home HUD R8 (waiting while a panel, Frozen or the unpacking show hides it; kind order; `statement_hud_lines` with "+n more · in your pack"; timer held while hidden; last of each kind kept for the home pack panel).
- **Busy cue:** shown when the snapshot's `BusyRaisedThisFrame` is set; a new busy event restarts `busy_show_s`; never stacks (Home HUD R13, Run HUD R9).
- **Save status:** "Saving…" and "Unsaved changes" from S&A's published save state (S&A F5); the failed-save dialog (Retry, Keep playing, Quit; S&A wording, synced 2026-12-01) is drawn in L5 and raises the Menu context flag Input reads (ADR-0006 §3) (TR-homehud-013).

### 8. Panels: one host, one frame, modality by session state, live and closing
- **`PanelHost`** opens one panel at a time (R10.1) **in the frame the owner's acceptance arrives** (the result for the owner's open request, or Open Pack locally for the pack panel), refills it from the mirror and shows it. In solo the request, acceptance and publish happen in one pipeline run (ADR-0005 P5→P8; ADR-0014 D3), and the HUD shows it in `LateUpdate` of the **same frame**; with the 0.12 s open animation this meets Stash AC51's 0.15 s (TR-stash-008), measured in a development player.
- **Modality (TR-pack-010, Pack R9):** each open has a modality decided from the published session state: **at home** (At Home) every panel is **modal** (world dim shown, hotbar/pack box/crosshair hidden, Presentation context flag "panel open" → Input's Panel context, cursor freed); **on a run** (In Run) the Run Pack panel is **not modal** (no dim, lower half, ring and forecast visible, flag "run pack open" → Input's Run Pack context). PanelHost publishes these flags to Input; it never sets a context itself.
- **Live (R10.5, R12; TR-homehud-011, TR-stash-012, TR-crafting-008):** the open panel's presenter receives every change entry touching its container or piece and redraws in that frame. If the change removes the panel's piece (stash piece fell, workbench fell), `PanelHost` closes the panel and raises the owner's notice ("The stash was lost in the storm", "The workbench was destroyed in the storm"); an emptied stash's panel stays open. Walking out of reach never closes a panel (Crafting).
- **Frozen** closes any open panel (Home HUD States table); a statement due meanwhile waits.
- **Unpacking overlay (TR-stash-005, TR-homehud-010).** `UnpackShow` (pure C#) runs Stash F2's time on the HUD clock when Stash accepts Unpack and the move changed something; it is presentation only (the model already changed) and **never skipped**. At its start it records the set of Panel button actions **held** in the snapshot; an action in that set counts only after the snapshot reports it released. While any other Panel button action except Back and the close-only actions is held, the show runs `unpack_fast_mult` times faster. Every press during the show is consumed by it and never reaches the panel's focus graph or owner. Back or a close-only action closes the panel and ends the show at once; a change list that removes or empties the stash ends it and redraws. The forecast block stays, dimmed; notices hold.

### 9. Scope lines: what is UI and what is not
- **UI (this ADR):** every screen-space element above, the panel frame, the death screen's text, the pause menu, dialogs, and the HUD side of the death drain (the panel greyed on the HUD clock from the frame Died arrives).
- **Not UI:** the cream rim on an Interact target (home: ADR-0010; run: ADR-0012), the build ghost and ground outline (Building's views), the low-health post weight and the drain's world saturation (ADR-0012), world markers (Home HUD OQ11). The Remove hold ring is UI (centre of the screen, L0).
- **Menus & Settings, Accessibility & Options** (Vertical Slice / Alpha) use this frame, focus graph and layers. Their settings reach the UI through `IUiSettings` (`UiScale` 1.0–2.0, `ReduceMotion`, `SolidHudBacking`, `Locale`), stored by Menus & Settings in the preferences store (ADR-0002), never the save.

### 10. Scale, safe area, text floor and reduced motion
- **F1 through `PanelSettings`** (TR-homehud-007): `scaleMode = ScaleWithScreenSize`, `referenceResolution = 1920×1080`, matched on height, so one panel unit is `screen_h / 1080` pixels; `PanelSettings.scale = ui_scale` (U4). USS sizes are `design_px` values, so rendered text is `design_px × ui_scale × screen_h / 1080` (F1). `UiScaleMath.TextPx` implements F1 in pure C# for AC21; the 16 px floor is the existing CI check on `design_px` (F1).
- **Safe area** (TR-homehud-007, TR-runhud-006): a `SafeAreaRoot` element pads L0–L5 to `Screen.safeArea` converted to panel space, re-applied on resolution or window change (U5). On Windows this is normally the whole window; the rule exists for windowed edge cases and later platforms.
- **Stacked layout:** a panel whose columns do not fit side by side at the current scale switches to tabs (R10.3); the switch is computed from the panel's resolved width when it opens and on resize.
- **Reduced motion** (Home HUD AC30, Run HUD AC13): a root USS class `reduce-motion` and a flag read by every animation presenter; slides, scales, pulses and the camera-kick hook become instant state changes; every state still shows.
- **Solid HUD backing** (Accessibility & Options) is a root USS class that makes the slate backings opaque.

### 11. Text and localisation: project string tables, whole-line templates, CLDR plurals
- **Tables** (TR-homehud-008, TR-gathering-012): UTF-8 JSON files `StarHaul/Assets/Data/Strings/<locale>/<owner>.json`, one per owning system, read through ADR-0004's `StrictJsonReader` (exact text, line/column errors) from `TextAsset`s listed in a `StringAssetList` asset (`StarHaul.Data`, generated like `DataAssetList`). Strings are display data: not rules, not fingerprinted, not validated by GD&T R9.
- **Entry shape:** a key maps to either a string or an object of **CLDR plural categories** (`zero`, `one`, `two`, `few`, `many`, `other`; `other` required) selected by a named count argument. Placeholders are named (`{p}`, `{item}`, `{worth}`); a placeholder may select a plural form of an item name (`{item:p}` takes the name's form for count `p`). Every line is **one whole-line template** (Gathering R5): no concatenation of fragments, no suffix added to another line.
- **Item and piece names:** entries `name.<definitionId>` with plural forms. `DisplayTable`'s name fields (ADR-0004 D1) are the English source text; the CI string check fails if a definition shown in the UI has no `name.<id>` entry in a shipped table.
- **Formatter** (`TextTable`, `PluralRules`, `TemplateFormatter`, pure C#) lives in a new engine-free Presentation-side assembly **`StarHaul.Presentation.Text`** (`noEngineReferences: true`; references `StarHaul.Core` for `StrictJsonReader`; referenced by `StarHaul.Presentation`, `StarHaul.Data.Editor`'s CI string check and the test assemblies, and **never by `StarHaul.Core`, `StarHaul.Simulation` or `StarHaul.Authority`**), so Simulation cannot reach locale code; ADR-0004 D4's IL architecture test gains that reference rule. It is not in `StarHaul.Core`, which Simulation references. Plural rules are hand-written CLDR cardinal rules for each shipped locale (English: `one` if n = 1, else `other`); a missing key returns the key's fallback and logs once (Run Flow R7's "Killed" fallback for death causes, TR-health-006). Numbers are grouped by the **game's** locale from table entries (`number.group_separator`, `number.group_size`), not the operating system's culture; the countdown is digits only.
- **Death strings** (TR-health-006, Run Flow R7): `death.<causeKind>` and `death.<causeKind>.<sourceDefinitionId>` keys; a CI check requires an entry for every MVP cause and source.
- **Preview forms** (TR-storms-009): Storms' `Preview()` publishes ordered preview items (kind, count, piece kind, stash location id, worth; severity order: stashes lost, pieces that fall, stashes emptied, pieces damaged). Presentation draws **two forms** from them with two template sets: the **line form** with worth (launch prompt, Next storm detail) and the **HUD form** without worth, naming each stash by where it stands. The HUD form's shortening ("· +n more") adds items in order while the line fits its field (measured at change time, U6), so a cut never hides the worst.
- **Room and overflow:** every field is sized for the English text +30%; single-line HUD fields end in "…" beyond that, panel text wraps to two lines (AC29, U6).
- **Pseudo-locale `qps`** is generated by an editor transform (accented letters, +30% and +40% padding, bracketed) and is never shipped. **CI string check** (`StarHaul.Data.Editor`, AC29): every key present in every shipped table, placeholder sets equal across locales, plural categories complete for each locale's rule, and at 1080p scale 1 no field overflows at +30%.
- **Fonts:** one font asset with a static atlas covering the shipped glyph set and the pseudo-locale (U7); the typeface is open (Home HUD OQ5).

### Choices taken under standing approval (recommended option each time)
These seven are **technical choices** (the TD review sorted them so): the technical director's review stands for them and they need no designer answer. Choice 7's Storms R5 wording sync (Ordering Note) was applied 2026-12-01.

1. **UI Toolkit for every game screen**, one panel, one DDOL `UiRoot` (over UGUI, or a UIDocument per screen).
2. **Hand-written presenters driven by the mirror's applied changes in `LateUpdate`** (over UI Toolkit runtime data binding; Alternative 2).
3. **Pointer actions through `InputSystemUIInputModule`; keyboard UI actions through Input's snapshot into a pure C# focus graph** (over sending Navigate to UI Toolkit and suppressing its built-in navigation; Alternative 3). This settles ADR-0006's Navigate-repeat hand-over: Navigate never reaches the module.
4. **Code-driven animations on the HUD clock** (over USS transitions).
5. **Project string tables in JSON with CLDR plural categories** (over the Unity Localization package; Alternative 4).
6. **`DigitStrip` cached-glyph numbers** for the zero-GC rule and fixed-width digits.
7. **Storms' `Preview()` publishes items; Presentation draws both forms** (localised text stays in Presentation; Simulation stays engine- and locale-free). *GDD sync: Storms R5 wording (Ordering Note), applied 2026-12-01.*

### Design choices (confirmed by the designer 2026-12-01)
These four are **designer choices** (TD review 2026-12-01). A also sets MVP scope (which languages ship). **All four were confirmed by the designer 2026-12-01 as recommended**, and their GDD syncs applied the same day. B no longer blocks the death-screen story: Input R4 has the Death screen row (2026-12-01).

| # | Choice | Recommended (built to) | Player-facing effect | GDD to sync |
|---|---|---|---|---|
| A | **Shipped languages in the MVP** — *Confirmed by the designer 2026-12-01* | English only; pseudo-locale `qps` for CI; tables ready for more | The game ships in English; the 30% room and plural rules are tested, so a language can be added without code | Home HUD UI Requirements (Localisation) or the game brief |
| B | **The death screen's Input context** — *Confirmed by the designer 2026-12-01* | A row in Input R4 for the death screen: Confirm, Interact and Click live as dismiss presses; Pause / Back opens the pause menu (Run Flow R7); every other action dead; cursor free | Matches Run Flow R7; without a row, Click is not live (the `UI` map is enabled only in Panel, Run Pack and Menu) | Input R4 (context table), Run Flow R7 |
| C | **Numbers grouped by the game's language, not the Windows region** — *Confirmed by the designer 2026-12-01* | Game's language (table entries) | A German Windows with the game in English shows "1,250", not "1.250" | Home HUD UI Requirements ("numbers grouped by locale") |
| D | **HUD preview shortening by fit, not a fixed item count** — *Confirmed by the designer 2026-12-01* | Items added in severity order while the line fits its field, then "· +n more" | At UI scale 2.0 or in a longer language fewer items show before "+n more"; the worst is always shown | Home HUD R3 / Storms R5 ("Home HUD owns the shortening") |

### Architecture Diagram

```
 Frame N (every peer)
 ┌ Update head: StarHaulFrame (ADR-0005) ───────────────────────────────────────┐
 │ P1 FrameClock (frame_dt_s) · P2 Input snapshot (latch, UI map gated)          │
 │ P5 Targeting → IInteractArbiter winner · P6 Drain · P7 Ticks                  │
 │ P8 Publish → SessionLink → PublishedStateMirror (host fed locally, ADR-0014)  │
 └───────────────────────────────────────────────────────────────────────────────┘
 Update: EventSystem / InputSystemUIInputModule (pointer actions only)
          └─ PointerMove(Δ≠0)/PointerDown → FocusGraph.FocusNode · ClickEvent → owner
 LateUpdate: HudDriver
   1 HudClock.Advance(frame_dt_s)   [suspended: Menu | Paused]
   2 mirror.FullStateAppliedThisFrame ? presenters.RefreshAll()
   3 : for each applied change (publish order) → presenters[kind]  → NoticeQueue,
        StatementQueue, PanelHost (live / close on piece removed), DigitStrips …
   4 continuous values → redraw on displayed-quantum change
   5 per-frame: prompt ← arbiter.TryGetWinner · fades · slides · UnpackShow ·
        FocusGraph.Step(snapshot.Navigate) · Confirm/QuickMove/G ← snapshot
        PanelHost: Back / close-only ← snapshot
 UI Toolkit panel update + render (one PanelSettings, screen overlay over URP)
   L0 HudBase · L1 WorldDim · L2 HudAboveDim · L3 Panels · L4 Overlay · L5 Menu
 Owner actions → owner's Presentation code → Request (ADR-0001) → host → change list
```

### Key Interfaces
Names are provisional until the first HUD story; the shapes are the contract.

```csharp
namespace StarHaul.Presentation.UI {

public interface IHudClock {                       // R15.1: real time, suspended in Menu/Paused
    double Now { get; }                            // seconds on the HUD clock
    bool Suspended { get; }
    void Advance(double frameDtS, InputContext ctx, FrozenReason frozen);
}

public interface IPresenter {                      // one per component; pure C# where possible
    void Build(VisualElement root);                // once, at UiRoot init (elements hidden)
    void RefreshAll(in MirrorView mirror);         // full state applied (scene load, gap, join)
    void OnChange(in ChangeEntry change, in MirrorView mirror);   // registered kinds only
    void Tick(IHudClock clock);                    // per-frame elements only; 0 B
}

public enum PanelModality : byte { Modal, NonModal }   // home panels / Run Pack (Pack R9)

public interface IPanelHost {
    bool IsOpen { get; }
    PanelId Open { get; }
    void OpenPanel(PanelId panel, int targetId);   // in the frame the owner accepts
    void Close(PanelCloseReason reason);           // Back, close-only, Frozen, PieceRemoved
}

public interface IFocusGraph {                     // the only Navigate handler (R10.3)
    int Focused { get; }
    void Load(in FocusGraphData graph, int initialNode);
    void Step(NavDirection d);                     // from the snapshot's fresh Navigate press
    void FocusNode(int node);                      // pointer moved (Δ≠0) or pressed
    void SetNodeState(int node, NodeState s);      // Focusable | FocusableGreyed | NonFocusable
}

public interface INoticeQueue {                    // home (R7) and run (R4/F4) forms
    void Raise(NoticeId id, int rank, long arrivalSeq);   // arrivalSeq = change-list order
    void Tick(IHudClock clock, bool hold);         // hold: unpacking show playing
    bool TryGetShowing(out NoticeId id);
}

public interface IUiSettings {                     // Menus & Settings / Accessibility own the screens
    float UiScale { get; }                         // 1.0–2.0 → PanelSettings.scale
    bool ReduceMotion { get; }
    bool SolidHudBacking { get; }
    LocaleId Locale { get; }
}
}

namespace StarHaul.Presentation.Text {             // assembly StarHaul.Presentation.Text: engine-free, EditMode-tested, unreachable from Simulation
public interface ITextTable {
    bool TryGet(TextKey key, out TextEntry entry); // string or plural-category set
}
public interface IPluralRules { PluralCategory Select(long n); }   // per locale (CLDR cardinal)
public interface ITemplateFormatter {
    // Formats one whole-line template into the caller's builder; allocation only on ToString by the caller.
    void Format(TextKey key, in TemplateArgs args, System.Text.StringBuilder into);
}
}
```
Invariant: `IPresenter.Tick` and every call reached from `HudDriver.LateUpdate` in a frame with no change allocates 0 bytes. Presenters never call a Simulation mutator (ADR-0004 D4's IL architecture test covers `StarHaul.Presentation`).

### Implementation Guidelines
- Every game screen **must** be UI Toolkit in the one `UiRoot` panel; UGUI **must never** be used for a game screen; IMGUI **must** stay limited to ADR-0004's data error screen and DevTools. No world-space UI in the MVP.
- Views **must** read game state only from the `PublishedStateMirror` and the display view; they **must never** compute a game value, write state, or send a request except through the owning system's Presentation code (ADR-0001).
- Redraws **must** be driven by the mirror's applied changes, a catalog revision, a settings or binding change, or a per-frame element listed in Decision 2 step 5; UI Toolkit runtime data binding **must not** be used.
- A frame where no displayed text changes **must** allocate 0 bytes; a frame that changes text **may** allocate only through UI Toolkit's text regeneration; a label **must** be written with a new string only when its displayed value changes (timers at their displayed resolution). UI code **must** allocate nothing on per-frame paths: no LINQ, closures, boxing, `string.Format`, interpolation or `ToString()` on per-frame paths; changing numbers **must** use `DigitStrip`; the countdown **must** use the pre-built table.
- The `InputSystemUIInputModule` **must** be given pointer actions only (`Point`, `Click`, `AlternateClickPointer`); `move`, `submit` and `cancel` **must** stay unassigned. `EventSystem.sendNavigationEvents` **must** be `false`, and `PanelHost` **must** swallow `KeyDownEvent`/`KeyUpEvent` with a `TrickleDown` callback on the panel root (verified at the first HUD story). Navigate, Confirm, Quick Move and keyboard Alternate Click **must** be read from Input's snapshot. No code in the UI **may** read a device or an `InputAction`.
- Each open panel **must** have exactly one `FocusGraph`; no element **may** rely on UI Toolkit's built-in navigation; a resting pointer **must never** move focus.
- Every HUD timer and animation **must** run on `IHudClock`; USS transitions and the element animation scheduler **must not** be used for timed behaviour; `Time.deltaTime` and the time scale **must never** be read by UI code.
- Panels **must** be built once and shown with `display`; a panel **must** open in the frame the owner's acceptance arrives, redraw on every change touching it, and close (with the owner's notice) when its piece is removed.
- The text formatter **must** live in `StarHaul.Presentation.Text`; `StarHaul.Core`, `StarHaul.Simulation` and `StarHaul.Authority` **must never** reference it (IL architecture test).
- Every player-visible string **must** come from a string table through a whole-line template; text **must never** be concatenated from fragments; every field **must** leave 30% room.
- Notices raised from one change list **must** keep the change list's order.
- Tests **must** sit under `StarHaul/Assets/Tests/EditMode/` (clock, queues, focus graph, formatter, plural rules, F1–F6 maths, unpack show, panel host rules with a fake mirror) or `PlayMode/` (pointer routing, 0 B GC, open-within-0.15 s, overflow).

## Alternatives Considered

### Alternative 1: UGUI (Canvas) for the HUD, UI Toolkit later
- **Description**: Build the HUDs on Canvas with TextMeshPro, the engine's most documented runtime UI, and move to UI Toolkit later.
- **Pros**: Mature, widely documented; `EventSystem` navigation and `Selectable` are familiar.
- **Cons**: The engine reference and the GDDs name UI Toolkit as the runtime UI for new projects (`deprecated-apis.md`, Home HUD ui-programmer lens); a later migration would rebuild every screen; Canvas rebuilds on text changes add their own allocation and batching concerns.
- **Rejection Reason**: Home HUD's rule (TR-homehud-001) is UI Toolkit for all screen UI, and a second framework doubles the verification work.

### Alternative 2: UI Toolkit runtime data binding
- **Description**: Bind elements to view-model objects with `dataSource` and `DataBinding`, letting the engine track changes.
- **Pros**: Less hand-written code per element; standard Unity 6 pattern.
- **Cons**: Its per-frame change detection and allocation are unverified for 6.3 and outside the project's control; it does not see the mirror's revision stream or full-state resync; binding converters for plural templates and digit strips would be custom anyway.
- **Rejection Reason**: The binding 0-B AC and "redraw on change" are easier to prove with presenters that only write on a change the project can see.

### Alternative 3: Navigate through the UI module into UI Toolkit, with built-in navigation suppressed
- **Description**: Give the module the `UI` map's Navigate and Confirm; handle `NavigationMoveEvent` at each panel root, stop propagation, suppress UI Toolkit's default focus move and set `moveRepeatDelay`/`moveRepeatRate` to disable repeat.
- **Pros**: Matches Input R1's literal wording ("UI actions go to the engine's UI module").
- **Cons**: Input's latch does not apply to events the module reads directly, so a Navigate or Confirm held when a panel opens (the Confirm that started Unpack) would act; repeat would depend on module settings and on how Unity 6 suppresses default navigation (both unverified); the graph would be harder to test without a scene.
- **Rejection Reason**: Reading the keyboard UI actions from the snapshot gives the latch and "no repeat" by construction and keeps the focus graph pure C#; behaviour for the player is the same.

### Alternative 4: The Unity Localization package
- **Description**: String Table Collections, Smart Strings with plural formatting, and built-in pseudo-localisation.
- **Pros**: Translator tooling (CSV/XLIFF), pseudo-loc and plural rules included.
- **Cons**: Not in the manifest; it depends on Addressables, which the project does not use (architecture.md Can-defer list; GD&T forbids Addressables on the catalog path); its runtime lookups and Smart String formatting allocate; its version on 6.3 is unverified.
- **Rejection Reason**: The MVP needs a small string-table contract (architecture.md: "localisation pipeline details beyond the string-table contract" can defer); a JSON table with CLDR categories meets every GDD rule with no new package. It can be revisited when a second language is scheduled.

### Alternative 5: One UIDocument per screen with `sortingOrder`
- **Description**: Separate documents for the HUD, each panel and the menu, ordered by sorting order.
- **Pros**: Screens are independent assets.
- **Cons**: The world dim must sit between parts of the HUD (above the hotbar, below the forecast and notices) and move above the HUD in Menu; that needs one tree.
- **Rejection Reason**: Home HUD R10.1's dim ordering is one element in one tree.

## Consequences

### Positive
- One framework, one panel, one focus model and one text path for every screen, including later menus and settings.
- The 0-B AC is provable: allocation can only happen at a change the project sees.
- Input's latch, "no auto-repeat" and gamepad exclusion hold for UI by construction.
- Most rules (clock, queues, focus graph, formatter, plural rules, unpack show, F1–F6) are pure C# with EditMode tests and no scene.

### Negative
- More hand-written presenter code than data binding.
- A custom focus graph per panel must be authored (data from each UX spec).
- Project string tables mean the project owns translator tooling (export/import) when a second language arrives.
- Alternate Click's mouse binding must be a pointer-only action (`AlternateClickPointer`) separate from G in ADR-0006's `UI` map (one action for the player, two in the asset); this partly amends ADR-0006 (Ordering Note).
- One more assembly (`StarHaul.Presentation.Text`) to keep in the assembly list and the architecture test.
- Two GDD wording syncs (Input R1, Storms R5) and four design confirmations (A–D); all done 2026-12-01.

## Risks
- **U1 fails** (UI Toolkit receives navigation or keyboard events — Tab, arrows, Enter — through `PanelEventHandler` or InputForUI despite the `EventSystem` and the unassigned module references): mitigation — disable the InputForUI provider for runtime panels if 6.3 allows, or swallow `Navigation*Event` and `KeyDownEvent` at the root (trickle-down) as a second guard; the snapshot-driven graph is unchanged. *Spike 2026-12-01: PARTIAL — KeyDown/KeyUp and Tab navigation do arrive through `PanelEventHandler`; `sendNavigationEvents = false` (verified) and the root trickle-down KeyDown/KeyUp swallow are now required in Decision 4, the swallow to be verified at the first HUD story.*
- **U2 fails** (`Focus()` on a `tabIndex = -1` element needs the panel selected first, or does not show `:focus`): mitigation — `PanelHost` selects the panel in the `EventSystem` on open and after any click outside it; if `:focus` still does not apply, the presenter sets a `focused` USS class itself and `Focus()` is dropped. *Spike 2026-12-01: PASS — no mitigation needed; no `PanelHost` selection step.*
- **U3 fails** (`Label.text` with a cached string, or TextCore regeneration, allocates): mitigation — `DigitStrip` cells become pre-built image glyphs (background images per digit), and prompt text changes are limited to target changes (rare). The AC stays binding. *Spike 2026-12-01: U3 PARTIAL — same-string sets and idle frames 0 B, changing text allocates occasionally inside the engine (384 B on 1 of 299 frames, realistic HUD, IL2CPP); the rule and AC28 are revised (Decision 6). Not measured: whether a longer warm-up removes it, and the image-glyph `DigitStrip`; the glyph fallback stays available if a story's measurement exceeds the revised rule.*
- **U4 fails** (`PanelSettings.scale` does not multiply `ScaleWithScreenSize`): mitigation — F1 is applied through `referenceResolution` (1920×1080 ÷ `ui_scale`) instead; F1's maths and AC21 are unchanged.
- **U8** (changes in `LateUpdate` render a frame late): the panel open still meets 0.15 s at 60 fps (two frames is 33 ms); the prompt's "same frame" target (Home HUD R4) would move by one frame and is reported to the designer.
- **Font atlas growth** at runtime for unexpected glyphs: static atlas plus a CI glyph-coverage check over every shipped table.
- **Painter2D ring** cost or allocation: segment-element fallback (U9).
- **Measured fit for "+n more"** needs text measurement at change time; if U6 shows it is unavailable in EditMode, the CI check runs in a development player and the HUD uses a per-field character budget from the table.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| input.md | TR-input-002: UI actions via UI module only in Panel/Run Pack/Menu; custom UI map (R1, R2, R10) — UI-module half | Decision 4: module gets the project map's pointer actions only (keyboard-and-mouse, gamepad ignored); the map is gated by Input (ADR-0006 §3); keyboard UI actions come from the snapshot, so the latch applies; Navigate repeat off by construction (ADR-0006 hand-over) |
| pack.md | TR-pack-010: Pack states and panel modality by session state (R9) | Decision 8: modality from published session state — modal at home (dim, Panel context), non-modal Run Pack on a run (lower half, Run Pack context); flags to Input |
| gathering.md | TR-gathering-012: whole-line localised templates with plurals (R5) | Decision 11: one whole-line template per key with CLDR plural categories and `{item:p}` name forms; no concatenation |
| stash.md | TR-stash-005: unpacking sequence presentation-only; never skipped (R5, F2) | Decision 8 `UnpackShow`: runs on the HUD clock after the model changed, never skipped, held-to-run-fast, presses consumed, Back ends it |
| stash.md | TR-stash-008: panel drawn ≤ 0.15 s after Interact (AC51) | Decisions 1 and 8: panels built once; opened in the frame the acceptance arrives (same frame in solo); 0.12 s open animation; measured in a development player |
| stash.md | TR-stash-012: open panel redraws live; closes if piece removed | Decision 8 Live: change entries touching the panel redraw it; piece removal closes it with Stash's notice |
| crafting.md | TR-crafting-008: panel stays open, live states, closes on bench fall | Decision 8: live redraw; closes with "The workbench was destroyed in the storm"; walking away never closes it |
| storms.md | TR-storms-009: two preview forms, severity-sorted (R5) | Decision 11 Preview forms: `Preview()` publishes ordered items; line form (with worth) and HUD form (no worth, stash named by place) from two template sets; fit-based "+n more" keeps the worst |
| run-flow.md | TR-runflow-008: death screen 3–12 s in ticks; fresh press; quit raises outcome (R7) | Decision 5: screen times read from the Died tick and the mirror's tick index; dismiss presses from the snapshot (edges only, fresh by construction); host judges min/max in ticks; Quit sends the end-of-run first; context row is design choice B (confirmed by the designer 2026-12-01; Input R4 row added) |
| health-and-damage.md | TR-health-006: published signals and death strings table (R7) — strings/UI half | Decision 11 Death strings: `death.<kind>[.<source>]` keys, "Killed" fallback logged, CI coverage; HUD reads Damaged/Died/Low from the mirror (Decision 2) |
| oxygen.md | TR-oxygen-005: Low event every entry; published share and state (R3) — HUD half | Decision 2: each Low entry event in the change list re-raises the ring's warning; continuous share redrawn on displayed-quantum change |
| home-hud-and-panels.md | TR-homehud-001: all screen UI in UI Toolkit; world dim is one UI element | Decision 1: one UI Toolkit panel; `WorldDim` is one element (L1), moved under the menu in Menu |
| home-hud-and-panels.md | TR-homehud-002: pure view of published state; resync on revision gap (R2, R15.3) — UI framework half | Decision 2: presenters read only the mirror; full-state application triggers `RefreshAll`; the mirror owns gap detection (ADR-0014 D4) |
| home-hud-and-panels.md | TR-homehud-003: zero per-frame GC from home UI, binding (R15.2, AC28) — UI framework half | Decision 6: allocation only at a change; pre-built strings, `DigitStrip`, no LINQ/closures; PlayMode test with `ProfilerRecorder` (U3) |
| home-hud-and-panels.md | TR-homehud-005: one HUD clock on unscaled real time; countdown on play time (R15.1) | Decision 5: `HudClock` on P1's real-time dt, suspended in Menu/Paused; countdown from the mirror's play time via a pre-built table |
| home-hud-and-panels.md | TR-homehud-006: shared panel frame; custom focus graph; one Navigate handler (R10) | Decisions 3 and 4: one `PanelFrame`; `FocusGraph` per panel is the only Navigate handler; disabled vs greyed nodes; stacked tabs; resting pointer never takes focus |
| home-hud-and-panels.md | TR-homehud-007: UI scale via PanelSettings; safe area; 16 px floor (R1, F1) | Decision 10: `ScaleWithScreenSize` 1920×1080 matched on height × `PanelSettings.scale = ui_scale`; `SafeAreaRoot`; floor stays GD&T's CI check |
| home-hud-and-panels.md | TR-homehud-008: localisation tables, plurals, +30% room, pseudo-loc CI (AC27, AC29) | Decision 11: JSON string tables, CLDR plurals, `qps` pseudo-locale, CI string check at 1080p scale 1; ellipsis/two-line wrap |
| home-hud-and-panels.md | TR-homehud-010: unpacking overlay records held controls; consumes presses (R11) — overlay half | Decision 8 `UnpackShow`: records held Panel actions at start from the snapshot, counts them only after release, consumes every press (ADR-0006 D4 latch covers context changes) |
| home-hud-and-panels.md | TR-homehud-011: live redraw on storm-resolve change list; close on piece removal (R12) | Decision 8 Live; the storm show plays behind the dim; the aftermath statement waits (Decision 7) |
| home-hud-and-panels.md | TR-homehud-012: component set shared with Run HUD and launch prompt | Decision 3: one `[UxmlElement]` component set; Run HUD and Run Flow place them; large forecast variant by USS class |
| home-hud-and-panels.md | TR-homehud-013: busy cue and save status from S&A; failed-save dialog in Menu; reduce motion (R13) | Decisions 7 and 10: busy flag from the snapshot, restart not stack; save status from S&A's published state; dialog in L5 raising the Menu flag; `reduce-motion` class |
| run-hud.md | TR-runhud-001: views only; redraw on change (R10) — UI framework half | Decision 2 (same presenters and driver as home) |
| run-hud.md | TR-runhud-002: reuses Home HUD components | Decision 3 |
| run-hud.md | TR-runhud-003: one ranked notice line; same-tick events keep publish order (R4, F4) | Decision 7: `NoticeQueue` run form; arrival sequence = change-list order |
| run-hud.md | TR-runhud-004: timers on HUD clock; stop in Menu (R4) | Decision 5 |
| run-hud.md | TR-runhud-006: safe area; UI scale 2.0 at 1280×720; reduce motion (AC12–13) | Decision 10 |

Related, already covered by ADR-0007 and bound here: TR-homehud-004 and TR-runhud-007 (0.5 ms per frame; ≤ 2 ms first frame), measured with the project's `UI.Home`/`UI.Run` markers plus the engine's UI Toolkit markers (U11). Not covered here: TR-runhud-005 (chevron direction, low-health post weight, drain sync) is ADR-0012's; the HUD side of the drain uses Decision 5's clock.

## Performance Implications
- **CPU**: target ≤ 0.5 ms main thread per frame for home UI with a panel open and for run UI with the pack panel open (ADR-0007); ≤ 2 ms on a panel's first frame (built once). Per frame the driver walks only the frame's applied changes and the per-frame elements; idle frames touch the prompt, fades and the clock. Measured with `ProfilerMarker` `UI.Home` / `UI.Run` around `HudDriver.LateUpdate` plus UI Toolkit's engine markers (U11), on the reference machine in a development player.
- **Memory**: all panels and components resident (built once); the countdown table (up to `interval_max_s` strings: 4,200 at default, 10,800 at the knob maximum; a few hundred KB at most); string tables for the shipped locale; one static font atlas.
- **Load Time**: building the panel tree at `UiRoot` initialisation, inside the start-up load after catalog Ready; not measured yet, expected small against ADR-0007's 0.5 s catalog budget (reported separately).
- **Network**: none. The UI reads the mirror; requests go through the owners' Presentation code.

## Migration Plan
No UI code exists yet. The spike's IMGUI panel (V8) is spike code and is deleted with `StarHaul/Assets/Spikes/`. ADR-0004's data error screen stays IMGUI.

## Validation Criteria
- U1–U3 run 2026-12-01 (`docs/architecture/spikes/2026-12-01-ui-nav-spikes.md`: U2 PASS, U1 and U3 PARTIAL with findings folded into Decisions 4 and 6); acceptance waits only on the designer. U4–U13 and the U1 root KeyDown/KeyUp swallow before or at the first HUD story, recorded in `docs/engine-reference/unity/modules/ui.md`.
- EditMode: `HudClock` (Home HUD AC36: card 2 s and statement 6 s left resume after 30 s of pause menu; countdown unmoved); `NoticeQueue` (Run HUD AC15; same-tick order); `StatementQueue` (AC32, AC33); `FocusGraph` (AC37 stacked tabs; disabled skipped; greyed focusable; resting pointer); `UnpackShow` (held-at-start, fast while held, consumed presses, Back ends it); F1 (AC21); formatter and plural rules (Gathering R5 table); CI string check (AC29) and death-string coverage.
- PlayMode / development player: 0 B on every frame without a displayed-text change over 300 frames, text written only on value change (AC28 as revised 2026-12-01); OS Tab/arrows/Enter/Space/Escape to a focused element cause no element reaction or focus change (U1 swallow); panel drawn ≤ 0.15 s after Interact (Stash AC51); holding an arrow 60 frames in a panel moves focus once (Input AC36); a gamepad drives no UI; UI scale 2.0 at 1280×720 has no overlap (Run HUD AC12); reduced motion (Home HUD AC30, Run HUD AC13); the 0.5 ms budgets on the reference machine (ADR-0007).
- Retained screenshots of each screen in `production/qa/evidence/` per the coding standards.

## Related
- Depends on ADR-0001, ADR-0002, ADR-0004, ADR-0005, ADR-0006 (takes its Navigate-repeat hand-over; partly amends its UI-map exception to pointer actions only, on acceptance; closes its Verification 7), ADR-0007, ADR-0014.
- Shares the death drain with ADR-0012 (Accepted) and leaves target rims to ADR-0010 and ADR-0012 (Accepted).
- GDDs: `design/gdd/home-hud-and-panels.md`, `run-hud.md`, `input.md`, `pack.md`, `gathering.md`, `stash.md`, `crafting.md`, `storms.md`, `run-flow.md`, `health-and-damage.md`, `oxygen.md`. UX specs to come: `design/ux/hud.md`, `interaction-patterns.md`, `stash-panel.md`, `workbench-panel.md`, `home-pack-and-repair.md`, `build-mode.md`.
