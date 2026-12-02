# Audio

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (UX conflict fix, decided by the designer: the low-health heartbeat added to R3 Player layer; Audio owns the sound, Health & Damage and Run HUD the trigger); 2026-11-30 (ADR-0007 accepted: Game Feel Budget now names the reference machine (ADR-0007)); 2026-11-30 (gate-concern fixes, cross-GDD review r2: N2: `drone_cap_level` gives its `restart` reason); 2026-11-30 (cross-GDD review C1: "build" apply values now `restart`, column headed Apply); 2026-11-29
> **Last Verified**: 2026-11-29
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 1 (The haul is the heartbeat), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-29 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: positional cues audible to Perception's earshot (R2, F1), warnings on a bus that is never ducked or stolen and always 6 dB over the bed (R4, F2), every warning with a visual counterpart, and no run music that could leak or mask danger (R3). Pillar 1 by tiered chimes and unpacking pops. Pillar 3 by death as silence. Concern noted, not blocking: no music on runs needs a playtest (Open Questions, 1).

## Summary

Audio is how Star Haul sounds and how its danger is heard: no music on runs
but a bed per zone, positional creature sounds audible at least as far as
creatures can hear the player, the drill and the chime of each piece, and a
drone that drops a step per hunter level; at home, a calm theme, rain muffled
under the player's own roof, and the unpacking pops. Every promised warning
plays on its own bus, never masked or cut. It owns the mix, not the events,
and a sound is never a rule.

> **Quick reference** — Layer: `Presentation` · Priority: `Vertical Slice` · Key deps: `Mining, Creature AI, Perception, Oxygen, Hunter Escalation, Storms, Run Flow`

## Overview

Audio is how Star Haul sounds and, above all, how its danger is heard. Every
warning the design docs promised a "sound cue" for lands here as one mix: the
storm warning, low oxygen, a creature noticing the player, a den stirring, a
hunter rising, a hit, a full pack, a death. On the asteroid there is no music:
a bed of wind and rock per zone, positional creature sounds, the drill and the
pop of each piece, and a low drone that drops a step with each hunter level,
so the player can hear where danger is and how bad it is getting (Pillar 2).
At home there is a calm music theme over the valley's wind, rain and wind during a storm (muffled under your own roof), and the
small pops of unpacking.

The system owns the mix: the buses, which sounds are positional and how they
fall off with distance, the priority that keeps warnings audible over
everything else, ducking, voice limits, snapshots for storm, pause and death,
the music plan, and the loudness targets. Each other doc owns *which* events
make a sound and what it should convey; this doc owns how they are mixed and
heard, in Unity 6.3's Audio Mixer (engine reference, `modules/audio.md`).

It owns no rules. Sound reads published events and states; nothing in the
Simulation reads what is played. **Sound is presentation, never noise**:
Perception's noise is a rule, and a loud sound effect does not wake anything
(Perception, R1).

## Player Fantasy

**You can hear the danger before you see it.** Head-down at a seam, the drill
whining, the player hears a low shift from the left: the den. They ease off.
Later, a grinding roar behind them, and the drone underneath everything drops
a step: something bigger is coming. At home, rain drums on the roof and goes
dull as they step inside, where the stash sits dry.

*Pillar 2*: "Danger is always readable and can be scouted before it is
lethal." Every danger has a positional sound, and warnings always cut through.
*Pillar 1*: each piece breaking free chimes by tier, and the unpacking pops
are the payoff.
*Pillar 3*: death is one muffled impact and then silence.

Specialist lens (creative direction, in-session; framing **Direct**). Three
framings were weighed:

1. **"You can hear the danger before you see it"** (chosen). Asks:
   positional creature sound audible at least as far as creatures can hear
   the player; warnings that are never masked; no music on runs.
2. **"A soundtrack for the haul"**: music that rises with tension. Rejected
   for runs: music would mask positional cues and tell the player what the
   world should; kept at home and in menus.
3. **"Silence as dread"**: a near-silent asteroid. Rejected: the bet needs
   to be heard (the drill, the stirs, the drone).

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Audio; *Audio systems* row: game-designer primary; audio-director and
sound-designer supporting.

- **game-designer.** Audio's job on a run is the player's second sense for
  danger; every cue must answer "where?" and "how bad?". Warns: a music score
  reacting to danger would leak information the world is meant to show
  (an unseen hunter's music before its rise).
- **audio-director.** One palette: matte, rocky, soft-edged sounds for the
  world (no metallic gloss except ore chimes, matching the art bible's "gloss
  belongs to ore"); warnings in a distinct, higher band; calm home music.
  Warning cues never ducked; everything else ducks under them.
- **sound-designer.** Event specs per owner doc (the Visual/Audio tables
  already list them); positional sounds with a falloff that reaches at least
  Perception's earshot (F1); variation by pitch and sample to avoid repetition;
  a voice budget.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) music on runs or none: **none on runs**, ambience and the
escalation drone instead; music at home and in menus (chosen; *major*); (b)
captions for important sounds now or later: **an option in Accessibility &
Options (Alpha)**, with every warning already having a visual counterpart in
the MVP (chosen); (c) indoor storm muffle by Building's shelter or by a simple
trigger: **Building's shelter cells, shared with Visual Feedback & Lighting's
interior volumes** (chosen).

**R1. Buses.** Every sound plays on one bus of the Audio Mixer:

| Bus | What | Ducked by warnings | Player volume slider |
|---|---|---|---|
| **Warnings** | The cues in R4's table | Never | Shares SFX's slider, floored at `warning_floor_db` below SFX (R4) |
| **SFX: world** | Drill, pieces, footsteps, creatures, globs, rain, wind gusts | Yes | SFX |
| **SFX: player** | Breathing, hits, canister, tool swaps, pick-ups | Yes (less, `duck_player_db`) | SFX |
| **Ambience** | Zone beds, valley wind, the escalation drone | Yes | Ambience |
| **Music** | Home theme, menu theme | Yes, and fades out on a run | Music |
| **UI** | Panel, focus, count-up pops, prompts | Yes (less) | UI |

Volume sliders are player settings (Menus & Settings, Vertical Slice); the
MVP ships with the defaults.

**R2. Positional sound.** World and creature sounds are 3D, positioned at
their source, with F1's falloff and simple occlusion (a low-pass when rock is
between the source and the listener; never a volume cut to silence). Stir
loops are not occluded: noise ignores rock (Perception R2), so the cue does
too. A den's
stir sounds and a creature's notice sound reach at least Perception's
`hear_radius` (26 m), so the player can always hear whatever can hear them
(F1's check). Player sounds and UI are 2D.

**R3. The asteroid's soundscape.**

| Layer | Content |
|---|---|
| Zone bed | One loop per light state (Asteroid World's `light`): open wind at `landing`, hushed dust and distant shifts at `mid`, a close cold drone at `deep`; crossfaded over Visual Feedback & Lighting's `light_blend_s` |
| Escalation drone | A low tone under the bed, one `drone_step_semitones` lower per threat level up to Hunter Escalation's cap (F3) |
| Drill | Whine rising with the piece's progress (Mining); grind; louder reverb in the Deep |
| Pieces | A crack and a chime pitched by ore tier (Mining) |
| Creatures | Idle, stir steps 1 and 2 (Perception), notice, chase, wind-up hiss, bite, stun, glob throw, whistle and splat (Creature AI) |
| Player | Footsteps (presentation only), breathing that rises while sprinting (Oxygen, R8), suit hiss; a slow **low-health heartbeat** while health is Low (trigger owned by Health & Damage and Run HUD; no faster than about twice a second, Health & Damage Visual/Audio; its visual cue is the grey edges and crack line); a soft whoosh under the fade when Player Controller's Unstuck placement moves the player (its R9; captioned and read by Accessibility & Options R11), at home too |
| Ship | Hum near the ramp, door seal at launch and extraction (Run Flow) |

No music plays on a run.

**R4. Warnings.** These cues play on the Warnings bus, are never ducked, never
voice-stolen, and duck everything else for their length (F2). Each also has a
visual cue in its owner's doc (never sound alone):

| Cue | Owner (event) | Character |
|---|---|---|
| Storm on the way | Storms (enters On the way) | A low rolling swell, once |
| Low oxygen | Oxygen (enters Low) | A two-note tone, once; then the tight breath cue (SFX: player) |
| Creature notices | Creature AI (Noticing) | Per kind, sharp, positional |
| Hunter rises | Hunter Escalation (rise) | A deep grinding roar, positional, then the threat tone |
| Hit | Health & Damage (Damaged) | A thud with a suit crackle (2D) |
| Pack full | Run HUD (16 / 16) | A short full-pack thud |
| Death | Health & Damage (Died) | One muffled impact, then the death snapshot (R6) |

Warnings stay at least `warning_floor_db` above the ambience whatever the
player's sliders (F2), so lowering effects never hides a warning.

**R5. Home.** A calm music theme (soft, warm, unhurried; no percussion
stingers) over the valley wind. At On the way the music thins and the wind
rises (Visual Feedback & Lighting's F6 progress drives both). During the storm
show: rain and wind, music out. Inside a sheltered space (Building's shelter
cells, the same ones Visual Feedback & Lighting lights) rain and wind are
low-passed and quieter (F4), so stepping inside is stepping out of the storm.
Aftermath: a quiet drip, then the theme returns. Unpacking: one pop per ore,
pitch rising slightly with the count (Stash, Home HUD & Panels).

**R6. Snapshots.** Mixer snapshots blend over `snapshot_blend_s`:

| Snapshot | When | Effect |
|---|---|---|
| Default | Normal play | — |
| Paused | Pause menu | Everything but UI low-passed and −12 dB |
| Storm | Storm show at home | Music out; rain and wind up |
| Sheltered | Inside during the storm | Rain and wind low-passed (F4) |
| Dead | Died | After the impact, everything but UI fades to silence over `death_drain_s` (matching the light) |
| Loading | Launching or Ending writes | Ambience held, quiet |

**R7. Voices.** At most `max_voices` (48) sounds at once. When full, the
lowest-priority, quietest sound is stolen (F5); Warnings are never stolen, and
a creature's notice and wind-up outrank its idle sounds. A den's step-2 stir
loop (Perception's "stop now") is never stolen while the drill plays: the
drill is stolen first.

**R8. Loudness.** The overall mix targets `mix_lufs` (−18 LUFS integrated over
a run) with true peaks under −1 dBTP; warnings sit at least 6 dB above the
bed (F2). Measured with a loudness meter on a recorded reference run.

**R9. Sound is not noise.** No sound is a rule: Perception's noise events are
separate, and muting the game changes nothing in play. Footsteps are
presentation only (Player Controller).

### States and Transitions

| Place | States | Driven by |
|---|---|---|
| Run | Zone bed (`landing`, `mid`, `deep`), drone step 0 to cap, Dead | Asteroid World, Hunter Escalation, Health & Damage |
| Home | Clear (music), On the way (thinning), Storm, Sheltered (inside during Storm), Aftermath | Storms, Building |
| Anywhere | Paused, Loading | Session & Authority |

| From | To | Trigger |
|---|---|---|
| Home music | Run (no music) | Launch (music fades over `snapshot_blend_s`) |
| Run | Home music | The home scene loads |
| Zone bed | Another | Zone change (crossfade) |
| Drone step k | k + 1 | Threat level rises, up to the cap |
| Clear | On the way → Storm → Aftermath → Clear | Storms' states |
| Storm | Sheltered (and back) | Entering or leaving a sheltered space during the show |
| Any | Dead | Died |
| Any | Paused (and back) | Pause |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Mining (21) | In | Drill progress, breaks, refusals | Mining (events); this system (mix) |
| Creature AI (20), Perception (18) | In | Creature states and positions; stir steps | Their owners |
| Hunter Escalation (23) | In | Rise events, threat level | Hunter Escalation |
| Oxygen (19), Health & Damage (17) | In | Low, Empty, sprint breathing; hits, Died | Their owners |
| Storms (14), Visual Feedback & Lighting (25), Building (11) | In | Forecast state and approach progress (F6 there), show; shelter cells | Their owners |
| Run Flow (22), Session & Authority (2) | In | Launch, extraction, run end; pause, loading | Their owners |
| Asteroid World (16) | In | Zone light state (bed) | Asteroid World |
| Pack (8), Stash (12), Home HUD & Panels (15), Run HUD (24) | In | Pop events, pack full, UI events | Their owners |
| Player Controller (6) | In | Footstep events, listener position | Player Controller |
| Accessibility & Options (29), Menus & Settings (27) | Out | Volume sliders, captions option | Those systems |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable run at its minimum, maximum and 0. Mixing values
in `tuning.audio` are starting points for the audio pass. No feedback loop.

### F1. Distance falloff

The distance_gain formula is defined as:

`gain_db = 0` for `d ≤ min_d`; `gain_db = −20 × log10(d / min_d)` for `min_d < d < max_d`; silent beyond `max_d`. The check requires every stir and notice cue's `max_d ≥ hear_radius`, with `gain_db(hear_radius) ≥ audible_floor_db`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| d | float, `m` | 0 and up | calculated | Source to listener |
| min_d | float, `m` | 0.5 to 10 | data file (per sound class: creatures 2) | Distance at full volume |
| max_d | float, `m` | 5 to 100 | data file (per class: stirs and notices 40, drill 30, footsteps 12) | Beyond this, silent |
| hear_radius | float, `m` | 8 to 60 | data file (Perception: 26) | Creatures' earshot |
| audible_floor_db | float, `dB` | −40 to −10 | data file (−24) | Quietest a cue may be at `hear_radius` |
| gain_db | float, `dB` | −∞ to 0 | calculated | Attenuation |

**Output Range:** a stir cue with `min_d` 2 m: −6 dB at 4 m, −20 dB at 20 m,
−22.3 dB at 26 m (above −24: passes), silent past 40 m. If Perception raised
`hear_radius` to 35 m the cue would be −24.9 dB there and the check would fail
until `min_d` or the cue's level rises. `min_d` is never 0 (its range).
**Example:** a den 15 m away stirring: −17.5 dB, plus 6 dB of low-pass
occlusion if rock is between.

### F2. Ducking under warnings

The warning_duck formula is defined as:

while a warning plays, every non-Warnings bus gets `duck_db` (SFX: player and UI get `duck_player_db`), with `duck_attack_s` and `duck_release_s`; the Warnings bus level is `max(sfx_slider_db, ambience_db + warning_floor_db)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| duck_db | float, `dB` | −18 to 0 | data file (−8) | Cut to world, ambience and music |
| duck_player_db | float, `dB` | −12 to 0 | data file (−4) | Cut to player and UI sounds |
| duck_attack_s, duck_release_s | float, `s` | 0.01 to 2 | data file (0.05, 0.6) | Envelope |
| warning_floor_db | float, `dB` | 3 to 15 | data file (6) | Least a warning sits above the ambience |
| sfx_slider_db, ambience_db | float, `dB` | −80 to 0 | player settings | The player's levels |

**Output Range:** a warning is always at least 6 dB above the bed, even with
the SFX slider at its minimum; with every slider at 0 dB, a warning ducks the
world by 8 dB for its length plus 0.6 s. Overlapping warnings hold one duck.
Muting everything (master slider) mutes warnings too; the visual cues remain.
**Example:** ambience −12 dB, SFX slider −30 dB: warnings play at −6 dB.

### F3. Escalation drone step

The drone_pitch formula is defined as:

`semitones = −drone_step_semitones × min(threat_level, drone_cap_level)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| threat_level | int, `count` | 0 and up | calculated (Hunter Escalation) | Hunters risen this run |
| drone_step_semitones | float, `level` (semitones) | 0 to 4 | data file (2) | Drop per level |
| drone_cap_level | int, `count` | 1 to 10 | data file (3, Hunter Escalation's cap) | Last level that drops |

**Output Range:** 0, −2, −4, −6 semitones, then held; the drone's level also
rises 1.5 dB per step (part of the same table). Level 0 has no drone.
**Example:** level 7: −6 semitones (held at the cap).

### F4. Sheltered muffle

The shelter_muffle formula is defined as:

`cutoff_hz = lerp(open_hz, sheltered_hz, s)`; `level_db = s × sheltered_db`, with `s` blended 0 → 1 over `snapshot_blend_s` when the listener enters a sheltered cell during the storm show

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| s | float, `share` | 0 to 1 | calculated (Building's shelter cells at the listener) | How sheltered the listener is |
| open_hz, sheltered_hz | float, `level` (Hz) | 200 to 22,000 | data file (22,000, 900) | Rain and wind low-pass cutoff |
| sheltered_db | float, `dB` | −20 to 0 | data file (−9) | Rain and wind cut inside |

**Output Range:** outside, full rain; inside, rain and wind dull and 9 dB
quieter. A fallen roof piece changes the cell's shelter and the muffle goes
within the blend time.
**Example:** half-way through the blend: cutoff about 11,450 Hz, −4.5 dB.

### F5. Voice priority

The voice_priority formula is defined as:

`priority = class_priority + loudness_db_at_listener / 10`; when `max_voices` are playing, the lowest-priority voice is stopped; Warnings class is exempt

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| class_priority | int | 0 to 10 | data file (notice and wind-up 8, hit 9, drill 6, pieces 6, stirs 7, idle creatures 3, footsteps 2, ambience one-shots 1) | Importance of the class |
| loudness_db_at_listener | float, `dB` | −60 to 0 | calculated (F1 plus level) | How loud it is where the player is |
| max_voices | int, `count` | 16 to 128 | data file (48) | Simultaneous voices |

**Output Range:** a distant idle creature (3 − 4 = −1) is stolen before a near
footstep (2 − 0.5 = 1.5); a creature's notice is never stolen by ambience.
**Example:** 48 voices with 26 creatures awake: idle creature sounds beyond
20 m are the first stolen.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If several warnings fire at once** (a hunter rises as oxygen goes Low): both
  play; one duck holds; neither is stolen.
- **If 26 creatures and 8 hunters are awake** (beyond the voice budget): F5
  steals idle and distant sounds first; notices, wind-ups and hits always play.
- **If the player is inside a rock overhang**: occlusion low-passes outside
  sources; no volume drop to silence (R2).
- **If the player mutes SFX**: warnings stay at least 6 dB above the ambience
  (F2); only the master slider silences them, and every warning has a visual
  cue.
- **If a roof falls during the storm show while the player is inside**: the
  muffle drops over the blend time; the rain arrives (honest feedback).
- **If the run starts during the home theme**: the theme fades over the
  snapshot blend; no music on the asteroid.
- **If the game is paused mid-warning**: the warning continues under the
  Paused snapshot's low-pass (it is already playing); new ones do not fire
  (ticks stop).
- **If the player dies while a warning plays**: the Dead snapshot fades
  everything to silence, the warning included, after the impact.
- **If Perception changes `hear_radius`**: F1's check re-runs in CI.
- **If the drone cap changes in Hunter Escalation**: `drone_cap_level` should
  follow; validation warns when they differ.
- **If a sound asset is missing**: a short placeholder plays and an error is
  logged in development builds; release builds fail the asset check before
  shipping.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Mining (21) | Hard | Drill and piece events | Designed |
| Creature AI (20) | Hard | Creature events and positions | Designed |
| Oxygen (19) | Hard | Low, Empty, breathing | Designed |
| Perception (18) | Hard | Stir steps; `hear_radius` (F1) | Designed |
| Hunter Escalation (23) | Hard | Rise events, threat level | Designed |
| Storms (14) | Hard | Forecast state, show | Designed |
| Run Flow (22) | Hard | Launch, extraction, run end | Designed |
| Health & Damage (17) | Hard | Hits, Died | Designed |
| Building (11), Visual Feedback & Lighting (25) | Soft | Shelter cells; approach progress | Designed |
| Gathering (10) | Soft | Pick-up events (material, count, refused or not) for the stone clacks and stick sounds, the duller pack-full clack, the No room thud and the refusal scrape (Gathering, Visual/Audio) | In Review |
| Asteroid World (16), Pack (8), Stash (12), Player Controller (6), the HUDs (15, 24), Session & Authority (2) | Soft | Zone light, pops, footsteps, UI events, pause | Various |

The systems index lists Mining, Creature AI, Oxygen, Perception, Hunter
Escalation, Storms and Run Flow; the rest name Audio in their own docs (Open
Questions, 3).

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs |
|---|---|---|
| Menus & Settings (27) | Soft | The buses for the volume sliders |
| Accessibility & Options (29) | Soft | The captions option; mono and dynamic-range options |

## Tuning Knobs

### This system's tuning set: `tuning.audio`

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `audible_floor_db` | float | −24 | −40 | −10 | 1 | dB | restart | Stirs too faint at earshot | Stirs loud everywhere | F1 check |
| `duck_db` | float | −8 | −18 | 0 | 1 | dB | live | Warnings masked | Pumping mix | F2 |
| `duck_player_db` | float | −4 | −12 | 0 | 1 | dB | live | — | Player sounds vanish | F2 |
| `duck_attack_s` / `duck_release_s` | float | 0.05 / 0.6 | 0.01 / 0.05 | 0.5 / 2 | 0.01 | s | live | Clicks / pumping | Late duck / long dip | F2 |
| `warning_floor_db` | float | 6 | 3 | 15 | 1 | dB | live | Warnings lost under a loud bed | Warnings jarring | F2 |
| `drone_step_semitones` | float | 2 | 0 | 4 | 0.5 | level | live | No escalation cue | Muddy low end | F3 |
| `drone_cap_level` | int | 3 | 1 | 10 | 1 | count | restart | — | — | Matches Hunter Escalation's cap. `restart` because it must equal `scale_cap_level`, which is `restart`; a live change here alone would split the drone from the hunters' scaling (cross-GDD review N2) |
| `sheltered_hz` / `sheltered_db` | float | 900 / −9 | 200 / −20 | 5,000 / 0 | 50 / 1 | Hz / dB | live | Inside sounds muffled to nothing | Inside no different | F4 |
| `snapshot_blend_s` | float | 1.0 | 0.1 | 5 | 0.1 | s | live | Abrupt | Laggy | R6 |
| `max_voices` | int | 48 | 16 | 128 | 4 | count | restart | Cues stolen | CPU cost | F5 |
| `mix_lufs` | float | −18 | −24 | −12 | 1 | LUFS | restart | Quiet next to other games | Fatiguing | R8 |

### Knobs owned elsewhere (pointed to)

- `hear_radius` (Perception); threat level and cap (Hunter Escalation);
  `light_blend_s`, `death_drain_s` and F6's approach (Visual Feedback &
  Lighting); volume sliders (Menus & Settings).

## Visual/Audio Requirements

Specialist lens applied (audio-director and sound-designer,
`lens-specialists.md`; art bible Sections 1 and 2 for tone).

**Direction:** a bright, friendly world that plays seriously (Pillar 3): warm,
soft-edged world sounds; ore chimes the only "glossy" sounds (matching the art
bible's "gloss belongs to ore"); warnings in their own higher, clearer band;
no screams or gore; death as silence, not a sting.

**Asset list (by owner event, the specs in each owner's Visual/Audio table):**

| Group | Sounds |
|---|---|
| Asteroid beds | `landing`, `mid`, `deep` loops; escalation drone (pitchable) |
| Drill and ore | Whine (progress-pitched), grind, skid, clank (tier too low), crack, chime ×3 tiers, clatter (dropped piece), wind-down |
| Creatures | Burrower: snuffle idle, stir 1, stir 2 rattle, notice, chase scrabble, wind-up hiss, snap, stun screech, settle; spitter: click idle, stir, notice, sac pulse, throw, whistle, splat; hunter: rise roar, retreat grind, threat tone |
| Player | Footsteps (rock, grass, wood, stone), breathing (calm, sprint, tight low-oxygen, choke), hit thud with crackle, canister hiss, tool swap, pick-up, unstuck whoosh |
| Home | Theme, valley wind, storm swell, rain (outside, sheltered), wind gusts, drip, unpack pops, build snap, remove, repair, craft |
| Ship | Hum, door seal, engine swell, lift-off |
| UI | Panel open and close, focus tick, refusal tick, notice tick |
| Warnings | Storm swell, low-oxygen tone, pack-full thud (others are in their groups but play on the Warnings bus) |

> 📌 **Asset Spec** — Visual/Audio requirements are defined. Run
> `/asset-spec system:audio` after the art bible is approved to produce
> per-asset specs from this section.

## Game Feel

- **Sound in the same frame.** Every event's sound starts the frame its event
  reaches the client; the drill's whine follows progress every frame.
- **Where and how bad.** Positional cues answer "where?"; the drone answers
  "how bad?"; warnings answer "now".
- **Never masked.** A warning always clears the bed by 6 dB (F2).
- **Budget.** At most 48 voices; the mixer and spatialisation under 1 ms of the
  main thread per frame on the reference machine (ADR-0007) with every creature awake.

## UI Requirements

- **Volume sliders** per bus (Master, SFX, Ambience, Music, UI) in Menus &
  Settings (Vertical Slice); the Warnings bus follows SFX with its floor (F2).
- **Captions option** (Accessibility & Options, Alpha): short text for
  warnings and positional cues with a direction ("[Den stirring, left]").
- **Mono audio** and **reduced dynamic range** options (Accessibility &
  Options).

> **📌 UX Flag — Audio**: include the volume sliders when `/ux-design` runs for
> Menus & Settings, and captions in `design/accessibility-requirements.md`.

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Noise is a rule, sound is not; stir steps; `hear_radius` | [perception.md](perception.md) | R1, R8 | R2, R9, F1 |
| Creature sounds | [creature-ai.md](creature-ai.md) | Visual/Audio | R3, R4 |
| Drill and pieces | [mining.md](mining.md) | Visual/Audio | R3 |
| Breathing, low-oxygen cue | [oxygen.md](oxygen.md) | R3, R8 | R3, R4 |
| Hit and death | [health-and-damage.md](health-and-damage.md) | Visual/Audio | R4, R6 |
| Rise roar, threat level and cap | [hunter-escalation.md](hunter-escalation.md) | R5, Visual/Audio | R4, F3 |
| Storm cue, show | [storms.md](storms.md) | R4, R7 | R4, R5 |
| Shelter cells | [building.md](building.md) | R8 | F4 |
| Interior volumes, approach progress, death drain time | [visual-feedback-and-lighting.md](visual-feedback-and-lighting.md) | R6, R7, F5, F6 | R5, R6, F4 |
| Door seal, extraction | [run-flow.md](run-flow.md) | Visual/Audio | R3 |
| Pack full | [run-hud.md](run-hud.md) | R3 | R4 |
| Unpack pops | [stash.md](stash.md) | R5 | R5 |
| Footsteps are presentation | [player-controller.md](player-controller.md) | Visual/Audio | R9 |
| Zone light states | [asteroid-world.md](asteroid-world.md) | R2 | R3 |
| CD notes: notice sound, rise sound, oxygen and storm cues | [systems-index.md](systems-index.md) | Creative Director Notes | R4 |
| Tone, gloss belongs to ore | [art bible](../art/art-bible.md) | Sections 1, 2 | Visual/Audio |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`). Logic criteria use the
mixer with test signals; feel and tone need a recorded run and the
audio-director's sign-off.

1. **GIVEN** a run, **THEN** no music plays; at home the theme plays; launch
   fades it over `snapshot_blend_s`. *(Integration)*
2. **GIVEN** a stir cue with `min_d` 2 at 26 m, **THEN** its gain is −22.3 dB
   ±0.5; CI passes F1's check with `hear_radius` 26 and fails it at 35.
   *(Logic)*
3. **GIVEN** a warning with the SFX slider at −30 dB and ambience at −12 dB,
   **THEN** the warning plays at −6 dB and the world is ducked 8 dB for its
   length plus 0.6 s. *(Logic)*
4. **GIVEN** each of R4's events, **THEN** its cue plays on the Warnings bus and
   is never stolen with 48 voices busy. *(Logic)*
5. **GIVEN** threat levels 0 to 5, **THEN** the drone is off, then −2, −4, −6,
   −6, −6 semitones. *(Logic)*
6. **GIVEN** the storm show, **WHEN** the listener enters a sheltered cell,
   **THEN** rain cutoff falls to 900 Hz and −9 dB over 1 s; a roof falling over
   them reverses it. *(Integration with Building)*
7. **GIVEN** 60 sound requests in one frame, **THEN** 48 play and the 12 stolen
   are the lowest by F5. *(Logic)*
8. **GIVEN** Died, **THEN** one impact plays and everything but UI fades to
   silence over `death_drain_s`. *(Logic)*
9. **GIVEN** a recorded 10-minute reference run, **THEN** integrated loudness is
   −18 LUFS ±2, true peak under −1 dBTP, and every warning sits at least 6 dB
   above the bed at its onset. *(Audio measurement)*
10. **GIVEN** a den stirring behind a boulder, **THEN** its sound is low-passed,
    not silenced, and comes from the den's direction. *(Audio, playtest)*
11. **GIVEN** Perception's noise disabled in a test, **WHEN** the drill plays
    loudly, **THEN** no creature wakes (sound is not noise). *(Logic)*
12. **GIVEN** every creature and hunter awake, **WHEN** profiled, **THEN** audio
    costs under 1 ms of main thread per frame. *(Performance)*

**Playtest questions:** can a player point to a stirring den by sound alone?
Do they notice the drone dropping?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | No music on runs is a strong choice; confirm after the first Vertical Slice playtest that the asteroid does not feel empty. | audio-director, designer | First Vertical Slice playtest |
| 2 | The home theme's style (instrumentation, length, loop) is not chosen. | audio-director | Before the audio asset spec |
| 3 | Systems index row 26 should add Health & Damage, Building, Visual Feedback & Lighting and the HUDs. **Resolved 2026-11-29: the systems index row lists them.** | producer | Done |
| 4 | Captions (Accessibility & Options) need a text per cue and a direction; the cue list is R4 plus the stir steps. **Answered 2026-11-29 by Accessibility & Options R4 and F2 (captions with direction, the cue list, `caption_floor_db`).** | Accessibility & Options (29), writer | Done |
| 5 | Middleware (Unity's mixer alone, or FMOD/Wwise) is a technical decision; this doc assumes Unity's Audio Mixer. | technical-director | Before the first audio story |

### Decisions taken on the designer's behalf (2026-11-29, autonomous mode)

1. Overview framed both ways; no ADR cited.
2. Player Fantasy "You can hear the danger before you see it" (of three).
3. **No music on runs; a calm theme at home and in menus.** *Major.*
4. Warnings on their own bus, never ducked or stolen, at least 6 dB over the
   bed whatever the sliders.
5. Positional cues audible at least as far as Perception's earshot (CI check).
6. An escalation drone that drops a step per hunter level, capped with the
   hunters.
7. Indoor storm muffle from Building's shelter cells, shared with lighting.
8. Captions as an Alpha option; every warning already has a visual cue.
