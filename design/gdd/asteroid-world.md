# Asteroid World

> **Status**: Approved (design review 2026-11-30, narrow lean re-review)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-03 (pre-production gate fix, designer's standing approval: `tuning.navigation` ranges (min, max, step) set from ADR-0011's budgets and checks, each with its basis); 2026-12-01 (ADR-0011 sync, designer confirmed choices A–E: F4's `walk(p, n)` is measured in the player's walking direction; R6 creatures use the one-way drops too; R9 names ADR-0011 for navigation and the route graph and its record gains `nav_agents`, `nav_safe_radius_m`, `route_grid`; Tuning Knobs gains `tuning.navigation`; Open Questions 1 decided); 2026-11-30 (ADR-0007 accepted: Performance budget and AC 17 now name the reference machine (ADR-0007)); 2026-11-30 (gate-concern fixes, cross-GDD review r2: run length note says canisters are needed (Info); dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review C1: "build" apply values now `restart`, column headed Apply; D5 accepted for the MVP, Open Questions 9 closed); 2026-11-29 (first design review, NEEDS REVISION, revisions applied: zone adjacency, entrances and stacked ground, seam drilling points, den clearances and a den-clear route, bounds, interior drops and traps, recovery coverage and the chased rule, the route graph and the scene/record validation split, F1 to F5 definitions, edge cases and acceptance criteria; earlier the same day: later-tier additions requested by Ship & Destination Map)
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

**Adjacency and entrances.** The zones connect only as follows (walkable
connections; validation refuses any other connection in the route graph, R9):

| Zone | Connects to | Entrance (one named point per zone, in the record) |
|---|---|---|
| Landing | Shallows | The ramp's foot (the landing point's side) |
| The Shallows | Landing, Arch Pass | Where the path leaves Landing |
| Arch Pass | Shallows, Midfield | The Shallows side of the arch |
| Midfield | Arch Pass, the Shelf, the Ridge | The Midfield side of the arch |
| The Shelf | Midfield (a ramp up; may also drop back one way, R6) | The top of the ramp |
| The Ridge | Midfield, the Deep | Where the crest leaves Midfield |
| The Deep | The Ridge | The foot of the Ridge's descent |

So the Deep is reached only through the Ridge, and the Shelf is a side branch
off Midfield. Each zone's entrance is a point on walkable ground at the zone's
outline on the route from the ship. The beacon check (R5) and the landmark rule
(Game Feel) run from these points. The arch's opening is at least as wide and
tall as the largest creature agent in the layout's dens plus the player
(navigation data, R9). Zone sizes and the blockout belong to the level
blockout, not this doc; R1's extents and F1 bound them.

**Stacked ground.** A zone area is a 2D outline plus a height band (lowest and
highest walkable height it covers). A point belongs to the zones whose outline
contains it and whose band contains its height; where that still leaves two,
the deeper zone wins, and at equal depth the zone authored as on top (the
Shelf over Midfield, the Ridge over the Deep's overhangs) wins by an explicit
`priority` in the record, not by id.

**R3. Seams.** A seam is a fixed place in the layout (scene content baked into
the record, like Home Valley's gather spots; not a definition kind) with an
id, an ore id, a piece count, a position, a facing and a **drilling point**:
the spot on the seam's face Mining's view ray must hit (Mining, R1), baked as
position + facing × the seam's face offset. Ore by zone:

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
- **A bet, not a fight** (Perception, Open Questions 3): no seam's drilling
  point lies within its nearest dens' `aggro_m` + `den_aggro_margin_m` (2 m),
  using the `aggro_m` of the creature each den holds (burrower 6 m, spitter
  11 m), so standing at a seam never wakes a den at once. Distances are
  measured from the den's position, which is Perception's den anchor for
  hearing and aggro (its R12); no `roam_m` term is needed, since a roaming
  creature still hears and aggros from its den.
- **A way through** (Pillar 2): from the exit to every zone's entrance, the
  route graph holds at least one path whose every node is more than
  `aggro_m` + `den_aggro_margin_m` from every den, so walking the route never
  wakes a den by aggro alone; the player chooses when to go near one. Noise
  (drilling, sprinting) still can.
- The ground a den's creature uses shows claw scoring and burrow mouths; a
  perch shows dark stains (art bible, Section 6), so a den can be scouted.
- Which creature each den holds is a Creature AI decision recorded in the
  layout; the prototype's mix (burrowers everywhere, spitters from Midfield on)
  is the starting point.

**R5. The landing area, the ship and the exit.** The landing zone holds:

- **The ship**, the only straight-edged, made thing on the asteroid, with its
  cream beacon visible from the entrance of every zone (validated, R9: a line
  from 1.6 m above each zone's entrance point (Player Controller's
  `eye_height`) to at least one of the beacon's
  sample points meets no rock collider; the invisible crest walls do not
  block it). The Deep's entrance is at the foot of the Ridge's descent, before
  its overhangs; inside the Deep the beacon is not promised.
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
The layout has one **bounds outline** (a closed 2D polygon around all walkable
ground). Every point of the **outer** edge of walkable ground (the boundary of
the walkable area facing the bounds outline, not boulders or other interior
obstacles) meets a wall or slope steeper than Player Controller's
`slope_limit_deg` (45°), rising at least `edge_wall_min_m` (4 m), with an
invisible wall collider running along the bounds outline at least 4 m above
the crest as a backstop. The **kill height** is the lowest walkable point
minus `kill_margin_m` (5 m). There is no void to fall into.

**Interior drops.** Where walkable ground ends in a drop onto lower walkable
ground (the Shelf's raised edge, the Ridge's crest), the drop is either walled
(as an outer edge) or a **one-way drop**: at most `drop_max_m` (3 m), landing
on the main walkable area, and recorded as a one-way edge of the route graph
(R9), so F1 and F4 see it. Creatures use the same one-way drops (each is
baked as a one-way navigation link for every creature kind), so a drop is not
an escape from a chaser (designer, 2026-12-01, ADR-0011 choice C).

**No traps.** Nothing walkable or reachable by falling holds a V of two slopes
steeper than `slope_limit_deg` or a pit deeper than Player Controller's
`step_offset` without a way out (Player Controller, Open Questions 11). The
test is by escape, not by shape: from every point of every walkable edge, a
drop straight down must land on ground that joins the main walkable area
within 0.5 m; any separate walkable patch that can be fallen onto and not left
fails validation (R9). The asteroid's gravity is the same as the valley's
(9.81, Player Controller).

**R7. Recovery points.** The layout names recovery points on the route graph
(R9) so that **every route node lies within `recovery_spacing_max_m` / 2
(15 m) walking distance of a recovery point** (a coverage rule: the route
branches at the Shelf, so "consecutive points" is not defined). None lies on
safe ground except the landing point itself, and none lies within any den's
`aggro_m` + `den_aggro_margin_m` (Perception, Open Questions 3), so a
recovery never lands the player beside a sleeping creature. A player outside
the bounds, below the kill height or caught by Player Controller's stuck rule
is placed at the point chosen by F4, measured from their **last grounded
position** (Player Controller) snapped to its nearest route node, never from
where they fell to:

- **Not chased:** the nearest point by walking distance that is at least
  `recovery_clear_m` from every awake creature. If none is, the point furthest
  from its nearest awake creature **among the points not closer to the ship by
  walking distance than the player's last grounded position** (F4), so the
  fallback is never a free trip home.
- **While any creature is chasing the player** (Creature AI: a creature in
  Noticing, Chasing, Winding up, Stunned or Rising with this player as its
  target, or an awake spitter with the player in range): the nearest point
  that is not closer to the ship by walking distance than the player's last
  grounded position, clear of every awake creature that is *not* chasing them,
  so neither leaving the bounds nor the stuck rule can be a free trip home or
  shake a pursuer (Player Controller, Open Questions 11; "never a free trip to
  the ship while a creature hunts the player").

The pause menu's **Return to a recovery point** (Run Flow, R11) uses the same
choice; Run Flow refuses it while an awake creature within
`recovery_refuse_m` has a navigation path to the player (a pit-stuck player
may always return).

**R8. Every run starts fresh.** At the start of a run the asteroid is loaded
from the layout record: every seam full, every den's creature asleep in its
den, no loose ore, no hunters. Nothing about the asteroid is saved (an
abandoned run's asteroid is gone; Save & Load handles the run, ADR-0002). The
asteroid has no randomness of its own; creatures and hunters bring theirs.

**R9. The layout is data.** Everything the Simulation needs is baked from the
authored scene into one layout record at authoring time, loaded with the
catalog: zone areas (2D outlines with a height band and a priority, R2) and
their zone ids; zone entrance points (R2); seams (id, ore, pieces, position,
facing, drilling point); dens (id, creature, position); the ship's position,
the beacon's sample points, the landing point and the exit volume; recovery
points; the bounds outline and kill height (R6); the walking route graph
(`route_nodes`, `route_edges`, `route_grid`); the creature navigation kinds
(`nav_agents`: name, radius, height, step, slope per kind) and the safe radius
the navigation was baked with (`nav_safe_radius_m`, refused at load when it
differs from `safe_radius`). Creatures' walkable surface is baked as
navigation data from the same scene (Unity's AI Navigation) and queried by
the host with the run scene loaded (ADR-0011 D1, D2; Open Questions 1). A
creature kind's step and slope equal the player's `step_offset` and
`slope_limit_deg` (designer, 2026-12-01, ADR-0011 choice B).

**The route graph** is what "walking distance" means everywhere in this doc
(F1, F4, R7, R4's way through). Its nodes sit on ground the **player** can walk
(Player Controller's `slope_limit_deg` and `step_offset`, the player's size;
not a creature's navigation), no more than `route_node_spacing_m` (2 m) apart,
with every seam's drilling point, den, recovery point, zone entrance and the
exit volume joined to their nearest node. Edges are two-way except R6's
one-way drops. Each node stores its walking distance to the exit volume,
computed at bake, so F1 and F4 are lookups at run time. A position off the
graph (in the air, below the kill height, outside the bounds) maps to the node
nearest the player's last grounded position. How the graph is built is
ADR-0011 D5's (a bake-only navigation mesh for the player's size, nodes on a
grid, exit distances by Dijkstra), not this doc's.

**Validation** has two parts, and refuses to ship a layout that fails either
(Acceptance Criteria):

- **Scene checks**, run when the record is baked, because they need the
  scene's geometry: the beacon's line of sight (R5), outer edges, the
  backstop, interior drops and traps (R6), and each seam's reach (Edge Cases:
  a walkable route node whose eye point, 1.6 m above it (Player Controller's
  `eye_height`), is within `mine_range_m` of the drilling point in a straight
  line with a clear line between them: Mining R1's rule, with no extra margin).
- **Record checks** on the baked record alone, as plain C# (ADR-0001):
  R2 (zones, adjacency, gaps), R3, R4, R5's safe-ground rules, R7, and F1, F2,
  F3 and F5. The record is a Game Data &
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
| d_route_max | float, `m` | 50 to 400 | calculated (R9's route graph: the longest walking distance from any route node to the exit volume, so seams, dens, dead ends and the Deep's far corners all count) | The furthest walk home |
| walk_speed | float, `m_per_s` | 2 to 8 | data file (Player Controller: 3.8) | Walking speed |
| full_pack_walk_slow | float, `share` | 0 to 0.6 | data file (Pack: 0.3, the walk slow) | Walking speed lost with a full pack |
| oxygen_tank_s | float, `s` | 120 to 1,200 | data file (Oxygen: 420) | A full tank at a walk |
| return_share_max | float, `share` | 0.2 to 0.5 | data file (`tuning.asteroid_world`: 1/3) | Most of a tank the walk home may take |
| t_back | float, `s` | calculated | calculated | Time to walk home with a full pack from the furthest seam (walking only: a hunter chase is not counted; see Oxygen F4, whose margin covers terrain, not hunters) |

**Output Range:** with these values, the walk home at full-pack walking speed
(2.66 m/s) may be at most 140 s, so `d_route_max` may be at most **372 m**. The
design target is 250 m (the prototype's furthest seam was 238 m from the ship
in a straight line). Rule for the player: **with a third of a tank left, you
can walk home from anywhere with a full pack** (sprinting costs more oxygen,
Oxygen's rule). Oxygen's low warning, `oxygen_low` 0.40, sits `low_margin_s` (25 s) above
`return_share_max` (Oxygen F4), so the warning reads "turn back now and you
will make it"; `return_share_max × oxygen_tank_s + low_margin_s` must stay at
or below `oxygen_low × oxygen_tank_s` (Oxygen's check reads both). F1 is a ceiling, not a target: the tension comes from oxygen spent
mining far out, not from the walk alone. The worst case at the extremes of
every input range (walk 2, slow 0.6, tank 120, share 0.2) allows only 19 m, so
those corners are unpassable by any layout; they are ranges for tuning one
value at a time, not combinations. At `full_pack_walk_slow` 0.6 (its maximum) the limit falls to
213 m and a 250 m layout fails, so raising Pack's walk slow re-runs this check.
`walk_speed` and `1 − full_pack_walk_slow` are never 0 (their ranges), so no
division by zero.
**Example:** a layout with `d_route_max` 248 m: 248 / 2.66 = 93.2 s ≤ 140 s:
passes. At 380 m: 142.9 s: fails, naming the furthest node and its zone.

### F2. Value rises with depth, and enough stock

The zone_value formula is defined as:

`avg_worth(z) = Σ over seams s in z (pieces_s × worth(ore_s)) / Σ over seams s in z pieces_s`; validation requires, for every depth d from 1 to 3, `min over zones z at depth d of avg_worth(z) ≥ max over zones z at depth d − 1 of avg_worth(z)` (equal allowed), and `Σ pieces ≥ stock_min_packs × pack_slots`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| pieces_s | int, `count` | 1 to 10 | layout | Pieces in seam s |
| worth(ore_s) | int, `credits` | 10 to 120 | data file (Economy) | Worth of one piece of that ore |
| avg_worth(z) | float, `credits` | 10 to 120 | calculated | Average worth per piece in zone z |
| stock_min_packs | float, `count` | 2 to 6 | data file (4) | Full packs the asteroid must hold at least (above 6 this layout's 111 pieces fail) |
| pack_slots | int, `count` | 8 to 32 | data file (Pack: 16) | Pack size |

**Output Range:** with R3's seams: Landing 10, Shallows 10, Arch Pass 20.7,
Midfield 27.2, the Shelf 27.3, the Ridge 35, the Deep 70.2. The asteroid
holds 111 pieces worth 3,830, about 7 full packs (at least 4 required: the
pack must fill long before the rock runs out, so "one more seam" is always
there). A zone with no seams has no average and is skipped (it cannot break
the order). Zones at the same depth are not compared with each other
(Midfield 27.2 below the Shelf 27.3 is allowed); each must reach the shallower
depth's highest average (Arch Pass, 20.7). With the basic drill (no tier 3)
the Deep's mineable average is 35, equal to the Ridge's: allowed, since the
better drill is what opens the Deep's top value (Tools & Gear). The
validation report also prints, as an observation, the best single-zone haul
(the most valuable `pack_slots` pieces of one zone) beside `H_ref`: the Deep's
is 1,580 with the better drill, about 2.5 times `H_ref` (Open Questions, 9).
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
(validation). Validation also refuses shares whose sum differs from 1 by more
than 0.001, and any zone where `visit_share_z × pack_slots > pieces(z)` (the
estimate would take more pieces than the zone holds; today the largest is the
Deep, 4.8 of 29). Tier-3 yield assumes the better drill; a basic-drill player
cannot mine sunstone or tidestone (Economy, R2), so their real yield shifts to
tier 2: an observation the pacing report prints, not a failure.
**Example:** gild: 0.7 × 16 × (0.05 × 3/7 + 0.30 × 4/29 + 0.15 × 9/13 + 0.10 ×
3/7 + 0.30 × 9/29) = 11.2 × 0.3025 = 3.39.

### F4. Choosing a recovery point

The recovery_point formula is defined as:

`n = the route node nearest x`; `P_far = { p in P : walk(p, ship) ≥ walk(n, ship) }`.
**Not chased:** `chosen = argmin over p in P_clear of walk(p, n)`, where `P_clear = { p in P : distance(p, c) ≥ recovery_clear_m for every awake creature c }`; if `P_clear` is empty, `chosen = argmax over p in P_far of min over c distance(p, c)`.
**While any creature is chasing the player:** `chosen = argmin over p in P_far′ of walk(p, n)`, where `P_far′ = { p in P_far : distance(p, c) ≥ recovery_clear_m for every awake creature c not chasing the player }` (the chasers' clearance is ignored); if `P_far′` is empty, use `P_far`; if `P_far` is empty, the point with the largest `walk(p, ship)`.
Ties in every branch go to the lower point id. **Walk direction** (designer,
2026-12-01, ADR-0011 choice E): `walk(p, n)` is measured from the player's
position to the recovery point, the way the player would walk, so a point
the player could reach only by climbing back up a one-way drop is far,
however close it looks.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| x | vector, `m` | on walkable ground | calculated (Player Controller: last grounded position) | Where the player last stood, never where they fell to |
| n | route node | — | calculated (R9: the node nearest x) | x on the route graph |
| walk(a, b) | float, `m` | 0 to 400 | calculated (R9: route graph, baked distances) | Walking distance along the route graph: `walk(p, ship)` is p's baked distance to the exit; `walk(p, n)` runs from the player's node n to the point p, the way the player would walk, so a one-way drop counts only downward (designer, 2026-12-01, ADR-0011 choice E) |
| P | set | 1 or more points | layout (R7, the landing point included) | Recovery points |
| c | vector, `m` | — | calculated (Creature AI: awake creatures, hunters included) | Positions of awake creatures |
| recovery_clear_m | float, `m` | 0 to 30 | data file (12) | How far from an awake creature a point must be |
| chosen | point | one of P | calculated | Where the player is placed |

**Output Range:** always a point (P is never empty: the landing point is in
it). With `recovery_clear_m` 0 the creature filter is off and the nearest
point always wins. A creature exactly `recovery_clear_m` from a point leaves
it allowed (≥). With every route node within 15 m of a point (R7), the chosen
point is within 15 m walk of the player whenever no creature is near. A
chased player may be placed near a chaser (the chase continues, which is the
point) but never nearer the ship and never beside a creature that was not
already after them.
**Example:** a player stuck in Midfield; the nearest point is 8 m away but a
burrower is awake 5 m from it; the next is 21 m away and 30 m from the
burrower: the 21 m point is chosen.

### F5. Dens cover the seams

The den_cover formula is defined as:

`cover = |{ seams s with depth(zone(s)) ≥ 1 and some den d with distance(s, d) ≤ hear_radius }| / |{ seams s with depth(zone(s)) ≥ 1 }|`; validation requires `cover ≥ den_cover_min`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| hear_radius | float, `m` | 8 to 60 | data file (Perception; provisional 26 from the prototype) | How far drilling is heard |
| den_cover_min | float, `share` | 0.5 to 1 | data file (0.8) | Share of seams at depth 1 or more that must be within earshot of a den |
| cover | float, `share` | 0 to 1 | calculated | The share achieved |

**Output Range:** 0 to 1. On the prototype's positions with these dens,
cover is 0.96 (24 of the 25 seams at depth 1 or more; the one exception is a
Shallows seam). "Depth 1 or more" is the set everywhere this check is named
(it is every zone but Landing); `distance(s, d)` is straight-line distance
from the seam's drilling point to the den, since noise ignores rock
(Perception). With no seams at depth 1 or more the check is skipped and
validation says so. Perception changing `hear_radius` re-runs this check: a
smaller radius can fail the layout until dens move.
**Example:** 22 of 25 seams within 26 m of a den: 0.88 ≥ 0.8: passes.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If a player is outside the bounds, below the kill height or caught by
  the stuck rule**: they are placed at F4's point (Player Controller, R9),
  measured from their last grounded position snapped to its nearest route
  node (R7), never from where they fell to. It is never a death and never the
  ship unless the landing point is the nearest clear point for a player who
  is not chased.
- **If every recovery point is within `recovery_clear_m` of an awake
  creature**: the point furthest from its nearest awake creature is used, but
  only among `P_far`, the points not closer to the ship by walking distance
  than the player's node (F4), so the fallback is never a free trip home.
  While a creature is chasing the player the chased rule applies instead (R7,
  F4): the nearest point in `P_far` clear of every non-chasing creature.
- **If a recovery would place the player on safe ground** (the landing point
  is nearest): allowed only when it is the nearest clear point by walking
  distance for a player who is not chased; F4's fallbacks and the chased rule
  take points from `P_far` only, which holds the landing point only when the
  player's node is at the exit. Recovery points are never added on safe
  ground, so this happens only near the ship already.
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
- **If two zone outlines overlap**: the zone whose height band holds the
  point wins; if two still do, the deeper zone, and at equal depth the
  record's `priority` (R2's stacked ground), not the id. A point in no zone (a gap in authoring) belongs to the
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
  boulder): the bake's scene check (R9) refuses any seam with no walkable
  route node whose eye point (1.6 m above it, Player Controller's
  `eye_height`) is within `mine_range_m` (3.6 m; Mining owns the value) of its
  drilling point in a straight line, with a clear line from that eye point to
  the drilling point (Mining R1's rule, so a baked seam is always reachable).
  `mine_range_m` is a `restart` key (Mining's Tuning Knobs), so it never
  changes mid-session, and a new value must pass this check at the next bake.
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
| Game Data & Tuning (1) | Hard | `zone` kind, `tuning.asteroid_world`, the layout record's loading | Approved |
| Ore & Item Economy (4) | Hard | Ore ids, worth, tier, family (R3, F2, F3) | Approved |
| Player Controller (6) | Soft | `walk_speed` (F1), `slope_limit_deg`, `step_offset` (R6, R9's player agent), last grounded position (F4) | Approved |
| Pack (8) | Soft | `pack_slots`, `full_pack_walk_slow` (F1), `full_pack_slow` | Approved |
| Oxygen (19) | Soft | `oxygen_tank_s` (F1) | Designed (420) |
| Perception (18) | Soft | `hear_radius` (F5), `aggro_m` per creature (R4, R7) | Designed (26; 6 and 11) |
| Mining (21) | Soft | `mine_range_m` (R3's reach check) | Designed (3.6) |
| Creature AI (20) | Soft | Creature states (F4's chased rule), creature agent sizes (R9) | Designed |
| Run Flow (22) | Soft | `safe_radius` (R4, R5) | Designed (34) |

The systems index (Depends On re-derived 2026-11-30) lists Game Data & Tuning
and Ore & Item Economy, the Hard rows; the soft rows are values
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

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `return_share_max` | float | 0.333 | 0.2 | 0.5 | 0.01 | share | restart | A small, cramped asteroid | The walk home eats the run; deaths on the way back feel unreadable | F1: "a third of a tank gets you home" |
| `stock_min_packs` | float | 4 | 2 | 6 | 0.5 | count | restart | The rock runs out before the pack fills | (only a floor) | F2 |
| `den_clear_m` | float | 8 | 0 | 30 | 1 | m | restart | Dens at the edge of safety | The Shallows lose their first den | R4 |
| `den_cover_min` | float | 0.8 | 0.5 | 1 | 0.05 | share | restart | Safe seams at depth 1 or more; no bet | Every seam must sit by a den; layouts get crowded | F5, the concept's "every seam a small bet" |
| `recovery_spacing_max_m` | float | 30 | 10 | 60 | 5 | m | restart | Many points to author | A recovery becomes a free trip | R7 |
| `recovery_clear_m` | float | 12 | 0 | 30 | 1 | m | live | A stuck player lands next to a creature | The point chosen is far from where they were | F4 |
| `edge_wall_min_m` | float | 4 | 2 | 10 | 0.5 | m | restart | The edge looks walkable | (only a floor) | R6 |
| `den_aggro_margin_m` | float | 2 | 0 | 10 | 0.5 | m | restart | Seams and recovery points at the edge of a den's aggro | Dens pushed away from seams; F5 harder to meet | R4, R7 (Perception OQ3) |
| `kill_margin_m` | float | 5 | 1 | 20 | 1 | m | restart | Uneven ground triggers it | A long fall before recovery | R6 |
| `drop_max_m` | float | 3 | 0.5 | 6 | 0.5 | m | restart | Raised ground must be walled | Drops become escapes from pursuers | R6 |
| `route_node_spacing_m` | float | 2 | 0.5 | 5 | 0.5 | m | restart | Large record, slow bake | Distances too coarse for F4 | R9 |
| `h_ref_warn_share` | float | 0.15 | 0.05 | 0.5 | 0.05 | share | restart | Warnings for every estimate | Real drift unnoticed | F3 against Economy's H |

### Navigation tuning set: `tuning.navigation`

Owned by this system (ADR-0011 D9, synced 2026-12-01); read by Creature AI,
Run Flow and Hunter Escalation through the host's world query. All `restart`
unless marked `live`. Defaults are ADR-0011's. Ranges (min, max, step) were
set 2026-12-03 (pre-production gate fix, designer's standing approval) from
ADR-0011's budgets and checks, as each row's Range basis says.

| Knob | Default | Min | Max | Step | Unit | Apply | Meaning | Range basis |
|---|---|---|---|---|---|---|---|---|
| `path_corners_max` | 64 | 16 | 128 | 16 | count | restart | Path buffer capacity; the bake check keeps sampled paths at or below half | The bake check (sampled paths ≤ half) must still pass at the minimum; the maximum bounds `PathBuffer`'s preallocated memory per creature |
| `path_requests_per_tick_max` | 6 | 1 | 6 | 1 | count | live | Path requests per tick across all creatures (Creature AI R8) | ADR-0011 D4: 6 × 0.05 ms is the `TryPath` share of Creature AI's 0.5 ms p95; above 6 the split no longer fits. Lowering it is D4's first lever |
| `from_snap_m` | 0.75 | 0.5 | 1.5 | 0.25 | m | restart | Snap of a creature's own position onto its navigation | Min above the 0.45 m step a creature climbs (Creature AI R8); max below a 1.0 m body height plus margin so a snap does not jump to stacked ground |
| `target_snap_m` | 1.0 | 0.5 | 2 | 0.25 | m | restart | How far a player may stand from creature-walkable ground and still be reachable (designer, 2026-12-01, ADR-0011 choice D) | Min above the 0.45 m step; max 2 keeps a player on a ledge or crate out of reach (choice D's intent). Hunter Escalation's `rise_sample_m` uses the same value |
| `ground_snap_m` | 0.75 | 0.5 | 1.5 | 0.25 | m | restart | Creature re-grounding after a step | As `from_snap_m` |
| `fact_reuse_m` | 0.5 | 0.1 | 2 | 0.1 | m | restart | Run Flow R11's per-pair path cache: fresh while neither has moved further | Max 2 stays under `target_snap_m`'s max, so a reused answer is never staler than the reach rule's own tolerance; min 0.1 still reuses a standing player's answer |
| `refusal_queries_per_tick_max` | 4 | 1 | 4 | 1 | count | live | Run Flow R11's path checks per tick, all players | ADR-0011 D7 and ADR-0007: the worst tick (4 cold `HasPathTo`) is budgeted ≤ 0.35 ms; above 4 it is not. Lowering it is D7's first lever |
| `safe_stripe_width_m` | 1.0 | 0.25 | 1.0 | 0.25 | m | restart | Width of each Not Walkable modifier-volume stripe that marks safe ground in creature navigation (ADR-0011 D2; replaced `safe_prism_sides` 2026-12-01) | N6 verified 1.0 m (edge 34.60–35.19 m for a 34 m circle); wider stripes over-cover the circle further, narrower ones only tighten the fit at more volumes |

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
- `oxygen_tank_s` (Oxygen, 420 s).
- `aggro_m` per creature (Perception's `senses` block on each `creature`
  definition: burrower 6 m, spitter 11 m).
- `mine_range_m` (Mining, 3.6 m).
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
  walk from the ship (F1), so a 10 to 15 minute run (the MVP's hypothesis; it needs canisters,
  since the tank alone lasts about seven minutes, Oxygen F2 and Open Questions
  6) holds several trips' worth of decisions, not a hike.
- **Performance budget.** The asteroid scene holds at 60 fps on
  the reference machine (ADR-0007) with every creature awake: target at most 4 ms of the frame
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
   and 2, **WHEN** the zone is asked, **THEN** the depth-2 zone is returned;
   for two outlines of equal depth whose height bands both hold the point, the
   one with the higher record `priority` is returned whatever the ids; a point
   above one zone's band is given the other zone; a point in a gap is given
   the nearest zone and validation lists the gap. *(Logic)*
3. **GIVEN** the layout, **WHEN** validation checks seams, **THEN** every
   seam's tier is at most its zone's depth plus one, tier 3 appears only in
   the Deep, both families appear at every depth from 1 to 3, and no seam of
   tier 2 or more lies on safe ground; test layouts with a sunstone seam in
   Midfield, and with a tier-2 seam on safe ground, each fail naming the
   seam. *(Logic)*
4. **GIVEN** the layout and `safe_radius` 34, **WHEN** validation checks dens,
   **THEN** none lies within 42 m (`safe_radius` + `den_clear_m`) of the
   ship, and zones hold R2's counts; a test den at exactly 42 m passes and one
   at 40 m fails. *(Logic)*
5. **GIVEN** the baked record, **WHEN** the bake's scene checks run, **THEN**
   every zone has its entrance point in the record, and from 1.6 m above each
   a line to at least one of the beacon's sample points meets no rock collider
   (the invisible crest walls ignored); a test scene with a rock blocking
   every line from one entrance fails naming the zone. *(Logic)*
5b. **GIVEN** the asteroid scene, **WHEN** a capture is taken from 1.6 m above
    each zone's entrance point facing the ship, **THEN** the beacon is in view
    in every capture, and the captures are kept in `production/qa/evidence/`.
    *(Visual)*
6. **GIVEN** the run starts, **WHEN** the player is placed, **THEN** they stand
   on the ship's ramp at the landing point facing the Shallows, inside safe
   ground (`IsSafe` true), and the exit volume is at the ramp's foot.
   *(Integration with Run Flow and Player Controller)*
7. **GIVEN** the authored scene, **WHEN** the bake's scene checks run (R6,
   R9), **THEN** every point of the outer edge of walkable ground meets a
   slope steeper than 45° rising at least 4 m, with the backstop collider
   along the bounds outline; every interior drop is walled or a one-way drop
   of at most 3 m recorded in the route graph; and a drop straight down from
   every point of every walkable edge lands on ground joining the main
   walkable area within 0.5 m. Test scenes with a walkable V of two slopes
   over 45°, a pit deeper than 0.45 m with no way out, and an unwalled 4 m
   interior drop each fail naming the place. *(Logic)*
8. **GIVEN** a player in Midfield, **WHEN** each of the three triggers occurs
   in turn (outside the bounds, below the kill height, caught by Player
   Controller's stuck rule), **THEN** each time F4's point, measured from the
   player's last grounded position, is returned and they are placed there,
   alive, with the "Unstuck" notice. *(Integration with Player Controller)*
9. **GIVEN** the recovery points, **WHEN** validation runs, **THEN** every
   route node lies within 15 m walking distance of a recovery point (the
   coverage rule, R7), none lies on safe ground except the landing point, and
   none lies within a den's `aggro_m` + 2 m; test layouts with a route node
   16 m from its nearest point, and with a recovery point inside safe ground,
   each fail naming it. *(Logic)*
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
    3,830, and the stock check passes (111 ≥ 64); test layouts where the
    Ridge averages more than the Deep, and with 63 pieces in all, each fail
    naming the values. *(Logic)*
13. **F3. GIVEN** the visit shares and success rate 0.7, **THEN** expected
    yields are ochre 1.53, seaglass 1.47, gild 3.39, verdite 3.42, sunstone
    0.70, tidestone 0.70 (±0.01), `share_amber` 0.499 and `H_ref` 622; a test
    with shares summing to 0.9 fails validation. *(Logic)*
14. **F4. GIVEN** `recovery_clear_m` 12, points at 8 m and 21 m walk from the
    player's node and an awake, not-chasing creature 5 m from the 8 m point,
    **THEN** the 21 m point is chosen; a creature exactly 12 m from a point
    leaves it allowed; two points at equal walk → the lower id; with every
    point near a creature, the point furthest from its nearest creature among
    those not closer to the ship is chosen, never the landing point from
    Midfield; with no creature awake, the nearest point. **Chased:** with a
    burrower Chasing the player, the nearest point not closer to the ship by
    walk is chosen even if the chaser is beside it, but not one within 12 m of
    a second, non-chasing awake creature; a player below the kill height is
    measured from their last grounded position. *(Logic)*
14b. **GIVEN** `safe_radius` 34, **THEN** `IsSafe` is true at 33.9 m and 34.0 m
    from the ship's centre and false at 34.1 m; validation fails a layout with
    no crest backstop on an outer edge, a kill height above the lowest
    walkable point minus 5 m, an interior drop over 3 m not walled, a seam or
    recovery point within a den's `aggro_m` + 2 m, or a route node more than
    15 m walk from a recovery point. *(Logic)*
15. **F5. GIVEN** the layout's dens and `hear_radius` 26, **THEN** cover is at
    least 0.8; with `hear_radius` set to 10 in a test, validation fails and
    names the uncovered seams. *(Logic)*
16. **GIVEN** a seam whose drilling point is more than `mine_range_m` (3.6 m)
    in a straight line from the eye point (1.6 m above) of every walkable route
    node, or reachable only through rock, **WHEN** the bake's scene checks run,
    **THEN** it fails naming the seam; a seam 3.5 m from one node's eye point
    with a clear line passes. *(Logic)*
17. **GIVEN** a profiler capture in the Deep with every creature awake, **THEN**
    the frame holds 60 fps on the reference machine (ADR-0007). **GIVEN** a micro-benchmark
    of the zone and `IsSafe` queries on the shipped record, one player per
    frame over 600 frames, **THEN** every frame's queries take under 0.05 ms
    (maximum, not average). *(Performance)*
18. **GIVEN** a capture of each zone, **THEN** rock saturation is at or below
    20% measured on the capture, no environment material other than ore is
    smooth (art bible: matte rock, only ore may be smooth), and the Deep has
    no sunlight. **GIVEN** two captures of each zone taken a few seconds apart
    with the player and camera still, **THEN** they differ only in ore glow
    and creature movement (seams do not move when idle). The captures are
    kept in `production/qa/evidence/`. *(Visual, lead sign-off)*

**Playtest questions** (not pass / fail): does the light tell the player how
deep they are? Does the Shelf-or-Midfield choice change with what the home
needs? Is a run 10 to 15 minutes?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | **Decided 2026-12-01 by the designer (ADR-0011 D1, D2, D5; choices A–E confirmed):** the host queries Unity's navigation with the run scene loaded; the route graph is baked from a bake-only player navigation mesh. Creatures need pathfinding: does the host query Unity's navigation with the asteroid scene loaded (true in solo), or baked data independent of the scene (ADR-0001's plain-C# rules)? | technical-director (`/architecture-decision`) | Done |
| 2 | ~~Is there a pause-menu "return to a recovery point" on a run, and is it refused while a creature hunts the player?~~ **Answered** by Run Flow R11: yes, F4's choice, refused while an awake creature within `recovery_refuse_m` (20 m) has a navigation path to the player (designer, 2026-11-30: a pit-stuck player may return), always offered when Player Controller reports the player stuck. | Run Flow (22) | Done (2026-11-29 review) |
| 3 | Economy's yield price counts each ore id alone, but refine-down turns one tier-2 piece into three tier-1 (Economy, R2). With F3's yields, 8 seaglass reads as 5.4 runs while the teal family's tier 2 supplies about 10 seaglass-worth per run. Should the pacing report count refine-down supply? | Ore & Item Economy (4), economy-designer | Next Economy revision, before `/balance-check` |
| 4 | ~~Oxygen's low warning (prototype 30%) is below "a third of a tank gets you home" (F1).~~ **Answered** by Oxygen R3 and F4: `oxygen_low` 0.40 (168 s) ≥ `return_share_max` 0.333 (139.86 s) + `low_margin_s` 25 s. Raising `return_share_max` past that line would reopen it. | Oxygen (19) | Done (2026-11-29 review) |
| 5 | `visit_share` per zone is an estimate. Replace with measured shares from Unity playtests (Run Flow or analytics can log the zone of each piece mined). | game-designer | After the first playable run |
| 6 | Zone names are provisional ("the Shelf" replaces the prototype's "Ember Shelf", since Ember is no longer an ore). | writer, world-builder | Before the zone-name string freeze |
| 7 | Variety: the MVP's asteroid is fixed. Tier 1a's several asteroids, or seeded seam variation, decide whether a known map wears thin. | game-designer | Tier 1a planning |
| 8 | The Deep's light and overhangs need a 60 fps check; if it fails, overhangs go first, the lamp stays. | technical-artist | First asteroid grey-box |
| 9 | The Deep alone holds 29 pieces (more than a pack); with the better drill its best haul is about 1,580, 2.5 × `H_ref`, so a straight run to the Deep may dominate. Cap the Deep below a pack, or accept it as Pillar 2's risk past eight dens? Deferred to playtest (2026-11-29 review, designer's standing approval). **Decided 2026-11-30 by the designer: accepted for the MVP; a straight run to the Deep is a playtest signal (log per-zone pack composition), not a rule change (cross-GDD review D5).** | game-designer | Done |
| 10 | Should F1 also have a floor (a minimum walk home) so the walk stays meaningful? Not for the MVP (2026-11-29 review); tune after playtest. | game-designer | First Milestone B playtest |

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

### Decisions by the designer (2026-11-30, Milestone B reviews)

11. **Confirmed (no value change):** every seam's drilling point lies at least
    `den_aggro_margin_m` (2 m) beyond each den's `aggro_m` (R4's "a bet, not a
    fight"); a den-free route reaches every zone's entrance (R4's "a way
    through"); `stock_min_packs` ranges 2 to 6 (F2).

### Decisions by the designer (2026-11-30, cross-GDD review)

12. Decided 2026-11-30 by the designer: **a straight dive to the Deep is
    acceptable for the MVP** and is a playtest signal (Open Questions, 9;
    cross-GDD review D5). The tuning table's "build" cells now read
    `restart` (Game Data & Tuning R1; C1).
