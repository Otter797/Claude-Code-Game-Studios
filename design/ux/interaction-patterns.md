# Interaction Pattern Library: Star Haul

> **Status**: In Design (every pattern Draft: nothing is implemented yet)
> **Author**: designer + ux-designer (`/ux-design patterns`, run by a subagent under the designer's standing approval: the recommended option taken at each choice and logged under Decisions below)
> **Last Updated**: 2026-12-01 (designer decisions: conflicts L1 to L6 resolved in the owning docs and the patterns updated; flash limit 2 Hz; P3 decided; gaps G2, G5, G11 partly answered from the owning GDDs, the rest stay open); 2026-12-01
> **Version**: 1.0
> **Engine**: Unity 6.3 LTS (6000.3.29f1)
> **UI Framework**: Unity UI Toolkit, one `PanelSettings` panel on a DDOL `UiRoot` (ADR-0009)
> **Platform Target**: PC (Windows). Keyboard and mouse at every milestone; gamepad from Alpha (Input R10, Accessibility & Options R9). No touch.
> **Related Documents**:
> - `design/accessibility-requirements.md` — the tier (Standard with seven Comprehensive features, met at Alpha) every pattern here must meet
> - `design/art/art-bible.md` Sections 3, 4 and 7 — palette, icons, typography, motion
> - `design/gdd/home-hud-and-panels.md` (R4 prompt, R6 feedback line, R7 notices, R8 statements, R10 panel frame, R13 busy and save, R15 HUD clock; UI Requirements 3 names this file as the home of the panel frame, focus rules and prompt pattern)
> - `design/gdd/run-hud.md`, `design/gdd/input.md`, `design/gdd/menus-and-settings.md`, `design/gdd/accessibility-and-options.md`, `design/gdd/run-flow.md` (R2 launch prompt, R7 death screen), `design/gdd/session-and-authority.md` (UI Requirements 1 to 8)
> - ADR-0006 (Interact arbiter, presence offer, latch, holds), ADR-0009 (UI Toolkit, focus graph, pointer-only module, HUD clock, string tables, zero-GC rule)
> - `design/ux/hud.md` (being written in parallel; it places these patterns on screen, this file defines how they behave)
> **Template**: Interaction Pattern Library

> **What this document is.** The single place that says how each recurring
> piece of Star Haul's UI behaves, so a screen spec can say "uses the Panel
> Frame pattern" instead of restating focus, close keys, timing and
> accessibility. It **invents no mechanic**: every rule below comes from a
> GDD, the art bible or an Accepted ADR, and each pattern names its source.
> Where sources disagree, the disagreement is listed under **Conflicts found**
> (Open Questions) for the owner to settle; no GDD or ADR was edited. Where a
> source leaves a detail open, the pattern says so and the gap is listed; no
> value was made up to fill it.

---

## Overview

Star Haul's UI is small on purpose: four elements on a run, a forecast and a
few lines at home, panels only when the player steps up to something (art
bible Section 7: "Home is the display, the screen is the label"). Its patterns
therefore fall into five families:

1. **Input and focus** — how actions reach UI: action names not keys, one
   focus graph per panel fed by Input's snapshot, pointer through the UI
   module, Back and Confirm reserved, the latch, no auto-repeat.
2. **World interaction** — the one interaction prompt (fed by ADR-0006's
   arbiter), deliberate holds and arm-then-confirm, hold-or-toggle actions.
3. **Feedback** — the feedback line, notice cards and the run's priority
   notice line, statements, the busy cue, save status, captions, idle fades,
   one-shot pulses and fixed-width numbers.
4. **Containers** — the shared panel frame (modal at home, not modal on a
   run), slot rows, greyed-but-focusable buttons, the stacked-tab layout,
   Quick Move, have/need lines, cycling bars and the held-to-speed unpack show.
5. **Menus and dialogs** — the screen stack, confirmation and blocking
   dialogs, the timed video revert, setting rows, rebinding, presets and the
   death screen.

### Project-wide rules every pattern inherits

These are not patterns; they are constraints every pattern below obeys. Each
pattern states only where it adds to them.

| Rule | What it means for a pattern | Source |
|---|---|---|
| **Actions, not keys** | A pattern names actions (Interact, Confirm, Pause / Back, Navigate). Any key shown to the player is the current binding's name on the player's own keyboard layout, from `IInputBindings.BindingDisplayName`; from Alpha a gamepad glyph while the last input was a gamepad | Input R1, R6; A&O R9; ADR-0006 D5 |
| **Never colour alone** | Every state carries a shape, word, pip, tick, cross or motion as well as colour | Art bible Section 4; Home HUD UI Req. accessibility floor; Run HUD |
| **Palette meanings** | Cream text on slate `#1E2029`; amber only for haul and worth; magenta only for warnings and threat; teal never as UI chrome; red never; grey for statements, the death screen and refused screens; no gloss, gradient or facet | Art bible Sections 4, 7; Home HUD R14 and Visual/Audio |
| **Text floor and scale** | `text_px = round(design_px × ui_scale × screen_h / 1080)`; three sizes (labels 16, values 22, worth 32 `design_px`); nothing below 16 (CI); UI scale 1.0 to 2.0 | Home HUD F1; ADR-0009 D10 |
| **Room for language** | Every field fits English +30%; single-line HUD fields end in "…", panel text wraps to two lines; whole-line templates, CLDR plurals, numbers grouped by the game's language | ADR-0009 D11; Home HUD UI Req. Localisation |
| **Calm and short motion** | No UI animation longer than 0.25 s except the unpacking show and the storm card's pulse; pulses no faster than 2 Hz anywhere (A&O F6 `flash_max_hz` = 2, CI-checked); nothing else bounces | Art bible Section 7; Home HUD Visual/Audio constraints; A&O F6 |
| **Reduce motion** | Slides, scales and pulses become instant state changes; every state still shows; fades and the death drain stay | ADR-0009 D10; Home HUD Visual/Audio; Run HUD R6 |
| **One HUD clock** | Every UI timer runs on unscaled real time, suspended in Menu and while Paused; animations are code-driven on it, never USS transitions | Home HUD R15.1; ADR-0009 D5 |
| **Views, not rules** | A pattern never computes a game value and changes nothing until the owner's change list or refusal arrives; a press the HUD can answer locally answers in the same frame | Home HUD R2, Game Feel; Run HUD R10; ADR-0009 D2 |
| **Zero GC when nothing changes** | 0 B on any frame with no displayed text change; text written only when its displayed value changes; pre-built strings and `DigitStrip` numbers | ADR-0009 D6; Home HUD R15.2 |
| **Keyboard-complete, mouse-complete** | Every screen works with keyboard alone and with mouse alone; the mouse is never required | Home HUD R10.3; Menus & Settings R9 |

### How to Use This Library

**Designing a screen**: browse the Pattern Catalog Index first. Reference a
pattern by its name ("the Unpack button uses Greyed-but-Focusable Button").
If nothing fits, add the pattern here before or with the screen spec that
needs it; do not specify a one-off.

**Implementing a screen**: the pattern's Specification and Accessibility lines
are the requirements; its Source line points at the binding GDD rule or ADR
decision, which wins if this file and the source ever disagree (then list the
disagreement here).

**Reviewing a screen spec**: every interactive element must name a pattern or
carry its own full interaction specification. "The usual way" is not a
reference. Every screen must state its Pause / Back behaviour (Back / Escape
pattern) and its initial focus (Focus Graph Navigation).

**Updating a pattern**: search `design/ux/` for its name, list the screens
affected, and change this file with (or before) the implementation. A rule
that comes from a GDD changes in the GDD first.

**Status values**: **Draft** (specified, not implemented), **Stable**
(implemented and validated on a shipped screen), **Deprecated**. Every pattern
is Draft at version 1.0.

---

## Pattern Catalog

Patterns are grouped by family. **Milestone** is when the pattern is first
needed (MVP, Vertical Slice = VS, Alpha); "Used In" names the planned UX
specs from Home HUD & Panels UI Requirements, Run HUD UI Requirements and
Menus & Settings UI Requirements (none exists yet except `hud.md`, being
written).

### Pattern Catalog Index

| # | Pattern Name | Category | Description | Used In (Screens) | Milestone | Status |
|---|---|---|---|---|---|---|
| 1 | Bound Key Label | Input | Shows an action's current binding by the player's own key name (or glyph) beside a verb | Prompt, hint strip, seam prompt, panel hint strips, rebinding, captions of keys | MVP | Draft |
| 2 | Focus Graph Navigation | Navigation | One focused element per panel or menu, moved only by Navigate through a project focus graph | Every panel, every menu and dialog | MVP | Draft |
| 3 | Pointer Hover and Click | Input | Mouse moves focus only on real movement or a click; Click acts on the element under the cursor | Every panel, menu and dialog | MVP | Draft |
| 4 | Back / Escape | Navigation | Pause / Back means one thing per context; Escape always works and is reserved | Every screen and HUD mode | MVP | Draft |
| 5 | Confirm and Activation | Input | Confirm (Enter, reserved) acts on the focused element; Click on the clicked one | Every panel, menu, dialog, death screen | MVP | Draft |
| 6 | Fresh Press (Latch) | Input | A control already held when a context or overlay starts counts only after release and a new press | Panels, menus, death screen, unpack show, cursor capture | MVP | Draft |
| 7 | One Press, One Step | Input | No key auto-repeats; holding an arrow moves focus once | Focus graphs, build bar, sliders | MVP | Draft |
| 8 | Interaction Prompt | Game-Specific | One centre prompt for the arbiter's winner: key and verb, or a dimmed state; the seam readout variant | Home HUD, Run HUD | MVP | Draft |
| 9 | Target Rim | Game-Specific (world) | Cream rim on the target the prompt names; drawn in the world, not UI | Home HUD, Run HUD (world views) | MVP | Draft |
| 10 | Deliberate Hold Ring | Feedback | A centre ring fills with hold progress; release cancels; grace bridges a slip | Build mode (Remove Piece) | MVP | Draft |
| 11 | Arm Then Confirm | Input | A deliberate hold as two spaced presses on the same target | Build mode | Alpha | Draft |
| 12 | Hold-or-Toggle Action and Toggle Marker | Input / Feedback | Sprint and Use Tool (Sneak later) are hold or toggle; a marker in shape and word shows a latched toggle | Home HUD, Run HUD | MVP | Draft |
| 13 | Cursor Capture Hint | Input | "Click or press any key to look" until the cursor is captured; the capturing press does nothing else | Home HUD, Run HUD | MVP | Draft |
| 14 | Control Hint Strip | Feedback | Bottom-left list of the context's live actions with their keys; fades on foot, stays elsewhere | Home HUD, Run HUD, panels | MVP | Draft |
| 15 | Feedback Line | Feedback | One line under the crosshair for the result of the last press; newest wins; repeats merge | Home HUD, Run HUD; panel message line | MVP | Draft |
| 16 | Refusal Message | Feedback (error) | A refused request shows the owner's plain-words reason where the press was made | Feedback line, panel message lines, launch prompt, pause menu | MVP | Draft |
| 17 | Notice Card (home) / Priority Notice Line (run) | Feedback | Unprompted news below the forecast; a small queue; on a run, danger replaces chatter | Home HUD, Run HUD | MVP | Draft |
| 18 | Statement | Feedback | Grey plain-text report in the lower third; not modal; minimum read time; kept for re-reading | Home HUD, home pack panel | MVP | Draft |
| 19 | Busy Cue | Feedback (loading) | Hourglass and "One moment…" for a press during a wait; at least 1.5 s; restarts, never stacks | Home HUD, Run HUD | MVP | Draft |
| 20 | Save Status | Feedback | "Saving…" and "Unsaved changes" bottom left, never on the feedback line | Home HUD, Run HUD | MVP | Draft |
| 21 | Caption Line | Feedback | Bracketed source-and-direction text for danger sounds, bottom centre, at most 3 lines | Home HUD, Run HUD | Alpha | Draft |
| 22 | Idle-Fading Element | Feedback / Layout | Shown at once on news, fades after an idle time; never fades in | Pack box, hotbar (run), hint strip | MVP | Draft |
| 23 | One-Shot Pulse and Warning Pulse | Feedback | A single outline pulse for an event; a slow (≤ 2 Hz) pulse only for warnings | Pack full, empty-hands Use Tool, storm card, low oxygen | MVP | Draft |
| 24 | Fixed-Width Number and Count-Up | Data Display | Numbers in fixed-width digit cells that never jitter; gains pop and count up | Pack box, stash worth, have counts, countdown | MVP | Draft |
| 25 | Panel Frame (modal, at home) | Modal / Layout | Title, status line, columns, message line, hint strip; world dimmed; one panel at a time | Stash, workbench, home pack, Repair, launch prompt | MVP | Draft |
| 26 | Non-Modal Run Panel | Overlay / Layout | The panel frame in the lower half on a run; the player can still move | Run Pack panel | MVP | Draft |
| 27 | Slot Row / Slot Grid | Data Display / Input | Item rows and slots with icon, tier mark, count and worth; focus keeps its position when a slot empties | Stash, pack, tools, workbench, Run Pack | MVP | Draft |
| 28 | Greyed-but-Focusable Button vs Disabled Button | Input | A greyed button takes focus and repeats its reason on Confirm; a disabled one is skipped | Stash (Unpack), Repair | MVP | Draft |
| 29 | Stacked Layout Tabs | Layout / Navigation | Columns become tabs when they do not fit; Navigate past an edge switches tab | Every multi-column panel at large UI scale | MVP | Draft |
| 30 | Quick Move and Alternate Click | Input | Panel shortcuts: move a stack to the other container, or the owner's second action | Stash, workbench, Run Pack | MVP | Draft |
| 31 | Have / Need Line | Data Display | Cost as icon and count, the have count, a tick when met, a cross after what is lacking | Workbench, Repair, build bar | MVP | Draft |
| 32 | Cycling Selector Bar | Input / Data Display | One row of choices; the choice moves by step and wraps; marked by outline and raise | Build bar, hotbar | MVP | Draft |
| 33 | Held-to-Speed Sequence | Feedback / Overlay | A reward sequence that is never skipped but runs faster while a key is held | Stash unpacking | MVP | Draft |
| 34 | Menu Screen Stack | Navigation | Title, pause, Options/Settings pages push and pop; Escape goes back one; top of pause resumes | Title, pause menu, Settings | MVP | Draft |
| 35 | Confirmation Dialog | Modal | Names the consequence; the safe choice focused first; pauses in solo | Quit dialogs, New game | MVP | Draft |
| 36 | Blocking Notice Dialog | Modal (error) | A dialog with only resolution actions (no cancel) for failures | Failed save, refused screens, data error | MVP | Draft |
| 37 | Timed Revert Prompt | Modal | "Keep these settings? Reverting in 15"; anything but Keep restores | Video settings | VS | Draft |
| 38 | Setting Row | Input | One option: name, value, one-line description beside the focused row, Reset to default; toggle, stepper or choice | Options page (MVP), Settings pages, first-launch screen | MVP | Draft |
| 39 | Key Rebinding Row | Input | Listen for a key; swap or cancel on conflict; reserved keys shown | Controls page | VS | Draft |
| 40 | Preset Button | Input | Sets a listed group of options at once; never locks them | Comfort page | Alpha | Draft |
| 41 | Outcome Screen (Death Screen) | Modal / Feedback | Cause and loss in grey over the drained HUD; dismiss only after a minimum time, by a fresh press | Death screen | MVP | Draft |
| 42 | Spoken Menu Element | Accessibility | With the menu screen reader on, focus changes speak name, value and description | Menus, dialogs, first-launch, settings; statements, death screen, Unstuck | Alpha | Draft |

**Template patterns not used, and why** (so a later spec does not reach for
them by habit):

| Template pattern | Status in Star Haul | Why |
|---|---|---|
| Dialogue Box | Not used | No spoken dialogue or NPC conversation (Audio R1 has no voice bus) |
| Damage Number | Not used | Damage reads from the health arc, edges and chevron (Run HUD R2, R6) |
| Minimap, Quest / Objective Tracker, waypoints | Forbidden | Run HUD R1: no minimap, compass, markers or run clock; the beacon is the navigation aid |
| Tooltip (hover-delay popup) | Replaced | Each setting's one-line description shows beside the focused row (A&O R1); slot details show in the row itself |
| Dropdown / Select | Not designed | Discrete choices (window mode, crosshair, layout) are Setting Row choice steppers; no GDD asks for a dropdown (Gap G3) |
| Input Field (text entry) | Not used | No text entry in any GDD (no naming, no search) |
| Screen Push slide animation | Replaced | Menu screens swap in place with the 0.12 s panel open (Menu Screen Stack) |
| Optimistic UI | Forbidden | Home HUD R2: nothing changes until the change list returns (tool select only predicts the hotbar outline, Tools & Gear) |
| Ability / Skill Icon | Not used until Tier 3 | No abilities; the hotbar is a Cycling Selector Bar |

---

## Animation Standards (this project)

Only values a source states. Anything not listed is "instant".

| Animation | Duration | Notes | Source |
|---|---|---|---|
| Panel open | 0.12 s: frame scales 96% → 100% and fades in; world dim fades to `world_dim` over the same 0.12 s | Back during the open animation closes it | Home HUD Visual/Audio, Game Feel |
| Panel close | 0.08 s | | Home HUD Game Feel |
| Notice card / notice line slide | 0.2 s down, stays, slides up | Reduce motion: no slide | Home HUD Visual/Audio; Run HUD Visual/Audio |
| Preview line change | 0.15 s cross-fade, no bounce | | Home HUD Visual/Audio |
| Feedback line exit | Fades out over `fade_s` (0.5 s) | | Home HUD Visual/Audio |
| Pack box and hint strip idle fade | `fade_s` (0.5 s) after `pack_idle_s` / `hint_fade_s` (6 s); `run_pack_idle_s` 6, `hotbar_idle_s` 4 on a run | Shown at once on news, never faded in | Home HUD F3, F4; Run HUD tuning |
| Focus move, build-bar choice | Same frame, no tween | Rim and corner notch move at once | Home HUD Visual/Audio |
| Storm card pulse | ≤ 2 per second, first 3 s only | Removed by Reduce motion | Home HUD R3 |
| Low oxygen pulse | ≤ 2 Hz | Oxygen owns rate; CI limit 2 Hz (A&O F6) | Art bible Section 7; A&O F6 |
| Death drain | 1.0 s (`death_drain_s`), curve `max(0, 1 − t / death_drain_s)` | A fade, never a flash; kept under Reduce motion | Run HUD R8; Visual Feedback & Lighting F5 |
| Unpacking show | Stash F2's time (`unpack_step_s`, `unpack_max_s`); ×`unpack_fast_mult` (4) while held | Reduce motion: no fly-in, total ticks in place, same length and pops | Home HUD R11, Visual/Audio |
| Arming | Hold ring shows full and blinks once | One blink, within F6 | A&O Visual/Audio |
| Saving… | Slow three-dot cycle | | Home HUD Visual/Audio |
| Ceiling | No animation longer than 0.25 s except the unpacking show and the storm card's pulse | | Home HUD Visual/Audio constraints |

**Reduce motion** (MVP): every slide, scale and pulse above becomes an instant
state change; fades, the death drain and every change of state remain
(ADR-0009 D10). **Clock**: all of the above run on the HUD clock and stop in
Menu and while Paused (ADR-0009 D5).

---

## Sound Standards (this project)

Event categories only; the sounds themselves are Audio's. The rule that
governs them: **never sound alone** (Audio R4) — every sound here also has
its visual pattern.

| Interaction event | Sound category | Source |
|---|---|---|
| Focus moves | A quiet tick | Home HUD Visual/Audio |
| Build bar choice moves | A soft click per step | Home HUD Visual/Audio |
| Panel opens / closes | Soft open / close sounds | Home HUD Visual/Audio |
| Notice card appears | A soft tick; rank-1 run notices carry their owners' sounds | Home HUD, Run HUD Visual/Audio |
| Storm on the way | Storms' cue, once | Home HUD R3 |
| Feedback line, refusal | The owner's sound only (pick, refusal tick); the line itself is silent | Home HUD Visual/Audio |
| Pack full | A short full-pack thud | Run HUD Visual/Audio |
| Unpacking | One pop per ore, pitch rising slightly with the count | Home HUD Visual/Audio |
| Deliberate hold, arming | Input's hold tick | A&O Visual/Audio |
| Dialog opens | A soft prompt tone | Menus & Settings Visual/Audio |
| Settings changes | UI ticks | Menus & Settings Visual/Audio |
| Statement, busy cue, death screen | None (the storm or the death already sounded; death is silence) | Home HUD, Run HUD Visual/Audio |

---

## Patterns

Each entry: **Category**, **Used In**, **Milestone**, **Source**, then
Description, Specification, Accessibility, When to Use / When NOT to Use.

### Family 1 — Input and Focus

#### 1. Bound Key Label

**Category**: Input · **Used In**: interaction prompt, seam prompt, control
hint strips, panel hint strips, rebinding rows · **Milestone**: MVP ·
**Source**: Input R6, UI Requirements 1; ADR-0006 D5; ADR-0009 D6; A&O R9.

**Description**: Wherever the UI tells the player which key does something,
it shows the action's **current binding** by the name the player's own
keyboard layout gives that key, beside a verb: "E  Gather", "[Use Tool]
Drill", "X (hold)  Remove".

**Specification**:
- The label is `BindingDisplayName(ActionId, part)`; never a hard-coded
  letter. Defaults are bound by key position, so W A S D reads "Z Q S D" on
  AZERTY.
- Updates the frame a rebind is applied (Input UI Requirements 1).
- Lines are pre-built per (verb, binding name) and rebuilt only when
  bindings or the catalog change (zero GC).
- Hold actions say so in the label ("holding X"); the verb is a whole-line
  template, never key + suffix concatenation.
- From Alpha: gamepad glyphs while the last input was a gamepad; one-handed
  layouts change the names automatically (they are just bindings).

**Accessibility**: the verb is always text (never an icon alone); the key
name is text at the floor size.

**When to Use**: any time a key is named. **When NOT to Use**: inside
statements or captions about the world (they describe what happened, not
what to press).

---

#### 2. Focus Graph Navigation

**Category**: Navigation · **Used In**: every panel, menu, dialog, the
first-launch screen · **Milestone**: MVP · **Source**: Home HUD R10.3;
Menus & Settings R9; ADR-0009 D4.

**Description**: Exactly one element is focused at a time. Focus moves only
through the screen's **focus graph**, a pure C# graph of nodes with
up/down/left/right neighbours, column and tab membership, and a focusable
flag, drawn per screen in its UX spec. Navigate (arrow keys) is read from
Input's snapshot; UI Toolkit's built-in navigation never runs.

**Specification**:
- **Step**: Navigate moves within a column, and across columns at the
  column edges (and across tabs in the stacked layout, pattern 29).
- **Initial focus**: the owner's choice (Stash: Unpack when the pack holds
  ore or materials; dialogs: the safe choice; title: Continue), else the
  first focusable node. Every screen spec must state it.
- **Disabled nodes** are skipped and never take focus (pattern 28).
- **Emptied slot**: focus stays on that slot position; **shrinking list**:
  focus moves to the last row.
- **Focus mark**: cream rim **and** a shape change (a corner notch), moving
  in the same frame as the press; a quiet tick.
- Engine elements are `focusable` with `tabIndex = -1`; the graph mirrors
  its focus with `Focus()` for `:focus` styling. `EventSystem.
  sendNavigationEvents = false` and a root KeyDown/KeyUp swallow keep OS keys
  (Tab, Space) from acting on elements.
- **Only one handler** answers Navigate per screen.

**Accessibility**: focus is always visible while a panel or menu is open;
rim plus shape (never colour alone); keyboard-complete (A&O AC 18 reads focus
from this graph when the screen reader is on, pattern 42).

**When to Use**: every screen with more than one interactive element.
**When NOT to Use**: HUD elements in On Foot or Build (no focus there; the
prompt and bars follow the world, not a focus).

---

#### 3. Pointer Hover and Click

**Category**: Input · **Used In**: every panel, menu, dialog · **Milestone**:
MVP · **Source**: Home HUD R10.3; ADR-0009 D4 (pointer-only module); Input R1,
R4.

**Description**: The mouse works everywhere the keyboard does, without ever
fighting it.

**Specification**:
- Pointer actions (Point, Click, `AlternateClickPointer`) reach UI Toolkit
  through `InputSystemUIInputModule`; they are enabled only in Panel, Run
  Pack and Menu. On the death screen Click is live too, read from Input's
  snapshot as a latched dismiss press, not through the UI module (Input R1,
  latch rule; L2 resolved).
- **Hover moves focus only on real movement** (`deltaPosition` non-zero) or
  a press; a resting pointer never takes focus back from the keyboard, even
  when a layout change slides an element under it.
- Click acts on the element under the cursor; a Click with Quick Move's
  modifier held is a Quick Move (pattern 30).
- A mouse button held when a panel opens produces no click (a click needs
  down and up on the same element), so Click needs no latch.

**Accessibility**: never required (keyboard-complete); hover is never the
only way to reveal information.

**When NOT to Use**: no hover-only reveals, no drag-and-drop (no GDD designs
dragging; moves are Click, Confirm or Quick Move).

---

#### 4. Back / Escape

**Category**: Navigation · **Used In**: every screen and HUD mode ·
**Milestone**: MVP · **Source**: Input R2 (Pause / Back table), R4, R7;
Menus & Settings R2, R9; Run Flow R7.

**Description**: Pause / Back is one action with one meaning per context.
Escape is always one of its bindings and can never be bound to anything
else; P is an ordinary second binding.

**Specification**:

| Context / screen | Pause / Back does |
|---|---|
| On Foot | Opens the pause menu (pauses, solo) |
| Build | Leaves build mode; a second press opens the pause menu |
| Panel, Run Pack | Closes the panel; never sends a request |
| Launch prompt | Stay (Run Flow R2) |
| Death screen | Opens the pause menu; it is **not** a dismiss press |
| Frozen | Opens the pause menu where pause is allowed; otherwise raises the busy cue (pattern 19) |
| Menu: any sub-screen or dialog | Goes back one screen / the safe choice |
| Menu: top of the pause menu | Resumes |
| Rebinding listening | Cancels the listen |
| Timed revert prompt | Counts as "anything else": reverts (pattern 37) |
| First-launch "Before you start" | Same as Start: keeps what is shown (A&O R2) |

- A panel also closes on the action that opened it (Interact for a stash or
  workbench, Open Pack for the pack), whatever it is bound to: the
  **close-only** actions.
- In Menu, Escape reaches the menu only through Pause / Back; the UI's own
  cancel is unbound, so one press never goes back twice.

**Accessibility**: the player can always reach and leave the menu (Escape
reserved); every screen spec states its Back result.

**When NOT to Use**: never give Back a destructive meaning; a screen with no
back (blocking dialog) does nothing on Back rather than navigating away.

---

#### 5. Confirm and Activation

**Category**: Input · **Used In**: panels, menus, dialogs, death screen ·
**Milestone**: MVP · **Source**: Input R2, R7; ADR-0009 D4; Menus & Settings
R9.

**Description**: Confirm acts on the focused element; Click acts on the
clicked element. Main Enter is reserved for Confirm (numpad Enter stays free);
F is the keyboard "do it" key elsewhere (Use Tool, Place, Quick Move).

**Specification**:
- Confirm is read from Input's snapshot (latched, delivered once); it is live
  in Panel, Run Pack, Menu and the death screen only.
- Every activation calls the owner's handler; the screen decides no rule and
  changes nothing until the change list or refusal returns (pattern 16).
- One-handed layouts add a second Confirm binding (Space / '), Enter still
  works (A&O R8).

**Accessibility**: Enter always confirms; a focused greyed button answers
Confirm with its reason (pattern 28).

---

#### 6. Fresh Press (Latch)

**Category**: Input · **Used In**: entering any context, panels, menus, death
screen, unpacking show, cursor capture, focus return · **Milestone**: MVP ·
**Source**: Input R5, R11; ADR-0006 D4; ADR-0009 D4, D8; Run Flow R7.

**Description**: A control already held when it becomes live does nothing
until released and pressed again, so no effect ever starts unseen.

**Specification**:
- Applies on every context change, on window focus return, on cursor capture
  and at the start of the unpacking show (which records the Panel buttons held
  at its start).
- A held Navigate key (an arrow held for Turn) does not step focus on entering
  a panel; a Confirm held from before does not dismiss the death screen.
- Exceptions (not latched): axes (Move, Look keep working), hold-mode Sprint
  and Sneak (follow the key) except when leaving a home panel (Shift was most
  likely for Quick Move).
- A context change or focus loss also releases held buttons (a Remove hold is
  cancelled, a toggled Use Tool turns off). No press is buffered across a
  context change.

**When to Use**: built into Input; screens get it for free by reading the
snapshot. A screen spec should only state where a pattern relies on it.

---

#### 7. One Press, One Step

**Category**: Input · **Used In**: focus graphs, build bar `[` `]`, setting
steppers and sliders · **Milestone**: MVP · **Source**: Input R2 (no
auto-repeat); ADR-0009 D4; Menus & Settings R9.

**Description**: No key auto-repeats. Holding an arrow moves focus one step;
another step needs another press. Sliders step by one per press, by
`slider_big_step` (10) while Input's **Big Step** modifier is held (Left
Shift by default, Input R2; L5 resolved).

**Exception**: "Repeat gather while held" (Alpha, A&O R7) lets Gathering
repeat on a held Interact over gather spots only; Input still delivers one
press.

**Accessibility**: a tremor or slow release never runs a list away; the big
step keeps long ranges (volume 0 to 100) reachable.

---

### Family 2 — World Interaction

#### 8. Interaction Prompt

**Category**: Game-Specific (Context Action Prompt) · **Used In**: Home HUD,
Run HUD (`design/ux/hud.md`) · **Milestone**: MVP · **Source**: Home HUD R4
(the shared pattern; UI Requirements 3 places it here); Run HUD R1;
ADR-0006 D6 (arbiter, Presence offer); Gathering R2, R3; Pack R4; Mining R2;
Run Flow R6.

**Description**: One line at the centre, under the crosshair, naming what
Interact (or, for a seam, Use Tool) will do to the thing the player is
looking at. At most one prompt at a time; it appears and disappears in the
frame the target changes.

**Specification**:
- **Which target**: the HUD reads `IInteractArbiter.TryGetWinner` each frame
  after the arbiter resolves (On Foot only). Ranking (ADR-0006 D6, smallest
  key wins): tier (in-range Surface or Volume, then **Presence**, then
  out-of-range) → effective distance (Surface gets `volume_margin_m` 0.6 m
  over a gather Volume) → kind (Volume before Surface on a tie) → owner
  (Pack, Stash, Crafting, rack, Run Flow, Gathering) → target id.
- **Shown only** when the winner is in range, actionable-or-dimmed by the
  owner's style, and its prompt style is not None.
- **States**:

| State | Shows | Press does |
|---|---|---|
| Target valid, in range | Cream rim on the target (pattern 9) + Bound Key Label and verb: "E  Gather", "E  Open stash", "E  Use workbench", "E  Pick up [item] × [n]" | Winner's owner gets the press once |
| Presence (run exit) | "E  Leave with [worth]" — **only when nothing in reach is looked at** | Extracts (no hold, no confirmation, Run Flow R6) |
| In range, pack full for that spot | Dimmed **"Pack full"**, no key label, rim still shown | "No room" on the feedback line, locally |
| Out of range | No rim, no prompt | "Too far" on the feedback line, locally for a gather spot |
| Non-actionable winner (e.g. during a gather lock) | No prompt | The press is swallowed; no lower offer gets it |
| Build, Panel, Menu, Frozen | No prompt | (Interact means leave Build / close-only / nothing) |

- **Seam readout variant** (run; Mining R2, Use Tool not Interact): "[Use
  Tool]  Drill · Gild ◆◆ · 4 left · 35 each"; drill too weak: "Gild ◆◆◆ ·
  Needs a better drill" with no key; no drill in hand: ore, tier mark, pieces
  left and worth, no key; empty seam: nothing. The drilling arc shows
  progress while drilling. When a seam and an Interact target are both
  live, the arbiter's winner shows; the seam readout shows only when there is
  no winner to show (Mining R2, per ADR-0006 §6; L6 resolved).
- Per-frame element (it follows the view ray), writing cached lines only.
- No slide or fade: appears and leaves in place.

**Accessibility**: key name plus verb in text; the rim is shape, not colour
alone; the dimmed state uses words ("Pack full"), not just opacity; prompts
never cover the ring or the forecast (centre only).

**When to Use**: any world target the player acts on with Interact, and the
seam readout. **When NOT to Use**: Build mode (the ghost and the feedback
line carry it); information the player did not aim at (that is a notice).

---

#### 9. Target Rim

**Category**: Game-Specific (world) · **Used In**: home and run world views ·
**Milestone**: MVP · **Source**: Home HUD R4; ADR-0009 D9 (not UI: ADR-0010
home, ADR-0012 run); Building (hover outline on a Remove target).

**Description**: The cream rim on the prompt's target (for a gather spot, on
the pile). It is world rendering, listed here so screen specs reference it
consistently. Building's **hover outline** on the piece Remove Piece targets
is the same idea in Build: a pattern, not colour alone.

**Specification**: shown exactly when the prompt shows a valid in-range
target (and in the dimmed Pack full state); never through `InteractBlock`
geometry; Stronger threat outlines (Alpha) are a different thing (magenta,
threats only) and never appear on targets.

---

#### 10. Deliberate Hold Ring

**Category**: Feedback (progress) · **Used In**: Build mode (Remove Piece),
`design/ux/build-mode.md` · **Milestone**: MVP · **Source**: Input R9, F2,
Game Feel; A&O F1; ADR-0009 D9 (the ring is UI, centre, L0); Building R6.

**Description**: For an action a design makes deliberate, a ring at the
centre fills from the first frame of the hold to full at `hold_eff_s`; the
action fires once when it fills.

**Specification**:
- Progress `= clamp((now − pressed_at) / hold_eff_s, 0, 1)`, real time;
  `hold_eff_s = clamp(hold_duration_s × hold_mult, 0.2, 3.0)` (Remove Piece
  0.6 s; `hold_mult` 1 until Alpha).
- Release before full cancels with no effect; a release shorter than
  `hold_release_grace_s` followed by a re-press continues (the ring does not
  restart).
- A context change, focus loss or the target changing cancels at once.
- No toggle exists for a deliberate hold (the hold is the safety); its
  alternative is Arm Then Confirm.

**Accessibility**: Hold time ×0.5 to ×3 (Alpha); release grace protects
against tremor; the ring's fill is shape, with Input's hold tick.

**When NOT to Use**: drilling (a plain hold-or-toggle action, pattern 12) or
any charge action (Tier 3 strike; fires on press).

---

#### 11. Arm Then Confirm

**Category**: Input · **Used In**: Build mode · **Milestone**: Alpha ·
**Source**: A&O R6, Visual/Audio; Input R8 (Disarm), R9.

**Description**: With Holds set to arm then confirm, a deliberate hold
becomes two presses on the same target.

**Specification**:
- First press **arms**: the hold ring shows full and blinks once (an *armed*
  flag, distinct from "done"); feedback line "Press again to confirm"; hold
  tick.
- Second press of the same action within `arm_window_s` (3 s) fires it, only
  if the arming press was released and the second starts ≥ `arm_min_gap_s`
  (0.25 s) after; a press inside the gap is ignored and does not disarm.
- Disarms with no effect: window ends, another Button action, context change,
  focus loss, or the owner's `Disarm` when the aim leaves the target. Moving,
  looking, Sprint and Sneak never disarm.

**Accessibility**: one press never removes anything; a tremor's double press
never confirms.

---

#### 12. Hold-or-Toggle Action and Toggle Marker

**Category**: Input / Feedback · **Used In**: Home HUD, Run HUD; Options page
· **Milestone**: MVP (marker per Home HUD UI Req. 10) · **Source**: Input R5,
R8 (Sprint mode, Use Tool mode, ClearToggle); Home HUD UI Requirements 10;
Run HUD UI Requirements 4.

**Description**: Sprint and Use Tool (and Sneak from Tier 2b) are hold by
default, toggle by setting. A latched toggle shows a **small marker by the
hotbar in shape and word**, never colour alone.

**Specification**:
- Toggle: one press on, the next off. Sprint resets on Panel or Menu (not
  Frozen); a toggled Use Tool turns off on any context change and is never
  restored; ClearToggle ends one at once (a stop, a tool change).
- The marker appears the frame the toggle latches and leaves the frame it
  clears.
- Never applies to deliberate holds or charge actions.

**Accessibility**: the setting is on the MVP Options page; the Motor preset
turns both toggles on (Alpha).

---

#### 13. Cursor Capture Hint

**Category**: Input · **Used In**: Home HUD, Run HUD · **Milestone**: MVP ·
**Source**: Input R11, UI Requirements 5.

**Description**: Before the cursor is first captured (and after a focus
loss), the screen shows "Click or press any key to look". Any key or click
captures it; **that press fires no action**. Pause / Back never captures; it
always pauses.

**Specification**: returning from Panel, Menu or Frozen recaptures without a
press while focused; the first mouse delta after capture is discarded so the
view never jumps.

---

#### 14. Control Hint Strip

**Category**: Feedback · **Used In**: Home HUD, Run HUD, panel frames ·
**Milestone**: MVP · **Source**: Input UI Requirements 1; Home HUD R1, R5, F4,
UI Requirements 10; Run HUD UI Requirements 4.

**Description**: Bottom left, the active context's live actions with their
Bound Key Labels ("B  Build", "Tab  Pack", "holding X  Remove").

**Specification**:
- Lists only actions that apply here (no B on a run); their keys still
  answer and refuse.
- Always shown in Build, panels, Frozen and Menu; on foot it fades after
  `hint_fade_s` (6 s) and returns on news (context, equipped tool, prompt or
  binding change: pattern 22).
- Tool hint: with the hammer on foot, "[Use Tool]  Repair" and the damaged
  count, or "Nothing needs repair" (Home HUD R5).
- Pre-built per (context, equipped tool); updates the frame a rebind applies.

**Accessibility**: never below the 16 px floor; on the slate backing (opaque
with Solid HUD backing).

---

### Family 3 — Feedback

#### 15. Feedback Line

**Category**: Feedback · **Used In**: Home HUD, Run HUD; the panel message
line uses the same rules · **Milestone**: MVP · **Source**: Home HUD R6, F2;
Run HUD R5; Gathering R5; Session & Authority UI Requirements 1.

**Description**: One line under the crosshair for every short, press-bound
message: results ("+3 Rocks", "+1 Stick (pack full)"), refusals, hints
("Pack full", "Too far", "Tank full", "No canister", "Already in use").

**Specification**:
1. Newest replaces the one showing (feedback always describes the last
   press).
2. Stays `t_msg = clamp(0.8 + words × 0.25, 1.5, 5)` s; an accepted gather
   without "(pack full)" stays `result_text_s` (1.0 s).
3. Same text within `repeat_merge_s` (1 s, real time) is not shown again;
   its timer restarts.
4. In Build, a refused ghost's reason holds the line with no timer; a timed
   message replaces it and the reason returns when it ends.
5. Plain words; materials named, never coloured.
6. Cream text on a slim slate strip; fades out over `fade_s`; silent (the
   owner's sound plays).
7. Save *state* never goes here (pattern 20).

**Accessibility**: words not colour; length-scaled time (see Open Question
A2 in the accessibility doc: below a 5 s floor for short lines).

**When NOT to Use**: news the player did not cause (Notice Card), reports
that must be read (Statement), anything over ~16 words (Statement).

---

#### 16. Refusal Message

**Category**: Feedback (error state) · **Used In**: feedback line, panel
message lines, launch prompt message line, pause menu · **Milestone**: MVP ·
**Source**: Session & Authority UI Requirements 1; Home HUD R2, R6; Run Flow
R3, R11; Menus & Settings Edge Cases; Stash R5.

**Description**: A refused request reaches the player as the **owner's**
reason, near the action, in the frame the refusal arrives.

**Specification**:
- Where: on foot or in Build, the feedback line; in a panel, its message
  line; on the launch prompt, its message line ("Take at most 2
  canisters"); on the pause menu, a message line with the menu staying open
  ("Not now: something is close").
- What is shown: reasons the owner marks as shown, "Saving…" (as the reason a
  press was refused; it also starts the save indicator), and "Can't do that
  here" for a wrong-place action. Not shown (logged only): Not now (unless
  the owner words it), Paused, Unknown player, Malformed, Duplicate, Internal
  error (development builds show Internal error).
- Repeats within 1 s show once.
- Tone: plain and specific, never blaming ("Needs a wall below", "Empty it
  first", "Blocks the doorway", "Keep the landing spot clear").

**Accessibility**: a refusal always has visible words; a key never "does
nothing" (Home HUD Game Feel: no input ignored without a visible answer).

---

#### 17. Notice Card (home) / Priority Notice Line (run)

**Category**: Feedback (toast) · **Used In**: Home HUD, Run HUD ·
**Milestone**: MVP · **Source**: Home HUD R7, F2; Run HUD R4, F4; ADR-0009 D7
(one `NoticeQueue` type).

**Description**: News not tied to the last press, top centre under the
forecast: "Storm on the way", "Unstuck", the bindings-reset notice, "The
stash was lost in the storm"; on a run, "Something bigger is coming", "Storm
at home in m:ss, Strong", zone names.

**Specification**:
- Slides down 0.2 s, stays `t_card = max(t_msg, notice_min_s)` (3 to 5 s),
  slides up; a soft tick.
- **Home form**: at most `notice_queue_max` (3) waiting; a fourth drops the
  oldest waiting, never the showing; "Storm on the way" jumps to the front;
  held while the unpacking show plays.
- **Run form**: ranks 1 danger, 2 state, 3 place. A higher rank replaces the
  showing one at once (dropped, not queued); one queue ordered by rank then
  arrival (publish order within a tick); ranks 2 and 3 go stale after
  `notice_stale_s` (6 s), rank 1 never; when full, the oldest of the lowest
  priority drops (or the arrival, if it is lowest).
- Timers on the HUD clock; nothing expires under the pause menu.
- Storm card pulses ≤ 2 Hz for its first 3 s only.

**Accessibility**: the forecast, clocks and statements persist, so no card is
the only carrier of an actionable fact; "Unstuck" is also read by the screen
reader and captioned (A&O R11).

**When NOT to Use**: a press result (Feedback Line); a loss report
(Statement).

---

#### 18. Statement

**Category**: Feedback (report) · **Used In**: Home HUD; home pack panel's
kept copies · **Milestone**: MVP (Milestone B for "While you were away") ·
**Source**: Home HUD R8, F6; ADR-0009 D7 (`StatementQueue`); A&O R11.

**Description**: A plain grey report on the slate panel, centre lower third,
with no softening: the storm aftermath ("The home held", or what was lost and
why), "While you were away: …", the abandoned-run notice.

**Specification**:
- **Not modal**: the player keeps moving and acting.
- Locked for `statement_min_read_s` (2 s); then a fresh press of a dismiss
  action dismisses it **and still does its own action**; or it leaves after
  `t_stmt = clamp(4 + 2 × lines, 10, 30)` s. Movement, Look and every other
  action never dismiss it. Dismiss actions per Home HUD R8: Interact and
  Back (Back also opens the pause menu, or leaves Build); Confirm is not live
  On Foot or in Build, so it is not a dismiss there (L1 resolved).
- At most `statement_hud_lines` (4) lines; longer ends "+n more · in your
  pack".
- Several due: one after another by kind (abandoned run, While you were away,
  storm aftermath), then by order raised.
- Waits (timer held) while a panel, Frozen or the unpacking show hides it.
- The last of each kind is kept in the home pack panel.
- Grey text holds ≥ 4.5:1 on slate; no icon, no colour, no sound.

**Accessibility**: read by the menu screen reader (A&O R11); dismissable but
re-readable; minimum read time protects slow readers.

**When NOT to Use**: anything that needs a decision (Confirmation Dialog).

---

#### 19. Busy Cue

**Category**: Feedback (loading) · **Used In**: Home HUD, Run HUD ·
**Milestone**: MVP · **Source**: Input R5 (trigger, floor); Home HUD R13;
Run HUD R9; ADR-0009 D7.

**Description**: When the player presses a fresh button during a wait
(Frozen), an hourglass outline and "One moment…" show at the centre on slate.

**Specification**: at most one busy event per `busy_cue_interval_s`; shown
at least `busy_show_s` (1.5 s); a new event restarts the timer, never stacks;
crosshair and prompts hide while Frozen; the forecast stays; silent.

**Accessibility**: icon plus text, never colour alone, readable at 200% UI
scale (Input R5's floor).

**When NOT to Use**: as a loading screen (scene loads have their own
Frozen state with "Saving…"; no spinner is designed for loads, Gap G8).

---

#### 20. Save Status

**Category**: Feedback · **Used In**: Home HUD, Run HUD · **Milestone**: MVP ·
**Source**: Home HUD R1, R13; Session & Authority F5, UI Requirements 2, 3.

**Description**: Small cream text above the hint strip: "Saving…" (with a
slow three-dot cycle) during waited writes, and a persistent "Unsaved
changes" after a failed home save until a save succeeds. Never on the
feedback line. Repeated failures escalate to a Blocking Notice Dialog
(pattern 36).

---

#### 21. Caption Line

**Category**: Feedback (accessibility) · **Used In**: Home HUD, Run HUD ·
**Milestone**: Alpha · **Source**: A&O R4, F2, F5, UI Requirements 2,
Visual/Audio.

**Description**: With Captions on, short bracketed text for Audio's cue
events at the bottom centre, above the hint strip and below the crosshair:
"[Burrower noticed you, behind]", "[Den stirring, left]", "[Oxygen low]".

**Specification**:
- Two settings: Warnings, or All danger cues (A&O R4's table).
- Source named; direction for positional sounds only; an occluded sound is
  "muffled" with its direction, never a distance or position.
- At most `caption_lines_max` (3), newest at the bottom; a cue already showing
  restarts its timer and updates its direction instead of adding a line; same
  text and direction within 1 s shows once.
- Stays `clamp(1.5 + 0.3 × words, 2, 6)` s.
- Same frame as the cue (a lagging caption is a warning that lies).
- Cream on an **always solid** slate strip (14.5:1); warnings prefixed with
  the warning triangle; Caption size 1.0 to 2.0 (default 1.25); base
  `design_px` not yet set (accessibility doc A4).

**Accessibility**: never covers the crosshair at any scale; never replaces a
warning's visual cue.

---

#### 22. Idle-Fading Element

**Category**: Feedback / Layout · **Used In**: pack box (home and run),
hotbar (run), hint strip (on foot) · **Milestone**: MVP · **Source**: Home HUD
F3, F4; Run HUD R1, tension (a), (d); art bible Section 7 decision
2026-11-26.

**Description**: An element that is fully shown the moment it has news and
fades away when idle, so the screen stays quiet when calm.

**Specification**:
- `alpha = 1` while `t_idle ≤ idle_s`, then falls to 0 over `fade_s` (0.5 s).
- **Any news resets it and shows it at once (no fade-in)**: the gain must be
  seen at the moment it happens.
- News per element: pack box — contents change, pack panel closed, Build
  entered (held at 0 in Build), and on a run **while oxygen is Low**; hotbar
  (run) — a tool change, a use, an empty-hands Use Tool; hint strip — context,
  tool, prompt or binding change.
- Never applied to the oxygen ring, health arc or forecast (always visible).

**When NOT to Use**: anything the player needs to decide on under a clock
(the ring, the forecast); the art bible's decision keeps those always on.

---

#### 23. One-Shot Pulse and Warning Pulse

**Category**: Feedback · **Used In**: pack full (box outline), empty-hands Use
Tool (equipped slot outline), storm card, low oxygen ring · **Milestone**: MVP
· **Source**: Run HUD R3, R1; Tools & Gear R5; Home HUD R3; Oxygen R3; A&O F6.

**Description**: Two distinct pulse uses: a **one-shot** outline pulse marks a
single event (pack full, a Use Tool press with nothing equipped); a slow
**warning pulse** (≤ 2 Hz) runs only on warnings (storm card first 3 s, low
oxygen ring segments).

**Specification**: one-shot = one pulse, with a word on the feedback line
where the owner gives one ("Pack full"); warning pulse ≤ 2 Hz (CI ceiling
2 Hz with > 10% luminance change, A&O F6). Reduce motion removes the pulse and keeps
the state (segments, triangle, words).

**When NOT to Use**: never pulse for reward or decoration ("nothing else
bounces").

---

#### 24. Fixed-Width Number and Count-Up

**Category**: Data Display · **Used In**: pack box worth, at risk and fill;
stash worth and "+N"; have/need counts; the storm countdown · **Milestone**:
MVP · **Source**: Art bible Section 7 (fixed-width digits, worth largest);
ADR-0009 D5, D6 (`DigitStrip`, countdown table); Home HUD F5, R11; Run HUD R3.

**Description**: Numbers that change often are drawn as fixed-width digit
cells so they never jitter and cost nothing to update.

**Specification**:
- Each digit cell is one of ten cached strings plus the game-language group
  separator ("1,250"); overflow form "999,999+".
- Worth is the largest text on screen (32 `design_px`), amber; at risk sits
  under it, smaller, cream.
- **Pop**: worth pops in the same frame a piece enters the pack.
- **Count-up** (unpacking): from old to new in step with one pop per ore,
  "+N" counting beside it.
- **Countdown**: `m:ss` of play time, minutes unpadded ("9:05"), never "0:00"
  or negative (shows "Due"), up to "180:00"; redraws only when the shown
  second changes, from a pre-built table.

**Accessibility**: values are text (screen-reader readable on panels);
counts carry a tick or cross where they mean "enough" (pattern 31).

---

### Family 4 — Containers and Panels

#### 25. Panel Frame (modal, at home)

**Category**: Modal / Layout · **Used In**: stash, workbench, home pack,
Repair panels; Run Flow's launch prompt; from Alpha the ship panel and
destination map; Market tabs (Full Vision) · **Milestone**: MVP · **Source**:
Home HUD R10, R11, R12, Visual/Audio, Game Feel; Menus & Settings R8 (dialogs
reuse the frame); ADR-0009 D1, D8; Input R4 (Panel context).

**Description**: One frame for every panel: title, the owner's status line,
the owner's columns, a message line and the panel's hint strip, on the slate
panel over a dimmed world. One panel at a time.

**Specification**:
1. **Open** in the frame the owner accepts (Interact on a stash or bench,
   Open Pack, Use Tool with the hammer for a partial repair). Input moves to
   Panel: modal, cursor freed, held controls latched, a toggled sprint reset.
   Opens in 0.12 s (scale 96% → 100%, fade in); the world dim (one slate
   element at `world_dim` 0.3) fades in with it; drawn ≤ 0.15 s after the
   press (Stash AC51).
2. **While open**: the forecast block, notices and save status stay above
   the dim; hotbar, pack box and crosshair hide; statements wait.
3. **Frame**: title (the piece's name or "Pack"); status line (Stash
   "Sheltered" / "Not sheltered"; Repair the damaged count); columns; message
   line (Feedback Line rules); hint strip (always shown).
4. **Focus**: Focus Graph Navigation; initial focus per owner.
5. **Close**: Back, the close-only actions (Interact, Open Pack), or Frozen.
   0.08 s. Closing never sends a request. Back during the open animation
   closes it.
6. **Live**: a change list touching what it shows redraws it while open; a
   panel never shows a stale number. If its piece is destroyed (stash fell,
   bench fell), it closes and a Notice Card says why; an emptied stash stays
   open showing empty rows and "Not sheltered".
7. Built once at start and refilled on open (first frame ≤ 2 ms).

**Accessibility**: keyboard-complete; message line words; panel text wraps to
two lines; at UI scale 2.0 on 1280×720 the columns become tabs (pattern 29).

**When NOT to Use**: on a run (Non-Modal Run Panel); for a choice that must
pause the game (Confirmation Dialog, which is Menu context).

---

#### 26. Non-Modal Run Panel

**Category**: Overlay / Layout · **Used In**: Run Pack panel · **Milestone**:
MVP · **Source**: Run HUD R7; Input R4 (Run Pack context); Pack R9;
ADR-0009 D8.

**Description**: The Panel Frame placed in the lower half on a run, **not
modal**: no world dim, the ring and forecast stay visible, and the player can
still Move, Sprint and Use Canister, because a full pack is exactly when
creatures hunt.

**Specification**: opened and closed by Open Pack (Tab) or Back; Look, Turn,
Look Up/Down and tools stop (the arrows serve Navigate); shows the 16 slots,
worth, at risk, the next-drop slot, and per-tool re-make hints; Alternate
Click (right mouse) or Drop Item (G) drops a slot; no Quick Move (no second
container); the pack box shows; the crosshair hides; Died or the Ending
write closes it.

---

#### 27. Slot Row / Slot Grid

**Category**: Data Display / Input (Inventory Slot) · **Used In**: stash rows,
pack slots, tool slots, workbench recipe list, Run Pack · **Milestone**: MVP ·
**Source**: Home HUD R10.3, R11; Stash R3 to R5; Pack R8, R9; art bible
Section 7 (tier mark).

**Description**: A focusable item container: empty, or icon + tier mark +
count (+ worth where the owner shows it).

**Specification**:
- **States**: empty (visible frame, still a focus target), filled, focused
  (rim + notch), and the owner's markers ("New" on a newly known recipe,
  makeable recipes listed first).
- Ore tier is shown by a **tier mark** (◆ pips), never saturation alone.
- When a focused slot empties, focus stays at that position; when the list
  shrinks below focus, focus goes to the last row.
- Stash rows: 24 rows then overflow rows (scroll rule: Gap G5).
- Activation per owner: Click / Confirm (move or craft), Quick Move, Alternate
  Click, Discard button on the focused slot (home pack panel: rock, sticks,
  surplus canisters only).

**Accessibility**: icon + name + count text; tier as shape; never drag-only.

---

#### 28. Greyed-but-Focusable Button vs Disabled Button

**Category**: Input · **Used In**: Stash Unpack (greyed), Repair button
(disabled) · **Milestone**: MVP · **Source**: Stash R5 table; Home HUD R10.3,
R11; ADR-0009 D4.

**Description**: Two different "can't press" states.

| | Greyed (focusable) | Disabled (non-focusable) |
|---|---|---|
| Example | Unpack: "Pack empty", "Nothing to unpack" | Repair with nothing damaged; "Fixes 0 of M" |
| Takes focus | Yes | No; Navigate skips it |
| Confirm / Click | Sends nothing; repeats its reason on the message line | Nothing |
| Label | Says why, in the button itself | Its normal label, greyed; the reason is on the panel |

**When to Use** greyed when the player needs to learn *why* from the button;
disabled when the reason is already shown beside it.

---

#### 29. Stacked Layout Tabs

**Category**: Layout / Navigation · **Used In**: any multi-column panel when
columns do not fit (UI scale 2.0 on a 1280×720 window) · **Milestone**: MVP ·
**Source**: Home HUD R10.3; ADR-0009 D4, D10.

**Description**: When columns do not fit side by side, they become tabs in the
same order with their titles at the top. Navigate past the left or right edge
switches tab exactly as it would cross columns. Quick Move still moves to the
other column and the message line says where the item went. The switch is
computed from the panel's width on open and on resize.

**When NOT to Use**: as a general tab bar for pages (Settings pages need
their own rule: Gap G1).

---

#### 30. Quick Move and Alternate Click

**Category**: Input · **Used In**: stash, workbench (Craft several), Run Pack
(drop) · **Milestone**: MVP · **Source**: Input R2; Home HUD R10.3, R11;
Stash R4; Crafting R4; Pack R5.

**Description**: Panel shortcuts the owner defines.

**Specification**:
- **Quick Move** (Panel only): F on the focused element, or a Click while its
  modifier (Left Shift, rebindable) is held. Stash: move the stack to the other
  container; workbench: Craft several.
- **Alternate Click**: right mouse on the clicked element, or G on the focused
  one (Panel). On a run G is Drop Item.
- A Shift held when the panel closes is latched, so closing does not start a
  sprint.

**Accessibility**: every shortcut also reachable by Navigate + Confirm or a
button; the mouse is never required.

---

#### 31. Have / Need Line

**Category**: Data Display · **Used In**: workbench inputs, Repair costs, build
bar costs and counts, launch prompt carry list · **Milestone**: MVP ·
**Source**: Home HUD R9, R11; art bible Section 7 (numbers + tick); Building
R10; Crafting R3.

**Description**: A cost shown as icon + count, with the player's have count;
met costs get a **tick**; a material the player lacks gets a small **cross**
after its cost count (the cost, not the shortfall). Sources are labelled
("Pack + stashes within reach"; "N from stash").

**Accessibility**: tick and cross are shapes; numbers are text; affordability
never by colour.

---

#### 32. Cycling Selector Bar

**Category**: Input / Data Display · **Used In**: build bar (Build), hotbar
(on foot) · **Milestone**: MVP · **Source**: Home HUD R9; Input R2 (Cycle
Piece, Next/Previous Piece, Select Tool 1-3, Cycle Tool); Tools & Gear.

**Description**: One row of choices; the chosen one is marked by a thicker
cream outline and a slight raise, never colour alone.

**Specification**: the scroll wheel cycles; `]` / `[` step one per press (no
repeat); the choice wraps at the ends; if the row is wider than the safe
area it scrolls to keep the choice in view, with an arrow at each cut-off
end; the move shows in the same frame with a soft click. The hotbar's keys
1 / 2 / 3 select directly; a key on an empty slot empties the hands.
Unaffordable build pieces stay choosable (crosses, pattern 31).

---

#### 33. Held-to-Speed Sequence

**Category**: Feedback / Overlay · **Used In**: stash unpacking ·
**Milestone**: MVP · **Source**: Home HUD R11, tension (b); Stash R5;
ADR-0009 D8 (`UnpackShow`); art bible Section 7.

**Description**: A short reward sequence that is **never skipped** but runs
`unpack_fast_mult` (4×) faster while any Panel button action other than Back
and the close-only actions is held.

**Specification**: everything but the stash total, the flying ore and the
dimmed forecast hides; presses are consumed by the show; controls held at its
start count only after release (Fresh Press); Back or a close-only action
closes the panel and ends the show at once (the model already changed);
notices hold and statements wait. Reduce motion: no fly-in, the total ticks
in place, same length and pops.

**When NOT to Use**: anything that blocks information the player must act on.

---

### Family 5 — Menus and Dialogs

#### 34. Menu Screen Stack

**Category**: Navigation · **Used In**: title, pause menu (home and run
variants), Options page (MVP), Settings pages (VS), Tips page (VS) ·
**Milestone**: MVP · **Source**: Menus & Settings R1 to R3, R9, States,
Visual/Audio, Game Feel; Input R4 (Menu context).

**Description**: Menus are a stack in the Menu context, drawn in the panel
frame on slate (title over the live valley; pause over the dimmed, blurred
scene).

**Specification**:
- Opening a sub-screen pushes it; Back pops one; Back on the pause menu's top
  screen resumes. Where focus lands after a pop is not stated in any source
  (template default: the item that opened the screen; Gap G11).
- **Initial focus**: title — Continue (or Play) (Menus & Settings Game Feel);
  pause menu — not stated (Gap G11).
- Pausing (solo) suspends every clock and the HUD clock; the HUD stays drawn,
  dimmed, under the menu.
- Opens within 0.1 s; screens swap in place (no slides).
- A refusal from a menu action shows on the menu's message line and the menu
  stays open.

**Accessibility**: keyboard-complete and mouse-complete; Escape always goes
back; every choice untimed except the video revert.

---

#### 35. Confirmation Dialog

**Category**: Modal · **Used In**: quit during a run and the run-sequence
quits, New game · **Milestone**: MVP · **Source**: Menus & Settings R2, R8,
Visual/Audio; Session & Authority UI Requirements 5; Save & Load R8.

**Description**: A smaller slate panel that names the consequence in its text
and focuses the **safe choice first**.

**Specification**:
- Text owned by the owning system ("Quitting now ends the run. Everything you
  carry will be lost."; New game's wording).
- Two actions: the specific action and the safe one (Quit / Stay; Confirm /
  Cancel). Back = the safe one. A soft prompt tone.
- Pauses the game in solo while open; while it is open it is the only live
  screen in the Menu context, so focus cannot leave it.
- Not shown where the source says none (quit from the death screen; Quit to
  title at home with nothing pending).

**Accessibility**: safe default focus; consequence stated in words; no time
limit.

---

#### 36. Blocking Notice Dialog

**Category**: Modal (error) · **Used In**: failed save at home, waited-write
failure, refused screens (newer version, locked, unreadable, could not
start), data error · **Milestone**: MVP · **Source**: Menus & Settings R8,
Visual/Audio; Session & Authority UI Requirements 3, 6; Home HUD R13.

**Description**: A dialog with only resolution actions (no plain cancel),
plain slate and grey text, no backdrop for refused and error screens.

**Specification**: actions per owner (Quit; Open save folder, which stays on
the screen; Start a new game); the failed-save notice's actions are Retry,
Keep playing and Quit (Session & Authority UI Requirements 3; L3 resolved;
which is focused first is still unstated); pauses in solo;
the waited-write variant shows its retry count; after an extraction its Quit
reads "Quitting now loses this haul".

**Accessibility**: the safest resolution focused first (a screen spec names
it); text never blames the player.

---

#### 37. Timed Revert Prompt

**Category**: Modal · **Used In**: Video page (resolution, window mode,
display) · **Milestone**: VS · **Source**: Menus & Settings R5, `video_revert_s`,
Edge Cases.

**Description**: After a change that could blank the screen: "Keep these
settings? Reverting in 15", counting down. **Keep** confirms; anything else,
or the timer reaching 0, restores the previous settings, which stay saved
until Keep.

**Accessibility**: the one timed choice in the game, and its timeout is the
safe outcome.

---

#### 38. Setting Row

**Category**: Input · **Used In**: MVP Options page, the four Settings pages,
the Comfort page groups, the first-launch screen · **Milestone**: MVP ·
**Source**: Menus & Settings R3, R4, R9, F1, Visual/Audio, Game Feel; A&O R1,
R2.

**Description**: One option per row: name, current value, and a **one-line
description shown beside the focused row**; each setting has **Reset to
default** and each page **Reset page**.

**Specification**:
- Value kinds: **on/off** (Reduce motion, Head bob), **choice stepper**
  (hold / toggle; small / large / large with ring; standard / one-handed
  left / right), **numeric slider** (flat bar with the number: volume 0 to
  100%, FOV 60° to 90° with the horizontal value beside it, sensitivity,
  UI scale, hold time).
- One step per press (by `slider_big_step` while Input's Big Step modifier, Left Shift, is held; L5 resolved).
  Which keys change a value is **not stated** in any source; the template
  default (Navigate up/down between rows, left/right steps the value, Confirm
  flips an on/off, Click on the value) is provisional until the menus UX spec
  confirms it (Gap G11).
- Applies at once (seen and heard immediately); saved when the page closes;
  values settle onto the step grid (F1).
- A forced setting is shown greyed with its state (Head bob and Hit shake
  while Reduce motion is on).
- The first-launch screen uses the same rows (UI scale with a live sample
  line), Start focused.

**Accessibility**: the value is always a word or number (never a bar alone);
descriptions in plain language; read by the screen reader as name, value,
description.

---

#### 39. Key Rebinding Row

**Category**: Input · **Used In**: Controls page · **Milestone**: VS ·
**Source**: Input R7; Menus & Settings R6; ADR-0006 D5.

**Description**: Every action by context with its binding (player's key
names); selecting one listens: "Press a key… Escape to cancel".

**Specification**: a key used by one action in each checked context offers
"Swap with [action] or cancel?" (which is focused first is not stated; Gap
G11); two
or more conflicts, or a swap that would leave one, offer cancel only and name
the conflicts; Escape and main Enter show as reserved and cannot be taken;
mouse position, delta and scroll are excluded; Reset one / Reset all to the
chosen default set; applies at once; the bindings-reset notice (a Notice
Card) shows if saved bindings could not be used.

---

#### 40. Preset Button

**Category**: Input · **Used In**: Comfort page · **Milestone**: Alpha ·
**Source**: A&O R3.

**Description**: Hearing, Low vision and Motor presets at the top of the
Comfort page, each shown with what it changes; pressing one sets exactly its
listed options and nothing else; options are never locked afterwards.

---

#### 41. Outcome Screen (Death Screen)

**Category**: Modal / Feedback · **Used In**: death screen (with Run Flow) ·
**Milestone**: MVP · **Source**: Run Flow R7; Run HUD R8; Input R4 (Death
screen context); ADR-0009 D5 (times in ticks), choice B; A&O R11.

**Description**: On Died the whole HUD drains to grey with the world over
1.0 s; the death screen shows the cause ("Killed by a burrower",
"Suffocated") and "Lost:" with the pack's worth, every tool by name and the
canisters, in grey, with no consolation.

**Specification**:
- Dismiss: after `death_screen_min_s` (3 s), a **fresh** press of Confirm,
  Interact or Click (one started after the screen appeared), or automatically
  at `death_screen_max_s` (12 s). Times are in ticks, so they stop while
  paused.
- Pause / Back opens the pause menu (not a dismiss); Quit there counts as a
  death, with no confirmation.
- Every other action is dead; the cursor is free.
- A cause with no string entry shows "Killed" and logs the key. Silence.

**Accessibility**: read by the screen reader; the drain is a fade, never a
flash; the minimum time stops an accidental skip. Click, Confirm and
Interact are latched snapshot reads (Input R1; L2 resolved).

---

#### 42. Spoken Menu Element

**Category**: Accessibility · **Used In**: menus, dialogs, first-launch
screen, settings; in play only statements, the death screen and the Unstuck
notice · **Milestone**: Alpha · **Source**: A&O R11; accessibility
requirements (Platform Accessibility API Integration); ADR-0009 D4.

**Description**: With "Screen reader for menus" on (default on when the
system screen reader runs), each focus change speaks the focused element's
name, value and description through the OS screen reader; the first-launch
screen is read as it opens. Focus comes from the project focus graph, not UI
Toolkit's navigation. The HUD is never read. API unverified (accessibility
doc A6).

---

## Gaps & Patterns Needed

| # | Gap | Needed by | Suggested owner |
|---|---|---|---|
| G1 | **Settings page tabs**: Menus & Settings shows "slate pages with tabs" but no action or rule switches tabs (Stacked Layout Tabs is a fit rule for panels, not page navigation). Options: reuse Navigate-past-edge, or a dedicated tab action in Input R2 | Settings (VS), Market tabs (Full Vision) | Menus & Settings, Input |
| G2 | **Gamepad glyph set and focus with d-pad, A, B** (A&O R9): glyph source and d-pad mapping to the focus graph. *Partly answered (2026-12-01): A&O R9 sets A = Interact and Confirm, B = Back, Start = Pause, every screen navigable with the d-pad, A and B, glyphs after gamepad use (Input R6). Open: the glyph set's source.* | Alpha | Accessibility & Options, art-director |
| G3 | **Discrete choice control**: no dropdown is designed; long choice lists (resolution, display) on a stepper may be slow. Confirm stepper or add a list pattern | Video page (VS) | ux-designer, Menus & Settings |
| G4 | **Rebinding screen layout** (actions grouped by context, scrolling) | Controls page (VS) | Menus & Settings UX spec |
| G5 | **Scrolling rule for long lists**: only the build bar's cut-off arrows are designed; stash overflow rows, recipe lists and the Tips page need a scroll indicator rule. *Partly answered (2026-12-01): Stash and Crafting UI Requirements: a list longer than the panel scrolls to keep the selection in view as Navigate moves it, and with the mouse wheel; at UI scale 2.0 panel columns stack and scroll inside the frame (Home HUD Edge Cases). Open: the scroll indicator, and the Tips page.* | Stash, workbench, Tips | Home HUD & Panels |
| G6 | **Empty states per panel** (workbench with no known recipe makeable, Next storm with nothing at risk, empty Tips page) are not all worded | Panel UX specs | Each owner |
| G7 | **Later-tier bars**: boss bar with notches, security pips, gold health overfill, dodge notch on the ring (Run HUD later tiers) — resource-bar pattern not yet written | Tier 2b / 3, Alpha | Run HUD |
| G8 | **Loading presentation** for scene loads (Launching, Ending) beyond "Saving…" and the busy cue. *Open; Session & Authority also flags the start-up load's loading screen for the menus UX pass.* | Run start and end | Run Flow, Session & Authority |
| G9 | **Typeface** not chosen (Home HUD OQ5); digit cells and the 30% room depend on it | First HUD story | art-director |
| G10 | **Ship panels, destination map, market** (Alpha / Full Vision) will use the Panel Frame; their focus graphs and tabs are unspecified | Alpha | Ship & Destination Map, Market & Trading |
| G11 | *Partly answered (2026-12-01): Continue is focused on the title screen and dialogs focus the safe choice (Menus & Settings Game Feel, R8); the launch prompt opens on Launch (Input R4). Still open:* **Menu focus details no source states**: initial focus on the pause menu; where focus returns after a pop; which choice is focused in the rebinding swap-or-cancel prompt; which keys change a Setting Row's value. Template defaults are noted in patterns 34, 38 and 39 as provisional | Menus UX spec (MVP Options page first) | Menus & Settings, ux-designer |

*Status 2026-12-01 (designer's instruction: fill what the owning GDD
answers):* G2, G5 and G11 are partly answered above. **Still open, no owning
GDD answers them yet:** G1, G3, G4, G6, G7, G8, G9 (Home HUD OQ5), G10, and the
remainders of G2, G5 and G11.

---

## Open Questions

| # | Question | Owner | Deadline | Resolution |
|---|---|---|---|---|
| P1 | Confirm this library's structure (42 Star Haul patterns in five families, template patterns not used listed with reasons) | designer | Before `/ux-review` | Recommended under standing approval; awaiting the designer |
| P2 | Settle Conflicts L1 to L6 below (each a short GDD or ADR edit by its owner) | owners named | Before the first HUD and menu stories | **Resolved 2026-12-01 by the designer** (see each row); left open: L3's first focus, and ADR-0009 D4 still lists Confirm as a statement dismiss (technical director) |
| P3 | Short-line and card times below a 5 s floor (accessibility doc A2) affect Feedback Line and Notice Card | designer, ux-designer | Before the HUD UX spec | **Decided 2026-12-01 by the designer: keep 1.5 to 5 s** |
| P4 | Screen reader API and announcing statements without focus (accessibility doc A6) | unity-ui-specialist | Before the R11 story | Open (carried) |

### Conflicts found (not edited; for each owner)

| # | Conflict | Docs | Suggested owner |
|---|---|---|---|
| L1 | **Resolved 2026-12-01 (designer):** Home HUD R8, F6 and AC 8 now dismiss by Interact or Back only (Input's On Foot context unchanged); ADR-0009 D4's list not edited (listed). **Statement dismiss by Confirm.** Home HUD R8 / F6 and ADR-0009 D4 list Confirm, Interact and Back as dismiss presses, but statements show On Foot and in Build, where Input R2/R4 make Confirm not live (it is live only in Panel, Run Pack, Menu, Death screen), so Confirm can never dismiss one; and Back there opens the pause menu (Build: leaves Build). In practice only Interact dismisses on foot. Either make Confirm (Enter) live as a dismiss-only press in On Foot and Build, or drop it from R8's list | home-hud-and-panels.md, input.md, ADR-0009 | Home HUD & Panels / Input |
| L2 | **Resolved 2026-12-01 (designer):** Input R1 enables Click in the Death screen as a snapshot read, and the latch rule names the three dismiss presses. **Click on the death screen.** Input R4 and Run Flow R7 make Click a live, fresh-press dismiss on the death screen, read from Input's snapshot; but Input R1 and ADR-0006 §3 enable the pointer/UI map only in Panel, Run Pack and Menu, and ADR-0009 D4 routes Click through the UI module, which the latch does not cover. Needs: the UI map (or Click) enabled in the Death screen context, and a statement that Click there is a snapshot read (latched) | input.md R1, ADR-0006 §3, ADR-0009 D4, run-flow.md R7 | Input (ADR-0006 note) |
| L3 | **Resolved 2026-12-01 (designer):** Home HUD R13 and AC 31, Menus & Settings R8 and ADR-0009 D7 now list Retry, Keep playing, Quit. First focus still unstated. **Failed-save dialog actions.** Session & Authority UI Requirements 3 gives the home failed-save notice Retry, Keep playing and Quit; Menus & Settings R8, Home HUD R13 and ADR-0009 D7 say Retry / Quit. Which is focused first ("safe choice") is also unstated | session-and-authority.md, menus-and-settings.md, home-hud-and-panels.md | Session & Authority |
| L4 | **Resolved 2026-12-01 (designer):** Input R4's Panel row includes the launch prompt, focus on Launch (Confirm launches, Back is Stay, as Run Flow R2 maps them). **Launch prompt context and focus.** Run Flow's States table puts the launch prompt in Input's Panel context, but Input R4's Panel row lists only stash, workbench, Repair and pack panels, and Home HUD R10 speaks of four panels (ship panels only from Alpha). Its initial focus (Launch or Stay) is not stated; Menus & Settings R8's safe-first rule covers dialogs only | run-flow.md R2, input.md R4, home-hud-and-panels.md R10 | Run Flow / Input |
| L5 | **Resolved 2026-12-01 (designer):** Input R2 adds Big Step (Left Shift, Menu); Menus & Settings R9 cites it. **Slider big-step modifier.** Menus & Settings R9 and `slider_big_step` step sliders by ten "with a modifier", but Input R2 defines no modifier in the Menu context (Quick Move's modifier is a Panel binding only) | menus-and-settings.md, input.md | Input / Menus & Settings |
| L6 | **Resolved 2026-12-01 (designer):** Mining R2 and Run HUD R1: the arbiter's winner shows first; the seam readout only when there is none (ADR-0006 §6). **One prompt, two sources.** Home HUD R4 allows one prompt at a time; Run HUD R1 lists Mining's seam prompt as a variant of the shared prompt, but the seam is a Use Tool readout, not an arbiter offer (ADR-0006 D6 lists no Mining offer). Which shows when the crosshair is on a seam and a loose unit or the exit is also live is undefined | home-hud-and-panels.md R4, run-hud.md R1, mining.md R2, ADR-0006 | Run HUD / Mining |

### Decisions taken on the designer's behalf (2026-12-01, standing approval)

1. **Built from the design, not the template's generic catalog.** The 42
   patterns are the ones Star Haul's GDDs and ADRs already define; template
   patterns with no use are listed under "Template patterns not used" with
   the reason, instead of being specified.
2. **No values invented.** Animation and sound tables carry only stated
   values; open details are gaps (G1 to G11) or conflicts (L1 to L6).
3. **Patterns name actions, not keys** (Input R1); keys appear only as
   defaults for reference.
4. **The panel frame and focus rules live here** as Home HUD & Panels UI
   Requirements 3 asks; the GDD stays the binding source.
5. **Target Rim is listed although it is world rendering**, so screen specs
   reference one name for it (ADR-0009 D9 keeps it out of UI code).
6. **No existing UX specs to catalog** (Phase 1 of the patterns mode found
   none; `hud.md` is being written in parallel and was not read or touched);
   the catalog was extracted from the GDDs and ADRs instead.
7. All patterns at **Draft**; sections written in one pass under the standing
   approval (no per-section prompts). GDDs and ADRs were not edited.
