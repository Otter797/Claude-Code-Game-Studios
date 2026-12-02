# Accessibility & Options

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (UX conflict fixes, decided by the designer: F6 flash_max_hz 2 Hz (was 3) with the Tier 3 flashes listed, AC 16; later-tier caption, outline and hold-time additions after R4; Tier 3 parry and dodge windows recorded as a known accessibility limit); 2026-12-01 (ADR-0009 sync, designer confirmed choice A: the MVP ships in English only (Open Questions 2 partly decided)); 2026-11-30 (gate-concern fixes, cross-GDD review r2: Tuning column headed Apply (Info)); 2026-11-29
> **Last Verified**: 2026-11-29
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-29 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: every danger cue gets a second channel a player can turn up (captions with direction, stronger threat outlines; R4, R5), and no option can hide a warning (R10). Pillar 3 is protected: options change how the game is seen, heard and controlled, never the risk (R10; the assist-mode question is left open, Open Questions 1). No anti-pillar touched.

## Summary

Accessibility & Options is the set of player options that let more people
see, hear, control and stand Star Haul: captions with direction for every
warning and positional danger, mono and reduced-range audio, stronger threat
outlines, a solid HUD backing, motion and shake switches, a multiplier for
deliberate holds and an arm-then-confirm alternative, repeat-while-held
gathering, split sensitivity, a one-handed preset and the gamepad layout. It
adds a first-launch setup screen and a screen reader for menus. It never
changes the game's rules or risk, and never hides a warning.

> **Quick reference** — Layer: `Presentation` · Priority: `Alpha` · Key deps: `Menus & Settings, Input, Audio, Home HUD & Panels, Run HUD`

## Overview

Accessibility & Options collects the player options that other design docs
asked for and left to Alpha, and adds the ones a game about reading danger
needs: **captions** with a direction for every warning and positional danger
cue (Audio's UI Requirements and Open Questions 4), **mono audio** and
**reduced dynamic range** (Audio), **stronger threat outlines** and a **solid
HUD backing** for low vision and colour blindness (art bible, Section 4's
backup cues), **head bob** and **hit shake** switches (Player Controller,
Health & Damage), a **hold-time multiplier** and an **arm-then-confirm**
alternative for deliberate holds, split horizontal and vertical
sensitivity, toggles that come back after a context change and a
**one-handed preset** (Input Open Questions 9), **repeat while held** for
gathering (Gathering Open Questions 4), and the **gamepad** default layout
(Input R10). It adds a **first-launch setup** screen and a **screen reader**
for menus.

The system owns these options' meaning, ranges, defaults and grouping on
Menus & Settings' Comfort page (its R3), the captions' text and rules, the
one-handed and gamepad layouts, the first-launch screen, and the safety rule
that no option hides a warning. Each option is applied by the system it
touches (Input, Audio, the HUDs, Player Controller, Visual Feedback &
Lighting), through the interface that system already offers. Settings are
stored by Menus & Settings (its R7), per installation, never in the save.

It owns no game rules: no option changes oxygen, damage, creature senses,
costs or timers (R10). Whether Star Haul should ever offer an assist mode
that does is a separate question for the creative director (Open
Questions 1).

## Player Fantasy

**The danger is readable however I play.** A player who cannot hear the den
reads "[Den stirring, left]" at the bottom of the screen and eases off, just
as a hearing player does at the sound. A player who cannot tell magenta from
teal sees the burrower's thick pulsing outline against the faceted ore. A
player who cannot hold a key for a second taps Remove once to arm it and once
more to confirm. Each of them makes the same bet the game is about, with the
same information.

*Pillar 2*: "Danger is always readable and can be scouted before it is
lethal." Readable for everyone: every danger reaches at least two senses,
and the player can strengthen the one they rely on.
*Pillar 3*: the sting stays the same size for everyone. Options change how
the game reaches the player, never what it costs them.

Specialist lens (creative direction, in-session; framing **Direct**). Three
framings were weighed:

1. **"The danger is readable however I play"** (chosen). Asks: a second
   channel for every danger cue; motor options for every hold and repeat;
   never a different game.
2. **"An easier game for those who need it"**: assist modes that slow
   oxygen or soften damage. Not chosen as the lead: it changes the bet the
   game is about (Pillar 3); kept as an open question, not dismissed.
3. **"A checklist"**: the industry's standard option list. Kept as the
   floor (R1 covers the common list), not the lead: Star Haul's specific
   need is danger cues.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Meta, the *UI systems* row for an options screen (game-designer primary;
ux-designer, ui-programmer, art-director, technical-artist supporting), with
the systems index's owner, **accessibility-specialist**, added as a primary
role because the system is that specialist's domain.

- **accessibility-specialist.** Cover the four areas (seeing, hearing,
  motor, cognition and comfort); show the main options before play, not
  buried; never colour alone, never sound alone; captions with direction and
  speaker or source; hold and repeat alternatives; check against the Xbox
  Accessibility Guidelines and the Game Accessibility Guidelines' basic and
  intermediate items.
- **game-designer.** Options must not change the bet. Warns: an option that
  shows a danger the hearing player cannot see (a creature through rock on
  the minimap) gives the captioned player more, not equal, information; a
  caption must name only what the sound itself tells.
- **ux-designer.** Group by need, not by system; every option says in one
  line what it does; presets for common needs; the first-launch screen is
  one screen, skippable, and can be found again.
- **ui-programmer.** Each option goes through its owner's existing setting
  or interface (Input's R8 table, Audio's buses, the HUDs' F1); captions are a
  new HUD layer fed by Audio's published cue events.
- **art-director.** No colour filters: the palette is closed (art bible,
  Section 4); strengthen the shape and motion backups instead (outline width,
  pulse). The solid backing is the slate panel at full opacity.
- **technical-artist.** Threat outlines use the same outline pass as the
  in-reach highlight, so the cost is one extra width parameter; nothing new
  renders per creature.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) colour-blind filters (a full-screen recolour) or stronger shape
and motion cues: **stronger cues, no filters** (chosen; the palette's meaning
is kept); (b) assist options that change rules (slower oxygen, less damage)
in Alpha or none: **none in Alpha**; options change perception and control
only, and the question goes to the creative director (chosen; *major*); (c)
a first-launch setup screen or options only in Settings: **a one-screen
setup at first launch** (chosen).

**R1. The options.** On Menus & Settings' Comfort page (its R3), grouped
under five headings. "Applied by" names the system that does the work; "Now"
marks options that already exist in an earlier milestone and are only
listed here.

| Group | Option | Values (default) | Applied by |
|---|---|---|---|
| **Motion** | Reduce motion | on / off (off) | Player Controller, HUDs (Menus & Settings, now) |
| | Head bob | on / off (off) | Player Controller (its F5 bob amplitude to 0); forced off and greyed out while Reduce motion is on |
| | Hit shake | on / off (on) | Health & Damage's short shake; Run HUD; forced off and greyed out while Reduce motion is on |
| | Field of view | 60° to 90° (70°) | Player Controller (Menus & Settings, now) |
| **Seeing** | UI scale | 1.0 to 2.0 (1.0) | HUDs' F1 (Menus & Settings, now) |
| | Solid HUD backing | on / off (off) | HUDs: the slate panel behind every text element at full opacity |
| | Stronger threat outlines | on / off (off) | Visual Feedback & Lighting: creatures and globs get a thick outline that pulses (F4) |
| | Crosshair | small / large / large with ring (small) | Player Controller's crosshair |
| | Reduced weather effects | on / off (off) | Visual Feedback & Lighting, Audio (Menus & Settings, now): reduces rain density and wind sway only; the sky wall, the sun dimming, the storm light and the forecast are unchanged (Visual Feedback & Lighting, Edge Cases) |
| **Hearing** | Captions | off / warnings / all danger cues (off) | This system (R4), from Audio's cue events |
| | Caption size | 1.0 to 2.0 (1.25) | This system |
| | Mono audio | on / off (off) | Audio (the mix summed to mono after positioning) |
| | Reduced dynamic range | on / off (off) | Audio (F3) |
| **Controls** | Hold time | 0.5× to 3× (1×) | Input (F1 here) |
| | Holds | hold / arm then confirm (hold) | Input (R6 here) |
| | Repeat gather while held | on / off (off) | Gathering, through Input (R7 here) |
| | Horizontal / vertical sensitivity | 0.1 to 5 each (1.0, linked) | Input (R8 there: sensitivity split in two) |
| | Restore toggles after a menu | on / off (off) | Input (R5 there: Sprint and Sneak toggles come back on returning to On Foot; a toggled Use Tool never does) |
| | Keyboard layout | standard / one-handed left / one-handed right (standard) | Input (R8 here) |
| | Gamepad | default layout; stick sensitivity; invert | Input (R9 here) |
| **Reading** | Screen reader for menus | on / off (off; on when the system screen reader is on) | Menus & Settings' screens (R11 here) |
| | Tips and Next line | Show guidance (First-Run Guidance R7) | First-Run Guidance |

Every option takes effect at once and has Reset to default (Menus & Settings
R3). Its one-line description shows beside the focused option.

**R2. The first-launch setup.** The first time the game starts on an
installation (no settings file, Menus & Settings R7), before the title, one
screen titled "Before you start" offers: UI scale (with a live sample line),
Captions, Reduce motion, Hit shake, Hold time and Screen reader, each with
its description, plus **Start** (focused) and "More options later in
Settings, Comfort". Start or Escape keeps what is shown and writes the
settings file. The screen never shows again on that installation; the same
options are on the Comfort page. If the system screen reader is on, the
screen is read aloud as it opens (R11).

**R3. Presets.** The Comfort page offers three presets that set a group of
options at once, never locked, shown with what they change:

| Preset | Sets |
|---|---|
| **Hearing** | Captions: all danger cues; Caption size 1.5; Stronger threat outlines on |
| **Low vision** | UI scale 1.5; Solid HUD backing on; Crosshair large with ring; Stronger threat outlines on; Caption size 1.5 |
| **Motor** | Hold time 2×; Holds: arm then confirm; Repeat gather while held on; Sprint and Use Tool toggles on (Input R8) |

A preset changes only the options it lists; changing one afterwards leaves
the rest.

**R4. Captions.** With Captions on, a caption line at the bottom centre
(above the hint strip, below the crosshair) shows short bracketed text for
Audio's cues:

| Setting | Captioned cues |
|---|---|
| Warnings | Audio R4's warning table: storm on the way, low oxygen, creature notices, hunter rises, hit, pack full, death |
| All danger cues | Also: den stir steps 1 and 2 (Perception), a creature's chase and wind-up hiss, glob throw and whistle (Creature AI), the escalation drone dropping a step (Audio R3), and during a storm at home thunder and each piece falling ("[Thunder]", "[Wall falls, left]"; Storms, Visual/Audio) |

Each caption names the source and, for positional sounds, its direction from
the player (F2): "[Burrower noticed you, behind]", "[Den stirring, left]",
"[Glob incoming, ahead]". Non-positional cues have none: "[Oxygen low]". At
most `caption_lines_max` (3) lines show, newest at the bottom; a cue already
showing restarts its timer and updates its direction instead of adding a
line. A caption stays for F5's time. The same text in the same direction
within 1 s shows once (as Home HUD & Panels R6). Captions name only what the
sound tells a hearing player (the game-designer lens): a sound occluded by
rock is captioned "muffled" and keeps its direction, never a distance or a
position the sound does not give.

**Later-tier additions (not MVP; decided 2026-12-01 by the designer).** Each
applies from its owner's tier, Tier 3 for Melee Combat & Bosses (Stealth & Guard
AI's tier for its items):

- *Captions* under All danger cues: Melee's tells with direction ("[Brute
  winding up, left]", "[Titan slam, ahead]"; its UI Requirements 5) and Stealth
  & Guard AI's warden cues ("[Warden suspicious, left]", "[Warden searching,
  behind]"; its UI Requirements).
- *Stronger threat outlines* (R5) also on wardens (Stealth & Guard AI).
- *Hold time* (F1) also scales Melee's heavy strike (`heavy_hold_s`, its
  Tuning), as a deliberate hold.
- **Known accessibility limit (accepted for Tier 3, revisit then):** Melee's
  parry window (`parry_window_s`, 0.2 s) and dodge i-frames (`dodge_iframe_s`,
  0.25 s) are not extendable by any option (R10), and Block is hold-only.
  Revisit with Open Questions 1 before Tier 3.

**R5. Stronger threat outlines.** With this on, every living threat
(burrower, spitter, hunter) and every glob in flight gets an outline
`threat_outline_px` wide in Threat Magenta with a slow pulse (F4), visible
only where the creature itself is visible: never through rock. Ore, the
player's own pieces and teammates never get it, so the outline means
"threat" alone.

**R6. Arm then confirm.** With Holds set to arm then confirm, every
deliberate hold (Input R9: Remove Piece, and any later one) becomes two
presses: the first arms it (the hold ring shows full and the feedback line
reads "Press again to confirm"), the second within `arm_window_s` (3 s), on
the same target, confirms, but only once the arming press has been released
and the second press starts at least Input's `arm_min_gap_s` (0.25 s) after
it (Input R9): a tremor's double press never confirms, and a press inside the
gap is ignored and does not disarm. Anything else (another action, the window
running out) disarms with no effect; when the aim moves off the target, the
owner (Building, for Remove Piece) cancels the armed removal through Input's
`Disarm(action)` call (Input R8). The safety of the hold is kept: one press
never removes anything.

**R7. Repeat gather while held.** With this on, Gathering's **repeat latch**
applies (Gathering R6, "Held E"): a press that sends a gather arms the latch,
and while Interact stays held each pile is gathered as its "E  Gather" prompt
appears, so the player can hold E and walk from pile to pile. Between piles
(no prompt: walking, looking at a stash, a pile out of range) the latch
pauses without disarming. It disarms when Interact is released, on a refusal
other than Busy, on a "(pack full)" result or when the Pack full prompt
shows; only a fresh press re-arms it. It never repeats any other Interact (a stash, a workbench, the
ship), and it is ignored for Input's no-auto-repeat rule only on gather
spots (Input R2 is otherwise unchanged).

**R8. The one-handed layouts.** Two alternative default binding sets that
put every action reachable on one side of the keyboard plus the mouse. The
player can still rebind any action from them (Menus & Settings R6).

| Action | One-handed left | One-handed right |
|---|---|---|
| Move | W A S D | I J K L |
| Sprint | Left Shift | Right Shift |
| Sneak (Tier 2b) | Left Ctrl | Right Ctrl |
| Dodge (Tier 3) | Space | Right Alt |
| Block (Tier 3) | Mouse right, or Left Alt on the keyboard | Mouse right, or U on the keyboard |
| Interact | E | O |
| Build Mode | B | H |
| Open Pack | Tab | M |
| Pause / Back | Escape | Backspace (Escape still works) |
| Use Tool, Place | Mouse left, or F | Mouse left, or N |
| Remove Piece | Mouse right, or X (hold or arm) | Mouse right, or / (hold or arm) |
| Next / Previous Piece | 5 / 4 | ] / [ |
| Turn left / right (no mouse) | Z / C | , / . |
| Look up / down (no mouse) | T / V | ; / ' |
| Navigate (Panel, Run Pack, Menu) | R / V / Z / C (up / down / left / right) | Arrow keys |
| Confirm (second binding; Enter always works) | Space | ' |

The exact keys are **provisional** and checked by Input's conflict rule per
context (Input R7) when the layouts are authored (Open Questions 4); Input's
conflict check confirms them. This table fixes that each layout is complete
on its side and, as chosen (revised 2026-11-29 after Input's fourth review),
free of clashes inside its own contexts: on the left, Block is off Q (Use
Canister keeps Q) and look up / down is off R and F (Rotate Piece keeps R, Use
Tool and Place keep F); on the right, Open Pack is off P (Pause / Back's P).
Keys shared between rows are only in contexts that are never active together
(Navigate and the second Confirm live in Panel, Run Pack and Menu; Turn, Look,
Rotate and Dodge in On Foot and Build).

**R9. Gamepad.** The gamepad default layout (Input R10 defers it here): left
stick move, right stick look (Input F3), A Interact and Confirm, B Back, X
Open Pack, Y Build Mode, right trigger Use Tool and Place, left trigger
Remove Piece (hold or arm; Build) and, from Tier 3, Block (On Foot), left
stick press Sprint, Start Pause, d-pad left and right cycle pieces and tools.
From the later tiers: **Dodge on right stick press** (Tier 3) and **Sneak on
d-pad down, as a toggle** (Tier 2b), so neither shares B (Back) or the left
stick press (Sprint); Input's per-context conflict check (its R7) confirms
the set when it is authored. Stick sensitivity and invert are options. Every
screen is navigable with the d-pad and A and B (Menus & Settings R9). Hint
strips show gamepad glyphs while the last input was a gamepad (Input R6).

**R10. What options never do.** No option:

- changes a game rule, value or timer (oxygen, damage, creature senses,
  costs, storms, run length);
- lets anything flash faster than F6 allows: every pulsing or flashing
  element, storm lightning included, stays within `flash_max_hz` (F6);
- hides, shortens or quiets a warning: Warnings keep their floor above the
  bed (Audio F2) with Mono or Reduced range on (F3); the forecast is never
  hidden by Reduced weather (Storms, Edge Cases); Captions never replace the
  warnings' visual cues;
- shows information the default game does not give (no positions through
  rock, no distances);
- is required to finish the game.

**R11. Screen reader for menus.** With it on, menus, dialogs, the
first-launch screen and settings speak the focused element's name, value and
description through the operating system's screen reader, using the engine's
desktop screen reader support (Unity 6.3 LTS; the API is to be checked
against `docs/engine-reference/unity/` before the story, Open Questions 3).
In play, only statements (Home HUD & Panels R8), the death screen and Player
Controller's "Unstuck: moved to a safe spot" notice (its R9: the view fades
through black, so the player needs to hear why they moved) are read; the
HUDs are not. The Unstuck notice is also captioned under both caption
settings (R4) as "[Unstuck: moved to a safe spot]", with Audio's unstuck
sound.

### States and Transitions

| State | Means |
|---|---|
| **First launch** | No settings file: the setup screen shows before the title (R2) |
| **Configured** | Settings file present; options applied at start |
| **Arming** (per deliberate hold, arm then confirm) | First press made, window open (R6) |
| **Caption showing** (per line) | A cue captioned, F5's time running |

| From | To | Trigger |
|---|---|---|
| First launch | Configured | Start or Escape on the setup screen |
| Configured | First launch | The settings file is missing or reset to defaults by the player ("Reset all settings") |
| Idle | Arming | First press of a deliberate action on a valid target |
| Arming | Confirmed (action sent) | Second press on the same target within `arm_window_s` |
| Arming | Idle | Window ends, aim leaves the target, another action, or a context change |
| Caption showing | Gone | F5's time ends (restarted by the same cue) |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Menus & Settings (27) | Both | Comfort page layout; settings file keys (`access.*`); first-launch hook; screen reader on its screens | Menus & Settings stores and draws |
| Input (3) | Out | Hold time, arm-then-confirm, split sensitivity, restore toggles, one-handed and gamepad layouts, gather repeat | Input applies |
| Audio (26) | Both | In: cue events with source, kind and position. Out: mono, reduced range | Audio |
| Home HUD & Panels (15), Run HUD (24) | Out | Solid backing, UI scale, the caption line, crosshair | The HUDs draw |
| Visual Feedback & Lighting (25) | Out | Stronger threat outlines; reduced weather | Visual Feedback & Lighting |
| Player Controller (6) | Out | Head bob off, crosshair style, field of view, Reduce motion | Player Controller |
| Health & Damage (17) | Out | Hit shake off | Health & Damage (presentation part) |
| Gathering (10) | Out | Repeat while held | Gathering |
| Perception (18), Creature AI (20), Hunter Escalation (23) | In (via Audio) | Stir steps, notices, chases, globs, rises for captions | Their owners publish; Audio emits cues |
| First-Run Guidance (28) | Shared | Show guidance on the Comfort page; tips follow UI scale | First-Run Guidance |
| Session & Authority (2) | In | Contexts (arming cancels on a change) | Session & Authority |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable run at its minimum, maximum and 0. None of these
feeds a game rule; F2, F3 and F6 carry CI checks that protect Pillar 2 (a
caption for everything a hearing player can hear, warnings kept above the
bed, nothing flashing).

### F1. Hold time

The hold_time formula is defined as:

`hold_eff_s = clamp(hold_duration_s × hold_mult, hold_min_s, hold_max_s)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| hold_duration_s | float, `s` | 0.2 to 1.0 | data file (the owner's tuning, e.g. Building's remove hold 0.6) | The designed hold (Input F2) |
| hold_mult | float, `multiplier` | 0.5 to 3 | player setting (default 1) | Hold time option |
| hold_min_s, hold_max_s | float, `s` | 0.2; 3.0 | data file | Bounds |
| hold_eff_s | float, `s` | 0.2 to 3.0 | calculated | The hold Input times |

**Output Range:** 0.2 to 3.0 s. Remove Piece (0.6 s): ×0.5 = 0.3 s, ×2 = 1.2
s, ×3 = 1.8 s. A 1.0 s hold at ×3 is 3.0 s, the cap. Input's MVP cap of 1.0 s
applies to designed values, not to the player's multiplier.
**Example:** a player who presses slowly sets ×2 so a hold is not finished
before they mean it to be; against a tremor, it is Input's release grace
(`hold_release_grace_s`, Input F2), not a longer hold, that stops a brief
slip from cancelling. Another player with limited endurance uses arm then
confirm (R6) instead. *Option, not adopted:* expose `hold_release_grace_s`
as a player setting beside Hold time.

### F2. Caption direction and audibility

The caption_direction formula is defined as:

`θ = signed horizontal angle from the view's forward to the source (−180° to 180°, + is right)`; `dir = ahead (|θ| ≤ 45°), right (45° < θ ≤ 135°), left (−135° ≤ θ < −45°), behind (otherwise)`; add "above" or "below" when the elevation `|φ| > 45°`; a cue is captioned only if `gain_db(d) ≥ caption_floor_db` (Audio F1) and `d ≤ max_d`; CI requires `caption_floor_db ≤ audible_floor_db`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| θ | float, `deg` | −180 to 180 | calculated (listener and source positions, Audio R2) | Horizontal bearing |
| φ | float, `deg` | −90 to 90 | calculated | Elevation |
| gain_db(d) | float, `dB` | −∞ to 0 | Audio F1 | The cue's falloff at distance d |
| caption_floor_db | float, `dB` | −40 to −10 | data file (−30) | Quietest cue still captioned |
| audible_floor_db | float, `dB` | Audio's range | Audio (−24) | Quietest a stir or notice may be at `hear_radius` |
| dir | enum | ahead, right, left, behind (+ above, below) | calculated | Word in the caption |

**Output Range:** four directions plus two vertical words. The check means a
stir at Perception's `hear_radius` (26 m, −22.3 dB) is always captioned, as
is anything a hearing player hears above −30 dB. Direction updates while the
caption shows. θ exactly 45° is "ahead"; exactly 135° is "right".
**Example:** a den 15 m away at bearing −100°: −17.5 dB ≥ −30 → "[Den
stirring, left]".

### F3. Reduced dynamic range

The range_compress formula is defined as:

for each non-Warnings bus, `out_db = in_db` if `in_db ≤ T`; else `out_db = T + (in_db − T) / ratio`; the Warnings bus is not compressed and keeps Audio F2's level `max(sfx_slider_db, ambience_db + warning_floor_db)` computed from the compressed ambience

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| in_db | float, `dB` | −80 to 0 | calculated (bus level) | Level before |
| T | float, `dB` | −40 to −6 | data file (−24) | Threshold |
| ratio | float, `ratio` | 1 to 8 | data file (3) | Compression above T |
| out_db | float, `dB` | −80 to 0 | calculated | Level after |

**Output Range:** loud sounds come down, quiet ones stay: a bed at −12 dB
becomes −24 + 12 / 3 = −20 dB; a drill peak at −6 dB becomes −18 dB. The
warning floor holds: the Warnings bus is set from the compressed ambience, so
the gap is never below `warning_floor_db` (6 dB). Ratio 1 is no change.
**Example:** night play at low volume: the drill no longer startles, and the
low-oxygen tone still sits 6 dB over the bed.

### F4. Threat outline

The threat_outline formula is defined as:

`w_px = threat_outline_px × (screen_h / 1080) × (1 + pulse_amp × sin(2π × pulse_hz × t))`; `pulse_amp = 0` with Reduce motion

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| threat_outline_px | float, `px` | 2 to 8 | data file (4) | Outline width at 1080 lines |
| screen_h | int, `px` | 720 to 2160 | engine | Render height |
| pulse_amp | float, `share` | 0 to 0.5 | data file (0.25) | Pulse depth |
| pulse_hz | float, `Hz` | 0.25 to 2 | data file (1) | Pulse rate (F6's limit is 3) |
| w_px | float, `px` | 1.0 to 20 | calculated | Width drawn |

**Output Range:** at 1080 lines 3 to 5 px; at 2160, 6 to 10 px; at 720, 2 to
3.3 px. Reduce motion holds it at the base width.
**Example:** a burrower in the Deep's low light at 1440 lines: 5.3 px ±25%,
once a second.

### F5. How long a caption stays

The caption_time formula is defined as:

`caption_s = clamp(caption_base_s + w × caption_per_word_s, caption_min_s, caption_max_s)`, restarted by the same cue

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| w | int, `count` | 1 to 8 | calculated | Words in the caption (direction included) |
| caption_base_s | float, `s` | 0.5 to 3 | data file (1.5) | Time to notice |
| caption_per_word_s | float, `s` | 0.15 to 0.6 | data file (0.3) | Reading time per word |
| caption_min_s, caption_max_s | float, `s` | 1 to 3; 4 to 10 | data file (2, 6) | Bounds |

**Output Range:** 2 to 6 s; an 8-word caption gives 3.9 s. "[Den stirring,
left]" (3 words): 2.4 s. "[Burrower noticed you, behind]" (4): 2.7 s.
**Example:** a burrower chasing keeps restarting "[Burrower chasing,
behind]", so the line stays while the sound lasts.

### F6. Flash safety (design check)

The flash_safety formula is defined as:

`max over every pulsing or flashing presentation element e with luminance change ΔL(e) > 10% of f(e) ≤ flash_max_hz`; CI reads every owner's pulse rate

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| f(e) | float, `Hz` | 0 and up | data file (each owner's pulse rate) | Low oxygen ring (≤ 2), low-health edge, nudge (one pulse), threat outline (1), pack full (one pulse); from Tier 3 (Melee Combat & Bosses Visual/Audio and UI Requirements): the white hit flash on the target, the parry flash, the 4 s dodge notch flashing on the oxygen ring |
| ΔL(e) | float, `share` | 0 to 1 | data file or measured | Relative luminance change |
| flash_max_hz | float, `Hz` | 2 | constant (art bible Section 7, "no faster than about twice a second"; stricter than WCAG 2.3.1's three flashes; decided 2026-12-01 by the designer) | The limit |

**Output Range:** today 2 Hz at most (Oxygen's low pulse): passes. A new
element above 2 Hz with a large change fails the catalog.
**Example:** a designer sets the low-health edge to pulse at 4 Hz: CI fails
until it is slowed or its change kept under 10%.

## Edge Cases

- **If an option is turned on mid-run**: it applies at once (captions start
  with the next cue; outlines appear on the next frame); nothing about the
  run changes.
- **If many cues fire at once** (a chase, a glob and a hit): at most three
  caption lines; Audio R4's warnings replace non-warning captions first, and
  the oldest non-warning line goes.
- **If a cue's source moves while captioned**: the direction word updates;
  the caption does not restart unless the cue plays again.
- **If a sound is occluded by rock**: captioned "muffled" with its direction
  (R4); the outline never shows through rock (R5), so the captioned player
  knows what a hearing player knows.
- **If the same option exists in an earlier milestone's page** (Reduce motion,
  field of view, UI scale): it is the same setting under the same key; moving
  it to the Comfort page changes nothing stored.
- **If arm then confirm is on and the target is removed by someone else**
  (co-op, later): the arm is cleared; the second press does nothing.
- **If arming, and a storm or a panel opens** (a context change): the arm is
  cleared (Input R5's rule for toggles).
- **If repeat gather is on and a spot empties**: the latch pauses (no prompt
  on an empty spot) and gathers the next pile whose prompt appears while E is
  still held. **If the pack fills**: the latch disarms on the "(pack full)"
  result or the Pack full prompt, with Gathering's own feedback ("+1 Stick
  (pack full)"); the player must release and press again.
- **If the one-handed layout collides with a rebinding**: rebinding wins; the
  layout is only a starting set; a later "Reset all" returns to the chosen
  layout, not to standard.
- **If a gamepad and keyboard are both used**: the last device used sets the
  hint glyphs (Input R6); both work at once.
- **If the operating system's screen reader is off** but the option is on:
  the game speaks nothing and shows "Screen reader not running" once on the
  Comfort page.
- **If the settings file is unreadable**: Menus & Settings' rule (defaults),
  and the first-launch screen shows again so the player can set the main
  options before play.
- **If UI scale 2.0 and captions at size 2.0 at 1280×720**: captions wrap to
  two lines each and the caption block keeps at most 3 lines; the block never
  covers the crosshair (UI Requirements 2).

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Menus & Settings (27) | Hard | Comfort page, settings storage, first-launch hook, screen framework | Designed |
| Input (3) | Hard | Holds (F2, R9), toggles (R5, R8), layouts, gamepad (R10), key names | In Review |
| Audio (26) | Hard | Cue events with position; buses for mono and range; F1, F2 | Designed |
| Home HUD & Panels (15), Run HUD (24) | Hard | UI scale, backing, a caption line anchor, crosshair space | Designed |
| Visual Feedback & Lighting (25) | Soft | The outline pass; reduced weather | Designed |
| Player Controller (6) | Soft | Head bob amplitude, crosshair, field of view | Needs Revision |
| Health & Damage (17) | Soft | The hit shake as a presentation option | Designed |
| Gathering (10) | Soft | The gather lock end (R6) for repeat | Designed |
| Perception (18), Creature AI (20), Hunter Escalation (23) | Soft | Events behind captioned cues (through Audio) | Designed |
| Oxygen (19), Run HUD (24) | Soft | Pulse rates for F6 | Designed |

The systems index lists Run HUD, Home HUD & Panels, Menus & Settings and
Input; the rest are named here (Open Questions, 5).

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs |
|---|---|---|
| Input (3) | Soft | Its Open Questions 2 and 9 answered (gamepad layout, assistive options) |
| Audio (26) | Soft | Its Open Questions 4 answered (captions) |
| Gathering (10) | Soft | Its Open Questions 4 answered (repeat while held) |
| Storms (14) | Soft | Its Open Questions 6 (reduced weather) placed on the Comfort page |

## Tuning Knobs

### This system's tuning set: `tuning.access`

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `hold_min_s` / `hold_max_s` | float | 0.2 / 3.0 | 0.1 / 2 | 0.5 / 5 | 0.1 | s | live | — | Holds feel stuck | F1 |
| `arm_window_s` | float | 3 | 1 | 10 | 0.5 | s | live | Slow players lose the arm | An armed removal lingers | R6 |
| `caption_floor_db` | float | −30 | −40 | −10 | 1 | dB | live | Faint sounds clutter captions | Fails F2's check above −24 | F2 |
| `caption_base_s` / `caption_per_word_s` | float | 1.5 / 0.3 | 0.5 / 0.15 | 3 / 0.6 | 0.05 | s | live | Unreadable | Stale lines | F5 |
| `caption_min_s` / `caption_max_s` | float | 2 / 6 | 1 / 4 | 3 / 10 | 0.5 | s | live | — | — | F5 bounds |
| `caption_lines_max` | int | 3 | 1 | 5 | 1 | count | live | Cues lost | Covers the view | R4 |
| `range_threshold_db` / `range_ratio` | float | −24 / 3 | −40 / 1 | −6 / 8 | 1 / 0.5 | dB / ratio | live | Little effect | Flat, lifeless mix | F3 |
| `threat_outline_px` | float | 4 | 2 | 8 | 0.5 | px | live | Outline invisible | Hides the creature | F4 |
| `outline_pulse_amp` / `outline_pulse_hz` | float | 0.25 / 1 | 0 / 0.25 | 0.5 / 2 | 0.05 / 0.25 | share / Hz | live | No motion cue | Distracting; F6 | F4 |

`flash_max_hz` (2) is a constant (the art bible's limit, stricter than WCAG's 3), not a knob. Player options'
defaults are in R1; their ranges are the owners' (Input R8, Player
Controller, Home HUD & Panels F1).

## Visual/Audio Requirements

| Element | Visual | Audio |
|---|---|---|
| Caption line | Cream text on a slate strip (always solid), bottom centre, brackets; warnings prefixed with the warning triangle (Section 3: warnings only) | None (it is the sound's text) |
| Stronger threat outline | Threat Magenta outline, F4 width, slow pulse, never through rock | None |
| Solid HUD backing | Slate panel at full opacity behind every HUD text and the forecast | None |
| Large crosshair / ring | Cream dot 2× size; ring variant adds a thin cream circle | None |
| First-launch screen | Slate panel over the valley backdrop, live sample line for UI scale | Screen reader speech if on |
| Arming | The hold ring shows full and blinks once; feedback line "Press again to confirm" | The hold tick (Input) |

Art bible: no new hues; outlines reuse Threat Magenta, which already means
"threat" (Section 4); every backup is shape, motion or text.

## Game Feel

- **Options should feel like the game meeting the player, not a mode.**
  Nothing announces "accessibility mode"; the game looks like itself with a
  thicker outline or a line of text.
- **Captions should be as fast as the sound.** Same frame as the cue; a
  caption that lags is a warning that lies.
- **Arm then confirm should still feel deliberate**: the armed state is
  obvious and short.
- **Playtest questions:** can a player with sound off survive a den stir and
  a glob as often as one with sound? Do captioned players back off at the
  same distance? Does any preset make the screen feel cluttered?

## UI Requirements

1. **Comfort page groups** (Menus & Settings R3): Motion, Seeing, Hearing,
   Controls, Reading, with presets at the top and each option's description
   beside the focused one.
2. **Caption line** at the bottom centre, above the hint strip and below the
   crosshair, never covering it; at most 3 lines.
3. **First-launch screen** (R2): one panel, six options, Start focused.
4. **One-handed and gamepad hint glyphs** follow the active layout and the
   last device (Input R6).
5. Every element is keyboard- and gamepad-navigable and readable by the menu
   screen reader (R11).

> **📌 UX Flag — Accessibility & Options**: this doc is the input for
> `design/accessibility-requirements.md` when `/ux-design` runs.

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Comfort page, settings storage, screen rules | [menus-and-settings.md](menus-and-settings.md) | R3, R7, R9 | R1, R2 |
| Holds, toggles, sensitivity, gamepad, layouts | [input.md](input.md) | R2, R5, R6, R8, R9, R10, F2, Open Questions 2, 9 | R1, R6 to R9, F1 |
| Cue table, buses, falloff, warning floor, captions | [audio.md](audio.md) | R1, R2, R4, F1, F2, Open Questions 4 | R4, F2, F3 |
| UI scale, feedback line, statements | [home-hud-and-panels.md](home-hud-and-panels.md) | R6, R8, F1 | R1, R4, R11 |
| Run HUD notices and pulses | [run-hud.md](run-hud.md) | R4 | F6 |
| Outline pass, reduced weather | [visual-feedback-and-lighting.md](visual-feedback-and-lighting.md) | R10 | R5 |
| Head bob, crosshair, comfort floor | [player-controller.md](player-controller.md) | R11, F5 | R1 |
| Hit shake | [health-and-damage.md](health-and-damage.md) | Core Rules (art-director lens) | R1 |
| Gather lock | [gathering.md](gathering.md) | R6, Open Questions 4 | R7 |
| Stir steps, earshot | [perception.md](perception.md) | R1, `hear_radius` | R4, F2 |
| Low-oxygen pulse | [oxygen.md](oxygen.md) | Visual/Audio | F6 |
| Reduced weather never hides the forecast | [storms.md](storms.md) | Edge Cases, Open Questions 6 | R10 |
| Colourblind backups, closed palette | [art bible](../art/art-bible.md) | Section 4 | R5, Visual/Audio |
| Screen reader support | [VERSION.md](../../docs/engine-reference/unity/VERSION.md) | 6.3 LTS key theme | R11 |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`).

1. **GIVEN** no settings file, **WHEN** the game starts, **THEN** "Before you
   start" shows before the title with Start focused; after Start it never
   shows again unless the settings file is missing. *(UI)*
2. **GIVEN** Hold time ×2, **THEN** Remove Piece needs 1.2 s; ×3 on a 1.0 s
   hold gives 3.0 s; ×0.5 on 0.6 s gives 0.3 s. *(Logic)*
3. **GIVEN** arm then confirm, **WHEN** Remove is pressed once on a piece,
   **THEN** nothing is removed and "Press again to confirm" shows; a second
   press within 3 s on the same piece removes it; a second press at 3.1 s, on
   another piece, or after a context change removes nothing. *(Logic)*
4. **GIVEN** Captions: warnings, **WHEN** oxygen enters Low, **THEN**
   "[Oxygen low]" shows on the same frame as the tone. *(Integration)*
5. **GIVEN** Captions: all danger cues and a den at 15 m, bearing −100°,
   **WHEN** it stirs, **THEN** "[Den stirring, left]" shows for 2.4 s.
   *(Logic)*
6. **GIVEN** bearings 45°, 46°, 135°, 136° and −180°, **THEN** ahead, right,
   right, behind, behind. *(Logic)*
7. **GIVEN** the catalog, **THEN** `caption_floor_db ≤ audible_floor_db`;
   CI fails at −20 with −24. *(Logic)*
8. **GIVEN** four cues at once, **THEN** at most 3 caption lines show, with
   warnings kept over non-warnings. *(Logic)*
9. **GIVEN** Reduced dynamic range and the bed at −12 dB, **THEN** the bed
   plays at −20 dB and a warning at least 6 dB above it. *(Logic)*
10. **GIVEN** Mono audio, **THEN** left and right channels are identical and
    warnings keep their floor. *(Integration)*
11. **GIVEN** Stronger threat outlines, **THEN** a burrower in view has an
    outline 3 to 5 px wide at 1080 lines pulsing once a second; behind rock
    it has none; ore and pieces never do; with Reduce motion it does not
    pulse. *(Visual)*
12. **GIVEN** Repeat gather while held and two full rock spots 4 m apart,
    **WHEN** Interact is pressed on the first and held while the player walks
    to the second, **THEN** the first is gathered, nothing is sent while no
    prompt shows, and the second is gathered when its prompt appears, with no
    second press; **WHEN** the pack fills, **THEN** the latch disarms and a
    further pile is not gathered until a fresh press; holding Interact on a
    stash opens it once. *(Logic; Gathering R6)*
13. **GIVEN** the one-handed left layout, **THEN** every action is bound to
    the left half of the keyboard or the mouse with no conflict in any
    context (Input R7). *(Logic)*
14. **GIVEN** a gamepad on an Alpha build, **THEN** every action and every
    menu works with it and hints show gamepad glyphs after its use. *(Integration)*
15. **GIVEN** any option set, **THEN** no Simulation value differs from the
    defaults run (a recorded run replays identically with every option on).
    *(Integration)*
16. **GIVEN** the presentation catalogs, **THEN** no element changing
    luminance by more than 10% pulses above 2 Hz. *(Logic)*
17. **GIVEN** each preset, **THEN** it sets exactly the options in R3's table
    and leaves the rest. *(Logic)*
18. **GIVEN** the screen reader option and the system screen reader running,
    **THEN** the focused menu element's name, value and description are
    spoken. *(Integration)*
19. **GIVEN** each option group, **THEN** a retained screenshot in
    `production/qa/evidence/` shows the Comfort page and the caption line and
    outline in play. *(UI)*
20. **Playtest:** players with sound off survive den stirs and globs at a rate
    within 10 points of players with sound. *(Playtest)*

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Should Star Haul offer an assist mode that changes rules (more oxygen, less damage, slower hunters) for players who need it, and if so how is it framed against Pillar 3? | creative-director | Before Alpha content lock |
| 2 | Language selection and localised captions (Game Data & Tuning OQ7; First-Run Guidance OQ6). **Partly decided 2026-12-01 by the designer (ADR-0009 choice A): the MVP ships in English only, with tables ready for more languages.** Language selection and localised captions for later languages stay open. | localization | Alpha |
| 3 | Unity 6.3's desktop screen reader API is not in `docs/engine-reference/unity/`; verify it and its platform coverage before the R11 story. | unity-ui-specialist | R11 story |
| 4 | The one-handed layouts' exact keys (R8) need an authoring pass with Input's conflict check and keyboard layouts other than QWERTY. | ux-designer, gameplay-programmer | Alpha |
| 5 | The systems index row 29 should add Audio, Player Controller, Visual Feedback & Lighting, Gathering and Health & Damage. **Resolved 2026-11-29: the systems index row lists them.** | producer | Done |
| 6 | Menus & Settings' Comfort page table (its R3) should point to this doc's groups. **Resolved 2026-11-29: Menus & Settings' Comfort page uses this doc's groups.** | Menus & Settings | Done |
| 7 | Run the art bible's colour pairs through a colour-blindness simulator (art bible, Section 4 note) with the outline option on and off. | art-director | First HUD build |
| 8 | The caption line's base text size (`design_px` before Caption size) is not set in any doc (`design/accessibility-requirements.md` A4; left open here by the designer, 2026-12-01). The 16 px floor holds. | ux-designer | Captions story |

### Decisions taken on the designer's behalf (2026-11-29, autonomous mode)

1. Overview framed both ways; no ADR cited beyond settings storage
   (ADR-0002 via Menus & Settings).
2. Player Fantasy "The danger is readable however I play" (of three).
3. **No colour filters**; stronger shape and motion cues instead.
4. **No rule-changing assists in Alpha**; the question goes to the creative
   director (Open Questions 1). *Major.*
5. A one-screen first-launch setup.
6. Captions with direction, captioning only what the sound tells.
7. Arm then confirm, hold multiplier, repeat gather, split sensitivity,
   restore toggles, one-handed layouts and the gamepad layout (answers Input
   OQ2 and OQ9 and Gathering OQ4).
8. Three presets (Hearing, Low vision, Motor).
9. A screen reader for menus only, not the HUDs.
