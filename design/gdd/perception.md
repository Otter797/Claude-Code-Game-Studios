# Perception

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-29 (later-tier additions requested by Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 1 (The haul is the heartbeat)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: deterministic, learnable noise and sight (R1 to R3, R10), alert that decays so backing off works (F2), and two stir steps shown in the world and in sound before a creature wakes (R8, Visual/Audio). Pillar 1 by every drilled piece adding noise, so richer seams among more dens cost more (F5). Pillar 4 respected: stealth stays the heist trade's; the miner's tension is the drill. Looked hardest for an unreadable wake: aggro ignores rock, but it is short (6 m) and fixed; seams and recovery points inside it are flagged to Asteroid World (Open Questions, 3). Concern noted, not blocking: removing the prototype's HUD meter needs a playtest (Open Questions, 1).

## Summary

Perception decides when a sleeping creature on the asteroid notices the
player. Drilling, a piece breaking free and sprinting make noise that carries
to a fixed earshot; creatures see what is in front of them unless rock is in
the way; and each sleeping creature's alert rises with what it senses, decays
when the player stops, and wakes it at a fixed threshold (or at once if the
player steps too close). It exists so every seam is a readable bet: the
creatures show their rising alert in the world at two steps.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Session & Authority, Game Data & Tuning, Asteroid World, Player Controller`

## Overview

Perception decides when a sleeping creature notices the player. It owns noise
and sight on the asteroid: the noise that drilling, a piece breaking free and
sprinting make; how far it carries and how fast it fades; what a creature can
see; and each sleeping creature's **alert**, a number that rises with what it
hears and sees and wakes the creature when it reaches the threshold. Mining and
Player Controller report what the player does; Perception turns that into
alert; Creature AI decides what a woken creature does.

The player meets it as the bet in every seam (concept, Moment-to-Moment:
"Drilling takes a few seconds and makes noise that carries, so every seam is a
small bet"). A seam next to a den gives a few pieces before something stirs; a
seam further off gives more. Walking is silent, sprinting is heard nearby, and
stepping right next to a creature wakes it at once (the designer's retest
request). The rules are simple and fixed so the player can learn them, and the
creatures show their rising alert in the world, so the danger is read before it
wakes (Pillar 2).

The model is the browser prototype's, which passed the tension retest
(`prototypes/star-haul/REPORT.md`), with one addition for the Unity build:
rock blocks sight, so boulders are cover (art bible, Section 6: "large
boulders that break sightlines").

## Player Fantasy

**You can hear the rock listening.** The player sets the drill to a gild seam
fifteen metres from a burrow mouth. Two pieces in, a low shifting sound comes
from the den; on the third, faint magenta points open in the dark. They stop,
step back behind a boulder, and the sound settles. Or they take the fourth
piece and run. Either way they chose, knowing.

*Pillar 2*: "Danger is always readable and can be scouted before it is
lethal." Alert rises in steps the player can hear and see, and it falls again
when they stop.
*Pillar 1*: "make loot more desirable or getting it home more tense." Every
piece is noise; the richest seams sit among the most dens (Asteroid World).

Specialist lens (creative direction, in-session; framing **Direct**, the
recommended option for a Gameplay system). Three framings were weighed:

1. **"You can hear the rock listening"** (chosen): the bet made audible.
   Asks of the design: alert that decays, cues at fixed steps, rules the player
   can learn.
2. **"Stealth miner"**: sneaking, hiding and line of sight as the core.
   Rejected as the lead: stealth is the heist trade's (Pillar 4, Tier 2b); the
   miner's game is the noise of the drill. Its good part survives as boulders
   blocking sight.
3. **"The unseen"**: hidden alert, surprise wakes. Rejected: it breaks Pillar
   2's design test ("a danger they could have seen coming").

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Gameplay; the system is perception for AI, so the *AI, pathfinding, behavior*
row: game-designer primary; ai-programmer and systems-designer supporting.
The systems index groups it with Creature AI's agents.

- **game-designer.** The core decision is "how many more pieces before it
  wakes?"; it needs alert that falls when the player stops, so backing off is a
  real choice. Warns: walking noise would punish exploring and make every step
  a cost; keep walking silent.
- **ai-programmer.** Perception must be cheap and deterministic: per-creature
  alert, no randomness, sight checks only within range and at a capped rate.
  Rock blocking sight needs one ray per check on the host (`IWorldQuery`).
  Asks: an awake creature's "can I still see the player?" query for its own
  chase logic.
- **systems-designer.** Noise falls with distance to a hard edge at
  `hear_radius`, so earshot is learnable; alert decays linearly; one wake
  threshold for every creature in the MVP. Warns: the falloff steps from 40%
  to 0 at the edge (by design, kept from the prototype).
- **ux-designer** (consulted for the readout tension). Wants alert readable:
  a meter, or cues at fixed steps.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) a HUD "something stirs" meter (the prototype had one) or cues in
the world and in sound only: **world and sound cues at two fixed steps**, no
meter, keeping the art bible's four HUD elements; a meter returns if the first
playtest finds the cues unreadable (chosen; Open Questions, 1); (b) sight
through rock (prototype) or blocked by rock: **blocked** (chosen); (c) noise
blocked by rock or carrying through it: **carries through**, as the prototype
did, so a den's earshot is a simple circle (chosen); (d) walking noise:
**none** (chosen).

**R1. Noise events.** A noise is a position, an amount (`level`, the alert
scale) and a radius. Sources in the MVP:

| Source | Raised by | Amount | Radius |
|---|---|---|---|
| Drilling | Mining, every tick while a drill bites a seam | `drill_noise` × tick time (1.0 per second) | `hear_radius` (26 m) |
| A piece breaking free | Mining, once per piece | `break_noise` (1.6) | `hear_radius` |
| Sprinting | Perception itself, from Player Controller's sprinting flag and position, every tick | `sprint_noise` × tick time (1.2 per second) | `sprint_noise_radius_m` (12 m) |

Walking, carrying (Pack), dropping, using a canister and the hammer make no
noise in the MVP. A new source is a change to this table, requested by its
owner. Footstep and drill sounds are presentation and are not noise.

**R2. Hearing.** Every sleeping creature whose definition hears (R5) and is
within a noise's radius gains alert by F1: the full amount next to the source,
falling linearly to 40% at the radius edge, nothing beyond it. Noise passes
through rock. Several noises in one tick add up.

**R3. Sight.** A sleeping creature whose definition sees (R5) gains alert at
`sight_alert` (3 per second) while a player is (F3):

- within its `see_m`, and
- in front of it (inside its sight cone, `sight_cone_cos` 0.3, about 145°
  wide) or within `near_share` (0.4) of `see_m` from any side, and
- in clear line of sight: one ray on the host from the creature's eye to the
  player's chest through `IWorldQuery`, blocked by rock, boulders and terrain
  (not by other creatures).

Sight is checked every `sight_check_s` (0.1 s), not every tick, and only for
creatures with a player inside `see_m`.

**R4. Too close: aggro.** A sleeping creature with a player inside its
`aggro_m`, from any side and without a sight check, wakes at once (its alert is
set to the threshold). This is the designer's retest change ("creatures should
charge at once when you get too close", 6 m for the burrower). A spitter's
`aggro_m` is its wake-on-sight distance (11 m in the prototype).

**R5. Senses are fields on creature definitions.** Perception defines a
`senses` block on the `creature` definition schema (Game Data & Tuning, R2),
and owns what each field means; Creature AI sets the values per creature kind,
as Stash owns the container fields on piece definitions:

| Field | Meaning | Prototype burrower | Prototype spitter |
|---|---|---|---|
| `hears` | Gains alert from noise (R2) | true | true |
| `see_m` | Sight range (R3); 0 = no sight | 10 | 0 |
| `sight_cone_cos` | Sight cone, cosine of its half-angle | 0.3 | — |
| `aggro_m` | Wakes at once inside this (R4); 0 = never | 6 | 11 |

The wake threshold `wake_noise` (6), `noise_decay` (0.4 per second),
`sight_alert` and the noise values are Perception's (`tuning.perception`), the
same for every creature in the MVP.

**R6. Alert.** Each sleeping creature has `alert` ≥ 0, starting at 0 when the
run starts or when it goes back to sleep. Each tick (F2): add what it heard and
saw, subtract `noise_decay` × tick time, never below 0. When `alert` reaches
`wake_noise` the creature **wakes**: Perception raises a Woke event (creature
id, the player who contributed most alert since it last slept, the cause:
noise, sight or aggro) and stops tracking that creature's alert. What a woken
creature does is Creature AI's.

**R7. Safe ground is silent.** A player on safe ground (Asteroid World's
`IsSafe`) raises no noise and cannot be seen or aggro anything; their sprint
and Mining's drilling there are dropped. Nothing can come to the landing area
(Asteroid World, R5), and the player's first seams are quiet practice.

**R8. Stir steps.** Perception publishes each sleeping creature's **stir**:
`alert / wake_noise` (F4), and raises a Stirred event when it rises past
`stir_step_1` (0.5) and `stir_step_2` (0.8) and when it falls back below each.
Creature AI, Visual Feedback & Lighting and Audio show these steps in the world
(Visual/Audio). They are the player's readout of the bet.

**R9. Awake creatures.** Perception tracks no alert for an awake creature. It
answers Creature AI's `CanSee(creature, player)` with R3's distance, cone and
ray test for chase and search logic; how an awake creature uses it is
Creature AI's. Hunters (Hunter Escalation) rise already hunting and ignore
alert.

**R10. Deterministic and host-only.** Perception runs in the Simulation on
the host (ADR-0001), in Session & Authority's tick, with no randomness. The
same inputs give the same wakes, which is what lets its tests use exact
numbers.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Two noise rows on outposts (Tier 2b; Stealth & Guard AI R4).** Footsteps:
  from Player Controller's walking flag on an outpost, `walk_noise` × tick time
  (1.0 per second) to 8 m; Sneak makes none. Drilling a crate or vault lock is
  Mining's drilling noise as for a seam.
- **Light on sight (Tier 2b).** For guards, F3's `see_m` becomes Stealth &
  Guard AI's effective range (its F1: light zone and security level); the near
  circle stays `near_share` (0.4) of that range. On asteroids every point is
  lit, so creatures are unchanged.
- **Guards' suspicion (Tier 2b).** Guards are awake and patrolling but use
  F1 and F2's maths for suspicion with their own thresholds and decay (Stealth
  & Guard AI's F2); R9's "no alert for awake creatures" applies to creatures
  only.
- **Strike noise (Tier 3; Melee Combat & Bosses R3).** A strike that hits makes
  `break_noise` at the hit, with `hear_radius`.

### States and Transitions

Per creature, as far as Perception is concerned:

| State | Alert | Gains from | Shown |
|---|---|---|---|
| **Asleep, calm** | 0 to below `stir_step_1` × `wake_noise` | Noise, sight, aggro | Nothing beyond its idle |
| **Stirring** | `stir_step_1` to below `stir_step_2` of the threshold | Same | Stir cue 1 (Visual/Audio) |
| **Close to waking** | `stir_step_2` to below the threshold | Same | Stir cue 2 |
| **Awake** (Creature AI's) | Not tracked | — | Creature AI's wake cue and behaviour |

| From | To | Trigger |
|---|---|---|
| Asleep, calm | Stirring | Alert rises past 3 (0.5 × 6) |
| Stirring | Close to waking | Alert rises past 4.8 |
| Close to waking | Stirring | Alert decays below 4.8 |
| Stirring | Asleep, calm | Alert decays below 3 |
| Any asleep | Awake | Alert reaches 6, or aggro (R4): Woke raised |
| Awake | Asleep, calm | Creature AI puts it back to sleep (it gave up or was driven off); alert reset to 0 |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Session & Authority (2) | In | The tick, `tick_dt_s`; `IWorldQuery` rays on the host | Session & Authority |
| Game Data & Tuning (1) | In | `tuning.perception`; the `senses` block on `creature` definitions | GDT owns the format; Perception owns the block's meaning |
| Asteroid World (16) | In | `IsSafe`; positions; its F5 reads `hear_radius` from here | Asteroid World |
| Player Controller (6) | In | Each player's position, sprinting and moving flags | Player Controller |
| Mining (21) | In (calls) | `Emit` for drilling (per tick) and each piece breaking free | Mining raises; Perception owns amounts and radius |
| Creature AI (20) | Both | In: creature positions, facings, sleep or awake, `senses` values. Out: Woke events, stir and Stirred events, `CanSee` | Creature AI owns behaviour |
| Hunter Escalation (23) | None | Hunters ignore alert | — |
| Visual Feedback & Lighting (25), Audio (26) | Out | Stirred events (via Creature AI's presentation) | Presentation |
| Run HUD (24) | Out (only if Open Questions 1 brings a meter back) | Highest stir within `hear_radius` | Run HUD |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable run at its minimum, maximum and 0. Values from
`tuning.perception` and the creatures' `senses` fields (prototype values,
provisional until Creature AI is designed). There is one negative feedback
loop, intended: alert decays, so stopping is always a way to calm a den.

### F1. Noise heard

The noise_heard formula is defined as:

`heard = amount × (1 − falloff × d / radius)` if `d < radius`, else 0

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| amount | float, `level` | 0 to 10 | calculated (R1: a burst, or a rate × tick time) | The noise at its source |
| d | float, `m` | 0 and up | calculated (straight distance, creature to source) | Distance; rock does not block (R2) |
| radius | float, `m` | 4 to 60 | data file (`hear_radius` 26; `sprint_noise_radius_m` 12) | Earshot of this noise |
| falloff | float, `share` | 0 to 1 | data file (`noise_falloff` 0.6) | How much quieter the noise is at the edge |
| heard | float, `level` | 0 to `amount` | calculated | Alert this creature gains |

**Output Range:** the full amount at the source, 40% of it just inside the
radius, 0 at and beyond it. The step at the edge is intended: earshot is a
line the player can learn (the prototype's model). With `falloff` 1 the noise
fades to 0 at the edge instead; with 0 it is the same everywhere inside.
`radius` is never 0 (its range), so no division by zero.
**Example:** a piece breaking free (1.6) 13 m from a den: 1.6 × (1 − 0.6 × 0.5) =
1.12.

### F2. Alert each tick

The alert formula is defined as:

`alert' = max(0, alert + Σ heard + seen × sight_alert × tick_dt_s − noise_decay × tick_dt_s)`; the creature wakes when `alert' ≥ wake_noise`, or at once under aggro (R4)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| alert | float, `level` | 0 to `wake_noise` | calculated | The creature's alert |
| Σ heard | float, `level` | 0 and up | calculated (F1 over this tick's noises) | What it heard this tick |
| seen | 0 or 1 | — | calculated (F3, held between sight checks) | Whether a player is seen |
| sight_alert | float, `per_s` | 0.5 to 12 | data file (3) | Alert per second while seen |
| noise_decay | float, `per_s` | 0.05 to 2 | data file (0.4) | Alert lost per second |
| wake_noise | float, `level` | 2 to 20 | data file (6) | The threshold |
| tick_dt_s | float, `s` | 1/60 to 1/20 | calculated (Session & Authority) | One tick |

**Output Range:** 0 to 6. Seen and silent from 0: 6 / (3 − 0.4) = **2.3 s** to
wake. Drilling at the den with a basic drill (1.0 per second heard, 0.4 lost):
10 s of continuous drilling with no breaks. With `noise_decay` 0 alert never
falls, and a den remembers every noise for the whole run (rejected: backing
off would mean nothing); with `noise_decay` ≥ the drill's heard rate, drilling
alone never wakes anything (breaks still can).
**Example:** alert 4.0; this tick hears drilling 1.0 × (1/30) × 0.7 = 0.023 and
loses 0.4 / 30 = 0.013: 4.010.

### F3. Seen

The seen formula is defined as:

`seen = d < see_m and (dot ≥ sight_cone_cos or d < near_share × see_m) and ray_clear`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| d | float, `m` | 0 and up | calculated | Creature to player |
| see_m | float, `m` | 0 to 40 | data file (creature `senses`; burrower 10) | Sight range; 0 = never sees |
| dot | float | −1 to 1 | calculated (facing · direction to player) | How far in front |
| sight_cone_cos | float | −1 to 1 | data file (creature `senses`; burrower 0.3) | The cone's edge |
| near_share | float, `share` | 0 to 1 | data file (`tuning.perception`: 0.4) | Inside this share of `see_m`, any side |
| ray_clear | bool | — | calculated (`IWorldQuery` ray, eye to chest) | Nothing solid between |

**Output Range:** true or false. A burrower sees a player in front up to 10 m
and from any side up to 4 m, only with a clear ray. With `see_m` 0 it never
sees (the spitter, which wakes by aggro instead). With `sight_cone_cos` −1 it
sees all round; with 1, nothing outside the near circle.
**Example:** a player 7 m away at 60° off the burrower's facing (dot 0.5),
behind no boulder: seen.

### F4. Stir

The stir formula is defined as:

`stir = alert / wake_noise`; steps at `stir_step_1` and `stir_step_2`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| alert | float, `level` | 0 to `wake_noise` | calculated (F2) | The creature's alert |
| stir_step_1 | float, `share` | 0.2 to 0.8 | data file (0.5) | First cue |
| stir_step_2 | float, `share` | `stir_step_1` to 0.95 | data file (0.8) | Second cue |
| stir | float, `share` | 0 to 1 | calculated | Published per sleeping creature |

**Output Range:** 0 to 1; cue 1 at alert 3, cue 2 at 4.8. A step raises
Stirred once per crossing, up or down; there is no repeat while the value
hovers, because a crossing back needs the value to cross again.
**Example:** a burrower at 3.4 alert: stir 0.57, cue 1 showing.

### F5. Pieces before a den wakes (design check)

The pieces_to_wake formula is defined as:

`per_piece = (drill_noise × t_piece + break_noise) × f(d) − noise_decay × t_piece`; `pieces = wake_noise / per_piece` (never, if `per_piece` ≤ 0); `f(d) = 1 − falloff × d / hear_radius` inside `hear_radius`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| t_piece | float, `s` | 0.5 to 20 | calculated (Economy's `toughness` / Tools & Gear's drill power) | Drilling time for one piece |
| d | float, `m` | 0 to `hear_radius` | calculated | Seam to den |
| pieces | float, `count` | 0 and up | calculated | Pieces drilled, from calm, before the den wakes |

**Output Range** (from a calm den, no sight, prototype values):

| Distance from the den | 5 m | 10 m | 15 m | 20 m | 25 m |
|---|---|---|---|---|---|
| Tier 1, basic drill (2.0 s) | 2.5 | 3.0 | 3.9 | 5.3 | 8.3 |
| Tier 2, basic drill (3.5 s) | 1.9 | 2.4 | 3.1 | 4.5 | 7.9 |
| Tier 2, better drill (1.75 s) | 2.7 | 3.2 | 4.0 | 5.4 | 8.4 |
| Tier 3, better drill (3.0 s) | 2.1 | 2.6 | 3.3 | 4.7 | 8.0 |

A whole seam (3 to 5 pieces) next to a den wakes it; one at the edge of
earshot does not. **Check:** a tier-2 seam at half `hear_radius` (13 m) must
give at least `pieces_min` (2) with the basic drill: 2.8, passes. CI prints the
table from live data and fails the check. The better drill is quieter per
piece (less drilling per piece); whether it should be louder is Tools & Gear's
Open Question 8. A seam within a creature's `aggro_m` of its den wakes it as
soon as the player stands there (R4); Asteroid World should keep seams out of
that circle (Open Questions, 3).
**Example:** tier 2, basic drill, 15 m: f = 0.654; (3.5 + 1.6) × 0.654 − 1.4 =
1.94 per piece; 6 / 1.94 = 3.1 pieces.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If several noises reach one creature in a tick**: they add (F2).
- **If one noise reaches several creatures**: each gains its own share; one
  drill can wake two dens.
- **If a creature is exactly at the radius**: it hears nothing (`d < radius`).
- **If the player drills or sprints on safe ground**: no noise (R7).
- **If the player stands inside a creature's `aggro_m` on the far side of a
  wall** (aggro ignores rock): it wakes. Asteroid World keeps dens away from
  thin walls next to walkable ground where this would surprise (Open
  Questions, 3); aggro is short (6 m) so it stays learnable.
- **If a creature's eye ray hits a teammate or another creature**: those do
  not block sight; only static rock and terrain do (R3).
- **If sight is checked every 0.1 s and the player steps out of view between
  checks**: `seen` holds its last value until the next check; at most 0.1 s of
  extra alert (0.3 at 3 per second).
- **If alert is at 5.99 and a piece breaks**: it wakes in that tick, with the
  cause "noise".
- **If aggro and the threshold happen in the same tick**: one Woke, cause
  aggro.
- **If two players (co-op, later) both make noise**: alert adds; the Woke
  event names the player who contributed most since the creature last slept;
  Creature AI decides whom it chases.
- **If a creature goes back to sleep near the player**: alert starts at 0; if
  the player is still within `aggro_m` it wakes again at once.
- **If the player is recovered (Asteroid World, F4) next to a den**: F4 avoids
  awake creatures, not sleeping ones; a recovery inside a sleeping creature's
  `aggro_m` wakes it. Asteroid World keeps recovery points out of every den's
  `aggro_m` (Open Questions, 3).
- **If the tick rate changes** (Session & Authority's `tick_rate_hz`): rates
  are per second and bursts per event, so the results do not change beyond
  rounding; sight checks stay every 0.1 s.
- **If a creature definition has `hears` false, `see_m` 0 and `aggro_m` 0**: it
  never wakes from Perception; validation warns (it can only be woken by
  Creature AI's own rules).
- **If `stir_step_2` is set at or below `stir_step_1`**: validation refuses the
  tuning set.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Session & Authority (2) | Hard | Tick, `tick_dt_s`, `IWorldQuery` rays on the host | In Review |
| Game Data & Tuning (1) | Hard | `tuning.perception`; `creature` definitions with the `senses` block | In Review |
| Asteroid World (16) | Hard | `IsSafe`; positions in the layout | Designed |
| Player Controller (6) | Hard | Positions, sprinting flag | Needs Revision |
| Mining (21) | Hard (as a caller) | Drilling and break events | Not Started |
| Creature AI (20) | Hard (data) | Creature positions, facings, sleep state, `senses` values | Not Started: provisional |

The systems index lists Game Data & Tuning and Asteroid World; Player
Controller is added here (its own doc names Perception and asks for this,
its Open Questions 3).

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs from this system |
|---|---|---|
| Creature AI (20) | Hard | Woke events, stir, `CanSee` |
| Mining (21) | Hard | `Emit` and the noise values it raises |
| Asteroid World (16) | Soft | `hear_radius` for its F5 check |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Stir steps |
| Run HUD (24) | Soft (only if a meter returns) | Highest stir in earshot |

## Tuning Knobs

### This system's tuning set: `tuning.perception`

| Knob | Type | Default | Min | Max | Step | Unit | Reload | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `hear_radius` | float | 26 | 8 | 60 | 1 | m | live | Seams far from dens are free; no bet | Every den hears every seam | Prototype; Asteroid World F5 depends on it |
| `noise_falloff` | float | 0.6 | 0 | 1 | 0.05 | share | live | Distance stops mattering | Only adjacent seams matter | F1 |
| `drill_noise` | float | 1.0 | 0.1 | 4 | 0.1 | per_s | live | Drilling is safe | One piece wakes a den | Prototype |
| `break_noise` | float | 1.6 | 0 | 6 | 0.1 | level | live | Faster drills cost nothing in noise | Each piece is a lottery | Prototype |
| `sprint_noise` | float | 1.2 | 0 | 4 | 0.1 | per_s | live | Sprinting past dens is free | Running from a chase wakes the next den too often | Prototype |
| `sprint_noise_radius_m` | float | 12 | 4 | 30 | 1 | m | live | — | Sprint becomes as loud as drilling | Prototype |
| `noise_decay` | float | 0.4 | 0.05 | 2 | 0.05 | per_s | live | Dens never calm; stopping is pointless | Drilling alone never wakes anything | F2 |
| `wake_noise` | float | 6 | 2 | 20 | 0.5 | level | live | Creatures wake at a whisper | Long seams are always safe | F5 table |
| `sight_alert` | float | 3 | 0.5 | 12 | 0.5 | per_s | live | Being seen is free | Sight is instant, aggro in all but name | 2.3 s to wake when seen |
| `near_share` | float | 0.4 | 0 | 1 | 0.05 | share | live | Sneaking up behind is safe | The cone stops mattering | F3 |
| `sight_check_s` | float | 0.1 | 0.033 | 0.5 | 0.033 | s | live | Ray cost rises | Sight lags | Performance |
| `stir_step_1` | float | 0.5 | 0.2 | 0.8 | 0.05 | share | live | Cues for every noise | The first cue comes late | F4 |
| `stir_step_2` | float | 0.8 | 0.3 | 0.95 | 0.05 | share | live | — | No time to react after cue 2 | F4: about one piece of warning |
| `pieces_min` | float | 2 | 1 | 5 | 0.5 | count | build | — | Dens must sit far from seams | F5 check |

**Interacting knobs:** `drill_noise` and `noise_decay` together decide whether
drilling alone can wake (drill heard must beat decay); `hear_radius` also moves
Asteroid World's F5 coverage; `wake_noise` scales every time in F5 and F2.

### Knobs on creature definitions (`senses`, values set by Creature AI)

`hears`, `see_m`, `sight_cone_cos`, `aggro_m` (R5). Prototype: burrower true /
10 / 0.3 / 6; spitter true / 0 / — / 11.

### Knobs owned elsewhere (pointed to)

- `toughness` (Economy) and drill power (Tools & Gear): F5's `t_piece`.
- `tick_rate_hz` (Session & Authority).
- `safe_radius` (Run Flow, through Asteroid World's `IsSafe`).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Sections 3, 4 and 6).

**Art bible principles that apply:** magenta for the living threat only
(Section 4); creature ground shows claw scoring and burrow mouths (Section 6);
threat pulses and moves, ore is static (colourblind backup, Section 4).

| Event | Visual (Creature AI and Visual Feedback & Lighting) | Audio |
|---|---|---|
| Stir step 1 (alert 3) | Dust trickles from the burrow mouth; a sleeping burrower shifts; a spitter's perch flexes | A low shifting or breathing sound from the den, positional |
| Stir step 2 (alert 4.8) | Faint magenta eye points open, slow pulse (≤ 2 per second) | The sound rises and sharpens; a short warning rattle |
| Falling back below a step | The cue fades over about a second | The sound settles |
| Woke | Creature AI's wake animation and magenta at full | Creature AI's notice sound (CD note: a sound plays when a creature notices the player) |

Cues are positional so the player knows which den. Nothing here is drawn on
the HUD unless Open Questions 1 brings a meter back.

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:perception` to produce per-asset
> visual descriptions, dimensions, and generation prompts from this section.

## Game Feel

- **Cause and effect in one beat.** A stir cue starts in the frame its step is
  crossed (client receives the event); a piece breaking that crosses step 2
  shows the eyes with the break.
- **Learnable.** Fixed rules, no randomness: the same seam and the same den give
  the same count every run (F5), so experienced players can price a seam.
- **Backing off works.** From just under the threshold (5.9), 2.75 s of
  silence drops a den below step 2 and 7.25 s below step 1 (decay 0.4 per
  second). A player who stops at cue 2 and waits can see the den calm.
- **Budget.** At most 26 sleeping creatures, a few noises per tick, and sight
  rays only for creatures with a player inside `see_m`, every 0.1 s: under 0.1
  ms per tick on the host.

## UI Requirements

None on the HUD in the MVP: alert is shown in the world and in sound (R8,
Visual/Audio). If the first Milestone B playtest finds stirs unreadable, Run
HUD gets a small "something stirs" indicator fed by the highest stir within
`hear_radius` (Open Questions, 1). Accessibility: the cues are both visual and
audible, and positional; a player who cannot hear still sees dust and eye
points, and a player who cannot see the den still hears it.

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Owner of the noise values | [game-data-and-tuning.md](game-data-and-tuning.md) | R4, prototype values table | R5, Tuning Knobs |
| Tick, `IWorldQuery` on the host | [session-and-authority.md](session-and-authority.md) | R6, Interactions | R3, R10 |
| Sprinting flag, position | [player-controller.md](player-controller.md) | R4, Interactions | R1 |
| Carrying is silent | [pack.md](pack.md) | Visual/Audio | R1 |
| `IsSafe`, dens, F5 coverage | [asteroid-world.md](asteroid-world.md) | R4, R5, F5 | R7, F5 |
| `toughness` | [ore-and-item-economy.md](ore-and-item-economy.md) | R2 | F5 |
| Drill power; Open Question 8 (louder better drill) | [tools-and-gear.md](tools-and-gear.md) | R1, Open Questions | F5 |
| Prototype noise model; retest's aggro request | [REPORT.md](../../prototypes/star-haul/REPORT.md) | Tension Retest | Overview, R4 |
| "Every seam is a small bet" | [game-concept.md](game-concept.md) | Core Loop | Overview |
| Magenta, creature tells | [art bible](../art/art-bible.md) | Sections 4, 6 | Visual/Audio |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`). Logic criteria use a test
world with injected positions and a fake `IWorldQuery`.

1. **GIVEN** a break noise of 1.6 at 13 m from a hearing creature, **THEN** it
   gains 1.12; at 26.0 m, 0; at 25.9 m, about 0.64. *(Logic)*
2. **GIVEN** two breaks in one tick at 10 m, **THEN** alert rises by twice F1's
   amount. *(Logic)*
3. **GIVEN** a burrower facing a player 7 m away at dot 0.5 with a clear ray,
   **THEN** it is seen; behind a boulder (blocked ray), not seen; 3 m behind
   it, seen; 8 m behind it, not seen. *(Logic)*
4. **GIVEN** a seen player and silence from alert 0 at 30 ticks per second,
   **THEN** the burrower wakes after 2.3 s ±1 tick, cause sight. *(Logic)*
5. **GIVEN** a player stepping inside 6 m of a sleeping burrower, from any side
   and behind rock, **THEN** it wakes that tick, cause aggro. *(Logic)*
6. **GIVEN** a spitter (`see_m` 0, `aggro_m` 11), **THEN** a player at 12 m in
   front is never seen and at 10.9 m wakes it at once. *(Logic)*
7. **GIVEN** alert 5.9 and silence, **THEN** after 2.75 s it falls below 4.8
   (one Stirred down for step 2), after 7.25 s below 3.0 (one for step 1), and
   it never goes below 0. *(Logic)*
8. **GIVEN** the player drilling a tier-2 seam at 15 m from a calm den with the
   basic drill, **THEN** the den wakes during the fourth piece (3.1 pieces);
   at 25 m, during the eighth. *(Logic)*
9. **GIVEN** the CI run, **THEN** F5's table prints from live data and the
   13 m tier-2 basic-drill value is at least 2; with `hear_radius` 12 in a
   test set it fails. *(Logic)*
10. **GIVEN** the player sprinting on safe ground next to its edge and drilling
    a Landing seam, **THEN** no creature gains alert. *(Logic)*
11. **GIVEN** a player sprinting 11 m from a sleeping creature for 1 s, **THEN**
    it gains 1.2 × (1 − 0.6 × 11/12) ≈ 0.54 minus 0.4 decay; at 12 m, nothing
    from sprint. *(Logic)*
12. **GIVEN** a creature crossing alert 3 and then 4.8 upward and back down,
    **THEN** exactly four Stirred events are raised. *(Logic)*
13. **GIVEN** a creature put back to sleep by Creature AI, **THEN** its alert is
    0. *(Logic)*
14. **GIVEN** the same inputs run twice, **THEN** the same creatures wake on the
    same ticks. *(Logic)*
15. **GIVEN** a den at stir step 1 and then 2 in the asteroid scene, **WHEN**
    captured and recorded, **THEN** dust and the shifting sound show at step 1,
    and faint pulsing magenta eye points (≤ 2 per second) and the sharper sound
    at step 2, both positional. *(Visual + Audio)*
16. **GIVEN** 26 sleeping creatures and a player sprinting while drilling,
    **WHEN** profiled, **THEN** Perception costs under 0.1 ms per tick on the
    host. *(Performance)*

**Playtest question:** after a few runs, can a player say roughly how many
pieces a seam near a den will give before it wakes?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Without the prototype's "something stirs" meter, are the world and sound cues enough? If not, Run HUD adds a small indicator (the highest stir within `hear_radius`). | game-designer, Run HUD (24) | First Milestone B playtest |
| 2 | Should the better drill be louder per second (Tools & Gear OQ8)? F5 shows it is quieter per piece. | Tools & Gear, Mining | First Milestone B playtest |
| 3 | Asteroid World should keep seams and recovery points outside every den's `aggro_m` (plus a margin) and dens away from thin walls by walkable ground, and validate it. | Asteroid World (16) | Its next revision |
| 4 | Sight needs rays on the host: the asteroid scene's physics on the host (`IWorldQuery`, ADR-0001) is assumed loaded during a run; confirm with the navigation question in Asteroid World's Open Questions 1. | technical-director | Same ADR |
| 5 | Per-creature wake thresholds or hearing radii (a light sleeper) are out of the MVP; the `senses` block can take them later. | Creature AI (20) | After the MVP |
| 6 | Co-op: whose noise woke it decides whom it chases (Creature AI); not designed. | Creature AI, Co-op Sessions | Tier 2a |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

1. Overview framed both ways; no ADR cited.
2. Player Fantasy "You can hear the rock listening" (of three).
3. **No HUD stir meter in the MVP; cues in the world and in sound at two
   steps** (the prototype had a meter). *Major.*
4. **Rock blocks sight**; noise carries through rock. *Major.*
5. Walking is silent.
6. Sense fields live on creature definitions (Perception defines, Creature AI
   sets values); thresholds and noise values are Perception's.
7. The prototype's noise model and values kept, including the hard earshot
   edge.
8. Safe ground is silent.
