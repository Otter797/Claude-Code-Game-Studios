# Accessibility Requirements: Star Haul

> **Status**: Approved for tier (tier decided 2026-12-01 by the designer, A1 closed); open details In Design (Open Questions A4, A6 to A8)
> **Author**: designer + ux-designer (`/ux-design accessibility`, run by a subagent under the designer's standing approval: the recommended option taken at each choice and logged under Decisions below)
> **Last Updated**: 2026-12-01 (designer decisions: tier confirmed (A1 closed), A2 1.5 to 5 s kept, A3 16 px kept, A5 no brightness setting, A4 left to Accessibility & Options; X1 to X5 resolved in the owning docs); 2026-12-01
> **Accessibility Tier Target**: **Standard**, with seven named Comprehensive features elevated, met at Alpha (Decided 2026-12-01 by the designer, A1)
> **Platform(s)**: PC (Windows; Steam / Epic). Solo in this build (game brief: online co-op not built)
> **Input methods**: Keyboard and mouse (primary, every milestone); gamepad from Alpha (Input R10, Accessibility & Options R9). No touch.
> **External Standards Targeted**:
> - WCAG 2.1 Level AA for UI text contrast and flashing (SC 1.4.3, 2.3.1); AAA contrast (7:1) for captions
> - Game Accessibility Guidelines, basic and intermediate items (Accessibility & Options, Core Rules, accessibility-specialist lens)
> - Xbox Accessibility Guidelines (XAG): **Partial**, used as a checklist only (no Xbox release planned)
> - AbleGamers CVAA guidance: not applicable while the game has no player-to-player communication (co-op is Full Vision, Not Started)
> - PlayStation, Apple, Google guidelines: N/A (PC only)
> **Accessibility Consultant**: None engaged
> **Linked Documents**: `design/gdd/accessibility-and-options.md` (the source of most rules here), `design/gdd/systems-index.md`, `design/gdd/menus-and-settings.md`, `design/gdd/input.md`, `design/gdd/audio.md`, `design/gdd/home-hud-and-panels.md`, `design/gdd/run-hud.md`, `design/gdd/visual-feedback-and-lighting.md`, `design/art/art-bible.md` (Sections 4 and 7), ADR-0009, ADR-0010, ADR-0012. `design/ux/interaction-patterns.md`, `design/ux/hud.md`.
> **Template**: Accessibility Requirements

> **What this document is.** The project-wide accessibility commitment, the
> feature matrix across every system, the test plan and the audit history. It
> invents no mechanic: every feature below is already decided in a GDD, the art
> bible or an Accepted ADR, and each row names its source. Where this document
> and a source disagree, the disagreement is listed under **Conflicts found**
> (end of document) for the owner to resolve; neither file was edited.
>
> **When to update**: after each `/gate-check`, after any accessibility audit,
> and whenever a system is added to `systems-index.md`.

---

## Accessibility Tier Definition

### Tier Definitions

| Tier | Core Commitment | Typical Effort |
|------|----------------|----------------|
| **Basic** | Critical player-facing text is readable at standard resolution. No feature requires color discrimination alone. Volume controls exist for music, SFX, and voice independently. The game is completable without photosensitivity risk. | Low — primarily design constraints |
| **Standard** | All of Basic, plus: full input remapping on all platforms, subtitle support with speaker identification, adjustable text size, at least one colorblind mode, and no timed input that cannot be extended or toggled. | Medium — requires dedicated implementation work |
| **Comprehensive** | All of Standard, plus: screen reader support for menus, mono audio option, difficulty assist modes, HUD element repositioning, reduced motion mode, and visual indicators for all gameplay-critical audio. | High — requires platform API integration and significant UI architecture |
| **Exemplary** | All of Comprehensive, plus: full subtitle customization (font, size, color, background, position), high contrast mode, cognitive load assist tools, tactile/haptic alternatives for all audio-only cues, and external third-party accessibility audit. | Very High — requires dedicated accessibility budget and specialist consultation |

### This Project's Commitment

**Target Tier**: **Standard**, met at **Alpha** (when Accessibility & Options
ships), with seven Comprehensive features elevated into scope. *Decided 2026-12-01 by the designer (Open
Questions A1, closed).*

**Rationale**: Star Haul is a first-person extraction game about reading danger
under a clock: oxygen drains, creatures stir in the rock, and the whole bet is
"one more seam or leave now" (Pillar 2: danger is always readable). Its
heaviest barriers are therefore hearing (positional creature cues), colour
vision (magenta threat against teal and amber ore), motor endurance (held
drilling, deliberate holds) and motion comfort (first-person camera). The
design already answers each of these at or beyond Standard: rebinding by
context, UI scale to 2.0, toggles and a hold multiplier, captions with
direction, stronger threat outlines, mono audio, reduced motion and a menu
screen reader (Accessibility & Options R1 to R11). It does **not** commit to
two items Comprehensive requires: **difficulty assist modes**, which the
design deliberately withholds because options must never change the bet
(Accessibility & Options R10; the question is with the creative director, its
Open Questions 1), and **HUD element repositioning**, which no GDD designs.
Claiming Comprehensive would therefore mean inventing mechanics or carrying two
exceptions to the tier's own definition; claiming Standard with elevations
states exactly what is built. Dropping to Basic would cut rebinding, captions
and the motor options that let a player with one hand or a tremor make the
same bet as everyone else, which is the game's stated fantasy ("The danger is
readable however I play"). This is a hobby project with one designer and no
platform certification target, so Standard is also the honest capacity limit.

**How Standard's baseline is met, item by item:**

| Standard requires | Star Haul meets it by | Source |
|---|---|---|
| Full input remapping | Every action rebindable per context, each Move direction separately, mouse buttons included; conflict check with swap or cancel; Escape and Enter reserved | Input R7; Menus & Settings R6 (Vertical Slice) |
| Subtitles with speaker identification | **No spoken dialogue exists** (no voice bus, Audio R1). The equivalent is **captions that name the source** of every warning and danger cue, with direction | Accessibility & Options R4 |
| Adjustable text size | UI scale 1.0 to 2.0 on every HUD and menu text; caption size 1.0 to 2.0 | Home HUD & Panels F1; ADR-0009 Decision 10; Accessibility & Options R1 |
| At least one colourblind mode | **No palette filter, by design** (the palette's meaning is kept). Instead every colour signal has a shape, motion or text backup at all times, plus the **Stronger threat outlines** option and the Hearing and Low vision presets | Accessibility & Options Core Rules tension (a), R3, R5; art bible Section 4 |
| No timed input that cannot be extended or toggled | Deliberate holds scale ×0.5 to ×3 or become arm-then-confirm; Sprint and Use Tool are hold or toggle; gather repeat while held; no QTEs, no double-press by default | Accessibility & Options F1, R6, R7; Input R8, R9 |

**Features explicitly in scope (beyond the Standard baseline):**
- **Captions for gameplay-critical SFX, with direction** (Comprehensive):
  the game's danger is mostly heard; a deaf player must be able to back off a
  stirring den at the same distance (Accessibility & Options R4, F2, AC 20).
- **Visual indicators for all gameplay-critical audio** (Comprehensive): every
  warning has a visual cue in its owner's doc, from the MVP, before captions
  exist (Audio R4 and its tension (b)).
- **Mono audio and reduced dynamic range** (Comprehensive): single-sided
  deafness and low-volume play, with warnings kept above the bed (Accessibility
  & Options R1, F3; Audio F2).
- **Reduced motion** (Comprehensive): a first-person camera is the main
  motion-sickness risk; it ships in the MVP (Menus & Settings R4; Player
  Controller R11; ADR-0010 D3; ADR-0009 Decision 10).
- **Screen reader for menus** (Comprehensive), through Unity 6.3's desktop
  screen reader support (Accessibility & Options R11; API unverified, Open
  Questions A6).
- **One-handed keyboard layouts and arm-then-confirm** (one-hand mode):
  drilling, sprinting and removing pieces are held actions (Accessibility &
  Options R6, R8).
- **A first-launch setup screen** so the main options are set before play,
  not found later (Accessibility & Options R2).

**Features explicitly out of scope** (each also in Known Intentional
Limitations):
- Difficulty or assist modes that change rules (oxygen, damage, creature
  senses, timers): withheld by Accessibility & Options R10; open with the
  creative director (its Open Questions 1).
- HUD element repositioning: not designed in any GDD.
- A colour-blind palette filter: rejected in favour of permanent non-colour
  backups (Accessibility & Options tension (a)).
- Full caption style customisation (font, colour, background, position):
  captions are cream on an always-solid slate strip at a fixed position, with
  size only.
- High contrast mode as such: partly covered by Solid HUD backing.
- Haptic alternatives: no gamepad rumble is designed.
- Screen reader for the HUD or the game world.
- Languages other than English in the MVP (ADR-0009 choice A).

### Milestone staging

The tier is met at Alpha. Earlier builds hold a smaller, stated floor so no
milestone ships below it unknowingly:

| Milestone | Accessibility floor shipped | Known gaps at that milestone |
|---|---|---|
| **MVP** | 16 px text floor at 1080p; never colour alone; every warning has a visual cue; no flash above 2 Hz on the HUD; keyboard-complete menus; pause stops every clock (solo); the pause menu's **Options** page: field of view 60° to 90°, Reduce motion, master volume, auto-pause, mouse sensitivity, invert look, Sprint and Use Tool hold or toggle (Menus & Settings R4) | No player-facing rebinding screen (Input R7, Input Open Questions 6); UI scale fixed at 1.0; no captions; no per-bus volumes; keyboard and mouse only |
| **Vertical Slice** | All of the MVP, plus the four Settings pages: rebinding (Menus & Settings R6), five volume sliders (Audio R1), UI scale, keyboard look speed, reduced weather effects, Show guidance and the Tips page (First-Run Guidance R7) | No captions, mono, presets, first-launch screen, screen reader or gamepad |
| **Alpha** | Everything in this document's tier: Accessibility & Options R1 to R11 | Those under Known Intentional Limitations |

---

## Visual Accessibility

Star Haul's visual design is built on one rule that does most of the
accessibility work: **a colour always means one thing and is never the only
carrier of that thing** (art bible Section 4: magenta is danger only, amber is
haul only, cream is safety, and every pair that could fail has a shape or
motion backup). All UI text is cream (`#FFF1D0`) on the near-black slate panel
(`#1E2029`); the art bible requires the slate behind all text because cream
over the sunlit landing area would not read (Section 7, UX view).

Measured contrast against the slate panel (WCAG relative luminance, computed
from the art bible's hex values): cream 14.5:1, Haze Sky 11.0:1, Chalk Stone
9.0:1, Haul Amber 8.7:1, Seam Teal 7.2:1, **Threat Magenta 4.7:1**. Every text
colour passes AA (4.5:1); magenta passes AA but not AAA, so magenta is used for
icons and short warning words, never for caption text (captions are cream,
Accessibility & Options Visual/Audio).

| Feature | Target Tier | Scope | Status | Implementation Notes |
|---------|-------------|-------|--------|---------------------|
| Minimum text size — menu UI | Standard (project value) | All menu screens | Not Started | **16 px at 1080p and UI scale 1.0**, the project floor (art bible Section 7; Menus & Settings UI Requirements). Rendered `text_px = round(design_px × ui_scale × screen_h / 1080)` (Home HUD & Panels F1; ADR-0009 Decision 10: `PanelSettings` ScaleWithScreenSize at 1920×1080, `scale = ui_scale`). CI refuses any `design_px` below `text_floor_px` (16). This is below the template's 24 px menu suggestion; see Known Intentional Limitations and Open Questions A3 |
| Minimum text size — captions | Standard | Caption line | Not Started | Caption size 1.0 to 2.0, default 1.25 (Accessibility & Options R1). The caption's base `design_px` is not yet set in any doc (Open Questions A4, left open to Accessibility & Options by the designer, 2026-12-01) |
| Minimum text size — HUD | Standard | Home HUD, Run HUD | Not Started | Three sizes: labels 16, values 22, worth 32 `design_px` (Home HUD & Panels F1; art bible Section 7). Hint strip never below the floor (Home HUD & Panels UI Requirements 10) |
| Text contrast — UI text on backgrounds | Standard | All UI text | Not Started | ≥ 4.5:1 against `#1E2029` for every text colour (values above). Statement grey must hold ≥ 4.5:1 (Home HUD & Panels Visual/Audio). Fields sized for English +30% (ADR-0009 Decision 11) |
| Text contrast — captions | Standard | Caption line | Not Started | Cream on an **always solid** slate strip (Accessibility & Options Visual/Audio): 14.5:1, above the 7:1 target |
| Colour-blind support | Standard (met without a filter mode) | All colour-coded gameplay and UI | Not Started | No filter (Accessibility & Options tension (a)). Backups in the audit table below; **Stronger threat outlines** (R5) adds a thick pulsing Threat Magenta outline on living threats and globs in flight, never through rock, never on ore, pieces or teammates. Art bible pairs to be simulator-checked (Accessibility & Options Open Questions 7) |
| Colour-as-only-indicator audit | Basic | All UI and gameplay | Not Started | Table below; every row has a backup already designed |
| UI scaling | Standard | All UI elements | Not Started | 1.0 to 2.0, default 1.0 (Home HUD & Panels F1; Accessibility & Options R1). No value below 1.0, so the floor cannot be broken. Panels switch to tabs when columns do not fit (ADR-0009 Decision 10). HUD and menu share one scale (no independent scales: Known Intentional Limitations) |
| Solid HUD backing | Comprehensive (partial high contrast) | Every HUD text element and the forecast | Not Started | The slate panel at full opacity behind every HUD text (Accessibility & Options R1; ADR-0009 Decision 10: a root USS class) |
| Crosshair size | Standard | Crosshair | Not Started | Small / large / large with ring (Accessibility & Options R1, Visual/Audio). Scales with resolution (Home HUD & Panels UI Requirements 10) |
| Brightness / gamma | Basic | Global | N/A by decision | **No brightness setting** (Decided 2026-12-01 by the designer, A5); the Deep relies on the helmet lamp. Listed under Known Intentional Limitations |
| Flash and strobe safety | Basic | All presentation | Not Started | Nothing that changes luminance by more than 10% pulses above `flash_max_hz` = **2 Hz** (the art bible's limit, stricter than WCAG 2.3.1's 3; Decided 2026-12-01 by the designer, X2), checked in CI over every owner's pulse rate (Accessibility & Options F6, R10, AC 16). HUD pulses are held to **2 Hz** (art bible Section 7; Home HUD & Panels and Run HUD accessibility floors). The death drain is a 1.0 s fade, never a flash (Visual Feedback & Lighting `death_drain_s`). Visual changes "felt, not flashed" (Visual Feedback & Lighting Game Feel) |
| Motion reduction mode | Standard | Camera, HUD animation, VFX | Not Started | **Reduce motion** (MVP): head bob, hand sway and landing dip to 0 (Player Controller R11, F5); every camera shake goes through `CameraRig.AddShake`, which does nothing while it is on (ADR-0010 D3); HUD slides, scales and pulses become instant state changes, every state still shown (ADR-0009 Decision 10); threat-outline pulse amplitude 0 (Accessibility & Options F4); unpack arc becomes a fade (ADR-0010 D8); tips' slides become fades (First-Run Guidance). Head bob and Hit shake also have their own switches, forced off while Reduce motion is on (Accessibility & Options R1). The low-health edge, death drain and oxygen vignette are unchanged because they do not move (ADR-0012 D3; Visual Feedback & Lighting R8). The hit chevron stays; only the camera kick goes (Run HUD R6) |
| Field of view | Standard | First-person camera | Not Started | 60° to 90° vertical, default 70°, in the MVP (Menus & Settings R4; ADR-0010 D3). The menu view keeps its fixed 60° (Menus & Settings R1) |
| Reduced weather effects | Standard | Valley storm | Not Started | Reduces rain density and wind sway only; never the sky wall, sun dimming, storm light or forecast (Accessibility & Options R1, R10; Visual Feedback & Lighting R8) |
| Subtitles — on/off, speaker ID | Basic / Standard | — | N/A | No spoken dialogue in the game (Audio R1 has no voice bus). If voice is ever added, this row becomes required |
| Captions — style customisation | Comprehensive | Caption line | Partial | Size only (1.0 to 2.0). Background always solid; colour and position fixed (Known Intentional Limitations) |
| Captions — sound-effect captions | Comprehensive | Gameplay-critical SFX | Not Started | See Auditory Accessibility |

### Color-as-Only-Indicator Audit

Every row below already has a designed non-colour backup; "Status" tracks
implementation and the simulator check (Accessibility & Options Open
Questions 7: run the art bible's pairs through a colour-blindness simulator,
with outlines on and off, at the first HUD build).

| Location | Color Signal | What It Communicates | Non-Color Backup | Status |
|----------|-------------|---------------------|-----------------|--------|
| Creatures vs teal ore | Magenta points vs teal facets | Threat vs loot | Threat pulses and moves, ore is static; soft glow points vs hard facet clusters (art bible Section 4); creature sound; Stronger threat outlines option | Not Started |
| Creatures vs amber ore | Magenta vs amber | Threat vs loot | Same motion and shape cues; sound cue | Not Started |
| Oxygen ring | Haze Sky → magenta | Oxygen low | Ring breaks into segments and pulses (≤ 2 Hz), warning triangle, two-note tone, "[Oxygen low]" caption (art bible Section 4; Run HUD R1; Audio R4) | Not Started |
| Health arc | Cream arc; edges grey | Health and low health | Arc **length** is the value, drawn in bite-wide segments; low health greys the edges and adds a helmet crack line (Run HUD R2; Health & Damage UI Requirements) | Not Started |
| Ore tiers | Saturation | Ore value tier | Facet count and cluster size rise with tier, brighter glint (art bible Section 4); tier mark in the pack and stash (art bible Section 7) | Not Started |
| Ore vs cream light | Low-saturation amber vs cream | Loot vs safety/interactable | Ore is faceted, glints, lights nothing; cream is soft-edged, lights its surroundings, on straight-edged sources | Not Started |
| Storm forecast | Cream → magenta icon | Storm far off vs on the way | Icon becomes the warning triangle, the words "Storm on the way" / "On the way", strength as pip count and a number, a sound cue (art bible Sections 4, 7) | Not Started |
| Hit direction | Magenta chevron | Where a hit came from | Chevron **shape and position** at the screen edge; it turns with the view (Run HUD R6; ADR-0012 D7) | Not Started |
| Hunter tier | — | Hunter strength | Spine count and body size (art bible Section 4) | Not Started |
| Build ghost | Cream vs grey | Can / cannot place | Solid outline vs **dashed outline with a cross**; reason in words on the feedback line (art bible Section 7; Home HUD & Panels R6.4) | Not Started |
| Crafting have / need | — | Recipe affordable | Numbers plus a tick when met; makeable recipes listed first (art bible Section 7) | Not Started |
| Stash shelter | — | Sheltered or not | Icon plus the word "Sheltered" / "Not sheltered" | Not Started |
| Focused menu item | Cream rim | Keyboard focus | Rim **and shape change** (Home HUD & Panels R10; Menus & Settings R9) | Not Started |
| Toggles on | — | Sprint, Use Tool, (Tier 2b) Sneak latched | A marker in shape and word (Home HUD & Panels and Run HUD UI Requirements) | Not Started |
| Pack value | Amber | Haul worth | Number is the largest text on screen; fill shown as "13 / 16" and segments | Not Started |
| Feedback and refusals | — | Why an action failed | Plain words; a material is named, never coloured (Home HUD & Panels R6.5) | Not Started |
| Built-piece trim vs same-hue ore | Same hue | Made piece vs ore | Trim matte, flat, straight bands; ore faceted, glossy, in cracks; saturation gap (art bible Section 4) | Not Started |
| Grass vs teal ore; stick wood vs amber ore | Near hues for red-green | Ground vs loot | Saturation and value gaps; ore glints, grass moves in the wind, wood is matte | Not Started |

---

## Motor Accessibility

Star Haul's motor demands are held actions (drill, sprint, deliberate Remove
Piece), repeated gather presses, mouse look and, from Tier 3, timed melee. It
has no QTEs, no button mashing and no double-press by default (Input R9). Every
rule below is already in Input or Accessibility & Options.

| Feature | Target Tier | Scope | Status | Implementation Notes |
|---------|-------------|-------|--------|---------------------|
| Full input remapping | Standard | Every action, keyboard and mouse | Not Started | Input R7: per-context conflict check, each Move direction separately, mouse buttons, swap or cancel, Escape and Enter reserved, reset one or all to the chosen default set. Bindings by key position, shown with the player's own key names (R6). Stored in the settings file, never the save (Menus & Settings R7). Screen at Vertical Slice (Menus & Settings R6); **the MVP has no player-facing rebinding screen** (recorded gap, Input Open Questions 6) |
| Input method switching | Standard | PC, from Alpha | Not Started | Keyboard and gamepad both work at once; the last device used sets the hint glyphs (Accessibility & Options R9, Edge Cases; Input R6). The MVP ignores a gamepad without error (Input R10) |
| One-hand mode | Standard (elevated) | Keyboard: two complete one-sided default sets | Not Started | One-handed left and one-handed right layouts, every action on one side plus the mouse, keyboard-only look included (Accessibility & Options R8). Every shipped set must pass Input's zero-conflict, every-action-reachable check (Input R7, AC 49). Exact keys provisional (Accessibility & Options Open Questions 4). No one-handed gamepad layout |
| Hold-to-press alternatives | Standard | All hold inputs | Not Started | Sprint, Use Tool and (Tier 2b) Sneak: hold or toggle (Input R8). Deliberate holds (Remove Piece) deliberately get **no toggle**; their alternative is arm then confirm (Accessibility & Options R6). "Restore toggles after a menu" brings back Sprint and Sneak, never a toggled Use Tool (Input R5). Block (Tier 3) is hold only: see Known Intentional Limitations |
| Deliberate-hold timing | Standard | Remove Piece and any later deliberate hold | Not Started | Hold time ×0.5 to ×3, clamped 0.2 to 3.0 s (Accessibility & Options F1); a release under `hold_release_grace_s` followed by a re-press continues the hold (Input F2), which protects against tremor |
| Arm then confirm | Standard (elevated) | Deliberate holds | Not Started | Two presses within `arm_window_s` (3 s) on the same target; the second must start ≥ `arm_min_gap_s` (0.25 s) after the first and after its release, so a tremor's double press never confirms (Accessibility & Options R6; Input R9) |
| Rapid input alternatives | Standard | Gathering | Not Started | Repeat gather while held: hold Interact and walk pile to pile (Accessibility & Options R7; Gathering R6). No other rapid-press input exists |
| Input timing adjustments | Standard | Timed inputs | Partial | MVP to Alpha: the only timed inputs are holds (above). **Tier 3** adds `parry_window_s` (0.2 s) and dodge i-frames (Melee Combat & Bosses), which no option extends because options never change a timer (Accessibility & Options R10). Accepted for Tier 3 as a known limit, revisit then (Decided 2026-12-01 by the designer; A&O later-tier additions after R4; X5) |
| Aim assist | Standard | — | N/A | No ranged aiming; targeting is the view ray to an interactable or seam |
| Look sensitivity | Standard | Mouse, keyboard look, stick | Not Started | Mouse 0.1 to 5, split horizontal / vertical from Alpha (linked by default); keyboard look speed 0.25 to 4; invert vertical (Input R8; Accessibility & Options R1). Keyboard-only look (Turn, Look Up/Down) exists in every default set |
| Auto-sprint / movement assists | Standard | Movement | Partial | Sprint toggle (above). No auto-run designed (Known Intentional Limitations) |
| Platforming / traversal assists | — | — | N/A | No jump in the game (Input R2; Player Controller) |
| Gamepad | Standard (Alpha) | Every action and menu | Not Started | Default layout in Accessibility & Options R9; stick sensitivity and invert; every screen navigable with d-pad, A and B (Menus & Settings R9). Steam Input not designed (Input R10) |
| Mouse never required | Standard | Menus and panels | Not Started | Every screen keyboard-complete and mouse-complete (Menus & Settings R9; art bible Section 7). No key auto-repeats; sliders step 1, or 10 with a modifier (Menus & Settings R9; Input R2) |
| Held keys across context changes | Standard | All contexts | Not Started | A context change or focus loss releases held buttons; the latch stops a still-held key acting unseen (Input R5) |
| HUD element repositioning | Comprehensive | — | Out of scope | Not designed (Known Intentional Limitations) |

---

## Cognitive Accessibility

The game's cognitive load is deliberately small on screen: four HUD elements
on a run (art bible Section 7), no minimap, compass, stir meter or run clock
(Run HUD R1), and one notice line with priorities so danger pre-empts chatter
(Run HUD R4). The main cognitive demand is the decision under the oxygen clock,
which is the game itself and is not reduced by any option (Pillar 3).

| Feature | Target Tier | Scope | Status | Implementation Notes |
|---------|-------------|-------|--------|---------------------|
| Difficulty options | Standard (template) | — | Out of scope | No option changes a rule, value or timer (Accessibility & Options R10). An assist mode is the creative director's question (its Open Questions 1). Known Intentional Limitations |
| Pause anywhere | Basic | Solo play | Not Started | Pause stops every clock, home and run, including the storm clock (Session & Authority R9; Menus & Settings R2). Auto-pause on focus loss, default on in release builds. System modals pause too. **Exceptions:** during Starting, Loading, Resolving and Stopping a press raises the busy cue instead (Input R2); in co-op (later) the menu opens without pausing |
| Tutorial persistence | Standard | Tips | Not Started | Pause menu **Tips** page lists every tip already shown, in order seen; Show guidance and Show tips again on the Comfort page (Menus & Settings later-tier additions; First-Run Guidance R7) |
| Objective clarity | Standard | — | Partial | No quests. The run's choices are read from always-visible oxygen, health and forecast, and the worth number (Run HUD R2, R3). The ship beacon is visible from every zone entrance (ADR-0012 design choice 2) |
| Visual indicators for audio-only information | Standard | All SFX carrying gameplay information | Not Started | Every warning has a visual cue in its owner's doc, from the MVP (Audio R4). Captions from Alpha (Auditory Accessibility) |
| Reading time for UI | Standard | Auto-dismissing text | Partial | Feedback line 1.5 to 5 s, notice cards 3 to 5 s (Home HUD & Panels F2), captions 2 to 6 s and restarted while the sound continues (Accessibility & Options F5), statements 10 to 30 s and dismissable only after 2 s, kept in the home pack panel (Home HUD & Panels F6, R8). Rank-1 run notices never go stale in the queue (Run HUD R4). **Below the template's 5 s floor** for short lines and cards: kept at 1.5 to 5 s (Decided 2026-12-01 by the designer, A2) |
| No time limit on choices | Standard | Dialogs and menus | Not Started | No time limit on any choice except the 15 s video revert, which defaults to the safe previous settings (Menus & Settings UI Requirements, R5). Destructive choices focus the safe option first (Menus & Settings R8) |
| Cognitive load documentation | Comprehensive | Per system | Partial | In the Per-Feature Accessibility Matrix below |
| Navigation assists | Standard | World navigation | Out of scope (by design) | No waypoints, minimap or markers (Run HUD R1); the beacon and the lit landing area are the navigation aids. Known Intentional Limitations |
| Plain language | Standard | All strings | Not Started | Whole-line templates, never concatenated fragments (ADR-0009 Decision 11); statements say exactly what was lost and why (art bible Section 7; Home HUD & Panels R8); every option has a one-line description shown beside it (Accessibility & Options R1) |
| First-launch setup | Comprehensive (elevated) | New installation | Not Started | One skippable screen, "Before you start": UI scale with live sample, Captions, Reduce motion, Hit shake, Hold time, Screen reader; Start focused (Accessibility & Options R2) |
| Presets | Standard (elevated) | Comfort page | Not Started | Hearing, Low vision, Motor; never locked; each changes only what it lists (Accessibility & Options R3) |

---

## Auditory Accessibility

Sound is Star Haul's second sense for danger (Audio Core Rules), so the
guiding rule is the template's own: **every sound that changes what the player
should do has a visual equivalent** (Audio R4: "never sound alone"), and from
Alpha a caption with direction. Captions name only what the sound tells a
hearing player: an occluded sound is captioned "muffled" with its direction,
never a distance or a position (Accessibility & Options R4, R10). Muting the
game changes nothing in play (Audio R9).

| Feature | Target Tier | Scope | Status | Implementation Notes |
|---------|-------------|-------|--------|---------------------|
| Subtitles for spoken dialogue | Basic | — | N/A | No spoken dialogue |
| Captions for gameplay-critical SFX | Comprehensive (elevated) | Audio's cue events | Not Started | Off / Warnings / All danger cues (Accessibility & Options R1, R4). Bottom centre, above the hint strip, below the crosshair, at most 3 lines, warnings kept over others; direction ahead / right / left / behind (+ above / below) from F2; shown on the same frame as the cue; `caption_floor_db` ≤ `audible_floor_db` checked in CI so nothing a hearing player hears goes uncaptioned (F2, AC 7) |
| Mono audio | Comprehensive (elevated) | Global output | Not Started | Mix summed to mono after positioning; warnings keep their floor (Accessibility & Options R1, AC 10) |
| Reduced dynamic range | Comprehensive (elevated) | Non-warning buses | Not Started | Compression above −24 dB at 3:1; the Warnings bus is never compressed and stays ≥ 6 dB over the bed (Accessibility & Options F3) |
| Independent volume controls | Basic | Master, Effects, Ambience, Music, Interface | Not Started | Five sliders at Vertical Slice (Menus & Settings R3; Audio R1). Warnings share the Effects slider but are floored `warning_floor_db` above the ambience whatever the sliders, so lowering effects never hides a warning (Audio R4, F2). MVP: master volume only (Menus & Settings R4). No voice slider (no voice) |
| Visual representations for directional audio | Comprehensive (partial) | Off-screen threats | Partial | Directional **captions** (above) and the **hit chevron** (Run HUD R6). No screen-edge indicator for unheard-but-positional sounds beyond captions, by design: showing more than the sound tells is forbidden (Accessibility & Options R10) |
| Hearing aid compatibility | Standard | High-frequency cues | Not Started | **Not designed.** Audio puts warnings "in a distinct, higher band" (Audio Core Rules, audio-director lens); every warning already has a visual cue, so no information is lost, but the cue frequency range is not audited. Open Questions A7 |
| Warnings never ducked or stolen | Standard | Warnings bus | Not Started | Audio R4, R7 |

### Gameplay-Critical SFX Audit

From Audio R3 and R4 and Accessibility & Options R4. "Caption" names the
caption setting that shows it.

| Sound Effect | What It Communicates | Visual Backup | Caption Required | Status |
|-------------|---------------------|--------------|-----------------|--------|
| Storm on the way (swell; distant thunder) | Home storm coming | Forecast icon → magenta triangle, "Storm on the way" notice / card (Storms; Run HUD R4; Home HUD & Panels R7) | Yes — Warnings | Not Started |
| Low oxygen two-note tone | Oxygen entered Low | Ring segments, magenta, triangle, pulse ≤ 2 Hz (Run HUD R1) | Yes — Warnings, "[Oxygen low]" (AC 4) | Not Started |
| Creature notices (per kind, positional) | A creature has detected the player | Creature behaviour change, visible only in view | Yes — Warnings, with direction, "[Burrower noticed you, behind]" | Not Started |
| Hunter rises (roar, then threat tone) | Escalation stepped up | Light dims one step, notice "Something bigger is coming" (ADR-0012 D4; Run HUD R4) | Yes — Warnings | Not Started |
| Hit (thud, suit crackle) | Damage taken | Chevron, inner arc drops (Run HUD R6) | Yes — Warnings | Not Started |
| Pack full thud | Pack 16 / 16 | Box outline pulses once, "Pack full" (Run HUD R3) | Yes — Warnings | Not Started |
| Death impact | Run lost | Drain to grey, death screen (Run HUD R8) | Yes — Warnings | Not Started |
| Den stir steps 1 and 2 | A den is about to wake; step 2 means stop now | **None in the world beyond the den itself** (Perception chose world cues; stir loops ignore rock) | Yes — All danger cues, with direction, "[Den stirring, left]" (AC 5) | Not Started |
| Creature chase and wind-up hiss | Imminent attack | Creature visible only in view | Yes — All danger cues | Not Started |
| Glob throw and whistle | Projectile incoming | Glob in flight (outlined if the option is on) | Yes — All danger cues, "[Glob incoming, ahead]" | Not Started |
| Escalation drone steps down | Threat level rose | Light dim (ADR-0012 D4) | Yes — All danger cues | Not Started |
| Storm show thunder and falling pieces (home) | What the storm is hitting | Pieces lean, fall, rubble; aftermath statement (Storms; Home HUD & Panels R8) | Yes — All danger cues, "[Wall falls, left]" | Not Started |
| Unstuck whoosh | The player was moved | Fade through black, "Unstuck" notice (Player Controller R9) | Yes — both settings; also read by the screen reader (Accessibility & Options R11) | Not Started |
| Drill whine rising | Seam progress | Drilling arc at the prompt (Run HUD R1) | No — visual sufficient | Not Started |
| Ore crack and chime by tier | A piece broke loose; its tier | Piece pops out; worth ticks up; tier mark | No — visual sufficient | Not Started |
| Low-health heartbeat | Health critical | Edge desaturation, crack line, arc length | No — visual sufficient; the heartbeat is in Audio R3 (X1 resolved 2026-12-01) | Not Started |
| Breathing rising while sprinting | Faster oxygen burn | Ring drains faster | No | Not Started |

---

## Platform Accessibility API Integration

Windows PC only. No console certification applies.

| Platform | API / Standard | Features Planned | Status | Notes |
|----------|---------------|-----------------|--------|-------|
| Xbox (GDK) | XAG | — | N/A | No Xbox release. XAG used only as a checklist |
| PlayStation 5 | Sony guidelines | — | N/A | No PlayStation release |
| Steam (PC) | Steam Input | None designed | Not Started | Steam Input and other remapping layers are not designed (Input R10); in-game rebinding covers keyboard and mouse |
| iOS / Android | VoiceOver / TalkBack | — | N/A | No mobile release |
| PC (Screen Reader) | Windows Narrator, NVDA, JAWS via Unity 6.3 LTS desktop screen reader support | Menus, dialogs, the first-launch screen and settings speak the focused element's name, value and description; in play only statements, the death screen and the Unstuck notice are read (Accessibility & Options R11) | Not Started | Unity 6.3 LTS lists desktop screen reader support as a key theme (`docs/engine-reference/unity/VERSION.md`), but the API is **not documented** in `docs/engine-reference/unity/` and must be verified before the R11 story (Accessibility & Options Open Questions 3). UI is UI Toolkit (ADR-0009), with a project focus graph driven by Input's snapshot, so the screen reader must read focus from that graph, not from UI Toolkit's own navigation (ADR-0009 Decision 4). Option defaults on when the system screen reader is on; "Screen reader not running" shows once if it is off |

---

## Per-Feature Accessibility Matrix

One row per system in `design/gdd/systems-index.md` (35). "Addressed" means
every concern has a designed answer in a GDD, the art bible or an Accepted
ADR; **Partial** means a concern is open or answered only at a later
milestone; "Not assessed" means this pass did not read that GDD. Load counts
are the main things the system asks the player to track at once (review
trigger above 4).

| System | Visual Concerns | Motor Concerns | Cognitive Concerns | Auditory Concerns | Addressed | Notes |
|--------|----------------|---------------|-------------------|------------------|-----------|-------|
| 1 Game Data & Tuning | Data-error screen text | None | None | None | Yes | Plain slate error screen (Menus & Settings R8) |
| 2 Session & Authority | Dialog text | None | Quit confirmations name the consequence | None | Yes | Pause stops every clock; system modals pause (R9) |
| 3 Input | Key names in hints | Holds, rebinding, toggles, no auto-repeat | Context changes | None | Partial | Rebinding screen only from Vertical Slice (Input OQ6) |
| 4 Ore & Item Economy | Ore tier by saturation | None | Values per tier | None | Yes | Facets, glint, tier mark |
| 5 Home Valley | Menu backdrop, storm sky | None | None | Valley wind | Yes | Menu view fixed 60° FOV |
| 6 Player Controller | Head bob, hand sway, FOV | Sprint hold, keyboard look | None | Footsteps (presentation only) | Yes | Comfort floor in MVP (R11) |
| 7 Save & Load | Unreadable-save screen | None | New game wording | None | Yes | Settings kept apart from the save |
| 8 Pack | Fill and worth | Drop, Quick Move (Shift-click) | 16 slots, worth, at risk (3) | Pack full thud | Yes | Keyboard alternatives for every click (Input R2) |
| 9 Tools & Gear | Hotbar fades | Use Tool hold | Equipped slot | Tool swap sound | Yes | Use Tool hold or toggle |
| 10 Gathering | Results on feedback line | Repeated presses | None | None | Partial | Repeat while held at Alpha (A&O R7) |
| 11 Building | Ghost fits / refused | Deliberate Remove hold; rotate, cycle | Cost, support rules, reasons | Piece sounds | Partial | Arm then confirm and hold multiplier at Alpha; dashed outline + cross |
| 12 Stash | Sheltered state | Panel navigation | Rows, worth | Unpack pops | Yes | Icon + word for shelter |
| 13 Crafting | Have / need | Panel navigation | Recipe requirements | None | Yes | Numbers + tick |
| 14 Storms | Forecast colour, sky dimming, rain | None | Countdown, strength, preview list | Thunder, swell, falling pieces | Partial | Reduced weather never hides the forecast; Storms OQ13 updated (X3 resolved); lightning undecided (A8) |
| 15 Home HUD & Panels | Text size, contrast, notices | Keyboard-only panels | Feedback, cards, statements | UI sounds | Partial | Short-line times 1.5 to 5 s kept (A2 decided) |
| 16 Asteroid World | Low light in the Deep | None | Zone names | Zone beds | Yes | Lamp, beacon, emissive eye-points never dimmed (ADR-0012 D4) |
| 17 Health & Damage | Low-health edges, chevron | None | Health with oxygen (2 clocks) | Hit thud; heartbeat named | Partial | Heartbeat sound in Audio R3 (X1 resolved) |
| 18 Perception | None (world cues) | None | Den state | **Stir steps are the main cue** | Partial | Captions at Alpha; visual backup is the den only |
| 19 Oxygen | Blue → magenta ring | Use Canister press | Oxygen, canisters, preview (3) | Low tone, breathing | Yes | Segments, triangle, pulse ≤ 2 Hz |
| 20 Creature AI | Magenta vs ore | None | Creature kinds and states | Notice, chase, hiss, glob | Partial | Captions and outlines at Alpha |
| 21 Mining | Seam progress | Held drilling | Seam tier, drop rules | Drill, crack, chime | Yes | Use Tool toggle in the MVP |
| 22 Run Flow | Death screen | Dismiss press | "Lost:" list | Death snapshot | Yes | Death screen read by the screen reader |
| 23 Hunter Escalation | Light dim | None | Threat level | Roar, drone | Partial | Captions at Alpha; dim + notice from the MVP |
| 24 Run HUD | Four elements, edges, chevron | Pack panel | Oxygen, health, worth, forecast, notices (5) | Warnings | Partial | Load 5: above the review trigger; answered by priority notices and always-visible clocks (R2, R4) |
| 25 Visual Feedback & Lighting | Dim, drain, edges | None | None | None | Yes | Never hue for mood (R9) |
| 26 Audio | — | None | None | Whole system | Partial | Hearing-aid audit not designed (A7) |
| 27 Menus & Settings | Text floor, focus | Keyboard complete | Settings pages | UI ticks | Yes | Accessibility floor in its UI Requirements |
| 28 First-Run Guidance | Tips | None | Tips persistence | None | Yes | Tips page; slides become fades |
| 29 Accessibility & Options | — | — | Option descriptions, presets | Captions | Yes | Source of this document |
| 30 Ship & Destination Map | Not assessed | Not assessed | Not assessed | Not assessed | Not assessed | Alpha; review before its UX spec |
| 31 Farming | Not assessed | Not assessed | Not assessed | Not assessed | Not assessed | Alpha; adds a gold overfill segment on the health arc (Run HUD later tiers) |
| 32 Co-op Sessions | — | — | — | Voice / text chat would bring CVAA | Not assessed | Not Started |
| 33 Stealth & Guard AI | Security pips, Sneak icon | Sneak hold or toggle | Security level, shift timer | Warden cues | Partial | Warden captions and outlines now in A&O's later-tier additions (X4 resolved) |
| 34 Melee Combat & Bosses | Hit flash, parry flash, notch flash | Block hold; parry window; dodge | Boss phases, tells | Tells | Partial | No timing assist: known limit accepted for Tier 3 (X5); flashes in F6's list (X2); captions for tells in A&O later-tier additions (X4) |
| 35 Market & Trading | Not assessed | Not assessed | Not assessed | Not assessed | Not assessed | Full Vision |

---

## Accessibility Test Plan

Tests follow the project's evidence rules: Logic rows are automated unit
tests, UI and Visual rows need a retained screenshot in
`production/qa/evidence/` (coding standards; Accessibility & Options AC 19).
Most rows trace to an existing acceptance criterion.

| Feature | Test Method | Test Cases | Pass Criteria | Responsible | Status |
|---------|------------|------------|--------------|-------------|--------|
| Text floor | Automated — CI check on `design_px` | Every USS text size | None below 16 (Home HUD & Panels F1) | ui-programmer | Not Started |
| Text overflow | Automated — CI string check with pseudo-locale `qps` | Every field at 1080p, scale 1 | No overflow at +30% (ADR-0009 Decision 11; Home HUD & Panels AC 29) | ui-programmer | Not Started |
| Text contrast | Automated — contrast analyser on screenshots | Each text colour on slate; statements; captions | Text ≥ 4.5:1; captions ≥ 7:1 | ux-designer | Not Started |
| UI scale | Manual — screenshots at scale 1.0 and 2.0, at 1280×720 and 2560×1440 | Every HUD state, every panel, every menu | Nothing clipped; panels switch to tabs; caption block never covers the crosshair (A&O Edge Cases) | qa-tester | Not Started |
| Flash safety | Automated — CI over every owner's pulse rate | All pulsing elements | None > 2 Hz with > 10% luminance change (A&O F6, AC 16) | technical-artist | Not Started |
| Colour-blind pairs | Manual — simulator (Coblis) on screenshots, outlines on and off | Each pair in the audit table | Every pair separable without colour (A&O OQ7) | art-director | Not Started |
| Reduce motion | Manual + EditMode test on `CameraRig` gate | Camera, HUD animations, unpack, outline pulse | No shake, bob, sway or slide; every state still shown (ADR-0010 validation; A&O AC 11) | qa-tester | Not Started |
| Input remapping | Manual — rebind every action to non-defaults, play home and a run | All contexts | All actions work; conflicts refused; Escape and Enter reserved; bindings persist (Menus & Settings AC 9) | qa-tester | Not Started |
| One-handed and default sets | Automated — conflict and reachability check | Standard, one-handed left, right | Zero conflicts in every context; every live action reachable (Input AC 49; A&O AC 13) | gameplay-programmer | Not Started |
| Holds and arm then confirm | Automated | Multipliers ×0.5, ×2, ×3; arm window, gap, disarm cases | A&O AC 2, AC 3 | gameplay-programmer | Not Started |
| Hold toggles | Manual | Sprint, Use Tool toggled through a full run | No state needs a sustained hold except Remove Piece (arm alternative) | qa-tester | Not Started |
| Captions | Automated + Integration | Direction bearings, timing, line limit, floor check | A&O AC 4 to AC 8 | gameplay-programmer | Not Started |
| Mono and reduced range | Integration | Bed −12 dB; mono output | A&O AC 9, AC 10 | sound-designer | Not Started |
| Options never change rules | Integration — recorded run replayed with every option on | Full run | Identical Simulation (A&O AC 15) | qa-tester | Not Started |
| Presets | Automated | Each preset | Sets exactly its listed options (A&O AC 17) | ui-programmer | Not Started |
| Keyboard-only menus | Manual | Every screen | Every setting reachable; Escape backs out of every screen (Menus & Settings AC 12) | qa-tester | Not Started |
| Menu screen reader | Manual — Narrator and NVDA | Title, first-launch, every Settings page, dialogs, death screen | Focused element's name, value and description spoken (A&O AC 18) | ux-designer | Not Started |
| Gamepad | Integration (Alpha) | Every action and menu | A&O AC 14 | qa-tester | Not Started |
| Playtest — sound off | Playtest | Den stirs and globs with captions vs sound | Survival within 10 points (A&O AC 20) | producer | Not Started |
| User testing — colour-blind and motor | User testing, if participants are available | Full run with presets | No session-stopping confusion | producer | Not Started |

---

## Known Intentional Limitations

| Feature | Tier Required | Why Not Included | Risk / Impact | Mitigation |
|---------|--------------|-----------------|--------------|------------|
| Difficulty / assist modes (more oxygen, less damage, slower hunters) | Comprehensive | Options must never change the bet (Accessibility & Options R10; Pillar 3) | Players who cannot meet the oxygen clock or creature pressure even with every motor and perception option are excluded | Creative director decides (A&O OQ1, before Alpha content lock); pause anywhere in solo; all perception and control options |
| HUD element repositioning | Comprehensive | Not designed; the HUD layout is fixed by the art bible's four-element design | Players with limited peripheral vision or eye-gaze hardware | UI scale, Solid HUD backing, captions at bottom centre |
| Colour-blind palette filter | Standard (as "colourblind mode") | Rejected: the closed palette's meanings are the readability system (A&O tension (a); art bible Section 4) | Players relying on recolouring | Every colour signal has a permanent shape, motion or text backup; Stronger threat outlines; simulator check (A&O OQ7) |
| Text floor 16 px at 1080p (template suggests 24 px menus, 20 px HUD) | Standard | Art bible Section 7 floor for a PC played at desk distance, with UI scale to 2.0 | Low-vision players at scale 1.0 | UI scale offered on the first-launch screen with a live sample; Low vision preset sets 1.5 (16 px kept: Decided 2026-12-01 by the designer, A3) |
| Separate HUD and menu scale | Standard (template) | One `ui_scale` drives every panel (ADR-0009 Decision 10) | A player wanting a large HUD and compact menus | One scale up to 2.0 |
| Caption customisation beyond size | Exemplary / Comprehensive | Fixed style: cream on always-solid slate, fixed position | Players needing other colours or positions | 14.5:1 contrast; size 1.0 to 2.0 |
| High contrast mode | Comprehensive | Not designed beyond Solid HUD backing | Low-vision players in the world view | Solid HUD backing; Stronger threat outlines |
| Brightness / gamma control | Basic | Not designed in any GDD | Players on dim displays in the Deep | No brightness setting (Decided 2026-12-01 by the designer, A5); helmet lamp and lit landing area |
| Haptic alternatives | Exemplary | No rumble designed | Deaf gamepad players | Captions and visual cues cover every warning |
| One-handed gamepad layout | Standard (one-hand mode) | Only keyboard layouts designed (A&O R8) | One-handed gamepad players | Full gamepad rebinding (Input R7) |
| Auto-run | Standard (movement assists) | Not designed | Players who cannot hold a direction | Sprint toggle; keyboard rebinding |
| Navigation markers / waypoints | Standard | Run HUD R1 forbids minimap, compass and markers (world cues instead) | Players with spatial-memory difficulty | Ship beacon visible from every zone entrance; lit landing area |
| Block hold (Tier 3) without toggle; parry and dodge timing without extension | Standard | Options never change a timer (A&O R10); Block is not listed under Input R8's toggles | Motor-impaired players in Tier 3 combat | Accepted for Tier 3 as a known limit, revisit then (Decided 2026-12-01 by the designer; A&O later-tier additions; X5) |
| Screen reader for HUD and world | Exemplary | Menus only (A&O R11) | Blind players cannot play the game world | Statements, death screen and Unstuck notice are read |
| Rebinding screen in the MVP | Standard | Arrives at Vertical Slice (Menus & Settings tension (b)) | MVP players who need other keys | Development builds can set bindings (Input R7); recorded gap (Input OQ6) |
| Languages other than English | — | MVP ships in English only (ADR-0009 choice A) | Non-English readers | String tables ready for more languages; pseudo-locale CI |

---

## Audit History

| Date | Auditor | Type | Scope | Findings Summary | Status |
|------|---------|------|-------|-----------------|--------|
| 2026-12-01 | Internal — ux-designer (`/ux-design accessibility`, subagent) | Design review | Every accessibility decision in the GDDs, art bible and ADR-0009/0010/0012 against the Standard tier | Standard met by design at Alpha, with seven Comprehensive features elevated; 6 cross-document conflicts (X1 to X6) and 8 open questions (A1 to A8); nothing implemented yet | Open |

---

## External Resources

| Resource | URL | Relevance |
|----------|-----|-----------|
| WCAG 2.1 (Web Content Accessibility Guidelines) | https://www.w3.org/TR/WCAG21/ | Contrast (1.4.3) and three-flashes (2.3.1) limits used here |
| Game Accessibility Guidelines | https://gameaccessibilityguidelines.com | Basic and intermediate checklist (A&O accessibility-specialist lens) |
| AbleGamers Player Panel | https://ablegamers.org/player-panel/ | User testing with disabled players |
| Xbox Accessibility Guidelines (XAG) | https://docs.microsoft.com/gaming/accessibility/guidelines | Checklist only |
| Colour Blindness Simulator (Coblis) | https://www.color-blindness.com/coblis-color-blindness-simulator/ | The art bible's pair check (A&O OQ7) |
| Accessible Games Database | https://accessible.games | Examples |
| CVAA | https://www.fcc.gov/consumers/guides/21st-century-communications-and-video-accessibility-act-cvaa | Becomes relevant only if co-op adds chat |
| Unity 6.3 LTS engine reference | `docs/engine-reference/unity/VERSION.md` | Desktop screen reader support (API unverified) |

---

## Open Questions

| # | Question | Owner | Deadline | Resolution |
|---|----------|-------|----------|-----------|
| A1 | **Confirm the tier: Standard with seven Comprehensive features elevated** (recommended), or Comprehensive, which would need difficulty assists and HUD repositioning designed or listed as exceptions. A scope commitment. | designer | Before the Pre-Production gate | **Closed: Decided 2026-12-01 by the designer**: Standard plus the seven Comprehensive features, met at Alpha |
| A2 | Short lines and notice cards auto-dismiss in 1.5 to 5 s (Home HUD & Panels F2), below the template's 5 s minimum for actionable text. Accept (the forecast, clocks and statements persist; captions repeat), or raise `notice_min_s` (range allows up to 6)? | designer, ux-designer | Before the HUD UX spec | **Decided 2026-12-01 by the designer**: keep 1.5 to 5 s |
| A3 | Keep the 16 px floor at scale 1.0, or raise the menu floor towards the template's 24 px? | designer, art-director | Before the menus UX spec | **Decided 2026-12-01 by the designer**: 16 px minimum kept; a deliberate limitation |
| A4 | The caption line's base `design_px` (before Caption size 1.25) is not set in any doc. | Accessibility & Options (ux-designer) | Captions story | Open (left to Accessibility & Options by the designer, 2026-12-01) |
| A5 | No brightness or gamma control exists (a Basic-tier item). Add one, or record why the Deep's lamp lighting makes it unnecessary? | designer, art-director | Vertical Slice | **Decided 2026-12-01 by the designer**: no brightness setting |
| A6 | Verify Unity 6.3's desktop screen reader API and how it reads ADR-0009's custom focus graph (A&O OQ3). | unity-ui-specialist | Before the R11 story | Open |
| A7 | Audit warning cues for high-frequency-only content (hearing aids); Audio places warnings in a higher band. | audio-director | Before the Audio content pass | Open |
| A8 | Does the storm show have lightning flashes at all? A&O R10 and the art bible mention lightning; Storms and Visual Feedback & Lighting do not design it (Storms OQ13). If yes, it enters F6's check. | designer, Storms owner | Storms' next review | Open |

### Conflicts found (not edited; for each owner)

| # | Conflict | Docs | Suggested owner |
|---|---|---|---|
| X1 | **Resolved 2026-12-01:** heartbeat added to Audio R3 (Audio owns the sound; Health & Damage and Run HUD the trigger). A **low-health heartbeat** is named as a low-health cue (Health & Damage UI Requirements "Accessibility"; Run HUD Visual/Audio "(heartbeat)"), but Audio's soundscape and warning tables (R3, R4) have no heartbeat. Either Audio adds it or the two docs drop it. | health-and-damage.md, run-hud.md, audio.md | Audio / Health & Damage |
| X2 | **Resolved 2026-12-01:** 2 Hz everywhere; A&O F6 `flash_max_hz` = 2 with the Tier 3 flashes listed (registry updated). Flash and pulse limits use two numbers: "no faster than about twice a second" (art bible Section 7; Home HUD & Panels and Run HUD accessibility floors) and `flash_max_hz` = 3 (A&O F6). Not contradictory if 2 Hz is the HUD design limit and 3 Hz the CI ceiling, but F6's element list should also name the Tier 3 flashes (Melee's hit flash, parry flash, the 4 s dodge notch on the oxygen ring). | art-bible.md, accessibility-and-options.md, melee-combat-and-bosses.md, run-hud.md | Accessibility & Options |
| X3 | **Resolved 2026-12-01:** Storms OQ13 updated; lightning stays open (A8). Storms Open Questions 13 still asks for thunder and falling-piece captions and a lightning flash rule, which A&O R4 and R10 now answer; Storms OQ13 is stale (lightning itself stays open, A8). | storms.md, accessibility-and-options.md | Storms |
| X4 | **Resolved 2026-12-01:** added to A&O's later-tier additions (after R4), not MVP. Later-tier docs expect A&O features that A&O does not list: Melee wants captions for tells ("[Brute winding up, left]") and the heavy strike scaled by the hold multiplier; Stealth & Guard AI wants captions for warden cues and threat outlines on wardens. A&O R4's caption table, R5's threat list (burrower, spitter, hunter) and F1 (deliberate holds only, Input R9) do not include them; scaling `heavy_hold_s` also needs a ruling against R10 ("no option changes a timer"). | melee-combat-and-bosses.md, stealth-and-guard-ai.md, accessibility-and-options.md, input.md | Accessibility & Options |
| X5 | **Resolved 2026-12-01:** accepted for Tier 3 as a known accessibility limit in A&O, revisit then. Tier 3 adds timed inputs (`parry_window_s` 0.2 s, dodge i-frames 0.25 s) and a hold-only Block, while A&O R10 forbids options that change timers; the Standard tier's "no timed input that cannot be extended or toggled" will not hold at Tier 3 unless A&O OQ1 is decided. | melee-combat-and-bosses.md, accessibility-and-options.md | creative-director (A&O OQ1) |
| X6 | Priority label: Accessibility & Options is **Alpha** in the systems index and its own header; the tier in this document is therefore met at Alpha, not at the Vertical Slice. No doc conflict, but any plan that assumes captions or presets in the Vertical Slice is wrong. | systems-index.md, accessibility-and-options.md | producer |

### Decisions taken on the designer's behalf (2026-12-01, standing approval)

1. **Tier: Standard with seven Comprehensive features elevated** (over
   Comprehensive with two exceptions, or Basic). *Major; confirmed by the
   designer 2026-12-01 (A1 closed).*
2. The tier is met at **Alpha**, with stated MVP and Vertical Slice floors.
3. The Standard "colourblind mode" requirement is counted as met by permanent
   non-colour backups plus Stronger threat outlines, as A&O chose; recorded
   as a limitation, not hidden.
4. "Subtitles with speaker identification" is N/A (no speech); captions naming
   the source stand in.
5. Template rows for mobile, console and aim assist marked N/A.
6. GDDs and ADRs were not edited; conflicts listed above.
7. Sections authored in one pass and written once (no per-section approval
   prompts), under the standing approval.
