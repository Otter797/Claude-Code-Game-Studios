# Gathering

> **Status**: Approved (narrow lean re-review 2026-11-29: APPROVED; the re-review's blocking items are resolved and no MVP rule contradicts another doc)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-30 (ADR-0006 sync: Interact arbiter presence offer, loose units behind walls, surface margin); 2026-11-30 (ADR-0007 accepted: AC 21 now names the reference machine (ADR-0007); still advisory until first measured on it); 2026-11-30 (gate-concern fixes, cross-GDD review r2: C8: F2's worst case recomputed (≈196 s); stash cost 4 rock and 8 stick; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review C1: `aim_s` applies `restart` (validation only)); 2026-11-29 (re-review revision: held-E latch, lock clock, staged apply, Gather result, arbiter ranking, local Too far and Pack full, F4 in whole milliseconds, criteria rewritten)
> **Last Verified**: 2026-11-29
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
   five sticks, then five more; four minutes later a new basic drill sits on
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
  once. Warns: a hold or per-unit pick-up makes 83 units of rebuild (28 rock,
  55 stick: Home Valley F3) a chore (21 presses already, whole spots).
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
   record). Its entry distance is `t_entry`. A ray that starts inside a sphere
   has `t_entry` = 0, but only when it points toward the sphere's centre
   (dot(direction, centre − eye) > 0); otherwise that sphere is ignored, so
   standing on a pile and looking at the sky targets nothing. Spheres entered
   beyond `target_ray_m` (4.0 m) are ignored. The candidate spot is the one
   with the smallest `t_entry`; two at the same `t_entry` go to the lower spot
   id.
2. **Blocking test.** One `Physics.Raycast` along the same ray to
   `target_ray_m`, against one layer mask, **`InteractBlock`** (terrain, built
   pieces, stashes, workbenches and other solid world geometry), owned by the
   Interact arbiter's owner and shared with Building's targeting. The player's
   own capsule and other players sit on layers outside the mask; triggers are
   ignored (`QueryTriggerInteraction.Ignore`). Its hit distance is `t_block`
   (infinite if nothing is hit).
3. The spot is Gathering's candidate when `t_entry < t_block`. Its **offer** to
   the Interact arbiter is (spot id, `t_entry`, in range or not, volume).

Targeting runs once per frame after the camera's look for that frame is
applied, so the rim and prompt never lag the view. The spot test is pure code
(no engine calls) and the blocking raycast sits behind an interface, so both
are unit-testable with a fake `t_block`.

**One arbiter decides.** Stash, Crafting, Pack pick-up, Run Flow and
Gathering each offer at most one candidate: (owner, id, hit distance, in
range or not, surface or volume). A collider (stash, workbench, a loose unit)
is a *surface* offer; a spot sphere is a *volume* offer. A single client-side
Interact arbiter ranks the offers:

1. An in-range offer beats every out-of-range offer. A third kind,
   **presence** (Run Flow's exit volume: the player stands in it, nothing is
   looked at), ranks after every in-range surface or volume offer and before
   every out-of-range one, so a press meant for a looked-at target in reach
   never ends a run (ADR-0006 choice 5; designer, 2026-11-30).
2. Among offers of the same rank, the nearest hit distance wins, except that
   a surface offer beats a volume offer entered less than
   `spot_target_radius_m` before it (a sphere has no surface, so it must not
   steal a stash or a dropped unit the player is clearly looking at). The
   margin applies to every surface owner, Pack's loose units included
   (ADR-0006; designer, 2026-11-30).
3. Two volume offers at the same distance go to the lower spot id.

A press goes to the winner's owner only. Gathering keeps offering its
candidate during Request in flight and Picking up, marked *not actionable*,
so a stash behind a pile does not take E during the lock. Who owns the
arbiter is open (Open Questions, 7: Input's Open Questions 16); its rule is
the one above.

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
Request in flight or Picking up. **A shown "E  Gather" means a press will be
sent; anything else means it will not.** Two cases answer a press locally
instead of sending it:

- **Out of range.** A press on a spot that is the arbiter's target but out of
  range (inside `target_ray_m`, F3 fails) sends nothing and shows the line
  "Too far" (R5). The rim and the prompt still appear only in range (Home
  Valley's rim rule; creative director's ruling, re-review 2026-11-29), so a
  press is never silent and the host's Too far stays the authority.
- **Pack full.** When the client's copy of the player's pack gives `room` = 0
  for the spot's `gives` (Economy F3 on the replicated pack), the prompt reads
  **"Pack full"** (dimmed, no key label) in place of "E  Gather"; the rim
  still shows. A press sends nothing and shows the No room line (R5). The host
  stays authoritative: a stale copy that still shows "E  Gather" is refused
  No room as usual.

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
   (R6). A player with no accepted gather since the session was built (the
   counter starts as *none*, not tick 0) is never Busy.
3. **Too far.** F3 fails on the host, with its host slack: **Too far**.
4. **Room.** If the carried pack does not accept the kind of the spot's
   `gives` (the container's `accepts`, Economy R6): **`cant_go_there`**
   ("Can't go there", Economy's reason); this cannot arise in the MVP or
   Alpha, since Pack accepts `material` and `item`. Otherwise
   `n = min(yield, room)` (F1), where `room` is the pack's room for the
   spot's `gives` (Ore & Item Economy, F3). If `n` = 0: **No room**
   (Economy's reason); the spot is not touched.
5. **Remaining.** Read the spot's `remaining` (Home Valley's spot state on the
   host's model) and set `p = min(n, remaining)`. If `p` = 0: **Already
   taken** (Home Valley's reason); nothing changes. Note
   `stoppedByRoom = p < remaining`.
6. **Apply.** `TakeFromSpot(spotId, p, clockMs)` (Home Valley, R5; `clockMs`
   is the play-time clock the Authority layer passes to every home `Try…`),
   which returns `p` because step 5 read `remaining` in the same tick; then
   `Add(carried pack of the player, gives, p, gathering faucet)` (Economy, R6),
   which places all `p` because `p ≤ n ≤ room`. `Add` posts the faucet's
   ledger row itself (Economy, R6, R10: only the `p` units placed); Gathering
   posts nothing of its own, so nothing is counted twice. The faucet's source
   id is Economy's to name (Open Questions, 19).

**Step 6 is staged.** Steps 1 to 5 only read. Step 6 records the spot's and
the pack's prior state, applies both calls, and returns *accepted* with one
change list only when both succeed. If `TakeFromSpot` returns anything other
than `p`, or either call throws (a fault, not a rule), Gathering restores both
before returning, so the model is unchanged as Session & Authority's
Internal error path requires; the request is refused Internal error and
logged. A save point after the request (Session & Authority, R10) holds both
or neither, so units are never lost or doubled. `TryGather` is plain C#
with the spot state, `room`/`Add`, the clock and the position injected, so
all of R4 is unit-testable.

**The Gather result.** An accepted reply carries, beside Session &
Authority's change list, a Gather result: (`spotId`, `gives`, `p`,
`stoppedByRoom`). The client picks its result line from it (R5), never from
the change list or from what it targets now. For a refusal, the client uses
the spot id and `gives` it stored when it sent the request, so "No room for
Rocks" names the right item even if the aim has moved.

**Refusal ownership.** Busy, Too far and Malformed-for-a-spot are Gathering's
own reasons for this request (Too far shares Pack's word but is a separate
reason, Pack R4). No room and `cant_go_there` are Economy's, Already taken is
Home Valley's, and the session reasons (and Internal error) are Session &
Authority's.

**R5. Feedback on a result.** All gather feedback text is shown in one place,
the **result line beside the crosshair** (the spot is under the crosshair at
the press); a new line replaces the one showing, lines never stack. **How
long:** an accepted "+{p}" line without "(pack full)" stays `result_text_s`
(1.0 s, one beat per pick); every other line (refusals and the "(pack full)"
line) stays Home HUD & Panels F2's `t_msg` (at least `msg_min_s`, 1.5 s).
**Templates:** each row is **one whole-line localised template** with plural
categories and the item's display name, never text glued together and never a
suffix added to another line, so word order can change per language. "(pack
full)" is part of its own template's text:

| Result | Template key | Line (English) | Shown? |
|---|---|---|---|
| Accepted, `stoppedByRoom` false | `gather_ok` | "+{p} Rock" / "+{p} Rocks", "+{p} Stick" / "+{p} Sticks" | Yes |
| Accepted, `stoppedByRoom` true (`p < remaining`: the pack's room left units on the spot) | `gather_ok_packfull` | "+{p} Rock (pack full)" / "+{p} Rocks (pack full)", "+{p} Stick (pack full)" / "+{p} Sticks (pack full)" | Yes |
| No room (host, or the local Pack full press, R3) | `gather_no_room` | "No room for Rocks" / "No room for Sticks" | Yes |
| Already taken | `gather_taken` | "Already taken" | Yes |
| Too far (local press out of range, R3; or the host disagreeing) | `gather_too_far` | "Too far" | Yes |
| `cant_go_there` (from Alpha only; Later-tier additions) | Economy's | "Can't go there" | Yes |
| Saving | Session & Authority's | "Saving…" | Yes (Session & Authority) |
| Wrong place | Session & Authority's | "Can't do that here" | Yes (cannot normally arise: no spots on a run) |
| Busy, Not now, Paused, Malformed, Internal error | — | — | No (logged; Session & Authority, UI Requirements) |

An accepted gather also plays the pick-up animation and sound; every refusal
ends the started reach with the stop-short, silently when no line is shown
(Visual/Audio).

**R6. The gather lock.** The lock is held on both sides:

- **Client.** A press that sends `Gather` puts the player in **Request in
  flight** until the reply. Session & Authority sends exactly one result per
  request (its R4, step 6); Request in flight also ends, back to targeting,
  on any session-state change or disconnect, so the client can never stick
  in it. An accepted reply starts **Picking up** for `gather_lock_s` (0.5 s)
  of **simulation time** from the reply: the lock advances only while the
  session is ticking (Session & Authority), never while paused, during a
  waited write, or past the ticks a hitch skipped (its `max_ticks_per_frame`),
  so anything that stretches the host's window stretches the client's lock
  the same way. A refusal returns at once to targeting (no lock). In both
  states further Interact presses on gather spots are not sent. The player
  keeps full movement, look and sprint, and Interact on a stash or workbench
  that wins the arbiter (R2) is still live.
- **Host.** Counted in simulation ticks, not wall time, so pauses and saves
  (which stop ticks) cannot shorten it: a second accepted gather needs at
  least `busy_ticks` (F4; 12 at 30 Hz with MVP values) ticks since the
  player's last accepted one. The host window is shorter than the client's
  lock by `busy_tolerance_s`, which absorbs tick rounding and the client's
  view of the tick lagging the host's; since the client lock starts at the
  reply, a legitimate press always arrives at least a round trip later than
  the host window needs. Busy only catches a client that ignored its own
  lock. The counter is per player, starts as *none* and is not saved.

**Held E.** By default a held E does not repeat: each gather needs a fresh
press. With **Repeat gather while held** on (Accessibility & Options R7,
Alpha), a press that sends `Gather` **arms a repeat latch**:

- While the latch is armed and Interact is held, the client sends `Gather`
  whenever the "E  Gather" prompt is shown (R3: a spot in range, On Foot, not
  in flight, not Picking up). The player can hold E and walk from pile to
  pile; each pile is gathered as it comes into reach.
- Each frame the order is: the lock ends, the target is re-evaluated (R2),
  then a request is sent if the prompt shows.
- **No prompt pauses the latch; it does not disarm it.** Walking between
  piles, looking at a stash or workbench (which never repeats), or an
  out-of-range target only pause it. While armed, the local "Too far" line
  (R3) is not shown.
- The latch **disarms** when Interact is released, on any refusal other than
  Busy, on a "(pack full)" result, or when the Pack full prompt shows (R3).
  Only a fresh press re-arms it.

**R7. Where gathered units go.** Always into the gathering player's own pack
(Pack, R2). Never into a stash, never onto the ground. A full pack means No
room: the player empties it at a stash (Stash), by spending (Building,
Crafting), or, at home, by discarding a stack of rock or sticks (Pack R5a;
Economy R10's "Discarded at home" sink) and comes back. Gathered rocks and
sticks have worth 0 (Economy, R11), so they never make the pack glow or count
as haul. **Stockpiling is accepted and uncapped:** a player may fill stashes
with rocks and sticks at the valley's regrowth rate (Home Valley F2, at most
7.2 rocks and 12 sticks a minute). Stash space is not a real cap (a stash
costs 4 rock and 8 stick, Building R3, and holds thousands of units); the stockpile is harmless because
the units are worth 0 and the rate is bounded, and it softens a later
rebuild, which suits Pillar 3.

**R8. When gathering is not possible.** Interact does not gather while: a
panel is open (Interact only closes it: Input, R4); the player is in Build
(Interact leaves build mode first: Input); Session & Authority refuses home
actions (its R5: not At Home, a waited write pending, or paused); or the
player is on a run (no spots). Gathering needs no tool and works with any
tool or bare hands; it does not change the held tool's state (Tools & Gear,
R5).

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
  spot) and `item.seed.glowcap` (1 per full spot). R2 to R8 apply, with R5's
  templates extended by each seed's display name and plural forms ("+2
  Rootbulb Seeds", "No room for Glowcap Seeds").
- **What changes with seeds.** Seeds are worth 0 and do not sell (Market &
  Trading R3), so R7's glow and haul rules hold. But a gathered seed replaces
  a market purchase and grows into a crop worth chits, so the Formulas
  section's "cannot snowball" holds for the MVP only; Farming and Market &
  Trading own the bound on turning seeds into chits. Seeds are `kind: item`;
  Pack's `accepts` already includes `item`, so R4 step 4's `cant_go_there`
  check (made before `room` is read, since `Add` returns only a count, never
  a reason) is a guard, not an expected path.

### States and Transitions

Per player:

| State | Meaning | Interact on a spot |
|---|---|---|
| **No target** | No spot is the arbiter's Interact target (R2) | Not a gather |
| **Targeting (out of range)** | A spot is the target but F3 fails | No rim, no prompt; a press is not sent and shows "Too far" locally (R3) |
| **Targeting (in range, pack full)** | In range, but the client's pack copy has `room` 0 for the spot's `gives` | Rim and dimmed "Pack full"; a press is not sent and shows the No room line (R3) |
| **Targeting (in range)** | Spot is the target, in range, room above 0 | Rim and "E  Gather" (if On Foot, R3); a press sends `Gather` |
| **Request in flight** | `Gather` sent, no reply yet | No prompt; not sent (R6) |
| **Picking up** | An accepted reply within the last `gather_lock_s` of simulation time | No prompt; not sent (R6) |

| From | To | Trigger |
|---|---|---|
| No target | Targeting (out / in range / in range, pack full) | The spot becomes the arbiter's target (R2); range by F3, room by the client's pack copy |
| Targeting (out) | Targeting (in, or in, pack full) | F3 starts to hold |
| Targeting (in, either) | Targeting (out) | F3 stops holding |
| Targeting (in) | Targeting (in, pack full) and back | The client's pack copy's room for the spot's `gives` reaches 0, or rises above it |
| Targeting (any) | No target | Ray leaves the sphere, another offer wins the arbiter, or the spot becomes Empty |
| Targeting (in) | Request in flight | Interact pressed with "E  Gather" shown, or the repeat latch fires (R6) |
| Request in flight | Picking up | Accepted reply |
| Request in flight | No target / Targeting | Refused reply, a session-state change or a disconnect; the target is re-evaluated at once |
| Picking up | No target / Targeting | `gather_lock_s` of simulation time passes; the target is re-evaluated (an emptied spot is no longer a target) |

A refused `Gather` leaves the spot and pack unchanged. The spot's own states
(Full, Partial, Empty) are Home Valley's.

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Home Valley (5) | In / out | Spot list and positions, spot state including `remaining` (for targeting and R4 step 5), `gatherable` definitions (`gives`, `yield`); out: `TakeFromSpot(spotId, p, clockMs)`, back `p` or Already taken | Home Valley |
| Pack (8) | In / out | `Add` into the player's carried pack; its `accepts` (R4 step 4); the client's replicated pack for the Pack full prompt (R3) | Pack (container), Economy (operation) |
| Ore & Item Economy (4) | In / out | `room` (F3), the operation `Add(c, id, n, src)` with `src` = the gathering faucet, which posts the faucet row itself (R6, R10), refusal names (No room, `cant_go_there`) | Economy |
| Accessibility & Options (29) | In | Repeat gather while held (its R7, Alpha) | Accessibility & Options (option), this doc (R6 latch) |
| Tools & Gear (9) | In | Gathering needs no tool and leaves the held tool's state alone (its R5) | Tools & Gear |
| Interact arbiter (owner open, Open Questions 7) | Out | Gathering's candidate offer (spot id, `t_entry`, in range, volume, actionable); the `InteractBlock` mask | Open |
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
| n | int, `count` | 0 to `yield` | calculated | The most the pack can take from this spot; R4 step 5 then sets `p = min(n, remaining)` and passes `p` to `TakeFromSpot` |

**Output Range:** 0 to `yield` (rock 3, stick 5 with MVP values). `n` = 0 is
refused No room before Home Valley is called (R4, step 4); R4 step 5 then
sets `p = min(n, remaining)`.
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
and `aim_s` 2, `t_pick` = 3.5 s and Home Valley's F4 for the MVP rebuild (21
pickups, `d_hop` 15, `d_home` 75, its F4 example) becomes 21 × (3.5 + 3.95) +
39.5 ≈ **196 s**, still under 300 s (recomputed 2026-11-30 with Home Valley's
current inputs, cross-GDD review C8; was 160 s on 18 pickups and `d_home` 50). That bound covers Gathering's own knobs at their maximum
on the MVP layout only: no `tuning.gathering` value alone can raise the
warning. A slow layout (`d_hop` 30, `walk_speed` 2: about 464 s) can, and
Home Valley's F4 warning catches it.
**Example:** see Output Range.

### F3. In range

The `gather_in_range` formula is defined as:

`in_range = h ≤ gather_range_m + slack  AND  |Δy| ≤ gather_height_m + slack`

where `h` = the horizontal (x, z) distance from `p_player` to `c_spot`,
`Δy = c_spot.y − p_player.y`, and `slack` = 0 on the client (the prompt) and
`host_range_slack_m` on the host (R4 step 3).

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| p_player | vector, `m` | inside the valley bounds | calculated (Player Controller's reported position, R8) | The player's position, the point on the ground under the capsule (feet), as Player Controller R8 states |
| c_spot | vector, `m` | in the wild margin | data file (Home Valley layout record) | The spot's centre: the terrain point under the middle of the pile (Home Valley R7 bakes the spot's position; that it is this ground point is asked of Home Valley, Open Questions 20) |
| h | float, `m` | 0 and up | calculated | Horizontal distance |
| Δy | float, `m` | any | calculated | Height of the spot above the feet (negative below) |
| gather_range_m | float, `m` | 1.0 to 5.0 | data file (`tuning.gathering`) | Horizontal reach |
| gather_height_m | float, `m` | 0.5 to 2.5 | data file (`tuning.gathering`) | Largest height difference that still counts |
| host_range_slack_m | float, `m` | 0 to 1.0 | data file (`tuning.gathering`) | Host-only allowance, on both the horizontal and the height test, for the host's position being up to three ticks old at sprint speed |
| in_range | bool | true / false | calculated | Whether a gather may be sent (client) or accepted (host) |

**Output Range:** true or false; checked on the client for the prompt (R3)
and on the host at every `Gather`.
**Why horizontal plus height, not 3D distance.** A 3D distance from the feet
shrinks reach on slopes (2.5 × cos 45° = 1.77 m across a 45° slope) and
counts the player's own height against them. Horizontal reach keeps 2.5 m the
same on any ground, and the height limit stops gathering a pile on a ledge far
above or below.
**Boundaries:** at `gather_range_m` 1.0 the player must stand nearly on the
spot. The host's slack (0.6 m with MVP values: three ticks at Player
Controller's `sprint_speed` 6.2 m/s and 30 Hz, 6.2 × 3 / 30 = 0.62) means a
press the client sent at the edge, even sprinting up to a pile, is never
refused Too far by a slightly stale position; the client's own test (slack 0)
still decides when the prompt shows, so the slack never lets a player
gather from visibly out of reach. In the MVP valley (at most 10° slope) Δy
within reach is at most 0.44 m, so the height test only matters on
hand-placed ledges.
**Example:** player at (0, 0, 0), spot at (2.0, 0.3, 1.0): h = √5 = 2.24 m ≤
2.5 and Δy 0.3 ≤ 1.5, in range. At (2.4, 0, 0.8): h = 2.53 m, out of range on
the client (no prompt), but in range on the host (≤ 3.1).

### F4. Host gather lock in ticks

The `gather_busy_ticks` formula is defined as:

`busy_ticks = max(1, floor((lock_ms − tol_ms) × tick_rate_hz / 1000))`, with
`lock_ms = round(gather_lock_s × 1000)` and `tol_ms = round(busy_tolerance_s × 1000)`

All of it is integer arithmetic. Done in floats it goes wrong on legal
settings: (0.35f − 0.05f) × 30 = 8.9999995, which floors to 8 instead of 9.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| gather_lock_s | float, `s` | 0.1 to 1.5 | data file (`tuning.gathering`) | The client's lock (R6) |
| busy_tolerance_s | float, `s` | 0 to 0.2, and at most half of `gather_lock_s` | data file (`tuning.gathering`) | How much shorter the host's window is than the client's lock (tick rounding, the client's view of the tick lagging) |
| lock_ms, tol_ms | int, ms | 100 to 1,500; 0 to 200 | calculated | The two knobs rounded to whole milliseconds |
| tick_rate_hz | int, Hz | 20 to 60 (Session & Authority; 30 by default) | data file (Session & Authority) | Simulation ticks per second |
| busy_ticks | int, ticks | 1 to 90 | calculated | Fewest ticks between two accepted gathers of one player (R4 step 2) |

**Output Range:** 1 (lock 0.1, tolerance 0.05, 20 Hz: floor(50 × 20 / 1000)
= 1) to 90 (lock 1.5, tolerance 0, 60 Hz); **12** with MVP values
(floor(400 × 30 / 1000)).
**Boundaries:** the `max(1, …)` keeps at most one accepted gather per tick
even at the smallest lock; the half-the-lock cap on the tolerance keeps the
bracket positive.
**Example:** lock 0.35, tolerance 0.05 at 30 Hz: floor(300 × 30 / 1000) =
**9**. MVP values: 12.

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
| spot_target_radius_m | float, `m` | 0.4 to 1.0 | data file | The sphere's radius (R2) |
| ray_ok | bool | true / false | calculated | Whether the ray reaches every spot that F3 calls in range |

**Output Range:** true or false. Validation (Game Data & Tuning) **refuses** a
catalog for which it is false: a spot at the edge of reach that the ray cannot
reach could never be gathered, which is a defect, not a balance choice.
**A free-space check.** F5 ignores terrain covering the lower half of the
ground-centred sphere, Player Controller's `pitch_max` (77°) and eye-height
smoothing over steps. The radius floor of 0.4 m keeps a pile underfoot
aimable within `pitch_max`; level design keeps spots at least
`spot_target_radius_m` from lips and walls (asked of Home Valley, Open
Questions 20).
**Boundaries:** this replaces the earlier `target_ray_m ≥ gather_range_m`,
which passed values that left edge spots unreachable (range 2.5, radius 0.2:
the ray must be at least 2.77 m from a 1.6 m eye to a ground spot).
**Example:** MVP values: √(2.5² + (1.6 + 1.5)²) − 0.6 = √15.86 − 0.6 = 3.98 −
0.6 = **3.38 m ≤ 4.0**, true. At the extremes (range 5.0, height 2.5, radius
0.4, eye 1.6): √(25 + 16.81) − 0.4 = 6.07 m, within the ray's range of 8.0, so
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
  sent; the line "Too far" shows at once (R3), and the prompt appears a step
  later.
- **If the pack is full and the player looks at a pile**: the rim shows with
  a dimmed "Pack full" in place of "E  Gather"; a press sends nothing and
  shows "No room for Rocks" (R3).
- **If the client says in range and the host disagrees** (a stale position):
  the host's slack (F3) absorbs three ticks of sprinting; beyond it, Too far
  is shown.
- **If network jitter brings two presses closer together on the host**: the
  client lock starts at the reply, so the second press reaches the host at
  least a round trip after the window needs; `busy_tolerance_s` covers tick
  rounding (F4). A legitimate press is not dropped.
- **If the game is paused, a waited write runs, or the frame hitches during
  Picking up**: the host's ticks stop or are capped, and the client's lock
  runs on the same simulation time (R6), so it ends no earlier than the
  host's window; the next press is accepted, never a silent Busy.
- **If the reply never comes** (disconnect, session-state change): Request in
  flight ends at the change and targeting resumes (R6).
- **If the first gather after a load comes at once**: the Busy counter starts
  as none and is not saved, so it is accepted.
- **If `TakeFromSpot` or `Add` throws, or the take returns a count other than
  `p`**: R4's staged apply restores the spot and the pack; Internal error,
  logged, nothing changes.
- **If the player walks out of range during the pick-up animation**: nothing
  changes; the take and add happened at the accepted request.
- **If the reply is a refusal**: no pieces lift; the hand plays the
  stop-short and the line shows the reason, or nothing for an unshown reason
  such as Busy (Visual/Audio).
- **If the spot holds fewer units than the pack has room for** (a Partial
  spot with 2 left, room 20): p = 2, the line reads "+2 Sticks" with no
  "(pack full)" (`stoppedByRoom` is false), and the spot is Empty.
- **If the pack's room exactly equals what the spot holds**: the whole spot
  is taken, `stoppedByRoom` is false, the line is the plain "+{p}" form, and
  the next look at a pile shows the Pack full prompt (R3).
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
- **If a spot and a stash are both on the ray**: an in-range offer beats an
  out-of-range one; between two in range the nearest wins, and a stash
  collider beats a spot sphere entered less than `spot_target_radius_m`
  before it (R2).
- **If a dropped unit lies in reach in front of a pile that is out of reach**:
  the in-range unit wins the arbiter, whatever the distances (R2).
- **If the player stands inside a spot's sphere**: `t_entry` = 0 while the
  view points toward the pile's centre, so the spot is the candidate unless a
  collider is hit at distance 0; looking up or away from it, that sphere is
  ignored (R2).
- **If two spot spheres overlap on the ray**: the nearer sphere entry wins;
  at the same entry (both 0), the lower spot id.
- **If the player looks at a stash behind a pile during Picking up**: the
  pile keeps offering (not actionable) and wins if it is nearer, so E does
  nothing until the lock ends; a stash nearer than the pile opens (R2, R6).
- **If a spot fills while targeted**: the prompt stays; the next gather takes
  the full `yield`.
- **If the player is in range but looking away**: no target, no prompt; facing
  the spot is required. There is no auto-target.

**Context**

- **If a panel is open or the player is in Build**: Interact closes the panel
  or leaves Build (Input); it never gathers in the same press.
- **If the player is sprinting**: gathering works; the pick-up animation plays
  over the lowered hands.
- **If Repeat gather while held is on and the player holds E walking between
  piles**: each pile is gathered as its prompt appears; between piles the
  latch is paused, not disarmed. It disarms on release, a refusal other than
  Busy, a "(pack full)" result or the Pack full prompt (R6).
- **If a storm arrives during a pick-up**: no effect; storms do not touch
  spots (Home Valley, R5).
- **If the spot's gatherable or material is retired by a patch**: Home Valley
  removes or remaps the spot (its Edge Cases); Gathering never targets a spot
  the layout no longer has.

**Degenerate strategies checked**

- **Gathering endlessly to fill stashes with rocks**: allowed, accepted and
  uncapped (R7); rocks are worth 0 and the rate is bounded by regrowth (Home
  Valley, F2: about 432 rocks and 720 sticks an hour at most). A stockpile
  softens a later rebuild, which suits Pillar 3.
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
| Home Valley (5) | Hard | Spots, `gatherable` definitions, `TakeFromSpot`, Already taken | Approved |
| Pack (8) | Hard | The pack as the target of `Add`; `accepts` | Approved |
| Ore & Item Economy (4) | Hard | `room` (F3), `Add` (R6), No room, `cant_go_there`, the faucet row (R10) | Approved |
| Player Controller (6) | Hard | View ray, reported position (feet point, R8), `sprint_speed` for the host slack | Approved |
| Input (3) | Hard | Interact, contexts; the arbiter's owner question (its Open Questions 16) | Approved |
| Session & Authority (2) | Hard | Requests, home-action gate, exactly one result per request, simulation ticks, save point (R10) | Approved |
| Game Data & Tuning (1) | Hard | `tuning.gathering`, validation of F5 | Approved |
| Home HUD & Panels (15) | Soft | F2's message time for refusal lines (R5) | Approved |
| Tools & Gear (9) | Soft | Gathering works with any tool or none (its R5) | Approved |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Building (11), Crafting (13) | Soft | Rocks and sticks reaching the pack; the rebuild path (R9) | Approved; both list Gathering upstream (Soft): they take materials from containers, not from this system |
| Home Valley (5) | Soft | `t_pick` for its F4 | Approved: its F4 reads `t_pick` from F2 ("Gathering F2: `gather_lock_s + aim_s`"), matching |
| Home HUD & Panels (15) | Hard | Prompt, result line, refusals | Approved; names Gathering, but its R4 and R6 lag this doc (Open Questions, 21) |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Pick-up events | Designed; both list Gathering |
| Accessibility & Options (29) | Soft | R6's latch for Repeat gather while held | Designed; names Gathering (10); its R7, edge case and criterion 12 describe a different repeat (Open Questions, 22) |

Bidirectional check: Home Valley's Interactions list "Gathering (10) | Out |
Spot list, `TakeFromSpot`, the Already taken refusal, the `gatherable`
definitions", matching. Pack's R2 lists "Gathering adds rocks or sticks from a
valley spot (`Add`, partial)", matching. Ore & Item Economy's Interactions
list Gathering's faucet posting only `p`, matching R4. Player Controller lists
Gathering as a user of the view ray and position, matching. Input lists
Gathering as an owner of Interact's effect, matching. The
systems index (Depends On re-derived 2026-11-30) lists this doc's Hard
upstream rows, matching; Soft rows are kept here only.

## Tuning Knobs

### This system's tuning set: `tuning.gathering`

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `gather_range_m` | float | 2.5 | 1.0 | 5.0 | 0.1 | m | live | Fiddly; the player stands on spots | Gathering from across a path; spots blur together | Same as Pack's `pickup_range_m` (horizontal here: F3) |
| `gather_height_m` | float | 1.5 | 0.5 | 2.5 | 0.1 | m | live | Piles on a gentle slope fall out of reach | Piles on a ledge or down a bank can be taken from the top | About chest height above the feet, and a short step down |
| `host_range_slack_m` | float | 0.6 | 0 | 1.0 | 0.05 | m | live | Edge presses refused Too far after the client showed the prompt (first while sprinting) | A cheating client could gather from visibly out of reach (an honest client's prompt still uses slack 0) | Three ticks at `sprint_speed` 6.2 m/s and 30 Hz (F3); applies to both reach and height |
| `target_ray_m` | float | 4.0 | 2.0 | 8.0 | 0.1 | m | live | The rim appears late, or edge spots cannot be targeted (F5 refuses) | Distant spots flicker as targets out of range | A bit beyond reach so the target is ready as the player arrives |
| `spot_target_radius_m` | float | 0.6 | 0.4 | 1.0 | 0.05 | m | live | Hard to aim at a few sticks | Neighbouring spots steal the target | About the size of a pile of up to five sticks (playtest the stick pile: Open Questions, 10) |
| `gather_lock_s` | float | 0.5 | 0.1 | 1.5 | 0.05 | s | live | Pick-up feels weightless; requests stream | Gathering feels sluggish | Long enough to read the animation |
| `busy_tolerance_s` | float | 0.1 | 0 | 0.2 | 0.05 | s | live | Tick rounding or a lagging client tick drops legitimate presses as a silent Busy | A cheating client could gather a little faster | Three ticks at 30 Hz covers tick rounding and the client's tick lag (F4) |
| `aim_s` | float | 0.5 | 0 | 2 | 0.1 | s | restart (validation only) | F2 under-states the pick time | F2 over-states it | An estimate for F2 and Home Valley's F4 warning; no gameplay rule reads it |
| `result_text_s` | float | 1.0 | 0.5 | 3.0 | 0.1 | s | live | The "+3 Rocks" line is missed | A stale line lingers (a new one replaces it: R5) | One beat after each pick; accepted "+{p}" lines only, every other line uses Home HUD F2 (R5) |

**Constraints:** F5 (`target_ray_m` reaches every spot F3 calls in range;
validation refuses otherwise); `busy_tolerance_s ≤ gather_lock_s / 2` (F4);
`spot_target_radius_m < eye_height` (holds by the ranges, 1.0 < 1.4; it
keeps the eye out of a sphere on level ground).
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
| `sprint_speed` | Player Controller | F3 (sizing `host_range_slack_m`) |
| `eye_height`, `pitch_max` | Player Controller | F5 |
| `tick_rate_hz` | Session & Authority | F4 |
| `msg_min_s` (through F2's `t_msg`) | Home HUD & Panels | R5 (refusal and "(pack full)" lines) |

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
| "+3 Rocks" result | Short line beside the crosshair, fully visible for `result_text_s`, then gone (a fade, if any, sits inside the last 0.2 s) | None beyond the pick sound | Home HUD & Panels |
| Pack stopped the take (`stoppedByRoom`: units left on the spot) | Same as accepted, plus the "(pack full)" line | A softer, duller final clack | This doc |
| No room (host, or a local press on the Pack full prompt) | The reach stops short and returns (host refusal) or does not start (local); line "No room for Rocks" | A muted thud | This doc |
| Already taken, host Too far | The reach stops short and returns; line "Already taken" / "Too far" | A faint scrape | This doc |
| Local Too far (out of range, R3) | No reach (nothing was sent); line "Too far" | None | This doc |
| Busy, Malformed, Internal error, Not now, Paused (no line) | The reach stops short and returns | None | This doc |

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
  pile was not all taken before the player wonders; the Pack full prompt says
  it before the press.
- **Never silent.** Outside the lock, every press on a targeted pile either
  sends (and ends in a result or the stop-short) or shows a local line (Too
  far, No room). During the lock the pick-up animation is the feedback; there
  is no press buffer (creative director's ruling).
- **Playtest questions:** does gathering the 83 units of a rebuild (28 rock,
  55 stick) feel like a pleasant stroll (target) or a chore? Measure the time
  against Home Valley's F4 (about 143 s of gathering). Can a new player find
  gather spots without hunting, given they look like the valley's own rocks
  and sticks (criterion 27)? If not, the fix is the art-director's (placement
  and a far cue), not a glow.

## UI Requirements

- **Prompt:** "E  Gather" near the crosshair, shown only under R3's
  conditions (target, in range, On Foot, not in flight or picking up, room
  above 0); a shown "E  Gather" always means the press will be sent. With
  `room` 0 the same place shows a dimmed "Pack full" (no key label). The key
  label follows the player's binding and device (Input).
- **Result line:** beside the crosshair only (R5's table): the `gather_ok`
  and `gather_ok_packfull` lines, the refusals "No room for …", "Already
  taken", "Too far" (local or host), "Can't go there" (Alpha), plus Session &
  Authority's "Saving…" and "Can't do that here". A new line replaces the old;
  accepted lines last `result_text_s`, all others Home HUD F2's `t_msg`. The
  prompt and the result line sit in separate rows (Home HUD's feedback line
  under the crosshair), so a prompt returning after the lock never overlaps
  a line still showing. Plain words, no icons alone; the material name
  carries the meaning, not a colour.
- **Pack box:** the Home HUD's pack box updates its fill (Pack); no extra
  gathering counter.
- **No map, no spot timers** (Home Valley, UI Requirements).
- **Localisation:** each row of R5's table is one whole-line string-table
  template with plural categories and the item's display name ("+1 Stick",
  "+3 Sticks"); `gather_ok_packfull` carries "(pack full)" in its own text
  ("+1 Stick (pack full)"), never as a suffix added to `gather_ok`. Leave room
  for longer words: the longest form must fit at the smallest UI scale.

📌 **UX Flag, Gathering**: this system has UI requirements. In Pre-Production,
run `/ux-design` for the Home HUD (prompt and result line) **before** writing
epics; it should share the interaction prompt pattern with Pack's pick-up and
the stash and workbench prompts (the arbiter: Input, Open Questions 16).
Pack's prompt names the item ("E  Pick up [item] × n"); Gathering's does
not, since the pile shows what it is (an exception for the pattern spec,
Open Questions 5).

## Cross-References

| Document | Section | What this doc relies on |
|---|---|---|
| `design/gdd/game-concept.md` | Recovery from failure; Onboarding curve | Rocks and sticks always come back; Gathering and Crafting own the rebuild path |
| `design/gdd/home-valley.md` | R4, R5, F2, F4, Edge Cases, Visual/Audio | Spots, `TakeFromSpot`, Already taken, regrowth, supply, rebuild gather time reading `t_pick`, no collision on spots, the cream rim |
| `design/gdd/pack.md` | R2, R4, R5a | Gathering adds to the pack; pick-up reach 2.5 m; the home discard of rock and sticks (R7) |
| `design/gdd/ore-and-item-economy.md` | R6, R10, R11, F3 | `Add`, `accepts`, faucet posts `p`, the discard sink, rock and stick (stack 20, worth 0), `room` |
| `design/gdd/player-controller.md` | R7, R8; `sprint_speed`, `eye_height`, `pitch_max` | View ray; reported feet position; host slack sizing; F5 |
| `design/gdd/input.md` | Action table; R4; Open Questions 16 | Interact; panels and Build consume it; the arbiter's owner |
| `design/gdd/session-and-authority.md` | R4, R5, R10, F1; intent table | Requests, exactly one result, owner reasons, home-action gate, save point, ticks |
| `design/gdd/home-hud-and-panels.md` | R4, R6, F2 | Prompt and feedback line; message time for refusal lines |
| `design/gdd/tools-and-gear.md` | R5 | Gathering needs no tool and leaves the held tool alone |
| `design/gdd/accessibility-and-options.md` | R7 | Repeat gather while held (R6) |
| `design/gdd/storms.md` | R6 | An unroofed stash is emptied (Edge Cases, stripping before a storm) |
| `design/gdd/market-and-trading.md`, `design/gdd/farming.md` | R3; R2 | Seeds are worth 0 and do not sell; seed spots (Later-tier additions) |
| `design/art/art-bible.md` | Sections 1, 2, 4, 5, 6 | Matte gatherables, valley calm, cream rim, hands |

## Acceptance Criteria

**QA lens applied** (`lens-qa-lead.md`, in-session) against Sections C, D and
E as written, re-run by the 2026-11-29 design review and rewritten after its
re-review (`qa-lead` agent). Values are written as offsets from the tuning
keys so a tuning change does not break a criterion; the MVP value follows in
brackets. Logic criteria assert result kinds and template keys, not on-screen
text, and drive `TryGather`, the targeting code and the client lock directly
through their injected seams (R2, R4, R6). Timings are in simulation ticks at
30 Hz unless stated. Criteria 6, 9, 10, 11, 14, 15, 16, 17b, 18, 19, 20, 21,
23b and 27 cross into dependencies.

1. **GIVEN** a full rock spot (`yield` [3]) in range and an empty pack,
   **WHEN** Interact is pressed, **THEN** the pack holds `yield`
   `material.rock`, the spot is Empty, and the result is `gather_ok` with
   p = `yield`. *(Integration with Home Valley and Pack)*
2. **GIVEN** a pack whose only stick slot holds `stack_max` − 1 [19] and
   whose other slots hold full stacks of other ids, **WHEN** a full stick spot
   is gathered, **THEN** the slot holds `stack_max`, the spot holds
   `yield` − 1 [4] (Partial), and the result is `gather_ok_packfull` with
   p = 1, `stoppedByRoom` true. *(Logic)*
3. **GIVEN** a pack whose slots all hold full stacks of other ids, **WHEN**
   `TryGather` runs on a full rock spot, **THEN** it is refused `no_room`
   (template `gather_no_room`) and the spot still holds `yield`. *(Logic)*
4. **GIVEN** an Empty spot, **THEN** it is not targeted and no prompt shows;
   **GIVEN** a pack with room for rock and `TryGather` called directly for
   that spot, **THEN** it is refused Already taken and nothing changes.
   *(Logic)*
5. **GIVEN** the player's reported feet position and a spot centre at the same
   height, **WHEN** the horizontal distance is `gather_range_m` − 0.1, and
   again exactly `gather_range_m`, **THEN** "E  Gather" shows; at
   `gather_range_m` + 0.1 no prompt shows, a press sends nothing and shows
   `gather_too_far` locally. `TryGather` called at `gather_range_m` +
   `host_range_slack_m` − 0.1 [3.0 m] is accepted, and at `gather_range_m` +
   `host_range_slack_m` + 0.1 [3.2 m] refused Too far. **GIVEN** a spot at
   `gather_range_m` − 0.5 horizontal, **THEN** it is in range at
   Δy = +(`gather_height_m` − 0.1) and at Δy = −(`gather_height_m` − 0.1),
   and not in range (client) at ±(`gather_height_m` + 0.1). *(Logic)*
6. **GIVEN** a static test collider on the `InteractBlock` mask between player
   and spot, **WHEN** the player looks at the spot through it, **THEN** the
   spot is not targeted and no prompt shows. **GIVEN** instead a trigger
   collider, a second player's capsule, or the player's own capsule in the
   same place, **THEN** the spot is targeted. *(Integration with physics;
   Building's walls use the same mask)*
7. **GIVEN** offers fed to the arbiter with a fake `t_block`: a stash collider
   at 1.0 m and an in-range spot sphere entered at 2.0 m, **THEN** the stash
   wins; a stash at 1.5 m and a spot entered at 1.2 m (less than
   `spot_target_radius_m` before it), **THEN** the stash wins; a stash at
   2.5 m and a spot entered at 1.2 m (more than `spot_target_radius_m`
   before it), **THEN** the spot wins; the same three with a workbench give
   the same results; an in-range dropped unit at 2.0 m and an out-of-range
   spot entered at 1.0 m, **THEN** the unit wins. *(Logic; tests the arbiter
   rule, whose owner is open: Open Questions 7)*
8. **Client lock.** **GIVEN** an accepted reply at simulation time 0, **WHEN**
   Interact is pressed on another full spot in range at `gather_lock_s` × 0.5,
   **THEN** no request is sent; at `gather_lock_s` + one tick it is sent.
   **GIVEN** a request in flight, **WHEN** Interact is pressed again, **THEN**
   nothing is sent. **GIVEN** a refused reply, **WHEN** Interact is pressed in
   the next frame, **THEN** the request is sent. **GIVEN** Picking up, **WHEN**
   Interact is pressed on a stash nearer than the pile, **THEN** the stash
   opens. *(Logic)*
8b. **Host lock.** **GIVEN** an accepted gather at tick T, **WHEN**
   `TryGather` runs for the same player at T + `busy_ticks` − 1, **THEN** it is
   refused Busy with no line; at T + `busy_ticks` [12] it is accepted.
   **GIVEN** a freshly built session (as after a load), **WHEN** the first
   `TryGather` runs at tick 0, **THEN** it is accepted. *(Logic)*
8c. **Lock through a pause or hitch.** **GIVEN** an accepted reply, **WHEN**
   the session is paused for 2 s of wall time during Picking up and then
   resumed, **THEN** the client's lock ends `gather_lock_s` of ticking time
   after the reply, and the next press is accepted (not Busy). The same holds
   when one frame of 0.5 s is capped at `max_ticks_per_frame`. *(Integration
   with Session & Authority)*
9. **GIVEN**, in turn, the session in Loading, in Launching Run, At Home with
   a waited write pending, At Home paused, and In Run, **WHEN** a `Gather` is
   sent, **THEN** it is refused Not now, Saving, Saving, Paused and Wrong place
   respectively, nothing changes, and only Saving ("Saving…") and Wrong place
   ("Can't do that here") show a line. *(Integration with Session &
   Authority)*
10. **GIVEN** an accepted gather of p units and a fault-injection hook in the
    save writer, **WHEN** the process is killed (a) before the save point's
    snapshot is queued, (b) while it is being written, and (c) after the
    write is confirmed, and the game restarts each time, **THEN** (a) neither
    the spot nor the pack changed, (b) either neither changed or the spot
    lost p and the pack gained p, never one without the other, and (c) the
    spot lost p and the pack gained p. *(Integration with Session & Authority
    R10 and Save & Load)*
11. **GIVEN** a pack-limited gather (room 1 on a full stick spot), **THEN** the
    ledger holds exactly one new row for it, from `Add` with the gathering
    faucet as source and count 1 (not `yield`), and Gathering posts no row of
    its own. *(Integration with Ore & Item Economy)*
12. **GIVEN** F1, **THEN** yield 3 and room 0 gives 0; room 1 gives 1; room 17
    gives 3; yield 5 and room 4 gives 4; yield 20 and room 25 gives 20.
    **GIVEN** a Partial stick spot with `remaining` 2 and room 20, **WHEN**
    `TryGather` runs, **THEN** p = 2, the result is `gather_ok` with
    `stoppedByRoom` false, and the spot is Empty. *(Logic)*
13. **GIVEN** `tuning.gathering` MVP values and the MVP layout fixture
    (`d_hop` measured as 15, `walk_speed` 3.8), **WHEN** the catalog loads,
    **THEN** F2 reports `t_pick` 1.0 s and rates 0.61 (rock) and 1.01 (stick)
    units/s (± 0.01), and Home Valley's F4 reports 115.4 s (± 0.1) with no
    warning. **GIVEN** a slow layout fixture (`d_hop` 30) and `walk_speed` 2,
    **THEN** Home Valley's F4 warning is raised. *(Config/Data, golden test)*
14. **GIVEN** a panel open, **WHEN** Interact is pressed while looking at a
    spot, **THEN** the panel closes, no prompt was shown and nothing is
    gathered. **GIVEN** Build, **THEN** no prompt shows, Build is left and
    nothing is gathered. **GIVEN** a frozen context (Launching Run), **THEN** no
    prompt shows and nothing is sent. *(Integration with Input)*
15. **GIVEN** the hammer equipped, and again bare hands, **WHEN** a spot is
    gathered, **THEN** the gather succeeds and the held state is unchanged
    afterwards (hammer still equipped and Ready; hands still empty).
    *(Integration with Tools & Gear)*
16. **GIVEN** the player sprinting tangentially past a spot at
    `gather_range_m` − 0.5, **WHEN** Interact is pressed as the prompt shows,
    **THEN** the gather is accepted (not Too far) and sprint continues.
    *(Integration with Player Controller)*
17. **GIVEN** Repeat gather while held **off** and two full spots in range
    side by side, **WHEN** E is held for 3 × `gather_lock_s` while the aim
    sweeps from the first to the second, **THEN** exactly one gather happens
    (the first spot) until E is released and pressed again. *(Logic)*
17b. **GIVEN** Repeat gather while held **on** and three full spots about
    `d_hop` apart, **WHEN** the player presses E once, keeps it held and walks
    from pile to pile, **THEN** exactly three gathers happen with no further
    press, one as each pile's prompt appears; between piles no request is sent
    and no "Too far" line shows. **WHEN** E is released before the third pile,
    **THEN** no third gather happens until a fresh press. **GIVEN** a pack with
    room for only part of the second pile, **THEN** the "(pack full)" result
    disarms the latch and the third pile is not gathered. Holding E on a stash
    opens it once only. *(Integration with Accessibility & Options)*
18. **GIVEN** a targeted spot in range On Foot, **THEN** the cream rim and
    "E  Gather" show; **GIVEN** room 0, the rim and a dimmed "Pack full" show;
    out of range, during Request in flight (held open by a test harness that
    delays the reply), Picking up, in Build, with a panel open and frozen,
    neither shows. With Interact rebound to F, the prompt reads "F  Gather".
    A retained screenshot of each state is in `production/qa/evidence/`. *(UI)*
19. **GIVEN** an accepted rock gather with room 1 on a full rock spot, **THEN**
    the hand animation plays, one piece leaves the pile and the other pieces
    stay visible; a refused gather plays the stop-short with no pieces moving.
    Retained screenshots in `production/qa/evidence/` and the art-director's
    sign-off. **AND** the rock clack, stick knock, the duller pack-full clack,
    the No room thud and the Already taken scrape each play on their event,
    and ten repeated picks do not all play the same pitch (audio log).
    *(Visual)*
20. **GIVEN** a full valley, an empty pack, an empty stash, no tools and no
    home, starting at the primary arrival point's player spawn, **WHEN** each
    of three testers who know the layout gathers Home Valley F3's rebuild need
    (MVP: 28 rocks, 55 sticks), **THEN** each takes `valley_gather_time_max_s`
    [300 s] or less of play, timed (Home Valley's criterion 32).
    *(Integration, documented playtest)*
21. **GIVEN** a development player build on the reference machine (ADR-0007) with a test
    harness that refills spots and bypasses the lock, **WHEN** 1,000 gathers
    are applied, **THEN** the 95th percentile of the `Gathering.Apply`
    profiler marker (`TryGather` and step 6, excluding the save snapshot) is
    under 0.1 ms, and the per-frame targeting cost (R2) with the layout's spot
    count (MVP: 24 rock + 24 stick) is under 0.05 ms at the 95th percentile.
    *(Integration, documented performance run; ADVISORY until first measured on
    the reference machine (ADR-0007))*
22. **GIVEN** a gather accepted at time 0, **THEN** the `gather_ok` line is
    fully visible until `result_text_s` (± 1 frame) and gone after it; a
    second accepted gather within that time replaces the line rather than
    adding one; a No room line stays Home HUD F2's `t_msg` (at least
    `msg_min_s`). A retained screenshot shows one line after two quick
    gathers. *(UI)*
23. **GIVEN** a pack of only gathered rocks and sticks, **THEN** its haul worth
    is 0. *(Integration with Ore & Item Economy)*
23b. **GIVEN** the same pack, **THEN** the pack does not glow; a retained
    screenshot is in `production/qa/evidence/`. *(Visual)*
24. **GIVEN** two spot spheres on the view ray entered at 1.8 m and 2.1 m,
    **THEN** the nearer is the target; **GIVEN** a spot whose sphere is
    entered at `target_ray_m` + 0.1, **THEN** nothing is targeted; **GIVEN**
    the eye inside a sphere and the view pointing toward its centre, **THEN**
    that spot is targeted with `t_entry` 0, and pointing away from it, it is
    not; **GIVEN** the eye inside two spheres, **THEN** the lower spot id is
    the target. *(Logic)*
25. **GIVEN** a targeted Partial spot, **WHEN** a `RegrowTo` hook refills it to
    Full while targeted and it is then gathered, **THEN** the full `yield` is
    requested and taken (pack room allowing). *(Logic)*
25b. **GIVEN** the player in range but looking away from the spot, **THEN** no
    prompt shows. *(Logic)*
26. **GIVEN** a catalog with `target_ray_m` 2.5, `gather_range_m` 2.5,
    `gather_height_m` 1.5, `spot_target_radius_m` 0.4 and `eye_height` 1.6,
    **WHEN** it loads, **THEN** validation refuses it naming F5; **GIVEN** MVP
    values, **THEN** F5 passes (3.38 ≤ 4.0). **GIVEN** `busy_tolerance_s` 0.3
    with `gather_lock_s` 0.5, **THEN** validation refuses it (more than half
    the lock). **GIVEN** at 30 Hz: lock 0.5 and tolerance 0.1, **THEN** F4
    gives 12; lock 0.35 and tolerance 0.05 gives 9; lock 0.1 and tolerance
    0.05 gives 1. *(Logic)*
27. **GIVEN** five testers new to the game, each set down at the primary
    arrival point and told only "gather some sticks", **THEN** each makes a
    first gather within 30 s without help. *(Integration, documented
    playtest; ADVISORY: a failure goes to the art-director, Open Questions 11)*
28. **GIVEN** `TryGather` with a spot id the layout does not have, **THEN** it
    is refused Malformed by Gathering, with no line, and Home Valley is not
    called. *(Logic)*
29. **GIVEN** a request that fails several checks at once, **THEN** the first
    in R4's order is returned: within `busy_ticks` and out of range gives
    Busy; out of range with a full pack gives Too far; a full pack on an
    Empty spot gives No room. *(Logic)*
30. **GIVEN** a test `Add` that throws, and separately a test `TakeFromSpot`
    that returns p − 1, **WHEN** `TryGather` runs, **THEN** the spot's
    `remaining` and the pack are exactly as before, the request is refused
    Internal error and the fault is logged. *(Logic)*
31. **GIVEN** the client's pack copy with room 0 for rock, **WHEN** the player
    targets a rock spot in range and presses Interact, **THEN** "Pack full"
    shows in place of "E  Gather", no request is sent and `gather_no_room`
    shows. **GIVEN** a stale copy showing room above 0 while the host's pack
    is full, **THEN** the request is sent and refused No room. *(Logic)*
32. **GIVEN** a pack that does not accept `material` (a test container),
    **WHEN** `TryGather` runs on a rock spot, **THEN** it is refused
    `cant_go_there` and the spot is untouched. *(Logic; needed before Alpha's
    seeds)*
33. **GIVEN** every R5 template in each shipped language at its longest plural
    form, **THEN** it fits on one line at the smallest UI scale; a retained
    screenshot of the longest is in `production/qa/evidence/`. *(UI)*
34. **GIVEN** a solo development build, **WHEN** a gather is accepted, **THEN**
    the pack box shows the new count within 2 ticks of the press (Game Feel,
    "Instant"). *(Integration)*

## Open Questions

| # | Question | Owner | Target |
|---|---|---|---|
| 1 | **Closed 2026-11-29.** Home Valley's F4 reads `t_pick` from F2. | Home Valley owner | Done |
| 2 | **Closed 2026-11-29.** The systems index row 10 lists Input. | `/map-systems` (producer) | Done |
| 3 | Should later destinations have gatherables (loose rubble on asteroids, plants on planets)? Out of the MVP; the request shape already allows other spot owners. | Designer | Tier 1a planning |
| 4 | **Closed 2026-11-29** by Accessibility & Options R7 (repeat gather while held); its wording is Open Questions 22. | Accessibility & Options | Done |
| 5 | The shared interaction prompt and the arbiter's ranking (R2) across Gathering, Pack, Stash and Crafting belong in one interaction-patterns spec, including Gathering's prompt not naming the item. | ux-designer | `/ux-design` for the Home HUD |
| 6 | Co-op: two players on one spot already resolve by arrival order; per-player packs need Economy's ADR-0003 amendment (Economy, Open Questions 10). | network-programmer | Before Tier 2a |
| 7 | Who owns the client-side Interact arbiter (R2's ranking, the `InteractBlock` mask)? Raised to Input (its Open Questions 16), owner to be named by the technical director. | Technical director / Input owner | Before epics |
| 8 | **Closed 2026-11-29.** Player Controller R8 reports the feet point. | Player Controller owner | Done |
| 9 | **Closed 2026-11-29.** Economy R7: a valley spot's units are not in the world. | Ore & Item Economy owner | Done |
| 10 | Is `spot_target_radius_m` 0.6 right for a stick pile of five? | Designer | First playable |
| 11 | Gather spots look like the valley's scenery by design (Home Valley, art bible Section 6). If criterion 27 fails, legible placement or a far cue (not a glow) is the art-director's fix. | art-director | First playable |
| 12 | **Closed 2026-11-29.** Pack's `accepts` includes `item`, which covers seeds. | Pack / Farming owners | Done |
| 13 | **Closed 2026-11-29.** Building, Visual Feedback & Lighting and Audio list Gathering; Accessibility & Options numbers it 10. | Their owners | Done |
| 14 | **Closed 2026-11-29.** Home Valley shows Already taken beside the crosshair. | Home Valley owner | Done |
| 15 | **Closed 2026-11-29.** Session & Authority R5: owning systems return their own reasons. | Session & Authority owner | Done |
| 16 | **Closed 2026-11-29.** Home Valley R5 runs regrowth after the frame's requests, matching Session & Authority R4. | Home Valley and Session & Authority owners | Done |
| 17 | **Closed 2026-11-29.** Pack's pick-up uses this horizontal reach and height limit. It has no host slack; whether it takes `host_range_slack_m` too is Pack's call (Open Questions 23). | Pack owner | Done |
| 18 | **Closed 2026-11-29.** Economy R10: renewable, bounded. | Ore & Item Economy owner | Done |
| 19 | Economy names faucet sources in prose ("gathering faucet"); no source id exists. Economy R10 should give a closed list of source and destination ids (for example `gathering`, `mining`, `crafting`, `death`, `storm`, `discard`, `world`); Gathering then cites the id (R4 step 6, criterion 11). Economy's Gathering row (its Interactions, R10 note) still shows `Add(pack, …, n, …)` with the rest left on the spot; it should read `Add(pack, gives, p, gathering)` with `p` already within `room`. Its F3 boundary line ("Mining and Gathering treat it as `no_room`") should add that a `cant_go_there` from `accepts` is checked first, and its `cant_go_there` reason should name a caller of `Add`. | Ore & Item Economy owner | Next Economy revision |
| 20 | **Closed 2026-11-29.** Home Valley's layout record now gives the ground point and the lip clearance, and its Edge Cases say Gathering refuses an unknown spot id. Original text: Home Valley R7 bakes each spot's "position"; F3 and F5 take it as the terrain point under the middle of the pile. Home Valley should say so, and keep spots at least `spot_target_radius_m` from lips and walls. Its Edge Cases also say Session & Authority refuses an unknown spot id as Malformed; Gathering refuses it itself (R4 step 1). | Home Valley owner | Next Home Valley revision |
| 21 | **Closed 2026-11-29**, except one leftover: Home HUD R4, R6 and F2 now match. Its Visual/Audio table still says "Cream rim at the crosshair" (the rim goes on the pile). Original text: Home HUD & Panels R4 says an out-of-range press "gets the owner's 'Too far'", puts the rim "at the crosshair" and uses plain nearest-hit; R6 shows "+3 Rock". Gathering now shows "Too far" locally without sending (R3), puts the rim on the pile, ranks offers (R2) and uses "+3 Rocks", the Pack full prompt and per-line durations (R5). Home HUD should align. | Home HUD & Panels owner | Before the Home HUD UX spec |
| 22 | **Closed 2026-11-29.** Accessibility & Options R7 now describes the repeat latch (its edge case and criterion 12 were not re-checked). Original text: Accessibility & Options R7, its edge case (repeat stops when "the spot empties"; "release and press again") and its criterion 12 ("three gathers on a spot with 3 rocks") assume one unit per press. Gathering takes the whole spot, so that reading makes the option do nothing. They should describe R6's latch: armed by a press, sends whenever "E  Gather" shows while held, paused (not disarmed) with no prompt, disarmed on release, a refusal other than Busy, "(pack full)" or the Pack full prompt. | Accessibility & Options owner | Before Alpha |
| 23 | Pack's pick-up shares F3's reach but has no host slack, so "every Interact has the same reach" fails at the edge for a sprinting player. Pack may take `host_range_slack_m` (or its own). | Pack owner | Next Pack revision |
| 24 | Registry: `host_range_slack_m` is now 0.6 (range 0 to 1.0, also applied to height); `spot_target_radius_m` range 0.4 to 1.0; `gather_busy_ticks` is in whole milliseconds with output 1 to 90 (`tick_rate_hz` 20 to 60); `gather_in_range` (F3) is not in the registry. | `/design-system` registry pass | Next registry update |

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
    rebuild 24 rock, 47 stick, 18 pickups (now 28 rock, 55 stick, 21 pickups, F4 ≈ 143 s, Home Valley OQ15); `d_hop` 15 m; F4 ≈ 115 s; worst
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
    the ledger row comes from `Add(pack, gives, p, gathering faucet)` alone.
16. The host lock is counted in ticks (F4: 12 at 30 Hz), shorter than the
    client's lock by `busy_tolerance_s` (0.1 s); the client lock runs from the
    reply.
17. Reach is horizontal (2.5 m) plus a height limit (1.5 m), with a host
    slack (F3); F5 replaces the old ray constraint and is a validation
    refusal.
18. Held E: no repeat by default; Accessibility & Options R7's repeat is
    specified in R6 (superseded by 19).

### Decisions taken in the re-review revision (2026-11-29, autonomous mode)

Each the creative director's ruling or the reviewers' recommended option
under the designer's standing approval.

19. Repeat gather while held is a latch: armed by a press, sends whenever
    "E  Gather" shows while E is held, paused (not disarmed) when no prompt
    shows, disarmed on release, a refusal other than Busy, "(pack full)" or
    the Pack full prompt (creative director, D1).
20. The client lock runs on simulation time, so a pause, waited write or
    hitch cannot produce a silent Busy.
21. Step 6 is staged: a throwing call or a mismatched take restores both
    sides; `TakeFromSpot` takes `clockMs`.
22. An accepted reply carries a Gather result (`spotId`, `gives`, `p`,
    `stoppedByRoom`); "(pack full)" means `p < remaining`.
23. The arbiter ranks in-range offers above out-of-range ones, lets any
    surface offer beat a volume offer entered within the sphere's radius,
    and breaks ties by spot id; Gathering keeps offering, not actionable,
    during its lock.
24. An out-of-range press shows a local "Too far" without sending; the rim
    stays in-range only (creative director, D3, keeping the earlier ruling).
25. With no room, the prompt reads "Pack full" and a press shows the No room
    line without sending (creative director, D4).
26. Every R5 row is one whole-line template; accepted lines last
    `result_text_s`, all others Home HUD F2's `t_msg`.
27. F4 is integer arithmetic in whole milliseconds; `tick_rate_hz` 20 to 60.
28. `host_range_slack_m` 0.6 m (three ticks at sprint), applied to height
    too; `spot_target_radius_m` 0.4 to 1.0; F5 stated as a free-space check.
29. Not taken: a press buffer during the lock; a rim out of range.
