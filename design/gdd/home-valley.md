# Home Valley

> **Status**: Approved (2026-11-29: design review and re-review NEEDS REVISION, revisions applied; narrow lean re-review APPROVED)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (ADR-0010 sync, designer confirmed: the layout's menu view gains the field `menu_view.fov_vertical_deg` (60), read by the bake's framing check and the menu camera (R7, R9); grass is hidden under every ground-touching piece (Visual/Audio)); 2026-11-30 (ADR-0007 accepted: the Performance criterion after AC 39 now names the reference machine (ADR-0007); pending until first measured on it); 2026-11-30 (gate-concern fixes, cross-GDD review r2: C12: Crafting listed upstream (Soft); Building F5 budget −0.15/+0.20 m; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-29 (revisions from the first design review and from the re-review: see `reviews/home-valley-review-log.md`)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 5 (Home is the scoreboard), Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: REVISED 2026-11-28 — run in-session as a checklist (no agent spawned). CONCERNS found: R5 let a Partial spot never regrow, so a player whose pack was always nearly full could leave the valley holding less than a rebuild needs, weakening the concept's "never ends a save" that Pillar 3's sting relies on (R5, States, F5, Edge Cases, AC 11). Revised: the regrow timer now starts at the first take from a Full spot. Pillars 2 and 5 are served by rules (R3 and R7 storm horizon and arrival framing, AC 22, now AC 25; R1 and R10 a plain valley, AC 30, now AC 4 and 35); Pillar 1 is kept with the haul by the valley holding only worth-0 materials (R4); Pillar 4 does not apply to the valley; no anti-pillar is crossed (regrowth comes due for nobody). Not re-run after revision.

## Summary

Home Valley is the one hand-made valley the player lives in during the first
game: an open, nearly flat floor to build the home on, a grassy margin where
rocks and sticks lie, and wooded slopes and a rim that close the world and show
a storm coming. It decides where pieces may touch the ground, where the player
arrives, and how each gather spot empties and comes back after ten minutes of
play, which is what guarantees a flattened home can always be rebuilt. It holds
nothing of worth: everything that makes the home richer comes from runs.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Game Data & Tuning, Session & Authority`

## Overview

Home Valley is the place the player lives in the first game: one small,
hand-made valley on a planet, a sunlit grassy floor ringed by wooded slopes and
a high rim. It is where every session starts and every run comes back to. The
player experiences it directly: they walk its floor, read the storm coming over
its rim, pick up the rocks and sticks lying along its edges, and build their
home on its open ground. Under that, it is a small piece of Simulation data:
the valley's layout (where the building ground is, where the player arrives,
where the gather spots are and where the world ends) and the state of each
gather spot, which empties when picked up and fills again after a set amount of
play time. Building asks it whether a piece may stand somewhere; Gathering asks
it what a spot holds; Save & Load keeps the spots' state.

Without it the game loses three things: the ground a home can be built on
(Pillar 5: "Wealth is something you see and walk through"), the readable
horizon a storm crosses (Pillar 2), and the promise that rocks and sticks always
come back, which is what guarantees a disaster stings but never ends a save
(concept, Recovery from failure; Pillar 3). The valley never changes on its own
apart from that: no day and night, no creatures, no decay, nothing that comes
due. Everything built in it is the player's (art bible, Section 6: "nothing
built in it until the player builds it").

*Implementation notes:* the valley model is plain C# Simulation state that
lives for the whole session, like the home (ADR-0001; ADR-0003, Decision 1).
How the layout is baked from the authored scene into data the host can read
without the scene → becomes an ADR (see Open Questions).

## Player Fantasy

**Framing:** Direct. The player stands in the valley, walks it and reads it;
the gather-spot state and layout data underneath are felt only through it.

**Creative-direction lens applied** (`lens-creative-director.md`, in-session,
no agent spawned). Three candidate framings were drafted:

1. **"Home ground."** Anchor moment: stepping off the end of a run back into
   the calm, sunlit valley, and seeing your own home as the only straight,
   built thing in it. Pillar 5: *"Wealth is something you see and walk through,
   not a number."* Asks of the design: the arrival view must frame the home;
   the valley must stay plain so the home stands out.
2. **"It always comes back."** Anchor moment: after a storm flattened an
   unrepaired shelter, walking to the tree line and finding the rocks and
   sticks are there again. Concept, Recovery from failure: *"Failure stings
   (Pillar 3) but never ends a save."* Asks of the design: reliable regrowth
   and a rebuild path short enough to be comforting, not a chore.
3. **"A blank canvas."** Anchor moment: the first session, an empty green floor
   that invites the first foundation. Asks of the design: generous, flat
   building ground. Risk: on its own it is a building fantasy, which belongs to
   Building, not the place.

**Chosen (autonomous, recommended):** framing 1, with framing 2 as its floor.

> *The valley is home ground: the one calm, sunlit place the player owns, where
> everything straight was put there by them. Coming back from a run, the first
> thing they see is their home standing on its open floor, and the storm, if
> one is coming, rising over the rim where they can watch it. Whatever happens
> to the home, the valley itself is never lost: the rocks and sticks are always
> back along the tree line, so a flattened home is a setback to rebuild, never
> the end of the save.*

What it serves:

- **Pillar 5, Home is the scoreboard.** The valley is deliberately plain
  (matte, muted green, no pre-placed colourful props) so the home is the most
  colourful place in the game (art bible, principle 3). The arrival view is
  framed on the building ground.
- **Pillar 2, Risk is a choice.** The rim is where a storm is seen coming
  (art bible, Section 2: "Grey cloud wall on one horizon"); the valley gives it
  a horizon to cross, so a storm is never a surprise.
- **Pillar 3, Bright world, real stakes.** The valley does not soften a storm's
  cost; it only guarantees the way back. The sting is the lost stash and the
  rebuild time; the valley makes sure that time is minutes, not the save.

What the valley is **not**: a source of wealth. It holds only rocks and sticks,
worth 0 (Ore & Item Economy, R11). Everything that makes the home richer comes
from runs (concept, Long-Term Progression: "the valley gives only rocks and
sticks, and everything better comes from runs"). That keeps Pillar 1 with the
haul.

## Detailed Design

### Core Rules

**Specialist lenses applied before drafting** (in-session, no agents spawned).
The routing table's `Gameplay` rows (combat, AI, movement, character, camera)
do not fit a place, so the **Level/world systems** row is used:
`game-designer` (primary), `level-designer` and `world-builder` (supporting).
`art-director` is added because the systems index names it for this system
(Recommended Design Order, row 5) and the valley's look is half its job.

- **game-designer.** The valley serves the home loop (check the forecast,
  gather, build, repair, craft, launch, come back). Its one decision for the
  player is *where*: where to build and which spots to walk to. What the player
  cannot do here matters as much: no mining, no creatures, no money, nothing
  that pays more than rocks and sticks. *Warning:* if gathering never runs out,
  walking to spots means nothing; if it runs out for good, the concept's
  "never ends a save" breaks. Regrowth must be on a timer, and it must be
  reliable.
- **level-designer.** The space needs three bands: an open, nearly flat floor
  to build on; a margin of grass and lower slope where rocks and sticks lie
  "within reach of the building ground" (art bible, Section 6); and wooded
  slopes and a rim that close the world. The arrival point needs a view that
  shows the building ground and the storm horizon together. *Warning:* if
  gather spots sit on the building ground, the player's own home will
  eventually cover them, and the rebuild guarantee depends on spots the player
  can always reach.
- **world-builder.** Natural only: hills, trees, grass, loose rock; no ruins,
  no pre-made architecture, no lost civilisation (art bible, Section 6). The
  ship's place in the valley was an open designer question when this was
  written (art bible, Section 6); Run Flow has since put it on the primary
  arrival point (R3). No creatures in the valley (art bible,
  Section 5).
- **art-director.** The valley is the quiet backdrop: matte, low saturation,
  grass at or below 25% saturation, rounded forms only, no spikes (art bible,
  Sections 3 and 4). Gatherable rocks and sticks look like the valley's own and
  are marked only by the cream interactable rim. There is no day/night cycle
  (designer, 2026-11-27). The storm's grey comes from sky, fog and light over
  one horizon.

**Tensions found and how they were settled** (autonomous mode: the recommended
option taken and logged; the designer reviews at the first playable):

| Tension | Options | Chosen |
|---|---|---|
| Do rocks and sticks run out? (game-designer vs the concept's "never ends a save") | A: each spot empties and regrows after a set play time, saved per spot · B: spots never empty · C: spots refill at each storm | **A.** Walking to spots matters, regrowth is reliable and deterministic from the saved clock, and Home Valley does not depend on Storms. B makes gathering free; C ties the valley to Storms and makes the faucet bursty |
| Where may gather spots sit? (level-designer's warning) | A: only off the building ground · B: anywhere, suppressed while covered | **A.** The player can never cover the spots the rebuild guarantee needs |
| Does a partly taken spot regrow? | A: no, only an empty spot starts regrowing · B: yes, the timer starts at the first take from a Full spot | **B** (revised after CD-GDD-ALIGN, 2026-11-28; first draft chose A). Under A, a player whose pack is always nearly full could leave every spot Partial with nothing regrowing, and the valley would hold less than a rebuild needs. Under B, any spot that is not Full is on its way back, still one timer per spot |
| Where do runs launch from? (world-builder) | A: leave it open; reserve the arrival clearance where a ship or launch point could stand · B: decide a ship in the valley now | **A** at first; since settled by Run Flow (its R1): the ship stands on the primary arrival point, in a landing pocket outside the building ground (R3, revised 2026-11-29 after design review) |
| How much must the valley hold? (design review, 2026-11-29) | A: one repair plus tools · B: a flattened shelter rebuilt plus tools, with a reserve for a home just spent | **B.** The concept and the Player Fantasy promise that a *flattened* home can be rebuilt; a check sized for a repair breaks that promise exactly when a storm hits hardest (F3, F6) |
| Do all spots emptied together come back together? (design review) | A: yes, one `regrow_s` · B: a fixed per-spot shortening of 0 to 25%, from the spot id | **B.** Under A a stripped valley stays bare and then refills all at once, the bursty faucet rejected in row 1; B keeps something always coming back, stays deterministic and never makes a wait longer (F5) |
| Can trees be cut for sticks? | A: no, sticks are fallen sticks · B: yes | **A.** Trees stay as the slopes' scenery and the rim's silhouette; one gather verb, no new tool |

---

**R1. One valley, hand-made.** The first game has exactly one home valley. It
is authored by hand (no procedural generation) and is the same for every
profile. Its layout, in bands from the middle out:

| Band | What it is | Size and shape targets |
|---|---|---|
| **Building ground** | One contiguous, level area of the valley floor where the home can stand | Area 3,600 to 6,000 m² (target about 81 × 60 m, 4,860 m², a whole number of Building's 3 m cells each way); at least 30 m wide everywhere; **every ground height inside it within ±0.10 m of one reference height** (inside Building F5's −0.15/+0.20 m budget, so foundations fit anywhere); no trees, rocks or other props on it; never a cave, overhang or water |
| **Wild margin** | Grass and the foot of the slopes around the building ground | 5 to 30 m wide, widened where a landing pocket sits (R3); holds every gather spot (R4); walkable, at most 10° slope; where it meets the building ground no step is higher than Player Controller's `step_offset` (0.45 m) |
| **Slopes and rim** | Wooded slopes rising to the rim crest | The rim crest encloses the whole valley (target about 260 × 220 m inside the crest), rising 25 to 40 m above the floor. Cross-section: wooded slope 15° to 35° up to the tree line, then at least 55° from the tree line to the crest (steeper than Player Controller's 45° walkable limit, with room for noisy terrain normals: R6) |

**Lattice datum.** Building's 3 m lattice is world-aligned (Building, R2).
Its origin, the **datum corner**, is the minimum-x, minimum-z corner of the
building ground's bounding rectangle, whose sides run along the world axes;
the layout record stores it (R7). The building ground's size target above is a
whole number of 3 m cells each way from that corner.

**Ground height.** The height grid inside the building ground has samples at
most 1 m apart; between samples Home Valley returns the bilinear
interpolation. Building F5 sets every foundation top at the reference height
`H_ref` + 0.25 m; with the ±0.10 m flatness above, any foundation fits
wherever it is placed on the building ground.

Nothing in the valley is built or pre-made except what the player builds. No
creatures live in it. It has no day and night: it is always calm daylight
except when a storm is coming or under way, which Storms and Visual Feedback &
Lighting show (art bible, Section 2).

**R2. The building ground.** A piece may touch the ground only inside the
building ground. Home Valley answers one placement question for Building:

`CheckFootprint(boxes, touchesGround)` → **Ok**, or refused with one of:

- **Outside building ground**: a box of a piece that touches the ground is not
  wholly inside the building ground.
- **Keep the landing spot clear** (the reason's one player-facing string,
  shared with Building): any box of any piece (touching the ground or
  not) overlaps the clearance of any arrival point (R3). Since every clearance
  lies wholly outside the building ground plus its 3.1 m margin, this is a
  backstop: it can fire only for an upper piece reaching past the edge
  further than Building allows, or after a layout patch.

A box *overlaps* a clearance when any part of the box, treated as an oriented
box, lies strictly inside the clearance cylinder; a box exactly touching the
cylinder's surface does not overlap. "Wholly inside the building ground" means
every corner of the box's footprint lies inside or on the outline.

Building decides which pieces touch the ground, how a foundation meets uneven
ground, how high pieces may stack and whether an upper piece may reach past
the building ground's edge. Home Valley answers only for the ground and the
arrival clearance. The answer comes from the baked layout (R7), never from the
scene's colliders, so the host decides it the same way with or without the
valley scene loaded (ADR-0001: rules are plain C#).

Terrain never counts as a roof. The building ground has no overhang, cave or
tree canopy, so Building's shelter check, which uses only pieces (ADR-0003,
Decision 6), never has to ask the ground.

**R3. Arrival points.** The layout names a list of at least two arrival
points; the first is the **primary**. Each arrival point has:

- a **clearance**: a vertical cylinder of radius `arrival_clearance_radius_m`
  from the ground to the top of the valley's bounds (R6), every point of which
  is at least 3.1 m from the building ground's outline (one 3 m Building
  cell, its longest overhang, plus the 0.1 m a wall standing at that overhang
  reaches past it; revised 2026-11-29 after Building's re-review), measured
  horizontally (so the margin is rounded at the ground's corners), so no piece
  can ever stand in it; no gather spot or tree stands in it either. "Outside
  the building ground plus one 3 m cell" elsewhere in this doc means this
  3.1 m margin. **The strip one cell (3 m) wide outside the outline is kept
  clear** of trees, rocks and every other valley prop, so nothing in the
  valley stands under an overhang Building allows;
- a **player spawn**: a position inside the clearance and a facing (a yaw and
  a pitch).

**The primary arrival point is the landing pocket.** It sits in a widened part
of the wild margin at a corner of the building ground, on a rise 1 to 2 m
above the floor (within the wild margin's 10° slope limit over the distance
below). **The ship stands in it** (Run Flow, R1: not a building piece, never
damaged by storms; using its ramp opens the launch prompt). Its player spawn is
at the foot of the ship's ramp, 12 to 16 m horizontally from the building
ground's corner, with the ship behind the player.

**Arrival framing.** The spawn's yaw faces the middle of the horizontal angle
spanned by the building ground's outline and the storm horizon point (R7),
computed when the layout is baked (not the ground's diagonal, which is off that
middle for a non-square ground). Its pitch is set at bake, between 0° and
−12°. From the eye (spawn height plus Player Controller's eye height):

- every point of the outline and the storm horizon point lies within ±40° of
  the yaw horizontally, which fits the horizontal field of view at 16:9 for
  every vertical field of view Player Controller allows (60° to 90°: about
  ±45.8° at 60°) and at 4:3 for the default 70° (about ±43°);
- every outline point lies within the vertical half field of view of the
  pitch at 60° (±30°), with 5° kept clear at the bottom for the hands and the
  held tool.

So the whole **ground's outline** is in frame and the ship is not. A home the
player builds may rise above the frame or hide part of the ground behind it,
most of all one built at the near corner; the framing promises the ground, not
every home. With the target 81 × 60 m ground and the spawn on the corner's
bisector, a spawn 12 m out sees the outline span about 77.5° (±38.8°) and one
16 m out about 74° (±37°), so 12 to 16 m leaves about 1° to 3° either side;
the storm horizon point should lie inside the outline's span. Closer than about
10 m no facing fits ±40°. The clearance's radius is sized from Run Flow's ship
footprint plus its ramp plus 2 m (Open Questions, 11); with the provisional
10 m and the 3.1 m margin above, the clearance centre lies at least 13.1 m from the
corner, and with the ship behind the spawn about 18 to 22 m, so the widened
pocket must reach about 30 m out from the corner.

Every other arrival point is on a different side of the building ground from
the primary, so one patch or one storm view cannot block both. A clearance's
*side* is the outline edge nearest its centre; the primary, at a corner,
counts as on both edges that meet there.

**Where the player is placed.** Home Valley answers one placement query,
`PlacementFor(position, reason)`, and Player Controller never picks an arrival
point itself:

| Reason | Placed at |
|---|---|
| **Profile start** (first time), **Load** (a save loaded at home), **Run end** (extraction or death, the home shown again) | The primary's player spawn |
| **Out of bounds** or **Stuck** (R6; Player Controller R9), **Return to arrival point** (pause menu at home: Menus & Settings) | The player spawn of the arrival point nearest to `position` |

In every case, if the chosen arrival point's clearance holds a piece (possible
only after a layout patch), the nearest arrival point whose clearance holds no
piece is used instead; if every clearance holds a piece, the primary is used and
the case is logged.

**R4. Gather spots.** A *gather spot* is a fixed place in the wild margin where
rocks or sticks lie. Each spot has:

- a **spot id**, stable and never reused for a different spot, the same rule
  as catalog ids (Game Data & Tuning, R2), for example `layout.valley.spot.rock.07`;
- a **gatherable** id naming what lies there: `gatherable.rock` or
  `gatherable.stick` (the `gatherable` kind is owned here: Game Data & Tuning,
  R2's kinds table names "Home Valley / Gathering"; this doc owns the
  definitions, Gathering owns the action);
- a position at least 5 m outside the building ground (clear of Building's
  3 m overhang and the player's capsule, so a spot can never be gathered
  through a wall from inside the home) and inside the wild margin.

Spot ids are unique in the layout. Gatherable-size loose rocks and sticks
appear **only** at spots: scenery rocks elsewhere are boulders 1 m across or
larger, so anything that looks pick-up-able is. A full spot reads as a small
pile from 25 m.

The layout has 8 to 100 spots of each material (validated, F1); the MVP's
authored count is 24 of each.

Each `gatherable` definition holds (Game Data & Tuning, R1: one thing's numbers
live on its definition):

| Field | Type | Range | Meaning |
|---|---|---|---|
| `gives` | id (a holdable) | an existing, non-retired holdable id: a `material` in the MVP; from Alpha also Farming's seed items (R3 there, `kind: item`) | What the spot holds |
| `yield` | int, `count` | 1 to 20 | How many units a full spot holds |
| `regrow_s` | float, `seconds` of play time | 60 to 3,600 | How long an emptied spot takes to fill again |

The MVP has two definitions and 48 spots:

| Id | `gives` | `yield` | `regrow_s` | Spots in the layout |
|---|---|---|---|---|
| `gatherable.rock` | `material.rock` | 3 | 600 | 24 |
| `gatherable.stick` | `material.stick` | 5 | 600 | 24 |

Sticks yield more than rocks because stick-tier pieces cost about 2.4 sticks
per rock (Building's catalog): the first home (F6's onboarding set) costs 28
rock and 55 stick, and with 3 sticks per spot it would take 76% of the
valley's sticks (design review, 2026-11-29). At 5 it takes 46%, under F6's
limit.

Rock spots lie at the foot of the slopes; stick spots lie under the trees at
the edge of the wild margin. **Coverage:** every point of the building
ground's edge is within 25 m of at least one rock spot and at least one stick
spot, and every point of the building ground is within 45 m of at least one of
each (both checked by validation, R7).

**R5. Taking from a spot, and regrowth.** A spot holds `remaining` units,
0 to `yield`. All changes happen on the host, inside Gathering's accepted
request (Session & Authority, R4):

1. Gathering asks for up to `n` units from a spot:
   `TakeFromSpot(spotId, n, clockMs)`, where `clockMs` is the play-time clock
   the Authority layer passes in (Dependencies). Home Valley returns
   `p = min(n, remaining)` and lowers `remaining` by `p`. Gathering decides `n`
   (how much the pack has room for: Gathering F1, Ore & Item Economy F3) and
   places the `p` units. `n` is at least 1: Gathering refuses No room before
   calling when the pack has no room. A call with `n` < 1 is a fault, checked
   before anything else: it changes nothing, returns 0 and is logged.
2. If `remaining` was already 0, the take is refused: **Already taken**. This
   is Home Valley's only refusal reason; Gathering shows it.
3. When a take lowers a **Full** spot, the spot starts regrowing:
   `regrow_at = clockMs + regrow_ms(spot)` (formula F5: `regrow_s` × 1000,
   shortened by the spot's fixed jitter), where `clockMs` is the play-time
   clock in milliseconds (ADR-0003, Decision 4).
4. Further takes from a spot that is already regrowing (Partial or Empty) do
   not move its `regrow_at`. A Partial spot keeps what is left for the player
   until either they take it or `regrow_at` comes, whichever is first; a
   refill replaces the leftover, it does not add to it.
5. On every home tick the Authority layer passes the current clock to
   `RegrowTo(clock)` at the start of the tick. Requests are drained before the
   frame's ticks (Session & Authority, R4), so regrowth runs in the tick after
   that frame's requests are applied: a take always sees the valley as of the
   last tick, and a spot that comes due in this frame's tick fills after this
   frame's takes (at most one frame late). Every spot that is not Full and has `regrow_at ≤ clock` fills to its
   full `yield`, and its `regrow_at` is cleared. Filling is not a request and
   needs no save point of its own: it follows from the saved `regrow_at` and
   the saved clock, so a reload gives the same result.
6. During a run the valley is not ticked, but the clock still runs. When the
   home is shown again, `RegrowTo(clock)` runs before the first frame, so every
   spot whose time passed during the run is full on arrival.

**Invariant:** a spot is Full exactly when `remaining = yield` and it has no
`regrow_at`; otherwise `0 ≤ remaining < yield` and `regrow_at` is set. Loading
restores this invariant (Edge Cases, Regrowth and the clock).

Requests reach Home Valley only At home: Session & Authority's session check
(its R5) refuses a gather or a placement outside At Home, so a request still
in flight when a run launches never reaches a Dormant valley.

The valley never runs out: every spot always comes back, and nothing destroys a
spot. Storms do not touch gather spots or the valley's ground.

**R6. Bounds.** The player cannot leave the valley. Above the tree line the
slope is authored at 55° or more, steeper than Player Controller's 45°
walkable limit, and an invisible wall follows the rim crest as a backstop (a
separate collider). The **bounds** handed to Player Controller are an
axis-aligned box (its R9's shape): the rim crest's extent plus 5 m on each
side, from the kill height up to the highest point of the rim crest plus 10 m.
The *kill height* is at least 10 m below the lowest walkable ground, so a
player standing in a hollow can never trigger it. Inside the bounds box but
outside the rim crest there is no walkable surface: the terrain beyond the
crest falls away below the kill height or is steeper than 55°, so a player who
got past the rim wall cannot stand outside the valley. A player found outside the
bounds or below the kill height is placed by `PlacementFor` (R3). Because movement belongs to the player's own client (Session &
Authority, R3), Player Controller applies this; Home Valley supplies the
bounds, the kill height and the arrival points.

**R7. The layout is data.** Everything the Simulation needs from the valley is
baked from the authored scene into one layout record at authoring time, and
loaded with the catalog: the building ground's outline, its reference height
(`H_ref`), its lattice datum corner (R1) and its height grid (samples at most 1 m apart), the arrival
points (clearance centre, player spawn and facing), the gather spots (id,
gatherable, position: the ground point under the middle of the pile, which
Gathering's F3 and F5 measure from; every spot sits at least Gathering's
`spot_target_radius_m` (at most 1.0 m) clear of ledges, lips and walls), the bounds box, the kill height, the lowest walkable
ground height, slope samples above the tree line, the storm horizon (the
bearing of the rim section the storm rises over, for Presentation, and the
**storm horizon point**: the rim crest's highest point at that bearing, which
the framing checks in R3 and R9 project), the menu
view (R9, with its field of view `menu_view.fov_vertical_deg`, 60), the footstep ground-type tags (Audio), and the two distances F4
measures. The host never reads the scene. A validation step checks the record
against R1 to R6 and R9, and F3 and F6 (reading the rebuild and onboarding
sets from their `set` records, F3, never from ids in code), and refuses to
ship a layout that breaks them; each refusal names the rule and the offending id or field
(Acceptance Criteria, 1 to 3). How the record is baked and stored →
becomes an ADR (Open Questions, 4). The record is a Game Data & Tuning
layout record (its R1, kind `layout`: restart-only and fingerprinted;
decided 2026-11-29), with the id `layout.valley`; its spots are
`layout.valley.spot.<material>.<nn>`. Every number in it passes Game Data &
Tuning's D1 against this doc's `limits.layout` entries (its R1 and R9 check 8,
`apply: restart`): positions and heights on each axis within the bounds box
(R6), distances in `m` within the layout facts' ranges (Tuning Knobs), and
bearings and facings in `deg` within one turn (0 to 360).

**R8. What is saved.** Only gather spots that are not full are saved: for each,
its spot id, `remaining` and `regrow_at`. Full spots are
not saved; a spot missing from the save is full. This is part of the save's
first format (ADR-0003, Decision 14 accepted a migration if gather spots were
saved later; deciding now avoids it). The layout itself is never saved; it
comes from the build. The arrival point the player was placed at is not saved:
loading always places the player by R3.

**R9. The menu view.** The layout names one fixed camera position and facing,
with its own fixed field of view of 60° vertical, stored in the layout as
`menu_view.fov_vertical_deg` (value 60) so the bake's framing check and the
menu camera read one number (designer, 2026-12-01, ADR-0010 D3; the player's
field-of-view setting does not apply to it): on the slope roughly opposite the storm
horizon, 15 to 25 m above the floor, pitched down 10° to 15°, and at least 30°
of bearing away from the primary player spawn as seen from the building
ground's centre (so the ship, which stands behind the spawn, never lies on the
line of sight to the near corner). At 16:9 and at 4:3, every outline point and
the storm horizon point (R7) are in frame, the ship is in frame but not in the
front third of the view, and rays from the camera to a 5 m grid of ground
samples hit no terrain, tree or the ship (trees are kept out of that view when
the scene is authored). The title screen (once a profile is loaded) and the pause and
settings screens at home show the player's own valley from it, live, with any
damage and any approaching storm visible (art bible, Section 2, Menus row).
Before any profile exists, the title screen shows the empty valley from the
same view. During a run the menus do not use it: the valley is Dormant and its
scene unloaded.

**R10. What the valley does not have in the MVP.** Water, caves, day and
night, weather other than storms, creatures, choppable trees, diggable or
changeable terrain, a second valley, and pre-placed structures. Each would add
a system or break an art bible rule; none is needed to prove the home.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Seed spots (Alpha; Farming R2).** The wild margin gains
  `layout.valley.spot.root.*` (8 spots, `item.seed.rootbulb`, 2 units) and
  `layout.valley.spot.glowcap.*` (3 spots, `item.seed.glowcap`, 1 unit, in the shade under
  the tree line), with R4 and R5 (regrowth) and R8 (saving non-full spots)
  unchanged; `gives` names Farming's seed items (R4). Seed spots are not part
  of F1 to F4 or F6, which cover rock and stick only. Farming places the root
  spots along the meadow edges of the wild margin (Farming R2; the valley has
  no water, R10, and gains none: Open Questions, 12). Seed spots get their
  acceptance criteria with Farming's Alpha stories, not in this doc's MVP set.

### States and Transitions

**A gather spot:**

| State | Condition | Shows |
|---|---|---|
| **Full** | `remaining = yield`, no `regrow_at` | All of its rocks or sticks |
| **Partial** | 0 < `remaining` < `yield`, `regrow_at` set | Fewer pieces, matching `remaining` |
| **Empty** | `remaining = 0`, `regrow_at` set | Nothing gatherable (bare ground) |

| From | To | Trigger |
|---|---|---|
| Full | Partial | `TakeFromSpot` takes some but not all |
| Full | Empty | `TakeFromSpot` takes all |
| Partial | Partial | `TakeFromSpot` takes some but not all of what is left |
| Partial | Empty | `TakeFromSpot` takes the rest |
| Partial | Full | `RegrowTo(clock)` with `clock ≥ regrow_at` |
| Empty | Full | `RegrowTo(clock)` with `clock ≥ regrow_at` |
| Empty | Empty | `TakeFromSpot`: refused, Already taken |

There is no transition from Empty to Partial: a spot fills all at once. Only
the take from Full sets `regrow_at` (R5, rules 3 and 4).

**The valley model:**

| State | When | What happens |
|---|---|---|
| **Not loaded** | Before the session's load finishes | Nothing |
| **At home** | Session state At Home (Session & Authority) | Ticked: requests drained first (Session & Authority, R4), then `RegrowTo(clock)` at the start of each home tick; answers `CheckFootprint`, `TakeFromSpot` and `PlacementFor` |
| **Dormant** | Launching Run, In Run, Ending Run | Kept in session state, not ticked, the scene unloaded; spot state unchanged; receives no requests (Session & Authority's session check) |

A load always lands At home: a save is resumed only at home (Save & Load),
so there is no Not loaded → Dormant transition. If a later doc allows
resuming mid-run, that transition must be added here.

| From | To | Trigger |
|---|---|---|
| Not loaded | At home | The load completes (spot state from the save, layout from the build), then `RegrowTo(clock)` |
| At home | Dormant | A run launches |
| Dormant | At home | The run ends and storms are resolved (ADR-0003, Decision 6); then `RegrowTo(clock)`, then the player is placed (R3) |
| At home or Dormant | Not loaded | The session stops |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Game Data & Tuning (1) | In | `gatherable` definitions, the layout record, the `set.rebuild` and `set.onboarding` records, `tuning.home_valley`; validation | Game Data & Tuning (format); Home Valley (content) |
| Session & Authority (2) | In | Session state (At Home, Dormant), the tick, the request path for gather; construction of the valley model (its R11) | Session & Authority |
| Save & Load (7) | Both | Out: non-full spots (R8) at each save point. In: the same at load | Save & Load (document); Home Valley (its entries) |
| Player Controller (6) | Out | `PlacementFor(position, reason)` (R3), the bounds box, kill height, ground for walking (the scene's colliders, Presentation) | Home Valley (data and the choice of point); Player Controller (moves the player) |
| Gathering (10) | Out | Spot list, `TakeFromSpot`, the Already taken refusal, the `gatherable` definitions | Home Valley |
| Building (11) | Out | `CheckFootprint` and its two refusals; ground height inside the building ground | Home Valley |
| Storms (14) | Out | The storm horizon bearing (for Presentation only). Storms do not change the valley; Home Valley does not read Storms | Home Valley |
| Run Flow (22) | Out | The valley goes Dormant at launch and comes back At Home after the run ends; the player is placed at an arrival point | Run Flow raises the run's end; the Authority layer calls Home Valley |
| Ore & Item Economy (4) | Out | `gives` names `material.rock` and `material.stick`; Home Valley is half of the gathering faucet (Economy R10) | Ore & Item Economy owns the materials |
| Home HUD & Panels (15) | Out | The building ground outline, shown while placing a piece | Home Valley (data) |
| Visual Feedback & Lighting (25) | Out | The valley's lighting states and the storm horizon | Visual Feedback & Lighting |
| Menus & Settings (27) | Out | The menu view (R9); *Return to arrival point* (R3) | Menus & Settings owns the option; Home Valley the point |
| Audio (26) | Out | The valley's ambience and ground types for footsteps | Audio |
| Crafting (13) | Out | The valley's stock, against which the rebuild and onboarding sets are checked (F3, F6) | Home Valley (check and the sets' make-up); Crafting and Building (the costs) |
| Farming (31, Alpha) | Out | Seed spots (`gives` a seed item), with R4, R5 and R8 unchanged | Home Valley (spots); Farming (seeds) |

## Formulas

**Systems-designer lens applied** (`lens-systems-designer.md`, in-session):
every variable below was put at its minimum, its maximum and 0. Boundary
findings are listed under each formula and folded into the ranges. The
2026-11-29 design review (`systems-designer` agent) re-ran the boundaries and
corrected F3's definition of the rebuild, F4's ranges and example, and the
units in R5; F6 was added. Feedback loops: none. The valley's supply does not grow with
the home or with wealth, so there is no rich-get-richer loop. Cost check
(economy-designer): the valley faucet's output is worth 0 (Ore & Item Economy,
R9), so no gathering pattern can be a dominant way to get rich.

### F1. Valley stock

The `valley_stock` formula is defined as:

`stock(m) = Σ over spots s whose gatherable gives m of yield(s)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| m | id | `material.rock`, `material.stick` | constant | The material |
| spots(m) | int, `count` | 8 to 100 per material (validator range; the MVP layout's content is 24 each) | data file (layout record) | Spots whose gatherable gives m |
| yield(s) | int, `count` | 1 to 20 | data file (`gatherable` definition) | Units in a full spot |
| stock(m) | int, `count` | 8 to 2,000 | calculated | Units of m in the whole valley when every spot is full |

**Output Range:** 8 to 2,000 per material; 72 rocks and 120 sticks with the
MVP layout.
**Boundaries:** fewer than 8 spots of a material, more than 100, or a yield of
0, is refused by validation (R7), so the stock is never 0. At the maximum (100
spots × 20) the valley holds 2,000 rocks, more than six full packs; harmless,
since rock is worth 0.
**Example:** 24 rock spots × 3 = **72** rocks; 24 stick spots × 5 = **120**
sticks.

### F2. Sustained supply

The `valley_supply_per_min` formula is defined as:

`supply(m) = stock(m) × 60 / regrow_s(m)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| stock(m) | int, `count` | 8 to 2,000 | calculated (F1) | Full-valley stock |
| regrow_s(m) | float, `seconds` | 60 to 3,600 | data file (`gatherable` definition) | Play time for an emptied spot to fill |
| 60 | int | — | constant | Seconds per minute |
| supply(m) | float, units per minute | 0.13 to 2,000 | calculated | Units of m that come back per minute of play, once the valley has been picked clean |

**Output Range:** 0.13 (8 spots, 3,600 s) to 2,000 (2,000 stock, 60 s) per
minute; 7.2 rocks and 12 sticks per minute with MVP values. Walking limits
what a player actually gathers. The per-spot jitter (F5) brings spots back up
to 25% sooner, so real supply can be up to a third above this figure; F2 is
the floor of the supply, not its ceiling.
**Boundaries:** `regrow_s` = 0 would divide by zero and make a spot refill
every tick (a player could stand on one spot forever); the minimum of 60 s
prevents both. It is a reporting figure only: no rule reads it.
**Example:** 72 × 60 / 600 = **7.2** rocks per minute; 120 × 60 / 600 =
**12** sticks per minute.

### F3. Rebuild check

The `rebuild_stock_ok` formula is defined as:

`rebuild_ok(m) = stock(m) ≥ ceil(need(m) × rebuild_margin_pct / 100)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| stock(m) | int, `count` | 8 to 2,000 | calculated (F1) | Full-valley stock |
| need(m) | int, `count` | 0 to 1,000 | calculated from catalog costs (below) | Units of m needed, from nothing, to rebuild a *flattened* home: the reference shelter built again from Fallen, a workbench, a stick stash, a hammer and a basic drill (concept, Recovery from failure; Player Fantasy), read from `set.rebuild` |
| rebuild_margin | float, `multiplier` | 1.0 to 3.0 | data file (`tuning.home_valley`) | Headroom, so a few spots already taken do not break the rebuild |
| rebuild_margin_pct | int | 100 to 300 | calculated: `round(rebuild_margin × 100)`, exact at its 0.05 step | The margin as an integer, so the check runs in integers |
| rebuild_ok(m) | bool | true / false | calculated | Whether a full valley alone covers the rebuild |

**The rebuild set.** `need(m)` is the sum of the catalog costs in m of: the
six pieces of Building's *reference shelter* (1 `piece.foundation.stick`,
3 `piece.wall.stick`, 1 `piece.doorway.stick`, 1 `piece.roof.stick`: Building,
F3 example), `piece.workbench.stick` and `piece.stash.stick` (Building), and
`tool.hammer` and `tool.drill.basic`, costed by the recipes that make them,
`recipe.hammer` and `recipe.drill.basic` (Crafting). The stash is in the set
because a flattened home loses its stash, and a rebuilt home without one
cannot store a haul (decided 2026-11-29, Open Questions 15). Fallen pieces
leave the model (Building, States), so a flattened shelter is paid for again
at full cost, not repaired. With MVP costs: shelter 14 rock, 33 stick;
workbench 4, 6; stash 4, 8; hammer 2, 4; drill 4, 4; **need 28 rock, 55
stick**. Validation computes it from the catalog, so a cost change in
Building or Crafting re-runs the check.

**The sets are data** (decided 2026-11-29, Open Questions 16). The rebuild
set and F6's onboarding set are Home Valley's records `set.rebuild` and
`set.onboarding`, Game Data & Tuning kind `set` (its R2), loaded through the
catalog with the other records and restart-only like them. Each lists piece
and tool ids with a count per id (`{ id, count }`); validation sums the costs
of what the record lists (a tool through the one recipe whose output it is)
and never names a piece or tool id in code. Validation refuses a `set` record
naming an id that is not a known piece or tool, a count below 1, an id
listed twice, or a tool that no recipe, or more than one, makes. With the MVP
catalog both records list the same ids: the six shelter pieces, the
workbench, the stick stash, the hammer and the basic drill.

The margin is a `multiplier` in data (Game Data & Tuning R5 has no percent
unit), turned into the integer `rebuild_margin_pct` and the check computed in integers,
`ceil(need × margin)` = `(need × rebuild_margin_pct + 99) div 100`, so no
floating-point error can add a unit.

**Output Range:** true or false. Validation (R7) refuses a catalog for which it
is false for any material: the rebuild guarantee is a release condition, not a
report.
**Boundaries:** `need` = 0 is always true. A margin of 100% means a rebuild
needs every spot full; below 100% the check would pass a valley that cannot
cover the rebuild, so 100 is the floor. Since the stock is at most 2,000, a
need above 2,000 × 100 / `rebuild_margin_pct` fails at any layout (1,600 at
125%, 666 at 300%): Crafting and Building must price the rebuild set lower.
F3 checks a full valley; F6 covers a valley the player has just spent from.
**F6 is the stricter check:** with the MVP records the onboarding set equals
the rebuild set, so F6's reserve check needs `stock ≥ 2 × need`, which is
stricter than F3 at any margin up to 200%. F3 is kept because it states the guarantee
on its own and still binds if the onboarding set ever stops containing the
rebuild set, or the margin is raised above 200%.
**Example:** margin 125%: rock ceil(28 × 1.25) = **35** ≤ 72, stick
ceil(55 × 1.25) = ceil(68.75) = **69** ≤ 120, both **true**. With 3 sticks per
spot (stock 72) the stick check would still pass at 69, but F6 would fail.

### F4. Rebuild gathering time

The `rebuild_gather_time` formula is defined as:

`T = Σ over m of ceil(need(m) / yield(m)) × (t_pick + d_hop / v_walk) + 2 × d_home / v_walk`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| need(m) | int, `count` | 0 to 1,000 | calculated (as F3) | Units of m the rebuild needs |
| yield(m) | int, `count` | 1 to 20 | data file | Units per full spot |
| t_pick | float, `seconds` | 0.1 to 3.5 | calculated (Gathering F2: `gather_lock_s + aim_s`; 1.0 with MVP values) | Time to pick up one spot, walking excluded |
| d_hop | float, `m` | 2 to 30 | measured by validation from the layout record | Mean distance from each spot to its nearest neighbouring spot of the same material |
| d_home | float, `m` | 5 to 150 | measured by validation from the layout record | Mean distance from each rock or stick spot to the primary arrival point's player spawn |
| v_walk | float, m/s | 2 to 8 (Player Controller's `walk_speed` range; 3.8) | data file (Player Controller) | Walking speed |
| T | float, `seconds` | 0, or 1.25 to 3,850 | calculated | Time to gather the rebuild's rocks and sticks from a full valley, walking, one trip out and back |

**Output Range:** 0 when the need is 0 (no trip is made, so T is defined as 0;
otherwise the round trip alone is at least 2 × 5 / 8 = 1.25 s) to 3,850 s (F3 caps the pickups per material at
the spot count, at most 100: 200 × (3.5 + 30 / 2) + 2 × 150 / 2); about 143 s
with MVP values. Must be at most `valley_gather_time_max_s` (300 s): half of
the concept's suggested 10-minute rebuild, leaving the other half for building
and crafting, which Gathering and Crafting own (concept: "Owners: ...
Gathering and Crafting (the rebuild path and its time)"). It is a validation
warning, not a refusal, because its inputs belong to three systems and are
estimates.
**T is an optimistic lower bound.** It charges one hop per pickup but no hop
between the rock and stick groups, uses the mean nearest-neighbour distance as
if it were the route, and assumes a full valley. Gathering calls its own
`t_pick` conservative because a player can start walking during the gather
lock; F4 counts the whole lock and the whole hop, so that overlap makes the
real time shorter, while the route effects above make it longer; on balance F4
is read as a lower bound. The playtest in Acceptance Criteria (32) is the real
check.
**Boundaries:** `v_walk` ≥ 2 keeps the division safe. `yield` = 0 cannot pass
F1's validation. A pack too small to hold the rebuild in one trip would add
trips that this formula leaves out; with MVP values the rebuild picks 30 rocks
and 55 sticks (whole spots), which fill 2 + 3 = 5 of the pack's 16 slots at 20
per slot (Ore & Item Economy, F2), so it does not arise.
**Example:** need 28 rocks and 55 sticks; yields 3 and 5 → 10 + 11 = 21
pickups. t_pick 1.0, d_hop 15 m (24 spots of one material around an 81 × 60 m
ground, spread evenly), v_walk 3.8 → 1.0 + 3.947 = 4.947 s per pickup →
103.89 s. d_home 75 m (spots in a ring about 10 m outside the ground, measured
from a corner spawn) → 2 × 75 / 3.8 = 39.47 s. **T ≈ 143.4 s**, under 300 s.

### F5. Regrow time

The `spot_regrow_at` formula is defined as:

`regrow_ms(s) = regrow_s × 1000 × (100 − regrow_jitter_max_pct × u(s)) / 100`

computed in double precision throughout (written this way so no integer
division can turn the percent into 0).

`regrow_at = clock_at_first_take + floor(regrow_ms(s))`, an int64 of whole milliseconds (ADR-0003 Decision 4 and ADR-0013: clocks are int64 ms)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| clock_at_first_take | int64, `ms` | 0 to any play time | calculated (the play-time clock, ADR-0003 Decision 4) | The clock at the take that lowered the spot from Full |
| regrow_s | float, `seconds` | 60 to 3,600 | data file (`gatherable` definition) | Regrow duration |
| 1000 | int | — | constant | Milliseconds per second (Game Data & Tuning, D3) |
| regrow_jitter_max | float, `share` | 0 to 0.25 | data file (`tuning.home_valley`) | Largest shortening of one spot's regrow time |
| regrow_jitter_max_pct | int | 0 to 25 | calculated: `round(regrow_jitter_max × 100)`, exact at its 0.05 step | The jitter in whole hundredths |
| u(s) | double, share | 0 to just under 1 | calculated, fixed per spot | The spot's jitter: the 32-bit FNV-1a hash of the spot id's UTF-8 bytes, passed through murmur3's 32-bit finalizer `fmix32`, divided by 2³² |
| regrow_ms(s) | double, `ms` | over 45,000, up to 3,600,000 | calculated | The spot's regrow time |
| regrow_at | int64, `ms` | clock_at_first_take + [45,000, 3,600,000] | calculated | The clock time at which the spot fills |

**Why the finalizer.** FNV-1a alone spreads ids that differ only in their last
character over a narrow band: the last byte changes only the low bits before
one multiply by about 2²⁴, so `layout.valley.spot.rock.00` to `.09` would land within
about 0.06 of each other in u and regrow within about 9 s of each other at
600 s, making a stripped valley come back in a few bursts (re-review,
2026-11-29). `fmix32` (xor-shift 16, multiply 0x85EBCA6B, xor-shift 13,
multiply 0xC2B2AE35, xor-shift 16, all in unsigned 32-bit) mixes every input
bit into every output bit.

**Output Range:** just over 45 seconds (60 s shortened by almost 25%) to one
hour of play after the first take; just over 7.5 to 10 minutes with MVP values
(the half-open band (450,000, 600,000] ms). Jitter only ever shortens a
wait, so no spot takes longer than `regrow_s`. It is fixed per spot id, so a
reload, a second machine or a co-op guest computes the same value, and nothing
new is saved (`regrow_at` is already an absolute time). The conversion is Game
Data & Tuning's D3, in double precision, with no rounding.
**Boundaries:** the clock only moves forward (ADR-0003, Decision 8 takes the
later of save and note), so a spot never fills early. A jitter of 0% gives
every spot exactly `regrow_s`. A changed `regrow_s` in a patch does not move
an already saved `regrow_at` (Edge Cases).
**Example:** a Full stick spot first taken from at clock 1,234,500 ms with
`regrow_s` 600 and jitter off (0%): regrow_at = 1,234,500 + 600,000 =
**1,834,500 ms**. With jitter 25% and a spot whose u = 0.5: regrow_ms =
600,000 × (100 − 12.5) / 100 = 525,000, regrow_at = **1,759,500 ms**. It fills on the
first home tick at or after that clock, or on arrival home if the player was
on a run.

### F6. Reserve and first-home checks

The `valley_reserve_ok` formula is defined as:

`reserve_ok(m) = stock(m) ≥ need(m) + onboard(m)` and `onboard(m) × 100 ≤ onboarding_share_max_pct × stock(m)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| stock(m) | int, `count` | 8 to 2,000 | calculated (F1) | Full-valley stock |
| need(m) | int, `count` | 0 to 1,000 | calculated (F3) | The flattened-home rebuild set |
| onboard(m) | int, `count` | 0 to 1,000 | calculated from catalog costs | The first home the concept's onboarding builds: the reference shelter, a workbench, a hammer, a basic drill and `piece.stash.stick`, read from `set.onboarding` (F3) |
| onboarding_share_max | float, `share` | 0.3 to 1.0 | data file (`tuning.home_valley`) | The most of the valley's stock the first home may take |
| onboarding_share_max_pct | int | 30 to 100 | calculated: `round(onboarding_share_max × 100)`, exact at its 0.05 step | The share as an integer, so the check runs in integers |
| reserve_ok(m) | bool | true / false | calculated | Whether both checks pass |

**Why:** F3 assumes a full valley, but the likely disaster is a storm that
flattens a home the player has just spent the valley on. The first check
covers that case: a rebuild paid entirely from what is left in the valley
right after the first home was built, with no spot back yet, so the player
never has to wait on regrowth to rebuild a first home. The second keeps the first
session from stripping the valley, so the player meets "it always comes back"
before they meet scarcity.

**Output Range:** true or false. Validation (R7) refuses the catalog if either
check fails for rock or stick.
**Boundaries:** need and onboard both 0 always pass. A player who strips every
spot cannot be covered by any reserve: that tail is bounded by `regrow_s`
(at most 10 minutes with MVP values, less for jittered spots) and stated in
Edge Cases. A share of 100% only checks that the first home fits at all.
**Example:** onboard = shelter 14/33 + workbench 4/6 + hammer 2/4 + drill 4/4
+ stash 4/8 = **28 rock, 55 stick** (the same as the rebuild set). Reserve:
rock 28 + 28 = 56 ≤ 72; stick 55 + 55 = 110 ≤ 120: **true**. Share at 60%: rock 28 × 100 = 2,800 ≤ 60 × 72 =
4,320; stick 5,500 ≤ 60 × 120 = 7,200: **true** (39% and 46%). With 3 sticks
per spot (stock 72) the stick reserve (110 > 72) and share (76% > 60%) both
fail.

## Edge Cases

**Systems-designer lens applied** to Sections C and D as written, looking for
zero, maximum, simultaneous and degenerate cases; every case found is included.

**Taking from spots**

- **If the pack has room for fewer units than the spot holds**: Gathering asks
  for that many; the spot keeps the rest, becomes Partial and starts
  regrowing (R5, rule 3). The player sees the leftover pieces still lying
  there, and can take them any time before the spot fills.
- **If the pack has no room at all**: Gathering refuses before asking Home
  Valley (Ore & Item Economy: No room); the spot is unchanged.
- **If two take requests reach the same spot in one tick** (a double press now,
  two players in co-op later): they are handled in arrival order (Session &
  Authority, R4). The first takes what it asks for; the second gets what is
  left, or **Already taken** if nothing is.
- **If a take names a spot id the layout does not have**: Gathering refuses it
  itself as **Malformed** (its R4 step 1: a spot id is checked against the
  layout, not by Session & Authority's catalog-id check); Home Valley is not
  called.
- **If a take arrives while the player is far from the spot**: Gathering's
  range check refuses it; Home Valley does not check range.
- **If a spot fills while the player stands on it**: it fills. Gatherables
  have no collision, so a filling spot never pushes or traps the player.

**Regrowth and the clock**

- **If many spots are due at once** (after a long run, or a load after hours of
  play): `RegrowTo(clock)` fills all of them in one call, at most 48 spots in
  the MVP layout. Order does not matter: filling one spot never affects
  another.
- **If the game is paused or closed**: the clock does not move (ADR-0003,
  Decision 4), so no spot regrows. Waiting outside the game never refills the
  valley; play time does.
- **If the game crashes after a take but before the save point is written**:
  the save still has the spot as it was before the take, and the pack without
  the units; both come back together (ADR-0003, verification item 5). The
  player can take it again.
- **Loading restores the invariant** (R5). If the save holds more than one
  entry for the same spot id (an edited or corrupted save), the first is kept
  and the rest are dropped, with one log line. Each kept entry is then checked
  in this order, and each case that changes anything writes one log line:
  - a `regrow_at` that is missing, not a number, or negative: the spot is
    treated as Full;
  - a `remaining` below 0: set to 0;
  - a `remaining` at or above the spot's current `yield` (a patch lowered
    `yield`, or an edited save): the spot is Full, its `regrow_at` cleared,
    and it is dropped from the saved list at the next save;
  - a `regrow_at` more than 3,600,000 ms ahead of the clock (the top of
    `regrow_s`'s range; only possible with an edited or corrupted save): set
    to `clock + regrow_ms(spot)` (F5), so a spot can never be stuck empty for
    longer than an hour. The threshold is the range's top, not the current
    `regrow_s`, so a patch that lowers `regrow_s` never clamps a legitimate
    saved timer (next section).

**Layout changes between builds**

- **If the save names a spot id the layout no longer has**: that entry is
  dropped at load and logged. Nothing else changes.
- **If the layout has a spot the save does not mention** (a spot added in a
  patch, or any full spot): it is Full.
- **If a patch changes a gatherable's `regrow_s`**: spots already regrowing
  keep their saved `regrow_at`; only spots first taken after the patch use the new
  value. Nothing is recalculated. A lowered `regrow_s` therefore does not
  shorten timers already running: bounded by one old `regrow_s`, and
  accepted.
- **If a spot's gatherable, or the material it gives, is retired** (Game Data &
  Tuning, R14): validation refuses the layout until the spot is retired too.
  A layout never ships pointing at a retired id.
- **If a patch shrinks the building ground and existing pieces now stand
  outside it**: the pieces stay. Home Valley never removes or damages anything
  the player built; `CheckFootprint` only refuses new placements. The same
  holds for a moved arrival clearance: an existing piece inside it stays, and
  `PlacementFor` (R3) places the player at the nearest free arrival point.

**Building and the ground**

- **If a ground-touching piece's footprint lies partly inside the building
  ground**: refused, Outside building ground. Every box must be wholly inside.
- **If a piece does not touch the ground** (a wall on an upper floor, a roof):
  only the arrival clearance is checked. Whether it may reach past the building
  ground's edge is Building's rule (at most one 3 m cell); gather spots sit at
  least 5 m out (R4), so no spot is ever under an overhang.
- **If the player walls themselves in** (pieces all round them with no gap):
  they can always remove their own pieces; Building allows removal without the
  hammer (Building, R6; Open Questions, 5, answered). *Return to
  arrival point* also gets them out: every arrival point lies outside the
  building ground plus one cell (R3), so it can never be inside the walls.
- **If every arrival clearance holds a piece**: the primary arrival point is
  used and the case is logged (R3). Only a layout patch can cause it.
- **If a request is in flight when a run launches**: Session & Authority's
  session check refuses it once the session is no longer At Home; the Dormant
  valley never sees it (R5).
- **If a take and a spot's regrowth fall in the same frame**: the take is
  handled first (requests drain before ticks; R5, rule 5), so it sees the spot
  as it was: an Empty spot refuses Already taken, a Partial one gives its
  leftover; the tick's `RegrowTo` then fills it.

**Bounds**

- **If the player gets above the tree line or onto the rim** (a physics glitch,
  walking off a built roof or stairs onto the slope; there is no jump in the
  MVP: Player Controller): the invisible wall at the rim crest holds them in;
  nothing else happens.
- **If the player falls through the ground**: below the kill height they are
  placed at an arrival point (R6). Nothing is lost: there is no fall damage in
  the valley (Health & Damage is a Milestone B system; whether it applies in
  the valley is its decision).
- **If a built piece stands so high that the player can see over the rim**:
  the rim wall and the bounds box (top 10 m above the crest, R6) still hold.
  Building may cap height for this or other reasons; Home Valley does not.

**Runs and storms**

- **If a storm comes while the player is outside**: the valley does not harm
  the player and storms do not change the valley's ground or gather spots.
  What storms do to the home is Storms' and Building's.
- **If a run ends while storms passed during it**: storms resolve first
  (ADR-0003, Decision 6), then `RegrowTo(clock)`, then the player is placed.
  Spot state does not depend on storms, so the order between those two does
  not change the result; this order is fixed so tests can rely on it.

**Degenerate strategies checked**

- **Camping one spot** gives 3 to 5 units per 7.5 to 10 minutes, worth 0. Not
  worth doing.
- **Leaving spots Partial on purpose** gains nothing: a Partial spot regrows
  on the same timer as an Empty one, and a refill replaces the leftover rather
  than adding to it, so the leftover is worth taking only before `regrow_at`.
  Nor can it starve the valley: every spot that is not Full is on its way back
  (the reason for the CD-GDD-ALIGN revision).
- **Strip, then stand idle until it refills.** It works: play time at home
  regrows the valley. It is the cost of a finite valley, and the waiting the
  concept's anti-pillar names. F6 keeps it rare (a first home, then a rebuild,
  never needs it) and jitter means part of the valley is back well before the
  rest. Playtest signal: testers standing idle at home for more than 60 s
  waiting for spots. If it shows up, the fix is a faster refill when the
  valley is nearly bare, which is a new rule for the designer (Open
  Questions, 13), not a tuning change.
- **Going on a run to pass the time.** Healthy: the valley is full on return,
  which is the Player Fantasy's arrival moment. No run is ever needed to
  refill it.
- **Worst case: a storm flattens the home after the player stripped every
  spot.** No reserve covers it. The wait is at most `regrow_s` (10 minutes
  with MVP values) and shorter for jittered spots; the save is never lost.
  This is the stated tail of the guarantee, not a hole in it.
- **Reloading to refill spots** does nothing: spot state is saved at the save
  point after each take (Session & Authority, R10), and regrowth follows only
  the saved clock.

## Dependencies

### Upstream (this system depends on)

| System | Hard / soft | Interface | Status |
|---|---|---|---|
| Game Data & Tuning (1) | Hard | The `gatherable` kind and definitions, the layout record and the `set` records loaded with the catalog, `tuning.home_valley`, validation (D1), seconds to milliseconds (D3) | Designed. Its R2 names the `gatherable` owner as "Home Valley / Gathering"; this doc takes the definitions and Gathering the action |
| Session & Authority (2) | Hard | Construction of the valley model as session-level Simulation state (its R11), session states for At Home and Dormant, the tick, the request path for gathering (R4), the save point after a home action (R10) | Designed. Not in the systems index's Depends On for this row, since every Simulation system depends on it implicitly (Game Data & Tuning, Dependencies) |
| The play-time clock (ADR-0003, Decision 4) | Hard | The clock's value, passed in by the Authority layer to `RegrowTo` and `TakeFromSpot` | The clock is owned by Storms (ADR-0003, Decision 6), but Home Valley takes its value as an argument and does not depend on Storms, so no cycle |
| Ore & Item Economy (4) | Soft | Rock and stick definitions its gatherables give; their stack sizes and worth for the F3 rebuild check | Approved |
| Player Controller (6), Gathering (10), Building (11) | Soft | Values its checks read: Player Controller's speeds (its Interactions and Tuning Knobs), Gathering's `t_pick` (F4), Building's reference shelter and workbench costs (F3, F6) | Approved |
| Crafting (13) | Soft | The hammer and basic drill recipe costs, read by the F3 and F6 checks (run by validation) | Approved. Moved from Downstream 2026-11-30 (cross-GDD review C12): Crafting lists Home Valley as its dependent |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs from Home Valley | Status |
|---|---|---|---|
| Player Controller (6) | Hard | `PlacementFor` (R3), the bounds box, kill height; the scene's walkable ground | Designed; its R9 calls `PlacementFor` and lists Home Valley, matching |
| Save & Load (7) | Hard | The non-full spot entries (R8) in format version 1 | Approved; its index row lists Home Valley |
| Gathering (10) | Hard | Spots, `TakeFromSpot`, Already taken, the `gatherable` definitions | Designed; lists Home Valley, matching |
| Building (11) | Hard | `CheckFootprint` and its two refusals, ground heights | Designed; lists Home Valley, matching. Its OQ 1 (flat ground) is answered by R1's ±0.10 m; its F6 now publishes the reference shelter, workbench and stick stash (22 rock, 47 stick) that F3 sums from `set.rebuild`, and its F5 uses `H_ref` and R1's datum corner |
| Storms (14) | Soft | The storm horizon bearing, for Presentation | Designed; lists Home Valley |
| Home HUD & Panels (15) | Soft | The building ground outline while placing | Designed |
| Run Flow (22) | Soft | The valley going Dormant and back; the primary arrival point for the ship and the player's return | Designed; lists Home Valley (its R1). Must supply the ship's footprint (Open Questions, 11) |
| Visual Feedback & Lighting (25) | Soft | Lighting states and the storm horizon | Designed; lists Home Valley |
| Audio (26), Menus & Settings (27) | Soft | Ambience and ground types; the menu view and *Return to arrival point* | Designed |
| Farming (31, Alpha) | Soft | Seed spots (later-tier additions) | Designed; lists Home Valley |

Bidirectional check: Game Data & Tuning's Downstream table lists "Home Valley
(5) | Hard | `gatherable` definitions and placement tuning;
`tuning.home_valley`", which matches. Session & Authority lists "every
Simulation system", which covers this one. Ore & Item Economy lists Gathering
and Home Valley as the owners of the gathering faucet (its R10), which matches;
its Dependencies table names Gathering but not Home Valley, which is
acceptable because Home Valley reads no Economy rule beyond the material ids.
Gathering, Building, Run Flow and Farming each name Home Valley in their
Dependencies.

## Tuning Knobs

### This system's tuning set: `tuning.home_valley`

All values in Game Data & Tuning's R3 record shape. All are `provisional: true`
until the first playable; the rationale for each starting value is in the last
column.

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `rebuild_margin` | float | 1.25 | 1.0 | 3.0 | 0.05 | multiplier | restart | 1.0: the rebuild needs every spot full | Forces many spots or a cheap rebuild set; Crafting's costs get squeezed | A quarter of headroom covers a few spots already taken when disaster strikes. F3 checks it at validation, as the integer `rebuild_margin_pct` (exact at the 0.05 step) so its rounding is exact |
| `onboarding_share_max` | float | 0.6 | 0.3 | 1.0 | 0.05 | share | restart | The first home must be tiny or the valley huge | A first session can strip the valley before the player learns it comes back | The first home leaves at least 40% of each material lying in the valley (F6, checked at validation) |
| `regrow_jitter_max` | float | 0.25 | 0 | 0.25 | 0.05 | share | restart | 0: spots emptied together all return together (a bursty refill) | Above 25% the shortest regrow drops well under the designed wait, and F5's range assumes 25 at most | Enough spread that a stripped valley comes back over a few minutes, not in one moment (F5) |
| `valley_gather_time_max_s` | float | 300 | 60 | 600 | 10 | s | restart | Forces spots close together and the building ground small | Lets a rebuild drag past the concept's 10 minutes | Half of the concept's suggested 10-minute rebuild; the rest is building and crafting |
| `arrival_clearance_radius_m` | float | 10.0 | 4.0 | 20.0 | 0.5 | m | restart | The ship or its ramp pokes out of the clearance | Eats wild margin; the landing pocket must widen | Provisional: the ship's footprint plus its ramp plus 2 m, once Run Flow states the footprint (Open Questions, 11) |

Constraint: none between keys. The former `provisional_rebuild_need_rock` and
`_stick` (40 each) are gone: F3 and F6 now compute the sets from catalog costs
(design review, 2026-11-29). They never shipped, so no retirement entry is
needed.

### Knobs on definitions (Game Data & Tuning, R1)

| Definition field | Value | Range | Apply (`limits.gatherable`, Game Data & Tuning R1) | Too low | Too high | Interacts with |
|---|---|---|---|---|---|---|
| `gatherable.*.yield` | rock 3, stick 5 | 1 to 20 | `live` (a spot keeps its saved `remaining`) | Many pickups per wall; gathering feels like a chore | A few pickups fill the pack; walking to spots stops mattering | F1 stock, F3, F4 pickups, F6; Gathering's `t_pick` |
| `gatherable.*.regrow_s` | 600 | 60 to 3,600 | `live` (a saved `regrow_at` does not move, F5) | Spots refill almost at once; the valley is effectively endless and walking stops mattering | A player who rebuilds twice in an hour waits | F2 supply, F5 |

### Layout facts (authored, validated, not tuned)

These are properties of the hand-made scene, checked by validation (R7), not
values a designer changes in data: 8 to 100 spots of each material (the MVP
authors 24 of each), unique ids; building ground 3,600 to 6,000 m², at least
30 m wide, every height within ±0.10 m of its reference height, height samples
at most 1 m apart; wild margin at most 10° and no step above 0.45 m where it
meets the ground; rim crest 25 to 40 m above the floor; every spot at least
5 m outside the building ground and inside the wild margin, within 30 m of the
ground; every point of the ground's edge within 25 m of a rock spot and a
stick spot, and every point of the ground within 45 m of each; nearest rock
and stick spot each within 57 m of the primary spawn; no gatherable-size loose
props outside spots; at least two arrival points, every point of each
clearance at least 3.1 m from the outline, with no spot or tree in it, no prop
in the one-cell strip outside the outline, each
spawn inside its clearance, the secondary on another side (the outline edge
nearest a clearance's centre is its *side*; the primary, at a corner, counts
as on both edges that meet there); the primary's spawn 12 to 16 m from the
corner and its framing (R3); the kill height at least 10 m below the lowest
walkable ground; slope at least 55° above the tree line; the bounds box
enclosing the rim crest plus 5 m with no walkable surface outside the crest
above the kill height; the menu view's position and framing (R9). Changing them
means editing the scene and re-baking.

### Knobs owned elsewhere (pointed to, not duplicated)

| Knob | Owner | Used here in |
|---|---|---|
| `walk_speed` (provisional 3.8 m/s) | Player Controller | F4 |
| Pick-up time `t_pick` (1.0 s; Gathering F2) | Gathering | F4 |
| Building's piece costs and Crafting's recipe costs | Building, Crafting | F3 and F6 (the rebuild and onboarding sets) |
| `step_offset` (0.45 m), `slope_limit_deg` (45°), default field of view (70°) | Player Controller | R1, R3, R6 |
| `stack_max` of rock and stick (20) | Ore & Item Economy | Edge Cases (pack room) |
| Storm interval and strength | Storms | Not used; the storm horizon is layout data |

## Visual/Audio Requirements

**Art-director lens applied** (`lens-specialists.md`, Visual/Audio row;
art bible Sections 1 to 6 read by heading). Required for this `Gameplay`
system.

**Art bible principles that apply most directly:**

- **Principle 1, Loot owns saturation and gloss.** The valley is matte and
  low saturation everywhere: grass in Meadow Sage `#A0B286` (at or below 25%
  saturation), trunks and sticks in Stick Wood `#8C7969`, rock in the stone
  colours at or below 20% saturation. No glossy or sharp-highlighted surface
  anywhere in the valley.
- **Principle 3, Home brightens with wealth.** The valley starts as plain as it
  will ever be. No pre-placed colourful props, ever (Section 6, Valley, home:
  "Starts empty: only what the player builds").
- **Shape language (Section 3): round is world, straight is ours.** Rounded
  hills, rounded canopies on simple trunks, grass as soft clumps, round loose
  rocks, sticks as plain natural lines. No spikes anywhere in nature. Nothing
  straight-edged in the valley except what the player builds and the ship
  (Run Flow, R1).
- **Principle 2, One hue means danger.** No Threat Magenta in the valley: it has
  no threats except storms, which are a lighting state.

**Visual feedback for this system's events:**

| Event | What the player sees | Constraint |
|---|---|---|
| A spot is Full or Partial | A small pile of rocks or sticks, the same look as the valley's own rock and wood (loose pieces of that size lie nowhere else: R4), with the cream interactable rim (Section 4) when the player is in Gathering's range | The rim is the only marker: no different colour or shape (Section 6) |
| A spot is taken from | The picked pieces disappear; a Partial spot shows the pieces still left (one model per unit up to `yield`) | Gathering owns the pick-up animation and sound |
| A spot is Empty | Bare ground, with a faint flattened patch in the grass so the player can learn where spots are (part of the ground's look, not a marker: no colour, rim or icon) | Matte, no marker, no timer shown |
| A spot fills | The pieces appear with a short settle (about 0.5 s) and a soft settle sound if in view; instantly and silently if not | Never a sparkle or glow: gloss belongs to ore. The settle is how a new player first learns that spots come back |
| The valley at calm | Warm high sun (about 5000K), cool sky fill, high-key, low contrast (Section 2, Valley calm) | No day and night |
| A storm on the way | A grey cloud wall rising over the rim at the storm horizon bearing (R7), sun dimming, wind in grass and trees (Section 2) | Visual Feedback & Lighting and Storms own the effect; the layout supplies the bearing |
| A storm | Dim, flat, cool overcast; the wild valley greys while sheltered haul keeps its colour (Section 6, Reading against each other) | Grey from sky, fog and light, never a full-screen grade |
| The building ground | Not marked in the world at rest; its outline shows only while placing a piece (UI Requirements) | The open floor itself should read as "build here": flat, clear, grassy |

**Animation and style constraints:** grass and leaves sway as soft clumps in a
light breeze at calm and harder in a storm; trees do not fall or break; nothing
in the valley animates on its own beyond wind. Grass is hidden under every
ground-touching built piece, a stair flight's first cell and the ground under
stairs included, so a foundation never has grass through it (designer,
2026-12-01, ADR-0010 D6). Performance: the storm's wind
sway and rain are already flagged for a 60 fps check (art bible, Section 6);
the valley's grass density is part of the test-valley measurement the art
bible's Section 8 budgets wait for.

**Audio:** the valley's calm ambience is wind through grass and leaves, with
no birdsong or animal sound (there are no creatures in the valley). Footsteps
change with ground type: grass on the wild margin and building ground, dirt
and stone at the foot of the slopes, built floors on pieces (Audio owns the
sounds; the layout tags the ground types). A storm's sound and its warning cue
belong to Storms and Audio (art bible, Section 4, storm sound cue).

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:home-valley` to produce per-asset
> visual descriptions, dimensions, and generation prompts from this section.

## Game Feel

Required for this `Gameplay` system. The valley is walked, not operated, so its
feel targets are about space and reading, measured in the built game:

- **Arrival frames the home ground.** From the primary arrival point's player
  spawn, yaw and pitch, every point of the building ground's outline and the
  storm horizon point are in frame (R3: within ±40° horizontally, and inside
  the vertical frame at the 60° minimum), with no hill or tree in the way. The
  ship is behind the player. The first thing seen after a run is the ground
  the home stands on, and the home on it; a tall home may run off the top of
  the frame, which is the player's own doing.
- **Open floor invites building.** The building ground has no props and is
  level to ±0.10 m, so a foundation placed anywhere on it fits and looks
  level.
- **Gatherables are in reach, not underfoot.** Every gather spot is 5 to 30 m
  from the building ground's edge, every point of the edge is within 25 m of a
  rock spot and a stick spot, and the nearest rock spot and nearest stick spot
  are each within 15 s of walking (57 m at `walk_speed`) of the primary player
  spawn. Every point of the building ground is within 45 m of a spot of each
  material (R4), so one is never far, though a pile reads as a pile only from
  about 25 m (R4).
- **The world's edge feels like terrain, not a wall.** In normal play the
  player meets steep slopes and trees long before the invisible rim wall; the
  wall is a backstop the player should almost never touch.
- **Calm is the default.** At calm, nothing moves but wind; the valley is the
  low-arousal counterweight to the run (art bible, Section 2: "Earned pride,
  unhurried making").
- **Regrowth is quiet.** The player discovers spots have come back by walking
  past them or seeing one settle, never through a notification or HUD message.
  Whether a first-time player learns this unaided is a playtest check
  (Acceptance Criteria, 33).

## UI Requirements

The valley adds little UI of its own:

- **Building ground outline.** While Building's placement mode is active, the
  building ground's edge is drawn on the ground (soft cream line, art bible's
  "ours" colour), and any arrival clearance in view is drawn as a no-build
  circle.
  Home HUD & Panels draws it from the layout record; refusals use R2's two
  reasons in plain words: "Outside building ground", "Keep the landing spot
  clear".
- **Already taken.** If a take is refused because the spot emptied, Gathering
  shows "Already taken" briefly beside the crosshair, like all gather feedback
  (creative-director ruling); no other UI.
- **Return to arrival point.** A pause-menu option (Menus & Settings) that
  places the player by `PlacementFor` (R3). Shown only at home; absent from
  the pause menu during a run.
- **No spot timers, no map, no minimap** in the MVP. The valley is small enough
  to read by walking.

> 📌 **UX Flag — Home Valley**: This system has UI requirements. In Phase 4
> (Pre-Production), run `/ux-design` to create a UX spec for each screen or
> HUD element this system contributes to **before** writing epics: the
> placement overlay in `design/ux/hud.md` (with Building) and the pause menu's
> *Return to arrival point* (with Menus & Settings). Stories that reference UI
> should cite `design/ux/[screen].md`, not the GDD directly.

## Cross-References

| This doc | References | Mechanic, value or rule | Where |
|---|---|---|---|
| R2, R4, R7, F3, F6, Tuning Knobs | Game Data & Tuning | `gatherable` and `set` kind owner (R2; `set.rebuild`, `set.onboarding`), definition fields (R1), record shape (R3), retired ids (R14), validation (D1), seconds to ms (D3) | [game-data-and-tuning.md](game-data-and-tuning.md) |
| R3, R5, States, Edge Cases | Session & Authority | Request handling (R4), session check (R5), save point after a home action (R10), construction (R11), session states | [session-and-authority.md](session-and-authority.md) |
| R4, R5, F3, F4, F6, Edge Cases | Ore & Item Economy | `material.rock` and `material.stick` (R11), stack cap and room (F2, F3), faucet table (R10), rebuild guarantee (R10), worth 0 (R9) | [ore-and-item-economy.md](ore-and-item-economy.md) |
| R2, R5, R8, States | ADR-0003 | Session-level home model (Decision 1), the play-time clock (Decision 4), `AdvanceTo` and the run-end order (Decision 6), the play-time note (Decision 8), format version 1 and gather points (Decision 14) | [adr-0003-home-and-storm-persistence.md](../../docs/architecture/adr-0003-home-and-storm-persistence.md) |
| R2, R7 | ADR-0001 | Rules in plain C#, host-authoritative | [adr-0001-network-model.md](../../docs/architecture/adr-0001-network-model.md) |
| Overview, Player Fantasy, F3, F4 | Game concept | Pillars 2, 3 and 5; Recovery from failure (rocks and sticks always come back; rebuild in 10 minutes or less); Long-Term Progression | [game-concept.md](game-concept.md) |
| R1, R9, R10, Visual/Audio | Art bible | Sections 2 (valley rows, menus), 3 (shape), 4 (palette), 5 (no creatures), 6 (environment, prop density, the open ship question) | [art-bible.md](../art/art-bible.md) |
| Interactions | Input | Interact (E) is the gather action Gathering binds | [input.md](input.md) |
| R1, R2, F3, F6, Edge Cases | Building | World-aligned 3 m lattice (R2), piece costs and the reference shelter (R3, F3), removal without the hammer (R6), foundation ground fit (F5), Fallen pieces (States) | [building.md](building.md) |
| F3, F6 | Crafting | `recipe.hammer`, `recipe.drill.basic` costs | [crafting.md](crafting.md) |
| R3, R6, F4 | Player Controller | Stuck and out-of-bounds placement (R9), `walk_speed`, `step_offset`, slope limit, field of view | [player-controller.md](player-controller.md) |
| R3, R5, F4 | Run Flow, Gathering | The ship on the primary arrival point (Run Flow R1); `TakeFromSpot` request size and `t_pick` (Gathering F1, F2) | [run-flow.md](run-flow.md), [gathering.md](gathering.md) |
| Later-tier additions | Farming | Seed spots (R2), seed items (R3) | [farming.md](farming.md) |

## Acceptance Criteria

**QA-lead lens applied** (`lens-qa-lead.md`, in-session at authoring; then the
`qa-lead` agent in the 2026-11-29 design review, whose findings rewrote this
section). Coverage: every core rule R1 to R9, every formula F1 to F6 and every
Edge Case group has at least one criterion; R10 (what the valley lacks) is a
layout walkthrough sign-off (AC 4), since no data check can see water or
caves. Story types are the studio's (`coding-standards.md`): **Logic** needs an
automated EditMode test; **Integration** an integration test or a documented
playtest; **Visual/Feel** a retained screenshot in `production/qa/evidence/`
plus lead sign-off; **UI** a retained screenshot of each screen touched;
**Config/Data** a smoke or CI check. Unless a criterion says otherwise, tests
use `regrow_jitter_max` 0 so regrow times are exact, and take every tuning
value from the tuning set, never a literal.

**Layout validation (R1 to R7, F3, F6)**

1. **GIVEN** a valid fixture layout record and a fixture catalog whose rebuild
   and onboarding needs are 0 (so F3 and F6 cannot mask another rule),
   **WHEN** validation runs, **THEN** it accepts them. **AND** each of the
   following fixtures, changed in one way only, is refused with a message
   naming the rule and the offending id or field (one parameterised test per
   group):
   - *1a, ground (R1):* area 3,599 m² and 6,001 m²; a ground height 0.11 m off
     the reference height; a part of the ground narrower than 30 m; height
     samples 1.1 m apart; a wild-margin slope sample of 11°; a 0.46 m step
     where the margin meets the ground; a rim crest 24 m or 41 m above the
     floor; a slope sample of 54° above the tree line.
   - *1b, spots (R4):* 7 rock spots and 101 stick spots (8 and 100 accepted);
     a duplicate spot id; a spot 4.9 m outside the ground (5.0 m accepted); a
     spot 30.1 m out; an edge point more than 25 m from any rock spot; an edge
     point more than 25 m from any stick spot; a ground point more than 45 m
     from any rock spot; the nearest stick spot 58 m from the primary spawn.
   - *1c, arrivals (R3):* one arrival point; a clearance point 3.0 m from the
     outline (3.1 m accepted); a spot inside a clearance; a tree inside a
     clearance; a spawn outside its clearance; the secondary on the primary's
     side; the primary spawn 11.9 m or 16.1 m from the corner; an outline
     point 40.1° from the primary yaw (40.0° accepted); a pitch of −13°.
   - *1d, bounds (R6):* kill height 9.9 m below the lowest walkable ground; a
     bounds box less than the rim crest plus 5 m on one side; a walkable
     sample outside the crest inside the box above the kill height.
   - *1e, menu view (R9):* a missing menu view; a menu camera 14 m or 26 m
     above the floor; a menu camera 29° of bearing from the primary spawn.
   - *1f, references (R7):* a missing storm bearing or storm horizon point; a
     spot whose gatherable or `gives` is retired; a `gives` naming an id that
     is not a holdable. *(Logic)*
2. **GIVEN** a test catalog with `gatherable.rock.yield` 0 or 21, or
   `regrow_s` 59 or 3,601, **WHEN** validation runs, **THEN** it refuses the
   definition naming the field and its range; yield 1 and 20 and `regrow_s` 60
   and 3,600 are accepted. *(Logic)*
3. **GIVEN** the shipped layout record and catalog, **WHEN** validation runs in
   CI, **THEN** it passes with no errors and prints the measured area, the
   flatness, the spot counts, `d_hop`, `d_home` and F3 to F6's results, with
   F3's need and F6's onboarding set both at 28 rock and 55 stick for the
   MVP catalog; **AND** rays from the primary spawn's eye and
   from the menu camera to a 5 m grid of building-ground samples hit no
   terrain or tree collider in the baked scene, and none from the menu camera
   hits the ship (R3, R9).
   *(Config/Data; cannot pass until the valley is baked, and does not block
   the validator's Logic story)*
4. **GIVEN** a build of the valley, **WHEN** the level designer walks it
   against a checklist (no water, caves, creatures, pre-placed structures,
   choppable trees or changeable terrain; no trees, rocks or other props on
   the building ground; no gatherable-size loose rocks or sticks outside
   spots; the spot coverage AC 3 printed matches what is seen on the ground),
   **THEN** every item is ticked, the signed checklist and one screenshot
   from each of the building ground's four edges are kept in
   `production/qa/evidence/`. *(Visual/Feel, level-designer sign-off)*

**Building ground and arrival (R2, R3)**

5. **GIVEN** a ground-touching footprint of boxes wholly inside the building
   ground, **WHEN** `CheckFootprint` is called, **THEN** it returns Ok; **AND
   GIVEN** a box with one corner exactly on the outline, **THEN** Ok; **AND
   GIVEN** one box 0.1 m past the edge, **THEN** Outside building ground.
   *(Logic)*
6. **GIVEN** a footprint that does not touch the ground, outside the building
   ground, **WHEN** `CheckFootprint` is called, **THEN** it returns Ok if it is
   clear of every clearance; **AND GIVEN** a box reaching 0.01 m into a
   clearance at any height up to the bounds' top, **THEN** Keep the landing
   spot clear (R2); **AND GIVEN** a box exactly touching the cylinder, **THEN** Ok.
   *(Logic)*
7. **GIVEN** criteria 5 and 6's footprints and only a layout-record fixture
   (no scene), **WHEN** `CheckFootprint` runs in EditMode, **THEN** the results
   match; **AND** the assembly holding `CheckFootprint`, `TakeFromSpot`,
   `RegrowTo` and `PlacementFor` references no `UnityEngine` assembly.
   *(Logic)*
8. **GIVEN** a fixture layout with a primary and a secondary arrival point,
   **WHEN** `PlacementFor` is called with Profile start, Load and Run end,
   **THEN** each returns the primary's player spawn and facing; **WHEN** called
   with Out of bounds, Stuck and Return to arrival point from a position
   nearer the secondary, **THEN** each returns the secondary's; **AND GIVEN**
   the secondary's clearance holds a piece, **THEN** Return to arrival point
   from there returns the primary; **AND GIVEN** only the primary's clearance
   holds a piece, **THEN** Run end returns the secondary; **AND GIVEN** both
   hold pieces, **THEN** the primary, with one log line naming the case.
   *(Logic)*
9. **GIVEN** a new profile, a save loaded at home, a run ended by extraction
   and a run ended by death, **WHEN** the home is shown, **THEN** in each case
   the player stands at the primary's player spawn with its facing, the ship
   behind them. *(Integration)*

**Gather spots and regrowth (R4, R5, F5)**

10. **GIVEN** a Full rock spot (`remaining` 3), **WHEN**
    `TakeFromSpot(spot, 3, 1,234,500)` runs, **THEN** it returns 3, the spot is Empty and
    `regrow_at` = 1,834,500 ms. *(Logic)*
11. **GIVEN** a Full rock spot, **WHEN** `TakeFromSpot(spot, 2, 1,000,000)`
    runs, **THEN** it returns 2 and the spot is Partial with
    `remaining` 1 and `regrow_at` 1,600,000 ms; **AND WHEN** the last rock is
    taken at 1,300,000 ms, **THEN** `regrow_at` stays 1,600,000 ms; **AND
    WHEN** `RegrowTo` runs at 1,600,000 ms, **THEN** the spot is Full with 3
    and no `regrow_at`. *(Logic)*
12. **GIVEN** an Empty spot, **WHEN** `TakeFromSpot` runs, **THEN** it is
    refused with Already taken and nothing changes; **AND GIVEN** a Full spot,
    **WHEN** `TakeFromSpot` runs with `n` 0 or −1, **THEN** it returns 0, the
    spot is unchanged and one fault is logged; **AND GIVEN** an Empty spot and
    `n` 0, **THEN** it returns 0 with the fault logged, not Already taken (the
    fault is checked first). *(Logic)*
13. **GIVEN** an Empty spot with `regrow_at` 1,834,500 ms, **WHEN** `RegrowTo`
    runs at 1,834,499 ms, **THEN** it stays Empty; **WHEN** it runs at
    1,834,500 ms, **THEN** it is Full with `remaining` 3 and no `regrow_at`.
    *(Logic)*
14. **GIVEN** two take requests for the same Full rock spot (yield 3) in one
    tick, asking for 2 and then 2, **WHEN** the tick runs, **THEN** the first
    gets 2, the second gets 1, and the spot is Empty; **AND GIVEN** an Empty
    spot whose `regrow_at` equals this tick's clock and a take request drained
    before that tick, **THEN** the take is refused Already taken and the spot
    is Full after the tick (requests drain before ticks).
    *(Logic)*
15. **GIVEN** `regrow_jitter_max` 0.25, `regrow_s` 600 and a fixture layout
    whose 48 spot ids follow the MVP pattern (`layout.valley.spot.rock.00` to `.23`,
    `layout.valley.spot.stick.00` to `.23`), **WHEN** each spot's `regrow_ms` is
    computed in two separate process launches, **THEN** both give identical
    values; every value lies in (450,000, 600,000] ms; at least 30 of the 48
    values are distinct to the millisecond; the largest minus the smallest is
    at least 100,000 ms; and for three fixture ids the value equals
    600,000 × (100 − 25 × h / 2³²) / 100, with h the FNV-1a-then-`fmix32`
    value precomputed in the test; **AND GIVEN** u injected as 0.5, **THEN**
    `regrow_ms` is exactly 525,000; **AND GIVEN** u injected as 0 or pct 0,
    **THEN** exactly 600,000. *(Logic)*
16. **GIVEN** a pack of 15 full slots and one slot holding 4 of 20 sticks,
    and a Full stick spot (yield 5) at clock C, **WHEN** the player gathers it,
    **THEN** the pack's slot holds 9, the spot shows no sticks and is Empty
    with `regrow_at` = C + 600,000, and the save written at the following save
    point holds that entry; **AND GIVEN** the slot held 19, **THEN** the pack
    gains 1, the spot shows 4 sticks and is Partial. *(Integration: Gathering,
    Pack, Session & Authority)*
17. **GIVEN** a run from clock 1,000,000 to 2,000,000 ms, 10 Empty spots due
    between them and 2 due at 2,000,001 ms, and a storm due during the run,
    **WHEN** the run ends, **THEN** before the first home frame the 10 spots
    are Full and the 2 still Empty, and the recorded call order is storm
    resolution, then `RegrowTo(2,000,000)`, then `PlacementFor(Run end)`.
    *(Integration)*
18. **GIVEN** Empty spots with `regrow_at` = clock + 1 ms, a paused session and
    an injected wall clock, **WHEN** the wall clock advances 1,200,000 ms and
    10 ticks run, **THEN** the play-time clock is unchanged and no spot fills.
    *(Logic; the clock's own pause test belongs to ADR-0003)*
19. **GIVEN** a session At home with a gather request queued, **WHEN** a run
    launches before the request is handled, **THEN** the request is refused by
    the session check and no spot changes. *(Integration, with Session &
    Authority, whose session check gives the refusal)*

**Saving and loading (R8, Edge Cases)**

20. **GIVEN** a valley with 3 Empty spots, 1 Partial and 44 Full, **WHEN** a
    save point is written, **THEN** the save holds exactly 4 spot entries (id,
    `remaining` and `regrow_at`), none for Full spots and no player position
    field; **AND WHEN** it is loaded, **THEN** all 48 spots are in the same
    state. *(Logic)*
21. **GIVEN** clock 1,000,000 ms, `regrow_s` 600, and a save holding, each for
    a different spot unless stated: (a) an unknown spot id; (b) `remaining`
    above its `yield`; (c) `remaining` equal to its `yield` and a `regrow_at`;
    (d) `remaining` −1 with `regrow_at` 1,300,000; (e) a not-Full spot with no
    `regrow_at`; (f) `regrow_at` NaN; (g) `regrow_at` −5; (h) `regrow_at`
    4,700,000; (i) `regrow_at` 4,600,000; (j) two entries for one spot id,
    `remaining` 1 then 2, both with `regrow_at` 1,300,000; (k) `remaining` 1
    with `regrow_at` 900,000 (already due), **WHEN** it is loaded, **THEN**:
    (a) is dropped; (b) and (c) are Full with no `regrow_at`; (d) has
    `remaining` 0 and keeps 1,300,000; (e), (f) and (g) are Full; (h) has
    `regrow_at` 1,600,000; (i) keeps 4,600,000; (j) keeps the first entry
    (`remaining` 1) and drops the second; (k) is Full after the load's
    `RegrowTo`; each change writes one log line; and the next save holds no
    entry for the Full ones. *(Logic)*
22. **GIVEN** a take at home, **WHEN** the process is killed before the save
    point's write completes and the game is restarted, **THEN** either both the
    spot change and the pack gain are present, or neither is. *(Integration,
    with ADR-0003 verification item 5)*
23. **GIVEN** a save made at home and a test save writer that records save
    points without writing them, **WHEN** the player takes from 3 spots and
    the session is reloaded from the save on disk, **THEN** the 3 spots and
    the pack are as they were in that save; **AND GIVEN** the real save
    writer, **WHEN** they take from 3 spots (a save point follows each take:
    Session & Authority, R10) and reload, **THEN** the spots stay taken and
    the pack holds the units. *(Integration)*

**Bounds, menu and arrival framing (R6, R9, R3)**

24. **GIVEN** the player at home, **WHEN** their position falls below the kill
    height, or leaves the bounds box, or they choose *Return to arrival point*
    from the pause menu, **THEN** within one frame they stand at the player
    spawn `PlacementFor` returns, and the pack, stash and session state equal
    their values before. *(Integration)*
24b. **GIVEN** the pause menu, **WHEN** it is opened at home and during a run,
    **THEN** a retained screenshot at home shows *Return to arrival point* and
    one during a run does not. *(UI)*
25. **GIVEN** the layout record and a pure-math pinhole camera (no Unity
    camera) at the primary spawn's eye with its yaw and pitch, **WHEN** the
    outline points and the storm horizon point are projected at 16:9 with
    vertical fields of view 60°, 70° and 90°, and at 4:3 with 70°, **THEN**
    every point lands inside the viewport, and every outline point lies above
    the bottom 5° of the frame. *(Logic; the occlusion rays are AC 3's)* **AND**
    retained screenshots from the spawn at 70°, 16:9, with an empty valley and
    with the reference shelter (Building F3) built at the far corner, show the
    whole ground outline and the shelter in frame and the ship out of frame.
    *(Visual/Feel)*
26. **GIVEN** the layout record and a pure-math camera at the menu view with
    its 60° vertical field of view, **WHEN** the outline points, the storm
    horizon point and the ship's bounding box corners are projected at 16:9
    and 4:3, **THEN** every outline point and the storm point land inside the
    viewport, the ship's box lands inside it and wholly outside the front
    (lowest) third, and the camera is 15 to 25 m above the floor, pitched 10°
    to 15° down, at least 30° of bearing from the primary spawn. *(Logic)*
    **AND GIVEN** the title screen with a loaded profile, a damaged test home
    and a storm on the way, and the pause and settings screens at home,
    **WHEN** each is shown, **THEN** retained screenshots show the valley from
    the menu view with the damage and the cloud wall visible, and a piece
    removed while the pause screen is open disappears from it; **AND GIVEN**
    no profile, **THEN** the title screen shows the empty valley. *(UI)*
27. **GIVEN** a debug log of rim-wall contacts and 20 points around the rim
    foot, one every 18° of bearing from the valley's centre, **WHEN** a tester
    tries to walk out at each, and once more from the roof of a test home
    stacked as high as Building allows (four storeys if it sets no cap) at the
    building ground's edge nearest the rim,
    **THEN** they never leave the valley and the log shows
    rim-wall contact at no more than 2 of the 21 tries. *(Integration,
    documented playtest)*

**Formulas (F1 to F4, F6)**

28. **GIVEN** the MVP layout and definitions, **WHEN** F1 and F2 are computed,
    **THEN** stock is 72 rocks and 120 sticks and supply is 7.2 and 12 per
    minute. *(Logic)*
29. **GIVEN** fixture needs (not the catalog) and margin 125%, **WHEN** F3 runs,
    **THEN** rock need 57 against stock 72 passes (72 ≤ 72), need 58 fails
    (73 > 72) and validation refuses the catalog naming `material.rock` and
    F3 (F6 not run, or its onboarding need set to 0, so it cannot mask F3),
    and need 0 passes; **AND GIVEN** a fixture catalog costed like the MVP
    catalog, **THEN** need is 28 rock and 55 stick, `piece.stash.stick`
    included, and both pass (35 ≤ 72, 69 ≤ 120). *(Logic)*
30. **GIVEN** a fixture catalog costed like the MVP catalog, **WHEN** F6 runs,
    **THEN** onboard is 28 rock and 55 stick and both checks pass; **AND
    GIVEN** stick yield 3, **THEN** the stick reserve (110 > 72) and share
    checks both fail and validation names them; **AND GIVEN** fixture needs with rock
    need + onboard = 72 against stock 72, **THEN** the reserve passes, and
    with 73 it fails; **AND GIVEN** onboard 43 against stock 72 at 60%,
    **THEN** the share passes (4,300 ≤ 4,320), and with 44 it fails
    (4,400 > 4,320). *(Logic)*
31. **GIVEN** needs 28 and 55, yields 3 and 5, `t_pick` 1.0, `d_hop` 15,
    `d_home` 75, `walk_speed` 3.8, **WHEN** F4 runs, **THEN** T = 143.4 s ± 0.1
    and no warning; **AND GIVEN** need 0 for both, **THEN** T = 0; **AND GIVEN** fixture needs 40 and 40, yields 3 and 3,
    `t_pick` 3.0, `d_hop` 30, `d_home` 30, **THEN** T = 320.8 s ± 0.1 and
    validation raises a warning (not a refusal) naming F4. *(Logic)*
32. **GIVEN** an empty pack, an empty stash, no tools and no home, at a full
    valley, starting at the primary player spawn, **WHEN** a tester gathers
    the rebuild set's 28 rocks and 55 sticks, **THEN** it takes at most 300 s of
    play, timed. *(Integration, documented playtest)*
33. **GIVEN** three first-time testers who each play at least 15 minutes at
    home with no instructions about regrowth, recorded with timestamps, and in
    which at least one spot refills in view, **WHEN** each is asked
    afterwards the open question "what happens to a spot after you take from
    it?", **THEN** at least two describe it coming back, and the recordings
    show no idle period at home over 60 s spent waiting for spots.
    *(Integration, documented playtest; **advisory**: it is design validation
    that feeds Open Questions 13, not a gate on any story's Done)*

**Visual (Visual/Audio)**

34. **GIVEN** a Full, a Partial and an Empty spot of each material, **WHEN**
    screenshots are taken at calm from 2 m (inside Gathering's 2.5 m range)
    and from 25 m, **THEN** each spot shows exactly `remaining` pieces, the
    cream rim shows only at 2 m, a full spot reads as a pile at 25 m, and the
    Empty spot shows bare ground with only the flattened patch.
    *(Visual/Feel)*
35. **GIVEN** the valley's terrain, grass, leaf, trunk, stick and rock
    materials, **WHEN** their albedo colours are read, **THEN** grass and
    leaves are at or below 25% HSV saturation, rock at or below 20%, and none
    is within CIEDE2000 ΔE 10 of Threat Magenta (art bible, Section 4)
    *(Config/Data)*;
    **AND** a calm screenshot with no home built is kept as supporting
    evidence. *(Visual/Feel)*
36. **GIVEN** a spot filling in view, **WHEN** it is recorded at 60 fps,
    **THEN** the pieces settle over 0.4 to 0.6 s with the spot-settle sound
    event (Audio names the asset) and no glow, and no HUD message appears; a
    spot filling while the player stands on it neither moves the player
    capsule nor blocks it. *(Visual/Feel)*

**Remaining rules (R1, Edge Cases)**

37. **GIVEN** a fixture height grid with samples 1 m apart and a fixture
    datum corner, **WHEN** the ground height is asked at a point between four
    samples, **THEN** it equals their bilinear interpolation, and at a sample
    it equals the sample; **AND** the lattice origin `CheckFootprint` and
    Building use is the stored datum corner (the minimum-x, minimum-z corner
    of the ground's bounding rectangle). *(Logic)*
38. **GIVEN** a home with a piece 2 m inside the building ground's edge,
    **WHEN** the layout is replaced by one whose outline no longer contains
    that piece and the save is loaded, **THEN** the piece is still there and
    undamaged, and a new placement at the same spot is refused Outside
    building ground. *(Integration, with Building, which owns the pieces)*
39. **GIVEN** a fixture catalog whose `set.rebuild` lists one extra
    `piece.wall.stick` beyond the MVP record, **WHEN** validation runs,
    **THEN** F3's need rises by exactly that wall's cost with no validator
    code changed (the sets are read from the records, F3); **AND GIVEN** a
    `set` record naming an unknown id, a count of 0, an id listed twice, or
    a tool no recipe makes, **THEN** validation refuses the record naming
    it; **AND GIVEN** the shipped records, **THEN** `set.rebuild` and
    `set.onboarding` each list the six shelter pieces,
    `piece.workbench.stick`, `piece.stash.stick`, `tool.hammer` and
    `tool.drill.basic`. *(Logic)*

**Performance (Integration, performance test; pending):** in a player build
on the reference machine (ADR-0007), the median of 1,000 calls after warm-up is under 0.05 ms
for `RegrowTo` with all 48 spots due, and for `CheckFootprint` with 8 boxes
against the shipped outline. It stays pending (advisory) until first measured on the reference machine (ADR-0007),
with the harness chosen against the installed Unity 6.3 docs
(the Performance Testing package is not in `docs/engine-reference/`).
The valley's render cost (grass, trees, storm weather) is set by the art
bible's Section 8 budgets after the test-valley measurement, not here.

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | **Answered by Run Flow (2026-11-28):** the ship stands on the primary arrival clearance and opens the launch prompt (Run Flow R1). Flagged for the designer's review at the first playable. | Run Flow | Done |
| 2 | Gather spot state is now part of save format version 1 (R8). ADR-0003's out-of-scope note ("whether gathered rocks and sticks come back, and so whether the valley's gather points are saved") is answered: yes, keyed by stable spot id. ADR-0003 or the Save & Load doc should record it. | Save & Load (7); technical-director | Before format version 1 is frozen at the first save story |
| 3 | **Answered (2026-11-29):** the systems index's Depends On for Player Controller (6), Save & Load (7) and Run Flow (22) now list Home Valley. | `/map-systems` (producer) | Done |
| 4 | How is the layout record (R7) baked from the scene and stored: building ground outline, height grid, spots, arrival points, bounds? Its format must let the host decide placement with no scene loaded. → ADR (could fold into ADR-0004, the data ADR due before the first data story). | technical-director, lead-programmer | Before the first Home Valley story |
| 5 | **Answered by Building (its R6):** removal needs no hammer, so a player who lost the hammer and walled themselves in is not trapped (Edge Cases). | Building (11) | Done |
| 6 | **Answered (2026-11-29):** F3 computes the rebuild set from catalog costs: the reference shelter rebuilt from Fallen, a workbench, a hammer and a basic drill (24 rock, 47 stick; 28 rock, 55 stick with the stash since Open Questions 15). Building's F6 now publishes the shelter and workbench (18 rock, 39 stick) with no repair term, and Crafting's F2 the hammer and drill (6 rock, 8 stick), matching. | Building (11); Crafting (13) | Done |
| 7 | Is 3,600 to 6,000 m² of level building ground right for a 2,000-piece home (ADR-0003's test size) and for the art bible's budgets? To be checked in the test valley. | level-designer, technical-artist | Test-valley measurement, early Milestone A |
| 8 | NOT SOURCEABLE — Unity Terrain in 6.3 LTS (heightmaps, tree and detail placement, grass wind, how they cost at 60 fps) is not covered by `docs/engine-reference/unity/modules/`. Whether the valley uses Unity Terrain or authored meshes is open until checked against Unity's docs for the installed version. | unity-specialist, technical-artist | Before the first valley art story |
| 9 | Does the valley's ambience stay without birdsong (no creatures in the valley, art bible Section 5)? A calm valley with no life sound may feel empty. | audio-director, designer | First playable |
| 10 | Are 24 + 24 spots, yields 3 and 5, 10-minute regrowth with 25% jitter right? They are sized from F3, F4 and F6 against catalog costs, not played. | Designer | First playable |
| 11 | The primary clearance is sized from the ship: Run Flow must state the ship's footprint and ramp length, and `arrival_clearance_radius_m` (provisional 10 m) is then set to footprint + ramp + 2 m. | Run Flow (22) | Before the first valley layout story |
| 12 | **Answered (2026-11-29):** Farming now puts root spots along the meadow edges; the valley stays without water. | Farming (31), level-designer | Done |
| 13 | If testers strip the valley and then wait (AC 33's idle signal), add faster regrowth while the valley is nearly bare? That is a new rule (scope), deferred and not designed here. **Decided 2026-11-29 by the designer: not now. AC 33's idle signal stays the playtest signal to watch.** | Designer | Done |
| 14 | **Answered (2026-11-29):** Player Controller R9 calls `PlacementFor(position, reason)` (R3) and takes the bounds box from R6. | Player Controller (6) | Done |
| 15 | Should the rebuild set (F3) include `piece.stash.stick`? A flattened home loses its stash, and a rebuilt home without one cannot store a haul. Adding it makes need 28 rock, 55 stick; every check still passes with MVP values (F3 at 125%: 35 ≤ 72, 69 ≤ 120; F6: 56 ≤ 72, 110 ≤ 120; F4 about 143 s with d_home 75 m). **Decided 2026-11-29 by the designer: yes. Need 28 rock, 55 stick (F3, F6), F4 ≈ 143.4 s, AC 3 and 29 to 32, Building F6, Crafting F2 and the registry updated.** | Designer; then Building (11), Crafting (13), registry | Done |
| 16 | The rebuild and onboarding sets are named in docs (Building F6, F3, F6 here), so a validator would hardcode the shelter's six piece ids. They should be data: `{id, count}` lists in `tuning.home_valley` or Building's data, which validation sums. Needs Building and Game Data & Tuning to agree the home. **Decided 2026-11-29 by the designer: `set` records `set.rebuild` and `set.onboarding`, owned by Home Valley, listing piece and tool ids with counts, loaded through Game Data & Tuning's catalog (kind `set`, its R2); validators read them (F3, R7, AC 39). Building and Crafting point to them.** | Building (11), Game Data & Tuning (1) | Done |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

Taken under the designer's standing approval ("assume that i will agree with
everything you ask"), each the recommended option, each logged. The designer
reviews them at the first playable.

1. Overview framed as both the place and its data (Gameplay category).
2. Player Fantasy: "Home ground", with "It always comes back" as its floor.
3. **Rocks and sticks regrow per spot, after a set play time, saved per spot**
   (not endless, not refilled by storms). *Major: it sets the gathering
   faucet's shape.*
4. Gather spots only off the building ground, so the player can never cover
   them.
5. A partly taken spot regrows on the same timer, started by the first take
   from Full (revised after CD-GDD-ALIGN; the first draft said it did not
   regrow).
6. Where runs launch was left open here; Run Flow (2026-11-28) put the ship on the primary arrival clearance; the design review (2026-11-29) moved that clearance into a landing pocket outside the building ground.
7. Trees cannot be cut; sticks are fallen sticks.
8. 24 rock and 24 stick spots, yield 3, regrowth 600 s of play (stick yield raised to 5 by the design review).
9. Spot state goes into save format version 1 (avoids ADR-0003's accepted
   later migration).
10. The F3 stock check refuses a catalog; the F4 time check only warns.
11. The valley's share of the 10-minute rebuild is 300 s of gathering.
12. Arrival clearance radius 4 m; at least two arrival points; first free one
    is used (revised by the design review: see below).
13. *Return to arrival point* in the pause menu, and the kill height, as the
    way out of a stuck or out-of-bounds position.
14. No water, caves, day and night, creatures or choppable trees in the MVP
    valley (R10).

### Decisions taken in the design review revision (2026-11-29, autonomous mode)

Each the reviewers' recommended option under the designer's standing
approval; the full findings are in `reviews/home-valley-review-log.md`. The
designer reviews them at the first playable.

15. The building ground is level to ±0.10 m (was: slope up to 8°), so
    Building F5's foundations fit anywhere.
16. The rebuild guarantee covers a *flattened* home rebuilt (24 rock, 47
    stick), computed from catalog costs; the provisional 40/40 knobs are gone.
17. A reserve check (F6): the valley holds a rebuild plus a just-built first
    home, and the first home takes at most 60% of either material.
18. Stick yield 3 → 5, so F6 passes.
19. Per-spot regrow jitter, 0 to 25% shorter, fixed by the spot id.
20. Spots at least 5 m from the building ground (was 1 m); edge coverage
    within 25 m; loose rocks and sticks only at spots.
21. The primary arrival point is a landing pocket outside the building ground
    at a corner, with a player spawn at the ship's ramp and ±40° framing;
    clearance radius provisional 10 m pending the ship's size.
22. `PlacementFor(position, reason)` decides every placement.
23. The load clamp uses the range top (3,600 s), so a patch lowering
    `regrow_s` never clamps a legitimate timer.
24. `RegrowTo` runs at the start of each tick, after that frame's request
    drain (revised 2026-11-29 to match Session & Authority R4); `TakeFromSpot` with `n` < 1 is a
    logged no-op.
25. Not taken: arrival facing turned toward the home (rejected for the MVP:
    untestable at fixed values, fights the storm framing); faster regrowth when
    the valley is bare (a new rule: Open Questions, 13).
26. **Decided by the designer (2026-11-29):** no faster regrowth when the
    valley is stripped bare, for now; AC 33's idle signal is still watched
    in playtests (Open Questions, 13).

### Decisions taken in the re-review revision (2026-11-29, autonomous mode)

Each the creative director's endorsed fix under the designer's standing
approval; findings in `reviews/home-valley-review-log.md`.

27. The primary spawn moves to 12 to 16 m from the corner on a 1 to 2 m rise;
    its yaw faces the middle of the outline-plus-storm-point span (computed at
    bake), with a pitch of 0° to −12° and a vertical framing check. Framing is
    guaranteed at 16:9 for every allowed field of view and at 4:3 for the
    default. The arrival promises the ground's outline in frame, not every
    home.
28. "Building ground plus one 3 m cell" is every point at least 3 m from the
    outline (rounded corners).
29. The menu view has a fixed 60° field of view and sits at least 30° of
    bearing from the primary spawn, so the ship never hides the near corner;
    trees are kept out of its view.
30. Jitter's hash gains murmur3's `fmix32` finalizer, so spots with
    neighbouring ids no longer regrow in clusters; F5 is written so no
    integer division can drop the percent.
31. `TakeFromSpot` takes the clock (`TakeFromSpot(spotId, n, clockMs)`); the
    `n` < 1 fault is checked before Already taken.
32. The spot-count rule is 8 to 100 per material; 24 is the authored MVP
    count. Every ground point is within 45 m of a spot of each material.
33. Duplicate spot entries in a save: the first is kept.
34. No walkable land beyond the rim crest inside the bounds box.
35. Not taken, left to the designer: adding the stash to the rebuild set
    (Open Questions, 15); moving the rebuild and onboarding sets into data
    (Open Questions, 16). Both decided by the designer below.

### Decisions by the designer (2026-11-29, re-review round 2)

36. **`piece.stash.stick` joins the rebuild set**: need 28 rock, 55 stick;
    F4 about 143.4 s with MVP values (F3, F4, F6; Open Questions, 15).
37. **The rebuild and onboarding sets are data**: `set.rebuild` and
    `set.onboarding`, Game Data & Tuning kind `set`, owned here; validators
    read them, never hardcoded ids (F3, R7; Open Questions, 16).
