# Visual Feedback & Lighting

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-03 (ADR-0012 sync, architecture review r2, designer approved: the asteroid is not lightmapped; its fill is a runtime ambient probe written by one director, each light rig (the home's included) supplies its own reflection cubemap, F3's `ambient` is computed from the rig's fill plus a sun-visibility ray, and R8's run effects sit in one run Volume profile (ADR-0012 D2, D3, D5)); 2026-12-01 (ADR-0010 and ADR-0012 sync, designer confirmed: R1 no distance fog on the asteroid; R3 the helmet lamp casts shadows; R10 the Low and Medium presets cut in ADR-0010 D9's order, anti-aliasing SMAA); 2026-11-30 (ADR-0007 accepted: R10, Game Feel Budget, AC 11 and Open Questions 1 now name the reference machine (ADR-0007)); 2026-11-30 (gate-concern fixes, cross-GDD review r2: N2: `dim_cap_level` gives its `restart` reason); 2026-11-30 (cross-GDD review C1: "build" apply values now `restart`, column headed Apply); 2026-11-28
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes), Pillar 5 (Home is the scoreboard)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: depth, escalation and the incoming storm read from light, each a function of the same state the HUD shows (R1, R2, R6, F2, F6), and the dark never hides a threat (F2's floor, Game Feel). Pillar 3 by the drain to grey with the pack last (R5, F5). Pillar 5 by sheltered spaces keeping their colour in a storm (R7). Art bible respected: light and value, never hue (R9). Concern noted, not blocking: three effects await the 60 fps check, with fallbacks written (Open Questions, 1).

## Summary

Visual Feedback & Lighting carries the game's state in light: warm sun to
the dark Deep as the player goes deeper, a helmet lamp in the dark, the fill
dimming a step per hunter level, the pack's glow, and colour draining on
death; at home, a grey wall climbing over the rim as a storm nears, flat grey
light in the storm, sheltered spaces keeping their colour, and clear light
after. It owns no rules, reads published state, and has a 60 fps budget with a
fallback for every costly effect.

> **Quick reference** — Layer: `Presentation` · Priority: `Vertical Slice` · Key deps: `Asteroid World, Hunter Escalation, Storms, Building, Pack, Health & Damage`

## Overview

Visual Feedback & Lighting is how the world's light and a few shared effects
carry the game's state, in the art bible's words: "Mood is carried by light
and value, never by environment chroma" (Section 2). On the asteroid it owns
the three light states by depth (warm sun at the landing area, shafts in the
mid zones, no sun in the Deep), the **helmet lamp**, the fill light dimming
one step per hunter level, the **pack glow** on the player's back, and the
**drain to grey** on death. At home it owns the valley's daylight, the **storm
on the way** sky (a grey wall rising over the rim as the storm nears), the
storm's flat grey light, the **interior fill** that keeps a sheltered stash in
calm colour while everything outside greys, and the clear aftermath light. It
also owns the screen-space post effects other systems feed: the low-health
edges (Run HUD's F3 weight) and the low-oxygen edge darkening.

It owns no rules. Every state comes from its owner (Asteroid World's zone
light, Hunter Escalation's threat level, Storms' forecast state and show,
Pack's glow, Health & Damage's death, Building's pieces for the interior
fill), and nothing in the Simulation reads what this system draws. It is
Presentation (ADR-0001), in Unity 6.3's URP with the Volume system for post
effects (engine reference, `modules/rendering.md`).

Its job is Pillar 2 by light: depth, danger and an incoming storm can be read
from how the world looks, without a number on the screen. Every effect has a
60 fps budget and a named fallback (art bible, Section 2 notes).

## Player Fantasy

**You can feel where you are and what is coming.** Walking out from the ship,
the warm sun gives way to cool shafts, then to the dark of the Deep where
only the helmet lamp and the ore are lit. Each time a hunter rises the light
thins another step. At home, the sun is still up but a grey wall is climbing
over the rim: time to fix the roof. During the storm, stepping under your own
roof is stepping out of the weather, the stash glowing in its usual colour.

*Pillar 2*: "Danger is always readable." Depth and escalation are read from
light; the storm is read from the sky before the countdown is checked.
*Pillar 3*: "It looks friendly and colourful; it plays seriously." Death drains
the colour out, because colour is cargo.
*Pillar 5*: under the roof, sheltered haul keeps its colour during a storm:
the home visibly protects what is in it.

Specialist lens (creative direction, in-session; framing **Direct**). Three
framings were weighed:

1. **"You can feel where you are and what is coming"** (chosen): light as
   information. Asks: distinct, stepped states; no hue changes for mood.
2. **"Postcard beauty"**: lighting for its own sake. Kept as a quality bar,
   not the lead: every effect must carry a state.
3. **"Horror dark"**: the Deep as near-blind darkness. Rejected: the Deep is
   "tempted dread", lit by ore and lamp (art bible), not a place the player
   cannot read.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
UI; the system is HUD-adjacent world effects, so the *Visual effects,
particles, shaders* row: game-designer primary; art-director (direction),
technical-artist (budgets) and systems-designer (triggers) supporting; the
systems index assigns art-director and technical-artist.

- **game-designer.** Each lighting change must mean one thing: depth, threat
  level, storm state, death. Warns: if light changes with too many inputs the
  player cannot tell which one moved.
- **art-director.** Light and value, never hue: rock at or below 20%
  saturation in every state; magenta only on living threats and warnings; the
  storm's grey from sky, fog and light, never a full-screen grade.
- **technical-artist.** URP: no lightmaps (2026-12-03, ADR-0010 D5 and
  ADR-0012 D2: fully real-time; the asteroid's fill is a runtime ambient
  probe so it can dim per hunter level, and each light rig supplies its own
  reflection cubemap), one real-time sun, the helmet lamp as one spot light,
  post effects in Volumes blended by weight; the per-level dim, the storm
  weather and the interior fill each need a 60 fps check with a fallback.
- **systems-designer.** Every effect is a function of a published state and a
  blend time (F1), so tests can drive it with a fake state.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) the interior fill as baked light probes (cheap, but the home is
player-built and changes) or a local volume per sheltered structure computed
from Building's pieces: **a local volume per structure, rebuilt from change
lists** (chosen; the home changes, probes cannot be baked for it); (b) the
helmet lamp always on during a run or only in dark zones: **on in `deep`
light and in the mid zones' shade, off in `landing` light** (chosen; the lamp
signals depth); (c) the per-level dim as a fill-light change or a post
exposure change: **fill light** (art bible's wording), with exposure as the
fallback (chosen).

**R1. Light states on the asteroid.** Each zone's `light` field (Asteroid
World, R2) selects a light state, blended over `light_blend_s` (F1) as the
player crosses zones:

| State | Key light | Fill | Contrast | Lamp |
|---|---|---|---|---|
| `landing` | Warm sun about 5,500K, high | Cool sky | Soft, high-key | Off |
| `mid` | Warm sun shafts through openings | Cooler, stronger | Medium | On in shade (R3) |
| `deep` | No sun | Dim, cold ambient | Highest | On |

Rock stays at or below 20% saturation in every state (art bible, Section 2).
**No distance fog on the asteroid** in any state: the Deep's dark comes from
light, not fog, and the beacon stays visible from every zone entrance
(designer, 2026-12-01, ADR-0012 D2).

**R2. Hunter escalation dims the fill.** Each threat level (Hunter
Escalation) dims and cools the fill one step (F2), up to `dim_cap_level`, and
shadows deepen. Levels beyond the cap change nothing more. The dim never
changes hue; magenta eye-points stay the only danger colour. **Fallback** if
the per-level dim fails the 60 fps check: keep deepening shadows and the
eye-points only.

**R3. The helmet lamp.** One spot light at the helmet, following Player
Controller's view ray, about 4,000K, warm. On in `deep` light; in `mid` light
it turns on when the ambient light at the player falls below `lamp_on_lux`
(shade under overhangs) and off above it, with hysteresis (F3); off in
`landing` light and always off at home. Ore is a surface, not a light: it
glints in the lamp and never lights the rock around it (Economy's
Visual/Audio). **The lamp casts real-time shadows** (designer, 2026-12-01,
ADR-0012 D5); turning them off is the second step of the run's quality
fallback (after SSAO), and the lamp itself stays on (ADR-0012 D8).

**R4. The pack glow.** The pack on the player's back glows Haul Amber with
brightness from Pack's `glow` (its F3) through F4. It is visible to the player
only in the third-person death camera and later to teammates; the HUD box's
brightening is the Run HUD's.

**R5. Death drains colour.** On Health & Damage's Died the world's colour drains
to grey value over `death_drain_s` (about 1 s) as a post-process weight (F5);
the dropped pack is the last thing with colour and goes out last. The HUD
drains with it (Run HUD R8). No colour returns until the run ends.

**R6. Valley daylight and the storm cycle.** The valley has no day and night
(Home Valley, R1). Storms' forecast state drives four looks:

| Storms' state | Look |
|---|---|
| **Clear** | Warm high sun about 5,000K, cool sky fill, high-key, low contrast |
| **On the way** | The sun dims and a grey cloud wall rises over the rim at Home Valley's storm horizon bearing, growing with time to the storm (F6); wind rises in grass and trees |
| **Storm** (the 60 s show) | No sun; dim, cool, flat overcast about 7,500K; rain; wind sway; low value. The grey comes from sky, fog and light, not a full-screen grade |
| **Aftermath** | The sun returns, clear and slightly cooler than calm; medium contrast |

**R7. Interior fill under a roof.** During the storm show, every enclosed
space of a structure (cells whose top socket holds a cover piece: Building's
shelter rule, R8 there) gets a local light volume with calm-valley value and
full colour, so stashes and haul inside keep their colour while the outside
greys (art bible, Section 2). The volumes are rebuilt from Building's change
lists, never every frame. **Fallback** if it fails the 60 fps check: one
interior volume per structure (not per enclosed space).

**R8. Screen-edge effects.** URP Volumes, blended by weight from their owners
(on the asteroid, one run Volume profile written by ADR-0012's single
director from these owners' weights, ADR-0012 D3, synced 2026-12-03):
low-health desaturation and blur from Run HUD's F3 weight; low-oxygen edge
darkening at Empty (Oxygen). Reduce motion has no effect on these (they do not
move); reduced weather effects (Accessibility & Options) reduces rain density
and wind sway, never the storm's light or the forecast.

**R9. Never hue for mood.** No lighting state tints the environment towards a
hue other than its colour temperature; weather lowers saturation and value,
never raises them; magenta is never a light colour here.

**R10. Budget and fallbacks.** The reference machine (ADR-0007) holds 60 fps in the worst
case of each place: the Deep with every creature awake and the lamp on; the
valley during the storm show with a 2,000-piece home. Each effect has a
fallback, applied by a quality setting before any frame drops (Tuning Knobs).
The quality preset is Low / Medium / High, High the default; Low and Medium
cut in ADR-0010 D9's order: (1) rain spawn rate; (2) grass distance, then
density; (3) shadow distance and cascades; (4) GPU occlusion culling; (5)
interior fill per structure; (6) LOD bias. Every preset keeps the helmet
lamp's shadow slots (ADR-0012 D10). Anti-aliasing is SMAA (no TAA). Both
confirmed by the designer 2026-12-01 (ADR-0010).

### States and Transitions

| Place | States | Driven by |
|---|---|---|
| Asteroid | `landing`, `mid`, `deep` (blended, F1); dim step 0 to `dim_cap_level` (F2); lamp on or off (F3); death drain (F5) | Asteroid World zone, Hunter Escalation level, ambient light, Health & Damage |
| Valley | Clear, On the way (with F6's progress), Storm, Aftermath | Storms' forecast state and show |

| From | To | Trigger | Blend |
|---|---|---|---|
| Any asteroid light state | Another | Zone crossing | `light_blend_s` (F1) |
| Dim step k | k + 1 | Threat level rises (up to the cap) | `dim_blend_s` |
| Lamp off | On / On to Off | F3's thresholds | `lamp_fade_s` |
| Alive | Drained | Died | `death_drain_s` |
| Clear | On the way | Storms' state | F6 grows continuously |
| On the way | Storm | Storm resolves at home | `storm_blend_s` |
| Storm | Aftermath | The show ends | `storm_blend_s` |
| Aftermath | Clear | Dismissal or Storms' clear | `storm_blend_s` |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Asteroid World (16) | In | Zone `light` per player position | Asteroid World |
| Hunter Escalation (23) | In | Threat level | Hunter Escalation |
| Player Controller (6) | In | View ray (lamp), position | Player Controller |
| Pack (8) | In | Glow (F3 there) | Pack |
| Health & Damage (17) | In | Died | Health & Damage |
| Storms (14) | In | Forecast state, time to the storm, show start and end | Storms |
| Home Valley (5) | In | Storm horizon bearing | Home Valley |
| Building (11) | In | Change lists, shelter cells (interior volumes) | Building |
| Creature AI (20), Perception (18) | In | Stir and state events for creature effects (dust, eye-point glow) | Their owners define the events; their docs specify the look |
| Run HUD (24), Oxygen (19) | In | Low-health edge weight; Empty | Their owners |
| Accessibility & Options (29) | In | Reduced weather effects; quality fallbacks | Accessibility & Options |
| Run Flow (22) | In | Launch and extraction beats (sun flood on lift-off) | Run Flow |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable run at its minimum, maximum and 0. These are
presentation functions of published state; no rule reads them, and there is
no feedback loop. Values in `tuning.visual_feedback` are starting points for
the art pass.

### F1. State blend

The light_blend formula is defined as:

`w = smoothstep(0, 1, t / blend_s)`; the drawn value is `lerp(from, to, w)` for every light parameter

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| t | float, `s` | 0 to `blend_s` | calculated | Time since the change began (real time; unpaused) |
| blend_s | float, `s` | 0.1 to 10 | data file (`light_blend_s` 2.0, `dim_blend_s` 1.5, `storm_blend_s` 4.0, `lamp_fade_s` 0.3) | Blend length for this kind of change |
| w | float, `share` | 0 to 1 | calculated | Blend weight |

**Output Range:** 0 to 1, eased at both ends. A new change during a blend
starts from the current drawn value (no jump). `blend_s` is never 0 (its
range).
**Example:** crossing from Midfield to the Ridge (both `mid`): no change;
into the Deep: 2 s to `deep`, half-way (w 0.5) at 1 s.

### F2. Hunter dim step

The hunter_dim formula is defined as:

`k = min(threat_level, dim_cap_level)`; `fill = fill_state × (1 − dim_step × k)`; `fill_temp = temp_state + temp_step × k`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| threat_level | int, `count` | 0 and up | calculated (Hunter Escalation) | Hunters risen this run |
| dim_cap_level | int, `count` | 1 to 10 | data file (3, matching Hunter Escalation's `scale_cap_level`) | Last level that dims |
| dim_step | float, `share` | 0 to 0.3 | data file (0.12) | Fill lost per level |
| temp_step | float, kelvin as `level` | 0 to 1,000 | data file (300) | Cooling per level |
| fill_state, temp_state | — | — | R1's state | The zone's fill and its temperature |

**Output Range:** at the cap, fill is 64% of the zone's and 900 K cooler.
`dim_step` × cap must stay under 1 (validation; 0.36 here), so the fill never
reaches 0. With `dim_step` 0, escalation has no light cue (the fallback).
**Example:** level 2 in `mid`: fill × 0.76, 600 K cooler.

### F3. Lamp switch

The lamp_switch formula is defined as:

lamp turns on when `ambient < lamp_on_level` and off when `ambient > lamp_off_level` (in `mid`); always on in `deep`, always off in `landing` and at home

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| ambient | float, `level` (relative luminance, 0 dark to 1 full sun) | 0 to 1 | calculated: the light rig's fill level plus its sun level × a sun-visibility ray from the lamp (ADR-0012 D5; no baked probes exist to sample, synced 2026-12-03) | Light where the player stands |
| lamp_on_level | float, `level` | 0 to 1 | data file (0.25) | Turns on below |
| lamp_off_level | float, `level` | `lamp_on_level` to 1 | data file (0.35) | Turns off above |

**Output Range:** on or off, with a 0.1 band between so the lamp does not
flicker at a shadow's edge. Validation refuses `lamp_off_level ≤
lamp_on_level`.
**Example:** walking under a Midfield overhang (ambient 0.2): on; back into a
shaft (0.6): off after `lamp_fade_s`.

### F4. Pack glow brightness

The pack_glow_light formula is defined as:

`intensity = 0` if `glow = 0`, else `glow_min + glow × (glow_max − glow_min)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| glow | float, `share` | 0 to 1 | calculated (Pack F3) | Share of slots holding ore |
| glow_min, glow_max | float, `level` | 0 to 2 | data file (0.2, 1.0) | Emissive intensity at the first ore and at a full pack of ore |
| intensity | float, `level` | 0 to `glow_max` | calculated | Emissive intensity of the pack |

**Output Range:** 0 with no ore (rocks and sticks do not glow, Pack R7); 0.2
with one ore; 1.0 full. The first ore is visible (the jump from 0 to 0.2).
**Example:** glow 0.75: 0.2 + 0.75 × 0.8 = 0.8.

### F5. Death drain

The death_drain formula is defined as:

`sat_world = max(0, 1 − t / death_drain_s)`; `sat_pack = max(0, 1 − max(0, t − pack_delay_s) / death_drain_s)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| t | float, `s` | 0 and up | calculated | Time since Died |
| death_drain_s | float, `s` | 0.3 to 3 | data file (1.0) | Drain length |
| pack_delay_s | float, `s` | 0 to 2 | data file (0.4) | How much later the pack goes out |

**Output Range:** the world is grey after 1.0 s, the pack after 1.4 s: it is
the last colour (art bible, Section 2). Values never return during the run.
**Example:** t 0.7: world at 30% saturation, pack at 70%.

### F6. Storm approach

The storm_approach formula is defined as:

`p = clamp(1 − remaining_s / warning_lead_s, 0, 1)`; `wall = p × wall_max_deg`; `sun = 1 − p × sun_dim_max`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| remaining_s | float, `s` | 0 to `interval_max_s` | calculated (Storms' countdown) | Time to the storm |
| warning_lead_s | float, `s` | 60 and up | data file (Storms: 600) | When On the way begins |
| wall_max_deg | float, `deg` | 5 to 40 | data file (25) | How high the cloud wall rises above the rim at the storm |
| sun_dim_max | float, `share` | 0 to 0.8 | data file (0.4) | Sun dimmed at the storm |
| p | float, `share` | 0 to 1 | calculated | Progress of the approach |

**Output Range:** p is 0 while Clear and grows linearly over the last 10
minutes; at 5:00 left the wall is 12.5° up and the sun at 80%. Because it
reads the same countdown as the forecast, the sky and the HUD always agree.
**Example:** 2:00 left: p 0.8, wall 20°, sun 68%.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If the player straddles a zone border**: Asteroid World reports the deeper
  zone; one blend, no flicker.
- **If a hunter rises during a zone blend**: both apply (the zone state times
  the dim factor).
- **If the threat level passes the cap**: no further dim (F2).
- **If the lamp's ambient sample sits in the hysteresis band**: the lamp keeps
  its current state.
- **If the player dies in the Deep**: the drain proceeds; the lamp drains with
  the world.
- **If a storm resolves at home while the player is indoors**: the interior
  volume is active for the show; the outside greys.
- **If a piece falls during the storm show** (opening a roof): the interior
  volume is rebuilt from the change list in the next frame; the newly
  exposed space greys with the outside (honest: it is no longer sheltered).
- **If the home has no roof at all**: no interior volumes; everything greys.
- **If reduced weather effects is on**: rain and sway reduce; the sky wall, the
  sun dim and the storm light are unchanged (the forecast must stay readable).
- **If a quality fallback is active**: R2 and R7's fallbacks apply; the state
  each effect carries is still shown by another cue (shadows, eye-points, one
  volume per structure).
- **If the session pauses**: blends pause (they use unpaused real time).
- **If the forecast changes after a storm resolves**: F6 drops to 0 (a fresh
  50 to 70 minutes); the Aftermath light blends to Clear.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Asteroid World (16) | Hard | Zone light states | Designed |
| Hunter Escalation (23) | Hard | Threat level | Designed |
| Storms (14) | Hard | Forecast state, countdown, show | Designed |
| Home Valley (5) | Hard | Storm horizon bearing | Designed |
| Pack (8) | Hard | Glow | Designed |
| Gathering (10) | Soft | Pick-up events (material, count, refused or not) for the hand reach and the pieces lifting into the pack; the cream rim on a targeted spot (Gathering, Visual/Audio) | In Review |
| Building (11) | Hard | Shelter cells and change lists | Designed |
| Health & Damage (17) | Hard | Died | Designed |
| Run Flow (22) | Soft | Launch and extraction beats | Designed |
| Creature AI (20) | Soft | Creature events | Designed |
| Player Controller (6) | Soft | View ray, position | Needs Revision |
| Run HUD (24), Oxygen (19) | Soft | Edge weights | Designed |

The systems index lists Pack, Creature AI, Hunter Escalation, Asteroid World,
Home Valley, Storms and Run Flow; Building, Health & Damage, Player Controller,
Run HUD and Oxygen name this system in their own docs (Open Questions, 3).

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs |
|---|---|---|
| Accessibility & Options (29) | Soft | The quality fallbacks and reduced-weather hook |
| First-Run Guidance (28) | Soft | Nothing specific (light cues it may point to) |

## Tuning Knobs

### This system's tuning set: `tuning.visual_feedback`

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `light_blend_s` | float | 2.0 | 0.1 | 10 | 0.1 | s | live | Pops at borders | Depth change goes unnoticed | F1 |
| `dim_blend_s` | float | 1.5 | 0.1 | 10 | 0.1 | s | live | A jarring dip | The rise's light cue is missed | F1 |
| `storm_blend_s` | float | 4.0 | 0.5 | 20 | 0.5 | s | live | Abrupt weather | Weather lags the show | F1 |
| `lamp_fade_s` | float | 0.3 | 0.05 | 2 | 0.05 | s | live | Flicker | Lamp lags the dark | F1 |
| `dim_cap_level` | int | 3 | 1 | 10 | 1 | count | restart | Late levels look the same | The Deep goes black | Matches Hunter Escalation's cap. `restart` because it must equal `scale_cap_level`, which is `restart`; a live change here alone would split the dimming from the hunters' scaling (cross-GDD review N2) |
| `dim_step` | float | 0.12 | 0 | 0.3 | 0.01 | share | live | No escalation cue | Darkness hides the threat (Pillar 2) | F2 |
| `temp_step` | float | 300 | 0 | 1,000 | 50 | level (K) | live | — | Blue cast | F2 |
| `lamp_on_level` / `lamp_off_level` | float | 0.25 / 0.35 | 0 / 0 | 1 / 1 | 0.05 | level | live | Lamp rarely on | Lamp in daylight | F3 |
| `glow_min` / `glow_max` | float | 0.2 / 1.0 | 0 / 0.2 | 1 / 2 | 0.05 | level | live | First ore invisible | Bloom washes the view | F4 |
| `death_drain_s` | float | 1.0 | 0.3 | 3 | 0.1 | s | live | A flash | A slow fade softens the blow (Pillar 3) | Art bible: about a second |
| `pack_delay_s` | float | 0.4 | 0 | 2 | 0.1 | s | live | The pack is not last | It lingers | F5 |
| `wall_max_deg` | float | 25 | 5 | 40 | 1 | deg | live | The wall is missed | It fills the sky too early | F6 |
| `sun_dim_max` | float | 0.4 | 0 | 0.8 | 0.05 | share | live | The approach is invisible | The valley looks like the storm already | F6 |
| `quality_fallback` | enum | auto | off / auto / forced | — | — | — | live | — | — | R10: applies R2 and R7 fallbacks when a frame budget is missed |

### Knobs owned elsewhere (pointed to)

- `warning_lead_s`, `storm_show_s` (Storms); zone `light` (Asteroid World);
  `glow` (Pack F3); `edge_floor`, `edge_max` (Run HUD F3).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Sections 1, 2 and 6). This whole system is visual; this section lists the
assets and the art bible principles each meets.

**Principles that apply (by name):** "Mood is carried by light and value,
never by environment chroma" (Section 2); "Weather can lower environment
saturation but never raise it" (Section 2); the run "is a trip from warm to
cool and back" (Section 2); "Death removes colour because colour is cargo"
(Section 2); "Rock is always matte… a glint is how the player finds ore"
(Section 6); temperature by area (Section 2's table).

| Asset | Description |
|---|---|
| Three asteroid light rigs | Sun, sky and fill settings per state (R1) and a reflection cubemap per rig; no lightmaps, the fill is a runtime ambient probe (ADR-0012 D2) |
| Helmet lamp | One URP spot, warm about 4,000K, soft cone, follows the view, casts shadows (R3) |
| Storm sky | Cloud wall at the storm horizon (F6), overcast sky and fog for the show, rain particles, wind-sway parameters for grass and trees |
| Interior volumes | Local volumes with calm-valley value inside sheltered spaces |
| Post Volumes | Death drain, low-health edges, low-oxygen edges |
| Pack emissive | Haul Amber emissive on the pack mesh |

Audio is Audio's (26): ambience per zone, storm sound, lamp click (optional).

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:visual-feedback-and-lighting`
> to produce per-asset visual descriptions, dimensions, and generation
> prompts from this section.

## Game Feel

- **Changes are felt, not flashed.** Every state blends (F1); nothing pops
  except the death drain's start.
- **Light agrees with the HUD.** The storm sky uses the forecast's countdown
  (F6); the dim uses the same threat level as the rise notice.
- **The dark never hides the threat.** At the cap the fill is still 64%; the
  eye-points and the lamp keep creatures readable at 15 m (art bible, Section
  5's two-second test).
- **Budget.** 60 fps on the reference machine (ADR-0007) in the Deep with every creature
  awake and the lamp on, and in the valley during the storm show with a
  2,000-piece home; GPU time for this system's effects at most 3 ms per frame,
  measured with the Frame Debugger and the profiler.

## UI Requirements

None on screen of its own. It supplies the post-process side of Run HUD's
low-health edges and Oxygen's empty-tank edges, and an option hook for
reduced weather effects and the quality fallback (Accessibility & Options,
Menus & Settings).

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Zone light states | [asteroid-world.md](asteroid-world.md) | R2, Visual/Audio | R1 |
| Threat level, cap 3 | [hunter-escalation.md](hunter-escalation.md) | R2, F2 | R2, F2 |
| Forecast state, show, `warning_lead_s` | [storms.md](storms.md) | R4, R7, F4 | R6, F6 |
| Storm horizon, no day and night | [home-valley.md](home-valley.md) | R1, R7 | R6 |
| Shelter rule, change lists | [building.md](building.md) | R8, R13 | R7 |
| Glow | [pack.md](pack.md) | R7, F3 | R4, F4 |
| Died | [health-and-damage.md](health-and-damage.md) | R5 | R5 |
| Low-health edge weight | [run-hud.md](run-hud.md) | F3 | R8 |
| Empty-tank edges | [oxygen.md](oxygen.md) | Visual/Audio | R8 |
| Helmet lamp follows the view | [player-controller.md](player-controller.md) | Visual/Audio | R3 |
| Ore glints, never lights | [ore-and-item-economy.md](ore-and-item-economy.md) | Visual/Audio | R3 |
| Mood, temperature, environment, creatures readable | [art bible](../art/art-bible.md) | Sections 2, 5, 6 | All |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`). Most are *Visual*
(retained screenshot and lead sign-off); the formulas are *Logic* with a fake
state.

1. **GIVEN** a capture in each asteroid zone, **THEN** Landing is warm and
   high-key with the lamp off, mid zones show shafts, the Deep has no sun and
   the lamp on; rock measures at or below 20% saturation in all. *(Visual)*
2. **GIVEN** a fake zone change at t 0, **THEN** the blend weight is 0.5 at
   1.0 s and 1 at 2.0 s; a second change at 1.0 s starts from the current
   value. *(Logic)*
3. **GIVEN** threat levels 0 to 5, **THEN** fill factors are 1, 0.88, 0.76,
   0.64, 0.64, 0.64 and temperatures shift 0 to 900 K then stop. *(Logic)*
4. **GIVEN** ambient 0.2 then 0.3 then 0.4 in `mid`, **THEN** the lamp is on,
   stays on, then turns off; in `landing` and at home it is never on.
   *(Logic)*
5. **GIVEN** pack glow 0, 1/16 and 0.75, **THEN** intensity is 0, 0.25 and 0.8.
   *(Logic)*
6. **GIVEN** Died at t 0, **THEN** world saturation is 30% at 0.7 s and 0 at 1.0
   s, the pack's 0 at 1.4 s; a capture shows the pack as the last colour.
   *(Logic + Visual)*
7. **GIVEN** 5:00 and 2:00 to a storm, **THEN** the wall is 12.5° and 20°, the
   sun 80% and 68%; above 10:00, 0 and 100%. *(Logic + Visual)*
8. **GIVEN** the storm show with a sheltered stash, **THEN** a capture shows the
   inside at calm value and full colour and the outside grey; after a roof
   falls, that space greys in the next frame. *(Visual)*
9. **GIVEN** reduced weather effects, **THEN** rain and sway are reduced and the
   sky wall, sun dim and storm light are unchanged. *(Visual)*
10. **GIVEN** a full-screen colour measurement in every state, **THEN** no
    state tints the environment away from its colour temperature, and no
    magenta light appears. *(Visual)*
11. **GIVEN** the Deep with 26 creatures awake and the lamp on, and the valley
    storm show with a generated 2,000-piece home, **THEN** 60 fps holds on
    the reference machine (ADR-0007) with this system's GPU effects at most 3 ms; with the
    fallback forced, each state is still readable. *(Performance + Visual)*
12. **GIVEN** a level-3 dim in the Deep, **THEN** a still burrower is findable
    within 2 s from 15 m (art bible, Section 5). *(Visual, playtest)*

**Playtest questions:** can a player say how deep they are from the light? Do
they notice the storm sky before checking the countdown?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | The per-level dim, the storm weather and the interior volumes each need a 60 fps check on the reference machine (ADR-0007); fallbacks are written (R2, R7, R10). | technical-artist | First asteroid and valley grey-box |
| 2 | Interior volumes per enclosed space need Building's shelter cells exposed to Presentation (a read of the piece model); confirm the interface with Building's first story. **Resolved 2026-11-29: Building publishes `CoveredCells` for Presentation; the first storm story confirms it.** | Building, technical-artist | Done |
| 3 | The systems index row 25 should add Building, Health & Damage, Player Controller, Run HUD and Oxygen to its dependencies. **Resolved 2026-11-29: the systems index row lists them.** | producer | Done |
| 4 | Whether the asteroid gets a slow day cycle of its own: no; the art bible ties light changes there to depth and escalation only. | art-director | Closed unless reopened |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

1. Overview framed both ways; no ADR cited (Presentation per ADR-0001).
2. Player Fantasy "You can feel where you are and what is coming" (of three).
3. **Interior fill as local volumes rebuilt from Building's change lists.**
   *Major: shapes the storm rendering approach.*
4. The helmet lamp turns on by depth and shade, with hysteresis.
5. The per-level dim as a fill-light change, capped at level 3 like the
   hunters.
6. The storm sky driven by the forecast's countdown.
7. A quality fallback for each costly effect.
