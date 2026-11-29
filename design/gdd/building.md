# Building

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-29 (later-tier additions requested by Visual Feedback & Lighting, Farming, Melee Combat & Bosses, Market & Trading)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 5 (Home is the scoreboard), Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 5 is served by rules: amber pieces cost run ore and carry its trim (R3; Visual/Audio), so the haul becomes the walls; the home is walked through, never a menu. Pillar 2 by damage that reads by silhouette, a shelter rule a player can check by walking round (R8), a one-action repair (R10) and a CI-enforced guarantee that a ready home survives any one storm (F2, R12). Pillar 3 by stick homes falling after two unrepaired storms and unsheltered furnishings being exposed (R7, R9), with nothing softening it. Pillar 1 by amber pieces giving run ore a home use. Anti-pillar "no busywork upkeep" holds: nothing decays without a storm, one repair fixes all, amber needs none at strength 1. Not a pillar issue but a feasibility risk: F5 needs nearly flat building ground (Open Questions, 1). Re-checked after the 2026-11-28 revision with Storms (damage capped at one per storm): Pillar 2's guarantee is now held for both storm strengths, and strong storms give amber pieces a readable reason to repair; APPROVED stands.

## Summary

Building lets the player snap together a home on the valley's 3 m grid
(foundations, floors, walls, doorways, roofs, stairs, and a stash, workbench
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
- **level-designer.** The building ground is nearly flat but not flat (slope
  up to 8°: Home Valley). Foundations must meet the ground so the player can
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
nothing (chosen) or as much as the player can pay.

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
never doubled. A piece's *rotation step* (0 to 3, 90° each) sets which side a
wall faces and which way a furnishing or stair flight points.

**R2. Structures and anchors (ADR-0003, Decision 2 settled).** A home is a set
of structures. A structure's anchor (position and facing, at the building
ground) is set when its first piece is placed:

- A **foundation** placed with its centre within `snap_range_m` (1.5 m) of a
  free base socket next to an existing structure's foundation joins that
  structure's grid. Otherwise it starts a new structure, anchored at its own
  centre with the player's facing rounded to the nearest 90° of view.
- A **furnishing** placed on open ground (not on a base socket) starts a new
  one-piece structure anchored where it stands. If a foundation is later
  placed under it, it does not merge: structures never merge or split in the
  MVP.
- Every other piece type needs a socket of an existing structure.
- **No piece has a free position.** Every saved piece has a structure and a
  cell; the save format needs no second shape (closes ADR-0003, Decision 14's
  open point).
- Two structures may stand side by side but their pieces may not overlap
  (box test on the model, R4).

**R3. Pieces in the MVP.** Each piece type is a `piece` definition (Game Data &
Tuning, R2; owned here) with: `socket`, `tier` (`stick` or `amber`), `cost`
(id and count pairs), `storm_resist`, `storm_hp`, `exposure` (`shell` or
`inside`, R9), `supports` (what it can carry, R5), its boxes (for overlap and
footprint checks) and, for a stash, its `container` fields (owned by Stash).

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

(`rock`, `stick`, `ochre`, `gild` are `material.rock`, `material.stick`,
`ore.ochre`, `ore.gild`: Economy, R2 and R11.) Every cost carries
`recurrence: one_off` (Economy, R10). Amber pieces cost amber ore, the
structural family (Economy, R2), and are where the haul pays into the home.
All costs are provisional until `/balance-check` (Open Questions, 3).
Workbench types beyond the stick workbench, and the stash's container size,
are set by Crafting and Stash; their piece definitions live in this catalog
with costs set here.

**Shapes the player's body needs** (Player Controller, Open Questions 2): a
foundation's top stands 0.05 to 0.45 m above the ground under it (F5), so its
edge is never above `step_offset`; a doorway is 1.2 m wide and 2.2 m tall; a
stair flight rises one level (3.0 m) over two cells (6.0 m), about 27°, with
0.3 m steps; there is no other raised edge the player must climb.

**R4. Placing a piece.** In Build mode (R11) the player picks a piece type from
the build bar; a *ghost* follows the view ray up to `build_reach_m` (6.0 m)
and snaps to the nearest socket that fits, or to open ground for a foundation
or furnishing. Place sends `TryPlace(type, target, rotation)`, where target is
a structure, cell and socket, or an open-ground position. The host checks, in
this order, and the first failure is the refusal shown on the ghost:

1. **Session.** Home actions only At Home (Session & Authority's intent
   table).
2. **Known type and socket.** Unknown type or a socket that type cannot use:
   Malformed.
3. **Too far.** The target is more than `build_reach_m` from the player's
   reported position.
4. **Occupied.** The socket already holds a piece (or, for a stair flight, one
   of its two cells' inside sockets does, or the top socket of its upper cell
   is filled: a stairwell needs its ceiling open).
5. **Nothing holds it up.** The support rule (R5) fails.
6. **Too high.** The cell's level is `max_levels` or more.
7. **Ground.** For a piece that touches the ground (a foundation, a furnishing
   on open ground): Home Valley's `CheckFootprint` (Outside building ground)
   and the ground fit (F5: **Ground too uneven**).
8. **Blocks the arrival point.** Any box of any piece overlaps the primary
   arrival clearance (Home Valley's `CheckFootprint`).
9. **Overlaps.** A box overlaps another structure's piece: **Something is in
   the way**; or a player's capsule (Player Controller): **You're in the
   way**.
10. **Home is full.** The home already has `max_home_pieces` (2,000) pieces.
11. **Cost.** `TakeCost(cost, sources)` (Economy, R6) with sources: the
    player's pack first, then every stash piece whose centre is within
    `cost_stash_range_m` (12 m) of the player, nearest first (ties by piece
    id). Refused **Not enough [item]** naming the first missing material.

On success, in one Simulation step: the cost is taken, the piece is added with
the next piece id (never reused: ADR-0003) and condition 0, a stash's empty
container is created through Economy's contract with the size its definition
names (Building creates it; it never calls Stash), the home's revision rises
and a change list is returned (ADR-0003 guidelines). The request is a save
point (ADR-0003, Decision 9).

**R5. Support.** Nothing floats. A piece is *supported* when:

| Piece | Supported if |
|---|---|
| Foundation | Always (it stands on the ground, F5) |
| Floor at level L | A wall or doorway stands on any edge of the cell below (level L − 1), **or** a base-adjacent floor at level L is supported by that first rule (one-cell overhang) |
| Wall, doorway | A foundation or floor fills the base socket of either cell that shares the edge, at the same level, **or** a wall or doorway stands on the same edge one level below |
| Roof at level L | A wall or doorway stands on any edge of its cell at level L, **or** an adjacent roof at level L is supported by that first rule (one-cell overhang) |
| Stair flight | Both its cells have a base piece at its level |
| Furnishing | Its cell has a base piece, or it is a one-piece structure on open ground |

Support is checked only in the neighbourhood of the piece being placed or
removed (its cell and the cells around it, up to two levels), never across the
whole home. Upper pieces may hang past the building ground's edge only by this
one-cell overhang; pieces that touch the ground must be inside it (Home
Valley, R2).

**R6. Removing a piece.** In Build mode, Remove Piece (hold X for
`remove_hold_s`, 0.6 s, a deliberate hold: Input, F2) on a piece sends
`TryRemove(pieceId)`. No hammer is needed (Home Valley, Open Questions 5:
a player without a hammer can always take down their own walls). Checks in
order: session; Too far; **Holds up other pieces** (removing it would leave
any piece unsupported by R5); **Empty it first** (its container is not empty:
Economy's `not_empty`, checked through the container contract, ADR-0003);
refund room (F4: the refund goes to the pack, then the same stashes as costs;
if it does not all fit: **No room**, nothing changes). On success the piece
leaves the model, its empty container is removed (Economy, `Remove`), the
refund is added, the revision rises, and it is a save point.

**R7. Condition and storm damage.** `condition` is an integer from 0 (sound)
to `storm_hp` − 1 (damaged); a piece whose condition would reach `storm_hp`
falls. Storms calls `IStructureDamage.ApplyStorm(strength)` (ADR-0003,
Decision 6); Building applies it deterministically:

1. Decide exposure for every standing piece **before** any damage (R9): a
   `shell` piece is always exposed; an `inside` piece is exposed only if it is
   not sheltered (R8).
2. Each exposed piece takes `damage = min(max_damage_per_storm, max(0,
   strength − storm_resist))` (F1, at most 1 with MVP values);
   condition rises by it.
3. Pieces whose condition reaches `storm_hp` fall: they leave the model.
4. Then, repeatedly until nothing changes, every piece no longer supported
   (R5) falls too, in ascending piece id order.
5. Return the ids damaged (still standing) and fallen, with fallen pieces
   already out of the model. Their containers are not touched by Building:
   Storms removes them (ADR-0003, Decision 6).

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
sideways. The query reads cells, piece types and standing pieces only, never
physics or the scene. It is answered for any piece; Storms uses it for
containers, Stash shows it as "Sheltered", and R7 uses it for `inside`
pieces. A one-piece structure on open ground is never sheltered (nothing can
cover it). Because roofs are visible from outside, a player can walk round the
home and see what is covered (art bible, Section 6).

**R9. Exposure.** `shell` pieces (walls, doorways, roofs) face the weather and
are always exposed to storms: they protect what is inside, and they are what
needs repair. `inside` pieces (foundations, floors, stairs, furnishings) are
exposed only when unsheltered (R8). A home with a full roof therefore needs
repair only to its shell.

**R10. Repair.** At home, Use Tool with the hammer equipped (Tools & Gear, R8;
not in Build mode) opens the **Repair panel**: how many pieces are damaged and
the total cost (F3). Confirming sends `TryRepairAll()`: the whole cost is
taken with `TakeCost` from the same sources as R4 (refused **Not enough
[item]**, nothing repaired); otherwise every standing piece is set to
condition 0 in one step, the revision rises, and it is a save point. Repair
never brings back a fallen piece: the player places it again. With nothing
damaged the panel says **"Nothing needs repair"** and cannot be confirmed.
Every repair cost carries `recurrence: per_storm` (Economy, R10).

**R11. Build mode.** Build Mode (B) at home asks Building to enter Build;
refused on a run (Input: no change) or while the session is not At Home.
In Build: the build bar shows the piece types with their costs; Cycle Piece
and Next/Previous Piece choose; Rotate Piece turns the ghost by one step;
Place places; Remove Piece removes; Interact or Build Mode leaves (Input). The
held tool is stowed (Input: Use Tool is not live in Build). Movement and look
stay live. Opening a panel or the session freezing leaves Build.

**R12. Home readiness.** The home is **ready** when every standing piece is at
condition 0. Building answers `IsHomeReady()` for the run launch prompt and the
forecast (art bible, Section 7: whether "home ready / not ready" is shown is
Storms' and Run Flow's call). With MVP values a ready home survives any one
storm without a piece falling (F2), so a run of normal length, which a storm
interval of 50 minutes or more fits at most once, cannot flatten a home that
was ready at launch (concept).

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
  taken from the pack; removing it (R6) returns the item. Plot removal with a
  crop follows Farming R11.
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
| **Fallen** | (out of the model) | A low rubble mound, shown until the next repair or until a piece is placed in that socket; not saved |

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
| **Build: ghost fits** | A piece type chosen, the ghost on a socket where every check before Cost passes (cream ghost) |
| **Build: ghost refused** | The ghost shows the first failing check (grey dashed ghost, cross, reason) |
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
| Save & Load (7) | Out | The `home` part: structures, anchors, pieces, `nextPieceId` | Save & Load stores; Building owns contents |
| Storms (14) | Out | `IStructureDamage.ApplyStorm(strength)`, `IsSheltered`, `IsHomeReady` | Building; Storms calls, never the reverse |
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
**Boundaries:** with the damage cap at 1, any piece with `storm_hp` ≥ 2
passes whatever the strength; raising `max_damage_per_storm` to 2 would fail
every stick piece (0 / 2) at strength 2.
**Example:** amber wall at strength 2: damage 1, n = ceil(3 / 1) = 3.

### F3. Repair cost

The `repair_cost` formula is defined as:

`repair(m) = ceil( Σ over damaged pieces p of cost(p, m) × repair_share × condition(p) / storm_hp(p) )` for each material or ore m

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| cost(p, m) | int, `count` | 0 to 999 | data file (`piece` definition) | Units of m in the piece's cost |
| repair_share | float, share | 0 to 1 | data file (`tuning.building`) | Share of a piece's cost to repair it from one step short of falling (0.5) |
| condition(p), storm_hp(p) | int, `count` | as F1 | calculated / data file | How damaged the piece is |
| repair(m) | int, `count` | 0 and up | calculated | Units of m one repair takes |

**Output Range:** 0 (nothing damaged) up to half the cost of every piece in
the home. Rounding up happens once per material on the sum, not per piece.
**Boundaries:** `repair_share` 0 makes repair free (a playtest switch);
1 makes it cost a whole piece at the edge of falling.
**Example:** the *reference shelter* (one cell: 1 stick foundation, 3 stick
walls, 1 stick doorway, 1 stick roof) after one strength 1 storm: the roof
covers the foundation, so only the five shell pieces are damaged (condition
1 of 2). Rock: (2 + 2 + 2 + 2 + 0) × 0.5 × 1/2 = 2. Stick: (6 + 6 + 6 + 5 + 6)
× 0.25 = 7.25 → 8. **Repair: 2 rock, 8 stick**, worth 0, inside Economy's
`per_storm` band (0.25 runs or less). Amber pieces add ore to the repair only
when a storm is stronger than 1.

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
**Boundaries:** rounding down means a damaged piece of cost 1 refunds 0.
**Example:** a damaged stick wall (condition 1 of 2): rock floor(2 × 1/2) = 1,
stick floor(6 × 1/2) = 3.

### F5. Foundation ground fit

The `foundation_ground_fit` formula is defined as:

`top = ground(anchor) + foundation_nominal_m`; for each corner k of the foundation, `drop_k = top − ground(k)`; fits if `foundation_min_drop_m ≤ drop_k ≤ foundation_max_drop_m` for all four corners

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| ground(·) | float, `m` | valley heights | data file (Home Valley's baked height grid) | Ground height at a point |
| foundation_nominal_m | float, `m` | 0.1 to 0.4 | data file (`tuning.building`) | Foundation top above the ground at the structure's anchor (0.25) |
| foundation_min_drop_m | float, `m` | 0 to 0.2 | data file | Least the top may stand above the ground (0.05: never buried) |
| foundation_max_drop_m | float, `m` | 0.2 to `step_offset` | data file | Most it may stand above the ground (0.45: always steppable) |
| top | float, `m` | valley heights | calculated | Height of every foundation top in the structure |
| drop_k | float, `m` | any | calculated | Foundation edge height above the ground at corner k |

**Output Range:** true or false; refused **Ground too uneven** when false.
With MVP values the ground under every foundation of a structure must lie
within ± 0.20 m of the ground at its anchor.
**Boundaries:** on ground sloping 8° (Home Valley's present limit), one
foundation's diagonal (4.24 m) falls 0.60 m, so no foundation fits; at 0.5°
a structure can span about 23 m each way from its anchor. Home Valley is
asked to author most of the building ground at 0.5° or less (Open Questions,
1).
**Example:** anchor ground 102.00 m → top 102.25 m; a corner over ground
101.85 m gives drop 0.40, fits; one over 101.75 m gives 0.50, refused.

### F6. Building's share of the rebuild set (design check)

The `rebuild_building_need` formula is defined as:

`need(m) = cost(piece.workbench.stick, m) + repair(m) of the reference shelter after one storm (F3)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| cost(workbench, m) | int, `count` | 0 to 999 | data file | The stick workbench's cost |
| repair(m) | int, `count` | 0 and up | calculated (F3) | One repair of the reference shelter |
| need(m) | int, `count` | 0 and up | calculated | Building's part of Home Valley's F3 rebuild need |

**Output Range:** with MVP values **rock 6, stick 14** (workbench 4 rock, 6
stick; repair 2 rock, 8 stick). Crafting adds the hammer and basic drill; the
sum replaces Home Valley's provisional 40 rock and 40 stick in its F3 and F4.
For information, building the reference shelter itself costs 14 rock and 33
stick.
**Boundaries:** a cost change to the workbench or a stick shell piece changes
the result; the check runs at catalog load and feeds Home Valley's F3, which
refuses the catalog if the valley cannot hold the rebuild.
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
  or nothing.
- **If a stash within 12 m is unsheltered or about to be hit by a storm**: it
  still pays costs; the shelter rule only matters when a storm resolves.
- **If a foundation is placed within snap range of two structures**: it joins
  the one whose free base socket is nearest; ties go to the lower structure
  id. Structures never merge.
- **If the ghost is over a socket in reach but the player's body is in it**:
  refused You're in the way; the player steps back.
- **If the home has 2,000 pieces**: Home is full; removal still works.
- **If a stair flight's upper cell already has a roof or floor above**:
  Occupied (the stairwell needs its ceiling open, R4).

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
  are no longer sheltered, but exposure was fixed before damage, so they take
  no damage *this* storm. They are exposed from the next one.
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

**Data and saves**

- **If a piece type is retired by a patch**: Save & Load's removed-id rule
  applies (Save & Load, R5); its refund is not given (the piece was removed by
  the game, not the player). A piece left unsupported by that removal falls on
  load, in id order, before the first frame, and the notice lists it.
- **If a patch changes a piece's `storm_hp` below a saved condition**: the
  condition is clamped to `storm_hp` − 1 on load (it does not fall from a
  patch).
- **If a patch changes `cell_size_m` or `level_height_m`**: `restart` keys;
  saved cells keep their integers, so the home rescales. Release builds never
  change them after the first save (Open Questions, 7).
- **If the game is killed right after a place**: the cost and the piece are in
  one snapshot (ADR-0003, Decision 12): both or neither.

**Degenerate strategies checked**

- **A roofless home of amber walls**: walls never need repair at strength 1,
  but furnishings inside are unsheltered and the stash is emptied by storms. A
  roof is still needed.
- **Burying a stash in a one-cell box**: allowed and intended: a small sealed
  shelter is a valid, cheap answer to storms.
- **Building a roof only, no walls, over the stash**: a roof needs walls to
  stand (R5), so this cannot be built.
- **Place and remove to move materials between the pack and stashes**:
  allowed, no gain; Stash's `Move` does it better.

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
| Save & Load (7) | Hard | The `home` part | Designed |
| Game Data & Tuning (1) | Hard | `piece` definitions, `tuning.building` | Designed (Needs Revision) |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Storms (14) | Hard | `ApplyStorm`, `IsSheltered`, `IsHomeReady` | Not written: provisional (ADR-0003 fixes the shape) |
| Stash (12) | Hard | Stash pieces, their containers keyed by piece id, `IsSheltered` | Not written: provisional |
| Crafting (13) | Hard | Workbench pieces | Not written: provisional |
| Home HUD & Panels (15) | Hard | Build bar, ghost, refusals, Repair panel | Not written: provisional |
| Run Flow (22) | Soft | `IsHomeReady` at launch | Not written: provisional |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Change lists, conditions | Not written: provisional |
| Home Valley (5) | Soft | F6 for its F3 rebuild check | Designed: its F3 waits for Building and Crafting, matching |

Bidirectional check: Home Valley's Interactions list "Building (11) | Out |
`CheckFootprint` and its two refusals; ground height inside the building
ground", matching. Ore & Item Economy lists "Building (11) | Out | `TakeCost`
for a piece or a repair; `Remove` of an empty container when a stash piece is
taken down; must follow R2's family use and R10's coverage, and tag each
cost's `recurrence`", matching (amber pieces, `one_off`, `per_storm`). Tools &
Gear routes the hammer's `repair` verb here, matching R10. Player Controller
lists Building for colliders, view ray and capsule, matching. Save & Load's R2
names the `home` part with its next piece id; its owner column should read
Building (Open Questions, 6). The systems index lists Player Controller, Home
Valley, Tools & Gear, Ore & Item Economy and Save & Load; Input and Session &
Authority are missing (Open Questions, 6).

## Tuning Knobs

### This system's tuning set: `tuning.building`

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `cell_size_m` | float | 3.0 | 2.5 | 4.0 | 0.5 | m | restart | Rooms feel cramped; furnishings crowd doorways | Few pieces make a huge room; homes look empty | Room-sized cell; fits a 1.2 m doorway with wall either side |
| `level_height_m` | float | 3.0 | 2.6 | 4.0 | 0.1 | m | restart | Ceilings brush the 1.8 m capsule and 2.2 m doorway | Stairs get long and steep | 2.2 m doorway plus lintel and roof depth |
| `max_levels` | int | 3 | 1 | 5 | 1 | count | restart | No upper floors | Tall towers dwarf the valley rim; more cascade risk | Two upper floors are plenty for the MVP |
| `snap_range_m` | float | 1.5 | 0.5 | 3.0 | 0.1 | m | live | Foundations start new structures by accident | Hard to start a second structure nearby | Half a cell |
| `build_reach_m` | float | 6.0 | 3.0 | 12.0 | 0.5 | m | live | Must walk to every socket; roofs hard to reach | Placing pieces far across the home | Reaches a roof socket one level up from the floor below |
| `cost_stash_range_m` | float | 12.0 | 0 | 40 | 1 | m | live | Every amber piece needs a stash trip (0 = pack only) | Any stash anywhere pays; stashes stop being a place | Four cells: stashes in the same home pay |
| `remove_hold_s` | float | 0.6 | 0.2 | 1.0 | 0.05 | s | live | Walls vanish by accident | Taking down a wall feels slow | Deliberate but quick; within Input's 1.0 s cap |
| `repair_share` | float | 0.5 | 0 | 1 | 0.05 | share | live | Repair is free; storms stop mattering | Repair becomes a chore; breaks the `per_storm` band | F3: one storm's repair is a quarter of a stick shell's cost |
| `max_damage_per_storm` | int | 1 | 1 | 5 | 1 | count | live | (1 is the floor) | A strong storm fells a ready stick home in one hit; F2 fails the build | Keeps the one-storm guarantee whatever Storms' strengths (added 2026-11-28 with Storms) |
| `max_home_pieces` | int | 2000 | 500 | 2000 | 50 | count | restart | Homes cap early | Above ADR-0003's verified target | ADR-0003 design target |
| `foundation_nominal_m` | float | 0.25 | 0.1 | 0.4 | 0.05 | m | live | Top too low on uneven ground | Edges near the step limit | Middle of the allowed drop range |
| `foundation_min_drop_m` | float | 0.05 | 0 | 0.2 | 0.01 | m | live | Foundations sink into the ground | Little tolerance on rough ground | Never buried |
| `foundation_max_drop_m` | float | 0.45 | 0.2 | 0.45 | 0.01 | m | live | Little tolerance on rough ground | Edges higher than the step: player cannot step on | Equals Player Controller's `step_offset` |

**Constraints:** `foundation_min_drop_m < foundation_nominal_m <
foundation_max_drop_m ≤ step_offset` (Player Controller); `level_height_m ≥
2.2 + 0.4` (doorway plus structure). **Interacts:** `repair_share` with every
piece's cost and Economy's `per_storm` band; `storm_resist` and `storm_hp`
with Storms' strengths (F2); `cost_stash_range_m` with Stash's placement.

### Knobs on definitions (Game Data & Tuning, R1)

| Field | On | MVP values | Range | Rationale |
|---|---|---|---|---|
| `cost` | every `piece` | R3 table | 0 to 999 per id | Provisional; `/balance-check` against Economy F4 |
| `storm_resist` | every `piece` | stick 0, amber 1 | 0 to 5 | Amber needs no repair at strength 1 |
| `storm_hp` | every `piece` | stick 2, amber 3 | 1 to 10 | Stick falls after two unrepaired storms (concept) |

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
  without a tutorial?

## UI Requirements

- **Build bar** (Home HUD): piece icons with cost, the chosen one highlighted
  by outline (not colour alone); the material counts the player has from the
  pack plus stashes in range.
- **Ghost reason line**: the first failing check in plain words: Too far,
  Occupied, Nothing holds it up, Too high, Outside building ground, Ground too
  uneven, Keep the landing spot clear, Something is in the way, You're in the
  way, Home is full, Not enough [item].
- **Build ground outline** while in Build (Home Valley, UI Requirements).
- **Remove**: Input's hold ring; reason line for Holds up other pieces, Empty
  it first, No room.
- **Repair panel**: damaged count, cost per material with have / need, one
  confirm; "Nothing needs repair" when none.
- **Readiness**: "Home ready" / "Home needs repair" where Storms and Run Flow
  choose to show it (R12).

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

**QA lens applied** (`lens-qa-lead.md`, in-session) against Sections C, D and
E as written: every rule and formula has a criterion, F1 to F5 tested at a
boundary; criteria 9, 10, 18, 19, 22 to 25 and 31 cross into dependencies.

**Placing (R1 to R5)**

1. **GIVEN** an empty building ground with flat ground, **WHEN** a stick
   foundation is placed, **THEN** a new structure exists with that foundation
   at cell (0, 0, 0), condition 0, and 6 rock and 4 stick left the pack.
   *(Logic)*
2. **GIVEN** a structure with one foundation, **WHEN** a second foundation's
   centre is 1.2 m from the free cell east of it, **THEN** it joins the same
   structure at (1, 0, 0); at 2.0 m it starts a new structure. *(Logic)*
3. **GIVEN** a foundation, **WHEN** a wall is placed on its north edge and
   another on the south edge of the cell to its north, **THEN** the second is
   refused Occupied (one shared edge socket). *(Logic)*
4. **GIVEN** an open-ground position, **WHEN** a stash is placed, **THEN** a
   one-piece structure holds it, an empty container keyed by its piece id
   exists, and `IsSheltered` is false. *(Logic)*
5. **GIVEN** an empty level 1 cell with no wall below, **WHEN** a floor is
   placed there, **THEN** it is refused Nothing holds it up; with a wall on an
   edge of the cell below, it is accepted; a floor next to it (one-cell
   overhang) is accepted; one two cells out is refused. *(Logic)*
6. **GIVEN** level 2 is the top level, **WHEN** a floor is aimed at level 3,
   **THEN** refused Too high. *(Logic)*
7. **GIVEN** a foundation ghost whose box crosses the building ground's edge,
   **THEN** refused Outside building ground; over the arrival clearance,
   refused Keep the landing spot clear. *(Integration with Home Valley)*
8. **GIVEN** anchor ground 102.00 and a corner over 101.75, **THEN** refused
   Ground too uneven; over 101.85, accepted (F5). *(Logic)*
9. **GIVEN** the player standing in a cell, **WHEN** a wall is placed on an
   edge their capsule crosses, **THEN** refused You're in the way. *(Integration
   with Player Controller)*
10. **GIVEN** 3 stick in the pack and 10 in a stash 8 m away, **WHEN** a wall
    (6 stick, 2 rock; rock in the pack) is placed, **THEN** 3 come from the pack
    and 3 from the stash; with the stash 15 m away, refused Not enough Stick and
    nothing is taken. *(Integration with Ore & Item Economy)*
11. **GIVEN** a home of 2,000 pieces, **WHEN** any piece is placed, **THEN**
    refused Home is full; a removal is accepted. *(Logic)*
12. **GIVEN** a target 6.5 m from the player, **THEN** refused Too far.
    *(Logic)*
13. **GIVEN** two stair cells with a floor above the upper cell, **WHEN** a
    stair flight is placed, **THEN** refused Occupied; with the floor absent,
    accepted. *(Logic)*

**Removing (R6)**

14. **GIVEN** a wall holding up a roof with no other support, **WHEN** it is
    removed, **THEN** refused Holds up other pieces; after the roof is removed,
    the wall can be. *(Logic)*
15. **GIVEN** a stash holding 1 rock, **WHEN** removed, **THEN** refused Empty it
    first; when empty, it is removed and its container no longer exists.
    *(Logic)*
16. **GIVEN** a damaged stick wall (condition 1), **WHEN** removed with room,
    **THEN** 1 rock and 3 stick are added (F4); with no room anywhere, refused
    No room and the wall stays. *(Logic)*
17. **GIVEN** no hammer carried, **WHEN** Remove Piece is held 0.6 s on a wall,
    **THEN** it is removed; released at 0.4 s, nothing happens. *(Integration
    with Input)*

**Storms, shelter and repair (R7 to R12)**

18. **GIVEN** the reference shelter and strength 1, **WHEN** `ApplyStorm(1)`
    runs, **THEN** the 5 shell pieces are condition 1 and the foundation is 0;
    a second call fells all 5; then the foundation is unsheltered. *(Integration
    with Storms)*
19. **GIVEN** an amber wall, **WHEN** `ApplyStorm(1)` runs, **THEN** its
    condition stays 0; `ApplyStorm(2)` raises it to 1. **GIVEN** a sound stick
    wall, `ApplyStorm(2)` raises it to 1, not 2 (cap). *(Integration with
    Storms)*
20. **GIVEN** a roof on walls over a stash, **THEN** `IsSheltered(stash)` is
    true; the roof removed, false; a roof in the cell beside it, still false
    (no sideways reach). A floor two levels above the stash's cell covers it.
    *(Logic)*
21. **GIVEN** a storm fells the only wall under a roof, **THEN** the roof falls
    in the same call (cascade), pieces below take no damage that call, and both
    ids are returned as fallen. *(Logic)*
22. **GIVEN** the reference shelter after one storm, **WHEN** the hammer opens
    the Repair panel, **THEN** it shows 5 damaged, cost 2 rock and 8 stick
    (F3); confirming with enough sets all to condition 0 and takes exactly that
    cost. *(Integration with Tools & Gear)*
23. **GIVEN** 7 stick available for a repair costing 8, **WHEN** confirmed,
    **THEN** refused Not enough Stick and no piece changes. *(Integration with
    Ore & Item Economy)*
24. **GIVEN** a catalog with a piece of `storm_hp` 1 and `storm_resist` 0 and
    `max_storm_strength` 1, **WHEN** the Building CI test runs, **THEN** it
    fails naming the piece (F2). *(Logic)*
25. **GIVEN** every piece at condition 0, **THEN** `IsHomeReady` is true; one
    damaged piece makes it false. *(Integration with Storms and Run Flow)*

**Model, saves and limits**

26. **GIVEN** any accepted place, remove or repair, **THEN** the home revision
    rises by 1 and the change list names exactly the pieces changed. *(Logic)*
27. **GIVEN** a removed piece with id 41, **WHEN** a new piece is placed,
    **THEN** its id is greater than every id ever used; 41 is never reused.
    *(Logic)*
28. **GIVEN** a home saved and loaded, **THEN** every piece has a structure and
    a cell, none has a free position, and `IsSheltered` gives the same answer
    for every piece before and after. *(Integration with Save & Load)*
29. **GIVEN** a place accepted, **WHEN** the process is killed at any moment
    after, **THEN** the restarted save has both the piece and the spent cost, or
    neither. *(Integration with Save & Load)*
30. **GIVEN** F6 with MVP values, **THEN** it reports rock 6 and stick 14.
    *(Logic)*
31. **GIVEN** a home of 2,000 pieces, **WHEN** a piece is placed or removed in
    a built player, **THEN** the rule checks take under 1 ms on the main thread
    excluding the snapshot, and the shelter query for every piece takes under
    5 ms in total. *(Logic, performance)*
32. **GIVEN** a stick wall Damaged and an amber wall Damaged, **THEN** each
    shows its damaged silhouette (lean and chips; scraped trim) with no colour
    change; the ghost is cream when it fits and grey dashed with a cross when
    refused. *(Visual)*

## Open Questions

| # | Question | Owner | Target |
|---|---|---|---|
| 1 | F5 needs most of the building ground at 0.5° or less (a structure tolerates ± 0.20 m of ground under its foundations); Home Valley allows up to 8°. Home Valley should author the building ground nearly flat, or Building adds tall foundations with entry steps. | Home Valley owner; level-designer | Next Home Valley revision |
| 2 | How pieces replicate as data (ADR-0003: never networked objects) is an ADR-0001 amendment at the first Building story. | technical-director | First Building story |
| 3 | Economy's one-off band (0.5 to 3 runs) suits a workbench, not every wall. Amber piece costs (about 0.15 runs each) should be judged by `ceiling_runs` (15 to 30) instead; run `/balance-check`. | economy-designer | Before Milestone B stories |
| 4 | **Answered by Storms (2026-11-28):** two strengths (normal 1, strong 2) and a cap of one damage per piece per storm (`max_damage_per_storm`, F1), so F2 holds and strength decides which tiers are reached. | Storms (14) | Done |
| 5 | Rubble is not saved, so it vanishes on reload rather than at repair. Saving rubble markers would change the save format (needs the designer's approval). | art-director; designer | First playable |
| 6 | The systems index's Depends On for Building omits Input and Session & Authority; Save & Load's R2 should name Building as owner of `home`. | `/map-systems` (producer); Save & Load owner | Next updates |
| 7 | `cell_size_m` and `level_height_m` must be frozen before format version 1 ships, or homes rescale. | technical-director | First save story |
| 8 | Stairs: a 27° walking slope with 0.3 m steps; Player Controller to confirm both are inside its slope and step limits with the chosen collider. | Player Controller revision | Its revision |
| 9 | Stash may replace "Empty it first" with moving the contents into the pack in the same step (ADR-0003, Decision 3). | Stash (12) | Stash design doc |
| 10 | More workbench pieces (a teal workbench for Crafting's better recipes) are defined here when Crafting asks; their costs are set here. | Crafting (13) | Crafting design doc |
| 11 | Partial repair when short of materials (repair the most damaged first) instead of all or nothing. | Designer | First playable |
| 12 | More furniture for Pillar 5 (shelves that show contents, ore trophies: Economy's lasting-sink candidate, its Open Questions 1). | Designer | Tier 1a planning |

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
9. Shell pieces are always exposed to storms; inside pieces only when
   unsheltered; shelter is a cover piece directly overhead, no sideways reach.
10. Stick pieces 0 / 2, amber 1 / 3: stick falls after two unrepaired storms,
    amber needs no repair at strength 1.
11. **A ready home must survive any one storm: a CI refusal (F2).** *Major.*
12. **Foundation tops 0.05 to 0.45 m above the ground,** so every edge is
    steppable; Home Valley is asked for flatter building ground. *Major: a
    request to another doc.*
13. Removal refunds the cost scaled by condition, never more than paid.
14. Rubble is shown but not saved.
15. **Damage capped at one per piece per storm** (revised 2026-11-28 with
    Storms, which chose two strengths). *Major: changes F1.*
