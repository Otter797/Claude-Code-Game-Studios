# ADR-0006: Input and the Interact Arbiter — One Per-Frame Snapshot, Software Context Gating, and a Client-Side Arbiter Owned by Input

## Status
Accepted

> **Accepted 2026-11-30 by the designer** (`/architecture-decision accept ADR-0006`), after the technical director's review (APPROVE WITH CHANGES; changes applied in `cbe4ca7`). The designer confirmed design choices A, B and C below the same day; Gathering R2, Home HUD R4 and Pack R4 are synced.

> **Note 2026-12-01 (in effect: ADR-0009 Accepted 2026-12-01):** Decision 1 partly amended by ADR-0009: the UI module reads pointer actions only; `AlternateClickPointer` added. (The UI-map exception's wording in §2, §3 and the Implementation Guidelines was synced to ADR-0009 on 2026-12-05, designer approved.)

## Date
2026-11-30

## Last Verified
2026-11-30

## Decision Makers
Designer (project owner), under the designer's standing approval: at each design choice the recommended option was taken and is recorded below (Decision, "Choices taken under standing approval"). Drafted with Claude through `/architecture-decision` (normal authoring, `review_mode: full`, `docs.density: thorough`). The owner of the arbiter was named by the technical director at TD-ARCHITECTURE on 2026-11-30 (`architecture.md`, Document Status): **Input owns the arbiter**. Technical-director gate TD-ADR (step 5.6), 2026-11-30: **APPROVE WITH CHANGES**; the changes are applied in this revision (choices 5 and 7 and Decision 6's Pack margin consequence marked as design choices awaiting the designer's confirmation, with their GDD syncs; Navigate repeat moved out of the action map to ADR-0009; `HitColliderId`'s `EntityId` upgrade risk recorded). Acceptance is the designer's, and needs the three design confirmations below.

## Summary
Every gameplay system needs player input, and six systems (Gathering, Stash, Crafting, Pack pick-up, Run Flow and Tools & Gear's hammer rack) each claim the same Interact key for their own target, so the Input system's read path, its context gating, its binding storage and the owner of "which target gets this Interact press" must be fixed before epics. This ADR decides that Input (in `StarHaul.Presentation`) reads the Input System 1.20 actions once per frame into its own zero-allocation snapshot that is the only read path, gates actions by context in its own code rather than by enabling and disabling action maps, stores rebinds as engine binding overrides in the player settings, and owns a client-side `IInteractArbiter` that ranks offers by a written total order (tested in EditMode) and hands the press to the winner's owner, whose Presentation code turns it into an ordinary host-validated request.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, Input System package 1.20.1 (in `StarHaul/Packages/manifest.json`) |
| **Domain** | Input |
| **Layer** | Foundation (Input is a Foundation system in `architecture.md`'s layer map and Module Ownership; its code sits in ADR-0001's Presentation tier) |
| **Knowledge Risk** | MEDIUM for the Input domain (`architecture.md`, Engine Knowledge Gap Summary); HIGH where it touches UI Toolkit routing and the scripting runtime (focus, real-time clock, frame order). The engine reference module `modules/input.md` was written against the Input System 1.11 manual; the project resolves 1.20.1. |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `modules/input.md`, `breaking-changes.md` (Input System — Legacy Input Deprecated), `deprecated-apis.md` (Input), `current-best-practices.md` (Input); `docs/architecture/architecture.md` (Engine Knowledge Gap Summary, Module Ownership, Assemblies, Data Flow 1 and 5, API Boundaries, Required ADRs row 6, QQ-03, Appendix A Input/Gathering/Pack); `docs/registry/architecture.yaml`; ADR-0001, ADR-0002 (settings may use the engine's preferences store), ADR-0007 (budgets) |
| **Post-Cutoff APIs Used** | **Confirmed in the engine reference** (`modules/input.md`, `deprecated-apis.md`): Input System package as the input path (legacy `Input` class deprecated); an Input Actions asset with action maps and a generated C# class; `InputAction.ReadValue<T>()`; control-level `isPressed` / `wasPressedThisFrame` / `wasReleasedThisFrame`; `Mouse.current.delta`, `Mouse.current.scroll`; `PerformInteractiveRebinding().WithControlsExcluding(...).OnComplete(...).Start()`; `SaveBindingOverridesAsJson()` / `LoadBindingOverridesFromJson()`; `PlayerPrefs` for settings. **Unverified (not in the reference; each is a Verification item):** `InputAction.WasPressedThisFrame()` / `IsPressed()` / `WasReleasedThisFrame()` polling on actions; `InputAction.controls` and enumerating held keyboard/mouse controls for the latch; `InputSettings.updateMode` (dynamic update), `InputSettings.backgroundBehavior`, `InputSettings.editorInputBehaviorInPlayMode`; scroll-delta units and any scroll normalisation setting in 1.20; positional keyboard binding paths (`<Keyboard>/w` as a physical position) and layout-localised display names (`InputBinding`/`InputControl` display strings, `GetBindingDisplayString`); `InputBinding.id` as a stable override key; `RebindingOperation.WithCancelingThrough`; restricting an actions asset to a keyboard-and-mouse control scheme or binding mask; how runtime UI Toolkit receives input from the Input System (the `InputSystemUIInputModule` and a project UI map with no cancel action; Navigate repeat is set on the UI side, `moveRepeatDelay` / `moveRepeatRate`, not in the action map, ADR-0009); `Cursor.lockState` / `Cursor.visible`; `Application.focusChanged` / `Application.isFocused`; `Time.realtimeSinceStartupAsDouble`; `[DefaultExecutionOrder]` or PlayerLoop insertion for "Input first in Update" (frame order mechanism is ADR-0005's); `Physics.Raycast` with `QueryTriggerInteraction.Ignore` for the shared `InteractBlock` ray (PhysX, MEDIUM). |
| **Verification Required** | The Input spike (Input GDD Open Questions 5, before the first input story) must confirm on 6000.3.29f1 with Input System 1.20.1, and record in `docs/engine-reference/unity/modules/input.md`: (1) action polling (`WasPressedThisFrame`, `IsPressed`, `WasReleasedThisFrame`) reports a press in the same frame it happens with the update mode set to dynamic update, and the snapshot step runs before every listener; (2) the latch can enumerate every held keyboard and mouse control at a context change and on focus return, and a key held through focus loss is reported held again on return (whatever the engine does, the latch must hold it); (3) scroll delta units and the chosen `notch_size` (F5), and the mouse delta's +y direction and units (F4); (4) `<Keyboard>/…` paths bind by physical position on AZERTY and QWERTZ layouts, and the display string gives the layout's own key name; (5) binding overrides saved as JSON round-trip by stable binding id, and an override whose path no longer resolves is detected after load; (6) the interactive rebinding operation can exclude Escape, main Enter, mouse position, delta and scroll, and cancel through Escape; (7) runtime UI Toolkit can be driven by the project's own UI map (no cancel action), Navigate repeat can be turned off on the UI side (`InputSystemUIInputModule.moveRepeatDelay`/`moveRepeatRate` or UI Toolkit's own navigation repeat; ADR-0009 owns the setting), and a connected gamepad reaches neither the game nor the UI (R10); (8) `Cursor.lockState` behaviour on focus loss and return in a standalone Windows player, and whether the player re-applies the lock by itself (Input OQ5 c, f); (9) background and Editor play-mode input behaviour settings give "nothing held while unfocused"; (10) snapshot plus arbiter allocate 0 bytes per frame in a development player (ProfilerRecorder, itself unverified per ADR-0007). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (Accepted: three tiers; Presentation never writes state; requests go to the host; owner-authoritative movement and trusted reported position); ADR-0002 (Accepted: settings and key bindings may use the engine's preferences store; never the game save) |
| **Enables** | ADR-0009 (UI Toolkit HUD framework: the prompt, hint strip, hold ring and busy cue read this ADR's snapshot and arbiter); the Gathering, Stash, Crafting, Pack, Tools & Gear and Run Flow epics' Interact stories; the rebinding screen (Menus & Settings, Vertical Slice) |
| **Blocks** | Every story that reads player input or offers an Interact target: the first input story, Player Controller's look and move stories, Gathering targeting (TR-gathering-001/002), Pack pick-up targeting (TR-pack-005), Stash and workbench opening, the hammer rack, extraction, and the HUD's interaction prompt. They stay Blocked until this ADR is Accepted. |
| **Ordering Note** | Not hard dependencies, but must agree: **ADR-0004** (assemblies, the `tuning.input` catalog record) — this ADR places Input and the arbiter in `StarHaul.Presentation` as `architecture.md` recommends; if ADR-0004 splits that assembly, Input and the arbiter move together. **ADR-0005** (frame and tick order) — this ADR states two ordering requirements (Input's snapshot first in the frame update; the arbiter resolves after every owner's targeting and after Player Controller applies look) which ADR-0005 must place, not change. **ADR-0009** decides the UI Toolkit input mechanism; this ADR only fixes the UI map's content and gating. The Input spike (Verification) runs before the first input story. |

## Context

### Problem Statement
`architecture.md` lists ADR-0006 as must-have before MVP code (Required ADRs row 6, Accepted Risk 4) covering TR-input-001…012, TR-gathering-001/002 and TR-pack-005, and records open question QQ-03: who owns the client-side Interact arbiter and the `InteractBlock` mask. The GDDs fix the behaviour of Input in detail (Input R1–R11, F2–F5) but leave the mechanism to "the input ADR" (Input OQ11, OQ15), and two GDDs raise the arbiter as unowned (Input OQ16, Gathering OQ7). Today Gathering, Stash, Crafting, Pack, Tools & Gear (hammer rack) and Run Flow (ship ramp, exit) each read "E" for their own target: with no single owner, one press could act twice, or a stash behind a pile could steal E during a gather lock. The technical director confirmed the owner on 2026-11-30 (TD-ARCHITECTURE): **Input** owns the arbiter in `StarHaul.Presentation`; offering systems only call `IInteractArbiter.Offer`; the arbiter has no rules; the winner becomes a normal host-validated request; the tie-break order is written in this ADR with an EditMode test.

### Constraints
- ADR-0001: Input is Presentation; it never writes game state and never contains a rule. Every gameplay effect is a request validated on the host (solo is a one-player host). Movement is owner-authoritative; the host trusts the reported position for range checks.
- ADR-0002: bindings and control settings are player settings (preferences store allowed), never the game save.
- Input System 1.20.1 is the only input path (legacy `Input` deprecated: `deprecated-apis.md`). The project reference documents 1.11-era API; anything else is unverified.
- MVP is keyboard and mouse only; a gamepad must be ignored without error (Input R10).
- Hobby, one developer: the mechanism must be small, testable without a scene (coding standards: unit-testable public methods, dependency injection).
- Zero managed allocation in per-frame Presentation hot paths (Home HUD AC28 binding; Gathering targeting p95 < 0.05 ms, ADR-0007).

### Requirements
- One per-frame snapshot is the only read path for actions (Input R1); presses delivered once in the frame they happen, processed in the frame update before listeners (R3).
- Exactly one context per frame by R4's order, recomputed from Session & Authority's published frozen flag and Presentation flags; the Locomotion group stays live across On Foot, Build and Run Pack (R4).
- Context change and focus loss release held Buttons; the latch, toggles, `ClearToggle`, `Disarm`, deliberate holds in real time with grace, arm-then-confirm, busy cue (R5, R8, R9).
- Positional bindings with layout names (R6); rebinding with Input's own conflict check, reserved Escape and Enter, overrides stored as player settings (R7).
- Cursor capture with the capturing press never firing an action and the first delta discarded (R11); `tuning.input` read every frame (F2–F5).
- One client-side Interact arbiter ranks offers by Gathering R2's rule and hands one press to one owner; it owns the `InteractBlock` mask shared with Building's targeting (Gathering R2, Home HUD R4).
- The arbiter's ranking is a total order, written down and covered by an EditMode test (TD condition; Gathering AC 7).

## Decision

### 1. Where Input lives and runs
- Input is a Presentation module in `StarHaul.Presentation`, namespace `StarHaul.Presentation.Input`. It is built by the Presentation registration hub at initialisation step 4 (`architecture.md`, Data Flow 5), after the catalog is Ready, and receives `tuning.input` and the player's control settings as injected values.
- **Every peer runs its own Input for its own local player only.** The host runs Input for its own local player exactly like a remote client does. Input, contexts, the latch, toggles and the arbiter are local Presentation state; they are never replicated and never saved (Input R4).
- Input splits into a **pure C# core** (`InputCore`: contexts, snapshot building, latch, toggles, holds, arm-then-confirm, F2–F5, busy cue, conflict check, arbiter) and a **thin engine adapter** (`InputSystemSource`) that polls the Input System actions, focus and cursor once per frame and hands the core plain values. EditMode tests drive the core with a fake source.

### 2. The per-frame snapshot (the only read path)
- **Step 1 of the frame** (`architecture.md`, Data Flow 1): the adapter polls every action once (`ReadValue`, pressed/held/released), the core computes the context (R4) from the previous frame's published frozen flag and the Presentation context flags, applies the latch, toggles, R8 settings, F4 look, F5 scroll and hold timing, and writes `InputSnapshot`: for each `ActionId`, pressed-this-frame, held, released-this-frame, axis value, hold progress, armed flag, and the press's real-time stamp; plus the active context, cursor-captured flag and a busy-raised-this-frame flag.
- The snapshot is a fixed-size array of structs indexed by `ActionId`, reused every frame: **0 bytes allocated per frame**.
- **No code outside Input reads a device, an `InputAction`, an action callback or `PlayerInput`.** The one exception is the UI map's pointer actions (`Point`, `Click`, `AlternateClickPointer`), which the UI module reads directly through `InputSystemUIInputModule` (Input R1; narrowed by ADR-0009 from Point, Navigate, Click, Confirm, Alternate Click: keyboard UI actions go through Input's snapshot); Input gates it (section 3).
- Input's update mode is set to process events in the dynamic (frame) update; the snapshot step runs before every listener. How "first" is achieved (PlayerLoop insertion or execution order) is ADR-0005's; this ADR requires the result.

### 3. Context gating in Input's own code, not by switching action maps
- One project Input Actions asset, `StarHaulControls`, with a generated C# class. Action maps are grouped for authoring only: `Locomotion` (Move, Sprint; Sneak from Tier 2b), `Look` (Look, Turn, Look Up/Down), `OnFoot`, `Build`, `Common` (Pause / Back, Open Pack, Interact, Drop Item, Use Canister), and `UI` (the project's own UI map: Point, Navigate, Click, Confirm, Alternate Click, Quick Move, and `AlternateClickPointer`, right mouse only, added by ADR-0009; no cancel action, Input R2/R7/R10). **Navigate repeat is not an action-map setting**: an action map has no repeat. Repeat lives on the UI input side, `InputSystemUIInputModule.moveRepeatDelay` / `moveRepeatRate` or UI Toolkit's own navigation-event repeat, so Input R2's "Navigate repeat off" is **handed to ADR-0009** (UI Toolkit input routing), which sets it where runtime UI Toolkit actually reads it; Input only supplies the `Navigate` action.
- **All gameplay maps stay enabled for the whole session** (disabled only while a rebinding operation listens). Which actions are live is decided by Input's core from R2's context table, held as data: an action not live in the active context reads as not pressed and zero in the snapshot. Because no gameplay map is ever disabled, hold-mode Sprint and Sneak read the key as it is after any context change (R5), and the latch is the single place that decides what counts again.
- **Only the `UI` map is enabled and disabled**, by context: enabled in Panel, Run Pack and Menu, disabled otherwise. On entering one of those contexts, a Navigate control already held counts as latched (R1).
- The actions asset has keyboard-and-mouse bindings only, under one `KeyboardMouse` control scheme; the engine's default UI actions (which include gamepad) are replaced by the project's `UI` map. A connected gamepad therefore drives nothing (R10).

### 4. Latch, toggles, holds and focus
- The latch is per physical control: on a context change, on focus return and on cursor capture, the core records every keyboard and mouse control held; a recorded control fires no Button action until it is released (R5, R11). Hold-mode Sprint/Sneak are not latched except on leaving a home Panel (R5).
- Toggles (Sprint, Use Tool; Sneak from Tier 2b), `ClearToggle(action)` and `Disarm(action)` are core methods on `IInputControl`, called by Player Controller, Tools & Gear and Building (Input R8).
- Deliberate holds and arm-then-confirm are timed by the core in real time (`Time.realtimeSinceStartupAsDouble`, read once per frame by the adapter), never with an engine hold interaction (R9).
- Focus: the adapter reports focus each frame from the application's focus state and focus events; focus loss is handled as R5 says (release, toggles cleared where no menu opens, axes read 0). Cursor loss is treated only as focus loss unless the spike shows the lock state reports a real loss (R11, OQ5 c).
- The busy cue is a flag in the snapshot, throttled by `busy_cue_interval_s`; the HUD reads it (no C# event, no allocation).

### 5. Bindings and rebinding
- Default keyboard bindings use positional key paths (`<Keyboard>/w` and so on). Every key name shown to the player comes from Input's `BindingDisplayName(ActionId, part)`, which uses the engine's layout-aware display string (R6).
- **Rebind data is the engine's binding overrides**, keyed by stable binding id, serialised with `SaveBindingOverridesAsJson()` and stored by Menus & Settings in the player settings (preferences store, ADR-0002), never in the game save (R7). On load, `LoadBindingOverridesFromJson()` is applied, then every binding's path is resolved; an unresolvable override is dropped back to its default and logged (Input OQ10).
- **The conflict check is Input's own pure C# rule** (`BindingConflictChecker`) over a data model of (action, binding part, control path, contexts) built from R2's table, including close-only actions and Quick Move's modifier as a Panel binding. It returns *ok*, *swap offered* (one action, same in every checked context, and the displaced action is conflict-free after the swap) or *cancel only* with the named conflicts (R7). The engine's rebinding operation only listens for a control; it never decides conflicts.
- **Escape and main Enter are reserved**: Escape is a fixed extra binding of Pause / Back, main Enter of Confirm. Both are excluded from interactive rebinding and from overrides; numpad Enter stays bindable (R7). The rebinding operation also excludes mouse position, delta and scroll and cancels through Escape (OQ10).
- Every shipped default set is run through `BindingConflictChecker` and a reachability check in an EditMode test; a failing set fails CI (Input AC 49). In the MVP there is no player-facing rebinding screen (Menus & Settings, Vertical Slice); development builds can set bindings through the same API.

### 6. The Interact arbiter (Input owns it)
- **Owner and place.** `InteractArbiter` is pure C# in `StarHaul.Presentation.Input`, one per local player, client-side. It runs on every peer for that peer's own player and never on the host on behalf of a remote player. The host never sees offers.
- **When it runs.** Only in the On Foot context. In every other context it has no winner and Interact keeps the meaning Input R2/R4 give it there (Build: leaves build mode; Panel: close-only; Menu and Frozen: not Interact). Offers made outside On Foot are discarded.
- **Offers.** Each frame, after Player Controller has applied this frame's look (Data Flow 1, step 4), each offering system's targeting computes **at most one candidate** by its own GDD rules and calls `IInteractArbiter.Offer(in InteractOffer)`. Offering systems: Gathering (gather spot, Volume), Stash (stash or salvage crate, Surface), Crafting (workbench, Surface), Tools & Gear (hammer rack, Surface), Pack (loose unit, Surface), Run Flow (ship ramp at home, Surface; exit volume on a run, Presence). An offer carries owner, target id, distance along the view ray, in range or not, kind, actionable or not, prompt style and verb, and the owner's handler. **Range, reach and actionability are decided by the owner and passed in; the arbiter checks none of them.**
- **The shared view ray and `InteractBlock`.** Input owns the `InteractBlock` layer mask (terrain, built pieces, stashes, workbenches, the rack, the ship and other solid world geometry; players' capsules and triggers excluded) and an `IInteractRay` service: once per frame, after look is applied, it casts one ray from the eye along the view direction to `target_ray_m` against `InteractBlock` (triggers ignored) and publishes origin, direction, `t_block` and the hit's collider id. Gathering's blocking test (its R2 step 2), the Surface owners' "is the hit collider mine" lookup and Building's targeting all use this one ray. A Volume offer must have `t_entry < t_block`; a Pack loose-unit offer must have its distance < `t_block`. The raycast sits behind `IInteractRay` so the arbiter and owners test with a fake `t_block`.
- **Distances.** Surface: the ray's hit distance on the owner's collider (for a Pack loose unit, which is chosen by nearness to the crosshair ray rather than by a hit, the distance along the ray of the unit centre's closest approach). Volume: Gathering's `t_entry`. Presence: 0 (the player stands inside the volume).
- **The ranking: one total order, smallest key wins.** For each offer the arbiter computes the key (tier, effective distance, kind order, owner order, target id) and the winner is the offer with the lexicographically smallest key:
  1. **Tier.** 0 = in-range Surface or Volume offer; 1 = Presence offer (always in range); 2 = out-of-range Surface or Volume offer. *An in-range offer beats every out-of-range one (Gathering R2.1); a looked-at target in reach beats standing in the exit volume.*
  2. **Effective distance.** Surface: hit distance − `volume_margin_m`; Volume: `t_entry`; Presence: 0. `volume_margin_m` is the arbiter's injected config and equals Gathering's `spot_target_radius_m` (0.6 m), supplied by the composition root, not read by the arbiter from Gathering's tuning. *This is Gathering R2.2 as a key: a Surface beats a Volume entered less than the margin before it, otherwise the nearer wins; two Surfaces or two Volumes compare by plain distance.*
  3. **Kind order** on equal effective distance: Volume (0) before Surface (1). *At exactly the margin the volume wins: "less than" in Gathering R2.2.*
  4. **Owner order** on equal effective distance and kind: Pack (0), Stash (1), Crafting (2), Tools & Gear rack (3), Run Flow (4), Gathering (5). *Cheapest-to-undo first; Run Flow, whose action ends a run, last among surfaces.*
  5. **Target id**, lower first. *Two Volume offers at the same distance go to the lower spot id (Gathering R2.3).*
  Distances compare as exact doubles; there is no epsilon. Because every comparison is on one key, the order is transitive and the winner does not depend on the order offers arrive in.
- **The press.** If Interact is pressed this frame (from the snapshot) in On Foot and there is a winner, the arbiter calls the winner's handler once: `IInteractHandler.OnInteract(in InteractOffer winner)`. Nobody else receives that press. **A non-actionable winner swallows the press** (nothing is sent, and no lower-ranked offer gets it), so a stash behind a pile does not take E during Gathering's lock (Gathering R2). An out-of-range winner's press also goes to its owner, with `InRange = false`, so the owner can show its local "Too far" (Gathering R3) or send a request the host refuses `too_far`, as its GDD says.
- **The winner becomes a normal request.** The owner's Presentation code turns the press into its ordinary intent (`Gather(spotId)`, open stash, open workbench, rack `Move`, `PickUp(worldUnitId)`, launch prompt, extract) through Session & Authority's request path (ADR-0001), where the host runs every check of its own (unknown, duplicate, malformed, saving, paused, state cell, then the owner's `Try…`: id exists, range from the trusted reported position, room). **The host never trusts the arbiter's choice or its range flag. The host does not re-check line of sight** (Gathering R2, accepted co-op shortcut).
- **Reads.** The HUD's single interaction prompt (Home HUD R4, Run HUD exit prompt) reads `IInteractArbiter.TryGetWinner` after the arbiter resolves; it shows the winner's verb only when it is in range, actionable and its prompt style is not None. Owners may read the winner to know whether their target is the one (Gathering's rim; Accessibility & Options R7 repeat-gather-while-held reads Interact's *held* state from the snapshot only while Gathering is the winner). **Offering systems never read Interact's press from the snapshot in On Foot**; dismiss-only UI readers (HUD statements, the death screen) may, because they do not act on a world target.
- **What the arbiter does not do.** No range or reach maths, no reason codes, no state writes, no request sending, no per-owner special cases beyond the owner order. Adding an offering system is a new `InteractOwner` value placed in the owner order by an amendment to this ADR.

### Choices taken under standing approval (recommended option each time)
1. **Owner of the arbiter and the `InteractBlock` mask: Input** (TD confirmed; QQ-03, Input OQ16, Gathering OQ7).
2. **Gating: Input's own code over always-enabled gameplay maps; only the UI map is toggled** (over per-context map switching; Alternative 1).
3. **Read path: polling into Input's snapshot** (over callbacks or `PlayerInput`; Alternative 2).
4. **Rebind storage: engine binding overrides as JSON in player settings, conflict check in Input's own code** (Alternative 4).
5. **[Design choice — confirmed by the designer 2026-11-30]** **Run Flow's exit is a third offer kind, Presence, ranked after every in-range looked-at target and before every out-of-range one.** The GDDs name only Surface and Volume; read literally, an exit volume at distance 0 would beat a dropped unit the player is looking at and end the run on a press meant for a pick-up. *New; needs GDD sync in Gathering R2 and Home HUD R4 (below).*
6. **Owner order for exact ties: Pack, Stash, Crafting, rack, Run Flow, Gathering.** Exact ties between owners need equal doubles and are near-impossible in play; the order exists so the result is defined and testable.
7. **[Design choice — confirmed by the designer 2026-11-30]** **Pack loose-unit distance: closest approach of the unit centre along the view ray, and not through `InteractBlock`** (a loose unit behind a wall is not targetable). Pack R4 chooses a unit by nearness to the crosshair, not by a hit; the arbiter needs a distance on the same axis as the others. *Pack R4 does not say whether a unit behind a wall is targetable; this ADR says not. Needs GDD sync in Pack R4 (below).*
8. **A single shared ray per frame (`IInteractRay`)** instead of one raycast per owner (Gathering's "owned by the arbiter's owner and shared with Building's targeting").

### Design choices confirmed by the designer (TD review flagged them; confirmed 2026-11-30)
The technical director accepted the mechanism but flagged three player-facing rules this ADR set without a GDD saying so. They are design choices, not technical ones: the arbiter is built to them, but each stands only once the designer confirms it and the named GDD is synced. If the designer chooses differently, only the key's input changes (kind, tier or the Pack distance), not the arbiter.

| # | Choice | Player-facing effect | GDD sync needed |
|---|---|---|---|
| A | Choice 5: the exit is a **Presence** offer, ranked below anything looked at in reach and above anything out of reach | Standing in the exit volume while looking at a dropped unit, a stash or a spot in reach, E acts on that target, not on extract | **Gathering R2** (a third kind, Presence, after in-range Surface and Volume); **Home HUD R4** (the shared prompt may show the exit's verb only when nothing in reach is looked at) |
| B | Choice 7: a loose unit **behind `InteractBlock` geometry is not targetable**; its distance is the closest approach of its centre along the view ray | A unit dropped behind a rock or wall cannot be picked up through it; between a unit and a surface, the nearer along the look wins | **Pack R4** (targetable only with distance < `t_block`; distance defined as closest approach along the ray) |
| C | Decision 6 consequence: Pack loose units are **Surface** offers, so they get the `volume_margin_m` (0.6 m) advantage over gather volumes, as stashes and workbenches do | A dropped unit up to 0.6 m behind a gather spot's entry still wins the press over the spot | **Pack R4** (loose units rank as Surface in Gathering R2.2's margin rule); **Gathering R2** (the margin applies to every Surface owner, Pack included) |

### Architecture Diagram

```
 Frame update (every peer, for its own local player only)
 ┌──────────────────────────────────────────────────────────────────────────┐
 │ 1  Input.Snapshot()   InputSystemSource ──poll──► InputCore              │
 │       context (R4) ◄── frozen flag (S&A, prev frame) + Presentation flags│
 │       latch · toggles · R8 settings · F2 holds · F4 look · F5 scroll     │
 │       ──► InputSnapshot (fixed array, 0 alloc)   UI map on/off by context│
 │ 4  PlayerController.Step()  reads snapshot; applies look                  │
 │ 4a IInteractRay.Cast()      one Physics.Raycast vs InteractBlock          │
 │ 4b Targeting (On Foot only): Gathering · Stash · Crafting · Rack · Pack · │
 │       Run Flow  ──each──► IInteractArbiter.Offer(offer)   (≤1 per owner)  │
 │ 4c InteractArbiter.Resolve(snapshot)                                       │
 │       min key (tier, eff. distance, kind, owner, id) ──► Winner           │
 │       Interact pressed? ──► winner.Handler.OnInteract(winner)  (once)     │
 │             owner's Presentation code ──► Request{playerId,intent,args}   │
 │ 9-10 HUD prompt reads Winner; hint strip reads BindingDisplayName         │
 └──────────────────────────────────────────────┬───────────────────────────┘
                                                │ NGO [Rpc(SendTo.Server)] (ADR-0001)
 Host: Session.DrainRequests() → checks → owner Try…(range from reported position,
       id, room) → accepted/refused result → published state      (no LOS re-check)
```
Step numbers follow `architecture.md` Data Flow 1; 4a–4c are this ADR's, placed by ADR-0005.

### Key Interfaces
Names are provisional until the first input story; the shapes are the contract.

```csharp
namespace StarHaul.Presentation.Input {

public enum InputContext : byte { Menu, Frozen, RunPack, Panel, Build, OnFoot }   // R4 order

public interface IInputSnapshot {                 // the only read path (R1)
    InputContext Context { get; }
    bool Pressed(ActionId a);                     // this frame, after latch and gating
    bool Held(ActionId a);
    bool Released(ActionId a);
    float Axis1(ActionId a);                      // Turn, Look Up/Down, Cycle (F5 steps)
    Vector2 Axis2(ActionId a);                    // Move, Look (after F4)
    float HoldProgress(ActionId a);               // 0..1 (F2)
    bool Armed(ActionId a);                       // arm then confirm (R9, Alpha)
    double PressTime(ActionId a);                 // real-time stamp of the press
    bool QuickMoveModifierHeld { get; }           // R2
    bool BusyRaisedThisFrame { get; }             // R5
    bool CursorCaptured { get; }                  // R11
}

public interface IInputControl {                  // listeners' only calls into Input (R8)
    void ClearToggle(ActionId a);                 // Sprint, Sneak, Use Tool
    void Disarm(ActionId a);                      // deliberate holds
}

public interface IInputBindings {                 // rules from MVP; screen at Vertical Slice
    string BindingDisplayName(ActionId a, int part);          // layout-localised (R6)
    ConflictResult CheckRebind(ActionId a, int part, string controlPath);   // R7
    void ApplyRebind(ActionId a, int part, string controlPath, bool swap);
    void ResetToDefaults(DefaultSetId set);                    // all, or per action
    void ResetToDefaults(DefaultSetId set, ActionId a);
    string ExportOverrides();                     // JSON for Menus & Settings to store
    ImportResult ImportOverrides(string json);    // drops unresolvable paths
}

// ── Interact arbiter ───────────────────────────────────────────────────────
public enum InteractOwner : byte { Pack = 0, Stash = 1, Crafting = 2, ToolRack = 3, RunFlow = 4, Gathering = 5 }
public enum OfferKind : byte { Volume = 0, Surface = 1, Presence = 2 }   // byte value = kind order
public enum PromptStyle : byte { Normal, Dimmed, None }                    // Dimmed: Gathering "Pack full"

public readonly struct InteractOffer {
    public readonly InteractOwner Owner;
    public readonly int TargetId;                 // spot id, piece id, world unit id, ...
    public readonly double Distance;              // along the view ray; Presence = 0
    public readonly bool InRange;                 // owner's reach rule; Presence always true
    public readonly OfferKind Kind;
    public readonly bool Actionable;              // false: swallows the press, no prompt
    public readonly PromptStyle Prompt;
    public readonly PromptVerbId Verb;            // "Gather", "Open stash", "Leave with [worth]"...
    public readonly IInteractHandler Handler;     // owner's long-lived handler (no alloc)
}

public interface IInteractHandler {
    void OnInteract(in InteractOffer winner);     // called at most once per frame, winner only
}

public interface IInteractArbiter {
    void Offer(in InteractOffer offer);           // the offering systems' only write; On Foot only
    bool TryGetWinner(out InteractOffer winner);  // after Resolve; HUD prompt, owners' rim
}

public interface IInteractRay {                   // one cast per frame vs InteractBlock
    Vector3 Origin { get; }
    Vector3 Direction { get; }
    double TBlock { get; }                        // +∞ when nothing is hit
    int HitColliderId { get; }                    // 0 when nothing is hit. 6.3: Collider.GetInstanceID(); Unity 6.4+
                                                  // replaces InstanceID with EntityId: the value stays behind this
                                                  // interface (owners get theirs from the same service), upgrade risk
}
}
```
Invariant: `Offer` may be called by each owner at most once per frame; a second call from the same owner in one frame replaces the first and is logged in development builds. Offers live for one frame; `Resolve` clears them.

### Implementation Guidelines
- Code outside `StarHaul.Presentation.Input` **must never** read a keyboard, mouse or gamepad device, an `InputAction`, an action callback, or use the `PlayerInput` component; it **must** read `IInputSnapshot`. The UI map's pointer actions (`Point`, `Click`, `AlternateClickPointer`), read by the UI module, are the only exception (ADR-0009).
- The legacy `Input` class **must never** be used; code samples in `docs/engine-reference/unity/modules/networking.md` that use it **must never** be copied (ADR-0001).
- Gameplay action maps **must** stay enabled for the session (except while rebinding); context gating **must** be done by Input's core from the R2 table held as data. Only the `UI` map **may** be enabled and disabled, by context.
- Input **must never** change game state or send a request; actions become movement (Player Controller) or requests built by each owner's Presentation code (ADR-0001).
- The snapshot step **must** run before every listener in the frame update and **must** allocate 0 bytes per frame; the arbiter's `Offer`/`Resolve` **must** allocate 0 bytes per frame.
- Offering systems **must** call only `IInteractArbiter.Offer` to compete for Interact, **must** offer at most one candidate per frame, **must** compute range, reach and actionability themselves, and **must never** read Interact's press from the snapshot in On Foot. They **must** act on Interact only through `IInteractHandler.OnInteract`.
- The arbiter **must never** contain range maths, reason codes, owner-specific branches, or a request; its ranking **must** be the key in Decision section 6, unchanged without an amendment to this ADR.
- Every owner's request from an Interact **must** go through Session & Authority's normal request path, and the host-side `Try…` **must** re-validate the target id, range (from the reported position) and state; the host **must never** accept a client-supplied "in range" or "winner".
- Every Interact target's blocking test **must** use `IInteractRay`'s one cast per frame against `InteractBlock`; no owner **may** cast its own interact ray. Building's targeting **must** use the same mask.
- Bindings and R8 settings **must** be stored by Menus & Settings in the player settings, **must never** be written to the game save, and **must** be keyed by stable binding id.
- Escape and main Enter **must never** be rebindable or overridable; the conflict check **must** be Input's own code and **must** run on every shipped default set in an EditMode test.
- The actions asset **must** contain keyboard-and-mouse bindings only in the MVP; gamepad bindings arrive with Accessibility & Options (Alpha) and an amendment if the gating changes.
- Hold timing **must** use real time read once per frame, never `Time.deltaTime` or an engine hold interaction.
- Tests **must** sit under `StarHaul/Assets/Tests/EditMode/` (core, conflict check, arbiter) or `PlayMode/` (adapter, cursor, focus).

## Alternatives Considered

### Alternative 1: Enable and disable action maps per context
- **Description**: One action map per context (OnFoot, Build, Panel, RunPack, Menu, Frozen); Input switches maps on each context change and the engine decides what is live.
- **Pros**: Uses the engine's own mechanism; the asset reads like the context table.
- **Cons**: R4's Locomotion group spans three contexts, so Move and Sprint would sit in several maps or need a fourth always-on map; disabling an action resets and cancels it, so hold-mode Sprint and the latch would depend on what the engine reports after re-enable (unverified on 1.20.1); every context change becomes engine state, hard to cover in EditMode tests.
- **Rejection Reason**: R5's latch and Locomotion rules are exact; keeping them in one pure C# core is testable and does not depend on enable/disable semantics we have not verified.

### Alternative 2: Callbacks or the `PlayerInput` component
- **Description**: Listeners subscribe to `performed`/`canceled` callbacks, or `PlayerInput` sends messages or events to components.
- **Pros**: The engine reference's documented pattern; little code to start.
- **Cons**: Bypasses the snapshot, so latch, toggles, `ClearToggle`, Frozen and cursor capture would have to be re-applied in every listener (Input R1 forbids it); callback delivery order between listeners is not under our control; `SendMessages` allocates and uses reflection.
- **Rejection Reason**: Input R1 makes the snapshot the only read path; callbacks cannot honour it.

### Alternative 3: Each offering system claims Interact itself; the HUD picks the prompt
- **Description**: No arbiter: each system reads E for its own target and a priority list in the HUD decides which prompt shows.
- **Pros**: No shared component; each system stays self-contained.
- **Cons**: One press can act in two systems; the prompt and the action can disagree; a stash behind a pile steals E during a gather lock; nobody owns the shared mask.
- **Rejection Reason**: This is the problem Input OQ16 and Gathering OQ7 raised.

### Alternative 4: Arbiter owned by Gathering, or by Session & Authority on the host
- **Description**: Gathering, which wrote the ranking, owns it; or the host ranks targets when it receives an Interact.
- **Pros**: Gathering already specifies the rule; the host would make it authoritative.
- **Cons**: Gathering owning it makes Stash, Crafting, Pack, Tools and Run Flow depend on a Feature system for a Foundation concern; a host-side arbiter needs the client's view ray every press, adds a round trip before the prompt can show and moves a presentation choice into the Authority tier, which ADR-0001 keeps rule-only.
- **Rejection Reason**: The technical director named Input (client-side, per-frame, already owns contexts); the host keeps only its validation.

### Alternative 5: Store bindings in a project-owned JSON format with our own rebinding
- **Description**: Ignore engine binding overrides; Input keeps its own binding table and applies it to actions.
- **Pros**: Full control of the stored format.
- **Cons**: Re-implements what `SaveBindingOverridesAsJson` already does (confirmed in the reference); more to keep in step with the asset.
- **Rejection Reason**: The engine's overrides plus Input's own conflict rule give the same result with less code.

## Consequences

### Positive
- One place decides what every key means in every context; no listener can see a press the latch or Frozen should have eaten.
- Interact acts in exactly one system per press, and the prompt and the action always agree because both read the same winner.
- The arbiter, the conflict check and the context logic are pure C#: the ranking and the shipped default sets are proven by EditMode tests in CI.
- Co-op needs no change: each client arbitrates for its own player, and the host validates requests exactly as it does for solo.
- Rebinding works in development builds from the MVP; the Vertical Slice screen only needs UI.

### Negative
- Input's core is more code than the engine's map switching or callbacks (latch, gating table, conflict check).
- Every offering system must write a small targeting step and a handler instead of reading E directly.
- A new offering system needs an amendment to place it in the owner order.
- Presence (choice 5), the unit-behind-a-wall rule (choice 7) and Pack's Surface margin were confirmed by the designer on 2026-11-30; Gathering R2, Home HUD R4 and Pack R4 are synced.
- The host trusting the client's targeting (no LOS re-check) stays an accepted co-op shortcut.

## Risks
- **Input System 1.20.1 differs from the 1.11-era reference** (polling API names, update mode, override JSON, display strings). Mitigation: the Input spike (Verification 1–9) before the first input story, recorded in `modules/input.md`; the core does not depend on the engine, only the adapter changes.
- **The latch cannot enumerate held controls reliably after focus returns.** Mitigation: Verification 2; fallback is to latch every Button action that is bound to any control reported pressed in the first focused frame, which errs toward needing a fresh press.
- **UI Toolkit does not route through a project UI map**, or its navigation repeat cannot be turned off through `moveRepeatDelay`/`moveRepeatRate`, so the gamepad or engine default navigation repeat reaches panels. Mitigation: Verification 7, settled with ADR-0009 (which owns the repeat setting); worst case a UI-side filter on navigation events.
- **`HitColliderId` depends on `GetInstanceID()`, which Unity 6.4+ replaces with `EntityId`** (VERSION.md, 6.4/6.5 entity unification). Unity 6.3 LTS is unaffected. Mitigation: the id is produced only inside the `IInteractRay` implementation and owners compare it only against ids obtained through the same service, so an engine upgrade changes one adapter (to `EntityId` or a project-assigned collider id) and no owner code. Listed as an upgrade risk for the re-pin.
- **Ordering slips** (an owner offers before look is applied, or the arbiter resolves before an owner offers), giving one-frame-late prompts. Mitigation: ADR-0005 places steps 4a–4c; a PlayMode test asserts the prompt changes in the frame the target changes (Home HUD R4).
- **Exact-double ties between owners** never happen in play, so the owner order is untested by play. Mitigation: the EditMode test covers every owner pair at equal distance.
- **Pack's distance definition** (closest approach) may disagree with what Pack's implementer expects. Mitigation: recorded here and in the GDD sync note; Pack's targeting test feeds the arbiter directly.
- **The designer rejects one of the three design choices (A–C).** Mitigation: each changes only an input to the key (kind, tier, Pack distance or blocking), so the arbiter, its interface and its tests' structure stand; the affected EditMode cases are rewritten to the confirmed rule.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| input.md | R1 / TR-input-001: named actions; per-frame snapshot is the only read path | Decision 2; `IInputSnapshot`; guideline forbidding device, action or callback reads |
| input.md | R1, R2, R10 / TR-input-002: UI actions via the UI module only in Panel, Run Pack, Menu; custom UI map | Decision 3: project `UI` map, enabled only in those contexts; no cancel action; Navigate repeat off is set on the UI input module / UI Toolkit by ADR-0009 |
| input.md | R4 / TR-input-003: context recomputed per frame; Locomotion group stays live | Decision 3: gating in the core from R2's table; gameplay maps never disabled |
| input.md | R5 / TR-input-004: release held buttons on context change and focus loss; busy cue throttle | Decision 4: per-control latch, focus handling, busy flag |
| input.md | R3 / TR-input-005: processed in Update before listeners; press delivered once | Decision 2: dynamic update, snapshot first (placed by ADR-0005) |
| input.md | R6 / TR-input-006: positional bindings with layout-localised names | Decision 5: positional paths, `BindingDisplayName` |
| input.md | R7 / TR-input-007: rebinding with conflict check; overrides as player settings, never the save | Decision 5: engine overrides via Menus & Settings' prefs; `BindingConflictChecker`; reserved Escape and Enter; AC 49 test |
| input.md | R8 / TR-input-008: settings applied before delivery; `ClearToggle`, `Disarm` | Decision 4; `IInputControl` |
| input.md | R9 / TR-input-009: holds timed in real time with grace; arm then confirm | Decision 4: real time, no engine hold interaction |
| input.md | R10 / TR-input-010: keyboard and mouse only; gamepad ignored without error | Decision 3: `KeyboardMouse` scheme only; engine default UI actions replaced |
| input.md | R11 / TR-input-011: cursor lock in On Foot and Build; first delta discarded | Decision 4 (latch on capture), Verification 8 |
| input.md | F4, F5 / TR-input-012: reads `tuning.input` every frame; raw mouse counts; scroll step cap | Decision 2: F4/F5 in the core with injected `tuning.input`; Verification 3 |
| input.md | OQ15 (implementation notes), OQ16 (arbiter owner) | Decisions 3–6 |
| gathering.md | R2 / TR-gathering-001: analytic spot test plus one `InteractBlock` raycast behind an interface | `IInteractRay`, owned by Input, one cast per frame, fake `t_block` in tests |
| gathering.md | R2, OQ7 / TR-gathering-002: one client-side arbiter ranks offers; owner unassigned | Decision 6: Input owns it; ranking as a total-order key; non-actionable offers swallow the press; AC 7 is the EditMode test |
| gathering.md | R3: "Too far" locally for an out-of-range target; prompt only in range | Out-of-range winners get the press with `InRange = false`; prompt shown only for in-range, actionable winners |
| pack.md | R4 / TR-pack-005: pick-up targeting nearest the crosshair ray, regrab grace | Pack keeps its own candidate rule; its offer's distance is defined (choice 7) |
| stash.md, crafting.md, tools-and-gear.md | R3 (stash), R2 (workbench), R13 (rack): Interact on a looked-at piece within reach | Surface offers; reach is the owner's `InRange`; the look ray decides between adjacent pieces |
| run-flow.md | R1 (ship ramp), R6 (one Interact press in the exit volume extracts; walking through does not) | Ramp is a Surface offer; exit is a Presence offer ranked below looked-at in-range targets (choice 5) |
| home-hud-and-panels.md | R4: one shared interaction prompt, appearing and disappearing in the frame the target changes | The prompt reads the arbiter's winner after Resolve in the same frame |
| building.md | Interact only leaves Build; shared `InteractBlock` mask for targeting | Arbiter inactive outside On Foot; Building uses `IInteractRay`'s mask |

## Performance Implications
- **CPU**: One poll of about 30 actions and one raycast per frame, plus a linear pass over at most six offers. No GDD sets an input budget; this ADR sets an **advisory** target of ≤ 0.05 ms per frame for snapshot plus arbiter on the ADR-0007 reference machine (the same order as Gathering's targeting budget), measured by the first input story.
- **Memory**: Fixed arrays sized by `ActionId` and `InteractOwner`; a few kilobytes. Binding overrides JSON is read once at start and on rebind.
- **Load Time**: Loading overrides at initialisation step 4: negligible.
- **Network**: None added. Offers and the winner never cross the network; only the owner's ordinary request does.

## Migration Plan
No Unity input code exists yet (`StarHaul/Assets` has no gameplay scripts). The browser prototype's controls are a behaviour reference only. The `IInteractArbiter` sketch in `architecture.md` (API Boundaries, Presentation) is superseded by Key Interfaces here once this ADR is Accepted.

## Validation Criteria
- **EditMode arbiter test (required by the TD condition)**, feeding offers with a fake `t_block`: Gathering AC 7's five cases (stash at 1.0 m vs in-range spot at 2.0 m → stash; stash 1.5 vs spot 1.2 → stash; stash 2.5 vs spot 1.2 → spot; the same three with a workbench; in-range unit 2.0 vs out-of-range spot 1.0 → unit); stash exactly `volume_margin_m` behind a spot → spot; two spots at equal `t_entry` → lower id; Presence vs an in-range looked-at loose unit → unit; Presence vs an out-of-range stash → Presence; a non-actionable winner swallows the press and no lower offer's handler is called; every owner pair at equal distance resolves by the owner order; shuffling the offer order never changes the winner; Interact pressed outside On Foot calls no handler; 0 bytes allocated across 1,000 resolves.
- EditMode tests for the core: context order (R4), latch on context change, focus and capture (R5, R11), Locomotion group carry-over, toggles and `ClearToggle`, F2 grace, arm then confirm, F5 scroll steps, busy throttle; `BindingConflictChecker` on R7's cases and every shipped default set (AC 49).
- PlayMode / spike checks: Verification 1–10 recorded in `modules/input.md` before the first input story.
- In play: one E press near a pile, a stash and a dropped unit acts in exactly one system and the shown prompt names that system's verb.

## Related
- ADR-0001 (depends on: tiers, request path, trusted reported position); ADR-0002 (depends on: settings in the preferences store)
- ADR-0004 (assemblies, `tuning.input` record), ADR-0005 (frame order steps 1 and 4a–4c), ADR-0009 (UI Toolkit input routing), ADR-0007 (reference machine for the advisory budget)
- `design/gdd/input.md` (R1–R11, F2–F5, OQ5, OQ10, OQ11, OQ15, OQ16); `design/gdd/gathering.md` (R2, R3, AC 6–8, OQ7); `design/gdd/pack.md` (R4); `design/gdd/stash.md` (R3); `design/gdd/crafting.md` (R2); `design/gdd/tools-and-gear.md` (R13); `design/gdd/run-flow.md` (R1, R6); `design/gdd/home-hud-and-panels.md` (R4); `design/gdd/building.md` (Build mode)
- `docs/architecture/architecture.md` — Required ADRs row 6, QQ-03, API Boundaries (`IInteractArbiter`)
- `docs/engine-reference/unity/modules/input.md`
