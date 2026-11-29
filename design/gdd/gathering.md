# Gathering

> **Status**: In Review (design review 2026-11-29: NEEDS REVISION; revisions applied, awaiting re-review)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-29 (design review revision; later-tier additions requested by Farming)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 3 (Bright world, real stakes: a loss never ends a save), Pillar 5 (Home is the scoreboard)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 3's "never ends a save" is served by rules: gathering needs no tool, is blocked only by a full pack, and keeps the rebuild inside Home Valley's 300 s gathering budget (R1, R8, R9, F2, criterion 20). Pillar 5 by the home being built from units the player carried by hand, with walking to spots kept meaningful (stock, not pick rate, limits a session: F2). Pillar 1 is protected, not weakened: gathered things are worth 0 and never glow (R7). Pillar 2 is untouched (no danger at home from gathering). No anti-pillar crossed: no upkeep, no timer forcing anything, nothing granted. The Player Fantasy's moment (rebuilding after a death) is delivered by R4 and R9, not only by fantasy text.

## Summary

Gathering is how the player picks up rocks and sticks in the home valley: look
at a gather spot within 2.5 m, press E, and the whole spot (3 rocks or 5
sticks, as much as the pack has room for) goes into the pack at once. It is the faucet
that every first shelter, workbench, hammer and basic drill is built from, and
the reason a death or a storm never ends a save: the valley always grows back.

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Home Valley, Pack, Ore & Item Economy, Player Controller, Input`

## Overview

Gathering is the valley's one verb for getting materials: the player walks to a
gather spot (rocks at the foot of the slopes, sticks under the trees: Home
Valley, R4), looks at it, and presses Interact (E). In one step the spot's
units, up to what the pack can hold, move into the pack, a short pick-up
animation plays, and the spot shows what is left. There is no hold, no tool
and no mini-game: gathering is meant to be quick and calm, the rhythm of
"pluck, walk, pluck" between building and crafting.

Underneath, Gathering is a request (`Gather(spotId)`) that the host checks and
applies in one step: the session must be At Home (Session & Authority), the
player in range (this doc), the pack must have room (Ore & Item Economy, F3),
the spot must not be empty (Home Valley, R5). It then takes from the spot and
adds to the pack together, so a spot never loses units the pack did not get.
Home Valley owns the spots, their stock and their regrowth; Pack owns the
container; Gathering owns the action, its targeting, its range, its timing and
its feedback.

Without Gathering, Milestone A has no faucet: nothing could be built, and the
concept's promise that "bare hands plus rocks and sticks can always reach a
workbench, a hammer, a basic drill" (Recovery from failure) would have no rule
behind it. Gathering exists only at home in the MVP; the asteroid has no
gather spots.

## Player Fantasy

**Framing: direct.** The player does this with their own hands, often, and it
must feel good every time.

**Creative-director lens applied** (`lens-creative-director.md`, in-session):

1. **"Two hands and a valley."** *Moment:* after a death, the player arrives
   home with an empty pack and bare hands, walks to the tree line and scoops up
   three sticks, then three more; four minutes later a new basic drill sits on
   the bench. *Pillar 3: "It looks friendly and colourful; it plays
   seriously."* The sting of the loss is real, and the way back is always
   open. Asks of the design: gathering is fast and blocked only by a full pack
   or, in the rare case that the player has stripped the whole valley, by
   regrowth (at worst one `regrow_s`, 600 s, Home Valley's); the rebuild stays
   well inside the concept's 10 minutes.
2. **"Pluck, walk, pluck."** *Moment:* on a warm valley afternoon the player
   strolls the margin, each press of E a satisfying clack of stones into the
   pack, planning where the next wall goes. *Pillar 5: "Wealth is something you
   see and walk through, not a number."* The home grows from things the player
   carried with their own hands. Asks of the design: crisp, immediate feedback
   and no friction (no hold, no menu).
3. **"Rough start, rich finish."** *Moment:* the player looks from a rock and
   stick lean-to to the glinting amber pieces they just hauled home. *Pillar 1:
   "Home is part of this."* Gathering is the humble baseline that makes the
   haul shine. Asks of the design: gathered things stay plain (worth 0, no
   glow).

**Chosen: 1, "Two hands and a valley", with 2 as its feel** (logged). The
system's most important job is to make every loss recoverable, and its most
frequent job is to be pleasant: the fantasy is the reliable way back, and the
feel is an unhurried, satisfying rhythm. Framing 3 holds through Economy's
rules (worth 0, no glow) rather than anything here.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Gameplay; the closest Section 6 row is *Camera, input, controls* (gathering is
an aimed interaction): game-designer primary, ux-designer and
gameplay-programmer supporting. Economy-designer's faucet view comes from Ore
& Item Economy's R10, already designed.

- **game-designer.** Gathering supports the home loop; its decision is only
  *where to walk next*, which Home Valley's spot layout and regrowth already
  shape. Keep the verb trivially easy: one press per spot, the whole spot at
  once. Warns: a hold or per-unit pick-up makes 71 units of rebuild (24 rock,
  47 stick: Home Valley F3) a chore (18 presses already, whole spots).
- **ux-designer.** One button (E, shared with every Interact), a prompt only
  when the press would work, a result line that says what happened ("+3
  Rocks"), and plain refusals (No room, Already taken). Nothing by colour
  alone: the cream rim is backed by the "E  Gather" prompt.
- **gameplay-programmer.** The take and the add must be one atomic request, or
  a crash between them loses or duplicates units. Targeting by the view ray
  against a sphere per spot (spots have no collision: Home Valley, Edge
  Cases), stopped by any collider in front. A short local lock stops a held or
  mashed E sending a stream of requests.

**Tensions put to the decision** (autonomous: recommended taken, logged):
(a) tap E and take the whole spot (chosen) or hold E for a timed pick-up;
(b) the player keeps moving during the pick-up animation (chosen) or is
rooted for it; (c) gathered units go to the pack only (chosen) or straight to
a nearby stash.

**R1. What can be gathered.** Only gather spots in the home valley (Home
Valley, R4): `gatherable.rock` (gives `material.rock`) and `gatherable.stick`
(gives `material.stick`), `yield` units per full spot: rock 3, stick 5 (Home
Valley's `gatherable` definitions; this doc never assumes a number, it reads
`yield`). There is nothing to gather on
a run in the MVP, and nothing else in the valley (trees, scenery rocks,
grass) is gatherable (Home Valley's decision: sticks are fallen sticks).

**R2. Targeting (client side).** Each frame, on the client, Gathering takes
Player Controller's view ray (R7: origin at the eye, unit direction) and
finds its candidate:

1. **Spot test (analytic, no colliders).** For every spot that is not Empty,
   intersect the ray with the spot's target sphere (radius
   `spot_target_radius_m`, 0.6 m, centred on the spot's centre in the layout
   record). Its entry distance is `t_entry`; a ray that starts inside a sphere
   has `t_entry` = 0. Spheres entered beyond `target_ray_m` (4.0 m) are
   ignored. The candidate spot is the one with the smallest `t_entry`.
2. **Blocking test.** One `Physics.Raycast` along the same ray to
   `target_ray_m`, against the blocking layers only (terrain, built pieces,
   stashes, workbenches and other solid world geometry; never the player's own
   capsule, other players or triggers: `QueryTriggerInteraction.Ignore`). Its
   hit distance is `t_block` (infinite if nothing is hit).
3. The spot is Gathering's candidate when `t_entry < t_block`. Its **offer** to
   the Interact arbiter is (spot id, `t_entry`, in range or not).

**One arbiter decides.** Stash, Crafting, Pack pick-up and Gathering each
offer at most one candidate with its hit distance; a single client-side
Interact arbiter takes the nearest offer as the Interact target, and a press
goes to that one owner only. Where a stash or workbench collider is hit and a
spot sphere is entered within `spot_target_radius_m` of each other along the
ray, the collider wins (a spot's sphere has no surface, so it must not steal a
stash the player is clearly looking at). Who owns the arbiter is open (Open
Questions, 7); its rule is the one above.

**The host does not re-check line of sight.** Targeting is a client
convenience, like the trusted position (Session & Authority): the host checks
the spot id, the range (F3) and the rest of R4, not walls. This is an
accepted shortcut for a co-operative game.

**R3. In range and the prompt.** A target is *in range* when F3 holds for the
player's reported position (Player Controller, R8) and the spot's centre, the
same reach as Pack's pick-up. The interact prompt **"E  Gather"** and the
cream rim (Home Valley, Visual/Audio) are shown only when **all** of these
hold: the spot is the arbiter's Interact target, it is in range, Input's
context is On Foot (not Build, Panel or frozen), and Gathering is not in
Request in flight or Picking up. **A shown prompt means a press will be
sent; no prompt means it will not.** A press on a targeted spot that is out of
range is not sent (no message): the player walks closer and presses again.

**R4. The gather request.** Pressing Interact when the prompt is shown (R3)
sends `Gather(spotId)`. Session & Authority runs its own checks first, in its
order (its R4 step 2 and R5: Unknown player, Duplicate, Malformed envelope,
**Saving**, **Paused**, then the intent table, where a home action is refused
**Not now** outside At Home and **Wrong place** on a run). Gathering does not
repeat them. Gathering's `TryGather` then checks and applies, all inside the
one accepted request (Session & Authority, R4):

1. **Known spot.** A spot id the valley layout does not have is refused
   **Malformed** by Gathering itself (a spot id is not a catalog id, so the
   envelope check cannot catch it).
2. **Busy.** A `Gather` from the same player fewer than `busy_ticks` (F4)
   ticks after their last accepted one is refused **Busy**, with no message
   (R6).
3. **Too far.** F3 fails on the host, with its host slack: **Too far**.
4. **Room.** `n = min(yield, room)` (F1), where `room` is the pack's room for
   the spot's `gives` (Ore & Item Economy, F3). If `n` = 0: **No room**
   (Economy's reason); the spot is not touched. (In the MVP the pack accepts
   rock and stick, so a 0 here is always a full pack; see Later-tier
   additions for seeds.)
5. **Remaining.** Read the spot's `remaining` (Home Valley's spot state, the
   same read targeting uses) and set `p = min(n, remaining)`. If `p` = 0:
   **Already taken** (Home Valley's reason); nothing changes.
6. **Apply.** `TakeFromSpot(spotId, p)` (Home Valley, R5), which returns `p`
   because step 5 just read `remaining` in the same tick; then
   `Add(carried pack of the player, gives, p, faucet.gathering)` (Economy, R6),
   which places all `p` because `p ≤ n ≤ room`. `Add` posts the faucet's
   ledger row itself (Economy, R6, R10: only the `p` units placed); Gathering
   posts nothing of its own, so nothing is counted twice.

Every check is done before step 6, so nothing can be refused between the take
and the add. Step 6 is one change list: a save point after the request
(Session & Authority, R10) holds both or neither, so units are never lost or
doubled. If either call throws (a fault, not a rule), Session & Authority's
Internal error path applies and the request is logged.

**Refusal ownership.** Busy, Too far and Malformed-for-a-spot are Gathering's
own reasons for this request (Too far shares Pack's word but is a separate
reason, Pack R4). No room is Economy's, Already taken is Home Valley's, and
the session reasons are Session & Authority's.

**R5. Feedback on a result.** All gather feedback text is shown in one place,
the **result line beside the crosshair** (the spot is under the crosshair at
the press), for `result_text_s` (1.0 s); a new line replaces the one showing,
lines never stack. Each line is one localised template with plural forms and
the item's display name (never text glued together), so word order can change
per language:

| Result | Line (English) | Shown? |
|---|---|---|
| Accepted, the whole spot taken | "+{p} Rock" / "+{p} Rocks", "+{p} Stick" / "+{p} Sticks" | Yes |
| Accepted, the pack's room stopped the take short of what the spot held | "+{p} Sticks (pack full)" (one template, not a suffix) | Yes |
| No room | "No room for Rocks" / "No room for Sticks" | Yes |
| Already taken | "Already taken" | Yes |
| Too far (only when client and host disagree, R3) | "Too far" | Yes |
| Saving | Session & Authority's "Saving…" | Yes (Session & Authority) |
| Wrong place | Session & Authority's "Can't do that here" | Yes (cannot normally arise: no spots on a run) |
| Busy, Not now, Paused, Malformed | — | No (logged; Session & Authority, UI Requirements) |

An accepted gather also plays the pick-up animation and sound (Visual/Audio).

**R6. The gather lock.** The lock is held on both sides:

- **Client.** A press that sends `Gather` puts the player in **Request in
  flight** until the reply. An accepted reply starts **Picking up** for
  `gather_lock_s` (0.5 s) from the reply; a refusal returns at once to
  targeting (no lock). In both states further Interact presses on gather spots
  are not sent. The player keeps full movement, look and sprint, and Interact
  on a stash or workbench is still live.
- **Host.** Counted in simulation ticks, not wall time, so pauses and saves
  (which stop ticks) cannot shorten it: a second accepted gather needs at
  least `busy_ticks` (F4; 12 at 30 Hz with MVP values) ticks since the
  player's last accepted one. The host window is shorter than the client's
  lock by `busy_tolerance_s`, so network jitter never turns a legitimate press
  into a silent Busy; Busy only catches a client that ignored its own lock.
  The counter is per player and not saved.

**Held E.** By default a held E does not repeat: each gather needs a fresh
press. With **Repeat gather while held** on (Accessibility & Options R7,
Alpha), the client re-sends `Gather` each time Picking up ends while
Interact is still held, to whatever spot the prompt is then shown on (the
player may sweep from pile to pile). Repeating stops when Interact is
released, when no prompt is shown, on any refusal, or after a "(pack full)"
result. It never repeats on a stash, workbench or anything else.

**R7. Where gathered units go.** Always into the gathering player's own pack
(Pack, R2). Never into a stash, never onto the ground. A full pack means No
room: the player empties it at a stash (Stash) or by spending (Building,
Crafting) and comes back. Gathered rocks and sticks have worth 0 (Economy,
R11), so they never make the pack glow or count as haul. **Stockpiling is
accepted:** a player may fill stashes with rocks and sticks at the valley's
regrowth rate (Home Valley F2, at most 7.2 rocks and 12 sticks a minute). It
softens a later rebuild, which suits Pillar 3; nothing caps it but stash space.

**R8. When gathering is not possible.** Interact does not gather while: a
panel is open (Interact only closes it: Input, R4); the player is in Build
(Interact leaves build mode first: Input); Session & Authority refuses home
actions (its R5: not At Home, a waited write pending, or paused); or the
player is on a run (no spots). Gathering needs no tool and works with any
tool or bare hands; it does not change the held tool's state (Tools & Gear).

**R9. The rebuild path.** Gathering's share of the concept's 10-minute rebuild
(concept, Recovery from failure; "Owners: ... Gathering and Crafting") is Home
Valley's F4 check (at most `valley_gather_time_max_s`, 300 s), which reads
this doc's pick time `t_pick` (F2). Gathering keeps `t_pick` small enough for
that check to pass with margin.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Seed spots (Alpha; Farming R2).** R1's "only rock and stick" holds for the
  MVP; from Alpha Home Valley's seed spots give `item.seed.rootbulb` (2 per full
  spot) and `item.seed.glowcap` (1 per full spot). R2 to R8 apply unchanged.
- **What changes with seeds.** Seeds are worth 0 and do not sell (Market &
  Trading R3), so R7's glow and haul rules hold. But a gathered seed replaces
  a market purchase and grows into a crop worth chits, so the Formulas
  section's "cannot snowball" holds for the MVP only; Farming and Market &
  Trading own the bound on turning seeds into chits. Seeds are `kind: item`:
  if a container does not accept that kind, Economy's F3 gives `p` = 0 for a
  reason that is not a full pack, and R4 step 4 refuses with Economy's
  `cant_go_there` ("Can't go there"), not No room. Pack must accept seeds
  before Alpha (Open Questions, 12).

### States and Transitions

Per player:

| State | Meaning | Interact on a spot |
|---|---|---|
| **No target** | No spot is the arbiter's Interact target (R2) | Not a gather |
| **Targeting (out of range)** | A spot is the target but F3 fails | No prompt; a press is not sent |
| **Targeting (in range)** | Spot is the target and in range | Prompt shown (if On Foot, R3); a press sends `Gather` |
| **Request in flight** | `Gather` sent, no reply yet | No prompt; not sent (R6) |
| **Picking up** | An accepted reply within the last `gather_lock_s` | No prompt; not sent (R6) |

| From | To | Trigger |
|---|---|---|
| No target | Targeting (out / in range) | The spot becomes the arbiter's target (R2); range by F3 |
| Targeting (out) | Targeting (in) | F3 starts to hold |
| Targeting (in) | Targeting (out) | F3 stops holding |
| Targeting (any) | No target | Ray leaves the sphere, something nearer wins the arbiter, or the spot becomes Empty |
| Targeting (in) | Request in flight | Interact pressed with the prompt shown |
| Request in flight | Picking up | Accepted reply |
| Request in flight | No target / Targeting | Refused reply; the target is re-evaluated at once |
| Picking up | No target / Targeting | `gather_lock_s` passes; the target is re-evaluated (an emptied spot is no longer a target) |

A refused `Gather` leaves the spot and pack unchanged. The spot's own states
(Full, Partial, Empty) are Home Valley's.

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Home Valley (5) | In / out | Spot list and positions, spot state including `remaining` (for targeting and R4 step 5), `gatherable` definitions (`gives`, `yield`); out: `TakeFromSpot(spotId, p)`, back `p` or Already taken | Home Valley |
| Pack (8) | Out | `Add` into the player's carried pack | Pack (container), Economy (operation) |
| Ore & Item Economy (4) | In / out | `room` (F3), the operation `Add(c, id, n, src)` with `src` = `faucet.gathering`, which posts the faucet row itself (R6, R10), refusal names (No room, `cant_go_there`) | Economy |
| Accessibility & Options (29) | In | Repeat gather while held (its R7, Alpha) | Accessibility & Options (option), this doc (R6 behaviour) |
| Tools & Gear (9) | In | Gathering needs no tool and leaves the held tool's state alone (its R8) | Tools & Gear |
| Interact arbiter (owner open, Open Questions 7) | Out | Gathering's candidate offer (spot id, `t_entry`, in range) | Open |
| Player Controller (6) | In | View ray (R2), reported position (R3) | Player Controller |
| Input (3) | In | Interact (E), its contexts and press semantics | Input |
| Session & Authority (2) | In | The request path, the intent table's home-action gate, the save point after a home action (R10) | Session & Authority |
| Game Data & Tuning (1) | In | `tuning.gathering` | GDT (format), this doc (values) |
| Home HUD & Panels (15) | Out | Prompt, result line and refusals (R3, R5) | Home HUD owns the look |
| Visual Feedback & Lighting (25), Audio (26) | Out | Pick-up events (material, `p`, refused or not) | Presentation |
| Crafting (13), Building (11) | Out (indirect) | Rocks and sticks in the pack as costs; the rebuild path time (R9) | Their docs own costs |

## Formulas

**Systems-designer lens applied** (`lens-systems-designer.md`, in-session):
every variable at its minimum, maximum and 0; the 2026-11-29 design review
(`systems-designer` agent) re-ran the boundaries against Home Valley's revised
values. No feedback loop in the MVP: gathering gives worth-0 materials from a
stock that Home Valley bounds (its F1, F2), so it cannot snowball (seeds from
Alpha: Later-tier additions). The stock, supply and rebuild time are Home Valley's
(F1 to F4) and are not restated; `room` is Economy's F3.

### F1. Units requested

The `gather_request_count` formula is defined as:

`n = min(yield, room)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| yield | int, `count` | 1 to 20 | data file (`gatherable` definition, Home Valley) | Units in a full spot |
| room | int, `count` | 0 to 19,980,000 | calculated (Ore & Item Economy, F3, for the spot's material in the pack) | Units of that material the pack can still take |
| n | int, `count` | 0 to `yield` | calculated | Units asked of `TakeFromSpot`; Home Valley returns `p = min(n, remaining)` |

**Output Range:** 0 to `yield` (rock 3, stick 5 with MVP values). `n` = 0 is
refused No room before Home Valley is called (R4, step 4); R4 step 5 then
takes `p = min(n, remaining)`.
**Boundaries:** `room` is never negative (Economy, F3). `yield` 0 cannot pass
Home Valley's validation.
**Example:** a pack with 19 sticks in its only stick slot and no empty slot:
room 1 → n = 1 → a full stick spot gives p = 1, the result reads "+1 Stick
(pack full)" and the spot keeps 4 (Partial). A pack with an empty slot:
room ≥ 20 → n = 5 for a stick spot, 3 for a rock spot.

### F2. Pick time and pick rate (design check)

The `gather_pick_rate` formula is defined as:

`t_pick = gather_lock_s + aim_s` and `rate = yield / (t_pick + d_hop / v_walk)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| gather_lock_s | float, `s` | 0.1 to 1.5 | data file (`tuning.gathering`) | Pick-up animation and lock (R6) |
| aim_s | float, `s` | 0 to 2 | data file (`tuning.gathering`, validation only) | Estimated time to stop, turn to and aim at the next spot; an estimate that feeds only this check and Home Valley's F4 warning, never a gameplay rule |
| t_pick | float, `s` | 0.1 to 3.5 | calculated | Time per spot excluding walking; read by Home Valley's F4 |
| yield | int, `count` | 1 to 20 | data file (Home Valley) | Units per full spot (MVP: rock 3, stick 5) |
| d_hop | float, `m` | 2 to 30 | measured (Home Valley's layout record, as its F4) | Mean distance from each spot to its nearest neighbour of the same material |
| v_walk | float, m/s | 2 to 8 | data file (Player Controller, `walk_speed`; 3.8) | Walking speed |
| rate | float, units/s | 0.05 to 57 | calculated | Units per second while full spots last |

**Output Range:** 0.05 (yield 1, `t_pick` 3.5, `d_hop` 30, `v_walk` 2:
1 / 18.5) to 57 (yield 20, `t_pick` 0.1, `d_hop` 2, `v_walk` 8: 20 / 0.35).
With MVP values `t_pick` = 0.5 + 0.5 = **1.0 s** (the value Home Valley's F4
reads) and, with Home Valley's `d_hop` 15 m, a spot every 1.0 + 15 / 3.8 =
4.95 s: rock 3 / 4.95 = **0.61 units/s** (36 a minute), stick 5 / 4.95 =
**1.01 units/s** (61 a minute). That is about five times Home Valley's
sustained supply of 7.2 rocks and 12 sticks a minute (its F2), on purpose: the
valley's stock, not the pick rate, limits a long gathering session, so walking
to fresh spots matters. A validation warning (not a refusal) is raised when
`t_pick` makes Home Valley's F4 exceed `valley_gather_time_max_s`.
**`t_pick` is conservative.** The player walks during the lock (R6), so the
lock costs less real time than F2 charges; adding it in full errs on the safe
side of the 300 s check. Home Valley's F4 is optimistic in its route instead
(its own note); the playtest (criterion 20) is the real check.
**Boundaries:** `v_walk` ≥ 2 keeps the division safe. With `gather_lock_s` 1.5
and `aim_s` 2, `t_pick` = 3.5 s and Home Valley's F4 for the MVP rebuild (18
pickups, `d_hop` 15, `d_home` 50) becomes 18 × (3.5 + 3.95) + 26.3 ≈ **160 s**,
still under 300 s.
**Example:** see Output Range.

### F3. In range

The `gather_in_range` formula is defined as:

`in_range = h ≤ gather_range_m + slack  AND  |Δy| ≤ gather_height_m`

where `h` = the horizontal (x, z) distance from `p_player` to `c_spot`,
`Δy = c_spot.y − p_player.y`, and `slack` = 0 on the client (the prompt) and
`host_range_slack_m` on the host (R4 step 3).

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| p_player | vector, `m` | inside the valley bounds | calculated (Player Controller's reported position, R8) | The player's position, the point on the ground under the capsule (feet), as Player Controller R8 states |
| c_spot | vector, `m` | in the wild margin | data file (Home Valley layout record) | The spot's centre (the middle of the pile, on the ground) |
| h | float, `m` | 0 and up | calculated | Horizontal distance |
| Δy | float, `m` | any | calculated | Height of the spot above the feet (negative below) |
| gather_range_m | float, `m` | 1.0 to 5.0 | data file (`tuning.gathering`) | Horizontal reach |
| gather_height_m | float, `m` | 0.5 to 2.5 | data file (`tuning.gathering`) | Largest height difference that still counts |
| host_range_slack_m | float, `m` | 0 to 0.5 | data file (`tuning.gathering`) | Host-only allowance for the host's position being up to a few ticks old |
| in_range | bool | true / false | calculated | Whether a gather may be sent (client) or accepted (host) |

**Output Range:** true or false; checked on the client for the prompt (R3)
and on the host at every `Gather`.
**Why horizontal plus height, not 3D distance.** A 3D distance from the feet
shrinks reach on slopes (2.5 × cos 45° = 1.77 m across a 45° slope) and
counts the player's own height against them. Horizontal reach keeps 2.5 m the
same on any ground, and the height limit stops gathering a pile on a ledge far
above or below.
**Boundaries:** at `gather_range_m` 1.0 the player must stand nearly on the
spot. The host's slack means a press the client sent at the edge is never
refused Too far by a slightly stale position; it cannot be used to gather from
across a path (0.25 m with MVP values).
**Example:** player at (0, 0, 0), spot at (2.0, 0.3, 1.0): h = √5 = 2.24 m ≤
2.5 and Δy 0.3 ≤ 1.5, in range. At (2.4, 0, 0.8): h = 2.53 m, out of range on
the client (no prompt), but in range on the host (≤ 2.75).

### F4. Host gather lock in ticks

The `gather_busy_ticks` formula is defined as:

`busy_ticks = max(1, floor((gather_lock_s − busy_tolerance_s) × tick_rate_hz))`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| gather_lock_s | float, `s` | 0.1 to 1.5 | data file (`tuning.gathering`) | The client's lock (R6) |
| busy_tolerance_s | float, `s` | 0 to 0.2, and at most half of `gather_lock_s` | data file (`tuning.gathering`) | How much shorter the host's window is than the client's lock (network jitter) |
| tick_rate_hz | int, Hz | Session & Authority's range (30) | data file (Session & Authority) | Simulation ticks per second |
| busy_ticks | int, ticks | 1 to 45 at 30 Hz | calculated | Fewest ticks between two accepted gathers of one player (R4 step 2) |

**Output Range:** 1 (lock 0.1, tolerance 0.05: floor(1.5) = 1) to 45 (lock
1.5, tolerance 0); **12** with MVP values (floor(0.4 × 30)).
**Boundaries:** the `max(1, …)` keeps at most one accepted gather per tick
even at the smallest lock; the half-the-lock cap on the tolerance keeps the
bracket positive.
**Example:** see Output Range.

### F5. Ray reach check (validation)

The `gather_ray_reach_ok` formula is defined as:

`ray_ok = target_ray_m ≥ √(gather_range_m² + (eye_height + gather_height_m)²) − spot_target_radius_m`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| target_ray_m | float, `m` | 2.0 to 8.0 | data file (`tuning.gathering`) | Ray length (R2) |
| gather_range_m | float, `m` | 1.0 to 5.0 | data file | Horizontal reach (F3) |
| eye_height | float, `m` | 1.4 to 1.6 | data file (Player Controller, `eye_height`) | The ray's origin above the feet |
| gather_height_m | float, `m` | 0.5 to 2.5 | data file | The lowest spot that still counts lies this far below the feet (F3) |
| spot_target_radius_m | float, `m` | 0.2 to 1.5 | data file | The sphere's radius (R2) |
| ray_ok | bool | true / false | calculated | Whether the ray reaches every spot that F3 calls in range |

**Output Range:** true or false. Validation (Game Data & Tuning) **refuses** a
catalog for which it is false: a spot at the edge of reach that the ray cannot
reach could never be gathered, which is a defect, not a balance choice.
**Boundaries:** this replaces the earlier `target_ray_m ≥ gather_range_m`,
which passed values that left edge spots unreachable (range 2.5, radius 0.2:
the ray must be at least 2.77 m from a 1.6 m eye to a ground spot).
**Example:** MVP values: √(2.5² + (1.6 + 1.5)²) − 0.6 = √15.86 − 0.6 = 3.98 −
0.6 = **3.38 m ≤ 4.0**, true. At the extremes (range 5.0, height 2.5, radius
0.2, eye 1.6): √(25 + 16.81) − 0.2 = 6.27 m, within the ray's range of 8.0, so
a valid setting always exists.

## Edge Cases

**Systems-designer lens applied** to Sections C and D as written; every case
found is included.

**The request**

- **If the pack is full of other things**: No room; the spot is untouched
  (R4, step 4).
- **If the pack has room for fewer units than the spot holds**: the pack fills
  (F1), the result says "(pack full)", and the spot keeps the rest as Partial
  and starts regrowing if it was Full (Home Valley, R5).
- **If the spot empties between targeting and pressing** (another player in
  co-op later; a double press): Already taken, shown at the crosshair.
- **If E is mashed**: one gather per reply plus `gather_lock_s`; extra presses
  are not sent (R6), and any that reach the host within `busy_ticks` are
  refused Busy silently.
- **If the player presses while walking up, just out of range**: nothing is
  sent and nothing is shown (R3); the prompt appears a step later.
- **If the client says in range and the host disagrees** (a stale position):
  the host's slack (F3) absorbs a few ticks of lag; beyond it, Too far is
  shown.
- **If network jitter brings two presses closer together on the host**: the
  host window is `busy_tolerance_s` shorter than the client's lock (F4), so a
  legitimate press is not dropped.
- **If the player walks out of range during the pick-up animation**: nothing
  changes; the take and add happened at the accepted request.
- **If the reply is a refusal**: no pieces lift; the hand plays the
  stop-short and the line shows the reason (Visual/Audio).
- **If the whole valley has been stripped**: every spot is Empty, no prompt
  shows anywhere, and gathering waits on regrowth (at worst one `regrow_s`,
  600 s of play; Home Valley, Edge Cases).
- **If the game is killed right after a gather**: the save point holds the take
  and the add together, or neither (R4); the player never loses the units from
  both the spot and the pack, and never has them twice.
- **If a home save is pending** (a waited write): the request is refused
  Saving (Session & Authority); the player presses again a moment later.

**Targeting**

- **If a built wall stands between the player and a spot**: the ray hits the
  wall first; the spot is not targeted (R2). No gathering through walls.
- **If a spot and a stash are both on the ray**: the nearest offer is the
  Interact target (R2); a stash collider beats a spot sphere entered within
  `spot_target_radius_m` of it.
- **If the player stands inside a spot's sphere**: `t_entry` = 0, so the spot
  is the candidate unless a collider is hit at distance 0.
- **If two spot spheres overlap on the ray**: the nearer sphere entry wins.
- **If a spot fills while targeted**: the prompt stays; the next gather takes
  the full `yield`.
- **If the player is in range but looking away**: no target, no prompt; facing
  the spot is required. There is no auto-target.

**Context**

- **If a panel is open or the player is in Build**: Interact closes the panel
  or leaves Build (Input); it never gathers in the same press.
- **If the player is sprinting**: gathering works; the pick-up animation plays
  over the lowered hands.
- **If a storm arrives during a pick-up**: no effect; storms do not touch
  spots (Home Valley, R5).
- **If the spot's gatherable or material is retired by a patch**: Home Valley
  removes or remaps the spot (its Edge Cases); Gathering never targets a spot
  the layout no longer has.

**Degenerate strategies checked**

- **Gathering endlessly to fill stashes with rocks**: allowed and accepted
  (R7); rocks are worth 0 and the rate is bounded by regrowth (Home Valley,
  F2: about 432 rocks and 720 sticks an hour at most). Stash space is the only
  cost, and a stockpile softens a later rebuild, which suits Pillar 3.
- **Stripping the valley into an unroofed stash before a forecast storm**:
  allowed; the storm can take the stash's contents (Storms) and the valley
  needs up to `regrow_s` to come back. This is the worst case of a stripped
  valley, chosen knowingly: the player made both choices, and Home Valley's
  reserve check (its F6) keeps a rebuild possible once spots regrow.
- **Camping a single spot**: it gives nothing until it regrows (600 s); moving
  on is always better.
- **Gathering to "hide" a pack's worth**: worth is ore only (Economy, R9).
- **Gathering seeds instead of buying them (Alpha)**: allowed; the bound on
  turning seeds into chits is Farming's and Market & Trading's (Later-tier
  additions).

## Dependencies

### Upstream (this system depends on)

| System | Hard / soft | Interface | Status |
|---|---|---|---|
| Home Valley (5) | Hard | Spots, `gatherable` definitions, `TakeFromSpot`, Already taken | Designed |
| Pack (8) | Hard | The pack as the target of `Add` | Designed |
| Ore & Item Economy (4) | Hard | `room` (F3), `Add` (R6), No room, the faucet row (R10) | Designed (Needs Revision) |
| Player Controller (6) | Hard | View ray, reported position | Designed (being revised in another session) |
| Input (3) | Hard | Interact, contexts | Designed (Needs Revision) |
| Session & Authority (2) | Hard | Requests, home-action gate, save point (R10) | Designed (Needs Revision) |
| Game Data & Tuning (1) | Hard | `tuning.gathering`, validation of F5 | Designed (Needs Revision) |
| Tools & Gear (9) | Soft | Gathering works with any tool or none (its R8) | Designed |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Building (11), Crafting (13) | Hard | Rocks and sticks reaching the pack; the rebuild path (R9) | Designed. Crafting names Gathering; Building does not (Open Questions, 13) |
| Home Valley (5) | Soft | `t_pick` for its F4 | Designed: its F4 reads `t_pick` from F2 ("Gathering F2: `gather_lock_s + aim_s`"), matching |
| Home HUD & Panels (15) | Hard | Prompt, result line, refusals | Designed; names Gathering |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Pick-up events | Designed; both now list Gathering (2026-11-29) |
| Accessibility & Options (29) | Soft | R6's behaviour for Repeat gather while held | Designed; names Gathering (it numbers it 4; Gathering is 10) |

Bidirectional check: Home Valley's Interactions list "Gathering (10) | Out |
Spot list, `TakeFromSpot`, the Already taken refusal, the `gatherable`
definitions", matching. Pack's R2 lists "Gathering adds rocks or sticks from a
valley spot (`Add`, partial)", matching. Ore & Item Economy's Interactions
list Gathering's faucet posting only `p`, matching R4. Player Controller lists
Gathering as a user of the view ray and position, matching. Input lists
Gathering as an owner of Interact's effect, matching. The systems index lists
Player Controller, Home Valley, Pack and Ore & Item Economy as Depends On;
Input is missing (Open Questions, 2).

## Tuning Knobs

### This system's tuning set: `tuning.gathering`

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `gather_range_m` | float | 2.5 | 1.0 | 5.0 | 0.1 | m | live | Fiddly; the player stands on spots | Gathering from across a path; spots blur together | Same as Pack's `pickup_range_m` (horizontal here: F3) |
| `gather_height_m` | float | 1.5 | 0.5 | 2.5 | 0.1 | m | live | Piles on a gentle slope fall out of reach | Piles on a ledge or down a bank can be taken from the top | About chest height above the feet, and a short step down |
| `host_range_slack_m` | float | 0.25 | 0 | 0.5 | 0.05 | m | live | Edge presses refused Too far after the client showed the prompt | The host accepts presses from visibly out of reach | A few ticks of walking at 3.8 m/s |
| `target_ray_m` | float | 4.0 | 2.0 | 8.0 | 0.1 | m | live | The rim appears late, or edge spots cannot be targeted (F5 refuses) | Distant spots flicker as targets out of range | A bit beyond reach so the target is ready as the player arrives |
| `spot_target_radius_m` | float | 0.6 | 0.2 | 1.5 | 0.05 | m | live | Hard to aim at a few sticks | Neighbouring spots steal the target | About the size of a pile of up to five sticks (playtest the stick pile: Open Questions, 10) |
| `gather_lock_s` | float | 0.5 | 0.1 | 1.5 | 0.05 | s | live | Pick-up feels weightless; requests stream | Gathering feels sluggish | Long enough to read the animation |
| `busy_tolerance_s` | float | 0.1 | 0 | 0.2 | 0.05 | s | live | Network jitter drops legitimate presses as a silent Busy | A cheating client could gather a little faster | Three ticks at 30 Hz covers ordinary jitter (F4) |
| `aim_s` | float | 0.5 | 0 | 2 | 0.1 | s | live (validation only) | F2 under-states the pick time | F2 over-states it | An estimate for F2 and Home Valley's F4 warning; no gameplay rule reads it |
| `result_text_s` | float | 1.0 | 0.5 | 3.0 | 0.1 | s | live | The "+3 Rocks" line is missed | A stale line lingers (a new one replaces it: R5) | One beat after each pick |

**Constraints:** F5 (`target_ray_m` reaches every spot F3 calls in range;
validation refuses otherwise); `busy_tolerance_s ≤ gather_lock_s / 2` (F4).
**Interacts:** `gather_lock_s` and `aim_s` with Home Valley's `yield`, layout
and `valley_gather_time_max_s` through F2 and Home Valley's F4;
`gather_lock_s` and `busy_tolerance_s` with Session & Authority's
`tick_rate_hz` through F4; `target_ray_m` with Player Controller's
`eye_height` through F5; `gather_range_m` with Pack's `pickup_range_m` (keep
them equal so every Interact feels the same reach).

### Knobs owned elsewhere (pointed to, not duplicated)

| Knob | Owner | Used here in |
|---|---|---|
| `yield`, `regrow_s`, `valley_gather_time_max_s` | Home Valley | F1, F2, R9 |
| `stack_max` of rock and stick | Ore & Item Economy | F1 (through `room`) |
| `pack_slots` | Pack | F1 (through `room`) |
| `walk_speed` | Player Controller | F2 |
| `eye_height` | Player Controller | F5 |
| `tick_rate_hz` | Session & Authority | F4 |

## Visual/Audio Requirements

**Art-director lens applied** (`lens-specialists.md`, Visual/Audio row; art
bible Sections 1 to 6 read by heading). Required for a Gameplay system.

**Art bible principles that apply**

- **Section 1, rule 1, "Loot owns saturation and gloss."** Rocks and sticks
  are matte and stone- or wood-coloured, exactly like the valley's scenery;
  nothing about a gather flashes or glows.
- **Section 2, Valley calm:** "earned pride, unhurried making". The pick-up is
  soft and quick, never punchy; no screen shake, no particle bursts.
- **Section 4, cream is "ours"** and **Section 6:** gatherables look like the
  rest of the valley's rocks and sticks; the cream interactable rim, shown only
  when targeted and in range, is the one marker (Home Valley, Visual/Audio).
- **Section 5, The player:** first person, hands and tool; the pick-up uses
  the free hand so the held tool stays visible.

**Events and their feedback**

| Event | Visual | Audio | Owner |
|---|---|---|---|
| Spot targeted and in range | Cream rim on the pile; "E  Gather" prompt | None | This doc (rule), Home Valley (rim look) |
| Press sent | The free hand starts to reach down at once (no pieces move yet) | None | This doc |
| Gather accepted | The hand completes the reach; the picked pieces lift and vanish into the pack over `gather_lock_s`; remaining pieces stay (Home Valley: one model per unit) | Rock: two or three stone clacks. Stick: a dry wooden rustle-knock. Pitch varies slightly per pick so repeats never sound identical | This doc; Presentation |
| "+3 Rocks" result | Short line beside the crosshair, fades over `result_text_s` | None beyond the pick sound | Home HUD & Panels |
| Pack filled by this gather ("pack full") | Same as accepted, plus the result line's "(pack full)" form | A softer, duller final clack | This doc |
| No room | The reach stops short and returns; line "No room for Rocks" | A muted thud | This doc |
| Already taken, Too far | The reach stops short and returns; line "Already taken" / "Too far" | A faint scrape | This doc |

📌 **Asset Spec**: Visual/Audio requirements are defined. After the art bible
is approved, run `/asset-spec system:gathering` for the pick-up hand
animation and the gather sounds.

## Game Feel

- **Instant.** The reach starts on the press frame; the pack box updates, the
  pieces lift and the sound plays on the frame the host accepts (solo: the
  next tick, within 34 ms at 30 Hz). A refusal turns the reach into the
  stop-short. A gather never waits on an animation to count.
- **Rhythm.** About one spot per 5 s while walking between neighbours (F2:
  4.95 s with Home Valley's `d_hop` 15 m): press, walk, press. The lock
  (0.5 s) is far shorter than the walk to the next spot, so it is never felt
  as a wait.
- **No friction.** No hold, no root, no confirmation, no tool switch.
  Movement, look and sprint stay live.
- **Readable fullness.** The "(pack full)" line and duller clack say why the
  pile was not all taken before the player wonders.
- **Playtest questions:** does gathering the 71 units of a rebuild (24 rock,
  47 stick) feel like a pleasant stroll (target) or a chore? Measure the time
  against Home Valley's F4 (about 115 s of gathering). Can a new player find
  gather spots without hunting, given they look like the valley's own rocks
  and sticks (criterion 27)? If not, the fix is the art-director's (placement
  and a far cue), not a glow.

## UI Requirements

- **Prompt:** "E  Gather" near the crosshair, shown only under R3's
  conditions (target, in range, On Foot, not in flight or picking up); a
  shown prompt always means the press will be sent. The key label follows the
  player's binding (Input).
- **Result line:** beside the crosshair only (R5's table): "+{p} Rocks" /
  "+{p} Sticks", the "(pack full)" form when the pack stopped the take, and
  the refusals "No room for …", "Already taken", "Too far", plus Session &
  Authority's "Saving…" and "Can't do that here". A new line replaces the old.
  Plain words, no icons alone; the material name carries the meaning, not a
  colour.
- **Pack box:** the Home HUD's pack box updates its fill (Pack); no extra
  gathering counter.
- **No map, no spot timers** (Home Valley, UI Requirements).
- **Localisation:** each line is one string-table template with plural
  categories and the item's display name ("+1 Stick", "+3 Sticks"); "(pack
  full)" is a separate template, never a suffix. Leave room for longer words:
  the longest form must fit at the smallest UI scale.

📌 **UX Flag, Gathering**: this system has UI requirements. In Pre-Production,
run `/ux-design` for the Home HUD (prompt and result line) **before** writing
epics; it should share the interaction prompt pattern with Pack's pick-up and
the stash and workbench prompts (Player Controller, Open Questions 16).

## Cross-References

| Document | Section | What this doc relies on |
|---|---|---|
| `design/gdd/game-concept.md` | Recovery from failure; Onboarding curve | Rocks and sticks always come back; Gathering and Crafting own the rebuild path |
| `design/gdd/home-valley.md` | R4, R5, F2, F4, Edge Cases, Visual/Audio | Spots, `TakeFromSpot`, Already taken, regrowth, supply, rebuild gather time reading `t_pick`, no collision on spots, the cream rim |
| `design/gdd/pack.md` | R2, R4 | Gathering adds to the pack; pick-up reach 2.5 m |
| `design/gdd/ore-and-item-economy.md` | R6, R10, R11, F3 | `Add`, faucet posts `p`, rock and stick (stack 20, worth 0), `room` |
| `design/gdd/player-controller.md` | R8; view ray | Reported position; targeting |
| `design/gdd/input.md` | Action table; R4 | Interact; panels and Build consume it |
| `design/gdd/session-and-authority.md` | R4, R10; intent table | Requests, home-action gate, save point |
| `design/gdd/tools-and-gear.md` | R8 | Gathering needs no tool and leaves the held tool alone |
| `design/gdd/accessibility-and-options.md` | R7 | Repeat gather while held (R6) |
| `design/gdd/storms.md` | R6 | An unroofed stash is emptied (Edge Cases, stripping before a storm) |
| `design/gdd/market-and-trading.md`, `design/gdd/farming.md` | R3; R2 | Seeds are worth 0 and do not sell; seed spots (Later-tier additions) |
| `design/art/art-bible.md` | Sections 1, 2, 4, 5, 6 | Matte gatherables, valley calm, cream rim, hands |

## Acceptance Criteria

**QA lens applied** (`lens-qa-lead.md`, in-session) against Sections C, D and
E as written, and re-run by the 2026-11-29 design review (`qa-lead` agent):
every rule and formula has a criterion, F1, F3, F4 and F5 at a boundary.
Criteria 6, 9, 10, 11, 14, 15, 16, 17b, 18, 19 and 20 cross into
dependencies. Timings in criteria 8 and 17b are in simulation ticks at 30 Hz
unless stated.

1. **GIVEN** a full rock spot (3) in range and an empty pack, **WHEN**
   Interact is pressed, **THEN** the pack holds 3 `material.rock`, the spot is
   Empty, and "+3 Rocks" is shown. *(Integration with Home Valley and Pack)*
2. **GIVEN** a pack whose only stick slot holds 19 and no empty slot, **WHEN**
   a full stick spot (5) is gathered, **THEN** the slot holds 20, the spot
   holds 4 (Partial), and "+1 Stick (pack full)" is shown. *(Logic)*
3. **GIVEN** a pack with no room for rock, **WHEN** a full rock spot is
   gathered, **THEN** "No room for Rocks" is shown and the spot still holds 3.
   *(Logic)*
4. **GIVEN** an Empty spot, **THEN** it is not targeted and no prompt shows;
   **GIVEN** a pack with room for rock and a `Gather` request for that spot
   forced anyway, **THEN** it is refused Already taken and nothing changes.
   *(Logic)*
5. **GIVEN** the player's reported feet position and a spot centre at the same
   height, **WHEN** the horizontal distance is 2.4 m, **THEN** the prompt
   shows; at 2.6 m no prompt shows and a press sends nothing; a request forced
   at 2.6 m is accepted by the host (within `host_range_slack_m`) and one
   forced at 2.8 m is refused Too far. **GIVEN** a spot 1.4 m above the feet
   at 2.0 m horizontal, **THEN** it is in range; at 1.6 m above, it is not.
   *(Logic)*
6. **GIVEN** a static test collider on the blocking layer between player and
   spot, **WHEN** the player looks at the spot through it, **THEN** the spot
   is not targeted and no prompt shows. *(Integration with physics; Building's
   walls use the same layer)*
7. **GIVEN** a stash collider hit at 1.0 m and a spot sphere entered at 2.0 m
   along the view ray, **WHEN** Interact is pressed, **THEN** the stash is the
   target. **GIVEN** a stash collider hit at 1.5 m and a spot sphere entered
   at 1.2 m (within `spot_target_radius_m`), **THEN** the stash is still the
   target. *(Logic)*
8. **GIVEN** an accepted reply at client time 0, **WHEN** Interact is pressed
   again on another full spot at `gather_lock_s` − 0.2 s, **THEN** no request
   is sent; at `gather_lock_s` + 0.05 s the request is sent and accepted.
   During Picking up, Interact on a stash still opens it. **GIVEN** a request
   forced on the host 5 ticks after an accepted one, **THEN** it is refused
   Busy with no message; one arriving `busy_ticks` (12) ticks after is
   accepted. *(Logic)*
9. **GIVEN**, in turn, the session in Loading, in Launching Run, At Home with
   a waited write pending, At Home paused, and In Run, **WHEN** a `Gather` is
   sent, **THEN** it is refused Not now, Saving, Saving, Paused and Wrong place
   respectively, nothing changes, and only Saving ("Saving…") and Wrong place
   ("Can't do that here") show a line. *(Integration with Session &
   Authority)*
10. **GIVEN** an accepted gather of p units, **WHEN** the process is killed
    (a) before the save point's snapshot is queued, (b) while it is being
    written, and (c) after it is confirmed, and the game restarts each time,
    **THEN** in every case either the spot lost p and the pack gained p, or
    neither did. *(Integration with Session & Authority R10 and Save & Load)*
11. **GIVEN** a gather that places p units, **THEN** the ledger holds exactly
    one new row for it, from `Add` with source `faucet.gathering` and count p,
    and Gathering posts no row of its own. *(Integration with Ore & Item
    Economy)*
12. **GIVEN** F1, **THEN** yield 3 and room 0 gives 0; room 1 gives 1; room 17
    gives 3; yield 5 and room 4 gives 4; yield 20 and room 25 gives 20.
    *(Logic)*
13. **GIVEN** MVP values (`gather_lock_s` 0.5, `aim_s` 0.5, `d_hop` 15,
    `walk_speed` 3.8), **WHEN** the catalog loads, **THEN** F2 reports
    `t_pick` 1.0 s and rates 0.61 (rock) and 1.01 (stick) units/s (± 0.01),
    and Home Valley's F4 reports 115.4 s (± 0.1) with no warning. *(Logic)*
14. **GIVEN** a panel open, **WHEN** Interact is pressed while looking at a
    spot, **THEN** the panel closes, no prompt was shown and nothing is
    gathered. **GIVEN** Build, **THEN** no prompt shows, Build is left and
    nothing is gathered. *(Integration with Input)*
15. **GIVEN** the hammer equipped, **WHEN** a spot is gathered, **THEN** the
    gather succeeds and the hammer is still equipped and Ready afterwards.
    *(Integration with Tools & Gear)*
16. **GIVEN** the player sprinting past a spot in range, **WHEN** Interact is
    pressed, **THEN** the gather is accepted and sprint continues.
    *(Integration with Player Controller)*
17. **GIVEN** Repeat gather while held **off**, **WHEN** E is held down over a
    full spot, **THEN** exactly one gather happens until E is released and
    pressed again. *(Logic)*
17b. **GIVEN** Repeat gather while held **on** and three full spots in range
    in a row, **WHEN** E is held while sweeping the aim across them, **THEN**
    a new `Gather` is sent each time Picking up ends, one per spot; repeating
    stops at once when E is released, when no prompt shows, on a refusal, or
    after a "(pack full)" result; holding E on a stash opens it once only.
    *(Integration with Accessibility & Options)*
18. **GIVEN** a targeted spot in range On Foot, **THEN** the cream rim and
    "E  Gather" show; out of range, during Request in flight or Picking up,
    and in Build, neither shows. A retained screenshot of each state is in
    `production/qa/evidence/`. *(UI)*
19. **GIVEN** an accepted rock gather, **THEN** the hand animation plays, the
    picked pieces leave the pile, and the remaining pieces stay visible; a
    refused gather plays the stop-short with no pieces moving. Retained
    screenshots in `production/qa/evidence/` and lead sign-off. *(Visual)*
20. **GIVEN** a full valley, an empty pack, an empty stash, no tools and no
    home, starting at the primary arrival point's player spawn, **WHEN** a
    tester gathers 24 rocks and 47 sticks, **THEN** it takes 300 s or less of
    play, timed (Home Valley's criterion 32). *(Integration, documented
    playtest)*
21. **GIVEN** a development player build on the min-spec machine with a test
    harness that refills spots and bypasses the lock, **WHEN** 1,000 gathers
    are applied, **THEN** the 95th percentile of the `Gathering.Apply`
    profiler marker (`TryGather` and step 6, excluding the save snapshot) is
    under 0.1 ms, and the per-frame targeting cost (R2) with the MVP's 48
    spots is under 0.05 ms at the 95th percentile. *(Performance; ADVISORY
    until the min-spec machine is pinned)*
22. **GIVEN** a gather accepted at time 0, **THEN** the result line is visible
    until `result_text_s` and gone after it; a second accepted gather within
    that time replaces the line rather than adding one. *(UI)*
23. **GIVEN** a pack of only gathered rocks and sticks, **THEN** the pack does
    not glow and its haul worth is 0. *(Integration with Ore & Item Economy)*
24. **GIVEN** two spot spheres on the view ray entered at 1.8 m and 2.1 m,
    **THEN** the nearer is the target; **GIVEN** a spot whose sphere is
    entered at 4.1 m with `target_ray_m` 4.0, **THEN** nothing is targeted.
    *(Logic)*
25. **GIVEN** a targeted Partial spot that refills to Full while targeted,
    **WHEN** it is gathered, **THEN** the full `yield` is requested and taken
    (pack room allowing). **GIVEN** the player in range but looking away from
    the spot, **THEN** no prompt shows. **GIVEN** the player walking out of
    range during Picking up, **THEN** the accepted gather stands. *(Logic)*
26. **GIVEN** a catalog with `target_ray_m` 2.5, `gather_range_m` 2.5,
    `gather_height_m` 1.5 and `spot_target_radius_m` 0.2, **WHEN** it loads,
    **THEN** validation refuses it naming F5; **GIVEN** MVP values, **THEN** F5
    passes (3.38 ≤ 4.0). **GIVEN** `gather_lock_s` 0.5 and
    `busy_tolerance_s` 0.1 at 30 Hz, **THEN** F4 gives 12. *(Logic)*
27. **GIVEN** five testers new to the game, each set down at the primary
    arrival point and asked to gather sticks, **THEN** each makes a first
    gather within 30 s without help. *(Playtest, documented; ADVISORY: a
    failure goes to the art-director, Open Questions 11)*

## Open Questions

| # | Question | Owner | Target |
|---|---|---|---|
| 1 | Home Valley's F4 should read `t_pick` from F2. **Answered 2026-11-29: Home Valley's F4 variable table now cites Gathering F2.** | Home Valley owner | Done |
| 2 | **Answered (2026-11-29):** the systems index row 10 now lists Input. The systems index's Depends On for Gathering omits Input (and Session & Authority, implicit for every Simulation system). | `/map-systems` (producer) | Next systems-index update |
| 3 | Should later destinations have gatherables (loose rubble on asteroids, plants on planets)? Out of the MVP; the request shape already allows other spot owners. | Designer | Tier 1a planning |
| 4 | Accessibility: an option to gather repeatedly while E is held (one gather per lock), for players who find repeated presses hard. **Answered 2026-11-29 by Accessibility & Options R7 (repeat gather while held).** | Accessibility & Options | Done |
| 5 | The shared interaction prompt and nearest-hit priority (R2) across Gathering, Pack, Stash and Crafting belong in one interaction-patterns spec. | ux-designer | `/ux-design` for the Home HUD |
| 6 | Co-op: two players on one spot already resolve by arrival order; per-player packs need Economy's ADR-0003 amendment (Economy, Open Questions 10). | network-programmer | Before Tier 2a |
| 7 | **Raised to Input (its Open Questions 16, owner to be named by the technical director), 2026-11-29.** Who owns the client-side Interact arbiter that takes the nearest candidate offer from Gathering, Stash, Crafting, Pack pick-up and Run Flow (R2)? Gathering states its offer and the rule; the arbiter needs one owner before epics. | Technical director / Input owner | Before epics |
| 8 | **Answered (2026-11-29):** Player Controller R8 now reports the feet point. Was: R8 said only "position"; F3 takes it as the feet (the ground under the capsule), while R9 places the capsule by its centre. R8 should say which point it reports. Pack's `pickup_range_m` shares the question. | Player Controller owner | Next Player Controller revision |
| 9 | **Answered (2026-11-29):** Economy R7 no longer counts spot stock as world. Ore & Item Economy R7 defines the *world* as including units "in the valley, owned by Gathering". Spot stock is outside the ledger until `Add` brings it in from `faucet.gathering` (R4 step 6); R7's world definition should drop the valley spots. | Ore & Item Economy owner | Next Economy revision |
| 10 | Is `spot_target_radius_m` 0.6 right for a stick pile of five, now that stick yield is 5? | Designer | First playable |
| 11 | Gather spots look like the valley's scenery by design (Home Valley, art bible Section 6). If criterion 27 fails, legible placement or a far cue (not a glow) is the art-director's fix. | art-director | First playable |
| 12 | **Answered (2026-11-29):** Pack's `accepts` includes `item`, which covers seeds. Seeds are `kind: item`; Pack must accept them in the carried pack before seed spots arrive (Later-tier additions). | Pack / Farming owners | Before Alpha |
| 13 | **Answered (2026-11-29):** Building, Visual Feedback & Lighting and Audio now list Gathering; Accessibility & Options numbers it 10. Building, Visual Feedback & Lighting and Audio do not name Gathering, though each depends on it (Dependencies). Accessibility & Options numbers Gathering as 4 (it is 10). | Their owners | Next revision of each |
| 14 | **Answered (2026-11-29):** Home Valley now shows Already taken beside the crosshair. Home Valley's UI Requirements show "Already taken" "briefly at the spot"; this doc shows all gather feedback at the crosshair (R5, creative director's ruling 2026-11-29). Home Valley should match. | Home Valley owner | Next Home Valley revision |
| 15 | **Answered (2026-11-29):** Session & Authority R5 now says owning systems return their own reasons. Session & Authority's refusal reasons are a closed list of session reasons; this doc declares Busy, Too far and Malformed-for-a-spot as its own (R4). Session & Authority should confirm that owning systems return their own reasons, including Malformed. | Session & Authority owner | Next Session & Authority revision |
| 16 | **Answered (2026-11-29):** Home Valley R5 now runs regrowth in the tick after the frame's requests, matching Session & Authority R4. Home Valley R5 runs `RegrowTo` before "that tick's requests", while Session & Authority drains requests once per frame before that frame's ticks. A gather at the tick a spot comes due may see it un-refilled. The two owners should agree the order. | Home Valley and Session & Authority owners | Before the home-tick story |
| 17 | **Answered (2026-11-29):** Pack's pick-up now uses this horizontal reach and height limit. F3 now uses horizontal reach plus a height limit; Pack's pick-up uses a 3D distance. Keeping "every Interact feels the same reach" needs Pack to match or to state why not. | Pack owner | Next Pack revision |
| 18 | **Answered (2026-11-29):** Economy R10 now says renewable, bounded. Ore & Item Economy R10 calls the gathering faucet "Endless"; it is renewable and bounded (Home Valley F1, F2: stock 72 rock, 120 stick; at most 7.2 and 12 a minute). | Ore & Item Economy owner | Next Economy revision |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

Taken under the designer's standing approval, each the recommended option, each
logged. The designer reviews them at the first playable.

1. Player Fantasy: "Two hands and a valley", with "Pluck, walk, pluck" as its
   feel.
2. One tap of E takes the whole spot (up to the pack's room); no hold.
3. The player keeps moving during the 0.5 s pick-up.
4. Gathered units go to the pack only.
5. Reach 2.5 m, the same as Pack's pick-up.
6. Targeting by the view ray against a 0.6 m sphere per spot, blocked by
   colliders; nearest hit wins among interactables.
7. `t_pick` = 0.5 s lock + 0.5 s aim estimate = 1.0 s, matching Home Valley's
   F4.
8. A second gather within the lock is refused Busy silently.
9. Result line "+p Rock" with "(pack full)" when the pack stopped the take.

### Decisions taken in the design review revision (2026-11-29, autonomous mode)

Each the reviewers' or the creative director's recommended option under the
designer's standing approval; the full findings are in
`reviews/gathering-review-log.md`. The designer reviews them at the first
playable.

10. All numbers re-derived from Home Valley's revised values (stick yield 5;
    rebuild 24 rock, 47 stick, 18 pickups; `d_hop` 15 m; F4 ≈ 115 s; worst
    case ≈ 160 s).
11. A press on a targeted spot out of range is not sent; a shown prompt means
    the press will be sent. The host's Too far stays as the authoritative
    check (creative director's ruling; no 0.3 s press buffer).
12. The prompt shows only On Foot, never during Request in flight or Picking
    up.
13. Targeting spelled out: analytic ray-sphere entry against a blocking
    raycast; one client-side Interact arbiter picks the nearest offer; a stash
    or workbench collider beats a spot sphere entered within its radius; the
    host does not re-check line of sight.
14. Gathering's request checks follow Session & Authority's order; Gathering
    returns its own Malformed for an unknown spot and owns Busy and Too far.
15. `p` is computed from the spot's `remaining` before anything changes, and
    the ledger row comes from `Add(pack, gives, p, faucet.gathering)` alone.
16. The host lock is counted in ticks (F4: 12 at 30 Hz), shorter than the
    client's lock by `busy_tolerance_s` (0.1 s); the client lock runs from the
    reply.
17. Reach is horizontal (2.5 m) plus a height limit (1.5 m), with a 0.25 m
    host slack (F3); F5 replaces the old ray constraint and is a validation
    refusal.
18. Held E: no repeat by default; Accessibility & Options R7's repeat is
    specified in R6 (re-sends after each lock, any spot with a prompt, stops on
    release, no prompt, refusal or "(pack full)").
19. One result line at the crosshair, one localised template per result, a
    new line replacing the old; refusal wording listed (R5).
20. Stockpiling in stashes, and stripping the valley before a storm, are
    accepted outcomes, named in R7 and Edge Cases.
21. Not taken: a distinct gatherable look (Home Valley and the art bible keep
    gatherables plain; distance readability goes to the art-director through
    criterion 27); an aim-assist cone (the logged "no auto-target" stands);
    naming the material in the prompt (nice-to-have, for the interaction
    patterns spec).
