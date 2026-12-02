# Menus & Settings

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (UX conflict fixes, decided by the designer: R8 failed-save dialog buttons match Session & Authority (Retry, Keep playing, Quit); R9 big step uses Input's Big Step modifier (Left Shift)); 2026-12-01 (ADR-0009 and ADR-0010 sync, designer confirmed: R1's menu field of view is Home Valley's layout field `menu_view.fov_vertical_deg` (60); the MVP ships in English only, so it has no language selection (Open Questions 4); the quality preset's Low and Medium cuts and SMAA are Visual Feedback & Lighting R10's); 2026-11-30 (gate-concern fixes, cross-GDD review r2: N1: R2 notes the death-screen exception; N2: `fov_min_deg`/`fov_max_deg` give their `restart` reason); 2026-11-30 (cross-GDD review C1: "build" apply values now `restart`, column headed Apply); 2026-11-29 (later-tier additions requested by First-Run Guidance and Accessibility & Options)
> **Last Verified**: 2026-11-29
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 5 (Home is the scoreboard)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-29 — run in-session as a checklist (no agent spawned). Pillar 5 is served by rules: the title opens on the player's own live valley (R1). Pillar 2 by a pause that stops every clock and by run-ending choices that always name the cost (R2, R8). Pillar 3 respected: no reload, restart or keep-your-gear option (R2, R10). No anti-pillar touched. Note: R4 adds a small Options page to the MVP build to meet Player Controller's comfort floor.

## Summary

Menus & Settings is every screen outside play: the title over the player's own
live valley, the pause menu (which stops every clock), the settings pages and
rebinding, the confirmations and the refused screens. It stores player
settings apart from the save and hands each to its owner. The MVP gets a small
Options page in the pause menu (field of view, Reduce motion, master volume,
auto-pause, sensitivity) so the comfort floor ships with the first playable;
the full settings arrive with the Vertical Slice.

> **Quick reference** — Layer: `Presentation` · Priority: `Vertical Slice` · Key deps: `Input, Save & Load, Session & Authority, Player Controller, Audio`

## Overview

Menus & Settings is every screen outside play: the **title screen** over the
player's own live valley, the **pause menu**, the **settings** screens
(controls and rebinding, video, audio, comfort), the **confirmation dialogs**
(quit during a run, New game) and the **refused and error screens** (a save
from a newer version, the game already running, an unreadable save, bad game
data). It stores the player's own settings, apart from the game save, and
passes each one to the system that applies it: look and bindings to Input,
field of view and Reduce motion to Player Controller, volumes to Audio,
auto-pause to Session & Authority, UI scale to the HUDs.

The system owns the screens' content, order and navigation, the settings
schema and storage, and the dialogs' wording where no other doc owns it. It
owns no game rules: Session & Authority owns pause and quit, Save & Load owns
New game's archive, Input owns the rebinding rules, Home Valley the menu view.

It is listed for the Vertical Slice, but Player Controller's comfort floor
needs field of view and Reduce motion in the MVP (its Open Questions 12), and
Input's accessibility floor wants rebinding as soon as possible (its Open
Questions 6). So the MVP build gets a small **Options** page in the pause menu
(R4), and the full settings screens arrive with the Vertical Slice.

## Player Fantasy

**The game is yours to set up and step away from.** The title screen opens on
your own valley, live: your home, its damage, the storm coming over the rim.
Pause stops everything, even the storm clock. Settings are plain and quick:
the look feels right, the keys are where your hands want them, nothing makes
you sick.

*Pillar 5*: "Wealth is something you see and walk through." The first thing
the player sees is their own home (Home Valley R9).
*Pillar 2*: pausing stops every clock (Session & Authority R9); a storm never
comes while the player is away or in a menu.

Specialist lens (creative direction, in-session; framing **Direct**). Three
framings were weighed:

1. **"Yours to set up and step away from"** (chosen). Asks: the live valley
   backdrop, a true pause, comfort settings early.
2. **"Invisible menus"**: as few screens as possible. Kept as a style (the
   slate panel, no ornament), not the lead: settings matter for comfort and
   accessibility.
3. **"Ship's computer"**: diegetic menus. Rejected: readability first; the art
   bible asks for the slate panel over the valley.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
UI, *UI systems* row: game-designer primary; ux-designer, ui-programmer,
art-director and technical-artist supporting.

- **game-designer.** The title and pause screens are where the player decides
  to keep playing; keep them one press from play. Warns: never offer a way to
  undo a death or reload a run.
- **ux-designer.** Keyboard reaches everything, Escape always goes back and
  Enter always confirms (Input R7); destructive choices (New game) need a
  confirmation that names the consequence; comfort settings early.
- **ui-programmer.** One settings schema with versions; each setting applied
  through its owner's interface; Home HUD & Panels' frame and focus rules for
  every screen; video changes that can blank the screen need a revert timer.
- **art-director.** Slate panel over the live valley, same typeface, no
  ornament (art bible, Section 7, menus row).
- **technical-artist.** The live valley backdrop renders at the menu view only
  (Home Valley R9); quality presets map to Visual Feedback & Lighting's
  fallbacks.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) Player Controller's comfort settings in the MVP via a pause-menu
page or by moving Menus & Settings into the MVP: **a small Options page in the
MVP pause menu** (chosen; answers Player Controller OQ12); (b) the rebinding
screen in the MVP page or at Vertical Slice: **at Vertical Slice**, as Input
planned (chosen; Input OQ6 stays a recorded gap); (c) video changes applied at
once or with a "keep these settings?" timer: **a 15 s revert timer for
resolution, window mode and display** (chosen).

**R1. The title screen.** Over Home Valley's live menu view (its R9: the
player's own valley, damage and any coming storm visible; the menu camera uses
that view's fixed 60° vertical field of view, Home Valley's layout field
`menu_view.fov_vertical_deg` (designer, 2026-12-01, ADR-0010), and ignores the
player's field of view setting), a slate panel with:

- **Continue** (a save exists) or **Play** (none): starts the session (Session
  & Authority).
- **New game** (only when a save exists): a confirmation with Save & Load's
  wording ("Your current game will be set aside and a new one started. You
  can't switch back from inside the game."); Confirm archives and starts fresh
  (Save & Load R8); Cancel returns.
- **Settings** (R3).
- **Quit**.

With no save yet, the backdrop is the empty valley.

**R2. The pause menu.** Opened by Pause / Back (Input) or auto-pause; in solo
play it pauses everything (Session & Authority R9):

| Item | At home | On a run |
|---|---|---|
| Resume | ✓ | ✓ |
| Return to arrival point | ✓ (Home Valley R3) | — |
| Return to a recovery point | — | ✓ (Run Flow R11; refused "Not now: something is close") |
| Options (MVP) / Settings (Vertical Slice) | ✓ | ✓ |
| Quit to title | ✓ (no confirmation; home is saved at every save point), except while a waited write is pending: Session & Authority's confirmation first ("Quitting now may lose the items you packed. Quit anyway?") | ✓ after Session & Authority's confirmation ("Quitting now ends the run. Everything you carry will be lost."); see the run-sequence rows below |
| Quit game | ✓ (same rule) | ✓ (same confirmation) |

Quits follow Session & Authority R13's table in every state. Where pause is
allowed during the run sequences: **Launching Run**, its confirmation while
the marker write is unconfirmed ("Quitting now may lose the items you
packed. Quit anyway?"), and the quit cancels the launch; **Ending Run after an
extraction**, while the run-end write is unconfirmed, the one confirmation
"Quitting now may lose this haul. Quit anyway?" until a save attempt has
failed, and "Quitting now loses this haul" once one has (Session & Authority
R13); **Ending Run after a death**, no confirmation. **The death screen is the
one exception to the "Quit during a run" confirmation above** (Run Flow R7,
Session & Authority R13): Quit there first raises the end of the run with
outcome died, so the quit is handled as Ending Run after a death, with no
confirmation, and counts as a death, not an abandoned run (cross-GDD review
N1, 2026-11-30).

There is no "restart run", "reload" or "abandon and keep your gear" (Run Flow,
Pillar 3). Escape on the top screen resumes.

**R3. Settings (Vertical Slice).** Four pages, each a list of settings with its
current value; changes apply at once and are saved when the page closes, except
the video ones in R5:

| Page | Settings (owner who applies it) |
|---|---|
| **Controls** | Mouse sensitivity, keyboard look speed, invert vertical look, sprint mode, Use Tool mode (Input R8); **rebinding** (R6) |
| **Video** | Resolution, window mode, display, vertical sync, frame-rate cap, quality preset (low / medium / high, high the default: Visual Feedback & Lighting's fallbacks, R10), field of view (Player Controller) |
| **Audio** | Master, Effects, Ambience, Music, Interface volumes (Audio R1; F3) |
| **Comfort** | Reduce motion (Player Controller), auto-pause on focus loss (Session & Authority), UI scale (the HUDs' F1), reduced weather effects (Visual Feedback & Lighting, Audio); **Show guidance** and **Show tips again** (First-Run Guidance, Vertical Slice); from Alpha the page is grouped as Accessibility & Options' R1 lists (Motion, Seeing, Hearing, Controls, Reading), with its presets |

Every setting has a **Reset to default** and each page a **Reset page**.

**R4. Options in the MVP.** Until the Vertical Slice, the pause menu's Options
page has: field of view (60° to 90° vertical, default 70°, stored in degrees),
Reduce motion, master volume, auto-pause, mouse sensitivity, invert vertical
look, and the Sprint and Use Tool hold-or-toggle modes (Input R8). Everything else keeps its
default (Input R8: development builds can set the rest). This meets Player
Controller's comfort floor (R11 there) in the first playable.

**R5. Video changes and the revert timer.** Changing resolution, window mode or
display applies at once and shows "Keep these settings? Reverting in 15"
counting down (`video_revert_s`); Keep confirms, anything else or the timer
running out restores the previous settings. Other video settings apply at once
with no timer.

**R6. The rebinding screen (Vertical Slice).** Implements Input's R7: every
action by context with its binding by the player's keyboard layout; selecting
one listens for a key ("Press a key… Escape to cancel"); a key already used in
that context asks "Swap with [action] or cancel?"; Escape and Enter cannot be
taken (shown as reserved); Reset one or Reset all. Changes apply at once.

**R7. Settings storage.** Player settings live in a settings file in the
engine's preferences location (ADR-0002: never in the game save), one
document with a `settings_version`. On load, each value is checked against its
range (F1); a value out of range or of the wrong type is replaced by its
default, and if bindings were reset Input's bindings-reset notice shows. A
newer `settings_version` than the game knows: unknown keys are kept and
ignored; known keys load. A missing file: defaults. Settings are per
installation, not per save, so New game keeps them.

**R8. Dialogs and refused screens.** Every dialog uses Home HUD & Panels' frame,
focuses the safe choice first (Cancel, Stay), and names the consequence in its
text:

| Screen | Text owner | Actions |
|---|---|---|
| Quit during a run | Session & Authority | Quit / Stay |
| New game | Save & Load | Confirm / Cancel |
| Newer save version | Session & Authority, Save & Load | Quit |
| Already running (locked) | Session & Authority | Quit |
| Unreadable save, no backup | Save & Load | Quit; Open save folder; Start a new game (archives the unreadable save, Save & Load R8) |
| Data error (bad game data) | Game Data & Tuning | Quit |
| Failed save at home (blocking) | Session & Authority | Retry / Keep playing / Quit (Session & Authority UI Requirements 3; drawn by Home HUD & Panels in the Menu context) |

**R9. Navigation.** Every screen is keyboard-complete (Navigate, Confirm,
Back), mouse-complete (Point, Click), with one focused element marked by a
cream rim and shape (Home HUD & Panels R10). Escape always goes back one
screen; on the top of the pause menu it resumes. Enter always confirms
(Input R7). No key auto-repeats (Input R2); sliders step by one per press, by
`slider_big_step` (10) while Input's **Big Step** modifier is held (Left Shift
by default, Input R2; decided 2026-12-01 by the designer).

**R10. What menus never do.** Pause in co-op (Session & Authority decides);
offer a reload or undo of a death; change game data or tuning values (a player
setting is never game data, Game Data & Tuning R1); hide a quit confirmation
during a run.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the Vertical Slice and Alpha design
docs. None of this changes an MVP rule above unless it says so.

- **Tips page (Vertical Slice; First-Run Guidance R7).** The pause menu gains
  **Tips**, listing every tip already shown with its text, in the order seen.
- **Accessibility groups (Alpha; Accessibility & Options R1 to R3).** The
  Comfort page (R3) is laid out in Accessibility & Options' five groups, with
  its three presets at the top and the first-launch "Before you start" screen
  (its R2) before the title on a new installation.

### States and Transitions

| Screen | Context (Input) | Reached from | Leaves to |
|---|---|---|---|
| **Title** | Menu | Game start; Quit to title | Session start (Continue, Play), New game dialog, Settings, quit |
| **Pause** | Menu | Pause / Back, auto-pause | Resume, Options or Settings, return points, Quit dialogs |
| **Settings / Options** | Menu | Title or Pause | Back to where it was opened |
| **Rebinding (listening)** | Menu | Controls page | A key bound, swapped or cancelled |
| **Video revert** | Menu | A resolution, window or display change | Keep, or revert after 15 s |
| **Dialog** | Menu | Any action needing confirmation | Confirm or the safe choice |
| **Refused / error** | Menu | Session start failing | Quit (or Start a new game) |

| From | To | Trigger |
|---|---|---|
| Play | Pause | Pause / Back, auto-pause (solo) |
| Pause | Play | Resume, Escape on the top screen |
| Pause | Title | Quit to title (confirmed on a run) |
| Title | Play | Continue or Play, once Session & Authority reaches At Home |
| Any settings page | Saved | Page closed (settings file written) |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Input (3) | Both | Out: R8 settings, bindings. In: rebinding rules, conflict check, key names, Menu context | Input owns rules; this system owns storage and screens |
| Session & Authority (2) | Both | Out: pause, quit, auto-pause setting, session start. In: refused results, quit confirmations' text, failed-save notices | Session & Authority |
| Save & Load (7) | Both | Out: New game. In: save present or not; refused and unreadable results; New game wording | Save & Load |
| Player Controller (6) | Out | Field of view, Reduce motion | Player Controller applies |
| Audio (26) | Out | Bus volumes | Audio |
| Visual Feedback & Lighting (25) | Out | Quality preset, reduced weather | Visual Feedback & Lighting |
| Home HUD & Panels (15), Run HUD (24) | Out / Shared | UI scale; the panel frame and focus rules | Home HUD & Panels defines the frame |
| Home Valley (5) | In | Menu view; Return to arrival point | Home Valley |
| Run Flow (22) | In | Return to a recovery point and its refusal | Run Flow |
| Game Data & Tuning (1) | In | Data error result; display text | Game Data & Tuning |
| Accessibility & Options (29) | Shared | Its options on the Comfort page | Accessibility & Options |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable run at its minimum, maximum and 0. These are
settings rules; no game value depends on them, and there is no feedback loop.

### F1. Settling a setting's value

The setting_value formula is defined as:

`v' = clamp(min + round((v − min) / step) × step, min, max)`; a value of the wrong type, or missing, becomes the default

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| v | number | any | the settings file or a slider | Value read or chosen |
| min, max, step | number | per setting | the settings schema (R3's owners' ranges: Input R8, Player Controller, Audio) | The setting's range and step |
| v' | number | `min` to `max` | calculated | The value applied and saved |

**Output Range:** always inside the range and on the step grid. A hand-edited
sensitivity of 9 (range 0.1 to 5, step 0.05) becomes 5; "fast" becomes the
default 1.0. `step` is never 0 in the schema (validation), so no division by
zero.
**Example:** a field of view of 73.4° with step 1°: 73°.

### F2. Field of view shown

The fov_display formula is defined as:

`h = 2 × atan(tan(v / 2) × aspect)`, shown beside the vertical value the player sets

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| v | float, `deg` | 60 to 90 | player setting, stored in degrees (default 70: Player Controller's `fov_vertical_deg`) | Vertical field of view |
| aspect | float | 1.25 to 3.6 | calculated (window width / height) | Aspect ratio |
| h | float, `deg` | calculated | calculated | Horizontal field of view, for the player's reference |

**Output Range:** at 16:9: 60° → 91.5°, 70° → 102.4°, 90° → 121.3°
horizontal. The setting stored and passed to Player Controller is the vertical
value, stored in degrees in the settings file and passed in degrees (Player
Controller's `fov_vertical_deg`; Game Data & Tuning R5: degrees are the only
angle unit).
**Example:** 21:9 (2.33) at 70°: 117.1° horizontal.

### F3. Volume slider to level

The volume_db formula is defined as:

`dB = 20 × log10(s)` for `s` in (0, 1]; `s = 0` is mute (−80 dB)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| s | float, `share` | 0 to 1, step 0.01 | player setting (default 1.0 for every bus except Music 0.8) | Slider position |
| dB | float, `dB` | −80 to 0 | calculated | Mixer level for the bus (Audio R1) |

**Output Range:** 100% → 0 dB, 50% → −6 dB, 10% → −20 dB, 1% → −40 dB, 0 →
mute. The slider is perceptually even rather than linear in dB. Audio's F2 keeps
warnings above the bed whatever the Effects slider.
**Example:** Music at 80%: −1.9 dB.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If the settings file is missing or corrupt**: defaults; nothing else is
  affected (the game save is separate). A corrupt file is renamed with a
  `.bad` suffix and a fresh one written.
- **If a binding in the file conflicts** (two actions on one key in one
  context): Input's conflict check runs at load; the later action is reset to
  its default and the bindings-reset notice shows.
- **If the player picks a resolution the display rejects**: the 15 s revert
  restores the previous one; if the window cannot be shown at all, the next
  start uses the previous saved video settings (the new ones are only saved on
  Keep).
- **If the player opens Settings from the pause menu during a run**: the run
  stays paused (solo); all settings apply at once except R5's video changes.
- **If auto-pause is on and the window loses focus during a dialog**: the
  dialog stays; nothing else happens.
- **If New game is chosen during a run**: not offered (Save & Load R8).
- **If Quit to title is chosen at home while a home save is pending**: Session
  & Authority drains the queue first (its Stopping state); the title screen
  waits for it.
- **If Return to arrival point is pressed while the player is already
  there**: they are placed again; harmless.
- **If Return to a recovery point is refused on a run**: the message shows on
  the pause menu; the menu stays open.
- **If the player sets the field of view to 90° on a 4:3 display**: the
  horizontal is 106°; allowed.
- **If co-op later**: the pause menu opens without pausing (Session &
  Authority); this doc's items stay the same apart from the pause.
- **If the player uses a gamepad in the MVP**: ignored (Input R10); menus are
  keyboard and mouse.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Input (3) | Hard | Rebinding rules, R8 settings, Menu context, key names | In Review |
| Save & Load (7) | Hard | Save present, New game archive, refused and unreadable results, wording | Designed |
| Session & Authority (2) | Hard | Pause, quit, session start, refused results, confirmations | In Review |
| Player Controller (6) | Soft | Field of view and Reduce motion interface | Needs Revision |
| Audio (26) | Soft | Bus volumes | Designed |
| Visual Feedback & Lighting (25) | Soft | Quality presets, reduced weather | Designed |
| Home HUD & Panels (15) | Soft | Panel frame and focus rules; UI scale | Designed |
| Home Valley (5), Run Flow (22) | Soft | Menu view and return to arrival point; recovery point | Designed |
| Game Data & Tuning (1) | Soft | Data error result | In Review |

The systems index lists Input and Save & Load; the rest name Menus & Settings
in their own docs (Open Questions, 3).

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs |
|---|---|---|
| Accessibility & Options (29) | Hard | The Comfort page and settings storage |
| First-Run Guidance (28) | Soft | A place for "show tips" |

## Tuning Knobs

### This system's tuning set: `tuning.menus`

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `video_revert_s` | float | 15 | 5 | 30 | 1 | s | live | No time to find Keep on a blank screen | A broken mode lingers | R5 |
| `slider_big_step` | int | 10 | 2 | 20 | 1 | count | live | Slow adjustment | Coarse | R9: steps with a modifier |
| `fov_min_deg` / `fov_max_deg` | float | 60 / 90 | 50 / 80 | 70 / 110 | 1 | deg | restart | — | — | Player Controller OQ12's range. `restart` because the Settings slider's range and the clamp on the saved field-of-view setting are built from these when the menu is built; a live change would leave a saved value outside the drawn range (cross-GDD review N2) |

Player settings' defaults are their owners' designer values (Input R8, Player
Controller R11, Audio, Session & Authority R9), never duplicated here (Game
Data & Tuning R1).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Section 7).

**Art bible principles that apply:** "Menus (title, pause, settings): the slate
panel over the live valley backdrop from Section 2. Same typeface, no
ornament" (Section 7); Section 2's Menus row ("Quiet anticipation… the
player's own home and stash in the valley, from a fixed view, in its live
state: damage and an approaching storm show"); cream text, the 16 px floor,
the focus rim and shape change.

| Screen | Visual | Audio |
|---|---|---|
| Title | Live valley at the menu view, slightly dimmed (Visual Feedback & Lighting's current light); slate panel, game name in the one typeface | The home theme; valley wind |
| Pause | The live scene behind, dimmed and blurred; slate panel | Audio's Paused snapshot |
| Settings | Slate pages with tabs; sliders as flat bars with numbers | UI ticks |
| Dialogs | Smaller slate panel, the safe choice focused | A soft prompt tone |
| Refused and error screens | Plain slate, grey text, no backdrop | None |

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:menus-and-settings` for the menu
> assets.

## Game Feel

- **One press from play.** Continue is focused on the title; Escape resumes from
  the pause menu.
- **Instant settings.** A change is seen and heard immediately (look speed in
  the backdrop is not testable from the title, so the pause menu's live scene
  is the preview).
- **Safe by default.** Every destructive or run-ending choice focuses the safe
  option first.
- **Budget.** Menus open within 0.1 s; the live backdrop holds the frame rate
  of the valley scene.

## UI Requirements

This whole document is UI. Screens needing a UX spec before epics: the title
screen, the pause menu (home and run variants), the MVP Options page, the four
Settings pages, the rebinding screen, the video revert prompt, each dialog and
refused screen in R8, and Game Data & Tuning's data error screen.

**Accessibility floor:** keyboard-complete, mouse-complete, 16 px at 1080p
with UI scale, focus by rim and shape, reserved Escape and Enter, no time
limits on any choice except the video revert (which defaults to the safe,
previous settings).

> **📌 UX Flag — Menus & Settings**: run `/ux-design` for these screens before
> writing epics; include Input's rebinding items and Session & Authority's
> dialogs.

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Rebinding rules, R8 settings, reserved keys, no auto-repeat | [input.md](input.md) | R2, R7, R8, UI Requirements | R3, R6, R9 |
| Pause, auto-pause, quit confirmations, refused screen | [session-and-authority.md](session-and-authority.md) | R9, R13, UI Requirements 3 to 7 | R2, R8 |
| New game archive and wording; unreadable save | [save-and-load.md](save-and-load.md) | R8 | R1, R8 |
| Field of view, Reduce motion, Open Questions 12 | [player-controller.md](player-controller.md) | R11 | R3, R4, F2 |
| Volume buses | [audio.md](audio.md) | R1, F2 | R3, F3 |
| Quality fallbacks, reduced weather | [visual-feedback-and-lighting.md](visual-feedback-and-lighting.md) | R8, R10 | R3 |
| Menu view, Return to arrival point | [home-valley.md](home-valley.md) | R3, R9 | R1, R2 |
| Return to a recovery point | [run-flow.md](run-flow.md) | R11 | R2 |
| Panel frame, focus, UI scale | [home-hud-and-panels.md](home-hud-and-panels.md) | R10, F1 | R8, R9 |
| Player settings are never game data; data error screen | [game-data-and-tuning.md](game-data-and-tuning.md) | R1, UX Flag | R8, R10 |
| Menus look | [art bible](../art/art-bible.md) | Sections 2, 7 | Visual/Audio |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`).

1. **GIVEN** a save exists, **THEN** the title shows Continue (focused), New
   game, Settings and Quit over the live valley; with no save, Play, Settings
   and Quit. *(UI)*
2. **GIVEN** New game confirmed, **THEN** Save & Load archives the save and a new
   profile starts; Cancel changes nothing; settings are kept. *(Integration)*
3. **GIVEN** the pause menu at home, **THEN** it shows Resume, Return to arrival
   point, Options/Settings, Quit to title and Quit game, and the session is
   paused; on a run it shows Return to a recovery point instead and the quit
   items ask Session & Authority's confirmation. *(UI + Integration)*
4. **GIVEN** the MVP build, **THEN** the Options page sets field of view (60° to
   90°, stored in degrees), Reduce motion, master volume, auto-pause, mouse
   sensitivity, invert vertical look and the Sprint and Use Tool modes, each
   applied at once. *(Integration with Player Controller, Audio, Input)*
5. **GIVEN** a settings file with sensitivity 9 and "fast" for keyboard look,
   **THEN** they load as 5 and 1.0. *(Logic)*
6. **GIVEN** 70° vertical at 16:9, **THEN** 102.4° horizontal is shown; at 60°,
   91.5°. *(Logic)*
7. **GIVEN** slider positions 1.0, 0.5, 0.1 and 0, **THEN** the bus levels are 0,
   −6.0, −20 dB and mute. *(Logic)*
8. **GIVEN** a resolution change, **WHEN** nothing is pressed for 15 s, **THEN**
   the previous resolution is restored and not saved. *(Logic)*
9. **GIVEN** the rebinding screen, **WHEN** Interact is set to a key used by
   Drop Item in On Foot, **THEN** the swap-or-cancel prompt shows; Escape and
   Enter cannot be chosen. *(Integration with Input)*
10. **GIVEN** a corrupt settings file, **THEN** defaults load, the file is kept as
    `.bad` and the game save is untouched. *(Logic)*
11. **GIVEN** each refused screen, **THEN** its text says the save was not
    changed and offers R8's actions only. *(UI)*
12. **GIVEN** only a keyboard, **THEN** every screen and setting can be reached
    and changed; Escape goes back from every screen. *(UI)*

**Playtest question:** can a new player find and set the field of view in
under 30 s?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Session & Authority's refused screen says its one action is Quit; Save & Load's R8 says the unreadable-save screen also offers Start a new game. This doc follows Save & Load (R8 here); Session & Authority should match. **Resolved 2026-11-29: Session & Authority now lists the unreadable-save screen's extra actions.** | Session & Authority | Done |
| 2 | Is mouse sensitivity enough in the MVP Options page, or should the full Controls page (without rebinding) come early too? | ux-designer | First playtest |
| 3 | The systems index row 27 should add Session & Authority, Player Controller, Audio and the HUDs. **Resolved 2026-11-29: the systems index row lists them.** | producer | Done |
| 4 | Localisation: menu text keys and language selection are not designed (Game Data & Tuning OQ7). **Partly decided 2026-12-01 by the designer (ADR-0009 choice A): the MVP ships in English only, so the MVP has no language selection; text comes from project string tables ready for more languages (ADR-0009 Decision 11).** Language selection for later languages stays open. | localization | Vertical Slice |
| 5 | No loading screen is specified for the start-up load (catalog, save and home scene before the title screen or Continue): what shows while it runs, and how long before it needs progress feedback? (Session & Authority re-review) | ux-designer, Session & Authority | Vertical Slice |

### Decisions taken on the designer's behalf (2026-11-29, autonomous mode)

1. Overview framed both ways; no ADR cited.
2. Player Fantasy "Yours to set up and step away from" (of three).
3. **An MVP Options page in the pause menu** with field of view, Reduce
   motion, master volume, auto-pause and sensitivity (answers Player
   Controller OQ12). *Major: adds UI to the MVP build.*
4. Rebinding stays at Vertical Slice (Input's plan).
5. A 15 s revert timer for display changes.
6. Settings per installation, kept across New game.
7. The unreadable-save screen offers Start a new game (Save & Load's rule).
