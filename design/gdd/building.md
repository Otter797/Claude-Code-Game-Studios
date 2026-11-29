# Building

> **Status**: In Review (design review 2026-11-29: NEEDS REVISION; revisions applied, awaiting re-review)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-29 (design-review revisions: geometry and lattice, stairs, shelter snapshot and `SimulateStorm`, inner-wall exposure, amber repair basis, partial repair, readiness, refusal strings, F5 and F6, acceptance criteria; earlier the same day, later-tier additions requested by Visual Feedback & Lighting, Farming, Melee Combat & Bosses, Market & Trading)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 5 (Home is the scoreboard), Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 5 is served by rules: amber pieces cost run ore and carry its trim (R3; Visual/Audio), so the haul becomes the walls; the home is walked through, never a menu. Pillar 2 by damage that reads by silhouette, a shelter rule a player can check by walking round (R8), a one-action repair (R10) and a CI-enforced guarantee that a ready home survives any one storm (F2, R12). Pillar 3 by stick homes falling after two unrepaired storms and unsheltered furnishings being exposed (R7, R9), with nothing softening it. Pillar 1 by amber pieces giving run ore a home use. Anti-pillar "no busywork upkeep" holds: nothing decays without a storm, one repair fixes all, amber needs none at strength 1. Not a pillar issue but a feasibility risk: F5 needs nearly flat building ground (Open Questions, 1). Re-checked after the 2026-11-28 revision with Storms (damage capped at one per storm): Pillar 2's guarantee is now held for both storm strengths, and strong storms give amber pieces a readable reason to repair; APPROVED stands.

## Summary

Building lets the player snap together a home on a 3 m grid laid over the
valley's building ground (foundations, floors, walls, doorways, roofs, stairs, and a stash, workbench
and table), paying from the pack and nearby stashes, in rough rock-and-stick
or storm-proof amber made from run ore. It keeps each piece's condition:
storms chip and then topple exposed pieces, one hammer repair fixes the whole
home, and a roof overhead is what keeps a stash safe. It owns the home model
that Storms, Stash, Crafting and saving all read.

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Home Valley, Ore & Item Economy, Session & Authority, Input, Player Controller, Tools & Gear, Save & Load`

## Overview

Building lets the player put a home together, piece by piece, on the valley's
building ground: foundations, floors (which are also the ceilings of the room
below), walls, doorways, roofs and stairs, plus the furnishings that live in a
home, a stash, a workbench and a table. Pieces snap to a 3 m grid, cost
materials taken from the pack and nearby stashes, and come in two tiers: rough
**rock-and-stick** pieces made from the valley, and **amber** pieces made from
ore brought back from runs, which stand up to storms. Building also keeps each
piece's **condition**: storms chip and then topple the pieces exposed to them,
and one hammer repair fixes the whole home. And it answers the question the rest
of the home depends on: **is this piece under a roof?**

As a system, Building owns the *home model*: a set of structures, each with an
anchor and its own grid, each piece with a stable id, a type, a cell, a
rotation and a condition (ADR-0003, Decision 2). It is plain C#, session-level
Simulation state, saved after every change (ADR-0003, Decisions 1 and 9), and
it exposes to other systems exactly what ADR-0003 names: `TryPlace`,
`TryRemove`, `TryRepairAll`, the shelter query `IsSheltered(pieceId)`, and the
narrow `IStructureDamage` that Storms calls. Building never refers to Storms
or Stash (ADR-0003, Decision 6).

This document settles the question ADR-0003 left to it before save format 1 is
frozen: **every piece belongs to a structure and sits in a grid cell; no piece
carries a free position** (R2). A furnishing placed on open ground starts its
own one-piece structure.

For the player, Building is the home becoming the scoreboard (Pillar 5): what
they made by hand at first, and what their hauls made later, standing in the
valley where they can walk through it. Without it there is no home to lose to
a storm and no place for the haul to pay into.

## Player Fantasy

**Framing: both.** The player builds directly (choose, aim, place, remove,
repair); under it is the home model, the shelter rule and the storm damage
they never see as numbers, only as shapes.

**Creative-director lens applied** (`lens-creative-director.md`, in-session):

1. **"I built this, and it stood."** *Moment:* the forecast says a storm is
   twelve minutes out; the player swings the hammer once, the leaning walls
   snap straight, and after the storm they walk out to find the amber-walled
   hall untouched while the old stick lean-to beside it lies in rubble.
   *Pillar 2: "Storms at home follow the same rule: they are always forecast,
   with their strength shown and time to prepare."* Asks of the design: damage
   that reads by shape, a repair that is one action, and run-material pieces
   that visibly resist.
2. **"My hauls, made into walls."** *Moment:* back from a rich run, the player
   spends the amber on a new roof and steps inside to see the stash, safe and
   visible under it, glowing with ore. *Pillar 5: "Wealth is something you see
   and walk through, not a number."* Asks of the design: amber pieces cost run
   ore and look it; the home becomes the most colourful place in the game.
3. **"A roof over what matters."** *Moment:* the player walks around the home
   checking which side the stash sits under the roof, and moves it inside
   before the storm. *Pillar 3: "It looks friendly and colourful; it plays
   seriously."* Asks of the design: a simple, visible shelter rule and a real
   loss when it is ignored.

**Chosen: 1, "I built this, and it stood", with 2 as the long arc** (logged).
The storm loop (forecast, prepare, survive) is what makes the home more than
decoration, and run materials turning into storm-proof walls is how the haul
pays into it. Framing 3 is a rule the design keeps (shelter is visible from
outside) rather than the fantasy.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Progression (Section 6 row *Progression*: game-designer primary,
systems-designer and economy-designer supporting); building is also spatial,
so the *Level/world* row's level-designer is added, and the systems index
assigns gameplay-programmer, added for feasibility.

- **game-designer.** Free building, but few piece kinds, so a home is quick to
  make and easy to read. The decisions that matter: where to put the stash
  (under the roof or not), when to repair (before the storm), and when to
  spend run ore on amber pieces instead of a better drill. Warns: if repair is
  fiddly or pieces fall to one storm, storms become upkeep (anti-pillar).
- **systems-designer.** Needs a socket model (which slots a cell has), a
  support rule so nothing floats, a deterministic storm application with a
  fixed order, a model-only shelter rule (ADR-0003, Decision 7), and a stated
  condition scale. Warns: cascades when a supporting piece falls must be
  bounded and ordered; player removal that would drop other pieces should be
  refused, not cascaded.
- **economy-designer.** Rock-and-stick pieces are free in worth and always
  re-makeable; amber pieces are the structural ore sink (Economy, R2: amber is
  structural) and repair is the `per_storm` sink (band 0.25 runs or less).
  Removal refunds must never pay more than was spent. Warns: Economy's one-off
  band of 0.5 to 3 runs fits a workbench, not every wall; per-wall prices must
  be judged by `ceiling_runs` instead (Open Questions, 3).
- **level-designer.** The building ground is level but not perfectly flat
  (every height within ±0.10 m of one reference height: Home Valley, R1).
  Foundations must meet the ground so the player can
  always step on (edges at most 0.45 m: Player Controller) and never wall
  themselves in without a way out.
- **gameplay-programmer.** Placement must be decided from the model and Home
  Valley's baked layout, never from scene colliders, so the host decides the
  same way with or without the scene (ADR-0001). The ghost may use colliders
  for looks only. 2,000 pieces is the design target (ADR-0003); support and
  shelter checks must be local, not whole-home searches, on every place.

**Tensions put to the decision** (autonomous: recommended taken, logged):
(a) furnishings on open ground start a one-piece structure (chosen) or must
stand on a foundation; (b) a removal that would leave pieces unsupported is
refused (chosen) or cascades; (c) costs come from the pack then stashes within
12 m (chosen) or from the pack only; (d) building needs no hammer, and removal
needs no hammer (chosen; Home Valley, Open Questions 5); (e) repair is all or
nothing or as much as the player can pay (**reversed at design review,
2026-11-29**: first all or nothing, now as much as the player can pay, in a
fixed order, R10, so a missing gild never holds the stick repairs hostage).

**R1. The grid and the sockets.** Every structure has its own grid of cells,
`cell_size_m` (3.0 m) square and `level_height_m` (3.0 m) tall. A cell is
named by three integers (x, y, level), level 0 at the foundations, up to
`max_levels` − 1 (levels 0 to 2). Each cell has these sockets:

| Socket | Holds | Count per cell |
|---|---|---|
| **Base** | A foundation (level 0 only) or a floor (level 1 and up) | 1 |
| **Edge** | A wall or a doorway, on one of the four sides | 4 (north, east, south, west) |
| **Top** | A roof (or nothing; a floor in the cell above also covers it) | 1 |
| **Inside** | A furnishing (stash, workbench, table) or half of a stair flight | 1 |

An edge between two cells is one socket shared by both cells, so a wall is
never doubled. **The top socket of cell (x, y, L) and the base socket of cell
(x, y, L + 1) are the same horizontal plane**: a roof in the one and a floor in
the other exclude each other (R4, Occupied). A piece's *rotation step* (0 to 3,
90° each) sets which way a furnishing or stair flight points and which face of
a wall or doorway looks outward; which of a cell's four edges an edge piece
takes is chosen by the aim (R4), not by rotation.

**Piece geometry** (the boxes R4 tests, the datum Presentation builds to):

| Part | Size and place |
|---|---|
| Level datum | Level L's walking surface is at the structure's foundation top + L × `level_height_m` |
| Foundation | The full 3 × 3 m cell, its top at the foundation top (F5); a skirt reaches down to the ground and is not part of the overlap box |
| Floor, roof | The full 3 × 3 m cell, 0.4 m thick, the floor's top on its level's datum, a roof's top on the next level's datum |
| Wall, doorway | 3 m long, 0.2 m thick, centred on its edge, from the level's datum to the next level's floor underside (2.6 m); a doorway's opening is 1.2 m wide and 2.2 m tall, centred |
| Stair flight | Fills both cells' inside space, rising from its level's datum to the next |
| Furnishing | Its own box from its definition, at most 1.5 × 1.5 m in plan, set against the back edge of its cell (rotation decides which edge), so a doorway always has a clear path |

Boxes overlap only when one is strictly inside the other by more than 0.001 m
(Home Valley's tolerance, R2): touching faces never count.

**R2. Structures and anchors (ADR-0003, Decision 2 settled).** A home is a set
of structures. A structure's anchor (position and facing, at the building
ground) is set when its first piece is placed. **Every anchor sits on the
building lattice**: a world-aligned grid of 3 m squares (`cell_size_m`) whose
origin is a datum corner of Home Valley's building ground, and every anchor
faces one of the four world directions (north, east, south, west). Every
structure's cells therefore line up with every other's, every box is
axis-aligned in the world, and two structures can never leave slivers or gaps
between them (revised at design review, 2026-11-29; the anchor is still stored
per structure, so the save shape is unchanged).

- A **foundation** placed in a lattice square edge-adjacent to an existing
  structure's foundation joins that structure. Next to two structures, it
  joins the one with the lower structure id; structures never merge or split
  in the MVP. Otherwise it starts a new structure anchored at that square,
  facing the world direction nearest the player's view (an exact 45° tie goes
  clockwise).
- A **furnishing** placed on open ground (not on a base socket) starts a new
  one-piece structure anchored at the lattice square it stands in, facing as a
  new foundation would. It is **refused** in any lattice square that already
  holds a piece of another structure (**Something is in the way**), so a lone
  furnishing is never later enclosed by another structure's walls and roof.
- **One structure per lattice column.** A piece is refused if any lattice
  square its boxes occupy holds a piece of another structure, at any level
  (**Something is in the way**). Shelter (R8) therefore never has to look
  across structures: whatever covers a column belongs to the column's one
  structure. A foundation can never be placed under a one-piece furnishing.
- Every other piece type needs a socket of an existing structure.
- **No piece has a free position.** Every saved piece has a structure and a
  cell; the save format needs no second shape (closes ADR-0003, Decision 14's
  open point).
- A structure whose last piece is removed or falls is deleted.
- **Structure ids are never reused** (decided 2026-11-29 by the designer,
  Open Questions 16). A new structure takes the `home` part's
  `nextStructureId` counter, which then rises by 1, as pieces take
  `nextPieceId`; a deleted structure's id is never given again. Both counters
  are saved in `home` (Save & Load, R2).
- **An edge piece's position is its cell plus one edge** (N, E, S or W), in
  one canonical form: each shared edge is stored once, on the cell with the
  lower x, then the lower y (R1's horizontal indices). A wall aimed at from
  the other cell is stored on that lower cell instead, so the same edge is
  always written the same way.

**R3. Pieces in the MVP.** Each piece type is a `piece` definition (Game Data &
Tuning, R2; owned here) with: `socket`, `tier` (`stick` or `amber`), `cost`
(id and count pairs), `storm_resist`, `storm_hp`, `exposure` (`shell` or
`inside`, R9), `supports` (what it can carry, R5), its boxes (for overlap and
footprint checks), `repair_basis` (the id and count pairs F3 charges repair
against: a stick piece's own cost; an amber piece's stick twin's cost, so
amber is repaired with valley materials and run ore is never spent on upkeep;
added at design review, 2026-11-29) and, for a stash, its `container` fields
(owned by Stash); for the hammer rack, its one-slot `container` (owned by
Tools & Gear, its R13).

| Id | Socket | Cost | `storm_resist` / `storm_hp` | Exposure |
|---|---|---|---|---|
| `piece.foundation.stick` | Base (level 0) | 6 rock, 4 stick | 0 / 2 | inside |
| `piece.floor.stick` | Base (level 1+) | 2 rock, 4 stick | 0 / 2 | inside |
| `piece.wall.stick` | Edge | 2 rock, 6 stick | 0 / 2 | shell |
| `piece.doorway.stick` | Edge | 2 rock, 5 stick | 0 / 2 | shell |
| `piece.roof.stick` | Top | 6 stick | 0 / 2 | shell |
| `piece.stairs.stick` | Inside, two cells | 2 rock, 6 stick | 0 / 2 | inside |
| `piece.foundation.amber` | Base (level 0) | 3 ochre, 1 gild, 4 rock | 1 / 3 | inside |
| `piece.floor.amber` | Base (level 1+) | 2 ochre, 1 gild, 2 rock | 1 / 3 | inside |
| `piece.wall.amber` | Edge | 3 ochre, 1 gild, 2 rock | 1 / 3 | shell |
| `piece.doorway.amber` | Edge | 3 ochre, 1 gild, 2 rock | 1 / 3 | shell |
| `piece.roof.amber` | Top | 3 ochre, 1 gild | 1 / 3 | shell |
| `piece.stairs.amber` | Inside, two cells | 2 ochre, 4 rock | 1 / 3 | inside |
| `piece.stash.stick` | Inside, or open ground | 4 rock, 8 stick | 0 / 2 | inside |
| `piece.workbench.stick` | Inside, or open ground | 4 rock, 6 stick | 0 / 2 | inside |
| `piece.table.stick` | Inside, or open ground | 5 stick | 0 / 2 | inside |
| `piece.rack.hammer` | Inside, or open ground | 3 rock, 4 stick | 0 / 2 | inside |

The hammer rack (added 2026-11-29 by the designer's decision, Tools & Gear
Open Questions 11) is a stick furnishing that holds one hammer; Tools & Gear
R13 owns what it does.

(`rock`, `stick`, `ochre`, `gild` are `material.rock`, `material.stick`,
`ore.ochre`, `ore.gild`: Economy, R2 and R11.) Every cost carries
`recurrence: one_off` (Economy, R10). Amber pieces cost amber ore, the
structural family (Economy, R2), and are where the haul pays into the home.
All costs are provisional until `/balance-check` (Open Questions, 3).
Workbench types beyond the stick workbench, and the stash's container size,
are set by Crafting and Stash; their piece definitions live in this catalog
with costs set here.

**Shapes the player's body needs** (Player Controller, Open Questions 2): a
foundation's top stands 0.05 to 0.40 m above the ground under it (F5), so its
edge is never above `step_offset` less the controller's skin width; a doorway is 1.2 m wide and 2.2 m tall; a
stair flight rises one level (3.0 m) over two cells (6.0 m), about 27°, with
steps of `level_height_m` ÷ round(`level_height_m` ÷ 0.3) (0.3 m with MVP
values) and one smooth ramp collider per stair flight under the stepped look; there is no other
raised edge the player must climb.

**Stair flights.** A flight's *anchor cell* is the cell aimed at; its second
cell is the neighbour its rotation points to, and it climbs from the anchor
cell towards the second. Its *landing* is the cell beyond the second cell at
level L + 1, entered across the second cell's far edge at L + 1. A flight
needs both cells' ceilings open (R4, Occupied) and is refused at level
`max_levels` − 1 or above (R4, Too high), since it would lead nowhere. The
landing is not required to hold a floor when the flight is placed (the player
may build the stair first), but the edge between the second cell and the
landing at L + 1 may hold only a doorway, never a wall (R4, Occupied).

**R4. Placing a piece.** In Build mode (R11) the player picks a piece type from
the build bar; a *ghost* follows the view ray from the eye up to
`build_reach_m` (6.0 m). **Targeting:** the ghost snaps to the nearest socket
*of a kind this piece can use*, whether or not the piece fits there, so the
refusal can be shown and the rules learned. For an edge piece, the ray's hit
point picks the nearest of the hit cell's four edges. If the ray hits nothing
in reach (aiming at a roof socket against the sky), the ray's end point is
used and the nearest usable socket within `snap_range_m` (1.5 m) of it is
taken. A foundation or furnishing aimed at open ground snaps to the lattice
square under the hit point (R2); a usable socket within `snap_range_m` wins
over open ground. Place sends `TryPlace(type, target, rotation)`, where target
is a structure, cell and socket, or a lattice square on open ground. The host
checks, in this order, and the first failure is the refusal; the words in
bold are exactly what the player reads:

1. **Session.** Home actions only At Home: Session & Authority's intent table
   and its refusal words (**Not now**, **Paused**, **Saving**, **Wrong
   place**).
2. **Known type and socket.** Unknown type or a socket that type cannot use:
   Malformed (a development log line only; the client never sends one, so the
   player never reads it).
3. **Too far.** The nearest point of the piece's boxes is more than
   `build_reach_m` from the player's reported eye position (the same measure
   the ghost uses): **Too far**.
4. **Occupied** (**Occupied**). The socket already holds a piece; or, for a
   roof, the base socket of the cell above holds a floor, and for a floor, the
   top socket of the cell below holds a roof (the shared plane, R1); or, for a
   stair flight, either of its cells' inside sockets is filled, either cell's
   top socket is filled or either cell's base socket at L + 1 is filled (a
   stairwell needs its ceiling open over both cells, so a 1.8 m capsule has
   headroom), or a wall or doorway stands on the edge between its two cells,
   or a wall stands on its landing edge (R3); or, for a floor or roof over
   either cell of a stair flight, that flight is there; or, for a wall or
   doorway on the edge between a flight's two cells, or a wall on its landing
   edge, that flight is there.
5. **Too high.** The cell's level is `max_levels` or more, or a stair flight's
   level is `max_levels` − 1 or more: **Too high**. (Checked before support,
   so aiming above the top level never reads as a support problem.)
6. **Nothing holds it up.** The support rule (R5) fails: **Nothing holds it
   up**, with a detail line naming what is missing (**Needs a wall below**,
   **Needs a floor**, **Needs a wall**).
7. **Ground.** For a piece that touches the ground (a foundation, a furnishing
   on open ground): Home Valley's `CheckFootprint` (**Outside building
   ground**) and the ground fit (F5: **Ground too uneven**).
8. **Arrival clearance.** Any box of any piece overlaps the primary arrival
   clearance (Home Valley's `CheckFootprint`): **Keep the landing spot
   clear**.
9. **Overlaps.** A box overlaps another structure's piece, or a lattice square
   the piece occupies holds another structure's piece (R2): **Something is in
   the way**. Or a box overlaps a player's capsule: every player in the
   session, each a vertical capsule of Player Controller's `capsule_radius`
   (0.35 m) and `capsule_height` (1.8 m) standing at that player's last
   reported position, tested against the boxes with the same strict
   tolerance: **You're in the way**.
10. **Home is full.** The home already has `max_home_pieces` (2,000) pieces:
    **Home is full**.
11. **Cost.** `TakeCost(cost, sources)` (Economy, R6) with sources: the
    player's pack first, then every stash piece whose centre is within
    `cost_stash_range_m` (12 m) of the player, nearest first (squared
    distances; ties by piece id). Refused **Not enough [item]** naming the
    first missing material in the cost's listed order.

**The ghost runs the same checks on the client** from the model it holds, so
it shows the reason before the click. Check 11 it judges from the counts the
build bar shows (pack plus stashes in range); the host's check stays the
authority, and a host refusal the ghost did not predict is shown the same way.

On success, in one Simulation step: the cost is taken, the piece is added with
the next piece id (never reused: ADR-0003) and condition 0, a stash's or
hammer rack's empty container is created through Economy's contract with the size its definition
names (Building creates it; it never calls Stash), the home's revision rises
and a change list is returned (ADR-0003 guidelines). The request is a save
point (ADR-0003, Decision 9).

**R5. Support.** Nothing floats. A piece is *supported* when:

| Piece | Supported if |
|---|---|
| Foundation | Always (it stands on the ground, F5) |
| Floor at level L | A wall or doorway stands on any edge of the cell below (level L − 1), **or** an edge-adjacent floor at level L is supported by that first rule (one-cell overhang) |
| Wall, doorway | A foundation or floor fills the base socket of either cell that shares the edge, at the same level, **or** a wall or doorway stands on the same edge one level below |
| Roof at level L | A wall or doorway stands on any edge of its cell at level L, **or** an edge-adjacent roof at level L is supported by that first rule (one-cell overhang) |
| Stair flight | Both its cells have a base piece at its level |
| Furnishing (and every later-tier inside piece) | Its cell has a base piece, or it is a one-piece structure on open ground |

"Adjacent" always means edge-adjacent (4 neighbours). **The overhang counts
from the ground footprint:** a floor, wall or roof may stand only in a column
that holds a foundation or is edge-adjacent to one that does, so a structure
can never step out more than one cell past its foundations, however many
levels it has.

**Locality.** Support only ever decreases when a piece leaves, so the set of
pieces that fall after a removal or a storm is the same whatever order it is
computed in. It is found with a worklist: when a piece leaves, re-test only
the pieces it could support (those in its own and the edge-adjacent columns,
from its level to one level above it); each piece that fails leaves in turn
and adds its own neighbours. Nothing scans the whole home. Ascending piece id
orders only the reported list (R7). Upper pieces may hang past the building
ground's edge only by this one-cell overhang; pieces that touch the ground
must be inside it (Home Valley, R2).

**R6. Removing a piece.** In Build mode, Remove Piece (hold X for
`remove_hold_s`, 0.6 s, a deliberate hold: Input, F2, with Input's and
Accessibility & Options' alternatives such as arm then confirm) on a piece
sends `TryRemove(pieceId)`. **Targeting:** the target is the first piece the
view ray hits within `build_reach_m`; it shows a hover outline (a pattern, not
colour alone) before the hold starts, the placement ghost hides while Remove
Piece is held, the target is locked when the hold begins, and moving the aim
off it cancels the hold. Any player in the session may remove any piece. No
hammer is needed (Home Valley, Open Questions 5: a player without a hammer can
always take down their own walls). Checks in order: session (as R4); **Too
far** (as R4); **Holds up other pieces** (removing it would leave any piece
unsupported by R5; the pieces it holds up are outlined); **Empty it first**
(its container is not empty: Economy's `not_empty`, checked through the
container contract, ADR-0003); refund room (F4: the refund goes to the pack,
then the same stashes as costs; if it does not all fit: **No room**, nothing
changes). On success the piece leaves the model, its empty container is
removed (Economy, `Remove`), the refund is added, the revision rises, and it
is a save point. A player standing on the removed piece drops to whatever is
below (no fall damage: Player Controller).

**R6a. Upgrade in place** *(decided 2026-11-29 by the designer, Open
Questions 13: foundations and floors first)*. In Build mode, with
`piece.foundation.amber` or `piece.floor.amber` picked, aiming at a standing
`piece.foundation.stick` or `piece.floor.stick` makes the ghost show
**Upgrade** on it instead of **Occupied**; Place then sends
`TryUpgrade(pieceId)`. The host checks, in order: session (as R4); **Too far**
(as R4); the target is a stick foundation or floor and the picked piece is
its amber version (else **Occupied**, as R4); **Cost**: the amber piece's
full cost, taken by `TakeCost` from the same sources as R4 check 11, with no
refund of the stick piece. On success, in one Simulation step, the piece's
type becomes the amber version in the same cell; it keeps its piece id,
structure, cell and rotation, and every piece it supports stays where it is;
its condition resets to 0 (sound). The revision rises, a change list is
returned, and it is a save point. Support never changes (the amber piece
supports what the stick piece did, R5), so nothing falls. A later removal
refunds the amber cost by F4, never the stick cost. Walls, doorways, roofs,
stairs and furnishings have no upgrade yet (Open Questions 13).

**R7. Condition and storm damage.** `condition` is an integer from 0 (sound)
to `storm_hp` − 1 (damaged); a piece whose condition would reach `storm_hp`
falls. Storms calls `IStructureDamage.ApplyStorm(strength)` (ADR-0003,
Decision 6); Building applies it deterministically:

1. Decide exposure (R9) and shelter (R8) for every standing piece **before**
   any damage: the *start-of-storm snapshot*.
2. Each piece exposed in the snapshot takes `damage = min(max_damage_per_storm,
   max(0, strength − storm_resist))` (F1, at most 1 with MVP values);
   condition rises by it.
3. Pieces whose condition reaches `storm_hp` fall: they leave the model.
4. Then every piece no longer supported (R5) falls too, found by R5's
   worklist; the result does not depend on order.
5. Return a `StormResult`: the ids damaged (still standing), the ids fallen
   (in ascending piece id order), and **`shelteredAtStart`** for every
   container piece still standing (its R8 answer in the snapshot). Fallen
   pieces are already out of the model. Their containers are not touched by
   Building: Storms removes them (ADR-0003, Decision 6).

**The snapshot protects containers too.** A container piece that was
sheltered at the start of a storm keeps its contents that storm even if its
roof falls during it; it is unsheltered from then on, and `IsSheltered`
answers from the model as it now stands. Storms must clear a standing
container only when its `shelteredAtStart` is false, not by calling
`IsSheltered` after `ApplyStorm` (Storms R6 step 3 does this: done
2026-11-29). A
player who saw a roof over the stash when the forecast came made the readable
choice (Pillar 2); the next storm finds it uncovered (Pillar 3).

**`SimulateStorm(strength)` for the forecast.** Building also exposes a pure
query, `SimulateStorm(strength) → StormResult`, which runs steps 1 to 5 on a
scratch overlay of conditions and fallen ids and changes nothing. `ApplyStorm`
is `SimulateStorm` followed by committing its result, so the forecast's
preview and the storm's effect come from one function and cannot differ.
Storms' `Preview` calls it instead of copying the home model (Storms R5 and
its Interactions row: done 2026-11-29). A player standing on or under
a falling piece drops or is left standing in the open; rubble has no collider,
so it never traps anyone.

Storms decides `strength`: 1 for a normal storm, 2 for a strong one (Storms,
R3). With MVP values a rock-and-stick shell piece goes sound → damaged →
fallen over **two** unrepaired storms of either strength (concept), and an
amber piece takes no damage from a normal storm and one from a strong storm
(concept: run materials "need little or no repair"). Strength decides *which
tiers* a storm reaches, never more than one step of damage per storm (revised
2026-11-28 with Storms).

**R8. The shelter rule (ADR-0003, Decision 7).** `IsSheltered(pieceId)` is
true when a standing **cover** piece (a roof in the top socket, or a floor in
the base socket) is in the same structure, directly above the piece's cell:
the top socket of its own cell, or the base or top socket of any cell above
it in the same column. A roof covers only its own column: there is no reach
sideways. A stair flight is sheltered only when both of its columns are
covered. A roof is sheltered when a cover piece stands higher in its own
column. Because a column belongs to one structure (R2), cover from another
structure never arises. The query reads cells, piece types and standing pieces
only, never physics or the scene. It is answered for any piece; Stash shows it
as "Sheltered", R9 uses it for exposure, and Storms reads the start-of-storm
answer from `StormResult` (R7). A one-piece structure on open ground is never
sheltered (nothing can cover it). Because roofs are visible from outside, a
player can walk round the home and see what is covered (art bible, Section 6).

**R9. Exposure.** `shell` pieces (walls, doorways, roofs, and any piece in an
edge or top socket) face the weather: a wall or doorway is exposed unless
**both** cells that share its edge are sheltered (R8), so an inner wall under
a full roof is never chipped; a roof is exposed unless a cover piece stands
higher in its column, so the top roof always is. `inside` pieces
(foundations, floors, stairs, furnishings) are exposed only when unsheltered
(R8). A home with a full roof therefore needs repair only to its outer shell,
and adding inner rooms adds no storm upkeep (revised at design review,
2026-11-29: inner walls were always exposed, which made upkeep grow with every
room, the busywork anti-pillar).

**R10. Repair.** At home, one press of Use Tool with the hammer equipped
(Tools & Gear, R8; not in Build mode; no aim needed; in Use Tool's toggle mode
the press opens the panel and does not latch) opens the **Repair panel**: how
many pieces are damaged, the total cost (F3) with have / need per material,
and, when the player cannot pay it all, how many pieces this repair will fix.
Confirming sends `TryRepairAll()`: Building walks the damaged pieces in the
**repair order** (highest `condition ÷ storm_hp` first, so the pieces nearest
to falling go first; then lowest level; then lowest piece id) and repairs
each piece whose share still fits what the sources hold (F3), skipping one
that does not; the cost of the repaired set is taken with `TakeCost` from the
same sources as R4, those pieces are set to condition 0 in one step, the
revision rises, and it is a save point. If not even the first piece in order
can be paid: refused **Not enough [item]**, nothing changes. Repair never
brings back a fallen piece: the player places it again. With nothing damaged
the panel says **"Nothing needs repair"** and cannot be confirmed. Every
repair cost carries `recurrence: per_storm` (Economy, R10). (Revised at design
review, 2026-11-29: all or nothing let one missing material block every
repair; one action still fixes everything when the player can pay.)

**R11. Build mode.** Build Mode (B) at home asks Building to enter Build;
refused on a run (Input: no change) or while the session is not At Home.
In Build: the build bar shows the piece types with their costs; Cycle Piece
and Next/Previous Piece choose; Rotate Piece turns the ghost by one step;
Place places; Remove Piece removes; Interact, Build Mode or Pause / Back
leaves (Input). No panel opens from Build (Input). The held tool is stowed
and any tool use in progress ends (Input: Use Tool is not live in Build; Build
mode is one of Tools & Gear's stow reasons). Movement and look stay live. The
session freezing, or any change to Panel or Menu context, leaves Build.

**R12. Home readiness.** The home is **ready** when no standing piece would
fall to one storm of `max_storm_strength`: for every piece, `condition +
min(max_damage_per_storm, max(0, max_storm_strength − storm_resist)) <
storm_hp` (F1's damage at the strongest storm). With MVP values every stick
piece must be sound, and an amber piece at condition 1 of 3 is still ready, so
amber honestly needs little repair (revised at design review, 2026-11-29:
ready used to mean every piece at condition 0). Building answers
`IsHomeReady()` for the run launch prompt and the forecast (art bible,
Section 7: whether "home ready / not ready" is shown is Storms' and Run Flow's
call). Readiness covers pieces only; whether every non-empty stash is
sheltered is `IsSheltered`, and Storms composes its own "ready" line from
both. By construction a ready home survives any one storm without a piece
falling, so a run shorter than Storms' minimum interval (50 minutes), which
meets at most one storm, cannot flatten a home that was ready at launch
(concept). A run longer than the minimum interval, or a load after an
abandoned run that resolves several storms (Storms, R6), can meet more than
one.

**R13. Limits.** At most `max_home_pieces` pieces in the home (ADR-0003's
design target of 2,000), at most `max_levels` levels. Every change raises the
home's revision number and returns a change list (pieces added, removed,
changed condition) so views update without rebuilding the home (ADR-0003
guidelines). Pieces reach Presentation as data and are never their own
networked objects (ADR-0003; how is an ADR-0001 amendment at the first Building
story).


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **New pieces.**

  | Id | Socket | Cost | `storm_resist` / `storm_hp` | Exposure | Tier |
  |---|---|---|---|---|---|
  | `piece.plot.soil` | Inside, or open ground | 4 rock, 4 stick | 0 / 2 | inside | Alpha |
  | `piece.plot.bed` | Inside, or open ground | 5 ochre, 3 gild, 2 verdite | 1 / 3 | inside | Alpha |
  | `piece.cookfire.stick` | Inside, or open ground | 6 rock, 4 stick | 0 / 2 | inside | Alpha |
  | `piece.tradepost` | Inside, or open ground | 6 verdite, 4 seaglass, 2 gild, 4 stick | 0 / 2 | inside | Full Vision |
  | `piece.trophy.titan` | Inside, or open ground | 1 `item.trophy.titan` | 1 / 3 | inside | Tier 3 |
  | `piece.decor.lantern` / `.banner` / `.rug` / `.fountain` | Edge or top / edge / base / open ground | 1 of its decor item | 1 / 3 | inside | Full Vision |

  Plots carry `plot_tier`, `plot_speed` and `plot_yield_mult` (Farming R1).
- **Item-backed pieces (Tier 3 and Full Vision).** A piece whose cost is one
  item (the trophy, decor) is placed in Build mode like any piece, the item
  taken from the pack; removing it (R6) returns the item **whatever its
  condition** (F4 does not apply to it), and it has no `repair_basis`, so F3
  never charges an item and a damaged trophy never blocks a repair. Because a
  fallen item-backed piece would destroy a one-of-a-kind item, these pieces
  take `storm_resist` 5 (never damaged by any storm the game can roll) in
  place of the 1 / 3 the table shows; their look carries no damage state
  (revised at design review, 2026-11-29). Plot removal with a crop follows
  Farming R11.
- **Decor sockets are not yet settled.** A lantern or banner in an edge socket
  would take a wall's place, a top-socket lantern a roof's, and a rug in the
  base socket a floor's. Before the Full Vision tier, decor gets sub-sockets
  that need a host piece (supported by it, falling with it, shell exposure on
  an outer face) (Open Questions, 17).
- **Storms and plots (Alpha).** A plot that falls loses its crop (Farming
  R10); R7 is otherwise unchanged.
- **A read of covered cells for Presentation (Vertical Slice; Visual Feedback &
  Lighting R10).** Building publishes a read-only query over the piece model,
  `CoveredCells(structureId)`, returning each cell and whether R8's cover rule
  covers it, so Presentation can build interior light and sound volumes per
  enclosed space. It reads the model only (never physics) and is recomputed
  after every home change, like Storms' preview.

### States and Transitions

**A piece:**

| State | Condition | Looks (art bible, Section 3) |
|---|---|---|
| **Sound** | 0 | Straight outline (rough inside it for stick) |
| **Damaged** | 1 to `storm_hp` − 1 | Chipped edges, a missing stick or stone, a lean (stick); scraped trim (amber) |
| **Fallen** | (out of the model) | A low rubble mound with no collider, shown until the next repair or until a piece is placed in that socket; not saved |

| From | To | Trigger |
|---|---|---|
| (none) | Sound | `TryPlace` accepted |
| Sound, Damaged | Damaged | A storm deals damage short of `storm_hp` (R7) |
| Sound, Damaged | Fallen | A storm brings condition to `storm_hp`, or support is lost in the cascade (R7) |
| Damaged | Sound | `TryRepairAll` accepted (R10) |
| Sound, Damaged | (removed) | `TryRemove` accepted (R6) |

**The player in Building:**

| State | Meaning |
|---|---|
| **Off** | On Foot; Build actions not live |
| **Build: ghost fits** | A piece type chosen, the ghost on a socket where every check passes, Cost judged from the build bar's counts (cream ghost) |
| **Build: ghost can't afford** | Every check but Cost passes (cream ghost outline with the cost line greyed and **Not enough [item]**) |
| **Build: ghost refused** | The ghost shows the first failing check (grey dashed ghost, cross, reason) |
| **Build: removing** | Remove Piece held on a target (hover outline, Input's hold ring; the ghost hidden) |
| **Repair panel** | Opened by the hammer; Panel context (Input) |

Entering and leaving Build follow Input's contexts (R11). The home as a whole
is **Ready** or **Not ready** (R12).

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Home Valley (5) | In | `CheckFootprint`, ground height at a point (for F5), the arrival clearance | Home Valley |
| Ore & Item Economy (4) | Both | `TakeCost` for costs and repair; `Add` for refunds; container create and `Remove`; `not_empty`; refusal names | Economy |
| Session & Authority (2) | In | Request path, home-action gate, save point after each home action | Session & Authority |
| Input (3) | In | Build Mode, Place, Rotate Piece, Cycle Piece, Next/Previous Piece, Remove Piece (deliberate hold), Interact; Use Tool (hammer) | Input |
| Player Controller (6) | Both | In: view ray, reported position, capsule. Out: piece colliders (Presentation) | Each its own |
| Tools & Gear (9) | In | The hammer's `repair` use reaches R10 | Tools & Gear (routing), Building (effect) |
| Save & Load (7) | Out | The `home` part: structures, anchors, pieces, `nextPieceId`, `nextStructureId`, edges in one canonical form (R2) | Save & Load stores; Building owns contents |
| Storms (14) | Out | `IStructureDamage.ApplyStorm(strength)` returning `StormResult` (damaged, fallen, `shelteredAtStart`), `SimulateStorm(strength)` for the preview, `IsSheltered`, `IsHomeReady` | Building; Storms calls, never the reverse |
| First-Run Guidance (28) | Out | Pieces in the home, `IsSheltered`, placed events, storm damage | Building |
| Farming (31), Melee Combat & Bosses (34), Market & Trading (35) | Out | Plot, trophy and trade-post pieces (Later-tier additions) | Building places; each owns its piece's use |
| Stash (12) | Out | Stash pieces and their containers keyed by piece id; `IsSheltered` for its "Sheltered" line | Building places; Stash owns the container rules |
| Crafting (13) | Out | Workbench pieces (type, position) | Crafting owns what a workbench crafts |
| Game Data & Tuning (1) | In | `piece` definitions, `tuning.building` | GDT (format), Building (values) |
| Home HUD & Panels (15) | Out | Build bar, ghost state and refusal, Repair panel data | Home HUD owns the look |
| Visual Feedback & Lighting (25), Audio (26) | Out | Change lists, condition, fallen pieces | Presentation |

## Formulas

**Systems-designer and economy-designer lenses applied**
(`lens-systems-designer.md`, in-session): every variable at its minimum, its
maximum and 0; costs checked against Economy's bands. One intended loop: run
ore → amber pieces → less repair → more time and ore for runs; it is damped by
amber's one-off cost and by the MVP's accepted ore ceiling (Economy, R10). No
loop pays out more than it takes: refunds never exceed cost (F4).

### F1. Storm damage to one piece

The `storm_damage` formula is defined as:

`damage = min(max_damage_per_storm, max(0, strength − storm_resist))` if the piece is exposed (R9), else 0; `condition' = condition + damage`; the piece falls if `condition' ≥ storm_hp`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| strength | int, `level` | 0 to 5 | calculated (Storms: normal 1, strong 2) | The storm's strength |
| max_damage_per_storm | int, `count` | 1 to 5 | data file (`tuning.building`) | Most damage one storm deals a piece (1) |
| storm_resist | int, `level` | 0 to 5 | data file (`piece` definition) | Strength the piece shrugs off |
| storm_hp | int, `count` | 1 to 10 | data file (`piece` definition) | Damage that fells it |
| condition | int, `count` | 0 to `storm_hp` − 1 | calculated (saved per piece) | Damage taken so far |
| damage | int, `count` | 0 to `max_damage_per_storm` | calculated | Damage this storm |

**Output Range:** condition rises by 0 or 1 with MVP values; a piece falls or stays.
**Boundaries:** strength 0 harms nothing; `storm_resist` ≥ strength makes a
piece immune to that storm; `storm_hp` 1 means one damaging storm fells it
(F2 refuses that for MVP strengths).
**Example:** `piece.wall.stick` (0 / 2) at strength 1: condition 0 → 1
(Damaged); the next storm → 2 = `storm_hp`, it falls. `piece.wall.amber`
(1 / 3) at strength 1: damage 0; at strength 2: damage 1. A stick wall at
strength 2: max(0, 2 − 0) = 2, capped to 1.

### F2. Storms to fall, and the one-storm guarantee

The `storms_to_fall` formula is defined as:

`n = ceil((storm_hp − condition) / damage)` when `damage > 0`, else infinite; and the catalog check `n(condition 0, strength = max_storm_strength) ≥ 2` for every piece type

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| storm_hp, condition | int, `count` | as F1 | data file / calculated | As F1 |
| damage | int, `count` | 0 to `max_damage_per_storm` | calculated (F1) | Damage per storm at a given strength |
| max_storm_strength | int, `level` | 1 to 5 | calculated (the largest `strength` among Storms' `storm.*` definitions: 2) | The strongest storm the game can roll |
| n | int, `count` | 1 to 10, or infinite | calculated | Unrepaired storms until the piece falls |

**Output Range:** with MVP values at `max_storm_strength` 2, stick pieces n = 2, amber pieces n = 3.
**The Building CI test fails the build** if any piece type has n < 2 from
Sound at `max_storm_strength`: a ready home must survive any one storm
(R12; concept: "a run of normal length cannot destroy a home that was ready
at launch").
The same check also runs when the catalog and tuning load, so a tuning change
can never slip past it between CI runs (`max_damage_per_storm` applies at
restart for that reason). `n` = infinite is held as an integer sentinel
(`int.MaxValue`).
**Boundaries:** with the damage cap at 1, any piece with `storm_hp` ≥ 2
passes whatever the strength; raising `max_damage_per_storm` to 2 would fail
every stick piece (0 / 2) at strength 2.
**Example:** amber wall at strength 2: damage 1, n = ceil(3 / 1) = 3.

### F3. Repair cost

The `repair_cost` formula is defined as:

`repair(m, S) = ceil( Σ over pieces p in S of basis(p, m) × repair_share × condition(p) / storm_hp(p) )` for each material m, where S is the set repaired

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| basis(p, m) | int, `count` | 0 to 999 | data file (`piece` definition, `repair_basis`) | Units of m in the piece's repair basis: a stick piece's cost; an amber piece's stick twin's cost (rock and stick only) |
| repair_share | float, share | 0 to 1 | data file (`tuning.building`) | Share of the basis a piece would cost to repair at condition = `storm_hp` (0.5); one step short of falling that is 0.25 for stick (1 of 2) and about 0.33 for amber (2 of 3) |
| condition(p), storm_hp(p) | int, `count` | as F1 | calculated / data file | How damaged the piece is |
| S | set of pieces | damaged pieces | calculated (R10) | Every damaged piece when the sources cover it; otherwise the pieces taken, in the repair order, while each still fits |
| repair(m, S) | int, `count` | 0 and up | calculated | Units of m this repair takes |

**Choosing S (R10).** Walk the damaged pieces in the repair order; add a piece
to S if `repair(m, S + p)` is within what the sources hold for every m;
otherwise skip it and go on. The Repair panel shows `repair(m, all damaged)`
and, when S is smaller, the count of pieces S fixes.
**Output Range:** 0 (nothing damaged) up to `repair_share × (storm_hp − 1) /
storm_hp` of every exposed piece's basis: a quarter of a stick piece's cost
and a third of its stick twin's for an amber piece with MVP values, at most
0.9 at the knob limits. Rounding up happens once per material on the sum, not
per piece. Repair never costs run ore (amber's basis holds only valley
materials), so every repair is worth 0 and inside Economy's `per_storm` band
whatever the home is made of; its real cost is valley gathering time, which
Open Questions 15 asks to bound.
**Boundaries:** `repair_share` 0 makes repair free (a playtest switch);
1 makes it cost a whole basis at condition = `storm_hp`.
**Example:** the *reference shelter* (one cell: 1 stick foundation, 3 stick
walls, 1 stick doorway, 1 stick roof) after one strength 1 storm: the roof
covers the foundation, so only the five shell pieces are damaged (condition
1 of 2). Rock: (2 + 2 + 2 + 2 + 0) × 0.5 × 1/2 = 2. Stick: (6 + 6 + 6 + 5 + 6)
× 0.25 = 7.25 → 8. **Repair: 2 rock, 8 stick**, worth 0, inside Economy's
`per_storm` band (0.25 runs or less).
**Example (amber, strong storm):** the same shelter built in amber after one
strength 2 storm: the five shell pieces are at condition 1 of 3. Basis rock
8 × 0.5 × 1/3 = 1.33 → 2; stick 29 × 1/6 = 4.83 → 5. **Repair: 2 rock,
5 stick**, less than the stick shelter's, and nothing at all after a normal
storm. (Before this review amber repair was charged in ore: about 0.33 runs
for this shelter and 1.28 runs for a 3 × 3 hall, over the band, so amber cost
more upkeep than stick.)

### F4. Removal refund

The `removal_refund` formula is defined as:

`refund(m) = floor( cost(p, m) × (storm_hp(p) − condition(p)) / storm_hp(p) )`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| cost(p, m) | int, `count` | 0 to 999 | data file | Units of m in the piece's cost |
| storm_hp(p), condition(p) | int, `count` | as F1 | data file / calculated | Damage state |
| refund(m) | int, `count` | 0 to cost(p, m) | calculated | Units of m returned |

**Output Range:** the full cost for a sound piece, down to `floor(cost /
storm_hp)` for one step short of falling. Never more than was paid, so no
place-remove cycle creates materials.
**Boundaries:** rounding down means a damaged piece of cost 1 refunds 0, so a
damaged amber piece always refunds 0 gild (floor(1 × 2/3)). Item-backed
pieces are outside F4: they always return their item (Later-tier additions).
**Example:** a damaged stick wall (condition 1 of 2): rock floor(2 × 1/2) = 1,
stick floor(6 × 1/2) = 3.

### F5. Foundation ground fit

The `foundation_ground_fit` formula is defined as:

`top = H_ref + foundation_nominal_m`; for each point k in K (the footprint's four corners, its edge midpoints and every height-grid sample inside it), `drop_k = top − ground(k)`; fits if `foundation_min_drop_m ≤ drop_k ≤ foundation_max_drop_m` for every k

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| H_ref | float, `m` | valley heights | data file (Home Valley's building-ground reference height, R1) | One height for the whole building ground |
| ground(·) | float, `m` | valley heights | data file (Home Valley's baked height grid, samples at most 1 m apart) | Ground height at a point |
| K | set of points | 8 + interior samples (about 17 for a 3 × 3 m footprint) | calculated | Where the ground is tested |
| foundation_nominal_m | float, `m` | 0.1 to 0.4 | data file (`tuning.building`) | Foundation top above the reference height (0.25) |
| foundation_min_drop_m | float, `m` | 0 to 0.2 | data file | Least the top may stand above the ground (0.05: never buried) |
| foundation_max_drop_m | float, `m` | 0.2 to `step_offset` − `skin_width_m` | data file | Most it may stand above the ground (0.40: steppable with the controller's skin width to spare) |
| top | float, `m` | valley heights | calculated | Height of every foundation top in the home |
| drop_k | float, `m` | any | calculated | Foundation edge height above the ground at point k |

Every foundation of every structure has the same top, so walking from one
structure onto another never meets a step. A furnishing on open ground stands
on a low plinth whose top is the same `top`, tested over its own footprint.
**Output Range:** true or false; refused **Ground too uneven** when false.
With MVP values a foundation fits where the ground lies from `H_ref` − 0.15 m
to `H_ref` + 0.20 m; Home Valley's building ground holds every height within
± 0.10 m of `H_ref` (its R1), so drops run 0.15 to 0.35 m and every
foundation on the building ground fits (OQ 1, answered by Home Valley).
**Boundaries:** the check refuses only after a layout patch breaks Home
Valley's flatness, or for a knob combination outside the Constraints line
(Tuning Knobs), which the catalog loader refuses: `foundation_min_drop_m <
foundation_nominal_m < foundation_max_drop_m`.
**Example:** `H_ref` 102.00 m → top 102.25 m; a sample at 101.90 m gives drop
0.35, fits; one at 101.80 m (outside Home Valley's ± 0.10) gives 0.45,
refused; one at 102.22 m gives 0.03, refused (buried).

### F6. Building's share of the rebuild set (published for Home Valley)

**Revised at design review (2026-11-29).** F6 used to define Building's share
as a workbench plus one repair (rock 6, stick 14). Home Valley now sizes the
rebuild for a *flattened* home and sums catalog costs itself (its F3 and F6),
so Building no longer computes a need; it publishes the list Home Valley
sums.

The `rebuild_building_need` formula is defined as:

`need(m) = Σ over pieces q in the reference shelter of cost(q, m) + cost(piece.workbench.stick, m)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| reference shelter | list of piece ids | 6 pieces | this doc (R3; F3 example) | 1 `piece.foundation.stick`, 3 `piece.wall.stick`, 1 `piece.doorway.stick`, 1 `piece.roof.stick` |
| cost(q, m) | int, `count` | 0 to 999 | data file | Units of m in each piece's cost |
| need(m) | int, `count` | 0 and up | calculated | Building's terms in Home Valley's F3 rebuild need |

**Output Range:** with MVP values **rock 18, stick 39** (shelter 14 rock,
33 stick; workbench 4 rock, 6 stick). Home Valley's F3 adds Crafting's hammer
and basic drill (need 24 rock, 47 stick), and its F6 adds
`piece.stash.stick` for the first home (28 rock, 55 stick).
**Boundaries:** a cost change to the workbench or any reference-shelter piece
changes the result; Home Valley's validation re-runs at catalog load and
refuses a catalog the valley cannot rebuild from.
**Example:** see Output Range.

## Edge Cases

**Systems-designer lens applied** to Sections C and D as written; every case
found is included.

**Placing**

- **If two `TryPlace` requests target one socket in the same tick** (co-op
  later; a double click): arrival order; the second is refused Occupied and
  nothing is spent.
- **If the cost is split between the pack and a stash**: `TakeCost` draws
  each material from the pack first, then the stashes nearest first (R4); all
  or nothing. The build bar and ghost show "N from stash" for the part a
  stash pays (UI Requirements).
- **If a stash within 12 m is unsheltered or about to be hit by a storm**: it
  still pays costs; the shelter rule only matters when a storm resolves.
- **If a foundation is placed edge-adjacent to two structures**: it joins the
  one with the lower structure id (R2). Structures never merge.
- **If the ghost is over a socket in reach but a player's body is in it**
  (any player in the session): refused You're in the way; the player steps
  back.
- **If the home has 2,000 pieces**: Home is full; removal still works.
- **If either cell of a stair flight already has a roof above, or a floor at
  L + 1**: Occupied (the stairwell needs its ceiling open over both cells,
  R4). **If a floor or roof is later aimed over a stairwell**: Occupied too.
- **If a roof is aimed at a cell whose ceiling plane already holds a floor
  from above, or the reverse**: Occupied (one shared plane, R1).
- **If a stash is dropped on open ground and a house is later built round
  it**: the foundation is refused (Something is in the way: one structure per
  lattice column, R2), so the player moves the stash onto a floor first. A
  lone stash can never look covered by another structure's roof while reading
  Not sheltered.
- **If two structures stand side by side and each wants an outer wall on the
  lattice edge between them**: the second wall overlaps the first and is
  refused Something is in the way; the shared edge holds one wall.
- **If an unaffordable piece is aimed at**: the ghost shows can't afford (cost
  line greyed) before the click; the host refusal is the same words.

**Removing**

- **If the piece holds up others**: Holds up other pieces, nothing changes;
  the player removes from the top down.
- **If the player is walled in with no doorway**: Remove Piece works without
  a hammer (R6), so a wall can always come down. Return to arrival point
  (Home Valley, R3) also exists.
- **If a stash piece holds anything**: Empty it first (ADR-0003, Decision 3);
  Stash may later replace this with moving the contents into the pack in the
  same step.
- **If the refund does not fit** in the pack and nearby stashes: No room, and
  nothing changes (R6).
- **If a workbench is removed while its panel is open**: the panel is open only
  in Panel context, where Remove Piece is not live, so it cannot happen.

**Storms**

- **If a storm fells a wall that holds up a roof**: the cascade (R7, step 4)
  fells the roof too if nothing else supports it; then pieces below that roof
  are no longer sheltered, but the start-of-storm snapshot (R7) decided
  exposure and container shelter, so they take no damage and a stash under
  that roof keeps its contents *this* storm (`shelteredAtStart` true). They
  are exposed from the next one. This needs Storms to read
  `shelteredAtStart` (cross-doc).
- **If a player stands on or under a piece that falls**: they drop to what is
  below, or are left standing in the open; no fall damage (Player
  Controller); rubble has no collider, so a fallen doorway never traps them.
- **If a storm leaves an amber piece at condition 1 of 3**: the home is still
  ready (R12); the next repair fixes it with valley materials only (F3).
- **If a storm fells a stash piece**: Building removes the piece only; Storms
  clears and removes its container in the same step (ADR-0003, Decision 6).
- **If a one-piece structure (a stash on open ground) meets a storm**: it is
  never sheltered, so it takes damage, and Storms empties its container (Pillar
  3; Stash shows "Not sheltered").
- **If a storm resolves during a run**: it does not (ADR-0003); `AdvanceTo` at
  the run's end applies it before the haul is placed.
- **If a damaged piece is repaired and then removed**: the refund is the full
  cost, but the repair cost was paid first; no gain over the original spend
  (F4).
- **If the player cannot pay the whole repair**: the repair fixes the pieces
  nearest to falling first, as far as the sources go (R10, F3); the panel
  says how many it will fix, and the home stays not ready until the rest are
  done.

**Data and saves**

- **If a piece type is retired by a patch**: Save & Load's removed-id rule
  applies (Save & Load, R5); its refund is not given (the piece was removed by
  the game, not the player). Save & Load R5 never cascades,
  so Building's support rule (R5) runs once after load: a piece left
  unsupported by that removal falls, in id order, before the first frame, and
  the notice lists it. A fallen container's items are placed by Save & Load
  R5's order (other containers, then the pack if there is no run marker,
  then salvage last), never destroyed.
- **If a patch changes a piece's `storm_hp` below a saved condition**: the
  condition is clamped to `storm_hp` − 1 on load (it does not fall from a
  patch).
- **If a patch changes `cell_size_m` or `level_height_m`**: `restart` keys;
  saved cells keep their integers, so the home rescales. Release builds never
  change them after the first save (Open Questions, 7).
- **If the game is killed right after a place**: the cost and the piece are in
  one snapshot (ADR-0003, Decision 12): both or neither.

**Degenerate strategies checked**

- **A roofless home of amber walls**: walls take no damage at strength 1,
  but furnishings inside are unsheltered and the stash is emptied by storms. A
  roof is still needed.
- **Amber foundations, floors and stairs under a full roof**: never exposed,
  so their amber buys nothing against storms. Intended: a cosmetic ore sink
  that serves Pillar 5 (the home brightens with wealth).
- **Burying a stash in a one-cell box**: allowed and intended: a small sealed
  shelter is a valid, cheap answer to storms.
- **Building a roof only, no walls, over the stash**: a roof needs walls to
  stand (R5), so this cannot be built.
- **Place and remove to move materials between the pack and stashes**:
  allowed, no gain; Stash's `Move` does it better.
- **"Strike the tent": take down sound pieces before a storm, rebuild after**:
  a sound piece refunds in full (F4), so this works and costs only time. With
  amber repaired in valley materials (F3) the saving is small; a lower refund
  share for older pieces is an open question (Open Questions, 14).
- **Inner rooms to farm repair**: not possible; an inner wall under a full
  roof is never exposed (R9).

## Dependencies

### Upstream (this system depends on)

| System | Hard / soft | Interface | Status |
|---|---|---|---|
| Home Valley (5) | Hard | `CheckFootprint`, ground heights, arrival clearance | Designed |
| Ore & Item Economy (4) | Hard | `TakeCost`, `Add`, container create and `Remove`, `not_empty`, recurrence tags, family use (R2) | Designed (Needs Revision) |
| Session & Authority (2) | Hard | Requests, home-action gate, save points | Designed (Needs Revision) |
| Input (3) | Hard | Build Mode, Place, Rotate, Cycle, Next/Previous, Remove Piece hold, Interact, Use Tool | Designed (Needs Revision) |
| Player Controller (6) | Hard | View ray, position, capsule, `step_offset` | Designed (being revised in another session) |
| Tools & Gear (9) | Hard | The hammer's `repair` use | Designed |
| Save & Load (7) | Hard | The `home` part | In Review |
| Pack (8) | Hard | The pack as the first source for costs and the target of refunds (R4, R6) | In Review |
| Stash (12) | Hard | Stashes within `cost_stash_range_m` as cost sources and refund targets (R4, R6); "N from stash" | In Review |
| Gathering (10) | Soft | None directly: Gathering fills the pack with the rock and sticks every stick piece costs | In Review |
| Game Data & Tuning (1) | Hard | `piece` definitions, `tuning.building` | Designed (Needs Revision) |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Storms (14) | Hard | `ApplyStorm` and its `StormResult` (with `shelteredAtStart`), `SimulateStorm` for the preview, `IsSheltered`, `IsHomeReady` | In Review; its R5 calls `SimulateStorm` and its R6 step 3 reads `shelteredAtStart`, matching: both to change to this doc's R7 (cross-doc) |
| Stash (12) | Hard | Stash pieces, their containers keyed by piece id, `IsSheltered` | In Review; its edge case "a stash keeps its contents the storm its roof falls" matches R7 (Storms reads `shelteredAtStart`) |
| Crafting (13) | Hard | Workbench pieces | Designed |
| Home HUD & Panels (15) | Hard | Build bar, ghost (fits, can't afford, refused), refusal strings, Repair panel | Designed |
| Run Flow (22) | Soft | `IsHomeReady` at launch | Designed |
| First-Run Guidance (28) | Soft | Pieces, `IsSheltered`, placed events, the costs in its F6 | Designed |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Change lists, conditions; `CoveredCells` (Vertical Slice) | Designed |
| Farming (31), Melee Combat & Bosses (34), Market & Trading (35) | Soft | Their later-tier pieces | Designed |
| Home Valley (5) | Soft | The reference shelter and workbench costs (F6) for its F3 and F6; the lattice datum and `H_ref` flow the other way (R2, F5) | Designed; its F3 sums catalog costs itself (matching F6 as revised); its R1 names the lattice datum corner and `H_ref` |

Bidirectional check: Home Valley's Interactions list "Building (11) | Out |
`CheckFootprint` and its two refusals; ground height inside the building
ground", matching. Ore & Item Economy lists "Building (11) | Out | `TakeCost`
for a piece or a repair; `Remove` of an empty container when a stash piece is
taken down; must follow R2's family use and R10's coverage, and tag each
cost's `recurrence`", matching (amber pieces, `one_off`, `per_storm`). Tools &
Gear routes the hammer's `repair` verb here, matching R10. Player Controller
lists Building for colliders, view ray and capsule, matching. Save & Load's R2
names the `home` part with its next piece id and Building as its owner,
matching. The systems index lists Player Controller, Home Valley, Tools &
Gear, Ore & Item Economy, Save & Load, Input and Session & Authority
(Open Questions 6, closed). Gathering supplies the valley materials and the
gather feedback the build bar's counts depend on. Accessibility & Options supplies
the hold alternatives R6 cites (through Input).

## Tuning Knobs

### This system's tuning set: `tuning.building`

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `cell_size_m` | float | 3.0 | 2.5 | 4.0 | 0.5 | m | restart | Rooms feel cramped; furnishings crowd doorways | Few pieces make a huge room; homes look empty | Room-sized cell; fits a 1.2 m doorway with wall either side |
| `level_height_m` | float | 3.0 | 2.6 | 4.0 | 0.1 | m | restart | Ceilings brush the 1.8 m capsule and 2.2 m doorway | Stairs get long and steep | 2.2 m doorway plus lintel and roof depth |
| `max_levels` | int | 3 | 1 | 5 | 1 | count | restart | No upper floors | Tall towers dwarf the valley rim; more cascade risk | Two upper floors are plenty for the MVP |
| `snap_range_m` | float | 1.5 | 0.5 | 3.0 | 0.1 | m | live | Aiming at a roof socket against the sky finds nothing | The ghost jumps to sockets the player is not looking at | Half a cell (R4 targeting; revised at design review: it no longer decides joining, R2) |
| `build_reach_m` | float | 6.0 | 3.0 | 12.0 | 0.5 | m | live | Must walk to every socket; roofs hard to reach | Placing pieces far across the home | Eye to the nearest point of the piece's boxes (R4); reaches a roof one level up from the floor below. A level-1 roof is out of reach from the ground, so a two-storey home needs a stair |
| `cost_stash_range_m` | float | 12.0 | 0 | 40 | 1 | m | live | Every amber piece needs a stash trip (0 = pack only) | Any stash anywhere pays; stashes stop being a place | Four cells: stashes in the same home pay |
| `remove_hold_s` | float | 0.6 | 0.2 | 1.0 | 0.05 | s | live | Walls vanish by accident | Taking down a wall feels slow | Deliberate but quick; within Input's 1.0 s cap |
| `repair_share` | float | 0.5 | 0 | 1 | 0.05 | share | live | Repair is free; storms stop mattering | Repair becomes a chore; valley gathering time per storm grows | F3: one storm's repair is a quarter of a stick shell's basis; never run ore (amber repairs against its stick twin) |
| `max_damage_per_storm` | int | 1 | 1 | 5 | 1 | count | restart (F2 re-checked at load) | (1 is the floor) | A strong storm fells a ready stick home in one hit; F2 fails the build | Keeps the one-storm guarantee whatever Storms' strengths (added 2026-11-28 with Storms) |
| `max_home_pieces` | int | 2000 | 500 | 2000 | 50 | count | restart | Homes cap early | Above ADR-0003's verified target | ADR-0003 design target |
| `foundation_nominal_m` | float | 0.25 | 0.1 | 0.4 | 0.05 | m | restart | Top too low on uneven ground | Edges near the step limit | Middle of the allowed drop range; every foundation top is `H_ref` plus this (F5), so a change moves every home |
| `foundation_min_drop_m` | float | 0.05 | 0 | 0.2 | 0.01 | m | live | Foundations sink into the ground | Little tolerance on rough ground | Never buried |
| `foundation_max_drop_m` | float | 0.40 | 0.2 | 0.41 | 0.01 | m | live | Little tolerance on rough ground | Edges at the step limit: the controller's skin width makes the step fail | `step_offset` (0.45) less `skin_width_m` (0.035), rounded down (revised at design review from 0.45) |

**Constraints:** `foundation_min_drop_m < foundation_nominal_m <
foundation_max_drop_m ≤ step_offset − skin_width_m` (Player Controller), refused by the catalog loader when broken; `level_height_m ≥
2.2 + 0.4` (doorway plus structure). **Interacts:** `repair_share` with every
piece's `repair_basis` and Home Valley's stock; `storm_resist` and `storm_hp`
with Storms' strengths (F2); `cost_stash_range_m` with Stash's placement.

### Knobs on definitions (Game Data & Tuning, R1)

| Field | On | MVP values | Range | Rationale |
|---|---|---|---|---|
| `cost` | every `piece` | R3 table | 0 to 999 per id | Provisional; `/balance-check` against Economy F4 |
| `storm_resist` | every `piece` | stick 0, amber 1 | 0 to 5 | Amber needs no repair at strength 1 |
| `storm_hp` | every `piece` | stick 2, amber 3 | 1 to 10 | Stick falls after two unrepaired storms (concept) |
| `repair_basis` | every `piece` except item-backed ones | stick: its cost; amber: its stick twin's cost | 0 to 999 per id, valley materials only | Repair is never paid in run ore, so amber keeps its promise of less upkeep (F3; added at design review) |

### Knobs owned elsewhere (pointed to, not duplicated)

| Knob | Owner | Used here in |
|---|---|---|
| Storm `strength`, `max_storm_strength` | Storms | R7, F1, F2 |
| `step_offset`, capsule size | Player Controller | R3, R4, F5 |
| `arrival_clearance_radius_m`, building ground, height grid | Home Valley | R4, F5 |
| Stash container size | Stash | R4 |
| `worth`, `stack_max` of materials and ores | Ore & Item Economy | Costs, R4 |

## Visual/Audio Requirements

**Art-director lens applied** (`lens-specialists.md`, Visual/Audio row; art
bible Sections 1 to 7 read by heading). Optional for Progression; written
because the home is the game's scoreboard.

**Art bible principles that apply**

- **Section 3, "straight is ours"; tier reads by edge quality.** Stick pieces
  fit the grid's straight outline but are rough inside it (uneven stone,
  lashed sticks, a slight lean, visible bindings). Amber pieces have true
  straight edges, clean right angles, a small bevel, and amber ore trim along
  their lines (Section 1, principle 3: the home brightens with wealth).
- **Section 3, storm damage changes silhouette.** Damaged: chipped edges, a
  missing stick or stone, a lean (stick); scraped trim (amber). Fallen: a low
  rounded rubble mound. Repair snaps the outline straight. No colour change
  carries damage.
- **Section 3, the stash is the strongest built silhouette**, a clear box; it
  has no roof of its own, and the roof over it is visible from outside
  (Section 6).
- **Section 7, Build menu:** slim bottom bar of flat outline piece icons with
  costs; the ghost is a cream outline over faint cream fill when it fits, a
  grey dashed outline with a cross when it does not. **Never red or magenta**
  for "can't place".
- **Section 7, Repair:** one small panel (damaged count, material cost); one
  press; pieces snap straight in the world.

**Events and their feedback**

| Event | Visual | Audio | Owner |
|---|---|---|---|
| Ghost fits / refused | Cream ghost / grey dashed ghost with a cross and the reason | A soft tick when the ghost snaps to a new socket | This doc; Home HUD |
| Place | The piece settles into the socket with a short drop (0.15 s) and a puff of dust | Stick: lashing creak and thump. Amber: a clean stone set with a faint ring | This doc |
| Remove | Piece lifts and breaks into its materials, which fly to the pack | A dry knock-down | This doc |
| Storm damage (shown on return or after the storm) | Silhouette changes; fallen pieces become rubble | Storms owns the storm's sound | Storms (event), this doc (shapes) |
| Repair | Every damaged piece snaps straight at once, rubble clears | One satisfying hammer ring echoed across the home | This doc |
| Refusal on Place | The ghost shakes once; the reason line shows | A muted clunk | This doc |

📌 **Asset Spec**: Visual/Audio requirements are defined. After the art bible
is approved, run `/asset-spec system:building` for the 15 piece models, their
damaged states, the rubble mound and the piece icons.

## Game Feel

- **Snap that reads.** The ghost jumps to sockets (no smooth drift between
  them) with a soft tick, so the player always knows where the piece will go.
- **Place in one click.** The piece appears on the accepting tick (within
  34 ms solo); the settle animation never delays the next placement.
- **Remove is deliberate.** 0.6 s hold with Input's progress ring: quick, but
  never by accident.
- **Repair is one big moment.** One confirm, every piece snaps straight at the
  same instant with one sound: the payoff for preparing (Player Fantasy).
- **Playtest questions:** does a one-cell shelter take under two minutes to
  build from gathered materials? Does the shelter rule (roof overhead) read
  without a tutorial? Does a new player read the first storm's repair as
  preparation or as a tax?
- **Repair lands in first person.** Confirming the Repair panel plays a
  hammer swing on the held hammer as the pieces snap straight.

## UI Requirements

- **Build bar** (Home HUD): piece icons with cost, the chosen one highlighted
  by outline (not colour alone); the material counts the player has from the
  pack plus stashes in range; when a cost draws on a stash, its line says
  "N from stash" (Stash's request).
- **Ghost reason line**: the first failing check, in exactly R4's bold words:
  Session & Authority's Not now, Paused, Saving or Wrong place; Too far;
  Occupied; Too high; Nothing holds it up with its detail (Needs a wall below,
  Needs a floor, Needs a wall); Outside building ground; Ground too uneven;
  Keep the landing spot clear; Something is in the way; You're in the way;
  Home is full; Not enough [item] (the item's display name, as Economy names
  it). Malformed is never shown. The can't-afford ghost greys the cost line.
- **Rotation**: stair flights and furnishings show a direction arrow on the
  ghost; a new structure's foundation ghost shows the lattice square it takes
  and a "New structure" tag, a joining one sits flush with its neighbour.
- **Build ground outline** while in Build (Home Valley, UI Requirements).
- **Remove**: a hover outline on the target (pattern, not colour alone),
  Input's hold ring (or its arm-then-confirm state); reason line for Holds up
  other pieces (with the held pieces outlined), Empty it first, No room.
- **Repair panel**: damaged count, cost per material with have / need, and
  when the sources fall short "Fixes N of M" (R10); one confirm; "Nothing
  needs repair" when none.
- **Readiness**: "Home ready" / "Home not ready" where Storms and Run Flow
  choose to show it (R12), in those words.

📌 **UX Flag, Building**: this system has UI requirements. In Pre-Production,
run `/ux-design` for the build bar, ghost states and the Repair panel
**before** writing epics; stories cite `design/ux/[screen].md`.

## Cross-References

| Document | Section | What this doc relies on |
|---|---|---|
| `docs/architecture/adr-0003-home-and-storm-persistence.md` | Decisions 1, 2, 3, 6, 7, 9, 12, 14; Key Interfaces; Guidelines | Home model shape, containers on pieces, `IStructureDamage`, model-only shelter, save points, cost and piece in one snapshot, the free-position question (settled here) |
| `design/gdd/game-concept.md` | Storm answers; Recovery from failure; MVP scope | Falls after 2 unrepaired storms; one repair fixes the home; run materials need little repair; sheltered = under a roof; ready home survives a run |
| `design/gdd/home-valley.md` | R2, R3, R7, Open Questions 5 and 6 | `CheckFootprint`, arrival clearance, baked heights, removal without the hammer, the rebuild set |
| `design/gdd/ore-and-item-economy.md` | R2, R6, R10, R11, F4 | Amber is structural; `TakeCost`, `Add`, `Remove`; recurrence; materials; pacing bands |
| `design/gdd/player-controller.md` | Open Questions 2; `step_offset`; capsule | Edge height, doorway width, capsule overlap |
| `design/gdd/input.md` | Action table; F2 | Build actions; deliberate hold |
| `design/gdd/tools-and-gear.md` | R8 | The hammer's `repair` use |
| `design/gdd/session-and-authority.md` | R4, R10; intent table | Requests and save points |
| `design/gdd/save-and-load.md` | R2, R5 | The `home` part; removed ids |
| `design/art/art-bible.md` | Sections 1, 3, 6, 7 | Edge quality by tier, damage silhouettes, visible roofs, build menu, repair panel |

## Acceptance Criteria

**QA lens applied** (`lens-qa-lead.md`, in-session) and revised after the
2026-11-29 design review (qa-lead agent): every MVP rule, refusal and formula
has at least one criterion below; story types follow the Testing Standards
(Logic: an EditMode unit test in `Assets/Tests/EditMode/Building/`;
Integration: a test or documented playtest; Visual and UI: retained
screenshots in `production/qa/evidence/building/`). Criteria 7, 9, 10, 23,
28, 33, 41, 42, 43 and 49 cross into dependencies.

**Placing (R1 to R5)**

1. **GIVEN** an empty building ground, **WHEN** a stick foundation is placed
   in a lattice square, **THEN** a new structure exists with that foundation
   at cell (0, 0, 0), condition 0, its anchor on the lattice facing a world
   direction, and 6 rock and 4 stick left the pack. *(Logic)*
2. **GIVEN** a structure with one foundation, **WHEN** a second foundation is
   placed in the lattice square east of it, **THEN** it joins the same
   structure at (1, 0, 0); **WHEN** placed two squares east instead, **THEN**
   it starts a new structure. **GIVEN** a free square edge-adjacent to
   structures 3 and 5, **WHEN** a foundation is placed there, **THEN** it
   joins structure 3. *(Logic)*
3. **GIVEN** a foundation, **WHEN** a wall is placed on its north edge and
   another on the south edge of the cell to its north, **THEN** the second is
   refused Occupied (one shared edge socket). *(Logic)*
4. **GIVEN** an open lattice square, **WHEN** a stash is placed, **THEN** a
   one-piece structure holds it, an empty container keyed by its piece id
   exists, and `IsSheltered` is false. *(Logic)*
5. **GIVEN** an empty level 1 cell over a foundation with no wall below,
   **WHEN** a floor is placed there, **THEN** it is refused Nothing holds it
   up. *(Logic)*
6. **GIVEN** the cell of criterion 5 with a wall on an edge of the cell below,
   **WHEN** a floor is placed, **THEN** it is accepted; a floor edge-adjacent
   to it is accepted (one-cell overhang); a floor two cells out, or in a
   column neither holding a foundation nor edge-adjacent to one, is refused
   Nothing holds it up. *(Logic)*
7. **GIVEN** a foundation ghost whose box crosses the building ground's edge
   by 0.1 m, **WHEN** Place is pressed, **THEN** refused Outside building
   ground. **GIVEN** a piece whose box overlaps the arrival clearance, **WHEN**
   Place is pressed, **THEN** refused Keep the landing spot clear.
   *(Integration with Home Valley)*
8. **GIVEN** `H_ref` 102.00 and MVP F5 values, **WHEN** a foundation is
   tested over a height sample of 101.90, **THEN** it fits; over 101.85
   (drop 0.40, the inclusive limit), it fits; over 101.80, refused Ground too
   uneven; over 102.22 (drop 0.03), refused Ground too uneven; a 102.22 bump
   at an interior sample with every corner at 102.00 is refused too.
   *(Logic)*
9. **GIVEN** a player's capsule (radius 0.35 m, height 1.8 m) standing at
   their reported position across an edge, **WHEN** any player places a wall
   on that edge, **THEN** refused You're in the way; with the capsule 0.5 m
   clear, accepted. *(Integration with Player Controller)*
10. **GIVEN** 3 stick in the pack and 10 in a stash 8 m away, **WHEN** a wall
    (6 stick, 2 rock; rock in the pack) is placed, **THEN** 3 come from the
    pack and 3 from the stash; with the stash at exactly 12.0 m, the same; at
    15 m, refused Not enough Stick and nothing is taken. *(Integration with
    Ore & Item Economy)*
11. **GIVEN** a home of 2,000 pieces, **WHEN** any piece is placed, **THEN**
    refused Home is full; a removal is accepted. *(Logic)*
12. **GIVEN** a target whose nearest box point is 6.0 m from the player's eye,
    **THEN** accepted; at 6.5 m, refused Too far. *(Logic)*
13. **GIVEN** two stair cells with a floor at L + 1 over the upper cell,
    **WHEN** a stair flight is placed, **THEN** refused Occupied; the same with
    the floor over the lower cell instead, or a roof in either cell's top
    socket; with both ceilings open, accepted. **GIVEN** that flight placed,
    **WHEN** a floor or roof is aimed over either of its cells, or a wall at
    the edge between its cells, **THEN** refused Occupied. *(Logic)*
14. **GIVEN** a roof on a cell, **WHEN** a floor is aimed at the base socket of
    the cell above, **THEN** refused Occupied; and the reverse. *(Logic)*
15. **GIVEN** level 2 is the top level and every lower support present,
    **WHEN** a floor is aimed at level 3, **THEN** refused Too high (not
    Nothing holds it up); a stair flight at level 2 is refused Too high.
    *(Logic)*
16. **GIVEN** a stash on open ground in a lattice square, **WHEN** a
    foundation of another structure is aimed at that square, **THEN** refused
    Something is in the way; **GIVEN** a structure's foundation in a square,
    **WHEN** a stash is placed on open ground in that square, **THEN** refused
    Something is in the way. *(Logic)*
17. **GIVEN** an unknown piece type or a wall sent with a Base socket,
    **WHEN** `TryPlace` is called, **THEN** Malformed and the model is
    unchanged. *(Logic)*

**Check order and session (R4, R6)**

18. **GIVEN** a request built to fail two checks i < j of R4, **WHEN** it is
    sent, **THEN** the refusal is check i, for every adjacent pair of R4's
    eleven checks; likewise for R6's order (session, Too far, Holds up other
    pieces, Empty it first, No room). Table-driven. *(Logic)*
19. **GIVEN** the session is Loading, Launching Run, or In Run, **WHEN**
    `TryPlace`, `TryRemove` or `TryRepairAll` is sent, **THEN** it is refused
    with Session & Authority's word for that state (Not now, Saving, Wrong
    place) and the home's revision and model are unchanged. *(Logic)*

**Removing (R6)**

20. **GIVEN** a wall holding up a roof with no other support, **WHEN** it is
    removed, **THEN** refused Holds up other pieces; after the roof is removed,
    the wall can be. *(Logic)*
21. **GIVEN** a stash holding 1 rock, **WHEN** removed, **THEN** refused Empty it
    first; when empty, it is removed and its container no longer exists.
    *(Logic)*
22. **GIVEN** a damaged stick wall (condition 1), **WHEN** removed with room,
    **THEN** 1 rock and 3 stick are added (F4); with no room anywhere, refused
    No room and the wall stays. *(Logic)*
23. **GIVEN** Build mode, a wall within reach and no hammer carried, **WHEN**
    Remove Piece is held 0.6 s on it, **THEN** it is removed; released at
    0.4 s, nothing happens; aim moved off it at 0.3 s, the hold is cancelled.
    *(Integration with Input)*

**Storms, shelter and repair (R7 to R12)**

24. **GIVEN** the reference shelter, **WHEN** `ApplyStorm(1)` runs, **THEN**
    the 5 shell pieces are condition 1 and the foundation is 0; a second call
    fells all 5; then the foundation is unsheltered. *(Logic)*
25. **GIVEN** a sound amber wall, **WHEN** `ApplyStorm(1)` runs, **THEN** its
    condition stays 0; `ApplyStorm(2)` raises it to 1. **GIVEN** a sound stick
    wall, **WHEN** `ApplyStorm(2)` runs, **THEN** it is condition 1, not 2
    (cap). *(Logic)*
26. **GIVEN** a roof on walls over a stash, **THEN** `IsSheltered(stash)` is
    true; the roof removed, false; a roof only in the cell beside it, false (no
    sideways reach); a floor two levels above the stash's cell, true. *(Logic)*
27. **GIVEN** a stair flight with a roof over its lower cell only, **THEN**
    `IsSheltered(flight)` is false; with both cells covered, true. *(Logic)*
28. **GIVEN** a storm that fells the only wall (condition 1) under a roof over a
    stash, **WHEN** `ApplyStorm(1)` runs, **THEN** the wall and the roof are in
    the fallen list in ascending id order, pieces below took no damage, the
    stash's `shelteredAtStart` is true, and `IsSheltered(stash)` called
    afterwards is false. *(Logic; Integration with Storms for the container)*
29. **GIVEN** a wall holding roof A, and roof B overhanging from A, **WHEN**
    the wall falls, **THEN** A and B both fall and the fallen list is sorted by
    ascending id whatever order the worklist found them. *(Logic)*
30. **GIVEN** a 2 × 1 roofed room with a wall between its two cells, **WHEN**
    `ApplyStorm(1)` runs, **THEN** the inner wall is condition 0 and every
    outer wall and roof is condition 1 (R9). *(Logic)*
31. **GIVEN** 100 generated homes and both strengths, **WHEN** `SimulateStorm`
    then `ApplyStorm` run on each, **THEN** the two results are identical and
    `SimulateStorm` left the model and revision unchanged. *(Logic)*
32. **GIVEN** the reference shelter after one storm, **WHEN** the repair cost is
    computed, **THEN** it is 2 rock and 8 stick (F3); **GIVEN** the amber
    shelter after a strength 2 storm, **THEN** 2 rock and 5 stick and no ore.
    *(Logic)*
33. **GIVEN** the reference shelter after one storm and 2 rock and 8 stick
    available, **WHEN** the hammer opens the Repair panel and `TryRepairAll` is
    confirmed, **THEN** the panel showed 5 damaged and 2 rock, 8 stick; all 5
    pieces are condition 0 and exactly that cost is taken. *(Integration with
    Tools & Gear and Ore & Item Economy)*
34. **GIVEN** the reference shelter after one storm and 2 rock and 2 stick
    available, **WHEN** `TryRepairAll` is confirmed, **THEN** pieces are
    repaired in the repair order while their share fits, the rest stay
    damaged, the panel had shown "Fixes N of 5", and the cost taken equals F3
    for the repaired set; with 0 stick available, refused Not enough Stick and
    nothing changes. *(Logic)*
35. **GIVEN** a catalog with a piece of `storm_hp` 1 and `storm_resist` 0 and
    `max_storm_strength` 1, **WHEN** the Building CI test runs, or the catalog
    loads, **THEN** it fails naming the piece (F2); the MVP catalog passes.
    *(Logic)*
36. **GIVEN** every stick piece sound and one amber piece at condition 1 of 3,
    **THEN** `IsHomeReady` is true; one stick piece at condition 1 makes it
    false; an amber piece at 2 of 3 makes it false. *(Logic)*

**Model, saves and limits**

37. **GIVEN** each of an accepted place, remove, repair and `ApplyStorm` that
    changes something, **THEN** the home revision rises by 1 and the change
    list names exactly the pieces changed; **GIVEN** a refused request,
    **THEN** revision and change list are unchanged. *(Logic)*
38. **GIVEN** a removed piece with id 41, **WHEN** a new piece is placed,
    **THEN** its id is greater than every id ever used; 41 is never reused,
    also after a save and load. *(Logic; Integration with Save & Load for the
    reload)*
39. **GIVEN** a structure whose last piece is removed, **THEN** the structure
    no longer exists. *(Logic)*
40. **GIVEN** `ApplyStorm` fells a stash, **THEN** Building has removed the
    piece and not its container. *(Logic)*
41. **GIVEN** a home saved and loaded, **THEN** every piece has a structure and
    a cell, none has a free position, and `IsSheltered` gives the same answer
    for every piece before and after. *(Integration with Save & Load)*
42. **GIVEN** an accepted place, **WHEN** the save writer is aborted by fault
    injection before the write, mid-write and after the rename, **THEN** each
    reload has both the piece and the spent cost, or neither. *(Integration
    with Save & Load)*
43. **GIVEN** a saved condition 2 and the piece's `storm_hp` patched to 2,
    **WHEN** loaded, **THEN** condition is 1 and it stands; **GIVEN** a retired
    piece type holding up a roof, **WHEN** loaded, **THEN** the roof falls
    before the first frame, no refund is given and the notice lists it.
    *(Integration with Save & Load)*
44. **GIVEN** F6 with MVP values, **THEN** it reports rock 18 and stick 39, the
    reference shelter plus the stick workbench. *(Logic)*
45. **GIVEN** the generated worst-case home `home_max` (2,000 pieces, 3 levels,
    maximum overhangs) on the project's minimum-spec target, **WHEN** 200
    places and 200 removes run in a PlayMode benchmark in
    `Assets/Tests/PlayMode/Building/`, **THEN** the p95 of R4's checks 1 to 10
    and R6's checks is under 1 ms on the main thread (the snapshot excluded),
    one `IsSheltered` sweep of every piece is under 5 ms at p95, and one
    `SimulateStorm(2)` is under 10 ms at p95. *(Performance; BLOCKING at the
    milestone gate)*

**Look and Build mode (Visual and UI evidence)**

46. **GIVEN** a stick wall Damaged, an amber wall Damaged and a rubble mound,
    **THEN** screenshots show the lean and chips, the scraped trim and the
    mound, with no hue difference between sound and damaged versions judged
    side by side by the art lead. *(Visual: `production/qa/evidence/building/`,
    art-director sign-off)*
47. **GIVEN** the ghost on a socket where it fits, where it cannot afford, and
    where it is refused, **THEN** screenshots show a cream ghost, a cream ghost
    with the cost line greyed and Not enough [item], and a grey dashed ghost
    with a cross and the reason line; never red or magenta. *(UI:
    `production/qa/evidence/building/`)*
48. **GIVEN** no damaged pieces, **WHEN** the hammer opens the Repair panel,
    **THEN** it reads "Nothing needs repair" and confirm is disabled. *(UI:
    screenshot)*
49. **GIVEN** At Home, **WHEN** Build Mode is pressed, **THEN** Build context
    is on and the held tool is stowed; **WHEN** Interact, Build Mode or Pause /
    Back is pressed, or the session freezes, **THEN** Build is off; on a run,
    Build Mode does nothing. *(Integration with Input)*

**Later tiers (tested when their tier is built)**

50. **GIVEN** a `piece.trophy.titan` (Tier 3), **WHEN** `ApplyStorm(2)` runs
    it is not damaged; **WHEN** removed, **THEN** the trophy item returns to
    the pack, and no repair ever charges it. *(Logic)*
51. **GIVEN** any home change (Vertical Slice), **THEN** `CoveredCells`
    matches R8's cover rule for every cell of the structure. *(Logic)*

**Decided 2026-11-29 (R2, R6a, R3's hammer rack)**

52. **GIVEN** a stick foundation at condition 1 with a stick wall and a stash
    standing on it, and a pack holding 3 ochre, 1 gild and 4 rock, **WHEN**
    `TryUpgrade` targets the foundation with `piece.foundation.amber` picked,
    **THEN** it is now `piece.foundation.amber` with the same piece id, cell
    and rotation, condition 0, the wall and stash unchanged, the pack empty
    and no rock or stick refunded; **AND GIVEN** 2 ochre only, **THEN** it is
    refused **Not enough** naming ochre and nothing changes; **AND GIVEN** a
    stick wall targeted with `piece.wall.amber`, **THEN** it is refused
    **Occupied**. *(Logic)*
53. **GIVEN** Build mode with `piece.floor.amber` picked, **WHEN** the ghost
    aims at a standing stick floor, **THEN** it shows **Upgrade**, not
    **Occupied**. *(UI: screenshot in `production/qa/evidence/building/`)*
54. **GIVEN** structures 1 and 2 placed and structure 2 then deleted (its last
    piece removed), **WHEN** a new structure starts, **THEN** its id is 3;
    **AND WHEN** the home is saved and reloaded, **THEN** `nextStructureId` is
    4. *(Logic + Integration with Save & Load)*
55. **GIVEN** a wall placed on the edge between cells (0, 0, 0) and (1, 0, 0)
    aimed from (1, 0, 0), and another between (2, 0, 0) and (2, 1, 0) aimed
    from (2, 1, 0), **THEN** the saved `home` stores them on cells (0, 0, 0)
    and (2, 0, 0); the same walls aimed from the other cells save
    identically. *(Logic)*
56. **GIVEN** the MVP catalog, **THEN** `piece.rack.hammer` exists with socket
    inside or open ground, cost 3 rock and 4 stick (`one_off`), 0 / 2,
    exposure inside, and a one-slot container accepting `tool`. *(Logic)*

## Open Questions

| # | Question | Owner | Target |
|---|---|---|---|
| 1 | **Answered by Home Valley (2026-11-29):** its building ground holds every height within ± 0.10 m of one reference height `H_ref` (its R1), so with F5 as revised every foundation fits. | Home Valley | Done |
| 2 | How pieces replicate as data (ADR-0003: never networked objects) is an ADR-0001 amendment at the first Building story. | technical-director | First Building story |
| 3 | Economy's one-off band (0.5 to 3 runs) suits a workbench, not every wall. Priced by yield (Economy F4), an amber wall is about 0.33 runs, not 0.15, and a 3 × 3 amber hall about 10 runs, a third to two-thirds of `ceiling_runs` (15 to 30): amber may be too dear at scale. Building should publish a *reference home* (about one 2 × 2 amber room on the stick base) for Economy's `ceiling_runs`; run `/balance-check`. Amber stairs alone carry no gild (2 ochre, 4 rock): confirm or change. | economy-designer | Before Milestone B stories |
| 4 | **Answered by Storms (2026-11-28):** two strengths (normal 1, strong 2) and a cap of one damage per piece per storm (`max_damage_per_storm`, F1), so F2 holds and strength decides which tiers are reached. | Storms (14) | Done |
| 5 | Rubble is not saved, so it vanishes on reload rather than at repair. Saving rubble markers would change the save format (needs the designer's approval). | art-director; designer | First playable |
| 6 | **Closed (2026-11-29):** the systems index's Depends On for Building lists Input and Session & Authority, and Save & Load's R2 names Building as owner of `home`. | `/map-systems` (producer); Save & Load owner | Done |
| 7 | `cell_size_m` and `level_height_m` must be frozen before format version 1 ships, or homes rescale. | technical-director | First save story |
| 8 | Stairs: a 27° walking slope with 0.3 m steps; Player Controller to confirm both are inside its slope and step limits with the chosen collider. | Player Controller revision | Its revision |
| 9 | Stash may replace "Empty it first" with moving the contents into the pack in the same step (ADR-0003, Decision 3). | Stash (12) | Stash design doc |
| 10 | More workbench pieces (a teal workbench for Crafting's better recipes) are defined here when Crafting asks; their costs are set here. | Crafting (13) | Crafting design doc |
| 11 | **Answered at design review (2026-11-29):** repair is now as much as the player can pay, in a fixed order (R10, F3), reversing logged decision 8. The designer confirms at the first playable. | Designer | First playable |
| 12 | More furniture for Pillar 5 (shelves that show contents, ore trophies: Economy's lasting-sink candidate, its Open Questions 1). | Designer | Tier 1a planning |
| 13 | **Scope (designer decides): upgrade in place.** Placing a higher-tier piece on a filled socket of the same kind would swap it in one step (new cost taken, F4 refund of the old, same piece id, support unchanged). Today a stick foundation or floor under a built home can be made amber only by taking down everything above it; walls can be swapped one at a time. Reviewers recommend yes, at least for foundations and floors (Pillar 5). Not applied: it adds a verb. **Decided 2026-11-29 by the designer: yes, foundations and floors first (R6a): same cell, same piece id, everything it supports kept, the amber piece's full cost with no refund of the stick piece, condition reset to sound. Still open for walls, doorways, roofs and the other pieces.** | Designer | Before the first Building story (walls, roofs and others) |
| 14 | "Strike the tent": a sound piece refunds in full (F4), so a player can take sound pieces down before a strong storm and rebuild after. A `refund_share` (about 0.75) for pieces older than one storm, full only inside a short undo window, would close it. | economy-designer | `/balance-check` |
| 15 | Storm upkeep in valley time is unbounded: a three-level stick home's repair can take most of the valley's sticks. Add a check (F7) that a reference mid-size home's repair per storm stays under a set share of the valley's regrowth over Storms' `interval_min_s`. | economy-designer; Home Valley owner | Before Milestone B stories |
| 16 | **Save shape (designer and Save & Load decide before format 1 freezes):** structure ids are never reused (a saved `nextStructureId`, like `nextPieceId`), and an edge socket is stored in one canonical form (x, y, level, N or E; S and W written as the neighbour's N or E). Not applied here; R2 only says an empty structure is deleted. **Decided 2026-11-29 by the designer: both. Structure ids come from a saved `nextStructureId` and are never reused; an edge is stored as its cell plus N, E, S or W, each shared edge once, on the cell with the lower x, then lower y (R2; Save & Load R2's `home` row, format 1, no migration).** | Designer; Save & Load owner; technical-director | Done |
| 17 | Decor sockets (Full Vision): a lantern, banner or rug would take a wall's, roof's or floor's socket. Give decor host-dependent sub-sockets before that tier (Later-tier additions). | Designer | Full Vision planning |
| 18 | **Answered by Home Valley (2026-11-29):** the lattice datum is the minimum-x, minimum-z corner of the building ground's bounding rectangle, stored in the layout record (Home Valley R1, R7). | Home Valley owner | Done |
| 19 | The trade post (Full Vision) is a costly teal piece at stick fragility (0 / 2): two storms unsheltered fell it. Consider 1 / 3 and name its tier. A stick plot on open ground falls in two storms and loses its crop (Farming). | economy-designer; Farming owner | Their tiers |
| 20 | Pieces are found by silhouette only; with the hammer equipped or in Build, damaged pieces could carry a pattern outline and a count, for low-vision players and large homes. Also: Too far's eye measure and refusal detail lines are new strings for Home HUD & Panels. | ux-designer | `/ux-design` for Building |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

Taken under the designer's standing approval, each the recommended option, each
logged. The designer reviews them at the first playable.

1. Player Fantasy: "I built this, and it stood", with "My hauls, made into
   walls" as the long arc.
2. **Every piece belongs to a structure and sits in a grid cell; a furnishing
   on open ground starts a one-piece structure.** *Major: settles ADR-0003's
   open point before save format 1.*
3. 3 m cells, 3 m levels, three levels; four edge sockets shared between
   cells, a base, a top and an inside socket per cell.
4. Fifteen piece types in two tiers (stick and amber) with provisional costs.
5. A removal that would leave pieces unsupported is refused; storms cascade.
6. Costs come from the pack, then stashes within 12 m, nearest first.
7. No hammer is needed to build or remove; the hammer repairs.
8. Repair is all or nothing, at half a piece's cost from the edge of falling.
   *(Reversed at design review, 2026-11-29: partial repair in a fixed order;
   see 16.)*
9. Shell pieces are always exposed to storms; inside pieces only when
   unsheltered; shelter is a cover piece directly overhead, no sideways reach.
10. Stick pieces 0 / 2, amber 1 / 3: stick falls after two unrepaired storms,
    amber needs no repair at strength 1.
11. **A ready home must survive any one storm: a CI refusal (F2).** *Major.*
12. **Foundation tops 0.05 to 0.45 m above the ground,** (0.40 since the 2026-11-29 review; every top at `H_ref` + 0.25) so every edge is
    steppable; Home Valley is asked for flatter building ground. *Major: a
    request to another doc.*
13. Removal refunds the cost scaled by condition, never more than paid.
14. Rubble is shown but not saved.
15. **Damage capped at one per piece per storm** (revised 2026-11-28 with
    Storms, which chose two strengths). *Major: changes F1.*

16. **Design review, 2026-11-29** (verdict NEEDS REVISION; revisions applied
    under the standing approval, each the recommended option):
    anchors on a world-aligned 3 m lattice with world-cardinal facing, one
    structure per lattice column (R2); piece geometry and a shared roof /
    floor plane (R1); stairwells open over both cells, no stairs on the top
    level (R3, R4); ghost targets usable sockets whether or not they fit, cost
    judged on the client, one bold string per refusal, Too high before
    support (R4); Remove targeting (R6); a start-of-storm snapshot that also
    protects containers, `StormResult.shelteredAtStart` and a pure
    `SimulateStorm` (R7); stairs sheltered only with both columns covered
    (R8); inner walls exposed only when a side is unsheltered (R9); partial
    repair in a fixed order (R10, reverses decision 8); ready means no piece
    would fall to the strongest storm (R12); amber repaired against its stick
    twin in valley materials (`repair_basis`, F3); F5 against Home Valley's
    `H_ref` with `foundation_max_drop_m` 0.40; F6 publishes the reference
    shelter list; item-backed pieces never damaged and always returned.
    Upgrade in place (OQ 13) and the save-shape points (OQ 16) are left to
    the designer.

17. **Decided by the designer, 2026-11-29:** upgrade in place for foundations
    and floors (R6a; OQ 13 stays open for the other pieces); structure ids
    never reused through `nextStructureId`, and one canonical edge form (R2;
    OQ 16); a hammer rack, `piece.rack.hammer`, in the catalog (R3; Tools &
    Gear R13).
