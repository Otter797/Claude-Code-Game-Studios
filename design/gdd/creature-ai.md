# Creature AI

> **Status**: In Review
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-29 (first design review, NEEDS REVISION, revisions applied: bite lunge, 0.8 s wind-up and 0.4 s stun, spitter line of fire, movement model, stun from every awake state, hunters held to F1; earlier the same day: later-tier additions requested by Melee Combat & Bosses, Stealth & Guard AI)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 1 (The haul is the heartbeat), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: every attack has a held wind-up or a marked landing ring (R4, R6), creatures idle and alert visibly (R2, R3), and CI checks keep kills from being fast and globs dodgeable (F1, F4). Pillar 1 by the speed bracket that lets an empty pack escape and a full one not (F2, with Pack), so the haul is what the chase costs. Pillar 3 by bites that can end a run, with no weapon and only a noisy stun (R7). Concept respected: no weapons in the MVP. Looked hardest for a cheap death: none in the den creatures; hunter scaling at tier 5 would create one, flagged to Hunter Escalation (Open Questions, 1).

## Summary

Creature AI is what the asteroid's creatures do: burrowers that roam near
their dens, chase a player they notice, wind up visibly and bite; spitters
that lob a glob at where the player stands, with its landing spot marked; and
hunters, burrowers that never give up. The player's only counter is to drill a
creature to stun it, which costs noise. Every attack has a held tell, and CI
checks keep a single creature from killing in under 6 s, keep the burrower
between a walk and a sprint, and keep every glob dodgeable even with a full
pack.

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Perception, Health & Damage, Asteroid World, Player Controller`

## Overview

Creature AI is what the asteroid's creatures do. The MVP has two kinds, from
the browser prototype that passed the tension retest: the **burrower**, which
roams near its den, chases a player it notices, rears up and bites; and the
**spitter**, which sits on a perch and lobs a glob at where the player stands.
Hunters (Hunter Escalation) are burrowers that rise already hunting and never
give up. The player has no weapon (concept: "There are no weapons"); the only
way to fight back is to drill a creature to stun it, which also makes noise.

This system owns the `creature` definitions (their stats and the values of
Perception's `senses` block), each creature's states and how it moves, attacks,
gives up and goes back to sleep, and the tells that make every attack readable
(Pillar 2: a wind-up held long enough to see, a marked landing spot for every
glob). Perception decides when a sleeping creature wakes; Health & Damage
applies the hits; Asteroid World says where dens are and where creatures may
not go; Hunter Escalation decides when hunters rise and how much stronger each
tier is.

Creatures are why "one more seam" is a bet: every piece is noise, a woken
burrower is faster than a walk and slower than a sprint, and a full pack makes
the sprint too slow to escape (Player Controller's escape targets).

## Player Fantasy

**Something lives here, and you can read it.** A burrower roots around its
den, shifts when the drill gets loud, and then it is up: it turns, the magenta
points flare, it comes. The player sprints. With a light pack they pull away;
with a full one they hear it closing, wait for it to rear back, and drill it in
the face, half a second of loud work, and it reels, stunned, while they run.

*Pillar 2*: "a careful player could always have seen it coming." Every attack
has a held wind-up or a marked landing spot; creatures idle visibly, alert
visibly and attack visibly.
*Pillar 1*: creatures put a price on the pack: the heavier it is, the less
the sprint saves you.
*Pillar 3*: they bite hard enough that a run can end, and nothing softens it.

Specialist lens (creative direction, in-session; framing **Direct**). Three
framings were weighed:

1. **"Something lives here, and you can read it"** (chosen). Asks: idle,
   alert and wind-up poses (art bible, Section 5); one way to fight back that
   costs noise.
2. **"Predators that stalk"**: creatures that hunt the player across the map.
   Rejected for den creatures: that is the hunters' job (Hunter Escalation);
   den creatures stay local so dens can be scouted.
3. **"Pests to clear"**: creatures you kill to make the rock safe. Rejected:
   no weapons in the MVP, and clearing would remove the bet.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Gameplay; *AI, pathfinding, behavior* row (game-designer primary,
ai-programmer and systems-designer supporting), united with the *Combat,
damage, health* row's art-director for the attack tells, since creatures are
the game's only attackers.

- **game-designer.** Den creatures are local and learnable; hunters are the
  roaming pressure. The drill stun is the one counter and must cost something
  (noise, standing close). Warns: a creature that can be stunned forever
  becomes a toy; give it a limit.
- **ai-programmer.** Simple state machines, deterministic except where a seeded
  run generator picks a roam point; movement on baked navigation (Asteroid
  World, Open Questions 1); one chase target; budgets for 26 creatures.
  Warns: chasing to the safe edge and waiting there must not jam paths.
- **systems-designer.** Speeds must meet Player Controller's escape targets;
  bites must meet Health & Damage's one-hit cap; a glob must be dodgeable by a
  full-pack walk (F4).
- **art-director.** Idle, alerted and wind-up poses; magenta glow points;
  spikes on the part that hurts; one value step from the rock (art bible,
  Section 5); never still statues.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) den creatures chase until a timer and leash (prototype) or until
they lose sight: **timer and leash** (chosen; simpler to learn; losing sight
does not shorten the chase, review 2026-11-29); (b) the spitter stunnable or
not: **stunnable, no flee** (chosen; one rule for the drill); (c) a ground
marker for a glob's landing spot or none: **marked** (chosen; Pillar 2); (d)
roaming random or scripted: **seeded random within the den's roam circle**
(chosen; looks alive, still reproducible).

**R1. Creature definitions.** Each kind is a `creature` definition (Game Data
& Tuning, R2; owned here) with movement, attack and stun fields plus
Perception's `senses` block (Perception, R5; values set here). MVP values are
the prototype's (`prototypes/star-haul/config.js`), provisional, except the
bite's `windup_s` (0.8, was 0.55), `lunge_m` (new) and `stun_drill_s` (0.4, was
0.45), changed by the 2026-11-29 review so that a moving player can be bitten
(F5) and a player who waits for the wind-up can still stun (F3):

| Field | `creature.burrower` | `creature.spitter` |
|---|---|---|
| `move_speed_mps` (chasing) | 4.4 | 0 (rooted) |
| `roam_speed_mps` / `roam_m` | 1.3 / 9 | 0 / 0 |
| `attack` | bite: `reach_m` 2.3, `windup_s` 0.8, `lunge_m` 2.8, `cooldown_s` 1.5, `damage_hp` 22 | glob: `range_m` 30, `interval_s` 2.8, `flight_s` 1.7, `splash_m` 3.0, `damage_hp` 18 |
| `chase_time_s` / `leash_m` | 16 / 55 | — (awake rules in R6) |
| `stun_drill_s` / `stun_s` / `stuns_to_flee` | 0.4 / 2.6 / 2 | 0.4 / 2.6 / — (never flees) |
| `body_radius_m` / `body_height_m` | 0.6 / 1.0 | 0.7 / 1.2 |
| `senses`: `hears`, `see_m`, `sight_cone_cos`, `aggro_m` | true, 10, 0.3, 6 | true, 0, —, 11 |

Creature names are provisional (writer). A third kind is a new definition,
not new code, as long as it uses these behaviours. Every creature's collider
(`body_height_m`) is taller than Player Controller's `step_offset` (0.45 m), so
the player can never step up onto a creature; a validation check refuses a
definition whose collider height is 0.45 m or less. The spitter's `see_m` 0
means it never wakes by sight (Perception R3); whether it can throw is its own
line-of-fire check (R6), not Perception's `CanSee`.

**R2. Asleep: idle near the den.** A sleeping creature is never a statue (art
bible, Section 5). A burrower roams: it picks a point within `roam_m` of its
den on walkable navigation outside safe ground, walks there at `roam_speed_mps`,
waits 3 to 8 s, and picks again; points come from the run's seeded generator
(Run Flow; one stream per den, R11), so a run is reproducible. A spitter
shifts on its perch. While asleep, Perception tracks its alert; when
Perception raises Stirred (its R8) the creature plays that stir step's cue
(Visual/Audio); at its threshold or under aggro, Perception raises Woke
(Perception, R6).

**R3. Waking.** On Woke the creature turns to the player Perception named,
plays its notice pose and sound (CD note: "a sound plays when a creature
notices the player"), and its magenta points go to full. A burrower then
chases; a spitter starts lobbing.

**R4. Burrower: chase and bite.** Chasing, it moves along navigation towards
its target at `move_speed_mps`. When the target is within `reach_m` and its
cooldown is over, it stops and **winds up** for `windup_s` (rears back, spikes
up, a rising sound: a held tell); it does not move or turn during the
wind-up. At the end of the wind-up it **lunges** up to `lunge_m` (2.8 m)
straight towards the target's position at that moment, within that tick,
stopping early at touching distance (bodies blocking, R8), at the safe-ground
edge or at rock. Then, if the target is within `reach_m` + `bite_grace_m`
(0.5 m), it bites: Health & Damage's `Damage(target, damage_hp, bite)` with its
position; either way it starts its cooldown and resumes chasing. Backing off
during the wind-up dodges only if the player covers more than
`lunge_m` + `bite_grace_m` (3.3 m) in `windup_s`, i.e. moves faster than
4.1 m/s: an empty-pack sprint does; a walk, or a sprint with the pack more
than two-thirds full (Pack's `full_pack_slow` 0.5), does not (F5). The answers to a wind-up are the drill (R7) or a lighter pack.

**R5. Burrower: giving up.** A den burrower stops chasing and **returns** to
its den when any of these holds: it has chased for `chase_time_s` (16 s); it is
more than `leash_m` (55 m) from its den; its target reaches safe ground; its
target dies or leaves the run. The chase timer counts from Noticing's end and
keeps running through wind-ups and stuns. It walks back at `move_speed_mps`,
and on reaching its den (within 1 m of the den position) goes back to sleep
(Perception resets its alert). While it
returns it ignores the player, so the give-up is visible; once asleep,
Perception can wake it again (a player standing inside its `aggro_m` at the
den wakes it at once, Perception R4).

**R6. Spitter: lob.** Awake, a spitter turns to its target. It has **line of
fire** when the target is within `range_m` and one ray on the host from the
spitter's sac to the target's chest through `IWorldQuery` is unblocked by rock,
boulders or terrain (the same ray test Perception uses, R3, without its range
or cone; Perception's `CanSee` is not used, since the spitter's `see_m` is 0).
It throws its first glob as Lobbing starts if it has line of fire, and then
each time `interval_s` has passed since its last throw and it has line of fire
(a throw that is due waits for line of fire). It lobs a glob at the target's
position at that moment: the glob flies
for `flight_s` on a high arc, and a magenta ring marks the landing spot on the
ground from the moment it is thrown (Pillar 2). On landing, every player within
`splash_m` of the spot takes `Damage(damage_hp, splash)`. A glob is aimed at
where the player was, not where they will be; moving off the ring is the dodge
(F4). The spitter goes back to sleep when its target is beyond `range_m`, on
safe ground, dead or gone, or after `lost_fire_s` (6 s) without line of fire
(a player hiding behind rock in range), so no spitter stays awake forever.

**R7. Stunning by drilling.** Drilling a creature (Mining's beam on a
creature's body within Mining's range; Mining sends the contact time, its R2)
for `stun_drill_s` (0.4 s) of continuous contact **stuns** it for `stun_s`
(2.6 s): it stops, reels, and cannot move or attack; a wind-up in progress is
cancelled. `windup_s` is at least `stun_drill_s` + `stun_margin_s` (F3), so a
player who sees the wind-up start, reacts and drills stops the bite (0.8 ≥
0.4 + 0.25). Drilling makes Mining's drill noise as usual.

A creature can be stunned in **Noticing, Chasing, Winding up, Returning** and
**Lobbing**; after the stun it goes back to Chasing (burrower), Lobbing
(spitter) or Returning (if it was returning). It cannot be stunned while
**Rising** (it is in the rock; contact is ignored) or **Gone**. It cannot be
drilled asleep: every creature's `aggro_m` exceeds the drill's horizontal
reach (load check, Tuning Knobs), so any player close enough to drill has
already woken it.

A den burrower stunned `stuns_to_flee` (2) times in one waking returns to its
den when the second stun ends; stuns while Returning do not count. A spitter
never flees. A hunter goes **Gone** (burrows away) when the stun that brings it
to Hunter Escalation's limit ends (`stuns_to_flee` + its scaled level: 3, 4 or
5; Hunter Escalation R6). Drilling a stunned creature does not extend or
restart the stun, and contact time does not build up during a stun.

**R8. Where creatures may go.** Creatures move only on baked navigation for
the asteroid and never enter safe ground (Asteroid World's `IsSafe`, R5): safe
ground is baked as a non-walkable navigation area, so a chase path stops at its
edge. **Movement model:** each tick a creature steps along a path computed on
the navigation data, moved kinematically by the Simulation; no navigation
agent moves it outside the tick. A path is recomputed at most every
`repath_interval_s` (0.25 s, staggered by creature id) or when its target has
moved more than `repath_move_m` (1 m). Creatures block players and each other
like walls (Player Controller); nothing pushes anything: a step that would
overlap another creature or a player is shortened to touching, and the
creature stepped later in id order waits. A creature never leaves the
asteroid's bounds. Distances in these rules (`reach_m`, `range_m`, leash) are
horizontal, from the creature's position to the player's.

**R9. Hunters.** Hunter Escalation raises a hunter (a burrower definition with
its threat level and scaled level) at a point it chooses; it **rises** for
`rise_s` (Hunter Escalation's warning time) and then chases with R4's
behaviour, at Hunter Escalation's scaled speed and bite, and **never gives up**
(R5's timer and leash do not apply; it waits at the safe edge if its target is
safe, at the nearest edge point offset by its creature id so waiting hunters
do not stack, and leaves when the run ends). Its scaled bite is held to F1 like
any creature's. Its tells are the burrower's plus Hunter Escalation's spine and
size per threat level (art bible, Section 5).

**R10. Targets.** A creature has one target: the player Perception named on
waking (in solo, the player). In co-op (later) a creature keeps its target
until it gives up; switching targets is not designed (Open Questions, 4).

**R11. Determinism and authority.** Creature AI runs in the Simulation on the
host (ADR-0001), in Session & Authority's tick, after Mining (drill contact
time) and Perception (Woke, `CanSee`); a Woke raised this tick is acted on this
tick. Creatures are stepped in creature-id order. Its only randomness is roam
points and the 3 to 8 s waits, drawn from **one stream per den** seeded from
the run's seed and the den id (Run Flow), so one den's retries never shift
another's draws. Creature positions, facings and states reach clients as
published state; poses and sounds are Presentation.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Health and death (Tier 3; Melee Combat & Bosses R6).** A creature
  definition may carry `health` (hp). A creature with `health` takes strikes
  (Melee Combat & Bosses) and is **Dead** at 0: a short collapse, then removed;
  it never respawns during the run and drops nothing. Creatures without
  `health` (the burrower and spitter) are unchanged: strikes do not affect them.
- **Planet kinds.** `creature.brute` (health 90; swing reach 2.6 m, wind-up
  0.7 s, cooldown 1.8 s, 25 hp, blockable; 4.0 m/s; chase 20 s, leash 60 m;
  sees 12 m, cone 0.3, aggro 5 m) and `creature.skitter` (health 30; lunge
  reach 3.0 m, wind-up 0.6 s, cooldown 1.6 s, 12 hp; 5.0 m/s; roams in packs of
  3; chase 12 s, leash 40 m; sees 8 m, cone 0.0, aggro 4 m). Both use R2 to R5
  and R7 unchanged, and both pass F1 (brute 8.2 s) and F2 (3.8 < 4.0 and 5.0 <
  6.2). Wind-ups also glow on the attacking limb.
- **Wardens are not this system's creatures (Tier 2b).** They are `creature.guard.*`
  definitions (Game Data & Tuning, R2), but Stealth & Guard AI owns them and
  the guard fields it adds; it reuses this system's navigation, the telegraphed ranged attack and
  its dodge check (F4), the speed bracket (F2: warden chase 4.4 m/s) and F1.

### States and Transitions

**Burrower** (den and hunter):

| State | Does | Ends when |
|---|---|---|
| **Asleep** | Roams near the den (R2); Perception tracks alert | Woke |
| **Noticing** | Turns, notice pose and sound, `notice_s` (0.4 s) | Time passes |
| **Chasing** | Moves to target | Target in reach and cooldown over → Winding up; give-up rule (R5, not hunters) → Returning |
| **Winding up** | Holds the rear-back pose, `windup_s` | Bite resolved → Chasing (cooldown starts); stunned → Stunned |
| **Stunned** | Reels, still, `stun_s` | Time passes → Chasing, or Returning after `stuns_to_flee` (den) or Gone (hunter at its limit) |
| **Returning** | Walks to its den, ignoring the player | At the den → Asleep |
| **Rising** (hunter only) | Climbs out of the rock, `rise_s` | Time passes → Chasing |
| **Gone** (hunter only) | Burrows away and is removed | — |

**Spitter:**

| State | Does | Ends when |
|---|---|---|
| **Asleep** | Shifts on its perch | Woke (aggro or noise) |
| **Noticing** | Turns, notice sound, 0.4 s | → Lobbing |
| **Lobbing** | Throws a glob every `interval_s` when the target is in range and seen | Target beyond range, safe, dead or gone → Asleep; stunned → Stunned |
| **Stunned** | Still, `stun_s` | → Lobbing (or Asleep if the target left meanwhile) |

A glob in the air is independent of its spitter: stunning the spitter does not
cancel a glob already thrown.

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Session & Authority (2) | In | Tick (after Perception), host authority, the world query for navigation | Session & Authority |
| Game Data & Tuning (1) | In | `creature` definitions (owned here), `tuning.creature_ai` | GDT owns the format |
| Perception (18) | Both | In: Woke (target, cause), stir, `CanSee`. Out: positions, facings, sleep or awake, `senses` values, back-to-sleep resets | Perception owns alert and senses' meaning |
| Health & Damage (17) | Out (calls) | `Damage` for bites and splashes with the source position; reads `IsDead` | Health & Damage applies |
| Asteroid World (16) | In | Dens (id, creature, position), `IsSafe`, navigation data, bounds | Asteroid World places dens |
| Player Controller (6) | In | Player positions; creatures block like walls | Player Controller |
| Mining (21) | In | Drill contact on a creature (continuous time), to stun | Mining owns the beam and its noise |
| Tools & Gear (9) | Out | Every attack's `windup_s`, read by its swap check (its F4: a swap is shorter than the smallest wind-up) | This system owns the values |
| Hunter Escalation (23) | In | Raise a hunter (where, tier, scaled speed and bite, flee limit) | Hunter Escalation owns when and how strong |
| Run Flow (22) | In | Run start (spawn every den creature asleep at its den), the run's seed, run end (remove all) | Run Flow |
| Run HUD (24) | None directly | (Damage cues come through Health & Damage) | — |
| Visual Feedback & Lighting (25), Audio (26) | Out | States, wind-ups, glob throws and landing spots, stuns | Presentation |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable run at its minimum, maximum and 0. Values are the
prototype's (R1), provisional. These are **design checks** run by CI on the
creature definitions together with other systems' values; the creatures'
behaviour itself is the state machines above. One negative loop, intended:
stunning sends a den burrower home, so a careful player can calm a fight.

### F1. Time to kill (one burrower)

The time_to_kill formula is defined as:

`t_kill = windup_s + (ceil(max_health / damage_hp) − 1) × (windup_s + cooldown_s)`; the check requires `t_kill ≥ time_to_kill_min_s`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| windup_s | float, `s` | 0.2 to 1.5 | data file (creature: 0.55) | Held tell before a bite |
| cooldown_s | float, `s` | 0.5 to 4 | data file (creature: 1.5) | Gap after a bite |
| damage_hp | int, `hp` | 1 to 50 | data file (creature: 22) | Bite damage (Health & Damage's cap: at most 50) |
| max_health | int, `hp` | 20 to 300 | data file (Health & Damage: 100) | Full health |
| time_to_kill_min_s | float, `s` | 3 to 20 | data file (`tuning.creature_ai`: 6) | Shortest time one creature may take to kill a full-health player who stands still |
| t_kill | float, `s` | calculated | calculated | Time from first wind-up to death |

**Output Range:** 0.55 + 4 × 2.05 = **8.75 s** (5 bites) for a burrower; for
a spitter, `damage_hp` 18 every `interval_s` 2.8 s if every glob hits: 5 × 2.8
= 14 s after the first landing. Both pass 6 s. A `damage_hp` of 50 (the cap)
gives 0.55 + 2.05 = 2.6 s and fails: a creature at the cap needs a longer
cooldown. Two creatures together roughly halve it; that is the cost of waking
two dens.
**Example:** a new creature with a 30 hp bite, 0.5 s wind-up, 1.0 s cooldown:
0.5 + 3 × 1.5 = 5.0 s: fails.

### F2. The speed bracket

The speed_bracket formula is defined as:

`walk_speed < move_speed_mps < sprint_speed` for every den creature that chases; for hunters, `move_speed_mps × (1 + speed_step × tier) < sprint_speed` at every tier Hunter Escalation can raise

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| move_speed_mps | float, `m_per_s` | 1 to 10 | data file (burrower 4.4) | Chase speed |
| walk_speed, sprint_speed | float, `m_per_s` | 2 to 12 | data file (Player Controller: 3.8, 6.2) | Player speeds |
| speed_step | float, `share` | 0 to 0.5 | data file (Hunter Escalation; prototype 0.1) | Speed added per hunter tier |
| tier | int, `count` | 1 and up | Hunter Escalation | Hunter tier |

**Output Range:** 3.8 < 4.4 < 6.2: a walk is caught, an empty-pack sprint
escapes (Player Controller's escape targets meet the full-pack case with
Pack's `full_pack_slow`, owned there). Hunters at the prototype's step: tier 1
4.84, tier 3 5.72, tier 4 6.16, **tier 5 6.60, faster than a sprint**: nothing
could escape it. With Health & Damage's finding (a tier-5 bite breaks the
one-hit cap), Hunter Escalation must stop at tier 4 or change its steps (Open
Questions, 1).
**Example:** a burrower at 3.5 m/s fails (a walk outpaces it: no threat).

### F3. The stun window

The stun_window formula is defined as:

`t_window = (mine_range_m − reach_m) / move_speed_mps + windup_s`; the check requires `t_window ≥ stun_drill_s + stun_margin_s`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| mine_range_m | float, `m` | 2 to 8 | data file (Mining; prototype 3.6) | How far the drill reaches |
| reach_m | float, `m` | 1 to 5 | data file (creature: 2.3) | Bite reach |
| stun_drill_s | float, `s` | 0.1 to 2 | data file (creature: 0.45) | Drilling needed to stun |
| stun_margin_s | float, `s` | 0 to 1 | data file (`tuning.creature_ai`: 0.25) | Reaction slack required |
| t_window | float, `s` | calculated | calculated | Time from the creature entering drill range to its bite landing |

**Output Range:** (3.6 − 2.3) / 4.4 + 0.55 = **0.85 s**, against 0.45 + 0.25 =
0.70: passes. A player who starts drilling as the burrower enters drill range
stuns it before the bite. If Mining's range were at or below the bite reach the
first term is 0 or negative (treated as 0) and the window is the wind-up alone
(0.55 < 0.70): fails. A stunned burrower gives an empty-pack sprinter 2.6 × 6.2
= 16 m and a full-pack sprinter 2.6 × 3.1 = 8 m before it moves again.
**Example:** a hunter at 5.7 m/s: 1.3 / 5.7 + 0.55 = 0.78 s: passes.

### F4. The glob dodge

The glob_dodge formula is defined as:

`splash_m / flight_s ≤ walk_speed × (1 − full_pack_walk_slow)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| splash_m | float, `m` | 1 to 8 | data file (spitter: 3.0) | Splash radius |
| flight_s | float, `s` | 0.6 to 4 | data file (spitter: 1.7) | Time in the air |
| full_pack_walk_slow | float, `share` | 0 to 0.6 | data file (Pack: 0.3, the walk slow) | Walking speed lost with a full pack |
| walk_speed | float, `m_per_s` | 2 to 8 | data file (Player Controller: 3.8) | Walking speed |

**Output Range:** 3.0 / 1.7 = 1.76 m/s needed, 2.66 m/s available walking
with a full pack: passes. A player standing in the centre of the ring who
walks away at once escapes even fully laden; sprinting escapes easily. If Pack
raised `full_pack_walk_slow` to 0.6 (1.52 m/s) this fails; the check names
both values (Asteroid World's F1 is re-run on the same change).
**Example:** a spitter with a 5 m splash: 2.94 m/s needed: fails for a full
pack walking; it would need a longer flight (1.9 s) or a smaller splash (4.5
m at most).

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If the target reaches safe ground mid-chase**: a den burrower returns; a
  hunter stops at the safe edge and waits; a spitter goes back to sleep; a glob
  already in the air still lands where aimed (it can splash the edge of safe
  ground; Health & Damage applies and logs, its R9).
- **If the target steps out of reach during the wind-up**: no bite; cooldown
  starts anyway (R4), so baiting a wind-up buys 2 s.
- **If two burrowers wind up on the same player**: both bites land
  independently; two dens are the price of the noise.
- **If the player drills a creature for 0.4 s and stops**: no stun; contact time
  resets when contact breaks (continuous only).
- **If a stunned burrower is drilled again**: nothing more; the stun does not
  restart (R7).
- **If a den burrower is stunned twice**: after the second stun it returns to
  its den and sleeps; it can be woken again later (a third waking resets its
  stun count).
- **If a burrower's path to its target is blocked** (navigation finds no path):
  it moves to the nearest reachable point and waits; the chase timer still
  runs, so it gives up.
- **If the target dies**: every creature targeting them returns (den) or stays
  where it is (hunter) until the run ends.
- **If a creature is pushed off navigation** (physics glitch): it is placed
  back on the nearest navigation point at once.
- **If a roam point is inside safe ground or off navigation**: another is
  drawn (up to 5 tries), then it waits 0.3 s and tries again (prototype rule).
- **If a glob lands on a teammate (co-op, later)**: every player within
  `splash_m` takes damage.
- **If the player stands inside a spitter's `aggro_m` but out of its sight
  (behind rock)**: it wakes (aggro ignores rock, Perception R4) but does not
  lob until `CanSee` is true.
- **If a creature is mid-wind-up when the run ends** (extraction): the run ends;
  nothing resolves.
- **If more creatures than the budget are awake** (dens plus hunters over 26):
  Hunter Escalation stops raising hunters (its own cap); den creatures are
  fixed at 18.
- **If two creatures stand on one navigation spot**: they block each other like
  walls; local avoidance keeps them from overlapping.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Player Controller (6) | Hard | Player positions; `walk_speed`, `sprint_speed` (F2, F4) | Needs Revision |
| Health & Damage (17) | Hard | `Damage`, `IsDead`; the one-hit cap and `max_health` (F1) | Designed |
| Asteroid World (16) | Hard | Dens, `IsSafe`, navigation, bounds | Designed |
| Perception (18) | Hard | Woke, `CanSee`, the `senses` block's meaning | Designed |
| Session & Authority (2) | Hard | Tick, host authority, navigation queries | In Review |
| Game Data & Tuning (1) | Hard | `creature` kind, `tuning.creature_ai` | In Review |
| Mining (21) | Hard | Drill contact on creatures | Not Started: provisional |
| Pack (8) | Soft | `full_pack_slow` (escape checks), `full_pack_walk_slow` (F4) | In Review |
| Run Flow (22) | Soft | Run start, seed, run end | Not Started |

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs from this system |
|---|---|---|
| Hunter Escalation (23) | Hard | The burrower's behaviour for hunters; F2's speed bracket and the one-hit cap it must meet |
| Perception (18) | Hard | Creature positions, facings, states, `senses` values |
| Mining (21) | Hard | Creature bodies to drill; the stun response |
| Tools & Gear (9) | Soft | Attack `windup_s` values for its swap check (F4) |
| Visual Feedback & Lighting (25), Audio (26) | Soft | States, tells, globs |
| Stealth & Guard AI (33), Melee Combat & Bosses (34) | Soft (Full Vision) | The same state-machine pattern |

## Tuning Knobs

### This system's tuning set: `tuning.creature_ai`

| Knob | Type | Default | Min | Max | Step | Unit | Reload | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `time_to_kill_min_s` | float | 6 | 3 | 20 | 0.5 | s | build | One creature kills before the player can react | Creatures must be toothless | F1 |
| `stun_margin_s` | float | 0.25 | 0 | 1 | 0.05 | s | build | The stun needs frame-perfect timing | Fast creatures cannot be designed | F3 |
| `bite_grace_m` | float | 0.5 | 0 | 1.5 | 0.1 | m | live | Bites miss a player who barely moved | Stepping back never dodges | R4 |
| `notice_s` | float | 0.4 | 0.1 | 1.5 | 0.1 | s | live | The wake is missed | A woken creature hesitates oddly | R3 |
| `roam_wait_min_s` / `roam_wait_max_s` | float | 3 / 8 | 0.5 / 1 | 10 / 20 | 0.5 | s | live | Jittery creatures | Statue-like dens (art bible: never statues) | R2 |

### Knobs on definitions (`creature.*`)

Every field of R1's table, per kind: `move_speed_mps`, `roam_speed_mps`,
`roam_m`, the attack block, `chase_time_s`, `leash_m`, `stun_drill_s`,
`stun_s`, `stuns_to_flee`, and Perception's `senses` values. Ranges live in
`limits.creature` (Game Data & Tuning), with constraints checked at load:
`see_m ≤ leash_m`, `stun_drill_s < windup_s` (so the stun can beat the bite),
`damage_hp ≤ 50` (Health & Damage's cap). **Apply** (Game Data & Tuning R1):
every numeric field of `limits.creature` is `live`, in development builds; an
action already started keeps the values it started with (Game Data & Tuning
R12): a windup, bite, spit or stun in progress finishes on its start values,
and a chase keeps the `chase_time_s` it began with. No exception.

| Field | Too low | Too high |
|---|---|---|
| `move_speed_mps` | A walk escapes (F2 fails) | A sprint cannot escape (F2 fails) |
| `chase_time_s` | Creatures give up before they threaten | A den creature becomes a hunter |
| `windup_s` | Bites unreadable (Pillar 2) | Bites trivially dodged |
| `stun_s` | The stun is pointless | The drill becomes a weapon |
| `interval_s` (spitter) | Glob spam | Spitters stop mattering |

### Knobs owned elsewhere (pointed to)

- Noise, sight and wake values (Perception).
- Hunter tiers, speed and bite steps, rise time, flee limit (Hunter
  Escalation).
- `max_health`, the one-hit cap (Health & Damage).
- `walk_speed`, `sprint_speed` (Player Controller); `full_pack_slow` and `full_pack_walk_slow` (Pack);
  mining range (Mining).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Sections 4 and 5).

**Art bible principles that apply:** "Creatures are never still statues. Each
has idle behaviour when unaware, a distinct alerted pose, and a clear wind-up
pose before any attack, held long enough to read" (Section 5); magenta glow
points and spikes on the part that hurts; matte skin, one value step from the
rock; a standing creature findable within 2 s from 15 m; silhouette and
magenta points readable at 30 m (Section 5); threat pulses and moves, ore is
static (Section 4).

| State or event | Visual | Audio |
|---|---|---|
| Asleep | Burrower roots and wanders; spitter flexes on its perch; magenta points dim | Low snuffling or clicking, positional |
| Noticing | Turns sharply, rises, magenta points flare to full | The notice sound (CD note), distinct per kind |
| Chasing | Exaggerated, readable gait; spikes raised | Scrabbling, growing louder with distance closing |
| Winding up | Rears back, spikes forward, held for `windup_s` | A rising hiss, ending at the bite |
| Bite | Lunge | Snap (Health & Damage adds the hit sound) |
| Glob thrown | The spitter's sac pulses; a slow glob arcs; a magenta ring appears on the ground at the landing spot for the whole flight | A wet throw and a falling whistle |
| Glob lands | Splash of dark matter; dark stain left on the rock (art bible, Section 6) | A splat |
| Stunned | Reels, magenta points flicker, a small ring of dust | A pained screech, then quiet |
| Returning | Lowered head, slower pose | Settling sounds |
| Gone (hunter) | Burrows into the rock | Grinding retreat |

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:creature-ai` to produce per-asset
> visual descriptions, dimensions, and generation prompts from this section.

## Game Feel

- **Every attack is read before it lands.** The wind-up (0.55 s) and the glob
  ring (1.7 s) are the two tells; both are visible and audible.
- **The stun is a skill, not a spam.** It needs 0.45 s of contact and costs
  noise; done as the burrower enters drill range, it stops the bite (F3).
- **Distance tells safety.** Chase sound grows with closing distance, so a
  player sprinting away hears whether they are gaining.
- **No cheap hits.** No attack through walls, no instant attacks, no hit
  without a tell; creatures never spawn in view (hunters rise behind, Hunter
  Escalation).
- **Budget.** Up to 26 creatures awake: under 0.5 ms per tick on the host for
  state and navigation queries, measured in the Deep with every creature
  awake.

## UI Requirements

None of its own. Hits reach the HUD through Health & Damage (the inner arc
and the hit-direction chevron); the glob ring and every tell are in the world.
No enemy health bars, markers or minimap dots in the MVP (art bible, Section
7: as much as possible in the world).

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Woke, alert, `CanSee`, the `senses` block | [perception.md](perception.md) | R4 to R9 | R1 to R3, R6 |
| `Damage`, one-hit cap, `max_health`, safe-ground logging | [health-and-damage.md](health-and-damage.md) | R3, R6, R9 | R4, R6, F1 |
| Dens, `IsSafe`, navigation question | [asteroid-world.md](asteroid-world.md) | R4, R5, Open Questions 1 | R2, R8 |
| Escape targets, speeds, creatures block like walls | [player-controller.md](player-controller.md) | R5, Edge Cases | F2, R8 |
| `full_pack_slow`, escape check | [pack.md](pack.md) | F5 | F4 |
| `creature` kind, `limits.creature`, prototype values | [game-data-and-tuning.md](game-data-and-tuning.md) | R2, prototype values table | R1, Tuning Knobs |
| Prototype behaviour; retest (aggro, wariness) | [REPORT.md](../../prototypes/star-haul/REPORT.md) | Approach, Tension Retest | R1 to R7 |
| No weapons; every seam a bet | [game-concept.md](game-concept.md) | Core Loop, MVP Definition | Overview |
| Creature design, poses, magenta | [art bible](../art/art-bible.md) | Sections 4, 5, 6 | Visual/Audio |
| CD note: notice sound | [systems-index.md](systems-index.md) | Creative Director Note | R3 |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`). Logic criteria use a test
world with a fake navigation and a fake Health & Damage.

1. **GIVEN** a run starts, **THEN** each den holds its creature asleep at its
   den position, and the same seed gives the same roam points. *(Logic)*
2. **GIVEN** a sleeping burrower over 60 s, **THEN** it moves between points
   within 9 m of its den, waits 3 to 8 s between them, and never enters safe
   ground. *(Logic)*
3. **GIVEN** Woke for a burrower, **THEN** it spends 0.4 s noticing (sound
   event raised) and then chases at 4.4 m/s. *(Logic)*
4. **GIVEN** a chasing burrower reaching 2.3 m from a still player, **THEN** it
   winds up for 0.55 s and bites for 22 with its position; if the player is at
   2.9 m when the wind-up ends, no bite, and the cooldown still starts.
   *(Logic)*
5. **GIVEN** a still player, **THEN** one burrower kills them in 8.75 s ±1 tick
   (F1). *(Logic)*
6. **GIVEN** a chasing den burrower, **THEN** it returns after 16 s of chase, or
   at 55 m from its den, or when the player reaches safe ground, and on
   reaching the den is asleep with alert 0. *(Logic)*
7. **GIVEN** a hunter chasing, **THEN** neither the timer nor the leash ends its
   chase; with the player on safe ground it waits at the edge. *(Logic)*
8. **GIVEN** a spitter woken with the player 20 m away in sight, **THEN** it
   lobs every 2.8 s, each glob lands after 1.7 s at the player's position when
   thrown, a landing ring event is raised at the throw, and a player 3.1 m from
   the spot takes nothing while one at 2.9 m takes 18. *(Logic)*
9. **GIVEN** the player behind rock (no `CanSee`) at 20 m, **THEN** the awake
   spitter does not lob; beyond 30 m it goes back to sleep. *(Logic)*
10. **GIVEN** 0.45 s of continuous drill contact on a winding-up burrower,
    **THEN** it is stunned for 2.6 s and the bite is cancelled; 0.40 s then a
    break, then 0.10 s, does not stun. *(Logic)*
11. **GIVEN** a den burrower stunned twice in one waking, **THEN** it returns to
    its den after the second stun. *(Logic)*
12. **GIVEN** the CI run, **THEN** F1 to F4 print from live data and pass with
    the MVP values; test sets with a 50 hp bite and 1.5 s cooldown (F1), a
    3.5 m/s burrower (F2), Mining range 2.0 m (F3) and `full_pack_walk_slow` 0.6
    (F4) each fail naming the values. *(Logic)*
13. **GIVEN** the prototype's hunter steps, **WHEN** Hunter Escalation allows
    tier 5, **THEN** F2 fails naming tier 5 (6.60 > 6.2). *(Logic)*
14. **GIVEN** each state in the asteroid scene, **WHEN** captured and recorded,
    **THEN** the idle, notice, wind-up, stun and glob-ring tells are visible
    and audible, the magenta points are dim asleep and full awake, and a still
    burrower is findable within 2 s from 15 m. *(Visual + Audio, lead
    sign-off)*
15. **GIVEN** 26 creatures awake in the Deep, **WHEN** profiled, **THEN**
    creature logic takes under 0.5 ms per tick on the host. *(Performance)*

**Playtest questions:** does every bite feel like the player's own mistake?
Is the drill stun learnable within a few runs?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | With the prototype's +10% speed and +30% bite per tier, a tier-5 hunter outruns a sprint (F2) and breaks the one-hit cap (Health & Damage). Cap tiers at 4, cap speed and bite, or change the steps. | Hunter Escalation (23) | Its design doc |
| 2 | Navigation on the host (Asteroid World, Open Questions 1): baked data or Unity's navigation with the scene loaded. | technical-director | Before the first creature story |
| 3 | Mining must let the drill beam hit creatures (continuous contact time) and emit noise while doing so. | Mining (21) | Mining design doc |
| 4 | Co-op target switching (a creature leaving one player for a closer one). | Co-op Sessions (32) | Tier 2a |
| 5 | The prototype's mix of kinds per den is the starting point; whether a third kind is needed for the Deep is a playtest question. | game-designer | First Milestone B playtest |
| 6 | Creature names are provisional. | writer | Before string freeze |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

1. Overview framed both ways; no ADR cited.
2. Player Fantasy "Something lives here, and you can read it" (of three).
3. Two kinds from the prototype, its values provisional.
4. **Den burrowers give up on a timer and leash** (prototype); hunters never
   do. *Major.*
5. **A magenta ring marks every glob's landing spot.** *Major: adds a tell the
   prototype lacked.*
6. Spitters can be stunned but never flee.
7. Roaming from the run's seeded generator.
8. Design checks F1 to F4 in CI (time to kill, speed bracket, stun window,
   glob dodge).
