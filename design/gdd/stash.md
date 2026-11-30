# Stash

> **Status**: Approved (lean re-review 2026-11-29: APPROVED; every blocker of the first review resolved, cross-doc items settled in Storms, Building, Economy, Save & Load and Pack)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-30 (ADR-0007 accepted: AC 50 now names the reference machine (ADR-0007)); 2026-11-30 (designer's architecture decision 5: removing a stash that holds items is refused, "Empty it first"; R9, Open Questions 2 closed); 2026-11-30 (cross-GDD review r3 W2: Crafting downstream row Hard, matching Crafting's upstream row); 2026-11-30 (gate-concern fixes, cross-GDD review r2: Save & Load downstream row Soft; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review C3: `ExposedStashes` and the launch line count the hammer rack (R12, AC 53); C1: `reserved_slots` applies `restart`); 2026-11-29 (design review revisions: Unpack button states and sequence input, the salvage crate (R11), an open-topped crate, F1 rebased on Asteroid World's yield, F2 beat floor, named refusals, acceptance criteria rewritten)
> **Last Verified**: 2026-11-29
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 5 (Home is the scoreboard), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 1 is served by rules: the haul stays in the pack until the player unpacks it at a stash in one press, with a count-up that is the run's payoff (R5, R6, F2). Pillar 5 by contents shown on the piece in the world, ore glossy and bright (R8, F3), not only in a panel. Pillar 3 by an unsheltered stash losing everything to a storm through the one clearing call (R7), with the shelter line shown every time the panel opens. Pillar 2 by that line and by shelter being visible from outside. No anti-pillar crossed: nothing decays, no timer. Keeping the haul in the pack to dodge storms is allowed and has a cost (Edge Cases). Re-checked after the 2026-11-28 revision with Home HUD & Panels (count-up runs fast while held, never skipped): the payoff is kept and never becomes a wait; APPROVED stands.

## Summary

The Stash is the storage piece the player builds: a 24-slot box that holds ten
ore of a kind per slot, plus rocks, sticks, tools and canisters. Walking up and
pressing E opens it beside the pack; one press of Unpack empties the run's haul
into it while its worth counts up, and its contents pile up visibly in the
world. It is safe only under a roof: an unsheltered stash loses everything in
it to a storm.

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Building, Ore & Item Economy, Pack, Save & Load, Session & Authority, Input`

## Overview

A stash is a built piece (`piece.stash.stick`, placed by Building) that holds a
container (Ore & Item Economy, R4): 24 slots, each holding ten ore of one kind
(stack scale 10) or 200 rocks or sticks, accepting every holdable kind (ore,
material, item, tool, gear). The player builds as many as they like. Using one
(Interact, E) opens the **stash panel**: the stash's slots, the pack and the
tool slots side by side, the stash's worth, and a "Sheltered" or "Not
sheltered" line. Stacks move with Quick Move or a click; **Unpack** moves the
haul and the rocks and sticks in one press, the payoff moment after a run, played out one ore at
a time with the stash's worth counting up.

As a system, Stash owns: the container fields on stash piece definitions, the
panel and its moves (every move is Economy's `Move` inside an accepted
request), the Unpack action, how a stash's contents are shown in the world,
the container-clearing call Storms uses on a stash that is unsheltered or
destroyed (ADR-0003, Decisions 3 and 6), and the take-only **salvage crate**
that shows Save & Load's `salvage` part at home (R11). It never decides whether a stash is
sheltered (Building's `IsSheltered`) or when storms happen (Storms). Every
container is saved keyed by its piece's id (ADR-0003, Decision 3; Save &
Load's `containers` part).

Without the stash there is no safe place for the haul: Pillar 3's line "the
stash and home are untouched" by death would have nothing behind it, the pack
would be the only container, and the haul would have nowhere to become visible
wealth (Pillar 5; Economy R10: "a stash visibly filling with ore").

## Player Fantasy

**Framing: both.** The player uses the stash directly (open, unpack, take
out), and under it sits the container model they never see as data.

**Creative-director lens applied** (`lens-creative-director.md`, in-session):

1. **"Home safe."** *Moment:* the player walks in from the ship with a glowing
   pack, stands at the stash under the amber roof and presses Unpack: the
   ore goes in one piece at a time and the worth counts up, 1,240 … 1,610, and
   the crate in the world fills with glinting ore. *Pillar 1: "Every system
   exists to make loot more desirable or getting it home more tense."* Asks of
   the design: one press to unpack, a count-up that is the run's payoff, and
   nothing else competing on screen (art bible, Section 7).
2. **"A hoard you can walk past."** *Moment:* three stashes along the hall's
   wall, two brimming with amber and teal, one with rocks; the player sees how
   rich they are without opening anything. *Pillar 5: "Wealth is something you
   see and walk through, not a number."* Asks of the design: contents shown in
   the world, ore piles glossy and bright against matte rock.
3. **"Under the roof, or gone."** *Moment:* the forecast shows a storm, and the
   player drags the new stash under the roof before it hits. *Pillar 3: "It
   looks friendly and colourful; it plays seriously."* Asks of the design: the
   shelter line in the panel, a real loss when ignored.

**Chosen: 1, "Home safe", with 2 as what lasts** (logged). The core hypothesis
says unpacking at home must be "satisfying enough to make the player go
straight back out"; that moment lives here. Framing 3 holds through the
shelter rule (Building, R8) and Storms, which this doc supports but does not
own.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session; Section 6
row *Economy*: economy-designer primary, systems-designer and game-designer
supporting).

- **economy-designer.** The stash is where ore piles up after the MVP's
  accepted ceiling (Economy, R10); it must make that pile visible, not a
  number. Capacity matters: a stash that fills in three runs forces a new
  stash every evening; one that never fills hides growth. Warns: no sink lives
  here except the storm (a preventable loss).
- **systems-designer.** Every move is Economy's `Move` (no new operation);
  Unpack is a list of `Move`s in one request, all in one snapshot. The storm
  clearing call must be the only way Storms touches a container. Warns: a
  stash destroyed while its panel is open, and co-op moves on a shared stash.
- **game-designer.** The decisions here are small: which stash, under which
  roof, and what to take out for the next run (canisters, a spare drill). The
  big moment is the unpack. Warns: if the haul went straight into a stash at
  extraction, the walk home to the stash and the unpack would vanish.

**Tensions put to the decision** (autonomous: recommended taken, logged):
(a) the haul stays in the pack at extraction and the player unpacks at a stash
(chosen) or it is deposited automatically; (b) removing a non-empty stash stays
refused (chosen, Building R6) or moves its contents into the pack; (c) no sort
button in the MVP (chosen).

**R1. What a stash is.** A stash is a piece whose definition carries a
`container` block (Building, R3). In the MVP there is one stash piece,
`piece.stash.stick`. When Building places it, Building creates an empty
container with the id of the piece and the fields below; when the piece goes,
the container goes in the same step (ADR-0003, Decision 3). The one exception
is a piece felled by a storm: inside one `AdvanceTo` its container outlives
the piece until Storms' next step calls `ClearStash(pieceId, remove: true)`
(R7), which accepts the id of a piece already out of the model. A stash's
container is `shared` (Economy, R4): every player at home may use it.

**R2. Container fields (owned here, on the piece definition).**

| Field | MVP value | Range | Meaning |
|---|---|---|---|
| `container.slots` | 24 | 1 to 200 (Economy, R4) | Slots in the stash |
| `container.stack_scale` | 10 | 1 to 100 | 10 ore of a kind per slot; 200 rocks or sticks |
| `container.accepts` | ore, material, item, tool, gear; `good` from Tier 2b | Economy's holdable kinds | Everything a player can hold |

These are Economy's provisional values, adopted. With them one stash holds 240
ore pieces; with room left for rocks, sticks, tools and canisters it fills in
about 12 to 13 successful runs (F1).

**R3. Opening the panel.** Interact on a stash piece (the view ray hits its
collider; Player Controller) opens the **stash panel** (Input: Panel context;
the cursor is freed, movement stops) when the distance from the player's
reported position to the **nearest point of the piece's collider** is at most
`stash_reach_m` (2.5 m). The interaction prompt ("[Interact key]  Open
stash", the glyph of the bound key, never a fixed "E") shows only within
reach; Interact on a stash the view ray hits beyond reach is refused **Too
far** (`too_far`, Pack's reason code, reused) on the HUD's feedback line.
Nothing else refuses opening, at home. There are no stashes on a run.
Interact, Back or Open Pack closes it (Back first clears a selection, R4). The
panel (in Home HUD & Panels' shared frame, R10 there) shows, top to bottom:

1. Title "Stash", then "Sheltered" or "Not sheltered" (Building's
   `IsSheltered` for this piece), always.
2. This stash's worth (Economy, F5) in the run's fixed-width digits.
3. The stash's 24 slots as rows (art bible, Section 7: icon, tier mark, count,
   worth), then any overflow slots, marked "Over capacity".
4. Beside it, the pack's 16 slots (Pack) and the 3 tool slots (Tools & Gear).
5. The Unpack button (R5), the message line and the hint strip (UI
   Requirements).

**Stash's refusal reasons** (reason-code ids the rules return and the tests
assert; display names are UI text): `too_far` (Pack's, reused), `pack_empty`
(Pack empty), `nothing_to_unpack` (Nothing to unpack), `stash_full` (Stash
full), `stash_gone` (The stash is gone), plus Economy's `no_room`,
`cant_go_there`, `not_enough`, `not_empty` and Session & Authority's own
(Saving, Paused, and so on). A partial Unpack is not a refusal: it is accepted
with the message "Stash full: some left in the pack".

**R4. Moving stacks.** Every move is one `Move` request (Economy, R6) checked
by Session & Authority's home-action gate (Refused: Saving while a waited
write is pending, and so on). At request time the authority also checks that
the named stash still exists (else `stash_gone`, never Malformed: a storm can
remove it in the same tick) and that the player is within `stash_reach_m` of
it (else `too_far`). The panel only ever names its own stash.

- **Quick Move** (F, or Shift + click: Input) on a slot moves the whole stack
  to the other side, routed by kind: stash → pack for ore, materials and
  items; stash → tool slots for a tool; pack or tool slot → stash. Whatever
  does not fit stays (Economy, F3); if nothing moved, **No room**
  (`no_room`). On an **overflow slot**, Quick Move first moves the stack into
  this stash's own indexed slots (Economy's one same-container exception),
  then any rest to the pack. A **gear** stack has no carried slot in the MVP
  (the pack refuses gear: Economy, Edge Cases), so it stays in the stash:
  Quick Move or Alternate Click on it is refused **Can't go there**
  (`cant_go_there`). No MVP gear item exists; the rule is there for the kind.
- **Alternate Click** (right mouse or G) moves **one unit**, routed the same
  way.
- **Click** (or Confirm on a focused slot) **selects** a slot: it gets a
  selected mark distinct from the focus rim (a thicker inner border plus the
  word "Selected" in its row, not colour alone). Click or Confirm on the
  other side's area then moves the whole stack there, as Quick Move does;
  see below for a kind the clicked area does not accept. Click on another
  slot of the same side moves the selection there. Back, Unpack or closing the
  panel clears a selection. On the carried side the destination is the area
  clicked, the pack column or the tool slots; a kind that area does not accept
  (a tool on the pack, ore on the tool slots) is refused `cant_go_there`. There is no drop onto a chosen slot (Economy:
  `Move` has no target slot).

Moves are never refused for shelter: an unsheltered stash still works.

**R5. Unpack.** The panel's **Unpack** button (Confirm, Enter) sends one
`Unpack(stashId)` request: a `Move` of every pack slot holding **ore** into
this stash, in pack slot order, then of every pack slot holding a
**material** (rock, stick), in pack slot order, each moving what fits; ore
goes first so a rock slot never takes the last room from a gild. Items
(canisters) stay in the pack, ready for the next run. Tool slots are never
unpacked (tools are not haul). All moves land in one change list and one
snapshot (Economy, R6: a list of operations in one request, partial success
allowed). If ore or materials qualify but nothing fits: refused **Stash full**
(`stash_full`), nothing changes; if some fits: what fits moves and the panel
says **"Stash full: some left in the pack"**.

The button has one state at a time, recomputed on every change list:

| Pack holds | Button | Label / message | Focus when the panel opens |
|---|---|---|---|
| Nothing | Greyed (focusable, announces its reason) | "Pack empty" (`pack_empty`) | First stash row |
| Only items (canisters) | Greyed (focusable) | "Nothing to unpack" (`nothing_to_unpack`) | First stash row |
| Any ore or material | Live | "Unpack" | Unpack |
| (after an Unpack that left some) | Live while ore or materials remain | "Unpack" | Stays on Unpack |

A greyed button sends nothing; Confirm on it repeats its reason on the message
line.

Presentation then plays the **unpacking sequence** (art bible, Section 7;
Home HUD & Panels R11 owns the screen, including hiding the forecast for its
length): each moved ore unit flies into the stash one after another with a
small pop, and the stash's worth counts up from its old to its new value,
stepping by each ore's own worth on its beat, over F2's time. Rocks and
sticks move with the first beat, uncounted (worth 0). **The "+N" readout**
(decided 2026-11-29 by the designer, Open Questions 11): during the count-up
the panel shows "+N" beside the stash's worth, where N is the worth this
Unpack added (the new worth minus the old), counting up with it and ending on
the full amount. It shows the worth this Unpack moved, so a split unpack
shows each part's own "+N". **Input during the
sequence:** every request-sending action (moves, Unpack) is ignored until it
ends. A **fresh press** of Confirm, Click, Quick Move or Alternate Click made
after the sequence starts runs it `unpack_fast_mult` times faster (Home HUD &
Panels) while held; the Enter that started it does not count until released
and pressed again. Back, Interact and Open Pack are close actions, not speed
keys: they close the panel, which ends the presentation at once (the model
changed already). No key skips the sequence outright (art bible, Section 7, designer's decision 2026-11-26;
revised 2026-11-28 with Home HUD & Panels). The sequence is presentation
only: the model changed at once.

**R6. The haul at extraction stays in the pack.** At the end of a run, Run
Flow places the haul in the player's pack (it is already there) and the
player arrives home with it; it is saved in `carried` from the next save point
(ADR-0003, Decision 3). Stash's position on Pack's Open Question 2 and
ADR-0003's "Stash and Run Flow decide" is **the pack**: the walk to the stash
and the unpack are the payoff (core hypothesis). Storms resolve before the
haul is placed (ADR-0003, Decision 6), so a storm during the run never touches
the haul.

**R7. Shelter and storms.** Stash never decides shelter; it reads Building's
`IsSheltered(pieceId)` for the panel line only. There is no world cue for
shelter beyond the roof itself being visible from outside (art bible,
Section 6). Storms uses one call, owned here:

`ClearStash(pieceId, remove)`: `Clear(container, storm)` (Economy, R6: every
slot, overflow included, into the storm sink), and when `remove` is true (the
piece was destroyed) `Remove(container)` too, in the same step. It accepts the
id of a piece already out of the model (R1). Storms calls it inside
`AdvanceTo` for every unsheltered stash still standing (`remove` false) and
every stash Building reports fallen (`remove` true) (ADR-0003, Decision 6).
Storms makes the same call for the hammer rack, the other container piece
(Tools & Gear R13); it clears the container keyed by that piece id.
Nothing else ever clears a stash. The salvage crate (R11) is not a piece and
never receives this call.

**Which shelter counts.** A stash's shelter for a storm is its shelter at the
**start** of that storm, before any damage: a stash whose roof falls in a
storm keeps its contents that storm and is Not sheltered from then on. Building's
`ApplyStorm` returns it as `StormResult.shelteredAtStart`, and Storms R6 step
3 clears only a stash whose `shelteredAtStart` is false (done 2026-11-29).

**R8. Contents shown in the world.** Every stash shows what it holds on the
piece itself, so the home displays its wealth (Economy, R10; art bible,
Section 1, principle 3: "Home brightens with wealth"). The crate is
**open-topped** (no lid), so its contents read from outside with the panel
shut. Each filled slot is a fixed place in the crate (a 4 × 6 layout for 24
slots); it shows `shown_models` (F3) small models of its item: glossy,
saturated ore, each ore tier with its own silhouette (not colour alone);
matte rocks and sticks; a tool laid flat. Empty slots are bare. Overflow slots
have no place in the crate (panel only). A stash piece definition whose
`container.slots` differs from its crate layout's place count fails
validation. The display updates in the same tick as every change list.

**R9. Removing a stash.** Building refuses removal while the container holds
anything (**Empty it first**; Building, R6; ADR-0003, Decision 3). Stash keeps
that refusal: the contents are never moved into the pack, which could
overflow it (decided 2026-11-30 by the designer, Open Questions 2).

**R10. Many stashes, one each.** Each stash is independent: no linked or
shared inventory between stashes. Building's costs may draw from stashes within
12 m (Building, R4), and Crafting may too, by their own rules; Stash adds no
such link itself. The player should know the consequence: a cost paid there
takes from the pack first, then from **any** stash in range, sheltered or not,
nearest first, so a build or a refine can spend saved ore from a stash the
player was not thinking about. Stash shows each take on the piece (R8, the
model count drops in the same tick); showing "N from stash" in Building's
ghost and Crafting's panel is recommended to those owners (2026-11-29), not
required here.

**R11. The salvage crate.** Save & Load's `salvage` part (Save & Load, R2 and
R5: items a removed piece's container could place nowhere at load) is shown at
home as a **salvage crate** beside the primary arrival point whenever it holds
anything; it disappears when empty and is never built, placed or removed by
the player. Stash owns its presentation and its take rules:

- Interact within `stash_reach_m` opens the same panel frame titled
  "Salvage", prompt "[Interact key]  Open salvage". No shelter line, no Unpack
  button; its worth (Economy, F5) shows.
- **Take only.** Quick Move, Alternate Click and Click move out of it, routed
  as R4 (to the pack, a tool to the tool slots). Nothing ever moves into it:
  a move with the crate as target is refused **Can't go there**
  (`cant_go_there`).
- It is not a stash piece: never a cost source for Building R4 or Crafting R5,
  never cleared by storms (`ClearStash` names pieces only), never counted in
  F1.
- It shows its contents in the world by F3, laid out in rows of 6 places as
  many as its slots need.

`salvage` is an Economy container (settled by Economy R4, 2026-11-29: the
fixed container id `salvage`, unlimited take-only slots outside the 1 to 200
range), so R11's moves answer to `Move` and `TakeSlot` like any container.

**R12. The exposed-stash warning at launch** *(decided 2026-11-29 by the
designer, Open Questions 9)*. Stash offers Run Flow one read, `ExposedStashes`:
every container piece a storm can empty that holds anything (an indexed or
overflow slot filled) and is not sheltered (Building's `IsSheltered`), **the
hammer rack included** (Tools & Gear R13; decided 2026-11-30 by the designer,
cross-GDD review C3, option a). It returns the number N of such stash pieces
and whether the hammer rack is one of them. When either is non-zero, Run
Flow's launch prompt (its R2) shows one line in the warning style: "N stashes
are exposed and hold items" ("1 stash is exposed and holds items" for one);
with the rack too, "N stashes and the hammer rack are exposed and hold items"
("1 stash and the hammer rack …" for one); the rack alone, "The hammer rack
is exposed and holds the hammer". It is information only: it never refuses
or delays a launch. The salvage crate (R11) is never counted.

### States and Transitions

**A stash container** (Economy's container states apply to its slots):

| State | Meaning |
|---|---|
| **Empty** | No filled indexed slot and no overflow slot; Building may remove the piece (Economy's `Remove` refuses `not_empty` otherwise) |
| **Holding** | At least one filled slot, indexed or overflow |
| **No empty slot** | Every indexed slot filled. Room is still per id: a kind already held in a slot below its cap still fits; a new kind places 0. "Full" is a test per id (Economy, F3), not a state |
| **(Removed)** | The piece went: by player removal when Empty, by a storm (`ClearStash` with remove), or by Save & Load R5 when a patch retired the piece type (its contents moved per Save & Load) |

**The stash panel:**

| From | To | Trigger |
|---|---|---|
| Closed | Open | Interact on a stash in reach, At Home |
| Open | Unpacking (presentation; requests ignored, R5) | Unpack accepted with at least one ore moved (rocks and sticks only: no sequence, the panel stays Open) |
| Unpacking | Open | Sequence ends; or a storm empties this stash (the sequence stops) |
| Open, Unpacking | Closed | Interact, Open Pack, or Back with no selection; session Frozen; the stash's piece is removed by a storm (notice: "The stash was lost in the storm"); another player removes the (empty) stash (co-op later; notice: "The stash was taken down") |

A storm resolving while the panel is open (at home, `AdvanceTo` on a tick)
updates the rows at once; if it cleared the stash the rows empty, the worth
shows 0, and the panel stays open (Home HUD & Panels, R12).

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Building (11) | In | Stash pieces; container created and removed with the piece; `IsSheltered`; removal refused while not empty | Building |
| Ore & Item Economy (4) | Both | `Move`, `Clear(storm)`, `Remove`; F3 room; F5 worth; refusal names | Economy |
| Pack (8) | Both | The pack's slots beside the stash; `Move` both ways; Unpack | Pack (container), Stash (panel moves) |
| Tools & Gear (9) | Both | Tool slots beside the stash; `Move` of tools | Tools & Gear (container), Stash (panel) |
| Storms (14) | Out | `ClearStash(pieceId, remove)` | Stash; Storms calls it |
| Run Flow (22) | In | The haul stays in the pack at extraction (R6) | Run Flow (provisional) |
| Save & Load (7) | Both | Out: `containers` keyed by piece id. In: the `salvage` part, shown as the salvage crate (R11); retired stash pieces removed at load (R5 there) | Save & Load stores; Economy's slot format; Stash the crate's presentation and take rules |
| Asteroid World (16) | In (formula only) | `expected_yield` for F1 | Asteroid World |
| Session & Authority (2) | In | Request path, home-action gate, save point after each move | Session & Authority |
| Input (3) | In | Interact, Quick Move, Click, Alternate Click, Confirm, Back; Panel context | Input |
| Player Controller (6) | In | View ray, reported position | Player Controller |
| Home HUD & Panels (15) | Out | Panel data, unpacking sequence | Home HUD owns the look |
| Visual Feedback & Lighting (25), Audio (26) | Out | Change lists for the world display; unpack beats | Presentation |
| Crafting (13) | Out (soft) | Stashes as possible cost sources or output targets, by Crafting's rules | Crafting |
| Farming (later tier), Market & Trading (later tier) | Out (soft) | Stashes in range as cooking sources (Farming); stashes as sell sources and destinations, chits shown in the world (Market & Trading) | Their owners; Stash's display rule (R8, F3) covers chits when they exist |

## Formulas

**Systems-designer and economy-designer lenses applied**
(`lens-systems-designer.md`, in-session): every variable at its minimum,
maximum and 0; capacity checked against the run's pacing. No feedback loop:
the stash stores, it never produces. Worth is Economy's F5 and moved counts
are Economy's F3; neither is restated.

### F1. Hauls to fill a stash (design check)

The `stash_runs_to_fill` formula is defined as:

`ore_per_run = min(pack_slots, Y / success_rate)`, where `Y = Σ over ore ids expected_yield(id)` (Asteroid World, F3)

`ore_slots = max(0, slots − reserved_slots)`

`runs_to_fill = (ore_slots × stack_max_ore × stack_scale) / ore_per_run` and `attempts_to_fill = runs_to_fill / success_rate`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| slots | int, `count` | 1 to 200 | data file (stash `container.slots`) | Stash slots |
| reserved_slots | int, `count` | 0 to 20 | data file (`tuning.stash`, report only; 4) | Slots expected to hold rocks, sticks, tools and canisters rather than ore |
| stack_max_ore | int, `count` | 1 (Economy: every ore's `stack_max` is exactly 1) | data file (Economy) | Ore per slot at stack scale 1 |
| stack_scale | int, `count` | 1 to 100 | data file (stash `container.stack_scale`) | Multiplier on the slot cap (Economy, F2) |
| pack_slots | int, `count` | 8 to 40 | data file (Pack) | Most ore one run can bring |
| Y | float, `count` | 0 to 40 | calculated (Asteroid World, F3: the sum of `expected_yield` over ore ids; 11.21 with the MVP layout) | Ore pieces brought home per attempted run, deaths included |
| success_rate | float, `share` | 0.1 to 1 | data file (Economy, `pacing_success_rate`; 0.7) | Share of runs that extract |
| ore_per_run | float, `count` | 0 to 40 | calculated | Ore pieces per successful run |
| runs_to_fill | float, `count` | 0 to 200,000; undefined when ore_per_run is 0 | calculated | Successful runs to fill one stash's ore slots |
| attempts_to_fill | float, `count` | as above ÷ success_rate | calculated | Attempted runs to fill it (Economy prices in attempts, `H_attempt`) |

**Output Range:** with MVP values Y = 11.21, ore_per_run = min(16, 11.21 /
0.7) = min(16, 16.01) = 16 (a successful run fills the pack), ore_slots = 24 −
4 = 20, runs_to_fill = 200 / 16 = **12.5 successful runs**, attempts_to_fill =
**17.9 attempts**. A validation warning (not a refusal) is raised when
`runs_to_fill` falls outside `runs_to_fill_min` to `runs_to_fill_max` (5 to
40): below 5, stashes flood and the home fills with crates; above 40, a stash
never visibly fills. Mixed ore kinds leave up to six slots part-filled, and
refining down straight into a stash (Crafting R5: ten sunstone into thirty
gild, one slot into three) fills it sooner; the check is an estimate.
**Boundaries:** ore_per_run is 0 when Y is 0 (a layout with no ore): F1
reports "no ore yield" and raises no band warning, never a division by 0.
`reserved_slots ≥ slots` gives ore_slots 0 and runs_to_fill 0, which warns. A
stash of 1 slot and scale 1 with reserved 0 gives 1/16 and warns.
**Example:** a designer drops `stack_scale` to 3: 20 × 3 / 16 = 3.75 → warning.

### F2. Unpacking time

The `unpack_time` formula is defined as:

`t_unpack = min(ore_moved × unpack_step_s, unpack_max_s)`; when `ore_moved ≥ 1`, each ore's beat is `beat = t_unpack / ore_moved`; when `ore_moved = 0` there is no sequence and no beat

Held, the presentation runs `unpack_fast_mult` times faster, so the shown beat
is `beat / unpack_fast_mult`. **Pop floor:** when the shown beat is below
`unpack_min_beat_s`, consecutive ore are grouped, `g = ⌈unpack_min_beat_s /
shown beat⌉` ore per pop, so pops are `g × shown beat` apart (never under the
floor) and each steps the count by its group's summed worth; every ore still
lands and is counted, and the length is unchanged.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| ore_moved | int, `count` | 0 to `pack_slots` (16 in the MVP; up to 40 by Pack's range) | calculated (the Unpack change list) | Ore units moved |
| unpack_step_s | float, `s` | 0.05 to 0.3 | data file (`tuning.stash`) | Time per ore when few are moved (0.12) |
| unpack_max_s | float, `s` | 1 to 8 | data file (`tuning.stash`) | Longest sequence (4.0) |
| unpack_fast_mult | float, `count` | Home HUD & Panels' range (4) | data file (Home HUD & Panels) | Speed while a fresh press is held |
| unpack_min_beat_s | float, `s` | 0.02 to 0.1 | data file (`tuning.stash`) | Shortest time between pops (0.04: above one 60 fps frame) |
| t_unpack | float, `s` | 0 to `unpack_max_s` | calculated | Length of the unpacking sequence at normal speed |

**Output Range:** 0 (no ore: rocks and sticks move silently with the change
list, no sequence) to 4.0 s. A full MVP pack of 16 ore: 16 × 0.12 = **1.92
s**, one pop every 0.12 s; held, 0.48 s with a shown beat of 0.03 s, below the
0.04 s floor, so g = 2: 8 pops 0.06 s apart.
**Boundaries:** with a later 40-slot pack the cap holds the sequence at 4.0 s
(40 × 0.12 = 4.8 → 4.0), a beat of 0.1 s; held, 0.025 s → g = 2, pops 0.05 s
apart. At the range's extreme (16 ore, `unpack_max_s` 1, held): a shown beat
of 0.0156 s → g = 3, pops 0.047 s apart.
**Example:** 9 ore → 1.08 s, one pop every 0.12 s.

### F3. Models shown per slot

The `stash_shown_models` formula is defined as:

`shown = 0` if the slot is empty, else `max(1, ceil(display_models_max × count / cap))`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| count | int, `count` | 0 to cap | calculated | Units in the slot |
| cap | int, `count` | 1 to 99,900 | calculated (Economy, F2: `stack_max × stack_scale`) | The slot's stack cap |
| display_models_max | int, `count` | 1 to 10 | data file (`tuning.stash`) | Models drawn for a full slot (5) |
| shown | int, `count` | 0 to `display_models_max` | calculated | Models drawn in that slot's place |

**Output Range:** 0 to `display_models_max` (5 in the MVP). One ore shows one
model; 10 ore (full) shows 5; 20 rocks of 200 shows 1 (so does every rock
count up to 40: materials read coarsely, accepted for the MVP, Open Questions
10).
**Boundaries:** a count above the cap (an over-cap slot after a patch lowered
the cap; not the same as an overflow slot, which has no place in the crate,
R8) is clamped to `display_models_max`. With Save & Load's reference home of 40
stashes of 24 slots the home draws at most 4,800 small models at the MVP value
(9,600 at the knob's maximum of 10), instanced (Visual/Audio). The number of
stashes has no cap of its own; Building's piece limit bounds it.
**Example:** 6 gild in a slot: ceil(5 × 6 / 10) = 3.

## Edge Cases

**Systems-designer lens applied** to Sections C and D as written; every case
found is included.

**Moving**

- **If Quick Move from the stash meets a full pack**: what fits moves; if
  nothing does, No room. Ore needs an empty pack slot each (one per slot).
- **If a tool is Quick Moved from the stash with the tool slots full**: No
  room; a tool never enters the pack (Can't go there is never shown for this:
  the move targets the tool slots).
- **If two players move the last unit of a stack in one tick** (co-op later):
  arrival order; the second gets Not enough [item] or moves nothing.
- **If a move is attempted during a waited write**: refused Saving (Session &
  Authority); the panel says "Saving…" and the player tries again. Unpack is
  refused the same way.
- **If a storm removes the stash in the same tick as a move or Unpack**: the
  storm resolves first or second by arrival order (Session & Authority, R4);
  a request that finds the stash gone is refused `stash_gone`, never
  Malformed (R4).
- **If an overflow slot exists**: under Save & Load R5 a container whose type
  now has fewer slots has its stacks beyond moved out at load, so a stash has
  no overflow slot in normal play. Economy's contract still allows one (Economy,
  Edge Cases); if one exists it is listed after the slots, marked "Over
  capacity", can be moved out (Quick Move tries this stash's indexed slots
  first, R4), never into. Settled 2026-11-29: Save & Load R5 governs for a
  stash, and Economy's Edge Cases agree (overflow slots stay only on carried
  containers).
- **If a gear stack is in the stash**: it stays; moving it out is refused
  `cant_go_there` (R4). No MVP gear item exists.

**Unpack**

- **If the pack is empty**: the button is greyed "Pack empty"; **if it holds
  only canisters** (tools are in the tool slots, never the pack): greyed
  "Nothing to unpack" (R5's table).
- **If the stash fills part-way through**: ore first, then materials, each in
  pack slot order; what fits moves, the rest stays, and "Stash full: some left
  in the pack" shows.
- **If nothing fits**: refused `stash_full`, nothing changes, the rows that did
  not fit flash once (an outline with Reduce motion).
- **If Enter is held from the press that started Unpack**: it does not speed
  the sequence and cannot resend Unpack (requests are ignored while it plays,
  R5); a fresh press after the start speeds it.
- **If the game is killed during the unpacking sequence**: the move was one
  snapshot before the sequence began; on reload the ore is in the stash.
- **If a storm resolves during the sequence** and clears this unsheltered
  stash: the rows empty at once and the sequence stops; the panel stays open
  (Home HUD & Panels, R12); the storm report says what was lost (Storms).

**Storms and pieces**

- **If the stash's piece falls in a storm while its panel is open**: the panel
  closes with "The stash was lost in the storm"; the container is cleared and
  removed by `ClearStash` (R7), after the piece left the model (R1).
- **If a stash is on open ground** (a one-piece structure, Building R2): it is
  never sheltered; the panel always says Not sheltered.
- **If a roof over a stash falls in a storm**: shelter counts as it stood at
  the start of the storm (R7), so the stash keeps its contents that storm and
  is Not sheltered from then on; the panel shows it. Storms R6 step 3 reads
  Building's `shelteredAtStart` for this (done 2026-11-29).
- **If a stash goes unsheltered while the player is on a run**: the next storm
  resolves at the end of the run and empties it; the player sees it in the
  storm report on arrival. Storms' preview names it at home before launch,
  and the launch prompt warns "N stashes are exposed and hold items" (R12;
  the hammer rack is named in the same line when it is exposed too).

**Data**

- **If a save holds an item the catalog no longer knows**: Save & Load
  removes it and shows its notice (Save & Load, R5).
- **If a patch retires the stash piece type**: Save & Load R5 moves its
  contents into other containers in ascending piece id, then the pack (no run
  marker), then the salvage crate (R11); nothing is destroyed.
- **If a patch changes `container.stack_scale`**: slots above the new cap keep
  their counts (Economy, Edge Cases) and show `display_models_max` models.
- **If the salvage part holds items**: the salvage crate stands beside the
  primary arrival point (R11); it is never emptied by a storm and never pays a
  cost.

**Degenerate strategies checked**

- **Many small stashes everywhere**: allowed; each costs a piece and each needs
  a roof. Visual clutter is the player's choice.
- **A stash sealed in a one-cell box** (Building calls it intended): safe, and
  its contents are hidden from outside unless a doorway shows them. Accepted
  for the MVP; whether shared halls should be cheaper per stash than sealed
  boxes is Building's tuning.
- **Keeping the haul in the pack at home to dodge storms**: carried items are
  never hit by storms, so this works. The pack still glows (Economy), so some
  wealth shows; the real cost is pack slots at the next launch, the death
  sink on that run, and Building's pack-first cost order spending that haul
  before any stash. Accepted: a choice with a cost.
- **Unsheltered stash used as a quick dump before a storm**: loses everything;
  the panel says Not sheltered every time it opens.
- **Draining an exposed stash through Building's 12 m cost draw before a
  storm**: allowed and harmless; it spends what would be lost.
- **The storm is not a balance sink.** Shelter is visible and checked every
  time the panel opens, so a careful player loses nothing. The storm punishes
  carelessness; nobody should tune it expecting it to drain ore. Ore piles up
  without limit after the MVP's ceiling (about one more full stash every 18
  attempts, F1); the lasting sink is Economy's Open Question 1.
- **A full pack at home before the first stash exists**: Pack refuses a drop
  at home, and a stash needs 4 rock and 8 stick, so a pack of 16 rock (or 16
  ore after a run, with no rock or stick) cannot build one: a soft-lock.
  Settled 2026-11-29 by a home discard of rock and sticks (Pack R5a; Open
  Questions 8): the player discards rock or sticks and gathers the cost. A
  pack of only ore and items can discard only canisters beyond
  `canister_carry` (Pack R5a, Open Questions 13); the rest is spent or carried
  on the next run.

## Dependencies

### Upstream (this system depends on)

Statuses are the systems index's on 2026-11-29.

| System | Hard / soft | Interface | Status |
|---|---|---|---|
| Building (11) | Hard | Stash piece, container lifecycle, `IsSheltered` (and the pre-damage shelter R7 needs), removal rule | Designed |
| Ore & Item Economy (4) | Hard | Container contract, `Move`, `Clear`, `Remove`, reason codes, F2, F3, F5 | Approved |
| Pack (8) | Hard | The pack's container beside the stash; `too_far` | Designed |
| Save & Load (7) | Hard | `containers` part; `salvage` part (R11); R5's removal at load | Approved |
| Tools & Gear (9) | Soft | Tool slots in the panel | Designed |
| Session & Authority (2) | Hard | Requests, home-action gate, save points | Approved |
| Input (3) | Hard | Interact, panel actions | Approved |
| Player Controller (6) | Soft | View ray, position | Approved |
| Asteroid World (16) | Soft (F1 only) | `expected_yield` | Designed |
| Home HUD & Panels (15) | Soft | The shared panel frame, `unpack_fast_mult`, the screen during the sequence | Designed |
| Game Data & Tuning (1) | Hard | The stash piece's `container` fields, `tuning.stash`, validation | Approved |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Storms (14) | Hard | `ClearStash(pieceId, remove)`; shelter as at the storm's start (R7) | Designed (step 3 reads `shelteredAtStart`, 2026-11-29) |
| Run Flow (22) | Hard | The haul stays in the pack (R6) | Designed: agrees (Run Flow's run-end order and its Stash row) |
| Home HUD & Panels (15) | Hard | Panel data, unpacking sequence | Designed |
| Crafting (13) | Hard | Stashes as sources or targets, by its rules | Designed |
| Save & Load (7) | Soft | Salvage crate presentation and take rules (R11); Stash depends on Save & Load (upstream row), not the reverse | Approved |
| Visual Feedback & Lighting (25), Audio (26) | Soft | World display, unpack beats | Designed |
| Farming, Market & Trading (later tiers) | Soft | Stashes as sources, destinations, chit display | Designed |

Bidirectional check (2026-11-29): Ore & Item Economy's container table lists
the stash (Stash, 24, 10, all kinds), matching R2, and asks Stash to show
contents in the world, met by R8. Building places the stash piece, creates and
removes its container, and refuses removal while not empty, matching R1 and
R9; its Dependencies rows list Stash, current (2026-11-29). Pack lists Stash
in Interactions and Dependencies, matching; its Open Question 2 is answered
by R6. Tools & Gear lists the tool slots beside the stash, matching. Save & Load
lists Stash as owner of `containers` and of the salvage crate's presentation,
met by R11. Storms calls `ClearStash`, matching, and its step 3 reads `shelteredAtStart`
(R7). Run Flow keeps the haul in the pack, matching R6. Home HUD &
Panels R10 to R12 match R3 to R5. The systems index (Depends On re-derived 2026-11-30) lists this doc's Hard
upstream rows, matching; Soft rows are kept here only. Asteroid World and Home HUD & Panels, Soft here, left the
index row on 2026-11-30 (Home HUD & Panels depends on Stash).

## Tuning Knobs

### This system's tuning set: `tuning.stash`

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `stash_reach_m` | float | 2.5 | 1.0 | 5.0 | 0.1 | m | live | Fiddly to open | Opens through walls of a busy hall | Same reach as every Interact |
| `unpack_step_s` | float | 0.12 | 0.05 | 0.3 | 0.01 | s | live | The count-up blurs | Unpacking drags | A full pack in about 2 s |
| `unpack_max_s` | float | 4.0 | 1 | 8 | 0.5 | s | live | Big hauls flash past | A huge haul keeps the player waiting | Caps future bigger packs |
| `unpack_min_beat_s` | float | 0.04 | 0.02 | 0.1 | 0.01 | s | live | Pops merge into a buzz | Grouped pops lose the one-per-ore feel | Above one 60 fps frame (F2) |
| `display_models_max` | int | 5 | 1 | 10 | 1 | count | live | Fullness unreadable | Render cost in big homes | Reads empty, some, half, most, full |
| `reserved_slots` | int | 4 | 0 | 20 | 1 | count | restart (report only) | F1 over-states fill time | F1 under-states it | Rocks, sticks, a tool and canisters usually sit in a stash |
| `runs_to_fill_min` / `runs_to_fill_max` | float | 5 / 40 | 1 / 10 | 20 / 200 | 1 | count | live | Warns too rarely | Warns on sane stashes | F1's warning band, in successful runs |

**Constraint:** `runs_to_fill_min < runs_to_fill_max`; `16 × unpack_step_s ≤
unpack_max_s` (a full MVP pack is never capped; 16 × 0.12 = 1.92 ≤ 4.0);
`unpack_min_beat_s < unpack_step_s`. `w_haul` (the old F1 estimate, 600 / 15)
is removed: it was derived from H, so F1 only confirmed its own input.

### Knobs on definitions (the stash piece)

| Field | Value | Range | Apply (`limits.piece`, Game Data & Tuning R1) | Rationale |
|---|---|---|---|---|
| `container.slots` | 24 | 1 to 200; must equal the crate layout's place count (R8) | `restart` (a lowered capacity needs Save & Load's overflow rule, never a live clamp) | Economy's provisional value; F1 gives 12.5 successful runs |
| `container.stack_scale` | 10 | 1 to 100 | `restart` (as `container.slots`) | Ten ore of a kind per slot |
| `container.accepts` | all holdable kinds | Economy's kinds | — (frozen: a list of kinds) | A stash takes anything |

### Knobs owned elsewhere (pointed to, not duplicated)

| Knob | Owner | Used here in |
|---|---|---|
| Stash piece cost, storm stats | Building | R1 |
| `pack_slots` | Pack | F1 |
| `pacing_success_rate` | Ore & Item Economy | F1 |
| `expected_yield` | Asteroid World (F3) | F1 |
| `stack_max`, `worth` | Ore & Item Economy | F1, F3, R3 |
| `unpack_fast_mult` | Home HUD & Panels | R5, F2 |

## Visual/Audio Requirements

**Art-director lens applied** (`lens-specialists.md`, Visual/Audio row; art
bible Sections 1, 3, 6, 7). Optional for Economy; written because the stash is
the home's hero object.

- **Section 3:** the stash is "the strongest built silhouette and the easiest
  to read: a clear box form", with no roof of its own; the roof over it is
  visible from outside.
- **Section 1, principle 3, "Home brightens with wealth":** filled slots show
  their ore (F3, R8): faceted, glossy, saturated; rocks and sticks matte. A
  full stash of tier 3 ore is the brightest thing in the valley.
- **Section 7, Unpacking:** "the pack empties into the stash piece one ore at a
  time"; one number, the stash worth, counts up in fixed-width digits "with the
  same small pop per ore"; "nothing else is on screen while it plays".
- **Section 7, Stash panel:** "Sheltered" / "Not sheltered" at the top, then
  rows of icon, tier mark, count, worth.
- **Section 6:** whether the stash is under a roof can be seen from outside.

| Event | Visual | Audio |
|---|---|---|
| Panel opens | The open-topped crate's contents catch a short glint (no lid: R8); slate panel slides in | Soft wooden knock |
| Move into or out of stash | Item model appears in or leaves its slot place | Soft stone or wood set |
| Unpack, each ore (or pop group, F2) | Ore arcs from the pack into its slot place; worth ticks up by its worth. Reduce motion: the ore fades into its slot place, no arc | The run's pop, rising slightly in pitch through the sequence |
| Unpack ends | Worth settles with a short glint on the stash | A warm low chord |
| Stash full | The rows that did not fit flash once in the pack (Reduce motion: an outline, no flash) | Muted thud |
| Not sheltered | Grey "Not sheltered" line; no world change beyond the visible lack of roof | None |
| Salvage crate (R11) | A plain crate beside the arrival point, contents shown by F3; gone when empty | None |

📌 **Asset Spec**: Visual/Audio requirements are defined. After the art bible
is approved, run `/asset-spec system:stash` for the stash crate, its slot
layout and the small per-item display models.

## Game Feel

- **The unpack is the payoff.** Under 2 s for a full pack, one pop per ore,
  the worth counting up, faster while a fresh press is held. It must feel like
  a reward every time (playtest question below).
- **Panel speed.** Opens in under 0.15 s; every move updates on the next tick.
- **Fullness at a glance.** A stash's contents read from 10 m with the panel
  shut (open-topped crate, F3, tier silhouettes): at 1080p and the default
  field of view, each filled slot place covers at least 8 pixels from 10 m
  (criterion 43).
- **Playtest question:** after unpacking, does the player want to go straight
  back out (core hypothesis)?

## UI Requirements

- **Stash panel** (R3, in Home HUD & Panels' shared frame): title "Stash",
  shelter line, stash worth (with "+N" beside it during the count-up, R5),
  24 slot rows, overflow rows marked "Over
  capacity"; pack and tool slots beside; the Unpack button in R5's states
  (focus on it only when it is live, else on the first stash row; greyed
  states stay focusable and announce their reason); the selected mark (R4).
  Keyboard: Navigate, Confirm (Unpack, select, or the focused button), Quick
  Move (F), Alternate Click (G), Back (clears a selection, else closes).
  A list longer than the panel scrolls to keep the selection in view as
  Navigate moves it, and with the mouse wheel (Input has no separate scroll
  action in Panel).
- **Hint strip** (bound keys' glyphs): Confirm Unpack · Quick Move Move stack
  · Alternate Click Move one · Back Close.
- **Messages:** Too far (HUD feedback line, no panel), No room, Can't go there,
  Not enough [item], Pack empty, Nothing to unpack, Stash full, Stash full:
  some left in the pack, Saving…, The stash is gone, The stash was lost in the
  storm, The stash was taken down (co-op later).
- **Interaction prompt** on the piece: "[Interact key]  Open stash" (the bound
  key's glyph, so one-handed layouts read right), only within reach; "Open
  salvage" on the salvage crate (R11). Shared pattern with Gathering and
  Crafting.
- **Salvage panel** (R11): title "Salvage", rows and worth, no shelter line,
  no Unpack button.
- **Launch prompt line** (R12, shown by Run Flow): "N stashes are exposed and
  hold items", "N stashes and the hammer rack are exposed and hold items" or
  "The hammer rack is exposed and holds the hammer", in the warning style.
- **Accessibility:** shelter shown by words, not colour; tier marks by shape,
  in the panel and in the world; the count-up runs fast while a fresh press is
  held (never a wait); Reduce motion replaces the ore arcs with fades and the
  "Stash full" flash with an outline; the final stash worth is a statement for
  the screen reader (Home HUD & Panels, R8). Gamepad mapping in Panel
  (Interact and Confirm sharing a button) is Alpha work (Open Questions 13).

📌 **UX Flag, Stash**: this system has UI requirements. In Pre-Production,
run `/ux-design` for the stash panel and the unpacking sequence **before**
writing epics.

## Cross-References

| Document | Section | What this doc relies on |
|---|---|---|
| `docs/architecture/adr-0003-home-and-storm-persistence.md` | Decisions 3, 6 | Containers keyed by piece id; a container never outlives its piece; Stash's container-clearing call; storms before the haul |
| `design/gdd/ore-and-item-economy.md` | R4, R6, R10, F2, F3, F5 | Stash container values; operations; visible wealth requirement; stack cap; room; worth |
| `design/gdd/building.md` | R1 to R4, R6, R8 | Stash piece, container lifecycle, costs from stashes in 12 m, removal refusal, shelter |
| `design/gdd/pack.md` | R2, R3, Open Questions 2 | Moves with the stash; the haul at extraction |
| `design/gdd/tools-and-gear.md` | R4 | Tools moved through stashes |
| `design/gdd/save-and-load.md` | R2, R5 | `containers` and `salvage` parts; removed ids, retired stash pieces, stacks beyond a lowered slot count |
| `design/gdd/input.md` | Action table | Interact, Quick Move, Alternate Click, Confirm, Panel context |
| `design/gdd/storms.md` | R6, R7 | The `AdvanceTo` order that calls `ClearStash`; the shelter check (step 3) |
| `design/gdd/home-hud-and-panels.md` | R4, R8, R10 to R12 | Prompt pattern, statements, the shared panel frame, the unpacking overlay, `unpack_fast_mult`, storm while a panel is open |
| `design/gdd/run-flow.md` | Run end, Stash row | The haul stays in the pack (R6) |
| `design/gdd/asteroid-world.md` | F3 | `expected_yield` for F1 |
| `design/gdd/crafting.md` | R5 | Refine-down output into a stash (F1 note); stashes as cost sources |
| `design/gdd/game-concept.md` | Core hypothesis; Recovery from failure | Unpacking must make the player go back out; the stash is untouched by death |
| `design/art/art-bible.md` | Sections 1, 3, 6, 7 | Stash silhouette, home brightens, unpacking, panel |

## Acceptance Criteria

**QA lens applied** (`lens-qa-lead.md`, in-session), then rewritten after the
2026-11-29 design review (qa-lead): one behaviour per criterion, fixtures give
every slot that matters, refusals assert reason-code ids (display text is
never compared). Every rule (R1 to R11), formula (F1 to F3) and state
transition has a criterion except co-op, deferred to Tier 2a (criterion 38).
Criteria 6, 7, 9, 12, 13, 18, 19, 20, 22, 23, 24, 25, 27, 34, 35 and 36 cross
into dependencies. Unless a criterion says otherwise, the fixture is: a
sheltered stash with all slots empty, the player 1.5 m from it, the pack (16
slots) and tool slots empty, no write pending.

**Container and panel**

1. **GIVEN** a stash piece placed, **THEN** a container keyed by its piece id
   exists with 24 slots, scale 10, accepting ore, material, item, tool and
   gear, empty. *(Logic)*
2. **GIVEN** the nearest point of a stash's collider 2.4 m from the player's
   reported position and the view ray on it, **WHEN** Interact is pressed,
   **THEN** the panel opens. *(Logic)*
3. **GIVEN** the same at 2.6 m, **WHEN** Interact is pressed, **THEN** it is
   refused `too_far` and no panel opens. *(Logic)*
4. **GIVEN** the panel open on a sheltered stash, **THEN** the line under the
   title reads "Sheltered" (retained screenshot). *(UI)*
5. **GIVEN** the panel open on a stash on open ground, **THEN** it reads "Not
   sheltered" (retained screenshot). *(UI)*
6. **GIVEN** the panel open, **WHEN** a storm fells the roof over the stash and
   the stash still stands, **THEN** the line reads "Not sheltered" after the
   change list. *(Integration with Building, Storms)*
7. **GIVEN** the panel open, **WHEN** each of Interact, Open Pack, Back (no
   selection) and a session Frozen event happens in turn (four cases),
   **THEN** the panel closes and no request is sent. *(Integration with Input)*
8. **GIVEN** stash slots 0 to 2 holding 10 gild, 4 ochre and 20 rock, **THEN**
   the panel shows worth = Σ count × worth (Economy F5) and three rows in slot
   order. *(Logic)*

**Moves**

9. **GIVEN** stash slot 0 = 10 gild, slot 3 = 4 gild, the rest empty, and gild
   in pack slot 0, **WHEN** Quick Move is used on pack slot 0, **THEN** stash
   slot 3 holds 5 gild and pack slot 0 is empty. *(Integration with Economy)*
10. **GIVEN** stash slot 0 = 10 gild and a pack with exactly 3 empty slots,
    **WHEN** Quick Move is used on stash slot 0, **THEN** 3 gild move (one per
    pack slot) and 7 stay. *(Integration with Pack)*
11. **GIVEN** stash slot 0 = 10 gild and a full pack, **WHEN** Quick Move is
    used on it, **THEN** refused `no_room` and nothing changes. *(Logic)*
12. **GIVEN** stash slot 0 = 20 rock and an empty pack, **WHEN** Alternate
    Click is used on it, **THEN** 1 rock is in the pack and 19 stay; **WHEN**
    Alternate Click is then used on that pack slot, **THEN** the stash holds
    20 rock again. *(Logic)*
13. **GIVEN** a basic drill in stash slot 0 and one free tool slot, **WHEN**
    Quick Move is used on it, **THEN** the drill is in the tool slot. *(Integration with Tools & Gear)*
14. **GIVEN** a basic drill in stash slot 0 and all 3 tool slots full,
    **WHEN** Quick Move is used on it, **THEN** refused `no_room`. *(Logic)*
15. **GIVEN** a basic drill in stash slot 0 selected (Click), **WHEN** the
    pack area is clicked, **THEN** refused `cant_go_there`; **WHEN** Back is
    then pressed, **THEN** the selection clears and the panel stays open.
    *(Logic)*
16. **GIVEN** an unsheltered stash, **WHEN** a gild is Quick Moved into it,
    **THEN** the move is accepted. *(Logic)*
17. **GIVEN** stashes A and B each holding 5 gild, **WHEN** 1 gild moves from
    A to the pack, **THEN** B still holds 5. *(Logic)*
18. **GIVEN** a waited write pending, **WHEN** a Quick Move is attempted,
    **THEN** refused with Session & Authority's Saving reason and nothing
    moves. *(Integration with Session & Authority)*
19. **GIVEN** a waited write pending, **WHEN** Unpack is pressed with ore in
    the pack, **THEN** refused the same way and nothing moves. *(Integration with Session & Authority)*
20. **GIVEN** a stash removed by a storm in the same tick, **WHEN** a `Move`
    naming it arrives after the storm, **THEN** refused `stash_gone`, not
    Malformed. *(Integration with Session & Authority, Storms)*
21. **GIVEN** a container fixture with an overflow slot holding 3 gild and
    indexed slot 5 holding 4 gild, **WHEN** Quick Move is used on the overflow
    slot, **THEN** slot 5 holds 7 gild and the overflow slot is removed;
    **WHEN** a `Move` names the overflow slot as a target, **THEN** it places
    0. *(Logic)*

**Unpack**

22. **GIVEN** a pack of 12 ore (slots 0 to 11), 2 stick slots (12, 13) and 1
    canister slot (14), a drill in a tool slot, **WHEN** Unpack is pressed,
    **THEN** in one change list and one snapshot all 12 ore then both stick
    stacks move into the stash, the canister and the drill stay, and the
    worth equals the old worth plus the ore's worth. *(Integration with Economy, Save & Load)*
23. **GIVEN** Unpack accepted with 16 ore, **WHEN** the process is killed 0.5
    s into the sequence and restarted, **THEN** the ore is in the stash, not
    the pack, and the canister is still in the pack. *(Integration with Save & Load)*
24. **GIVEN** a stash with 22 slots at cap holding kinds not in the pack and 2
    empty slots, and pack slots 0 to 4 holding 5 different ores, **WHEN**
    Unpack is pressed, **THEN** pack slots 0 and 1 move, 2 to 4 stay, and the
    message is "Stash full: some left in the pack". *(Integration with Economy)*
25. **GIVEN** a stash with every slot at cap and ore in the pack, **WHEN**
    Unpack is pressed, **THEN** refused `stash_full` and nothing changes.
    *(Integration with Economy)*
26. **GIVEN** a stash with 1 empty slot and a pack holding rock in slot 0 and
    gild in slot 1, **WHEN** Unpack is pressed, **THEN** the gild takes the
    empty slot and the rock stays (ore first). *(Logic)*
27. **GIVEN** the panel opens, **THEN** the Unpack button is: live with focus
    when the pack holds ore or material; greyed `pack_empty` with focus on the
    first stash row when the pack is empty; greyed `nothing_to_unpack` when it
    holds only a canister (three cases, retained screenshots). *(UI)*
28. **GIVEN** a test clock, **WHEN** 16 ore are unpacked with no key pressed,
    **THEN** the sequence lasts 1.92 s ± 0.05 with 16 pops, and the count
    steps by each ore's worth. *(Logic)*
29. **GIVEN** a fixture with `pack_slots` 40 and 40 ore, **WHEN** unpacked,
    **THEN** the sequence lasts 4.0 s ± 0.05. *(Logic)*
30. **GIVEN** a fresh Confirm press held from the start of a 16-ore sequence,
    **THEN** it lasts 0.48 s ± 0.02, pops are never under 0.04 s apart, and
    all 16 ore are counted; with only the starting Enter still held, it lasts
    1.92 s. *(Logic)*
31. **GIVEN** a sequence playing, **WHEN** Quick Move or Unpack is pressed,
    **THEN** no request is sent. *(Logic)*
32. **GIVEN** a pack holding only rock, **WHEN** Unpack is pressed, **THEN**
    the rock moves, no sequence plays, and the panel stays Open. *(Logic)*
33. **GIVEN** a sequence playing, **WHEN** the panel is closed, **THEN** the
    presentation ends at once and the stash's contents equal the post-Unpack
    model. *(Logic)*

**Storms**

34. **GIVEN** an unsheltered stash holding 10 gild in a slot and an overflow
    slot of 3 gild, **WHEN** Storms calls `ClearStash(id, false)`, **THEN** it
    is empty, the ledger has one storm-sink row of 13 gild, and the container
    still exists. *(Integration with Storms, Economy)*
35. **GIVEN** a stash whose piece fell in this storm (already out of the
    model), **WHEN** `ClearStash(id, true)` runs, **THEN** the container no
    longer exists; a new stash then placed on the same spot has a different
    id; the save has no `containers` entry for the old id. *(Integration with Storms, Building)*
36. **GIVEN** the panel open, **WHEN** a storm destroys the stash's piece,
    **THEN** the panel closes with "The stash was lost in the storm"; **WHEN**
    instead the storm only empties it (unsheltered), **THEN** the rows empty,
    the worth shows 0 and the panel stays open; if a sequence was playing it
    stops. *(Integration with Storms, Home HUD & Panels)*
37. **GIVEN** a sheltered stash holding ore whose roof falls in a storm,
    **THEN** the stash keeps its contents that storm. *(Integration with
    Storms, Building; blocked until Storms R6 step 3 uses the pre-damage
    shelter, R7)*

**Co-op (deferred to Tier 2a)**

38. **GIVEN** two players' requests taking the last unit of a slot in one
    tick, **THEN** the first moves it and the second is refused `not_enough`.
    *(Logic, Tier 2a)*

**Run end, removal, world display, salvage**

39. **GIVEN** a run extracted with 10 ore, **WHEN** the player arrives home,
    **THEN** the ore is in the pack, not in any stash. *(Integration with Run Flow)*
40. **GIVEN** a stash holding 1 rock, **WHEN** its removal is attempted,
    **THEN** refused `not_empty` ("Empty it first"); with only an overflow
    slot filled, the same. *(Integration with Building, Economy)*
41. **GIVEN** a stash with 6 full ore slots (0 to 5), **THEN** the crate shows
    exactly 5 model instances in each of those slot places and 0 elsewhere,
    updated in the same tick as the change list. *(Logic)*
42. **GIVEN** the fixture of 41 with 6 gild added to slot 6, **THEN** a
    retained screenshot shows glossy ore distinct from matte rock and each
    tier by silhouette, signed off by the art director. *(Visual)*
43. **GIVEN** a full stash at 10 m, 1080p, the default field of view, panel
    shut, **THEN** each filled slot place covers at least 8 pixels. *(Visual, measured)*
44. **GIVEN** a save whose `salvage` part holds 20 rock, **WHEN** the home
    loads, **THEN** a salvage crate stands beside the primary arrival point;
    Interact opens a "Salvage" panel with no shelter line and no Unpack;
    Quick Move moves rock to the pack; a move into it is refused
    `cant_go_there`; when empty, the crate is gone. *(Integration with Save & Load)*
45. **GIVEN** a salvage crate holding rock and a storm resolving, **THEN** the
    crate is untouched; **GIVEN** Building costs 4 rock with an empty pack,
    **THEN** the crate pays nothing. *(Integration with Storms, Building)*

**Formulas and performance**

46. **GIVEN** F1 with MVP values (Y 11.21, success 0.7, 24 slots, reserved 4,
    scale 10), **THEN** it reports 12.5 runs and 17.9 attempts with no
    warning; with `stack_scale` 3, 3.75 and a warning; with 1 slot, scale 1,
    reserved 0, a warning; with Y 0, "no ore yield" and no division error.
    *(Logic)*
47. **GIVEN** F3, **THEN** a slot of 1 ore shows 1 model, 6 gild shows 3, 10
    ore shows 5, 20 rock of 200 shows 1, an empty slot shows 0, and a count
    above the cap shows `display_models_max`. *(Logic)*
48. **GIVEN** F2 with 0 ore moved, **THEN** no sequence and no division error.
    *(Logic)*
49. **GIVEN** a stash piece definition with `container.slots` 30 and a 24-place
    crate layout, **THEN** data validation fails. *(Logic)*
50. **GIVEN** Save & Load's reference home (2,000 pieces, 40 stashes of 24
    full slots) in a built player on the reference machine (ADR-0007) at 1080p, **THEN**
    the 95th-percentile frame time with all display models visible is at most
    16.6 ms (the project's 60 fps budget, technical preferences). *(Performance)*
51. **GIVEN** the panel opened, **THEN** it is drawn within 0.15 s of the
    Interact press. *(Performance)*

**Decided 2026-11-29 (R5's "+N", R12)**

52. **GIVEN** a stash worth 100 and a pack holding 2 `ore.gild` and 1
    `ore.ochre`, **WHEN** Unpack runs, **THEN** "+N" shows beside the stash
    worth during the count-up and ends on "+80" as the worth ends on 180;
    **AND GIVEN** a second Unpack moving 1 `ore.ochre`, **THEN** it ends on
    "+10". *(Integration with Home HUD & Panels, screenshot)*
53. **GIVEN** three stashes, one unsheltered holding 1 rock, one unsheltered
    and empty, one sheltered holding ore, **THEN** `ExposedStashes` returns
    1 and the launch prompt shows "1 stash is exposed and holds items" in the
    warning style; **AND WHEN** launch is confirmed, **THEN** the run starts;
    **AND GIVEN** every stash sheltered or empty, **THEN** returns 0 and no
    line shows. **GIVEN** every stash sheltered or empty and an unsheltered
    hammer rack holding the hammer, **THEN** `ExposedStashes` returns 0
    stashes with the rack and the prompt shows "The hammer rack is exposed
    and holds the hammer"; **AND GIVEN** the rack empty, **THEN** no line
    shows (cross-GDD review C3, 2026-11-30). *(Logic + Integration with Run
    Flow)*

## Open Questions

| # | Question | Owner | Target |
|---|---|---|---|
| 1 | **Answered (Run Flow, 2026-11-29 review check): yes.** Run Flow keeps the haul in the pack at extraction (its run-end order and Stash row), matching R6. | Run Flow (22) | Done |
| 2 | Removing a non-empty stash: keep Building's refusal (MVP) or move its contents into the pack in the same step (ADR-0003 allows it). **Decided 2026-11-30 by the designer: refused with "Empty it first"; moving the contents into the pack could overflow it (R9).** | Designer | Done |
| 3 | A sort or "stack all" button for stashes; Economy reserves sorting as a separate operation owned here. | ux-designer | `/ux-design` for the stash panel |
| 4 | Economy's `pacing_success_rate` (0.7) and Asteroid World's `expected_yield` are layout estimates; F1's 12.5 runs per stash needs re-checking once Milestone B runs are played. | economy-designer | First Milestone B playtest |
| 5 | **Closed (2026-11-29): the index row now lists all four.** The systems index's Depends On for Stash omits Input and Session & Authority (and now Asteroid World for F1 and Home HUD & Panels for the frame). | `/map-systems` (producer) | Next systems-index update |
| 6 | Shelves (art bible, Section 7) as a second storage piece with the same panel; out of the MVP piece list (Building, Open Questions 12). | Designer | Tier 1a planning |
| 7 | **Answered by Home HUD & Panels (2026-11-28): no.** No home-wide wealth total on the HUD; worth shows only on the stash being used (Pillar 5). | Home HUD & Panels (15) | Done |
| 8 | **Soft-lock before the first stash** (Edge Cases): a full pack at home cannot be emptied and a stash cannot be built. Recommended (creative-director, 2026-11-29): a **home discard** of rock and stick (Pack's Open Question 1, a new sink row in Economy R10), which also fixes "pack full, every stash full"; a starter stash optional for onboarding. *Scope change: not applied.* **Decided 2026-11-29 by the designer: the home discard of rock and sticks (Pack R5a, Pack's Open Question 1; Economy R10's "Discarded at home" row).** | Designer, Pack, Ore & Item Economy | Done |
| 9 | **An exposed stash emptied while the player is away.** Recommended: a launch-time warning naming exposed stashes that hold items and their worth when a storm is forecast (Run Flow or Home HUD & Panels). A loss cap was considered and rejected (it weakens Pillar 3). *Scope change: not applied.* **Decided 2026-11-29 by the designer: yes. The launch prompt shows "N stashes are exposed and hold items" in the warning style whenever any stash with items is unsheltered; information only, never a refusal (R12; Run Flow R2).** | Designer, Run Flow, Home HUD & Panels | Done |
| 10 | F3 reads materials coarsely (1 to 40 rock show one model) and does not tell tiers apart by size; a separate `display_models_max` for materials, or tier-scaled glow, may be wanted. | art-director, economy-designer | `/asset-spec system:stash` |
| 11 | Show the run's haul ("+N") beside the count-up, so a split unpack still shows the run's total. Recommended (small presentation change). **Decided 2026-11-29 by the designer: yes. During the count-up the panel shows "+N", the worth this Unpack added, beside the stash's worth (R5).** | Designer, Home HUD & Panels | Done |
| 12 | "N from stash" in Building's ghost and Crafting's panel when a cost draws from a stash (R10). Recommended to those owners. | Building, Crafting | Their next revision |
| 13 | Gamepad in Panel: Interact and Confirm share a button, and Quick Move and Alternate Click have none (Accessibility & Options R9). | Accessibility & Options, Input | Alpha |
| 14 | Unpack also takes rocks and sticks; a player who keeps sticks for building moves them back. A "haul only" toggle may be wanted. | ux-designer | After the first playtest |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

Taken under the designer's standing approval, each the recommended option, each
logged. The designer reviews them at the first playable.

1. Player Fantasy: "Home safe", with "A hoard you can walk past" as what
   lasts.
2. Economy's values: 24 slots, ten ore per slot, every kind accepted.
3. **The haul stays in the pack at extraction; the player unpacks at a
   stash.** *Major: answers Pack's Open Question 2; Run Flow agrees.*
4. One-press Unpack moves ore and materials; canisters and tools stay.
5. Quick Move moves a stack, Alternate Click one unit; no target slot.
6. Removing a non-empty stash stays refused.
7. Contents shown in the world, up to 5 models per slot.
8. No sort button in the MVP.
9. **The count-up runs fast while held, never skipped** (revised 2026-11-28
   with Home HUD & Panels, to match the art bible's designer decision).
   *Major: changes R5.*

### Decisions from the design review (2026-11-29, autonomous mode)

Taken under the designer's standing approval, each the creative-director's
recommended option.

10. Unpack moves ore first, then materials; one button-state table (R5).
11. Requests are ignored during the unpacking sequence; only a **fresh press**
    of Confirm, Click, Quick Move or Alternate Click speeds it; close actions
    close. *Refines decision 9.*
12. **The crate is open-topped** (no lid), each ore tier with its own
    silhouette. *Changes the Visual/Audio table.*
13. **The salvage crate (R11)**: take-only, no Unpack, no shelter line, never
    cleared by storms, never a cost source, gone when empty. Fills the
    reference Save & Load's approved salvage decision makes to Stash.
14. Shelter counts as at the start of a storm (R7); needs Storms and Building.
15. F1 rebased on Asteroid World's `expected_yield` with `reserved_slots`;
    `w_haul` removed. F2 gains `unpack_min_beat_s`.
16. Named refusals `pack_empty`, `nothing_to_unpack`, `stash_full`,
    `stash_gone`; reach measured to the collider's nearest point.

### Decisions by the designer (2026-11-29)

17. The soft-lock before the first stash is settled by Pack's home discard of
    rock and sticks (Open Questions 8).
18. **Exposed-stash warning at launch**, information only (R12; Open
    Questions 9).
19. **"+N" beside the stash worth** during the count-up (R5; Open Questions
    11).

### Decisions by the designer (2026-11-30, cross-GDD review)

20. Decided 2026-11-30 by the designer: **`ExposedStashes` counts the
    hammer rack** with the stashes, and the launch line names it (R12, AC 53;
    cross-GDD review C3, option a). `reserved_slots` applies `restart`
    (report only; C1).
