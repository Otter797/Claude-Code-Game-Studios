# Perception

> **Status**: Approved (design review 2026-11-30, narrow lean re-review)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (ADR-0011 sync, designer confirmed its choices: Open Questions 4 decided, the run scene's physics and navigation stay loaded on the host for the whole run); 2026-11-30 (ADR-0007 accepted: AC 21 now names the reference machine (ADR-0007)); 2026-11-30 (gate-concern fixes, cross-GDD review r2: C11: Mining removed from upstream, Creature AI Soft; Run Flow upstream (Soft); dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review C1: "build" apply values now `restart`, column headed Apply); 2026-11-30 (narrow lean re-review: APPROVED; stale references to the spitter's `CanSee` and the louder-drill question updated in F5, AC14 and Cross-References; designer decisions from the Milestone B reviews: a spitter's aggro needs a clear line, the spitter throws on Creature AI's line of fire, drill noise the same for every drill and on a creature, stir captions stay in Alpha, roaming stops at the first stir); 2026-11-29 (design review revisions: den-anchored hearing and aggro, awake `CanSee` range, tick order and `Emit`, sight in whole ticks, crossing rule and hysteresis, cue 2 cap, published `stir_step`, acceptance criteria; earlier the same day, later-tier additions requested by Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 1 (The haul is the heartbeat)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: deterministic, learnable noise and sight (R1 to R3, R10), alert that decays so backing off works (F2), and two stir steps shown in the world and in sound before a creature wakes (R8, Visual/Audio). Pillar 1 by every drilled piece adding noise, so richer seams among more dens cost more (F5). Pillar 4 respected: stealth stays the heist trade's; the miner's tension is the drill. Looked hardest for an unreadable wake: aggro ignores rock, but it is short (6 m for the burrower; the spitter's 11 m needs a clear line, R4, decided 2026-11-30) and fixed on the den (R4); seams and recovery points inside it are flagged to Asteroid World (Open Questions, 3). Concern noted, not blocking: removing the prototype's HUD meter needs a playtest (Open Questions, 1).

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
from the den; on the third, faint magenta points open in the dark: the next
piece will wake it. They stop, step back from the seam, and the sound settles.
Or they start the fourth piece anyway, and the burrower is up before it breaks
free. Either way they chose, knowing.

*Pillar 2*: "Danger is always readable and can be scouted before it is
lethal." Alert rises in steps the player can hear and see, and it falls again
when they stop. Step 1 says "it is stirring"; step 2 says "stop now".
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
| Drilling | Mining, every tick while a drill bites a seam or an awake creature (stun contact, Mining R3.2; a sleeping creature is drilled like rock: no noise, Mining R3.3) | `drill_noise` × tick time (1.0 per second), the same for every drill and on a creature (designer, 2026-11-30) | `hear_radius` (26 m) |
| A piece breaking free | Mining, once per piece | `break_noise` (1.6) | `hear_radius` |
| Sprinting | Perception itself, from Player Controller's sprinting flag and position, every tick | `sprint_noise` × tick time (1.2 per second) | `sprint_noise_radius_m` (12 m) |

Walking, carrying (Pack), dropping, using a canister and the hammer make no
noise in the MVP. A new source is a change to this table, requested by its
owner. Footstep and drill sounds are presentation and are not noise.

A caller raises a noise with `Emit(kind, position, player)`: `kind` is
`drill` (one tick of drilling) or `break`; `position` is where the drill bites
(the seam's socket, or the creature); `player` is whose drilling it is.
Perception looks up the amount and radius for the kind; callers pass no
numbers. Sprint noise is raised inside Perception from Player Controller's
flags. Emits are queued and used in that tick's update (R11).

**R2. Hearing.** Every sleeping creature whose definition hears (R5) and whose
**den anchor** (R12) is within a noise's radius gains alert by F1: the full
amount at the source, falling linearly to 40% at the radius edge, nothing
beyond it. Noise passes through rock. Several noises in one tick add up. A
sleeping creature hears from its den, not from wherever its roam has taken it
(Creature AI R2), so a seam's count is the same every run (F5).

**R3. Sight.** A sleeping creature whose definition sees (R5) gains alert at
`sight_alert` (3 per second) while a player is (F3):

- within its `see_m`, measured from the creature's eye to the player's chest
  (R12), and
- in front of it (inside its sight cone, `sight_cone_cos` 0.3, about 145°
  wide) or within `near_share` (0.4) of `see_m` from any side, and
- in clear line of sight: one ray on the host from the creature's eye to the
  player's chest through `IWorldQuery`, against static geometry only: blocked
  by rock, boulders and terrain, not by players or creatures.

Sight is checked in whole ticks, not every tick: every `sight_check_ticks` =
max(1, round(`sight_check_s` × `tick_rate_hz`)) ticks (3 at 30 Hz), counted
from the tick a player first comes inside the creature's `see_m`, which is
itself a check. Between checks `seen` holds its last value. `seen` is 0, with
no ray cast, whenever no player is inside `see_m`, and it is reset to 0 when
the creature wakes or goes back to sleep. Sight is the creature's own: it
moves with the creature as it roams.

**R4. Too close: aggro.** A sleeping creature wakes at once (its alert is set
to the threshold) when a player's feet are inside `aggro_m` of its **den
anchor** (R12), from any side and without a sight check. This is the
designer's retest change ("creatures should charge at once when you get too
close", 6 m for the burrower). The circle is fixed on the den's claw-scored
ground (art bible, Section 6), so it can be learned and scouted, and a
roaming burrower never carries it onto a drilling player. A spitter's
`aggro_m` is its wake-on-sight distance (11 m in the prototype); its den
anchor is its perch. A spitter's aggro also needs a **clear line** (designer,
2026-11-30): R3's ray from its eye to the player's chest must be clear, checked
on R3's whole-tick cadence counted from the tick the player's feet first come
inside its `aggro_m` (that tick is itself a check), so a spitter never wakes
through rock. A burrower's aggro needs no ray.

**R5. Senses are fields on creature definitions.** Perception defines a
`senses` block on the `creature` definition schema (Game Data & Tuning, R2),
and owns what each field means; Creature AI sets the values per creature kind,
as Stash owns the container fields on piece definitions:

| Field | Meaning | Range | Prototype burrower | Prototype spitter |
|---|---|---|---|---|
| `hears` | Gains alert from noise (R2) | bool | true | true |
| `see_m` | Sight range (R3); 0 = no sight | 0 to 40 m, step 0.5 | 10 | 0 |
| `sight_cone_cos` | Sight cone, cosine of its half-angle | −1 to 1, step 0.05; null (and ignored) when `see_m` is 0 | 0.3 | null |
| `aggro_m` | Wakes at once inside this of its den anchor (R4); 0 = never | 0 to 15 m, step 0.5 | 6 | 11 |
| `eye_height_m` | Height of its eye above its position (R12) | 0.2 to 4 m, step 0.1 | 0.8 (provisional) | 1.8 (provisional) |

Validation warns when `aggro_m` ≥ `see_m` > 0 (sight would never matter).

The wake threshold `wake_noise` (6), `noise_decay` (0.4 per second),
`sight_alert` and the noise values are Perception's (`tuning.perception`), the
same for every creature in the MVP.

**R6. Alert.** Each sleeping creature has `alert` ≥ 0, starting at 0 when the
run starts or when it goes back to sleep. Each tick (F2): add what it heard and
saw, subtract `noise_decay` × tick time, never below 0. When `alert` reaches
`wake_noise` the creature **wakes**: Perception raises a Woke event (creature
id, the named player, the cause: noise, sight or aggro) and stops tracking that
creature's alert. What a woken creature does is Creature AI's.

The named player: for cause aggro, the player nearest the den anchor inside
`aggro_m`; otherwise the player with the largest gross alert contributed since
the creature last slept (noise credited to `Emit`'s player or the sprinter,
sight to the nearest seen player; decay is not attributed). Ties go to the
lowest player slot. The totals reset when it goes back to sleep. In solo it is
always the one player.

**Cue 2 is never skipped.** If a creature's alert was below `stir_step_2` ×
`wake_noise` at the start of a tick, that tick's noise and sight can raise it
to at most `skip_cap` × `wake_noise` (0.95 × 6 = 5.7), not to the threshold:
a close break shows the eyes first and wakes it on a later tick. Aggro (R4) is
not capped.

**R7. Safe ground is silent.** A player on safe ground (Asteroid World's
`IsSafe`) raises no noise and cannot be seen or aggro anything; their sprint
and Mining's drilling there are dropped. An `Emit` is dropped when either its
player's position or the noise's position is on safe ground, so drilling a
Landing seam from just outside the edge, or an outside seam from just inside
it, is silent. Nothing can come to the landing area
(Asteroid World, R5), and the player's first seams are quiet practice.

**R8. Stir steps.** Perception computes each sleeping creature's **stir**:
`alert / wake_noise` (F4), and its **`stir_step`** (0, 1 or 2). A step is
crossed upward when stir becomes ≥ `stir_step_1` (0.5) or ≥ `stir_step_2`
(0.8), and downward only when stir falls below that step minus
`stir_hysteresis` (0.05), so a den hovering at a step does not flicker. Each
crossing raises a Stirred event on the host, in order (a tick that crosses
both steps raises both, step 1 first). On Woke no Stirred is raised; the
step is cleared with the tracking. `stir_step` is published host state that
must reach every client (it survives a late join, unlike an event); Creature
AI, Visual Feedback & Lighting and Audio show it in the world (Visual/Audio).
It is the player's readout of the bet: step 1 "it is stirring", step 2 "stop
now, the next piece wakes it".

**R9. Awake creatures.** Perception tracks no alert for an awake creature. It
answers Creature AI's `CanSee(creature, player, range_m)`: true when the
player's chest is within `range_m` of the creature's eye and R3's ray is
clear; no cone and no near circle (an awake creature is looking for the
player). Creature AI passes the range. The spitter does not use `CanSee`: it
throws on Creature AI's own line-of-fire check (Creature AI R6; designer,
2026-11-30). The answer is cached
per creature and player for `sight_check_ticks`. How an awake creature uses it
is Creature AI's. Hunters (Hunter Escalation) rise already hunting and ignore
alert.

**R10. Deterministic and host-only.** Perception runs in the Simulation on
the host (ADR-0001), in Session & Authority's tick, with no randomness. The
same inputs give the same wakes, which is what lets its tests use exact
numbers. Positions are the latest the host has (a remote player's is the one
it last reported, ADR-0001).

**R11. Order within a tick.** Each tick: Player Controller's published
position and flags, then Mining (its `Emit` calls are queued), then
Perception (sprint noise, the queued emits, sight checks due this tick, aggro,
F2, stir steps, Woke), then Creature AI, which receives this tick's Woke
events. An `Emit` raised after Perception's update counts in the next tick.
Creature AI reports a creature going back to sleep with `Slept(creature)`;
Perception resets its alert and starts tracking it from the next tick.
Session & Authority records this order with the rest of the tick.

**R12. Points and distances.** All distances are straight 3D distances. A
sleeping creature's **den anchor** is its den's position in the layout
(Asteroid World), or its perch for a spitter; hearing (R2, F1) and aggro (R4)
are measured from it. A player's position is Player Controller's feet point;
the **chest** is that point plus `chest_height_m` (1.2 m). A creature's
**eye** is its position plus its `eye_height_m` (R5). The creature's facing
is the yaw Creature AI publishes in every state (its walking direction while
roaming, its last facing while it waits), and `dot` in F3 uses the horizontal
parts of the facing and of the direction to the player.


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
| **Asleep, calm** (`stir_step` 0) | Below step 1 (entered from above below 2.7) | Noise, sight, aggro | Nothing beyond its idle |
| **Stirring** (`stir_step` 1) | Step 1 to below step 2 (with the hysteresis of R8) | Same | Stir cue 1 (Visual/Audio) |
| **Close to waking** (`stir_step` 2) | Step 2 to below the threshold | Same | Stir cue 2 |
| **Awake** (Creature AI's) | Not tracked | — | Creature AI's wake cue and behaviour |

| From | To | Trigger |
|---|---|---|
| Asleep, calm | Stirring | Alert becomes ≥ 3 (0.5 × 6) |
| Stirring | Close to waking | Alert becomes ≥ 4.8 (0.8 × 6) |
| Close to waking | Stirring | Alert falls below 4.5 ((0.8 − 0.05) × 6) |
| Stirring | Asleep, calm | Alert falls below 2.7 ((0.5 − 0.05) × 6) |
| Asleep, calm | Close to waking | Both upward crossings in one tick: two Stirred, step 1 first |
| Any asleep | Awake | Alert reaches 6 (from step 2 only, R6's cap), or aggro (R4): Woke raised, no Stirred |
| Awake | Asleep, calm | Creature AI calls `Slept` (it gave up or was driven off); alert, `seen` and the named-player totals reset to 0 |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Session & Authority (2) | In / Out | In: the tick, `tick_dt_s`, `tick_rate_hz`; `IWorldQuery` rays against static geometry on the host; the tick order (R11). Out: `stir_step` per sleeping creature as published state | Session & Authority |
| Game Data & Tuning (1) | In | `tuning.perception`; the `senses` block on `creature` definitions | GDT owns the format; Perception owns the block's meaning |
| Asteroid World (16) | In | `IsSafe`; den positions (the den anchors, R12); its F5 reads `hear_radius` from here | Asteroid World |
| Player Controller (6) | In | Each player's position (feet), sprinting and moving flags | Player Controller |
| Mining (21) | In (calls) | `Emit(kind, position, player)` for drilling a seam or a creature (per tick) and each piece breaking free | Mining raises; Perception owns amounts and radius |
| Creature AI (20) | Both | In: creature positions, facings (every state), sleep or awake, `senses` values, `Slept(creature)`. Out: Woke events (named player, cause), `stir_step` and Stirred events, `CanSee(creature, player, range_m)` | Creature AI owns behaviour |
| Hunter Escalation (23) | None | Hunters ignore alert | — |
| Visual Feedback & Lighting (25), Audio (26) | Out | `stir_step` per creature (via Creature AI's presentation) | Presentation |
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
| amount | float, `level` | 0 to 6 (the largest `break_noise`) | calculated (R1: a burst, or a rate × tick time) | The noise at its source |
| d | float, `m` | 0 and up | calculated (straight 3D distance, the creature's den anchor to the source, R12) | Distance; rock does not block (R2) |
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

`alert' = max(0, alert + Σ heard + seen × sight_alert × tick_dt_s − noise_decay × tick_dt_s)`; then, if `alert < stir_step_2 × wake_noise`, `alert' = min(alert', skip_cap × wake_noise)` (R6: cue 2 is never skipped); the creature wakes when `alert' ≥ wake_noise`, or at once under aggro (R4)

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
| skip_cap | float, `share` | above `stir_step_2`, below 1 | data file (0.95) | The highest a tick can lift alert that starts below step 2 |

**Output Range:** 0 to `wake_noise` while asleep; in the waking tick alert can
overshoot (5.8 + a 1.6 break = 7.4), which only marks the wake and is then
discarded with the tracking. Seen and silent from 0: 6 / (3 − 0.4) = **2.31
s** to wake (69.2 ticks at 30 Hz, so the Woke is on tick 70; the cap does not
bite, since one tick of sight is 0.1). Drilling at the den with a basic drill (1.0 per second heard, 0.4 lost):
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
| d | float, `m` | 0 and up | calculated (straight 3D distance, the creature's eye to the player's chest, R12) | Creature to player |
| see_m | float, `m` | 0 to 40 | data file (creature `senses`; burrower 10) | Sight range; 0 = never sees |
| dot | float | −1 to 1 | calculated (horizontal facing · horizontal direction to player, R12) | How far in front |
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
| stir_step_2 | float, `share` | above `stir_step_1`, up to 0.95 | data file (0.8) | Second cue |
| stir_hysteresis | float, `share` | 0 to 0.1 | data file (0.05) | How far below a step stir must fall to cross it downward |
| stir | float, `share` | 0 to 1 | calculated | Per sleeping creature |
| stir_step | int | 0, 1, 2 | calculated | Published per sleeping creature (R8) |

**Output Range:** 0 to 1; cue 1 at alert ≥ 3, cue 2 at ≥ 4.8; they clear below
2.7 and 4.5. A step raises Stirred once per crossing, up or down; there is no
repeat while the value hovers, because a crossing back needs the value to pass
the hysteresis band. Validation refuses `stir_step_2` − `stir_hysteresis` ≤
`stir_step_1` (the bands would overlap).
**Example:** a burrower at 3.4 alert: stir 0.57, cue 1 showing; it decays to
2.9, stir 0.48, and cue 1 still shows until alert falls below 2.7.

### F5. Pieces before a den wakes (design check)

The pieces_to_wake formula is defined as:

`per_piece = (drill_noise × t_piece + break_noise) × f(d) − noise_decay × t_piece`; `pieces = wake_noise / per_piece` (never, if `per_piece` ≤ 0); `f(d) = 1 − falloff × d / hear_radius` inside `hear_radius`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| t_piece | float, `s` | 0.5 to 20 | calculated (Economy's `toughness` / Tools & Gear's drill power) | Drilling time for one piece |
| d | float, `m` | 0 to `hear_radius` | calculated | Seam to den anchor (R12); exact, since a sleeping creature hears from its den however it roams |
| pieces | float, `count` | 0 and up | calculated | Pieces drilled, from calm, before the den wakes |

**Output Range** (from a calm den, no sight, prototype values):

| Distance from the den | 5 m | 10 m | 15 m | 20 m | 25 m |
|---|---|---|---|---|---|
| Tier 1, basic drill (2.0 s) | 2.5 | 3.0 | 3.9 | 5.3 | 8.3 |
| Tier 2, basic drill (3.5 s) | 1.9 | 2.4 | 3.1 | 4.5 | 7.9 |
| Tier 2, better drill (1.75 s) | 2.7 | 3.2 | 4.0 | 5.4 | 8.4 |
| Tier 3, better drill (3.0 s) | 2.1 | 2.6 | 3.3 | 4.7 | 8.0 |

A whole seam (3 to 5 pieces) next to a den wakes it; one at the edge of
earshot does not. The model assumes continuous drilling with no walk between
pieces, so real counts are a little higher (conservative). It ignores R6's
cap, which can delay a wake by part of a piece when a break crosses step 2
from below (15 m, tier 2, basic drill: the den wakes 1.2 s into the fourth
piece, about 3.3, not 3.1), and the floor at 0, which far out, where drilling
alone loses alert, makes real counts slightly lower. "Never" assumes each
break lands below step 2's band; validation warns when `break_noise` ≥
`stir_step_2` × `wake_noise`.

Cue 2 is a stop signal, not a piece of warning: in the table's middle
distances it appears at a break, and the next piece wakes the den before it
breaks free (tier 2, basic drill, 15 m: cue 1 after piece 2 at 3.87, cue 2 at
piece 3's break, Woke 1.2 s into piece 4).

**Check:** a tier-2 seam at half `hear_radius` (13 m) must give at least
`pieces_min` (2) with the basic drill: 2.8, passes. At half `hear_radius` f
is always 1 − `noise_falloff` / 2 (0.7), so the check tests the noise values,
decay, threshold and drill times, not `hear_radius` itself (Asteroid World's
cover check, its F5, tests that). CI prints the table from live data and fails
the check. The better drill is quieter per
piece (less drilling per piece); it is not louder per second (designer,
2026-11-30; Open Questions, 2). A seam within a creature's `aggro_m` of its den
anchor wakes it as soon as the player stands there (R4); Asteroid World keeps
seams out of that circle plus a margin (its R4; Open Questions, 3).
**Example:** tier 2, basic drill, 15 m: f = 0.654; (3.5 + 1.6) × 0.654 − 1.4 =
1.94 per piece; 6 / 1.94 = 3.1 pieces.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If several noises reach one creature in a tick**: they add (F2).
- **If one noise reaches several creatures**: each gains its own share; one
  drill can wake two dens.
- **If a creature is exactly at the radius**: it hears nothing (`d < radius`).
- **If the player drills or sprints on safe ground**: no noise (R7).
- **If the player stands inside a burrower's `aggro_m` of its den on the far
  side of a wall** (a burrower's aggro ignores rock): it wakes. Asteroid World
  keeps dens away from thin walls next to walkable ground where this would
  surprise (Open Questions, 3); the burrower's aggro is short (6 m) and fixed
  on the den so it stays learnable. A spitter's 11 m aggro needs a clear line
  (R4), so behind rock it does not wake by aggro (Open Questions, 7).
- **If a roaming burrower walks close to a drilling player**: nothing from
  the walk itself. Its hearing and aggro stay on its den (R2, R4); only its
  sight moves with it, so it can see the player (R3) and the player can see it
  coming. A player who comes up behind a burrower roaming 9 m from its den does
  not wake it: accepted, the creature hears from its den.
- **If a creature's eye ray hits a teammate or another creature**: those do
  not block sight; only static rock and terrain do (R3).
- **If the player steps out of view between sight checks**: `seen` holds its
  last value until the next check, at most `sight_check_ticks` − 1 ticks (2 at
  30 Hz, 0.2 extra alert). If the player leaves `see_m` altogether, `seen` is
  0 that tick (R3).
- **If alert is at 5.99 and a piece breaks**: it wakes in that tick, with the
  cause "noise" (it is above step 2, so R6's cap does not apply).
- **If alert is at 4.6 and a break next to the den would add 1.6**: R6's cap
  holds it at 5.7; cue 2 shows, and the next noise wakes it.
- **If a tick crosses both steps at once** (a close break from 2.9): two
  Stirred events, step 1 then step 2.
- **If Mining emits after Perception has run in a tick**: the noise counts in
  the next tick (R11).
- **If aggro and the threshold happen in the same tick**: one Woke, cause
  aggro.
- **If two players (co-op, later) both make noise**: alert adds; the Woke
  event names the player who contributed most since the creature last slept
  (ties: lowest slot; aggro: the nearest player inside `aggro_m`, R6);
  Creature AI decides whom it chases.
- **If a creature goes back to sleep near the player**: alert starts at 0; if
  the player is still within `aggro_m` it wakes again at once.
- **If the player is recovered (Asteroid World, F4) next to a den**: F4 avoids
  awake creatures, not sleeping ones; a recovery inside `aggro_m` of a sleeping
  creature's den wakes it. Asteroid World keeps recovery points out of every den's
  `aggro_m` (Open Questions, 3).
- **If the tick rate changes** (Session & Authority's `tick_rate_hz`): rates
  are per second and bursts per event, so the results do not change beyond
  rounding; sight checks round to whole ticks (R3: 2 at 20 Hz, 3 at 30 Hz, 6
  at 60 Hz).
- **If a creature definition has `hears` false, `see_m` 0 and `aggro_m` 0**: it
  never wakes from Perception; validation warns (it can only be woken by
  Creature AI's own rules).
- **If `stir_step_2` − `stir_hysteresis` is at or below `stir_step_1`, or
  `skip_cap` is not between `stir_step_2` and 1**: validation refuses the
  tuning set.
- **If `sight_alert` ≤ `noise_decay`** (sight alone never wakes) **or
  `sprint_noise_radius_m` > `hear_radius`**: validation warns.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Session & Authority (2) | Hard | Tick, `tick_dt_s`, `tick_rate_hz`, `IWorldQuery` static-geometry rays on the host, the tick order (R11), replication of `stir_step` | Approved |
| Game Data & Tuning (1) | Hard | `tuning.perception`; `creature` definitions with the `senses` block | Approved |
| Asteroid World (16) | Hard | `IsSafe`; den positions in the layout (den anchors) | Designed |
| Player Controller (6) | Hard | Positions (feet), sprinting flag | Approved |
| Run Flow (22) | Soft | `safe_radius` through `IsSafe`; run start and end | Approved |
| Creature AI (20) | Soft (data) | Creature positions, facings in every state, sleep state, `Slept`, `senses` values, read through the listener view this system defines and Creature AI supplies | Approved |

Decided 2026-11-30 (designer's standing approval, cross-GDD review C11): a call
is not a dependency. Mining calls `Emit`, so Mining depends on Perception and is
listed downstream only; Creature AI calls `CanSee` and receives Woke, so it
depends on Perception, and this system's read of creature data is a soft link
through an interface it owns. The systems index row lists Session & Authority,
Game Data & Tuning, Asteroid World and Player Controller, matching.

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs from this system |
|---|---|---|
| Creature AI (20) | Hard | Woke events (named player, cause), `stir_step`, `CanSee(creature, player, range_m)` |
| Mining (21) | Hard | `Emit(kind, position, player)` |
| Asteroid World (16) | Soft | `hear_radius` for its F5 check |
| Visual Feedback & Lighting (25), Audio (26) | Soft | `stir_step` per creature |
| Run HUD (24) | Soft (only if a meter returns) | Highest stir in earshot |

## Tuning Knobs

### This system's tuning set: `tuning.perception`

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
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
| `sight_check_s` | float | 0.1 | 0.03 | 0.5 | 0.01 | s | live | Ray cost rises | Sight lags | Performance; rounds to whole ticks, at least 1 (R3) |
| `chest_height_m` | float | 1.2 | 0.6 | 1.6 | 0.1 | m | live | Low rocks hide a standing player | Rays clear rocks a crouched body would not | R12; below Player Controller's `eye_height` 1.6 |
| `stir_step_1` | float | 0.5 | 0.2 | 0.8 | 0.05 | share | live | Cues for every noise | The first cue comes late | F4 |
| `stir_step_2` | float | 0.8 | 0.3 | 0.95 | 0.05 | share | live | — | No time to react after cue 2 | F4: a stop signal, the next piece wakes the den (F5) |
| `stir_hysteresis` | float | 0.05 | 0 | 0.1 | 0.01 | share | live | Cues flicker at a step | Cues linger after the den calms | R8 |
| `skip_cap` | float | 0.95 | `stir_step_2` + 0.05 | 0.99 | 0.01 | share | live | Cue 2 bands squeeze together | Cue 2 shows for only a tick before a wake | R6: cue 2 is never skipped |
| `pieces_min` | float | 2 | 1 | 5 | 0.5 | count | restart | — | Dens must sit far from seams | F5 check; the check runs on every tuning load, not only in CI, since its inputs reload live |

**Interacting knobs:** `drill_noise` and `noise_decay` together decide whether
drilling alone can wake (drill heard must beat decay); `sight_alert` must beat
`noise_decay` for sight alone to wake (validation warns); `hear_radius` also
moves Asteroid World's F5 coverage and must be at least
`sprint_noise_radius_m` (validation warns); `wake_noise` scales every time in
F5 and F2; `stir_step_2`, `stir_hysteresis` and `skip_cap` must stay ordered
(validation refuses).

### Knobs on creature definitions (`senses`, values set by Creature AI)

`hears`, `see_m`, `sight_cone_cos`, `aggro_m`, `eye_height_m` (R5, with
ranges). Prototype: burrower true / 10 / 0.3 / 6 / 0.8; spitter true / 0 /
null / 11 / 1.8 (eye heights provisional, for Creature AI to set).

### Knobs owned elsewhere (pointed to)

- `toughness` (Economy) and drill power (Tools & Gear): F5's `t_piece`.
- `tick_rate_hz` (Session & Authority).
- `roam_m` (Creature AI): no effect on hearing or aggro, which stay on the den
  (R12).
- `safe_radius` (Run Flow, through Asteroid World's `IsSafe`).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Sections 3, 4 and 6).

**Art bible principles that apply:** magenta for the living threat only
(Section 4); creature ground shows claw scoring and burrow mouths (Section 6);
threat pulses and moves, ore is static (colourblind backup, Section 4).

| Event | Visual (Creature AI and Visual Feedback & Lighting) | Audio |
|---|---|---|
| Stir step 1 (alert ≥ 3) | On the creature's body: dust trickles off its back and it stops its idle to lift its head (a burrower) or rattle its perch (a spitter), a sign its idle never shows | A low shifting or breathing sound from the creature, positional, looping while the step holds |
| Stir step 2 (alert ≥ 4.8) | Magenta eye points open on the creature, slow pulse (≤ 2 per second) | The sound rises and sharpens; a short warning rattle, then the sharper loop |
| Falling back below a step (below 2.7 or 4.5) | The cue fades over about a second | The sound settles |
| Woke | Creature AI's wake animation and magenta at full | Creature AI's notice sound (CD note: a sound plays when a creature notices the player) |

Cues play on the creature's body, where the player can look, not at the den
anchor; the den only decides what it hears (R12). They are positional so the
player knows which creature. The stir sounds are audible to at least
`hear_radius` and are not muffled by rock, so a creature that can hear the
drill can be heard back; they loop while the step holds, so a player who
missed the crossing can still find them, and step 2's loop is not dropped for
the drill sound (voice priority is Audio's). Nothing here is drawn on the HUD
unless Open Questions 1 brings a meter back.

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:perception` to produce per-asset
> visual descriptions, dimensions, and generation prompts from this section.

## Game Feel

- **Cause and effect in one beat.** A stir cue starts in the first frame the
  client receives the new `stir_step`; a piece breaking that crosses step 2
  shows the eyes with the break, and R6's cap means a break never jumps past
  the eyes to a wake.
- **Learnable.** Fixed rules, no randomness: the same seam and the same den give
  the same count every run (F5), so experienced players can price a seam.
- **Backing off works.** From just under the threshold (5.9), 3.5 s of
  silence clears cue 2 (below 4.5) and 8 s clears cue 1 (below 2.7) (decay 0.4
  per second). A player who stops at cue 2 and waits can see the den calm.
- **Budget.** At most 26 sleeping creatures, a few noises per tick, and sight
  rays only for creatures with a player inside `see_m`, every 3 ticks, plus
  awake creatures' cached `CanSee`: under 0.1 ms per tick on the host.

## UI Requirements

None on the HUD in the MVP: alert is shown in the world and in sound (R8,
Visual/Audio). If the first Milestone B playtest finds stirs unreadable, Run
HUD gets an edge chevron per creature at stir step 2, by shape and pulse (not
the highest stir alone, which cannot say which den; Open Questions, 1). Accessibility: in the MVP the cues are
paired sound and sight only where the creature is in view. A player who cannot
see the creature still hears it (through rock, to `hear_radius`); a player who
cannot hear has only the dust and eye points, which are often off-screen or
behind rock while they face a seam. Captions for the stir sounds and stronger
outlines arrive with Accessibility & Options in Alpha
([accessibility-and-options.md](accessibility-and-options.md)); until then
this gap is known and accepted (Open Questions, 8).

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Owner of the noise values | [game-data-and-tuning.md](game-data-and-tuning.md) | R4, prototype values table | R5, Tuning Knobs |
| Tick, `IWorldQuery` on the host | [session-and-authority.md](session-and-authority.md) | R6, Interactions | R3, R10 |
| Sprinting flag, position | [player-controller.md](player-controller.md) | R4, Interactions | R1 |
| Carrying is silent | [pack.md](pack.md) | Visual/Audio | R1 |
| `Emit` callers: drilling a seam or a creature, breaks | [mining.md](mining.md) | R3, R4 | R1, R11 |
| Roaming asleep (stops at the first stir), facings, `Slept`, the spitter's own line of fire (not `CanSee`) | [creature-ai.md](creature-ai.md) | R1, R2, R5, R6 | R2, R4, R9, R12 |
| Captions and outlines (Alpha) | [accessibility-and-options.md](accessibility-and-options.md) | R4, R5 | UI Requirements |
| `IsSafe`, dens, F5 coverage | [asteroid-world.md](asteroid-world.md) | R4, R5, F5 | R7, F5 |
| `toughness` | [ore-and-item-economy.md](ore-and-item-economy.md) | R2 | F5 |
| Drill power; Open Question 8 (louder better drill: decided no, 2026-11-30) | [tools-and-gear.md](tools-and-gear.md) | R1, Open Questions | F5 |
| Prototype noise model; retest's aggro request | [REPORT.md](../../prototypes/star-haul/REPORT.md) | Tension Retest | Overview, R4 |
| "Every seam is a small bet" | [game-concept.md](game-concept.md) | Core Loop | Overview |
| Magenta, creature tells | [art bible](../art/art-bible.md) | Sections 4, 6 | Visual/Audio |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`; revised after the
2026-11-29 design review). Logic criteria use a test world with injected
positions (held fixed unless stated), a fake `IWorldQuery` and 30 ticks per
second; tick 1 is the first simulated tick, and every sight check due on tick
1 runs on tick 1. Float results carry a tolerance of ±0.001; tick results ±1
tick where a value lands exactly on a threshold. Noise is raised through
`Emit` directly (Mining is not needed).

1. **GIVEN** F1 called for a break (1.6) at 13 m from a den anchor, **THEN**
   it returns 1.120; at 25.9 m, 0.644; at 26.0 m, exactly 0. *(Logic)*
2. **GIVEN** a calm creature and two break emits in one tick 10 m from its den
   anchor, **THEN** alert after the tick is 2 × 1.2308 − 0.4/30 = 2.448.
   *(Logic)*
3. **GIVEN** a burrower (eye 0.8 m) and a player's chest 7 m away at dot 0.5
   with a clear ray, **THEN** seen; the same with the ray blocked, not seen;
   3 m behind it with a clear ray, seen; 3 m behind with the ray blocked, not
   seen; 8 m behind, not seen; dot exactly 0.3 at 7 m, seen; exactly 10.0 m in
   front, not seen; a creature standing on the ray does not block it.
   *(Logic)*
4. **GIVEN** a player 8 m in front of a burrower (dot 1, clear ray, outside
   `aggro_m` of its den), silent, alert 0, **THEN** Woke on tick 70, cause
   sight, naming that player. *(Logic)*
5. **GIVEN** a player whose feet are 5.9 m from a sleeping burrower's den
   anchor, in three cases (in front, behind, behind rock with the fake ray
   blocked), **THEN** exactly one Woke that tick, cause aggro, naming that
   player; at 6.0 m, no Woke. *(Logic)*
6. **GIVEN** a spitter (`see_m` 0, `aggro_m` 11), **THEN** a player held 12 m
   from its perch, in front, for 10 s, silent, gives alert 0 and no Woke; at
   10.9 m, Woke that tick, cause aggro; at 11.0 m, none; at 10.9 m behind rock
   with the fake ray blocked, no Woke for 10 s, and Woke, cause aggro, on the
   first check after the ray is cleared. *(Logic)*
7. **GIVEN** alert injected at 5.9 with `stir_step` 2 and no player in range,
   **THEN** one Stirred (step 2, down) on tick 105 (alert below 4.5), one
   Stirred (step 1, down) on tick 240 (below 2.7), alert 0 from tick 443 and
   still 0 on tick 600, and no other events. *(Logic)*
8. **GIVEN** continuous drilling (`t_piece` injected at 3.5 s, no gap between
   pieces) of a seam 15 m from a calm den anchor, player outside `see_m` and
   `aggro_m`, **THEN** Stirred step 1 at piece 2's break (alert 3.87),
   Stirred step 2 at piece 3's break with alert capped at 5.7, and Woke 1.2 s
   (±1 tick) into piece 4, cause noise; at 25 m, step 1 at piece 4's break,
   step 2 at piece 7's break, Woke on piece 8's break tick. The creature's
   roaming (Creature AI R2) does not change either result. *(Logic)*
9. **GIVEN** the F5 check run on tuning load and in CI, **THEN** it prints the
   table from live data and the 13 m tier-2 basic-drill value (2.76) passes
   `pieces_min` 2; with `wake_noise` 4 in a test set the value is 1.84 and the
   check reports FAIL. *(Logic)*
10. **GIVEN** a burrower whose den anchor is 5 m outside the safe-ground edge,
    facing a player who stands 5 m from it on safe ground, clear ray, sprinting
    and drilling a Landing seam for 10 s, **THEN** alert stays 0, no Stirred,
    no Woke and no ray is cast; one step off safe ground (now inside
    `aggro_m`), Woke cause aggro. A drill emit whose position is on safe
    ground, from a player just outside it, is also dropped. *(Logic)*
11. **GIVEN** alert 1.0 and a player held 11 m from a den anchor with the
    sprinting flag on for 30 ticks, **THEN** alert is 1.140; at 12 m, 0.600
    (decay only). *(Logic)*
12. **GIVEN** a creature driven up through alert 3 and 4.8 and back down below
    4.5 and 2.7, **THEN** exactly four Stirred events, in the order step 1 up,
    step 2 up, step 2 down, step 1 down; hovering between 2.95 and 3.05 for 30
    ticks after step 1 is up raises none; a single tick from 2.9 to 5.0 raises
    two, step 1 then step 2. *(Logic)*
13. **GIVEN** alert 4.6 (below step 2) and a break emitted at the den anchor,
    **THEN** alert is 5.700, `stir_step` 2 and no Woke that tick; drilling at
    the anchor from the next tick (net 0.02 per tick) wakes it on the 15th
    tick, uncapped.
    *(Logic)*
14. **GIVEN** an awake burrower, **THEN** `CanSee(creature, player, 10)` gives
    true at 7 m (dot 0.5, clear), false with the ray blocked, true 8 m behind
    with a clear ray (no cone), false at 12 m; for an awake creature with
    `see_m` 0, `CanSee(creature, player, 30)` is true at 20 m with a clear ray
    (the range is the caller's; the spitter itself throws on Creature AI's line
    of fire, R9); no alert
    is tracked and no Stirred is raised for an awake creature. *(Logic)*
15. **GIVEN** a player seen at 7 m who then steps behind a boulder, **THEN**
    alert stops rising by the next sight check (at most 2 ticks, 0.2 extra);
    a player who walks out to 11 m makes `seen` 0 that tick and no further ray
    is cast. *(Logic)*
16. **GIVEN** a creature put back to sleep with `Slept`, **THEN** its alert,
    `seen` and named-player totals are 0 from the next tick; with the player
    still inside `aggro_m` of its den, it wakes again on that tick, cause
    aggro. *(Logic)*
17. **GIVEN** aggro and the threshold reached in the same tick, **THEN** one
    Woke, cause aggro; **GIVEN** alert 5.99 and a break at 10 m, **THEN** Woke
    that tick, cause noise. *(Logic)*
18. **GIVEN** a creature with `hears` false, **THEN** noise next to its den
    adds nothing; **GIVEN** tuning with `stir_step_2` 0.55 and
    `stir_step_1` 0.5 (bands overlap with hysteresis 0.05), **THEN** validation
    refuses it; a definition with `hears` false, `see_m` 0 and `aggro_m` 0
    raises a warning. *(Logic)*
19. **GIVEN** the same scripted 600-tick input run twice, **THEN** the Woke log
    (tick, creature, cause, player) and every creature's alert match exactly;
    AC4 repeated at 20 and 60 ticks per second wakes within one tick of 2.31 s.
    *(Logic)*
20. **GIVEN** two dens in the asteroid scene, only one driven to stir step 1
    and then 2, **WHEN** captured and recorded, **THEN** only that creature
    shows the step-1 dust and head-lift and the shifting loop, and at step 2
    the pulsing magenta eye points (≤ 2 pulses per second, counted over 60
    frames) and the sharper loop; the sound pans with the listener turned 90°
    left and right; each cue fades within about a second after the fall back.
    Evidence: a retained screenshot per step and an audio clip in
    `production/qa/evidence/`, with lead sign-off. *(Visual + Audio)*
21. **GIVEN** a release IL2CPP build on the reference machine (ADR-0007) at 30 ticks per
    second, 26 sleeping creatures all with a player inside `see_m`, and a
    player sprinting while drilling, **WHEN** profiled with a
    `Perception.Tick` marker over 1800 ticks, **THEN** the 95th percentile is
    under 0.1 ms per tick on the host. *(Performance)*

**Playtest question:** after a few runs, can a player say roughly how many
pieces a seam near a den will give before it wakes?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Without the prototype's "something stirs" meter, are the world and sound cues enough? Pass bar: in at least 80% of step-2 events, players turn to the right creature within 2 s and stop before it wakes. If not, Run HUD adds a small indicator: an edge chevron per creature at step 2, by shape and pulse (as Run HUD's other edge markers), not the highest stir alone, which cannot say which den. Run the playtest before the art spend on the cues. | game-designer, Run HUD (24) | First Milestone B playtest |
| 2 | Should the better drill be louder per second (Tools & Gear OQ8)? F5 shows it is quieter per piece. **Decided 2026-11-30 by the designer: no; every drill makes the same `drill_noise` (R1), and drilling a creature makes the usual drill noise and no extra (Mining R3).** | Tools & Gear, Mining | Done |
| 3 | Asteroid World should keep seams and recovery points outside `aggro_m` of every den anchor (plus a margin) and dens away from thin walls by walkable ground, and validate it. **Answered 2026-11-29: Asteroid World R4 (seams outside each den's `aggro_m` + `den_aggro_margin_m`, measured from the den anchor) and R7 (recovery points outside den aggro).** | Asteroid World (16) | Done |
| 4 | **Decided 2026-12-01 by the designer (ADR-0011 D1, its choices confirmed): the run scene's physics and navigation are loaded on the host for the whole run.** Sight needs rays on the host: the asteroid scene's physics on the host (`IWorldQuery`, ADR-0001) is assumed loaded during a run; confirm with the navigation question in Asteroid World's Open Questions 1. | technical-director | Done |
| 5 | Per-creature wake thresholds or hearing radii (a light sleeper) are out of the MVP; the `senses` block can take them later. | Creature AI (20) | After the MVP |
| 6 | Co-op: whose noise woke it decides whom it chases (Creature AI); R6 now names a player by rule, but the co-op behaviour is not designed. | Creature AI, Co-op Sessions | Tier 2a |
| 7 | The spitter's `aggro_m` (11 m) ignores rock, so it can wake from behind a wall with no sight (Creature AI accepts this: it wakes but does not lob until `CanSee`). Should a spitter's aggro need a clear ray, or show cue 2 when a player enters `aggro_m` + 3 m? **Decided 2026-11-30 by the designer: a clear ray; a spitter never wakes through rock (R4).** | Creature AI (20), game-designer | Done |
| 8 | Accessibility in the MVP: a player who cannot hear has only off-screen visuals for stirs until Accessibility & Options' captions (Alpha). Move stir-step captions into the MVP? (A scope change; not taken.) **Decided 2026-11-30 by the designer: not in the MVP; stir captions stay in Alpha with Accessibility & Options.** | producer, Accessibility & Options | Done |
| 9 | Drill, wait, drill: decay clears any piece outside `aggro_m` in seconds, so pausing between pieces may always be best, costing only oxygen and time. Add an F6 check (wait time per seam as a share of the oxygen budget); lower `noise_decay` or add a short quiet delay before decay only if waiting proves dominant in play. | game-designer, systems-designer | Deferred (decided 2026-11-30): playtest |
| 10 | Should a creature stop roaming once its `stir_step` is 1 or more, so a stirring creature holds still where the player can watch it? **Decided 2026-11-30 by the designer: yes (Creature AI R2).** | Creature AI (20) | Done |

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

### Decisions taken in the design review (2026-11-29, autonomous mode, recommended options)

1. **Hearing and aggro are measured from the den anchor; sight from the
   creature's eye** (creative-director's pick over pinning creatures to the
   den). F5 stays exact and the aggro circle stays on the den. *Major.*
2. **Cue 2 means "stop now"**: tuning kept, rationale and fantasy reworded,
   and a tick that starts below step 2 is capped at `skip_cap` (0.95) so a
   close break never skips the eyes. *Major.*
3. Awake `CanSee` takes a range from Creature AI and uses the ray only.
4. Sight checks in whole ticks from the tick a player enters `see_m`; `seen`
   is 0 when no player is inside `see_m`.
5. `Emit(kind, position, player)`, queued; tick order Mining, Perception,
   Creature AI; R7 drops an emit when the player or the noise is on safe
   ground.
6. Steps cross up at ≥ and down below the step minus `stir_hysteresis` (0.05).
7. `stir_step` is published host state for clients; Stirred stays a host
   event.
8. The accessibility claim reworded; captions stay in Alpha (moving them is a
   scope change, Open Questions 8).
9. Drill-wait-drill left as Open Question 9, not a rule change.

### Decisions by the designer (2026-11-30, Milestone B reviews)

1. **The spitter throws on Creature AI's own line-of-fire check** (its R6),
   not `CanSee` (R9).
2. **A spitter's 11 m aggro needs a clear line to the player**, so it never
   wakes through rock (R4; Open Questions, 7).
3. **Stir captions are not in the MVP**; they stay in Alpha (Open Questions,
   8).
4. **A creature stops roaming at its first stir** (Creature AI R2; Open
   Questions, 10).
5. **The better drill is not louder, and drilling a creature makes no extra
   noise** (R1's table; Open Questions, 2).
6. Whether drill, wait, drill dominates is deferred to the playtest (Open
   Questions, 9).
