# Creature AI

> **Status**: Approved (design review 2026-11-30, narrow lean re-review, addendum after Open Question 10 ranges)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (ADR-0011 sync, designer confirmed choices A–D: R8 creatures climb what the player climbs (step 0.45 m, slope 45°), use the same one-way drops, at most `path_requests_per_tick_max` path requests per tick, a player within `target_snap_m` (1.0 m) of creature navigation is reachable, a rooted spitter has no path; the "path blocked" edge case names ADR-0011 D3's fallback; Open Questions 2 decided; Tuning Knobs points to `tuning.navigation`); 2026-11-30 (ADR-0007 accepted: AC 15 now names the reference machine (ADR-0007)); 2026-11-30 (cross-GDD review r3 W1: AC 23, a sleeping creature cannot be drilled); 2026-11-30 (gate-concern fixes, cross-GDD review r2: C9: a sleeping creature cannot be drilled (Mining treats it like rock, decision 16); C11: Mining and Perception links Soft; Run Flow downstream; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review C1: "build" apply values now `restart`, column headed Apply); 2026-11-30 (designer decisions from the Milestone B reviews: a burrower stops roaming at its first stir, a spitter's aggro needs a clear line, no limit on simultaneous wind-ups, no stun immunity or den rest in the MVP, the 2.8 m lunge kept); 2026-11-29 (first design review, NEEDS REVISION, revisions applied: bite lunge, 0.8 s wind-up and 0.4 s stun, spitter line of fire, movement model, stun from every awake state, hunters held to F1; earlier the same day: later-tier additions requested by Melee Combat & Bosses, Stealth & Guard AI)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 1 (The haul is the heartbeat), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: every attack has a held wind-up or a marked landing ring (R4, R6), creatures idle and alert visibly (R2, R3), and CI checks keep kills from being fast and globs dodgeable (F1, F4). Pillar 1 by the speed bracket that lets an empty pack escape and a full one not (F2, with Pack), so the haul is what the chase costs. Pillar 3 by bites that can end a run, with no weapon and only a noisy stun (R7). Concept respected: no weapons in the MVP. Looked hardest for a cheap death: none in the den creatures; hunter scaling past level 3 would create one, flagged to Hunter Escalation (Open Questions, 1; answered by its cap at level 3).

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
level is.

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
| `senses`: `hears`, `see_m`, `sight_cone_cos`, `aggro_m`, `eye_height_m` | true, 10, 0.3, 6, 0.8 (provisional) | true, 0, null, 11, 1.8 (provisional) |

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
shifts on its perch. A burrower **stops roaming at its first stir**: while its
`stir_step` (Perception R8) is 1 or more it stops where it stands and waits
there, keeping its last facing (R11), so a stirring creature holds still where
the player can watch it; it picks a roam point again once its `stir_step` is
back to 0 (designer, 2026-11-30). While it roams, hearing and aggro stay on its den
(Perception's den anchor, its R12), not on where it stands. While asleep,
Perception tracks its alert; when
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
and calls Perception's `Slept(creature)`, which resets its alert; hearing
and aggro stay on the den throughout. While it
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
(a player hiding behind rock in range), so no spitter stays awake forever;
on going back to sleep it calls Perception's `Slept(creature)`.

**R7. Stunning by drilling.** Drilling a creature (Mining's beam on a
creature's body within Mining's range; Mining sends the contact time, its R3)
for `stun_drill_s` (0.4 s) of continuous contact **stuns** it for `stun_s`
(2.6 s): it stops, reels, and cannot move or attack; a wind-up in progress is
cancelled. `windup_s` is at least `stun_drill_s` + `stun_margin_s` (F3), so a
player who sees the wind-up start, reacts and drills stops the bite (0.8 ≥
0.4 + 0.25). Drilling makes Mining's drill noise as usual.

A creature can be stunned in **Noticing, Chasing, Winding up, Returning** and
**Lobbing**; after the stun it goes back to Chasing (burrower), Lobbing
(spitter) or Returning (if it was returning). It cannot be stunned while
**Rising** (it is in the rock; contact is ignored) or **Gone**. It cannot be
drilled asleep: Mining treats a sleeping creature like rock (no contact time,
no stun, no drill noise; Mining R3). At its den every creature's `aggro_m`
exceeds the drill's horizontal reach (load check, Tuning Knobs), but aggro is
centred on the den anchor (Perception R4) and a burrower roams up to `roam_m`
asleep, so a player can reach a sleeping roamer without waking it; the rock
rule covers that case (decision 16).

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
moved more than `repath_move_m` (1 m), and at most `path_requests_per_tick_max`
(6, `tuning.navigation`) path requests are made per tick across all
creatures; due creatures that miss the cap keep their current path and are
served first next tick (ADR-0011 D4). **Where creatures can climb** (designer,
2026-12-01, ADR-0011 choices B and C): a creature's step height and slope
equal the player's `step_offset` (0.45 m) and `slope_limit_deg` (45°), so a
creature follows anywhere the player can walk if its body fits, and creatures
use the same one-way drops as the player (Asteroid World R6), so a drop is
not an escape from a chaser. Creatures block players and each other
like walls (Player Controller); nothing pushes anything: a step that would
overlap another creature or a player is shortened to touching, and the
creature stepped later in id order waits. A creature never leaves the
asteroid's bounds. Distances in these rules (`reach_m`, `range_m`, leash) are
horizontal, from the creature's position to the player's. **Has-a-path
query:** `HasPathTo(creature, player)` is true when a path on this navigation
data (safe ground excluded) joins the creature to the player, with the
player's position snapped to creature navigation within `target_snap_m`
(1.0 m, `tuning.navigation`): a player standing further than that from
ground a creature fits on has no path (designer, 2026-12-01, ADR-0011 choice
D). A rooted creature (the spitter, speed 0) has no navigation and never has a
path (designer, 2026-12-01, ADR-0011 choice A). Run Flow's recovery refusal
(its R11) reads it for awake creatures.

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
another's draws. Every creature publishes a facing yaw in every state (its
walking direction while roaming, its last facing while it waits; Perception
R12). Creature positions, facings and states reach clients as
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
| **Asleep** | Roams near the den (R2); Perception tracks alert; cannot be drilled (R7) | Woke |
| **Noticing** | Turns, notice pose and sound, `notice_s` (0.4 s) | Time passes → Chasing; stunned → Stunned |
| **Chasing** | Moves to target | Target in reach and cooldown over → Winding up; give-up rule (R5, not hunters) → Returning; stunned → Stunned |
| **Winding up** | Holds the rear-back pose, `windup_s`, without moving or turning; then lunges and resolves the bite (R4) | Bite resolved → Chasing (cooldown starts); stunned → Stunned (wind-up cancelled) |
| **Stunned** | Reels, still, `stun_s`; the chase timer keeps running (R5) | Time passes → Chasing; or Returning if it was Returning, or after `stuns_to_flee` (den); or Gone (hunter at its limit, R7) |
| **Returning** | Walks to its den, ignoring the player | Within 1 m of the den → Asleep; stunned → Stunned (not counted towards `stuns_to_flee`) |
| **Rising** (hunter only) | Climbs out of the rock, `rise_s`; drill contact is ignored (cannot be stunned) | Time passes → Chasing |
| **Gone** (hunter only) | Burrows away and is removed; cannot be stunned | — |

**Spitter:**

| State | Does | Ends when |
|---|---|---|
| **Asleep** | Shifts on its perch | Woke (aggro or noise) |
| **Noticing** | Turns, notice sound, 0.4 s | → Lobbing; stunned → Stunned |
| **Lobbing** | Throws its first glob as Lobbing starts if it has line of fire, then each time `interval_s` has passed since its last throw and it has line of fire (R6) | Target beyond range, safe, dead or gone, or `lost_fire_s` without line of fire → Asleep; stunned → Stunned |
| **Stunned** | Still, `stun_s` | → Lobbing (or Asleep if the target left meanwhile) |

A glob in the air is independent of its spitter: stunning the spitter does not
cancel a glob already thrown.

**Chasing the player** (read by Asteroid World's recovery rule, its R7 and
F4): a burrower in Noticing, Chasing, Winding up, Stunned or Rising with that
player as its target, or an awake spitter with that player within `range_m`.

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Session & Authority (2) | In | Tick (after Mining and Perception, R11), host authority, the world query for navigation | Session & Authority |
| Game Data & Tuning (1) | In | `creature` definitions (owned here), `tuning.creature_ai` | GDT owns the format |
| Perception (18) | Both | In: Woke (target, cause), stir, `CanSee`. Out: positions, facings (every state), sleep or awake, `senses` values (`eye_height_m` included), `Slept(creature)` on going back to sleep; hearing and aggro stay on the den anchor while a creature roams | Perception owns alert and senses' meaning |
| Health & Damage (17) | Out (calls) | `Damage` for bites and splashes with the source position; reads `IsDead` | Health & Damage applies |
| Asteroid World (16) | Both | In: dens (id, creature, position), `IsSafe`, navigation data, bounds. Out: body sizes (`body_radius_m`, `body_height_m`) for the navigation data and the arch choke; which states count as chasing the player (below) | Asteroid World places dens |
| Player Controller (6) | In | Player positions; creatures block like walls | Player Controller |
| Mining (21) | In | Drill contact on a creature (continuous time), to stun | Mining owns the beam and its noise |
| Tools & Gear (9) | Out | Every attack's `windup_s`, read by its swap check (its F4: a swap is shorter than the smallest wind-up) | This system owns the values |
| Hunter Escalation (23) | In | Raise a hunter (where, level, scaled speed and bite, flee limit) | Hunter Escalation owns when and how strong |
| Run Flow (22) | Both | In: run start (spawn every den creature asleep at its den), the run's seed, run end (remove all). Out: whether an awake creature has a navigation path to a player (R8), for Run Flow's recovery refusal (its R11) | Run Flow |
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

`t_kill = windup_s + (ceil(max_health / damage_hp) − 1) × (windup_s + cooldown_s)` for a bite; `t_kill = flight_s + (ceil(max_health / damage_hp) − 1) × interval_s` for a glob; the check requires `t_kill ≥ time_to_kill_min_s` for every creature definition, and for a hunter at every scaled level `k` = 1 to `scale_cap_level` (its bite from Hunter Escalation's F2, its wind-up and cooldown the burrower's)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| windup_s | float, `s` | 0.2 to 1.5 | data file (creature: 0.8) | Held tell before a bite |
| cooldown_s | float, `s` | 0.5 to 4 | data file (creature: 1.5) | Gap after a bite |
| flight_s | float, `s` | 0.6 to 4 | data file (spitter: 1.7) | A glob's time in the air |
| interval_s | float, `s` | `limits.creature` | data file (spitter: 2.8) | Time between throws |
| damage_hp | int, `hp` | 1 to `one_hit_max_share × max_health` | data file (burrower 22, spitter 18; hunters: Hunter Escalation F2) | Damage per bite or glob (Health & Damage's cap; at least 1, so the division is defined) |
| max_health | int, `hp` | 20 to 300 | data file (Health & Damage: 100) | Full health |
| time_to_kill_min_s | float, `s` | 3 to 20 | data file (`tuning.creature_ai`: 6) | Shortest time one creature may take to kill a full-health player who stands still |
| t_kill | float, `s` | calculated | calculated | Time from first wind-up to death |

**Output Range:** 0.8 + 4 × 2.3 = **10.0 s** (5 bites) for a burrower; for a
spitter, 6 globs of 18 if every glob hits: 1.7 + 5 × 2.8 = **15.7 s** from the
first throw. Both pass 6 s. Hunters, with Hunter Escalation's current
`bite_step` 0.15: the bites are 25, 29 and 32, 4 bites each: 0.8 + 3 × 2.3 =
**7.7 s** at every level, passes (Open Questions, 1). The earlier 0.3 (bites
29, 35 and 42) failed at levels 2 and 3 (3 bites: 0.8 + 2 × 2.3 = 5.4 s). A `damage_hp` of 50 (the
cap) gives 0.8 + 2.3 = 3.1 s and fails: a creature at the cap needs a longer
cooldown. Two creatures together roughly halve it; that is the cost of waking
two dens.
**Example:** a new creature with a 30 hp bite, 0.5 s wind-up, 1.0 s cooldown:
0.5 + 3 × 1.5 = 5.0 s: fails.

### F2. The speed bracket

The speed_bracket formula is defined as:

`walk_speed < move_speed_mps < sprint_speed` for every den creature that chases; for hunters, Hunter Escalation's F2: `move_speed_mps × (1 + speed_step × k) < sprint_speed − escape_margin_mps` at every scaled level `k` = 1 to `scale_cap_level`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| move_speed_mps | float, `m_per_s` | 1 to 10 | data file (burrower 4.4) | Chase speed |
| walk_speed, sprint_speed | float, `m_per_s` | 2 to 12 | data file (Player Controller: 3.8, 6.2) | Player speeds |
| speed_step | float, `share` | 0 to 0.5 | data file (Hunter Escalation: 0.1) | Speed added per scaled level |
| k | int, `count` | 1 to `scale_cap_level` | Hunter Escalation F2 (`min(threat level, scale_cap_level)`) | A hunter's scaled level |
| scale_cap_level | int, `count` | 1 to 10 | data file (Hunter Escalation: 3) | Highest level that still scales |
| escape_margin_mps | float, `m_per_s` | 0 to 1 | data file (Hunter Escalation: 0.3) | Least an empty-pack sprint must out-pace the top hunter by |

**Output Range:** 3.8 < 4.4 < 6.2: a walk is caught, an empty-pack sprint
escapes (Player Controller's escape targets meet the full-pack case with
Pack's `full_pack_slow`, owned there). Hunters: level 1 4.84, level 2 5.28,
level 3 5.72, each < 6.2 − 0.3 = 5.9: passes. Threat levels above 3 do not
scale further (Hunter Escalation F2), so no hunter outruns an empty-pack
sprint; a `scale_cap_level` of 4 (6.16 ≥ 5.9) fails.
**Example:** a burrower at 3.5 m/s fails (a walk outpaces it: no threat).

### F3. The stun window

The stun_window formula is defined as:

`windup_s ≥ stun_drill_s + stun_margin_s` (the stun beats the bite); and `drill_reach_m = sqrt(mine_range_m² − (eye_height − body_height_m / 2)²) + body_radius_m ≥ reach_m` (a creature close enough to bite can be drilled). Both are checked for creatures that chase (`move_speed_mps` > 0) and for hunters; a rooted creature (the spitter) has no wind-up and is not checked

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| windup_s | float, `s` | 0.2 to 1.5 | data file (creature: 0.8) | Held tell before a bite |
| stun_drill_s | float, `s` | 0.1 to 2 | data file (creature: 0.4) | Drilling needed to stun |
| stun_margin_s | float, `s` | 0 to 1 | data file (`tuning.creature_ai`: 0.25) | Reaction slack required |
| mine_range_m | float, `m` | 2 to 8 | data file (Mining: 3.6) | How far the drill reaches, eye to hit point (Mining R1) |
| eye_height | float, `m` | 1.4 to 1.6 | data file (Player Controller: 1.6) | The eye the drill's ray starts from |
| body_height_m | float, `m` | 0.5 to 3 (`limits.creature`) | data file (burrower: 1.0) | Creature collider height; the ray is taken to its middle |
| body_radius_m | float, `m` | 0.2 to 2 (`limits.creature`) | data file (burrower: 0.6) | Creature collider radius |
| reach_m | float, `m` | 1 to 5 | data file (creature: 2.3) | Bite reach, horizontal (R8) |
| drill_reach_m | float, `m` | calculated | calculated | Horizontal distance from the player at which the drill still touches the creature |

**Output Range:** 0.8 ≥ 0.4 + 0.25 = 0.65: passes, with 0.15 s spare, so a
player who sees the wind-up start, reacts within `stun_margin_s` and drills
stops the bite (R7). sqrt(3.6² − (1.6 − 0.5)²) + 0.6 = **4.03 m** ≥ 2.3:
passes, so a burrower in bite reach is always in drill reach. A hunter has the
burrower's body and wind-up, so it passes at every level. If `mine_range_m` is
smaller than `eye_height − body_height_m / 2` the square root is undefined and
the check fails; at Mining's minimum, 2.0 m, the reach is 2.27 m < 2.3: fails.
A stunned burrower gives an empty-pack sprinter 2.6 × 6.2 = 16 m and a
full-pack sprinter 2.6 × 3.1 = 8 m before it moves again.
**Example:** a new creature with a 0.6 s wind-up and the 0.4 s stun: 0.6 <
0.65: fails.

### F4. The glob dodge

The glob_dodge formula is defined as:

`splash_m / (flight_s − dodge_reaction_s) ≤ walk_speed × (1 − full_pack_walk_slow)`; a `flight_s` at or below `dodge_reaction_s` fails

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| splash_m | float, `m` | 1 to 8 | data file (spitter: 3.0) | Splash radius |
| flight_s | float, `s` | 0.6 to 4 | data file (spitter: 1.7) | Time in the air |
| dodge_reaction_s | float, `s` | 0.1 to 0.5 | data file (`tuning.creature_ai`: 0.25) | Time to notice the ring before moving |
| full_pack_walk_slow | float, `share` | 0 to 0.6 | data file (Pack: 0.3, the walk slow) | Walking speed lost with a full pack |
| walk_speed | float, `m_per_s` | 2 to 8 | data file (Player Controller: 3.8) | Walking speed |

**Output Range:** 3.0 / (1.7 − 0.25) = 2.07 m/s needed, 2.66 m/s available
walking with a full pack: passes. A player standing in the centre of the ring
who notices it and walks away escapes even fully laden; sprinting escapes
easily. If Pack raised `full_pack_walk_slow` to 0.6 (1.52 m/s) this fails; the
check names both values (Asteroid World's F1 is re-run on the same change).
**Example:** a spitter with a 5 m splash: 5 / 1.45 = 3.45 m/s needed: fails
for a full pack walking; it would need a longer flight (2.13 s) or a smaller
splash (3.85 m at most).

### F5. The bite lunge

The bite_lunge formula is defined as:

`lunge_m + bite_grace_m ≥ walk_speed × windup_s + 0.2` (0.2 m of margin) for every creature that bites, hunters included

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| lunge_m | float, `m` | 0.5 to 4 (`limits.creature`) | data file (burrower: 2.8) | Longest lunge at the end of a wind-up (R4) |
| bite_grace_m | float, `m` | 0 to 1.5 | data file (`tuning.creature_ai`: 0.5) | Slack past `reach_m` at which the bite still lands |
| walk_speed | float, `m_per_s` | 2 to 12 | data file (Player Controller: 3.8) | Walking speed |
| windup_s | float, `s` | 0.2 to 1.5 | data file (creature: 0.8) | Held tell before a bite |

**Output Range:** 2.8 + 0.5 = 3.3 ≥ 3.8 × 0.8 + 0.2 = 3.24: passes. A player
who walks away from the start of the wind-up, at any pack load, is still
bitten; only a player covering more than 3.3 m in the wind-up (faster than
4.1 m/s: an empty-pack sprint) dodges by backing off (R4). The drill (F3) or
a lighter pack are the answers to a wind-up.
**Example:** a `lunge_m` of 2.4: 2.9 < 3.24: fails (a walk escapes every
bite).

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If the target reaches safe ground mid-chase**: a den burrower returns; a
  hunter stops at the safe edge and waits; a spitter goes back to sleep; a glob
  already in the air still lands where aimed (it can splash the edge of safe
  ground; Health & Damage applies and logs, its R9).
- **If the target backs off during the wind-up**: the lunge follows up to
  `lunge_m`; only a player who covers more than 3.3 m in the wind-up (faster
  than 4.1 m/s) is not bitten (R4, F5). The cooldown starts either way, so
  baiting a wind-up buys 2.3 s.
- **If the target is at the safe-ground edge when a wind-up ends**: the lunge
  stops at the edge (R4), so a creature never enters safe ground; the bite
  lands only if the target is within `reach_m` + `bite_grace_m` of where the
  lunge stopped.
- **If two burrowers wind up on the same player**: both bites land
  independently; two dens are the price of the noise. There is no limit on
  how many creatures wind up on one player at once in the MVP (designer,
  2026-11-30); how often stacked hits land is a playtest signal (Health &
  Damage, Open Questions 8).
- **If the player drills a creature for 0.3 s and stops**: no stun; contact time
  resets when contact breaks (continuous only).
- **If a stunned burrower is drilled again**: nothing more; the stun does not
  restart (R7).
- **If a den burrower is stunned twice**: after the second stun it returns to
  its den and sleeps; it can be woken again later (a third waking resets its
  stun count).
- **If a burrower's path to its target is blocked** (navigation finds no path):
  it follows its last path to that target to its end, or holds where it
  stands, facing the target, if it has none, and waits there; it asks again
  at its next due repath, and the chase timer still runs, so it gives up
  (ADR-0011 D3, wording synced 2026-12-01).
- **If the target dies**: every creature targeting them returns (den) or stays
  where it is (hunter) until the run ends.
- **If a creature is pushed off navigation** (physics glitch): it is placed
  back on the nearest navigation point at once.
- **If a roam point is inside safe ground or off navigation**: another is
  drawn (up to 5 tries), then it waits 0.3 s and tries again (prototype rule).
- **If a glob lands on a teammate (co-op, later)**: every player within
  `splash_m` takes damage.
- **If the player stands inside a spitter's `aggro_m` but out of its sight
  (behind rock)**: it does not wake by aggro, since a spitter's aggro needs a
  clear line to the player (Perception R4; designer, 2026-11-30); noise can
  still wake it. If the player hides behind rock after it wakes, it does not
  lob until it has line of fire (R6), and after `lost_fire_s` (6 s) without
  line of fire it goes back to sleep.
- **If a creature is mid-wind-up when the run ends** (extraction): the run ends;
  nothing resolves.
- **If a glob is in flight when the run ends**: it is removed with its ring;
  it never lands.
- **If more creatures than the budget are awake** (dens plus hunters over 26):
  Hunter Escalation stops raising hunters (its own cap); den creatures are
  fixed at 18.
- **If two creatures' steps would overlap**: each blocks the other like a wall;
  the step is shortened to touching and the creature stepped later in id order
  waits (R8). Nothing pushes anything; there is no local avoidance.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Player Controller (6) | Hard | Player positions; `walk_speed`, `sprint_speed`, `eye_height` (F2 to F5) | Approved |
| Health & Damage (17) | Hard | `Damage`, `IsDead`; the one-hit cap and `max_health` (F1) | Designed |
| Asteroid World (16) | Hard | Dens, `IsSafe`, navigation, bounds | Designed |
| Perception (18) | Hard | Woke, `CanSee`, the `senses` block's meaning | Designed |
| Session & Authority (2) | Hard | Tick, host authority, navigation queries | Approved |
| Game Data & Tuning (1) | Hard | `creature` kind, `tuning.creature_ai` | Approved |
| Mining (21) | Soft | `mine_range_m` for F3 (a check); drill contact time arrives in Mining's call to the stun response | Approved |
| Pack (8) | Soft | `full_pack_slow` (escape checks), `full_pack_walk_slow` (F4) | Approved |
| Run Flow (22) | Soft | Run start, seed, run end | Designed |

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs from this system |
|---|---|---|
| Hunter Escalation (23) | Hard | The burrower's behaviour for hunters; F1's time to kill and F2's speed bracket at every scaled level, and the one-hit cap it must meet |
| Perception (18) | Soft | Creature positions, facings, states, `senses` values, read through Perception's own listener view (cross-GDD review C11) |
| Mining (21) | Hard | Creature bodies to drill; the stun response |
| Tools & Gear (9) | Soft | Attack `windup_s` values for its swap check (F4) |
| Run Flow (22) | Hard | Spawning at run start |
| Visual Feedback & Lighting (25), Audio (26) | Soft | States, tells, globs |
| Stealth & Guard AI (33), Melee Combat & Bosses (34) | Soft (Full Vision) | The same state-machine pattern |

## Tuning Knobs

### This system's tuning set: `tuning.creature_ai`

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `time_to_kill_min_s` | float | 6 | 3 | 20 | 0.5 | s | restart | One creature kills before the player can react | Creatures must be toothless | F1 |
| `stun_margin_s` | float | 0.25 | 0 | 1 | 0.05 | s | restart | The stun needs frame-perfect timing | Fast creatures cannot be designed | F3 |
| `bite_grace_m` | float | 0.5 | 0 | 1.5 | 0.1 | m | live | Bites miss a player who barely moved | Stepping back never dodges | R4 |
| `notice_s` | float | 0.4 | 0.1 | 1.5 | 0.1 | s | live | The wake is missed | A woken creature hesitates oddly | R3 |
| `roam_wait_min_s` / `roam_wait_max_s` | float | 3 / 8 | 0.5 / 1 | 10 / 20 | 0.5 | s | live | Jittery creatures | Statue-like dens (art bible: never statues) | R2; load check `roam_wait_min_s ≤ roam_wait_max_s` |
| `repath_interval_s` | float | 0.25 | 0.1 | 1 | 0.05 | s | live | Path queries eat the tick budget | Chasers lag behind a turning player | R8 |
| `repath_move_m` | float | 1 | 0.25 | 4 | 0.25 | m | live | Repaths on every small step | Chasers run to where the player was | R8 |
| `lost_fire_s` | float | 6 | 1 | 20 | 0.5 | s | live | A spitter sleeps the moment the player ducks behind rock | A spitter stays awake behind rock | R6 |
| `dodge_reaction_s` | float | 0.25 | 0.1 | 0.5 | 0.05 | s | restart | F4 assumes an instant reaction | Globs must be slow or small to pass F4 | F4 |

Ranges for the last four set 2026-11-30 (Open Questions, 10). At the top of
its range, `dodge_reaction_s` 0.5 still passes F4 with the spitter's values
(3.0 / 1.2 = 2.5 ≤ 2.66 m/s); F4 fails above about 0.57 s.

### Knobs on definitions (`creature.*`)

Every field of R1's table, per kind: `move_speed_mps`, `roam_speed_mps`,
`roam_m`, the attack block (including the bite's `lunge_m`), `chase_time_s`,
`leash_m`, `stun_drill_s`, `stun_s`, `stuns_to_flee`, `body_radius_m`,
`body_height_m`, and Perception's `senses` values. Ranges live in
`limits.creature` (Game Data & Tuning), with constraints checked at load:
`1 ≤ damage_hp ≤ one_hit_max_share × max_health` (Health & Damage's cap, read
from its tuning, not written here); `windup_s ≥ stun_drill_s + stun_margin_s`
(F3, creatures that bite); `aggro_m` greater than the drill's horizontal reach
(F3's `drill_reach_m` for that body, R7); `body_height_m` above Player
Controller's `step_offset` (R1); for a spitter, `range_m ≥ aggro_m` (an
aggro-woken spitter can throw); `see_m ≤ leash_m` for creatures that chase
only (a spitter has no leash). Checks on fields a kind does not have are
skipped, never failed. **Apply** (Game Data & Tuning R1):
every numeric field of `limits.creature` is `live`, in development builds; an
action already started keeps the values it started with (Game Data & Tuning
R12): a windup, bite, spit or stun in progress finishes on its start values,
and a chase keeps the `chase_time_s` it began with. One exception (set
2026-11-30): `body_radius_m` and `body_height_m` are `restart`, because the
navigation data is baked for the body sizes (Interactions, Asteroid World) and
a live change would let a creature clip rock its navigation never allowed for.

Ranges set 2026-11-30 (Open Questions, 10) for the fields added by the
2026-11-29 review; each keeps F3, F5 and the `step_offset` check passing at
the defaults:

| Field | Type | Min | Max | Step | Unit | Apply | Check at the defaults |
|---|---|---|---|---|---|---|---|
| `lunge_m` | float | 0.5 | 4 | 0.1 | m | live | F5: 2.8 + 0.5 = 3.3 ≥ 3.24; F5 rejects anything below 2.74 at today's walk and wind-up |
| `body_radius_m` | float | 0.2 | 2 | 0.05 | m | restart | F3: 4.03 m (burrower) ≥ 2.3; even at 0.2, 3.63 m passes |
| `body_height_m` | float | 0.5 | 3 | 0.05 | m | restart | Above `step_offset` 0.45 at its minimum, so R1's check cannot fail inside the range; F3 at 0.5 or 3: 3.34 / 3.60 m + radius, passes |

| Field | Too low | Too high |
|---|---|---|
| `move_speed_mps` | A walk escapes (F2 fails) | A sprint cannot escape (F2 fails) |
| `chase_time_s` | Creatures give up before they threaten | A den creature becomes a hunter |
| `windup_s` | Bites unreadable (Pillar 2); the stun cannot beat the bite (F3 fails) | A walk escapes the lunge (F5 fails) |
| `lunge_m` | A walk escapes every bite (F5 fails) | Bites land from out of reading distance |
| `stun_s` | The stun is pointless | The drill becomes a weapon |
| `interval_s` (spitter) | Glob spam | Spitters stop mattering |

### Knobs owned elsewhere (pointed to)

- Noise, sight and wake values (Perception).
- Hunter threat levels, `scale_cap_level`, speed and bite steps,
  `escape_margin_mps`, rise time, flee limit (Hunter Escalation).
- `max_health`, the one-hit cap (Health & Damage).
- `walk_speed`, `sprint_speed`, `eye_height`, `step_offset`, `slope_limit_deg` (Player Controller; creature step and slope equal them, R8); `full_pack_slow` and `full_pack_walk_slow` (Pack);
- Navigation: `path_requests_per_tick_max`, `target_snap_m` and the rest of `tuning.navigation` (Asteroid World, ADR-0011 D9);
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

- **Every attack is read before it lands.** The wind-up (0.8 s) and the glob
  ring (1.7 s) are the two tells; both are visible and audible.
- **The stun is a skill, not a spam.** It needs 0.4 s of contact and costs
  noise; started as the wind-up begins, it stops the bite (F3).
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
   winds up for 0.8 s without moving or turning, lunges, and bites for 22 with
   its position. **GIVEN** a player walking straight away at 3.8 m/s from the
   wind-up's start, **THEN** the player is within 2.8 m when the lunge ends
   and the bite lands.
   **GIVEN** a player moving away at 4.4 m/s, **THEN** no bite, and the
   cooldown still starts. A target exactly 2.8 m away after the lunge is
   bitten (≤). *(Logic)*
5. **GIVEN** a still player, **THEN** one burrower kills them in 10.0 s ±1 tick
   counted from the start of its first wind-up (F1). *(Logic)*
6. **GIVEN** a chasing den burrower, **THEN** each of these on its own sends it
   Returning: (a) 16 s since Noticing ended, counted through wind-ups and
   stuns; (b) more than 55 m from its den; (c) the player reaching safe
   ground. In each case it is Asleep with alert 0 once within 1 m of its den.
   *(Logic)*
7. **GIVEN** a hunter chasing, **THEN** neither the timer nor the leash ends its
   chase; with the player on safe ground it waits at the nearest edge point,
   and two waiting hunters do not overlap. *(Logic)*
8. **GIVEN** a spitter woken with the player 20 m away and an unblocked ray
   from its sac to the player's chest, **THEN** its first glob is thrown as
   Lobbing starts, then one every 2.8 s; each lands after 1.7 s at the
   player's position when thrown, a landing ring event is raised at the throw,
   and a player 3.1 m from the spot takes nothing while one at 2.9 m takes 18.
   *(Logic)*
9. **GIVEN** the player behind rock at 20 m (the ray blocked), **THEN** the
   awake spitter does not throw, a throw that falls due waits until the ray is
   clear, and after 6 s without line of fire it goes back to sleep; beyond
   30 m it goes back to sleep at once. *(Logic)*
10. **GIVEN** 0.4 s of continuous drill contact on a winding-up burrower,
    **THEN** it is stunned for 2.6 s and the bite is cancelled; 0.3 s, then a
    break, then 0.1 s, does not stun. *(Logic)*
11. **GIVEN** a den burrower stunned twice in one waking, **THEN** it returns to
    its den after the second stun. *(Logic)*
12. **GIVEN** the CI run, **THEN** F1 to F5 print from live data and pass with
    the MVP values; test sets with a 50 hp bite and 1.5 s cooldown (F1), a
    3.5 m/s burrower (F2), Mining range 2.0 m (F3), `full_pack_walk_slow` 0.6
    (F4) and a 2.4 m `lunge_m` (F5) each fail naming the values. *(Logic)*
13. **GIVEN** Hunter Escalation's values at `k` = 1 to `scale_cap_level` (3),
    **WHEN** CI runs F1 and F2, **THEN** F2 passes at every level (4.84,
    5.28, 5.72 < 5.9) and F1 prints each level's `t_kill` and passes at
    every level (bites 25, 29, 32: 7.7 s ≥ 6); a test set with
    `scale_cap_level` 4 fails F2 naming level 4 (6.16 ≥ 5.9). *(Logic)*
14. **GIVEN** each state in the asteroid scene, **WHEN** captured and recorded,
    **THEN** the idle, notice, wind-up, stun and glob-ring tells are visible
    and audible, the magenta points are dim asleep and full awake, and a still
    burrower is findable within 2 s from 15 m by two observers; the
    screenshots are kept in `production/qa/evidence/`. *(Visual + Audio, lead
    sign-off)*
15. **GIVEN** 26 creatures awake in the Deep on the reference machine (ADR-0007), **WHEN**
    profiled over 600 ticks, **THEN** creature logic takes under 0.5 ms per
    tick on the host at the 95th percentile. *(Performance)*
16. **GIVEN** a stunned burrower, **WHEN** it is drilled for another 0.4 s,
    **THEN** the stun still ends 2.6 s after it began, and the contact during
    the stun does not count towards the next stun. *(Logic)*
17. **GIVEN** a hunter at scaled level 1, **WHEN** it is stunned 3 times,
    **THEN** it goes Gone as the third stun ends; at level 3 it takes 5 stuns.
    A hunter drilled while Rising is not stunned. *(Logic)*
18. **GIVEN** a winding-up burrower whose target stands at the safe-ground
    edge, **THEN** the lunge stops at the edge, no creature position is ever
    on safe ground, and the bite lands only if the target is within 2.8 m of
    where the lunge stopped. *(Logic)*
19. **GIVEN** a glob in flight, **WHEN** its spitter is stunned, **THEN** the
    glob still lands and splashes, and the spitter is Lobbing again when the
    stun ends; **WHEN** the run ends instead, **THEN** the glob and its ring
    are removed and nothing lands. *(Logic)*
20. **GIVEN** test definitions with `damage_hp` 0, `damage_hp` 51, a bite
    `windup_s` of 0.6, `aggro_m` below the drill reach, `roam_wait_min_s`
    above `roam_wait_max_s`, and a spitter with `range_m` below its `aggro_m`,
    **WHEN** the data loads, **THEN** each is refused naming the field and the
    values. *(Logic)*
21. **GIVEN** the CI run, **THEN** F5 passes with the MVP values (3.3 ≥ 3.24),
    and a test set with `lunge_m` 2.4 fails naming 2.9 < 3.24. *(Logic)*
22. **GIVEN** a roaming burrower walking to a roam point, **WHEN** its
    `stir_step` is injected at 1, **THEN** its position is unchanged on every
    following tick while the step is 1 or 2; **WHEN** the step returns to 0,
    **THEN** it picks a roam point and moves again. *(Logic)*
23. **GIVEN** a sleeping burrower away from its den drilled for 1.0 s, **THEN**
    it receives no contact time, is not stunned, stays Asleep with its stun
    count unchanged, and no drill noise is raised (R7; Mining R3.3).
    *(Logic)*

**Playtest questions:** does every bite feel like the player's own mistake?
Is the drill stun learnable within a few runs?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Hunter Escalation's cap at level 3 answers the speed (F2: 5.72 < 5.9) and the one-hit cap. Its `bite_step` 0.3 failed F1 at levels 2 and 3 (bites 35 and 42, 5.4 s < 6). **Answered 2026-11-29: Hunter Escalation set `bite_step` 0.15 (bites 25, 29, 32; 7.7 s at every level, F1 passes).** | Hunter Escalation (23) | Done |
| 2 | **Decided 2026-12-01 by the designer (ADR-0011 D1, choices A–E confirmed):** Unity navigation with the run scene loaded on the host, queried through the world query; no navigation agent is used. Navigation on the host (Asteroid World, Open Questions 1): baked data or Unity's navigation with the scene loaded. | technical-director | Done |
| 3 | Mining must let the drill beam hit creatures (continuous contact time) and emit noise while doing so. **Resolved: Mining sends contact time on a creature (its R3) with the drill noise as usual.** | Mining (21) | Done |
| 4 | Co-op target switching (a creature leaving one player for a closer one). | Co-op Sessions (32) | Tier 2a |
| 5 | The prototype's mix of kinds per den is the starting point; whether a third kind is needed for the Deep is a playtest question. | game-designer | First Milestone B playtest |
| 6 | Creature names are provisional. | writer | Before string freeze |
| 7 | Den wake loop: a player standing inside a den's `aggro_m` wakes a burrower the moment it gets home (R5, Perception R4), and each waking resets its stun count. Should a returned creature rest before it can wake again? **Decided 2026-11-30 by the designer: no rest at the den after waking in the MVP.** | game-designer | Done |
| 8 | Dead-end trap: creatures block like walls (R8), so a hunter that never gives up (R9) can pin a player in a dead-end passage, a death with no choice in it. Does Asteroid World avoid dead ends, or does a hunter yield? **Decided 2026-11-30 by the designer: a playtest signal to watch; no rule change (Hunter Escalation, Decisions).** | game-designer, Asteroid World (16) | Done |
| 9 | Stun immunity: two stuns always send a den burrower home, and in co-op two drills could keep a spitter stunned for good. Add immunity after a stun, or a rest? **Decided 2026-11-30 by the designer: no stun immunity in the MVP; the co-op part stays with Co-op Sessions.** | game-designer, Co-op Sessions (32) | Done (MVP part); Tier 2a (co-op) |
| 10 | Ranges (min, max, step) for `repath_interval_s`, `repath_move_m`, `lost_fire_s` and `dodge_reaction_s`, and for the new definition fields `lunge_m`, `body_radius_m`, `body_height_m` in `limits.creature`. **Decided 2026-11-30 (systems-designer, designer's standing approval):** `repath_interval_s` 0.1 to 1 step 0.05; `repath_move_m` 0.25 to 4 step 0.25; `lost_fire_s` 1 to 20 step 0.5; `dodge_reaction_s` 0.1 to 0.5 step 0.05 (F4 passes at 0.5); `lunge_m` 0.5 to 4 step 0.1 (live); `body_radius_m` 0.2 to 2 step 0.05 and `body_height_m` 0.5 to 3 step 0.05 (both `restart`, navigation is baked for body sizes; 0.5 keeps the `step_offset` check passing). F3, F4, F5 pass at the defaults (Tuning Knobs). | systems-designer | Done |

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

### Decisions by the designer (2026-11-30, Milestone B reviews)

9. **The spitter throws on its own line-of-fire check (R6), not Perception's
   sight check**; Perception points here.
10. **No limit on how many creatures wind up on one player at once** in the
    MVP; stacked hits are a playtest signal (Edge Cases; Health & Damage,
    Open Questions 8).
11. **A spitter's 11 m aggro needs a clear line to the player**, so it never
    wakes through rock (Perception R4 owns the wake rule; Edge Cases).
12. **A burrower stops roaming at its first stir** (R2; Perception, Open
    Questions 10).
13. **The bite's `lunge_m` stays 2.8 m** (F5), stricter than the creative
    director's 2.4 m so an unslowed walk is caught.
14. **No stun immunity and no rest at the den after waking** in the MVP (Open
    Questions 7 and 9).
15. **Hunters pinning a player in a dead end** are a playtest signal, not a
    rule change (Open Questions 8; Hunter Escalation).
16. Decided 2026-11-30 (designer's standing approval, cross-GDD review C9,
    option a): **a sleeping creature cannot be drilled.** Mining treats it like
    rock (its R3), so the den-side load check is not the only guard: a
    sleeping roamer reached away from its den gives no contact, no stun and no
    noise. Contact waking a creature (option b) would be a new rule and was not
    taken.
