# Asteroid World

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-29 (later-tier additions requested by Ship & Destination Map)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 1 is served by rules: value rises with depth, enforced by validation (R3, F2), the richest ore is placed furthest from the exit, and the asteroid holds about seven packs so the pack fills first (F2). Pillar 2 by a walk home capped at a third of a tank (F1), dens that can be scouted (R4), the beacon visible from every zone entrance (R5), and no falls or traps (R6). Pillar 3 by the Deep holding the best ore among eight dens. Pillar 4's link by both families at every depth with a branch leaning each way (R3). Looked hardest for an unreadable death: none on the ground; the danger is creatures and hunters, owned elsewhere. Concern noted, not blocking: a fixed layout may wear thin over many runs (Open Questions, 7).

## Summary

Asteroid World is the one hand-made asteroid the first game's runs go to: seven
zones from a safe, sunlit landing area with the ship to a dark Deep, with 29
ore seams and 18 creature dens placed so that value, danger and darkness rise
together with distance from the exit. It owns where everything is (seams,
dens, ship, exit, bounds, recovery points) and checks the layout so the walk
home from the furthest seam takes at most a third of a tank. It exists to make
"one more seam or leave now" a decision the player can read.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Game Data & Tuning, Ore & Item Economy`

## Overview

Asteroid World is the one hand-made asteroid the player runs to in the first
game: the place, not what happens in it. It is a chain of seven zones from a
sunlit, safe landing area where the ship stands, through mid zones of boulders
and sun shafts, to a dark Deep where the richest ore is the only colour. It
decides where every ore seam is, which ore each holds and how many pieces;
where each creature's den is; where the ship and its exit are; the zones, their
depth and their light; the bounds and the points a stuck player is returned
to. Mining drills the seams, Creature AI wakes what sleeps in the dens, Run
Flow starts and ends the run, and Hunter Escalation raises what comes the
longer the player stays; all of them ask this system *where*.

The player meets it as a route and a gradient: every step away from the ship is
richer ore, more dens and less light, and every step back is a step towards
the cream beacon (art bible, Section 6: "Darker rock means richer and riskier,
everywhere, with no exceptions"). That gradient is what makes "one more seam or
leave now" (the MVP's core hypothesis) a decision the player can read. The
layout starts from the browser prototype's, which passed the tension retest
(`prototypes/star-haul/REPORT.md`), with its ores renamed to Ore & Item
Economy's two families.

Like Home Valley, everything the rules need is baked from the scene into one
layout record (ADR-0001: rules are plain C#; the host never reads the scene).
Nothing about the asteroid is saved: every run starts on a fresh asteroid.

## Player Fantasy

**The rock pulls you in.** From the ship's ramp the player can see the pale
Shallows and, far off, the dark mouth of the Deep. The first seams are cheap
and safe; every seam further out glints brighter, and the light thins. Deep in
the dark, a sunstone seam is the only colour in view, a den's scored rock is
two steps away, the pack is half full and the oxygen ring reads a third.
Somewhere behind, the cream beacon is still there. That is the moment: greed
against the walk back, and both are readable.

*Pillar 1*: "Every system exists to make loot more desirable or getting it home
more tense." The richest ore is placed furthest from the exit.
*Pillar 2*: "Danger is always readable and can be scouted before it is lethal."
Dens are marked by claw scoring and stains, zones darken with depth, and the
walk back from the deepest seam is short enough to plan.
*Pillar 3*: "It looks friendly and colourful; it plays seriously." A bright,
sunlit rock whose Deep can keep everything the player carries.

Specialist lens (creative direction, in-session; framing **Direct**, the
recommended option for a Gameplay system). Three framings were weighed:

1. **"The rock pulls you in"** (chosen): a gradient of greed against the walk
   back. Asks of the design: value and danger rising together with depth; the
   way out always known; a return walk short enough to judge.
2. **"Scout the unknown"**: a new rock each run, read fresh. Rejected for the
   MVP: the prototype's fixed layout passed the retest, and variety arrives
   with several asteroids (Tier 1a); its good part survives as dens and
   hunters the player cannot fully predict.
3. **"My mine"**: learning one rock until it is home ground. Kept as a side
   effect of a fixed layout, not the lead: mastery of the map must not remove
   the bet, which is why danger comes from creatures and hunters, not from
   unknown ground.

The player should never feel lost, never die to ground they could not read,
and never find the richest seam next to the ship.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Gameplay; the system is a place, so the *Level/world systems* row:
game-designer primary, level-designer and world-builder supporting; the
systems index also assigns art-director, so its view is added.

- **game-designer.** The asteroid's job is the gradient: value, danger and
  darkness rising together, and a route back that the player can price in
  oxygen. Decisions it must create: which branch (amber-leaning or
  teal-leaning), how deep, when to turn back. Warns: a seam of top ore near the
  ship removes the bet.
- **level-designer.** A chain of zones with one side branch and one choke (the
  arch); landmarks every zone so the player is never lost; sightlines broken by
  boulders in mid zones (cover for both sides); the Deep tight and dark.
  Warns: no V-crevices or pits without a way out on walkable ground (Player
  Controller, Open Questions 11); the beacon visible from every zone entrance.
- **world-builder.** Nobody built the asteroid: no architecture, only rock;
  only the ship is straight-edged (art bible, Section 6). Zone names are plain
  and descriptive, provisional. Creature ground shows claw scoring and burrow
  mouths; spitter perches show dark stains, never magenta.
- **art-director.** Light carries depth: warm sun at the landing area, shafts
  in the mid zones, no sun in the Deep (helmet lamp only); rock at or below 20%
  saturation; ore is the only gloss.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) a fixed layout every run (prototype-proven) or seeded variation
of seam contents: **fixed** in the MVP, variation deferred to Tier 1a's several
asteroids (chosen); (b) edges that drop into the void (a fall kills) or
bounding walls (a fall cannot happen on purpose): **bounding walls**, since a
death the player could not read breaks Pillar 2 (chosen); (c) ore families
mixed evenly in every zone, or a branch that leans each way: **the Shelf leans
amber, Midfield leans teal**, so what the home needs decides the route
(chosen); (d) lower gravity on the asteroid (Player Controller, Open Questions
4): **no, 9.81 in both places** for the MVP (chosen).

**R1. One asteroid, hand-made.** The first game has exactly one asteroid,
authored by hand (no procedural generation), the same for every profile and
every run. Its walkable ground is a chain of zones about 280 m from end to end
and up to 120 m wide, with rock walls and spires rising around it.

**R2. Zones.** Each zone is a `zone` definition (Game Data & Tuning, R2; owned
here) and an area of the layout. In order from the ship:

| Id | Name (provisional) | Depth | Light | Role | Seams | Pieces | Dens |
|---|---|---|---|---|---|---|---|
| `zone.landing` | Landing | 0 | landing | The ship, the exit, safe ground (R5); a few poor seams | 4 | 13 | 0 |
| `zone.shallows` | The Shallows | 1 | landing | Open, pale, tier-1 ore; the first den | 3 | 13 | 1 |
| `zone.arch_pass` | Arch Pass | 1 | mid | The choke: a natural arch between two pillars; the first tier-2 seam | 2 | 7 | 1 |
| `zone.midfield` | Midfield | 2 | mid | Wide, boulders, teal-leaning tier 2 | 7 | 29 | 4 |
| `zone.shelf` | The Shelf | 2 | mid | Raised side branch off Midfield, amber-leaning tier 2 | 3 | 13 | 2 |
| `zone.ridge` | The Ridge | 2 | mid | Narrow crest into the Deep | 2 | 7 | 2 |
| `zone.deep` | The Deep | 3 | deep | Sunken, dark, tight; tier-2 and the only tier-3 seams | 8 | 29 | 8 |

Totals: 29 seams, 111 pieces, 18 dens. A `zone` definition carries its name,
`depth` (0 to 3), `light` (`landing`, `mid`, `deep`: the art bible's
Section 2 states, used by Visual Feedback & Lighting) and `visit_share` (F3).
Which zone a point is in comes from the layout's zone areas (R9); where two
areas meet, the deeper zone wins.

**R3. Seams.** A seam is a fixed place in the layout (scene content baked into
the record, like Home Valley's gather spots; not a definition kind) with an
id, an ore id, a piece count, a position and a facing. Ore by zone:

| Zone | Seams (ore × pieces) |
|---|---|
| Landing | ochre 3, seaglass 3, ochre 3, seaglass 4 |
| The Shallows | seaglass 4, ochre 4, seaglass 5 |
| Arch Pass | seaglass 4, gild 3 |
| Midfield | verdite 4, verdite 4, gild 4, verdite 5, ochre 5, seaglass 4, verdite 3 |
| The Shelf | gild 5, gild 4, ochre 4 |
| The Ridge | verdite 4, gild 3 |
| The Deep | verdite 4, gild 5, verdite 4, gild 4, sunstone 3, tidestone 3, sunstone 3, tidestone 3 |

(`ore.ochre`, `ore.gild`, `ore.sunstone` are amber tiers 1 to 3; `ore.seaglass`,
`ore.verdite`, `ore.tidestone` teal tiers 1 to 3: Economy, R2.) Rules every
layout must meet (checked by validation, R9):

- **Depth ranks value.** A seam's ore tier is at most its zone's depth plus
  one, and tier 3 appears only at depth 3 (so tier 1 anywhere, tier 2 from the
  Shallows' depth on, tier 3 only in the Deep). No zone's average worth per
  piece is below a shallower zone's (F2).
- **Both families everywhere it matters.** Every depth from 1 to 3 has seams of
  both families; across the asteroid each family's share of expected haul
  worth is between 40% and 60% (F3: 50% / 50% with these values).
- Mining owns drilling, the pieces breaking free and the empty, cracked socket
  a mined seam leaves (art bible, Section 6). A seam does not refill during a
  run.

**R4. Dens.** A den is a fixed place in the layout with an id, a creature id
(a `creature` definition owned by Creature AI) and a position. Asteroid World
decides how many and where; Creature AI decides what the creature does, how
far it roams and when it wakes (with Perception). Placement rules:

- No den within `safe_radius` + `den_clear_m` of the ship (R5), so nothing
  sleeps at the edge of safety.
- Dens grow with depth: none at depth 0, one or two per zone at depth 1, two
  to four at depth 2, eight in the Deep (R2's table).
- **Drilling is a bet** (concept, Moment-to-Moment): at least `den_cover_min`
  of the seams at depth 1 or more lie within Perception's `hear_radius` of a
  den (F5).
- The ground a den's creature uses shows claw scoring and burrow mouths; a
  perch shows dark stains (art bible, Section 6), so a den can be scouted.
- Which creature each den holds is a Creature AI decision recorded in the
  layout; the prototype's mix (burrowers everywhere, spitters from Midfield on)
  is the starting point.

**R5. The landing area, the ship and the exit.** The landing zone holds:

- **The ship**, the only straight-edged, made thing on the asteroid, with its
  cream beacon visible from the entrance of every zone (validated, R9).
- **The landing point**: where the player is placed when the run starts
  (Player Controller, R9), on the ship's ramp, facing out over the Shallows.
- **The exit volume** at the foot of the ramp. Run Flow owns what using it
  does (extraction); this system owns where it is.
- **Safe ground**: the area within Run Flow's `safe_radius` (34 m) of the
  ship's centre. Creature AI keeps creatures out of it and Hunter Escalation
  never raises a hunter in it; this system supplies the test `IsSafe(point)`.
  The landing area is flat and open with long sightlines (art bible,
  Section 6).

**R6. Bounds and edges.** The player cannot leave the asteroid or fall off it.
Every edge of walkable ground meets a wall or slope steeper than Player
Controller's `slope_limit_deg` (45°), rising at least `edge_wall_min_m` (4 m),
with an invisible wall following its crest as a backstop. A kill height below
the lowest walkable point catches falling through the ground. There is no void
to fall into. No walkable area holds a V of two slopes steeper than
`slope_limit_deg` or a pit deeper than Player Controller's `step_offset`
without a way out (Player Controller, Open Questions 11; validated, R9). The
asteroid's gravity is the same as the valley's (9.81, Player Controller).

**R7. Recovery points.** The layout names recovery points along the walkable
route, no two consecutive points more than `recovery_spacing_max_m` (30 m)
apart by walking distance, none on safe ground except the landing point
itself. A player outside the bounds, below the kill height or caught by
Player Controller's stuck rule is placed at the point chosen by F4: the
nearest one by straight distance that is not within `recovery_clear_m` of an
awake creature. **While any creature is chasing the player**, the rule is
different: the nearest point that is not closer to the ship by walking
distance than the player's last position, ignoring the clearance, so neither
the fallback nor leaving the bounds can be a free trip home or shake a
pursuer (Player Controller, Open Questions 11). Because points are close together, a recovery never carries
the player meaningfully closer to the ship (Player Controller: "never a free
trip to the ship while a creature hunts the player"). Whether the pause menu
offers a return on a run, and whether it is refused while hunted, belongs to
Run Flow (Open Questions, 2).

**R8. Every run starts fresh.** At the start of a run the asteroid is loaded
from the layout record: every seam full, every den's creature asleep in its
den, no loose ore, no hunters. Nothing about the asteroid is saved (an
abandoned run's asteroid is gone; Save & Load handles the run, ADR-0002). The
asteroid has no randomness of its own; creatures and hunters bring theirs.

**R9. The layout is data.** Everything the Simulation needs is baked from the
authored scene into one layout record at authoring time, loaded with the
catalog: zone areas (2D outlines on the ground plane) and their zone ids;
seams (id, ore, pieces, position, facing); dens (id, creature, position); the
ship's position, the landing point and the exit volume; recovery points; the
bounds and kill height; and the walking route graph used by F1, F4 and F5.
Creatures' walkable surface is baked as navigation data from the same scene
(Unity's AI Navigation); whether the host queries it with the scene loaded or
from baked data is an ADR question (Open Questions, 1). A validation step
checks the record against R2 to R7 and F1, F2, F3 and F5, and refuses to ship a
layout that breaks them (Acceptance Criteria). The record is a Game Data &
Tuning layout record (its R1, kind `layout`: restart-only and fingerprinted;
decided 2026-11-29).

**R10. What the asteroid does not have in the MVP.** Low gravity, falls into
the void, caves with ceilings over walkable ground outside the Deep, water,
moving terrain, destructible rock (beyond Mining's seams), a second asteroid,
pre-placed loot or chests, and any architecture other than the ship. Each
would add a system or break an art bible rule.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **One rule set per layout (Alpha; Ship & Destination Map R3, F3).** R1's
  "exactly one asteroid" holds for the first game; from Alpha each mining
  destination (the Near Rock, which is this layout, Cinder Shelf, Tidewall and
  the Far Ridge) is its own hand-made layout record, and R2 to R9, F1 to F3 and
  F5 apply to each separately. The validator runs once per layout.
- **Targets for the new layouts.** Cinder Shelf and Tidewall: `H_ref` about
  900 (amber-leaning and teal-leaning respectively), 22 and 24 dens; the Far
  Ridge: `H_ref` about 1,350, 28 dens. Ship & Destination Map's F3 checks every
  ring is at least 1.3 times richer and has more dens than the ring before;
  F1's walk-back limit binds every layout.
- **Moon outposts and planet maps** are not owned here yet (Stealth & Guard AI
  and Melee Combat & Bosses, Open Questions 1).

### States and Transitions

Asteroid World has no state of its own during a run: the layout never changes.
The changing things on it belong to their owners (a seam's pieces left to
Mining, a creature's state to Creature AI, hunters to Hunter Escalation). What
this system answers changes only with the player's position:

| Answer | Changes when | Used by |
|---|---|---|
| Current zone of a player | The player crosses a zone outline (deeper wins on a border) | Visual Feedback & Lighting (light state), Audio, Run HUD (zone name), Hunter Escalation if it wants depth |
| Safe or not | The player crosses `safe_radius` | Creature AI, Hunter Escalation, Run Flow |

| From | To | Trigger |
|---|---|---|
| Not loaded | Loaded (fresh) | Run Flow starts a run: the layout record and scene load (R8) |
| Loaded | Not loaded | The run ends (extraction, death, abandon); nothing is kept |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Game Data & Tuning (1) | In | `zone` definitions; `tuning.asteroid_world`; the layout record, loaded with the catalog | GDT owns the format; this system owns the content |
| Ore & Item Economy (4) | In / Out | In: ore ids, worth, tier, family. Out: `expected_yield(id)` and `share_f` for its pacing report (F3) | Economy owns the report; this system owns the distribution |
| Player Controller (6) | Out | Landing point, recovery point choice (F4), bounds, kill height; walkable ground (scene colliders) | Player Controller places; this system says where |
| Perception (18) | Out | Zone and position queries; `hear_radius` comes back in for F5's check | Perception owns noise and sight |
| Creature AI (20) | Out / In | Out: dens (id, creature, position), `IsSafe`, navigation data. In: which creature each den holds (recorded in the layout), awake creatures' positions for F4 | Creature AI owns behaviour |
| Mining (21) | Out | Seams (id, ore, pieces, position, facing) at run start | Mining owns drilling and seam state during the run |
| Run Flow (22) | In / Out | In: `safe_radius`; run start and end. Out: ship, landing point, exit volume, `IsSafe` | Run Flow owns extraction and the run's states |
| Hunter Escalation (23) | Out | `IsSafe`, walkable test, zone depth, route distance | Hunter Escalation owns where and when hunters rise |
| Run HUD (24) | Out | Current zone name on entering a zone | Run HUD owns the look |
| Visual Feedback & Lighting (25), Audio (26) | Out | Zone light state; zone ambience id | Presentation |
| Oxygen (19), Pack (8) | In (for F1 only) | Tank time, `full_pack_walk_slow` | Their owners |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session; economy-designer's cost checks for F3). The asteroid's formulas
are **layout checks**: validation runs them on the baked record and refuses a
layout that fails (R9). Values come from `tuning.asteroid_world`, the `zone`
definitions and the layout unless a row names another owner. No feedback loop
exists here; the asteroid never changes during a run.

### F1. The walk back

The walk_back formula is defined as:

`t_back = d_route_max / (walk_speed × (1 − full_pack_walk_slow))`, and validation requires `t_back ≤ return_share_max × oxygen_tank_s`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| d_route_max | float, `m` | 50 to 400 | calculated (layout route graph: the longest walking distance from any seam to the exit volume) | The furthest walk home |
| walk_speed | float, `m_per_s` | 2 to 8 | data file (Player Controller: 3.8) | Walking speed |
| full_pack_walk_slow | float, `share` | 0 to 0.6 | data file (Pack: 0.3, the walk slow) | Walking speed lost with a full pack |
| oxygen_tank_s | float, `s` | 120 to 1,200 | data file (Oxygen; provisional 420 from the prototype until Oxygen is designed) | A full tank at a walk |
| return_share_max | float, `share` | 0.2 to 0.5 | data file (`tuning.asteroid_world`: 1/3) | Most of a tank the walk home may take |
| t_back | float, `s` | calculated | calculated | Time to walk home with a full pack from the furthest seam |

**Output Range:** with these values, the walk home at full-pack walking speed
(2.66 m/s) may be at most 140 s, so `d_route_max` may be at most **372 m**. The
design target is 250 m (the prototype's furthest seam was 238 m from the ship
in a straight line). Rule for the player: **with a third of a tank left, you
can walk home from anywhere with a full pack** (sprinting costs more oxygen,
Oxygen's rule). At `full_pack_walk_slow` 0.6 (its maximum) the limit falls to
213 m and a 250 m layout fails, so raising Pack's walk slow re-runs this check.
`walk_speed` and `1 − full_pack_walk_slow` are never 0 (their ranges), so no
division by zero.
**Example:** a layout with `d_route_max` 248 m: 248 / 2.66 = 93.2 s ≤ 140 s:
passes. At 380 m: 142.9 s: fails, naming the seam.

### F2. Value rises with depth, and enough stock

The zone_value formula is defined as:

`avg_worth(z) = Σ over seams s in z (pieces_s × worth(ore_s)) / Σ over seams s in z pieces_s`; validation requires `avg_worth` never to fall from one depth to the next, and `Σ pieces ≥ stock_min_packs × pack_slots`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| pieces_s | int, `count` | 1 to 10 | layout | Pieces in seam s |
| worth(ore_s) | int, `credits` | 10 to 120 | data file (Economy) | Worth of one piece of that ore |
| avg_worth(z) | float, `credits` | 10 to 120 | calculated | Average worth per piece in zone z |
| stock_min_packs | float, `count` | 2 to 8 | data file (4) | Full packs the asteroid must hold at least |
| pack_slots | int, `count` | 16 | data file (Pack) | Pack size |

**Output Range:** with R3's seams: Landing 10, Shallows 10, Arch Pass 20.7,
Midfield 27.2, the Shelf 27.3, the Ridge 35, the Deep 70.2. The asteroid
holds 111 pieces worth 3,830, about 7 full packs (at least 4 required: the
pack must fill long before the rock runs out, so "one more seam" is always
there). A zone with no seams has no average and is skipped (it cannot break
the order). Zones at the same depth are compared with the shallower depth's
highest average.
**Example:** the Deep: 4 verdite + 5 gild + 4 verdite + 4 gild = 17 pieces ×
35 = 595; 6 sunstone + 6 tidestone = 12 pieces × 120 = 1,440; total 2,035
over 29 pieces = 70.2, above the Ridge's 35: passes.

### F3. Expected yield and family share (for Ore & Item Economy)

The expected_yield formula is defined as:

`expected_yield(id) = success_rate × pack_slots × Σ over zones z ( visit_share_z × pieces(z, id) / pieces(z) )`
`share_f = Σ over ids in family f (expected_yield(id) × worth(id)) / Σ over all ids (expected_yield(id) × worth(id))`
`H_ref = pack_slots × Σ over zones z ( visit_share_z × avg_worth(z) )`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| success_rate | float, `share` | 0.1 to 1 | data file (Economy: `pacing_success_rate` 0.7) | Share of runs that extract |
| visit_share_z | float, `share` | 0 to 1, summing to 1 | data file (on each `zone` definition) | Share of a successful haul's slots filled in zone z: an **unmeasured estimate** until runs are played in Unity |
| pieces(z, id) | int, `count` | 0 to 50 | calculated (layout) | Pieces of ore id in zone z |
| pieces(z) | int, `count` | 1 to 50 | calculated (layout) | All pieces in zone z |
| expected_yield(id) | float, `count` | 0 to 16 | calculated | Average pieces of ore id brought home per attempted run |
| share_f | float, `share` | 0 to 1 | calculated | Family f's share of expected haul worth |
| H_ref | float, `credits` | 160 to 1,920 | calculated | Worth of the reference successful haul |

`visit_share`: Landing 0.05, Shallows 0.05, Arch Pass 0.05, Midfield 0.30,
the Shelf 0.15, the Ridge 0.10, the Deep 0.30 (a successful haul mostly from
Midfield and the Deep, as in the prototype's 590-worth retest run).

**Output Range:** expected yield per attempted run: ochre 1.53, seaglass 1.47,
gild 3.39, verdite 3.42, sunstone 0.70, tidestone 0.70. `share_amber` 0.499,
`share_teal` 0.501 (R3 requires 0.4 to 0.6). `H_ref` = **622**, equal to
Economy's `pacing_haul_worth` 622, which follows it (Economy F4; a report
flags the two drifting more than 15% apart; it does not fail, since both are
estimates). A zone with `visit_share` 0
contributes nothing; `pieces(z)` is never 0 for a zone with a share above 0
(validation). Tier-3 yield assumes the better drill; a basic-drill player
cannot mine sunstone or tidestone (Economy, R2), so their real yield shifts to
tier 2: an observation the pacing report prints, not a failure.
**Example:** gild: 0.7 × 16 × (0.05 × 3/7 + 0.30 × 4/29 + 0.15 × 9/13 + 0.10 ×
3/7 + 0.30 × 9/29) = 11.2 × 0.3025 = 3.39.

### F4. Choosing a recovery point

The recovery_point formula is defined as:

`chosen = argmin over p in P_clear of distance(p, x)`, where `P_clear = { p in P : distance(p, c) ≥ recovery_clear_m for every awake creature c }`; if `P_clear` is empty, `chosen = argmax over p in P of min over c distance(p, c)`. **While any creature is chasing the player:** `chosen = argmin over p in P_far of distance(p, x)`, where `P_far = { p in P : walk(p, ship) ≥ walk(x, ship) }` (the clearance is ignored); if `P_far` is empty, the point with the largest `walk(p, ship)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| x | vector, `m` | inside bounds or below | calculated (Player Controller: last position) | Where the player was |
| P | set | 1 or more points | layout (R7, the landing point included) | Recovery points |
| c | vector, `m` | — | calculated (Creature AI: awake creatures, hunters included) | Positions of awake creatures |
| recovery_clear_m | float, `m` | 0 to 30 | data file (12) | How far from an awake creature a point must be |
| chosen | point | one of P | calculated | Where the player is placed |

**Output Range:** always a point (P is never empty: the landing point is in
it). Ties in distance go to the lower point id. With `recovery_clear_m` 0 the
creature filter is off and the nearest point always wins. With points at most
30 m apart along the route, the chosen point is usually within 15 m of the
player (R7).
**Example:** a player stuck at a Midfield V-crevice; the nearest point is 8 m
away but a burrower is awake 5 m from it; the next is 21 m away and 30 m from
the burrower: the 21 m point is chosen.

### F5. Dens cover the seams

The den_cover formula is defined as:

`cover = |{ seams s with depth(zone(s)) ≥ 1 and some den d with distance(s, d) ≤ hear_radius }| / |{ seams s with depth(zone(s)) ≥ 1 }|`; validation requires `cover ≥ den_cover_min`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| hear_radius | float, `m` | 8 to 60 | data file (Perception; provisional 26 from the prototype) | How far drilling is heard |
| den_cover_min | float, `share` | 0.5 to 1 | data file (0.8) | Share of seams outside Landing that must be within earshot of a den |
| cover | float, `share` | 0 to 1 | calculated | The share achieved |

**Output Range:** 0 to 1. On the prototype's positions with these dens,
cover is 0.96 (25 of 26 seams outside safe ground; the one exception is a
Shallows seam). With no seams at depth 1 or more the check is skipped and
validation says so. Perception changing `hear_radius` re-runs this check: a
smaller radius can fail the layout until dens move.
**Example:** 22 of 25 seams within 26 m of a den: 0.88 ≥ 0.8: passes.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If a player is outside the bounds or below the kill height**: they are
  placed at F4's point (Player Controller, R9). It is never a death and never
  the ship unless the landing point is the nearest clear point.
- **If every recovery point is within `recovery_clear_m` of an awake
  creature**: the point furthest from the nearest creature is used (F4),
  unless a creature is chasing the player: then the chased rule applies (R7,
  F4), so the fallback can never pick the landing point for a hunted player.
- **If a recovery would place the player on safe ground** (the landing point
  is nearest): allowed only when it is also the nearest point by distance;
  recovery points are never added on safe ground, so this happens only near
  the ship already.
- **If a seam sits within `safe_radius`**: allowed (Landing's four poor
  seams); drilling there is noisy but nothing can come (Creature AI keeps
  out). Validation refuses a seam of tier 2 or more on safe ground.
- **If a den's creature roams near safe ground**: Creature AI stops it at the
  edge; `den_clear_m` keeps the den itself 8 m beyond `safe_radius`.
- **If Run Flow changes `safe_radius`**: validation re-checks the den rule and
  that no recovery point but the landing point is inside it; a larger radius
  can fail the layout.
- **If Pack raises `full_pack_walk_slow` or Oxygen shortens the tank**: F1 is
  re-run; the layout fails rather than letting the walk home quietly exceed a
  third of a tank (Pillar 2).
- **If two zone outlines overlap**: the deeper zone wins (R2); if equal depth,
  the lower zone id. A point in no zone (a gap in authoring) belongs to the
  nearest zone and validation flags the gap.
- **If the player stands on a border while the light state differs**: Visual
  Feedback & Lighting blends over its own time; this system only reports the
  zone change once per crossing.
- **If all seams in the Deep are mined out during a run**: the run carries on;
  the asteroid never refills mid-run (R3), and the empty sockets show where
  the player has been.
- **If a creature or hunter needs to cross the arch choke**: the arch is
  walkable for every creature the layout's dens hold (navigation data); a den
  creature that cannot reach a zone is a layout error flagged by validation.
- **If a seam is placed out of reach** (on a wall above head height, behind a
  boulder): validation refuses any seam whose drilling point is not within
  Mining's range of walkable ground (the prototype's 3.6 m; Mining owns the
  value).
- **If Economy changes an ore's worth**: F2 and F3 are re-run; a change that
  breaks the depth order fails the layout.
- **If a player tries to farm the landing seams forever**: they hold 13 pieces
  of tier 1 (130 worth) and do not refill until the next run; the run's
  oxygen and the trip home cap it. No loop gives unbounded gain.
- **If the asteroid is loaded for an abandoned run's resolution**: it is not;
  Save & Load resolves the run without the scene (R8).

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Game Data & Tuning (1) | Hard | `zone` kind, `tuning.asteroid_world`, the layout record's loading | In Review |
| Ore & Item Economy (4) | Hard | Ore ids, worth, tier, family (R3, F2, F3) | In Review |
| Player Controller (6) | Soft | `walk_speed` (F1), `slope_limit_deg`, `step_offset` (R6) | Needs Revision |
| Pack (8) | Soft | `pack_slots`, `full_pack_walk_slow` (F1), `full_pack_slow` | Designed |
| Oxygen (19) | Soft | `oxygen_tank_s` (F1) | Designed (420) |
| Perception (18) | Soft | `hear_radius` (F5) | Designed (26) |
| Run Flow (22) | Soft | `safe_radius` (R4, R5) | Designed (34) |

The systems index lists Game Data & Tuning only; the soft rows are values
passed in for layout checks (Game Data & Tuning, R4: the Authority layer
passes the owner's value; this system keeps no copy), so they add no
dependency on behaviour.

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs from this system |
|---|---|---|
| Mining (21) | Hard | Seams |
| Creature AI (20) | Hard | Dens, `IsSafe`, navigation data |
| Perception (18) | Hard | Positions and zones |
| Run Flow (22) | Hard | Ship, landing point, exit volume, `IsSafe` |
| Hunter Escalation (23) | Hard | `IsSafe`, walkable test, depth |
| Player Controller (6) | Hard (Milestone B) | Landing point, recovery points (F4), bounds, kill height, no V-crevices |
| Ore & Item Economy (4) | Soft | `expected_yield`, `share_f` (F3) |
| Run HUD (24) | Soft | Zone name |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Zone light state and ambience |

Game Data & Tuning, Economy and Player Controller name Asteroid World in their
own docs; the undesigned downstream systems must name it when written.

## Tuning Knobs

### This system's tuning set: `tuning.asteroid_world`

| Knob | Type | Default | Min | Max | Step | Unit | Reload | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `return_share_max` | float | 0.333 | 0.2 | 0.5 | 0.01 | share | build | A small, cramped asteroid | The walk home eats the run; deaths on the way back feel unreadable | F1: "a third of a tank gets you home" |
| `stock_min_packs` | float | 4 | 2 | 8 | 0.5 | count | build | The rock runs out before the pack fills | (only a floor) | F2 |
| `den_clear_m` | float | 8 | 0 | 30 | 1 | m | build | Dens at the edge of safety | The Shallows lose their first den | R4 |
| `den_cover_min` | float | 0.8 | 0.5 | 1 | 0.05 | share | build | Safe seams outside Landing; no bet | Every seam must sit by a den; layouts get crowded | F5, the concept's "every seam a small bet" |
| `recovery_spacing_max_m` | float | 30 | 10 | 60 | 5 | m | build | Many points to author | A recovery becomes a free trip | R7 |
| `recovery_clear_m` | float | 12 | 0 | 30 | 1 | m | live | A stuck player lands next to a creature | The point chosen is far from where they were | F4 |
| `edge_wall_min_m` | float | 4 | 2 | 10 | 0.5 | m | build | The edge looks walkable | (only a floor) | R6 |
| `h_ref_warn_share` | float | 0.15 | 0.05 | 0.5 | 0.05 | share | build | Warnings for every estimate | Real drift unnoticed | F3 against Economy's H |

### Knobs on definitions (`zone.*`)

| Knob | Default | Range | Effect |
|---|---|---|---|
| `depth` | 0 to 3 (R2) | 0 to 3 | Which tiers may appear (R3); value order (F2) |
| `light` | per R2 | `landing`, `mid`, `deep` | Visual Feedback & Lighting's state |
| `visit_share` | per F3 | 0 to 1, summing to 1 | F3's yield estimate; replace with measured shares after playtests |

Seam ores and piece counts, den positions and recovery points are layout
content, changed in the scene and re-baked, not tuning.

### Knobs owned elsewhere (pointed to, not duplicated)

- `safe_radius` (Run Flow, provisional 34 m).
- `hear_radius` (Perception, provisional 26 m).
- `walk_speed`, `slope_limit_deg`, `step_offset`, `gravity` (Player
  Controller).
- `pack_slots`, `full_pack_slow` and `full_pack_walk_slow` (Pack).
- `oxygen_tank_s` (Oxygen, provisional 420 s).
- `pacing_haul_worth`, `pacing_success_rate`, ore worth (Economy).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Sections 1 to 4 and 6 read by heading).

**Art bible principles that apply** (cited by name): "Darker rock means richer
and riskier, everywhere, with no exceptions" (Section 6, environmental
storytelling); "Two kinds of place, one rule": no architecture, only rock, the
ship the only made thing (Section 6); "Texture philosophy: real light on
simplified surfaces": rock matte, low-frequency detail, at or below 20%
saturation (Sections 2 and 6); prop density by area (Section 6); the run as a
trip from warm to cool and back (Section 2, rationale).

| Zone or thing | Look | Sound (Audio owns the mix) |
|---|---|---|
| Landing | Warm sun about 5,500K, cool sky fill, high-key, flat open ground, sparse props, long sightlines; the ship hull lit cream | Open, quiet wind; the ship's soft hum near the ramp |
| Shallows, Arch Pass | Pale rock, scattered boulders; the arch's two pillars as the first landmark | Wind thinning; footsteps on loose stone |
| Midfield, the Shelf, the Ridge | Sun shafts through openings, cooler and stronger fill, medium contrast; large boulders breaking sightlines; the Shelf raised so its amber glints are seen from Midfield | Hushed, dusty; distant creature movement |
| The Deep | No sun; dim cool ambient, the helmet lamp (Visual Feedback & Lighting) about 4,000K; tight walls and low overhangs, very few props; the richest ore the only colour | Close, cold, low drone; every drill louder by reflection |
| Seams | Faceted, glossy ore set in rock cracks, saturation by tier (Economy's colours); no idle animation, glow only (prototype retest: ore must not move by itself) | A faint glint chime within a few metres (Audio decides) |
| Dens | Claw scoring and burrow mouths on the ground; spitter perches with dark stains below, never magenta | Breathing or shifting when the player is near (Creature AI and Audio) |
| The ship and beacon | Straight-edged, cream beacon visible from every zone entrance; the exit volume marked by the ramp's lit edge | A beacon tone audible near the ramp |
| Edges | Walls and slopes that read unclimbable by shape (steep, round, world-like) | None |

**Constraints:** no environment gloss or highlight (gloss belongs to ore); no
saturated environment colour; light, not hue, carries depth; magenta never in
the environment. The Deep's lighting and the per-zone light states need a
60 fps check (technical-artist; art bible, Section 2 notes).

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:asteroid-world` to produce
> per-asset visual descriptions, dimensions, and generation prompts from this
> section.

## Game Feel

- **The gradient is felt, not read.** Walking out, light cools and thins in
  steps a player notices without a map; walking back, it warms. A playtester
  asked "how deep are you?" can answer from the light alone (playtest).
- **Never lost.** The beacon is visible from every zone entrance (validated);
  each zone has one landmark seen from its entrance (the arch, the Shelf's
  raised edge, the Ridge's crest, the Deep's dark mouth).
- **Ground you can trust.** No surprise falls, no V-crevice traps, no edge
  that looks walkable and is not (R6). A stuck player is placed within about
  15 m (F4), with Player Controller's "Unstuck" notice.
- **Scale suits the run.** The furthest seam is about a minute and a half's full-pack
  walk from the ship (F1), so a 10 to 15 minute run (the MVP's hypothesis)
  holds several trips' worth of decisions, not a hike.
- **Performance budget.** The asteroid scene holds at 60 fps on the
  development PC with every creature awake: target at most 4 ms of the frame
  for terrain, rock and lighting rendering in the Deep, measured in a
  development build (technical-artist owns the measurement). Zone and safety
  queries cost under 0.05 ms per player per frame (they are polygon and
  distance tests on the baked record).

## UI Requirements

- **Zone name** (Run HUD): on entering a zone for the first time in a run, its
  name shows briefly (the prototype's zone toast). Asteroid World supplies the
  name; Run HUD owns the look. No map and no compass in the MVP: the beacon
  and the light are the navigation (art bible, Section 7: as much as possible
  in the world).
- **"Unstuck" notice** when F4 places the player (Player Controller's notice;
  Run HUD shows it).
- No other screen-space UI. Seams, dens and the exit are read in the world.

> **📌 UX Flag — Asteroid World**: This system has a small UI requirement (the
> zone name). Include it when `/ux-design` runs for the Run HUD
> (`design/ux/hud.md`) **before** writing epics.

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Ore ids, worth, tier, family; the pacing report's `expected_yield` and `share_f`; `pacing_haul_worth`, `pacing_success_rate` | [ore-and-item-economy.md](ore-and-item-economy.md) | R2, F (ore pacing report) | R3, F2, F3 |
| `zone` kind; owners of shared values (`safe_radius` is Run Flow's, noise values Perception's) | [game-data-and-tuning.md](game-data-and-tuning.md) | R2, R4 | R2, R5, F5 |
| Placement, bounds, kill height, stuck rule, `slope_limit_deg`, `step_offset`, `walk_speed`, gravity, Open Questions 4 and 11 | [player-controller.md](player-controller.md) | R9, Edge Cases, Open Questions | R6, R7, F1, F4 |
| `pack_slots`, `full_pack_slow`, `full_pack_walk_slow` | [pack.md](pack.md) | F5, R1 | F1, F2, F3 |
| The layout-record pattern | [home-valley.md](home-valley.md) | R7 | R9 |
| Drill tiers (tier 3 needs the better drill) | [tools-and-gear.md](tools-and-gear.md) | R1 | F3 |
| Prototype layout and the tension retest values | [REPORT.md](../../prototypes/star-haul/REPORT.md) | Tension Retest | Overview, R2, R3 |
| Mood and light by area, environment language, prop density | [art bible](../art/art-bible.md) | Sections 2, 4, 6 | Visual/Audio |
| Core hypothesis, Moment-to-Moment ("every seam is a small bet") | [game-concept.md](game-concept.md) | Core Loop, MVP Definition | R4, F5 |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`): each rule and formula
has a criterion; most are automated checks on the layout record (*Logic*),
some need a capture (*Visual*) or playtest (*Integration*).

1. **GIVEN** the shipped layout record, **WHEN** validation runs, **THEN** it
   holds exactly seven zones with R2's ids, depths and light states, 29 seams
   with 111 pieces, and 18 dens; loading it twice gives identical records.
   *(Logic)*
2. **GIVEN** a test point inside two overlapping zone outlines of depths 1
   and 2, **WHEN** the zone is asked, **THEN** the depth-2 zone is returned; a
   point in a gap is given the nearest zone and validation lists the gap.
   *(Logic)*
3. **GIVEN** the layout, **WHEN** validation checks seams, **THEN** every
   seam's tier is at most its zone's depth plus one, tier 3 appears only in
   the Deep, both families appear at every depth from 1 to 3, and no seam of
   tier 2 or more lies on safe ground; a test layout with a sunstone seam in
   Midfield fails naming it. *(Logic)*
4. **GIVEN** the layout and `safe_radius` 34, **WHEN** validation checks dens,
   **THEN** none lies within 42 m of the ship, and zones hold R2's counts; a
   test den at 40 m fails. *(Logic)*
5. **GIVEN** the asteroid scene, **WHEN** a capture is taken from each zone's
   entrance, **THEN** the ship's beacon is in view in every capture (the bake
   also checks line of sight from each entrance point). *(Logic + Visual)*
6. **GIVEN** the run starts, **WHEN** the player is placed, **THEN** they stand
   on the ship's ramp at the landing point facing the Shallows, inside safe
   ground (`IsSafe` true), and the exit volume is at the ramp's foot.
   *(Integration with Run Flow and Player Controller)*
7. **GIVEN** the baked record, **WHEN** validation walks every edge of
   walkable ground, **THEN** each meets a slope steeper than 45° rising at
   least 4 m; no walkable V of two slopes over 45° and no pit deeper than 0.45
   m without a way out exists; a test layout with such a V fails. *(Logic)*
8. **GIVEN** a player below the kill height in Midfield, **WHEN** Player
   Controller asks, **THEN** F4's point is returned and they are placed there,
   alive, with the "Unstuck" notice. *(Integration)*
9. **GIVEN** the recovery points, **WHEN** validation runs, **THEN** consecutive
   points are at most 30 m apart by walking distance and none lies on safe
   ground except the landing point. *(Logic)*
10. **GIVEN** a run is played and ended, **WHEN** the next run starts, **THEN**
    every seam is full, every creature is asleep in its den and no loose ore
    lies anywhere; no asteroid data appears in the save. *(Integration with
    Save & Load)*
11. **F1. GIVEN** `d_route_max` 248 m, walk 3.8, walk slow 0.3, tank 420,
    share 1/3, **THEN** `t_back` = 93.2 s and validation passes; at 380 m it
    fails naming the furthest seam; with `full_pack_walk_slow` 0.6 a 250 m
    layout fails.
    *(Logic)*
12. **F2. GIVEN** R3's seams, **THEN** the zone averages are 10, 10, 20.7,
    27.2, 27.3, 35 and 70.2 in depth order, the total is 111 pieces worth
    3,830, and the stock check passes (111 ≥ 64); a test layout where the
    Ridge averages more than the Deep fails. *(Logic)*
13. **F3. GIVEN** the visit shares and success rate 0.7, **THEN** expected
    yields are ochre 1.53, seaglass 1.47, gild 3.39, verdite 3.42, sunstone
    0.70, tidestone 0.70 (±0.01), `share_amber` 0.499 and `H_ref` 622; a test
    with shares summing to 0.9 fails validation. *(Logic)*
14. **F4. GIVEN** points at 8 m and 21 m from the player and an awake creature
    5 m from the 8 m point, **THEN** the 21 m point is chosen; with every point
    near a creature, the point furthest from its nearest creature is chosen;
    with no creature awake, the nearest point. *(Logic)*
15. **F5. GIVEN** the layout's dens and `hear_radius` 26, **THEN** cover is at
    least 0.8; with `hear_radius` set to 10 in a test, validation fails and
    names the uncovered seams. *(Logic)*
16. **GIVEN** a seam whose drilling point is more than the mining range from
    walkable ground, **WHEN** validation runs, **THEN** it fails naming the
    seam. *(Logic)*
17. **GIVEN** a profiler capture in the Deep with every creature awake, **THEN**
    the frame holds 60 fps on the development PC, and zone and safety queries
    take under 0.05 ms per player per frame. *(Performance)*
18. **GIVEN** a capture of each zone, **THEN** rock saturation is at or below
    20%, no environment surface shows a sharp highlight, seams do not move when
    idle, and the Deep has no sunlight. *(Visual, lead sign-off)*

**Playtest questions** (not pass / fail): does the light tell the player how
deep they are? Does the Shelf-or-Midfield choice change with what the home
needs? Is a run 10 to 15 minutes?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Creatures need pathfinding: does the host query Unity's navigation with the asteroid scene loaded (true in solo), or baked data independent of the scene (ADR-0001's plain-C# rules)? | technical-director (`/architecture-decision`) | Before the first Creature AI story |
| 2 | Is there a pause-menu "return to a recovery point" on a run, and is it refused while a creature hunts the player? | Run Flow (22) | Run Flow design doc |
| 3 | Economy's yield price counts each ore id alone, but refine-down turns one tier-2 piece into three tier-1 (Economy, R2). With F3's yields, 8 seaglass reads as 5.4 runs while the teal family's tier 2 supplies about 10 seaglass-worth per run. Should the pacing report count refine-down supply? | Ore & Item Economy (4), economy-designer | Next Economy revision, before `/balance-check` |
| 4 | Oxygen's low warning (prototype 30%) is below this asteroid's "a third of a tank gets you home" (F1). Oxygen should warn at or above `return_share_max`, or the warning comes after the safe point (Pillar 2). | Oxygen (19) | Oxygen design doc |
| 5 | `visit_share` per zone is an estimate. Replace with measured shares from Unity playtests (Run Flow or analytics can log the zone of each piece mined). | game-designer | After the first playable run |
| 6 | Zone names are provisional ("the Shelf" replaces the prototype's "Ember Shelf", since Ember is no longer an ore). | writer, world-builder | Before the zone-name string freeze |
| 7 | Variety: the MVP's asteroid is fixed. Tier 1a's several asteroids, or seeded seam variation, decide whether a known map wears thin. | game-designer | Tier 1a planning |
| 8 | The Deep's light and overhangs need a 60 fps check; if it fails, overhangs go first, the lamp stays. | technical-artist | First asteroid grey-box |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

1. Overview framed both ways; no ADR cited.
2. Player Fantasy "The rock pulls you in" (of three).
3. **A fixed layout every run**, from the prototype; variety deferred to Tier
   1a. *Major.*
4. **Bounding walls, no falls into the void.** *Major.*
5. The Shelf leans amber, Midfield teal: the home's needs choose the route.
6. Gravity 9.81, as in the valley (answers Player Controller OQ4).
7. Prototype ores mapped to Economy's: Glint → tier 1, Ember and Verdite →
   tier 2, Sunstone → tier 3, split between the families.
8. "A third of a tank gets you home" as the layout's size rule (F1).
9. Recovery points every 30 m, never on safe ground but the landing point
   (answers Player Controller OQ11's place half).
10. Nothing about the asteroid is saved.
