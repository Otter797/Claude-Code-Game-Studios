# Melee Combat & Bosses

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-30 (gate-concern fixes, cross-GDD review r2: report-only keys apply `restart (report only)` (Info)); 2026-11-29 (save change approved by the designer and made in Save & Load, format version 3)
> **Last Verified**: 2026-11-29
> **Implements Pillar**: Pillar 3 (Bright world, real stakes), Pillar 2 (Risk is a choice), Pillar 1 (The haul is the heartbeat), Pillar 4 (Three trades, one fortune)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-29 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: every enemy and boss attack has a wind-up of at least 0.6 s with a visible tell, no single hit exceeds Health & Damage's cap (F3), and a boss never leaves its arena, so retreat is always a choice (R9). Pillar 1: kills drop nothing; fighting is the price of reaching a planet's haul and the boss cache (R11), and dodging spends oxygen, the run's clock (R5, F4). Pillar 3: weapons are carried tools lost on death, and the boss cache is the game's biggest stake. Pillar 4: the cache and planet seams pay in the shared families. No anti-pillar crossed: no timers end a run, no gear is granted.

## Summary

Melee Combat & Bosses is the planet trade: long extraction runs across big
maps where creatures fight up close and one boss guards the richest cache in
the game. It adds a strike verb for carried weapons (a club made from valley
materials and a teal blade from run ore), a held block with a parry at its
start, and a dodge that costs oxygen. Planet creatures have health and can be
killed, but drop nothing; a boss has three phases, telegraphed attacks and an
arena it never leaves. Death costs everything carried, as on every run.

> **Quick reference** — Layer: `Feature` · Priority: `Full Vision` (Tier 3) · Key deps: `Health & Damage, Creature AI, Tools & Gear, Run Flow, Oxygen, Hunter Escalation, Ship & Destination Map`

## Overview

Melee Combat & Bosses is the third trade: "planets are melee extraction runs
with bosses", 30 to 45 minutes, "big maps, melee fights and a boss; highest
stakes, biggest haul", built last (Pillar 4's build order). A planet is a
Ship & Destination Map destination with `trade: planet` whose layout is a
large hand-made map of seams, creature dens and one **boss arena** with the
**boss cache** behind it. The run's rules are Run Flow's: launch, extract at
the ship or die and lose everything carried.

The player fights with a new tool verb, **strike**, on carried weapons that
sit in Tools & Gear's three slots beside the drill and hammer: a **club** made
from rocks and sticks (always re-makeable) and a **Teal blade** (`tool.blade.teal`) made from
run ore. A strike commits: a short wind-up, the hit, a recovery. Holding the
strike makes a **heavy** hit. **Block** (held) takes most of the damage of a
blockable attack from the front, and a block started just before a hit is a
**parry** that staggers the attacker. **Dodge** is a short dash with a moment
of invulnerability that costs oxygen, so every fight spends the run's clock.

Planet creatures (brutes and skitters) are Creature AI definitions with a new
`health` field and die at 0; they drop nothing, so fighting is the price of
the haul, not the haul. The **boss** has three phases, attacks with long,
readable tells, never leaves its arena, and guards a cache of six tier 3
cores and a trophy the player can place at home. Oxygen drains slower in a
planet's thin air, which bounds the long run; Hunter Escalation raises planet
hunters the longer the player stays.

The player meets it as fights they choose to take for seams and the cache,
read by tells and won by timing. The data layer they never see: weapon and
creature fields, boss attack tables and phases, the telegraph and damage
floors, kill-hit bands, and the run-length check.

## Player Fantasy

**"I read it, I waited, and I hit it when it opened up."** The planet is the
game's loud, physical trade: "weighty melee hits" (concept, Sensation) and
"the hard boss finally going down" (the emotional promise).

Framings and their anchor moments:

1. **"Read the tell."** *Moment:* a brute rears back, its arm glowing; the
   player raises the blade at the last instant, the parry rings, the brute
   staggers, and two hits land before it recovers. *Asks of the design:*
   wind-ups at least 0.6 s with a visible tell (F3), a parry window that
   rewards timing (R4).
2. **"The titan's opening."** *Moment:* the boss paws the ground, charges,
   misses as the player dodges sideways, and slams into the arena wall,
   stunned; the player gets three heavy hits in. *Asks:* boss attacks with
   readable openings (R9), phases that change the pattern (F5).
3. **"Leave now or finish it."** *Moment:* the boss at a third of its health,
   the player's ring at 40%, one canister left, a hunter's rumble in the
   distance. *Asks:* a boss that never follows the player out of its arena
   and keeps its damage for the run, so retreat and return is a real choice
   (R9), and oxygen as the fight's cost (R5).
4. **"It's on my wall."** *Moment:* back home, the titan's trophy stands by
   the stash on its plinth. *Asks:* a placeable trophy (R11; Pillar 5: wealth
   you walk through).

Who it is for: the concept's Achievers ("the boss ladder") and Competence
("boss patterns ... are learned; a veteran clears what a beginner can't").
What it must not become: a damage race with no tells, or a loot grind on
kills.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Gameplay; *Combat, damage, health* row (game-designer primary;
systems-designer for formulas, ai-programmer for enemy AI, art-director for
hit feedback), with level-designer added for arenas.

- **game-designer.** Commitment on both sides: the player's wind-up and
  recovery, the enemy's tell and cooldown. Warns: a dodge with no cost makes
  every fight safe; tie it to oxygen.
- **systems-designer.** Damage within Health & Damage's one-hit cap and
  Creature AI's time-to-kill floor; kills per weapon in bands; the planet run
  inside Storms' guarantee (F4).
- **ai-programmer.** Planet creatures reuse Creature AI's wake, chase,
  wind-up and give-up; the boss is one state machine on the host with a
  seeded attack choice.
- **art-director.** Tells are poses and a glow on the attacking limb, never
  only a sound; hit feedback is a short pause (hit-stop) and a flash on the
  target, in the bright style.
- **level-designer.** Arenas are round, bounded, with a wall that punishes a
  charge and an open way out.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) a stamina bar or oxygen: **dodge costs oxygen; strikes and block
cost nothing** (chosen; no new resource on the HUD); (b) loot from kills:
**none** (chosen; Pillar 1: the haul is the point, *major*); (c) a boss that
heals when the player leaves: **no; damage holds for the run** (chosen); (d)
weapons against asteroid creatures and wardens: **no effect** (chosen; the
drill stays the asteroid's tool, wardens stay unharmable); (e) planet run
length: **thin air, drain ×0.3, and per-trade `max_run_s`** (chosen; F4); (f)
"bosses beaten" in the save: **approved by the designer on 2026-11-29**
and made in Save & Load's format version 3 (R14).

**R1. Planet destinations.** A planet is a `dest` definition with `trade:
planet` (Ship & Destination Map, R2), its layout a large hand-made map
(owner: Open Questions 1; a Game Data & Tuning layout record, its R1, kind
`layout`, decided 2026-11-29) naming seams, dens, the ship and exit, safe ground,
recovery points, the **boss arena** (a bounded circle with one entrance) and
the **boss cache** behind it. Every layout keeps the walk-back rule for its
seams (Asteroid World's F1 idea: the walk home from the furthest seam at most
a third of the tank, at the planet's drain) except the cache, which is
deliberately further.

**R2. Weapons.** Tools & Gear gains the verb `strike` and these fields on a
tool: `damage_hp`, `windup_s`, `recovery_s`, `reach_m`, `arc_cos` (the
strike's sweep, as a cone). Two weapons (costs provisional):

| Id | `damage_hp` | `windup_s` / `recovery_s` | `reach_m` | Cost (Crafting) | Recurrence | Price (Economy F4) |
|---|---|---|---|---|---|---|
| `tool.club` | 12 | 0.35 / 0.45 | 2.2 | 3 rock, 6 stick | `per_death` | 0 |
| `tool.blade.teal` | 25 | 0.30 / 0.40 | 2.4 | 4 verdite, 4 seaglass, 2 gild (worth 250; teal-main, amber 70, 28%: Economy R2) | `per_death` | max(250 / 435.4, teal 16 / 18.03) = **0.89 runs** |

Weapons take a tool slot, are lost on death like every carried tool (Tools &
Gear, R10), and are made at the workbench (Crafting). The club keeps the
rebuild promise: a player who lost everything can always fight again. Every
strike's `arc_cos` is 0.5 (about 120°).

**R3. Striking.** A Use Tool press with a weapon equipped starts a strike at
once: the weapon winds up for `windup_s`, then hits every creature or boss
with `health` inside `reach_m` and the arc (F1), then recovers for
`recovery_s`, during which no other strike, block or dodge starts (the
commitment). The strike is **heavy** if Use Tool is still held at
`heavy_hold_s` (0.5 s) after the press, timed on Input's real-time clock from
the press's frame time, as Input times its holds (Input R9's charge-action
rule: the wind-up never waits to learn whether the press is a tap or a hold):
`heavy_mult` (2.0) damage and `heavy_recovery_add_s` (0.4) more recovery.
Both weapons' `windup_s` is shorter than `heavy_hold_s`, so when the hit lands
relative to the heavy check is open (Open Questions).
Input's Use Tool toggle setting does not apply to weapons: a weapon always
reads the press and the held state. A strike, block or dodge pressed during
recovery is buffered by this system (the last press only) and starts the
tick recovery ends; Input buffers nothing. A strike that hits makes a short hit-stop (Visual/Audio). A
strike on something with no `health` (asteroid creatures, wardens, rock) has
no effect beyond a dull clang. Striking makes Perception's noise as a piece
breaking free (`break_noise`) at the hit, so fights wake nearby dens.

**R4. Block and parry.** **Block** (a new held action; provisional defaults:
V on the keyboard and the right mouse button, Input decides, so Tier 3 stays
keyboard-playable) raises the weapon: while held the player moves
at `block_move_share` (0.5) and cannot sprint or strike. A **blockable** hit
whose source is inside the block cone (`block_cone_cos` 0.5, in front) deals
F1's reduced damage. A hit that lands within `parry_window_s` (0.2 s) of the
block starting is a **parry**: 0 damage and the attacker is **staggered** for
`stagger_s` (1.2 s: stops, reels, no attacks; a boss staggers for half). Area
attacks (a slam's ring, a charge) are **unblockable**, always shown with a
ground ring or a line (R9). Block needs a weapon equipped.

**R5. Dodge.** **Dodge** (a new action; provisional: Space, which Input
reserved unbound) dashes `dodge_m` (3 m) over `dodge_s` (0.3 s) in the
movement direction (backwards with none), with `dodge_iframe_s` (0.25 s) in
which no damage is taken, then `dodge_cooldown_s` (0.6 s), measured from
the dodge's end. The distance shrinks with the pack: `dodge_m × (1 −
full_pack_slow × fill)` over the same `dodge_s` (Pack R6; at 15 of 16 slots
1.6 m), and there is no sprinting during a dodge or its cooldown, so chaining
dodge with sprint never outruns the escape checks (Player Controller R5): the
dodge-and-walk cycle averages 4.22 m/s at 15 of 16 slots, not the 5.53 m/s
once quoted for a cycle with sprinting (Player Controller, Open Questions 21).
Each dodge takes
`dodge_oxygen_s` (4 s) from the tank at once (a request to Oxygen; refused
"Not enough air" below 4 s). Dodge works on every run (on asteroids it costs
the same oxygen); it is not allowed while a canister is in use (Oxygen, R5)
or while carrying a full pack's slow (Pack: at full fill) — a full pack is too
heavy to dash.

**R6. Planet creatures.** Creature AI definitions gain an optional `health`
field (hp); a creature with `health` takes strikes and **dies** at 0 (a short
collapse, then removed; it never respawns during the run). Death raises no
loot (Tension b). Two kinds (values provisional; names provisional, writer):

| Field | `creature.brute` | `creature.skitter` |
|---|---|---|
| `health` | 90 | 30 |
| `attack` | swing: `reach_m` 2.6, `windup_s` 0.7, `cooldown_s` 1.8, `damage_hp` 25, blockable | lunge: `reach_m` 3.0, `windup_s` 0.6, `cooldown_s` 1.6, `damage_hp` 12, blockable |
| `move_speed_mps` / roam | 4.0 / Creature AI's roam | 5.0 / roams in a pack of 3 |
| `chase_time_s` / `leash_m` | 20 / 60 | 12 / 40 |
| `senses` | hears, `see_m` 12, cone 0.3, `aggro_m` 5 | hears, `see_m` 8, cone 0.0, `aggro_m` 4 |
| Stun by drill | as Creature AI R7 (the drill still stuns) | as R7 |

Everything else (sleep, wake, chase, give-up, wind-up tells) is Creature AI's
unchanged. Wind-ups show a glow on the attacking limb as well as the pose.

**R7. Being hit.** Every creature and boss hit calls Health & Damage's
`Damage` with cause `swing`, `lunge`, `sweep`, `slam` or `charge` and the
source position (the hit-direction cue). The one-hit cap applies to every
attack (F3). Health never comes back during a run (Health & Damage, R8);
Farming's fed bonus applies at the start.

**R8. The boss.** One boss per planet layout, a `boss` definition (owned
here). The first: `boss.titan` (the Grove Titan; name provisional), `health`
600, inside an arena of radius 18 m. It sleeps at the arena's centre until
the player crosses the arena edge (no Perception: the arena edge is its
trigger, shown by a ring of standing stones), then roars (2 s, no attacks)
and fights. Its attacks, chosen each time with the run seed among those its
phase allows, with `boss_cooldown_s` (2.0 s) between attacks:

| Attack | Tell | Wind-up | Effect | Damage | Blockable |
|---|---|---|---|---|---|
| **Sweep** | Arm drawn back, glowing | 0.9 s | Front arc 120°, 4 m | 30 | Yes |
| **Slam** | Leaps; a ring of 3 m radius lights on the ground at the player's position | 1.2 s | Everyone in the ring | 45 | No |
| **Charge** | Paws the ground; a line paints from it toward the player | 1.0 s | Runs 10 m/s along the line until the arena wall; hits anyone in its 1.5 m wide path | 35 | No |

A charge that hits the arena wall **stuns** the boss for `boss_stun_s` (2.5
s): the opening.

**R9. Phases and the arena.** Phase 1 (health above 66%): sweep and slam.
Phase 2 (66% or less): adds charge. Phase 3 (33% or less): every wind-up and
cooldown ×`phase3_speed_mult` (0.8, wind-ups never below `telegraph_min_s`:
F3). Each phase change is a 1.5 s roar with no attacks. The boss **never
leaves the arena**: a player who steps out is not followed; the boss walks
back to its centre, sleeps, and wakes again when the edge is crossed. It
**keeps its damage** for the run (no healing), so retreat, a canister and a
return are a choice the player makes (Pillar 2). It resets at every run start.

**R10. Defeat.** At 0 health the boss collapses (3 s) and the **cache** door
behind the arena opens. The boss is defeated for this run only; it is back at
the next run (every run starts fresh: Run Flow, Asteroid World R8's rule).

**R11. The cache and the trophy.** The cache holds three `good.core.sun` and
three `good.core.tide` (Stealth & Guard AI's goods, R11 there: 720 worth) and
one `item.trophy.titan` (worth 0, `stack_max` 1). All are carried like
anything else and lost on death. At home the trophy is a placeable piece
(`piece.trophy.titan`, placed from the pack in Build mode like any piece but
costing the trophy item; a request to Building) on a plinth: Pillar 5's
"wealth you see and walk through". Beating the same boss again gives another
trophy, which can be placed too or kept in a stash.

**R12. Planet air.** Oxygen drains at `air_drain_mult` (0.3) of the base rate
on a planet's surface (a per-destination value: Oxygen's revision, which
also carries Stealth & Guard AI's indoor rate). Sprinting, dodging (R5) and
canisters are unchanged. F4 keeps the run bounded.

**R13. Hunters on planets.** Hunter Escalation runs on planets with
`creature.brute` as its hunter definition (a per-destination value: its
revision); its scaled bite must stay within the cap (its own check). The
security level is a heist's only.

**R14. Statistics.** "The hardest bosses beaten" is the concept's long-term
goal: `stats.bossesBeaten` (boss id → count and first play time), in Save &
Load's format version 3 (its R2 and R6; approved by the designer on
2026-11-29), is raised at the run's end if the boss reached 0, whatever the
outcome.

**R15. Determinism and authority.** Host only (ADR-0001), in Session &
Authority's tick: player strikes, blocks and dodges are requests resolved on
the host; creature and boss attacks after Creature AI's order. The boss's
attack choice uses the run seed.

### States and Transitions

The player's combat states:

| State | Can move | Can start | Ends |
|---|---|---|---|
| **Ready** | Yes | Strike, block, dodge | — |
| **Winding up** | Yes, at walk | — | After `windup_s` (or held for heavy) |
| **Recovering** | Yes, at walk | — | After `recovery_s` |
| **Blocking** | At 50% | — (release to strike) | Block released |
| **Dodging** | Dash only | — | After `dodge_s`, then cooldown |

The boss: **Asleep** (centre) → (player crosses the edge) → **Roar** → **Fighting**
(phase 1 → 2 → 3, with a roar at each change) ↔ **Stunned** (charge into the
wall) → **Defeated** at 0 health; Fighting → **Returning** (player outside the
arena) → Asleep. Planet creatures use Creature AI's states plus **Dead**.

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Tools & Gear (9) | Both | The `strike` verb, weapon fields, slots, death loss | Tools & Gear owns tools; this doc sets weapon values |
| Creature AI (20) | Both | `health` field, Dead state, brute and skitter definitions; wake, chase, wind-up; stun by drill | Creature AI owns behaviour |
| Health & Damage (17) | Out | `Damage` with new causes; cap check | Health & Damage |
| Oxygen (19) | Out | Dodge cost; `air_drain_mult` on planets | Oxygen |
| Run Flow (22) | Both | Run states, seed, death, extraction; per-trade `max_run_s` (revised 2026-11-29) | Run Flow |
| Ship & Destination Map (30) | In | `trade: planet` destinations | Ship & Destination Map |
| Hunter Escalation (23) | Out | Planet hunter definition | Hunter Escalation |
| Perception (18) | Out | Strike noise (as `break_noise`) | Perception |
| Player Controller (6), Input (3) | Out | Block and Dodge actions, block move share, dash | Player Controller, Input |
| Crafting (13), Ore & Item Economy (4) | Out | Weapon recipes; trophy item; cache goods | Crafting, Economy |
| Building (11) | Out | The trophy piece | Building |
| Save & Load (7) | Out | `stats.bossesBeaten` (R14) | Save & Load (format version 3) |
| Visual Feedback & Lighting (25), Audio (26), Run HUD (24) | Out | Tells, hit-stop, boss health bar, rings and lines | Their docs |
| Accessibility & Options (29) | Out | Captions for tells; hold-time settings for heavy strikes | Accessibility & Options |

## Formulas

F1 is a run-time rule; F2 to F5 are design checks run by CI on the catalog
(F2 advisory in the balance report; F3 and F4 fail the build; F5 advisory).

### F1. Strike damage and block

The melee_damage formula is defined as:

`out = damage_hp(weapon) × (heavy_mult if heavy, else 1)`
`taken = 0` if parried; `ceil( dmg × (1 − block_share) )` if blocked (blockable, source inside the block cone); else `dmg`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `damage_hp` | int, hp | 1 to 200 | data file (weapon or attack) | Damage of one hit |
| `heavy_mult` | float | 1 to 4 | `tuning.melee` (2.0) | Heavy strike multiplier |
| `block_share` | float | 0 to 1 | `tuning.melee` (0.7) | Share of a blockable hit a block stops |
| `parry_window_s` | float, s | 0.05 to 0.5 | `tuning.melee` (0.2) | From block start, a hit inside it is parried |

**Output Range:** 0 to 400 hp out; taken 0 to the attack's damage.
**Example:** a heavy blade strike: 25 × 2 = **50**. A brute's swing (25)
blocked: ceil(25 × 0.3) = ceil(7.5) = **8**; parried: **0** and the brute
staggers 1.2 s. A slam (45) cannot be blocked: 45.

### F2. Hits to kill (design check)

The kill_hits formula is defined as:

`hits(creature, weapon) = ceil( health / damage_hp(weapon) )`, and the checks
`kill_hits_min(c) ≤ hits(c, best weapon) ≤ kill_hits_max(c)` and
`hits(c, club) ≤ club_hits_max_ratio × hits(c, best weapon)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `health` | int, hp | 1 to 5,000 | data file (creature) | Brute 90, skitter 30 |
| `kill_hits_min`, `kill_hits_max` | int | 1 to 50 | data file (creature: brute 3 to 5, skitter 1 to 2) | Light hits a kill should take with the best weapon |
| `club_hits_max_ratio` | float | 1 to 5 | `tuning.melee` (2.5) | The club may be at most this much slower |

**Output Range:** hits.
**Example:** brute: blade ceil(90 / 25) = **4** (band 3 to 5), club ceil(90 /
12) = **8** = 2.0 × 4 ≤ 2.5 × 4. Skitter: blade **2**, club **3**.

### F3. Tells and the cap (design check)

The attack_telegraph formula is defined as:

`windup_s(a) × (phase3_speed_mult if it applies) ≥ telegraph_min_s` and `damage_hp(a) ≤ one_hit_max_share × max_health` for every creature and boss attack `a`;
`t_kill = windup_s + (ceil(max_health / damage_hp) − 1) × (windup_s + cooldown_s) ≥ time_to_kill_min_s` for each creature kind (Creature AI's F1)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `telegraph_min_s` | float, s | 0.3 to 2 | `tuning.melee` (0.6) | Shortest wind-up of any attack |
| `phase3_speed_mult` | float | 0.5 to 1 | `tuning.melee` (0.8) | Phase 3 speed-up |
| `one_hit_max_share`, `max_health` | — | — | Health & Damage (0.5, 100) | The cap: 50 hp |
| `time_to_kill_min_s` | float, s | — | Creature AI (6) | |

**Output Range:** pass or fail.
**Example:** the slam in phase 3: 1.2 × 0.8 = 0.96 ≥ 0.6, and 45 ≤ 50, pass;
the sweep in phase 3: 0.9 × 0.8 = 0.72 ≥ 0.6. The skitter's lunge: 0.6 ≥ 0.6.
Brute time to kill: 0.7 + (4 − 1) × (0.7 + 1.8) = **8.2 s** ≥ 6, pass.

### F4. A planet's longest run (design check)

The planet_longest_run formula is defined as:

`t_max_planet = oxygen_tank_s × (1 + canister_carry × canister_refill) / air_drain_mult + max_health / suffocate_hp_per_s` (the suffocation window at 0 oxygen, as Oxygen's F2), and the check `t_max_planet ≤ max_run_s(planet) < interval_min_s`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `air_drain_mult` | float | 0.2 to 1 | data file (destination; planets 0.3) | Drain on a planet's surface |
| `max_run_s(planet)` | float, s | — | Run Flow (requested: per trade; planet 2,700) | Longest planet run |
| others | | | Oxygen, Storms | As Stealth & Guard AI's F5 |

**Output Range:** seconds, worst case (no sprinting or dodging).
**Example:** 420 × 1.9 / 0.3 + 100 / 12 = 2,660 + 8.33 = **2,668 s** (44.5
minutes) ≤ 2,700 < 3,000, pass:
the concept's "30 to 45+ minutes", and Storms' guarantee (at most one storm
per run) holds. With a single `max_run_s` of 2,700, First-Run Guidance's F5
(3,000 − (1,200 + 2,700) = −900) fails, so this doc asks Run Flow for a
per-trade `max_run_s` (mining 900, heist 1,800, planet 2,700), with First-Run
Guidance's check reading mining's (the first run is a mining run) and Storms'
reading the largest (Open Questions 3). Each dodge costs 4 s of tank: a fight
with 10 dodges costs 40 s, about 2.2 minutes of planet walking.

### F5. Boss phases and fight length (design check)

The boss_fight formula is defined as:

`phase = 1 + [hp ≤ 0.66 × health] + [hp ≤ 0.33 × health]`
`t_boss(weapon) = ceil( health / damage_hp(weapon) ) × (windup_s + recovery_s) / uptime_ref`, and the check `boss_fight_min_s ≤ t_boss(best) ` and `t_boss(club) ≤ boss_fight_max_s`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `health` | int, hp | 100 to 5,000 | data file (boss: titan 600) | Boss health |
| `uptime_ref` | float | 0.05 to 1 | `tuning.melee` (0.25) | Share of a fight spent striking (the rest dodging, blocking, waiting for openings) |
| `boss_fight_min_s`, `boss_fight_max_s` | float, s | 10 to 600 | `tuning.melee` (60, 180) | The target band |

**Output Range:** phase 1 to 3; seconds.
**Example:** blade: ceil(600 / 25) × 0.7 / 0.25 = 24 × 2.8 = **67.2 s** ≥ 60;
club: ceil(600 / 12) × 0.8 / 0.25 = 50 × 3.2 = **160 s** ≤ 180. Both pass.
Heavy strikes in the charge stun (2.5 s) shorten the real fight.

## Edge Cases

- **If the player and an enemy hit each other in the same tick**: both
  apply, in Session & Authority's order (player requests first); a parry
  needs the block started at least one tick before the hit.
- **If a strike hits several creatures**: each in the arc and reach takes the
  damage (cleave), in creature id order.
- **If the player dodges into a slam ring**: invulnerable during
  `dodge_iframe_s` only; standing in the ring when the slam lands after the
  i-frames still hits.
- **If the player leaves the arena mid-phase**: the boss returns and sleeps
  with its health and phase kept; re-entering triggers a 2 s roar again.
- **If the player dies in the arena**: Run Flow's death; the cache stays shut;
  the boss resets at the next run.
- **If the player extracts right after the defeat without opening the cache**:
  the cache's goods are left (Economy: left in the world); the defeat still
  counts for R14.
- **If the pack is full at the cache**: goods drop as pickups at the cache.
- **If a hunter enters the arena**: allowed; the boss ignores creatures and
  creatures ignore the boss; both can hit the player.
- **If the boss's charge would leave the arena** (a gap in the wall): the
  arena is validated closed except its entrance, which is too narrow for the
  boss; a charge toward the entrance stops at the edge.
- **If the player blocks with the club against a sweep**: the block works with
  any weapon (block share is the player's, not the weapon's).
- **If a strike is started while sprinting**: sprinting ends; strikes, block
  and dodge follow Tools & Gear's R9 (no tool use while sprinting).
- **Degenerate strategy: cheese the boss from outside the arena.** Strikes
  need reach (2.4 m) and the boss sleeps at the centre (18 m in); nothing
  reaches it from outside.
- **Degenerate strategy: hit-and-run with canisters.** Allowed and costly:
  each retreat spends tank, canisters and hunter time.
- **Degenerate strategy: avoid all fights.** Allowed where the layout permits
  (Pillar 2); the richest seams and the cache are behind dens and the boss.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What it needs | Status |
|---|---|---|---|
| Health & Damage (17) | Hard | `Damage`, causes, cap | Designed |
| Creature AI (20) | Hard | Definitions, behaviours, `health` and Dead (revised 2026-11-29) | Designed (revised 2026-11-29) |
| Tools & Gear (9) | Hard | `strike` verb and weapon fields (revised 2026-11-29), slots, death loss | Designed (revised 2026-11-29) |
| Run Flow (22) | Hard | Run states; per-trade `max_run_s` (revised 2026-11-29) | Designed (revised 2026-11-29) |
| Oxygen (19) | Hard | Dodge cost; `air_drain_mult` (revised 2026-11-29) | Designed (revised 2026-11-29) |
| Hunter Escalation (23) | Soft | Planet hunter definition (revised 2026-11-29) | Designed |
| Ship & Destination Map (30) | Hard | `trade: planet` destinations | Designed |
| Game Data & Tuning (1) | Hard | The `boss`, `dest` and `tool` definitions, `tuning.melee`, validation | In Review |
| Stealth & Guard AI (33) | Soft | The tier 3 cores (its R11) | Designed |
| Player Controller (6), Input (3) | Hard | Block and Dodge actions (revised 2026-11-29) | Designed (revised 2026-11-29) |
| Crafting (13), Ore & Item Economy (4), Building (11) | Hard | Weapon recipes, trophy item and piece | Designed / In Review (revised 2026-11-29) |

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it uses |
|---|---|---|
| Run HUD (24), Visual Feedback & Lighting (25), Audio (26) | Hard | Boss bar, tells, hit-stop, rings and lines |
| Accessibility & Options (29) | Soft | Captions for tells; heavy strike under the hold multiplier |
| Co-op Sessions (32) | Soft (later) | Boss targeting and health scaling with crew size |

The systems index lists Health & Damage, Creature AI and Tools & Gear for row
34; Run Flow, Oxygen, Ship & Destination Map, Player Controller and Input are
dependencies too (Open Questions 8).

## Tuning Knobs

### This system's tuning set: `tuning.melee`

| Knob | Type | Default | Min | Max | Step | Unit | Applies | Too low | Too high | Source |
|---|---|---|---|---|---|---|---|---|---|---|
| `heavy_mult` | float | 2.0 | 1 | 4 | 0.1 | share | live | Heavy is never worth it | Light strikes pointless | F1 |
| `heavy_hold_s` | float | 0.5 | 0.2 | 1.5 | 0.05 | s | live | Accidental heavies | Heavy feels sluggish | R3 (scaled by Accessibility's hold multiplier) |
| `heavy_recovery_add_s` | float | 0.4 | 0 | 1.5 | 0.05 | s | live | Heavy has no risk | Heavy is a trap | R3 |
| `block_share` | float | 0.7 | 0 | 1 | 0.05 | share | live | Blocking is useless | Blocking replaces dodging | F1 |
| `block_cone_cos` | float | 0.5 | −1 | 1 | 0.05 | cos | live | Blocks from behind | Must face perfectly | R4 |
| `block_move_share` | float | 0.5 | 0.2 | 1 | 0.05 | share | live | Blocking roots the player | Free movement while blocking | R4 |
| `parry_window_s` | float | 0.2 | 0.05 | 0.5 | 0.01 | s | live | Parry is pixel-perfect | Every block parries | F1 |
| `stagger_s` | float | 1.2 | 0.3 | 3 | 0.1 | s | live | Parry gives nothing | Parry locks enemies down | R4 |
| `dodge_m`, `dodge_s` | float | 3, 0.3 | 1, 0.1 | 6, 0.8 | 0.1 | m, s | live | — | — | R5 |
| `dodge_iframe_s` | float | 0.25 | 0 | 0.6 | 0.01 | s | live | Dodging through attacks impossible | Dodge ignores everything | R5 |
| `dodge_cooldown_s` | float | 0.6 | 0 | 3 | 0.1 | s | live | Dodge spam | Dodge feels stuck | R5 |
| `dodge_oxygen_s` | float | 4 | 0 | 20 | 0.5 | s | live | Dodging is free | Players never dodge | R5, F4 |
| `telegraph_min_s` | float | 0.6 | 0.3 | 2 | 0.05 | s | restart (CI) | Unreadable attacks | Fights are slow | F3 |
| `phase3_speed_mult` | float | 0.8 | 0.5 | 1 | 0.05 | share | live | F3 fails | Phase 3 feels the same | R9, F3 |
| `boss_cooldown_s` | float | 2.0 | 0.5 | 5 | 0.1 | s | live | Relentless boss | No pressure | R8 |
| `boss_stun_s` | float | 2.5 | 0.5 | 6 | 0.1 | s | live | No opening | Charge is a free win | R8 |
| `club_hits_max_ratio` | float | 2.5 | 1 | 5 | 0.1 | share | restart (report only) | — | — | F2 |
| `uptime_ref`, `boss_fight_min_s`, `boss_fight_max_s` | float | 0.25, 60, 180 | 0.05, 10, 10 | 1, 600, 600 | — | share, s, s | restart (report only) | — | — | F5 |

### Knobs on definitions

Weapon fields (R2); creature `health`, attacks and senses (R6); boss health,
attack table and arena radius (R8); `air_drain_mult` and the hunter
definition on each planet destination; kill-hit bands per creature.
**Apply** (Game Data & Tuning R1, required per field): weapon, creature and
boss numbers are `live` in development builds; a strike, attack or phase
already started keeps the values it started with (R12); `air_drain_mult` is
`next_run`; arena radius is layout data (restart-only).

### Knobs owned elsewhere (pointed to)

`max_health`, `one_hit_max_share` (Health & Damage); `time_to_kill_min_s`
(Creature AI); oxygen values (Oxygen); `max_run_s` (Run Flow); worth and
costs (Economy, Crafting).

## Visual/Audio Requirements

| Event | Visual | Audio |
|---|---|---|
| Strike | Weapon swing in view; on a hit a 60 ms hit-stop, a white flash on the target and a small knock-back pose (no knock-back movement) | A weighty thud, heavier for heavy strikes |
| Heavy charge | The weapon glows warm while held past `heavy_hold_s` | A rising hum |
| Block / parry | Weapon raised across the view; a parry flashes and rings | A clank; a bright ring for a parry |
| Dodge | A quick lateral camera move (Reduce motion: a fade-slide); a puff of breath on the ring | A short breath and a whoosh |
| Enemy tells | Attacking limb glows during the wind-up, plus the pose (art-director: never only a sound) | A rising growl per kind |
| Boss | Large, rounded, mossy titan in the bright style; a health bar with three phase notches; slam rings and charge lines in Threat Magenta | Roar on wake and each phase; heavy footfalls |
| Creature death | A collapse and a puff of spores; the body fades after 3 s | A falling thud |
| Trophy at home | A plinth with the titan's carved mask, saturated amber details | — |

## Game Feel

- **Weight before speed.** A strike is slower than a click; the hit-stop
  makes each landed hit felt. Committing is the skill.
- **Every attack is fair.** A hit the player takes should always look like
  one they could have blocked, dodged or walked out of.
- **The parry is the hero moment.** Timing it should feel great; missing it
  still gives a block.
- **The boss is a dance with a clock.** The ring draining during the fight
  is the tension; the charge stun is the release.

## UI Requirements

1. **Boss health bar** at the top of the Run HUD while the arena is active,
   with phase notches at 66% and 33% and the boss's name.
2. **No enemy health bars** on regular creatures (as the MVP: art bible); a
   creature's state shows in its pose.
3. **Dodge cost** on the oxygen ring: a 4 s notch flashes on each dodge;
   "Not enough air" on refusal.
4. **Off-screen tells**: the hit-direction cue fires at a wind-up's start
   for an attacker behind the player.
5. **Captions** (Accessibility & Options): "[Brute winding up, left]",
   "[Titan slam, ahead]".
6. **Controls hint** for Block and Dodge the first time a weapon is
   equipped (a First-Run Guidance tip request).

## Cross-References

| This doc's rule | Refers to | Their section | File |
|---|---|---|---|
| R2, R3 | Tools & Gear | R4 (slots), R8 (use), R9, R10 (death loss) | [tools-and-gear.md](tools-and-gear.md) |
| R6, F3 | Creature AI | R1 to R5, R7; F1 | [creature-ai.md](creature-ai.md) |
| R7, F3 | Health & Damage | R3, R6, R8 | [health-and-damage.md](health-and-damage.md) |
| R5, R12, F4 | Oxygen | R2, R5 | [oxygen.md](oxygen.md) |
| R1, F4 | Run Flow | R5, R13; F2 | [run-flow.md](run-flow.md) |
| R13 | Hunter Escalation | R1 to R7 | [hunter-escalation.md](hunter-escalation.md) |
| R11 | Stealth & Guard AI | R11 (goods) | [stealth-and-guard-ai.md](stealth-and-guard-ai.md) |
| R14 | Save & Load | R2 | [save-and-load.md](save-and-load.md) |
| F4 | Storms, First-Run Guidance | Storms R9, F3; First-Run F5 | [storms.md](storms.md), [first-run-guidance.md](first-run-guidance.md) |

## Acceptance Criteria

1. **GIVEN** the teal blade, **WHEN** a light strike hits a brute, **THEN** it
   loses 25; a heavy strike (held 0.5 s), 50. *Logic.*
2. **GIVEN** a brute at 90, **WHEN** struck four times with the blade, **THEN**
   it dies on the fourth and drops nothing. *Logic.*
3. **GIVEN** a brute's swing (25) and the player blocking facing it, **THEN**
   8 damage; with the block started 0.1 s before the hit, 0 and the brute
   staggers 1.2 s. *Logic.*
4. **GIVEN** a slam ring and the player blocking inside it, **WHEN** it lands,
   **THEN** 45 damage (unblockable). *Logic.*
5. **GIVEN** a dodge, **THEN** the tank falls by 4 s at once, the player moves
   3 m in 0.3 s, and a hit during the first 0.25 s deals nothing. *Logic.*
6. **GIVEN** 3 s of tank left, **WHEN** Dodge, **THEN** refused "Not enough
   air". *Logic.*
7. **GIVEN** a strike on an asteroid burrower or a warden, **THEN** no damage
   and a clang. *Logic.*
8. **GIVEN** the catalog, **WHEN** the Melee CI test runs, **THEN** F3 passes
   for every attack (shortest 0.6 s; largest 45 hp; brute time to kill 8.2 s),
   F4 gives 2,668 s and fails above `max_run_s(planet)`, and the balance report
   prints F2 (brute 4 and 8) and F5 (67.2 s and 160 s). *Logic.*
9. **GIVEN** the boss at 400 of 600, **THEN** it is in phase 2 and may charge;
   at 198, phase 3 with wind-ups ×0.8. *Logic.*
10. **GIVEN** a charge that reaches the arena wall, **THEN** the boss is
    stunned 2.5 s. *Integration.*
11. **GIVEN** the player leaves the arena with the boss at 300, **WHEN** they
    return, **THEN** it roars and fights at 300. *Integration.*
12. **GIVEN** the boss at 0, **THEN** the cache opens holding three sun cores,
    three tide cores and a trophy. *Logic.*
13. **GIVEN** a trophy in the pack at home in Build mode, **WHEN** placed,
    **THEN** the trophy piece stands and the item leaves the pack. *Integration.*
14. **GIVEN** a planet, **WHEN** 100 s pass walking, **THEN** the tank falls by
    30 s. *Logic.*
15. **GIVEN** the same seed and inputs, **WHEN** a boss fight is replayed,
    **THEN** the attack order matches. *Logic.*
16. **GIVEN** each tell, **WHEN** captured, **THEN** retained screenshots show
    the glowing limb, the slam ring and the charge line. *Visual.*
17. **GIVEN** a death in the arena with a blade and the trophy carried,
    **THEN** both are lost and the boss resets next run. *Integration.*

## Open Questions

| # | Question | Owner | Due |
|---|---|---|---|
| 1 | **Who owns planet layouts** (as for moons: Stealth & Guard AI's Open Questions 1). A shared "run layouts" owner for asteroids, moons and planets may be simplest. | producer, level-designer | Before Tier 3 planning |
| 2 | ~~**Save change**~~ **Resolved 2026-11-29:** the designer approved it; Save & Load's format version 3 adds `stats.bossesBeaten` with a `2 → 3` migration (R14). | Designer, Save & Load | Done |
| 3 | **Per-trade `max_run_s`** (mining 900, heist 1,800, planet 2,700), with First-Run Guidance's F5 reading mining's and Storms' guarantee the largest. The same request as Stealth & Guard AI's Open Questions 3. **Resolved 2026-11-29: Run Flow's later-tier additions make `max_run_s` per trade; Storms reads the largest and First-Run Guidance mining's.** | Run Flow, First-Run Guidance, Storms | Done |
| 4 | **No loot from kills** (a *major* decision on the designer's behalf). Revisit if planets feel unrewarding between seams. | Designer | Designer's review |
| 5 | **Requested revisions**: Tools & Gear (`strike` verb, weapon fields), Creature AI (`health`, Dead, two kinds), Oxygen (dodge cost, `air_drain_mult`), Player Controller and Input (Block, Dodge and their keys), Hunter Escalation (planet hunter), Building (trophy piece), Crafting (two recipes), Run HUD (boss bar). **Resolved 2026-11-29: Tools & Gear, Creature AI, Oxygen, Player Controller, Input (Block on right mouse, Dodge on Space), Hunter Escalation, Building, Crafting, Run HUD and Health & Damage carry the additions.** | Owners | Done |
| 6 | **More bosses and weapons**: a boss per planet and a weapon tier ladder (Tools & Gear's gear tiers). Each boss must pass F3 and F5. | game-designer | Tier 3 planning |
| 7 | **Co-op**: boss health and targeting with a crew; revive. The co-op ADR. | Co-op Sessions | Tier 2a |
| 8 | **Index row 34 dependencies**: add Run Flow, Oxygen, Ship & Destination Map, Player Controller and Input. **Resolved 2026-11-29: the systems index row lists them.** | producer | Done |
| 9 | **Melee under netcode** is a named technical risk (concept): host-resolved strikes need latency hiding for guests. | technical-director | Co-op ADR |
| 10 | **Heavy strike timing (from Input's review, 2026-11-29).** R3 now starts the wind-up on press and makes the strike heavy if Use Tool is still held at `heavy_hold_s` (0.5 s), but both weapons wind up in less (0.35 s, 0.30 s). Either the hit waits for the heavy check, or the heavy check comes earlier, or the wind-up lengthens while held. | game-designer | Tier 3 planning |

### Decisions taken on the designer's behalf (2026-11-29, autonomous mode)

1. Kills drop nothing; fights are the price of the haul. *Major.*
2. Dodge costs oxygen; strikes and block cost nothing; no stamina bar.
3. The boss never leaves its arena and keeps its damage for the run.
4. Weapons do nothing to asteroid creatures and wardens.
5. Planet air drains oxygen at 0.3; Run Flow is asked for a per-trade `max_run_s`.
6. Two weapons (a valley club and a teal blade), two creatures, one boss with three attacks and three phases.
7. The cache pays six tier 3 cores and a placeable trophy.
8. "Bosses beaten" needs a save change; proposed and left to the designer, who approved it on 2026-11-29 (made in Save & Load's format version 3).
