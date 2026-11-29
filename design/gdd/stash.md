# Stash

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-28 (revised with Home HUD & Panels: count-up held, not skipped)
> **Last Verified**: 2026-11-28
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
and the container-clearing call Storms uses on a stash that is unsheltered or
destroyed (ADR-0003, Decisions 3 and 6). It never decides whether a stash is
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
the container goes in the same step (ADR-0003, Decision 3). A stash's
container is `shared` (Economy, R4): every player at home may use it.

**R2. Container fields (owned here, on the piece definition).**

| Field | MVP value | Range | Meaning |
|---|---|---|---|
| `container.slots` | 24 | 1 to 200 (Economy, R4) | Slots in the stash |
| `container.stack_scale` | 10 | 1 to 100 | 10 ore of a kind per slot; 200 rocks or sticks |
| `container.accepts` | ore, material, item, tool, gear | Economy's holdable kinds | Everything a player can hold |

These are Economy's provisional values, adopted. With them one stash holds 240
ore pieces, about 16 average hauls (F1).

**R3. Opening the panel.** Interact (E) on a stash piece (the view ray hits
its collider; Player Controller) within `stash_reach_m` (2.5 m) of the
player's reported position opens the **stash panel** (Input: Panel context;
the cursor is freed, movement stops). Interact, Back or Open Pack closes it.
Opening is refused **Too far** beyond reach; nothing else refuses it, at home.
There are no stashes on a run. The panel shows, top to bottom:

1. "Sheltered" or "Not sheltered" (Building's `IsSheltered` for this piece),
   always.
2. This stash's worth (Economy, F5) in the run's fixed-width digits.
3. The stash's 24 slots as rows (art bible, Section 7: icon, tier mark, count,
   worth), then any overflow slots, marked.
4. Beside it, the pack's 16 slots (Pack) and the 3 tool slots (Tools & Gear).

**R4. Moving stacks.** Every move is one `Move` request (Economy, R6) checked
by Session & Authority's home-action gate (Refused: Saving while a waited
write is pending, and so on):

- **Quick Move** (F, or Shift + click: Input) on a slot moves the whole stack
  to the other side: stash → pack (or → tool slots for a tool), pack or tool
  slot → stash. Whatever does not fit stays (Economy, F3); if nothing moved,
  **No room** (or **Can't go there**: a tool into the pack).
- **Alternate Click** (right mouse or G) moves **one unit**.
- **Click** selects a slot; clicking the other side's area then moves the
  whole stack there, as Quick Move does. There is no drop onto a chosen slot
  (Economy: `Move` has no target slot).

Moves are never refused for shelter: an unsheltered stash still works.

**R5. Unpack.** The panel's **Unpack** button (Confirm, Enter, when the panel
opens with a non-empty pack, focus starts on it) sends one `Unpack(stashId)`
request: a `Move` of every pack slot holding **ore or a material** into this
stash, in pack slot order, each moving what fits. Items (canisters) stay in the
pack, ready for the next run. All moves land in one change list and one
snapshot. If the pack is empty: **Pack empty**; if nothing fits: **Stash
full**; if some fits: what fits moves and the panel says **"Stash full: some
left in the pack"**. Tool slots are never unpacked (tools are not haul).

Presentation then plays the **unpacking sequence** (art bible, Section 7): each
moved ore unit flies into the stash one after another with a small pop, and the
stash's worth counts up from its old to its new value, over F2's time. Rocks,
sticks and items move with the first beat, uncounted (worth 0). Holding any key
runs it faster (Home HUD & Panels' `unpack_fast_mult`); it is never skipped
outright (art bible, Section 7, designer's decision 2026-11-26; revised
2026-11-28 with Home HUD & Panels). Closing the panel ends it. The sequence is presentation only: the model changed
at once.

**R6. The haul at extraction stays in the pack.** At the end of a run, Run
Flow places the haul in the player's pack (it is already there) and the
player arrives home with it; it is saved in `carried` from the next save point
(ADR-0003, Decision 3). Stash's position on Pack's Open Question 2 and
ADR-0003's "Stash and Run Flow decide" is **the pack**: the walk to the stash
and the unpack are the payoff (core hypothesis). Storms resolve before the
haul is placed (ADR-0003, Decision 6), so a storm during the run never touches
the haul.

**R7. Shelter and storms.** Stash never decides shelter; it reads Building's
`IsSheltered(pieceId)` for the panel line and the world cue. Storms uses one
call, owned here:

`ClearStash(pieceId, remove)`: `Clear(container, storm)` (Economy, R6: every
slot, overflow included, into the storm sink), and when `remove` is true (the
piece was destroyed) `Remove(container)` too, in the same step. Storms calls it
inside `AdvanceTo` for every unsheltered stash still standing (`remove` false)
and every stash Building reports fallen (`remove` true) (ADR-0003, Decision
6). Nothing else ever clears a stash.

**R8. Contents shown in the world.** Every stash shows what it holds on the
piece itself, so the home displays its wealth (Economy, R10; art bible,
Section 1, principle 3: "Home brightens with wealth"). Each filled slot is a
fixed place in the crate (a 4 × 6 layout); it shows `shown_models` (F3) small
models of its item: glossy, saturated ore; matte rocks and sticks; a tool laid
flat. Empty slots are bare. The display updates with every change list.

**R9. Removing a stash.** Building refuses removal while the container holds
anything (**Empty it first**; Building, R6; ADR-0003, Decision 3). Stash keeps
that refusal in the MVP; moving the contents into the pack instead is Open
Questions, 2.

**R10. Many stashes, one each.** Each stash is independent: no linked or
shared inventory between stashes. Building's costs may draw from stashes within
12 m (Building, R4), and Crafting may too, by their own rules; Stash adds no
such link itself.

### States and Transitions

**A stash container** (Economy's container states apply to its slots):

| State | Meaning |
|---|---|
| **Empty** | No filled slot; Building may remove the piece |
| **Holding** | At least one filled slot |
| **Full** | Every indexed slot filled to its cap (a move into it places 0) |
| **(Removed)** | The piece went: by player removal when Empty, or by a storm (`ClearStash` with remove) |

**The stash panel:**

| From | To | Trigger |
|---|---|---|
| Closed | Open | Interact on a stash in reach, At Home |
| Open | Unpacking (presentation) | Unpack accepted with at least one ore moved |
| Unpacking | Open | Sequence ends, or the panel closes |
| Open, Unpacking | Closed | Interact, Back, Open Pack; session Frozen; the stash's piece is removed by a storm (notice: "The stash was lost in the storm") |

A storm resolving while the panel is open (at home, `AdvanceTo` on a tick)
updates the rows at once; if it cleared the stash the rows empty and the
worth shows 0.

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Building (11) | In | Stash pieces; container created and removed with the piece; `IsSheltered`; removal refused while not empty | Building |
| Ore & Item Economy (4) | Both | `Move`, `Clear(storm)`, `Remove`; F3 room; F5 worth; refusal names | Economy |
| Pack (8) | Both | The pack's slots beside the stash; `Move` both ways; Unpack | Pack (container), Stash (panel moves) |
| Tools & Gear (9) | Both | Tool slots beside the stash; `Move` of tools | Tools & Gear (container), Stash (panel) |
| Storms (14) | Out | `ClearStash(pieceId, remove)` | Stash; Storms calls it |
| Run Flow (22) | In | The haul stays in the pack at extraction (R6) | Run Flow (provisional) |
| Save & Load (7) | Out | `containers` keyed by piece id | Save & Load stores; Economy's slot format |
| Session & Authority (2) | In | Request path, home-action gate, save point after each move | Session & Authority |
| Input (3) | In | Interact, Quick Move, Click, Alternate Click, Confirm, Back; Panel context | Input |
| Player Controller (6) | In | View ray, reported position | Player Controller |
| Home HUD & Panels (15) | Out | Panel data, unpacking sequence | Home HUD owns the look |
| Visual Feedback & Lighting (25), Audio (26) | Out | Change lists for the world display; unpack beats | Presentation |
| Crafting (13) | Out (soft) | Stashes as possible cost sources or output targets, by Crafting's rules | Crafting |

## Formulas

**Systems-designer and economy-designer lenses applied**
(`lens-systems-designer.md`, in-session): every variable at its minimum,
maximum and 0; capacity checked against the run's pacing. No feedback loop:
the stash stores, it never produces. Worth is Economy's F5 and moved counts
are Economy's F3; neither is restated.

### F1. Hauls to fill a stash (design check)

The `stash_runs_to_fill` formula is defined as:

`ore_per_run = min(pack_slots, H / w_haul)` and `runs_to_fill = (slots × stack_scale) / ore_per_run`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| slots | int, `count` | 1 to 200 | data file (stash `container.slots`) | Stash slots |
| stack_scale | int, `count` | 1 to 100 | data file (stash `container.stack_scale`) | Ore per slot (ore `stack_max` is 1) |
| pack_slots | int, `count` | 8 to 40 | data file (Pack) | Most ore one run can bring |
| H | int, credits | 100 to 5,000 | data file (Economy, `pacing_haul_worth`; placeholder 600) | Haul worth of a successful run |
| w_haul | float, credits | 10 to 120 | data file (`tuning.stash`, report only; estimate 40) | Average worth of one hauled ore piece |
| ore_per_run | float, `count` | 0.8 to 40 | calculated | Ore pieces per successful run |
| runs_to_fill | float, `count` | 0.03 to 25,000 | calculated | Successful runs to fill one stash with ore |

**Output Range:** with MVP values ore_per_run = min(16, 600 / 40) = 15 and
runs_to_fill = 240 / 15 = **16**. A validation warning (not a refusal) is
raised outside `runs_to_fill_min` to `runs_to_fill_max` (5 to 40): below 5,
stashes flood and the home fills with crates; above 40, a stash never visibly
fills. Mixed ore kinds fill slots unevenly, so a real stash fills a little
sooner; the check is an estimate.
**Boundaries:** `w_haul` has no 0 in range. A stash of 1 slot and scale 1
gives runs_to_fill below 1 and warns.
**Example:** a designer drops `stack_scale` to 3: 72 / 15 = 4.8 → warning.

### F2. Unpacking time

The `unpack_time` formula is defined as:

`t_unpack = min(ore_moved × unpack_step_s, unpack_max_s)`, and each ore's beat is `t_unpack / ore_moved`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| ore_moved | int, `count` | 0 to 16 (pack slots) | calculated (the Unpack change list) | Ore units moved |
| unpack_step_s | float, `s` | 0.05 to 0.3 | data file (`tuning.stash`) | Time per ore when few are moved (0.12) |
| unpack_max_s | float, `s` | 1 to 8 | data file (`tuning.stash`) | Longest sequence (4.0) |
| t_unpack | float, `s` | 0 to `unpack_max_s` | calculated | Length of the unpacking sequence |

**Output Range:** 0 (no ore: rocks and sticks move silently in one beat) to
4.0 s. A full pack of 16 ore: 16 × 0.12 = **1.92 s**.
**Boundaries:** with a later bigger pack the cap holds the sequence at 4 s and
the beats speed up. Held, it runs `unpack_fast_mult` (4) times faster: a
full pack in 0.48 s.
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

**Output Range:** 0 to 5. One ore shows one model; 10 ore (full) shows 5; 20
rocks of 200 shows 1.
**Boundaries:** an overflow count above the cap is clamped to
`display_models_max`. With 40 stashes of 24 slots the home draws at most 4,800
small models, instanced (Visual/Audio).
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
  Authority); the panel says "Saving…" and the player tries again.
- **If an overflow slot exists** (after a patch lowered `container.slots`):
  it is listed after the slots, can be moved out, never into.

**Unpack**

- **If the pack holds only canisters and tools**: Pack empty is not shown;
  nothing qualifies, so the button is greyed with "Nothing to unpack".
- **If the stash fills part-way through**: what fits moves, the rest stays in
  pack slot order, and "Stash full: some left in the pack" shows.
- **If the game is killed during the unpacking sequence**: the move was one
  snapshot before the sequence began; on reload the ore is in the stash.
- **If a storm resolves during the sequence** and clears this unsheltered
  stash: the rows empty at once and the sequence stops; the storm report says
  what was lost (Storms).

**Storms and pieces**

- **If the stash's piece falls in a storm while its panel is open**: the panel
  closes with "The stash was lost in the storm"; the container is cleared and
  removed by `ClearStash` (R7).
- **If a stash is on open ground** (a one-piece structure, Building R2): it is
  never sheltered; the panel always says Not sheltered.
- **If a roof over a stash falls in a storm**: exposure was fixed before
  damage (Building, R7), so the stash keeps its contents that storm and is Not
  sheltered from then on; the panel shows it.

**Data**

- **If a save holds an item the catalog no longer knows**: Save & Load
  removes it and shows its notice (Save & Load, R5).
- **If a patch retires the stash piece type**: Save & Load's rule moves its
  contents into another stash with room, or reports them lost (Save & Load,
  R5 and its criterion 12).
- **If a patch changes `container.stack_scale`**: slots above the new cap keep
  their counts (Economy, Edge Cases) and show `display_models_max` models.

**Degenerate strategies checked**

- **Many small stashes everywhere**: allowed; each costs a piece and each needs
  a roof. Visual clutter is the player's choice.
- **Keeping the haul in the pack at home to dodge storms**: carried items are
  never hit by storms, so this works but blocks the pack for the next run and
  shows no wealth in the home. Accepted: a choice with a cost.
- **Unsheltered stash used as a quick dump before a storm**: loses everything;
  the panel says Not sheltered every time it opens.

## Dependencies

### Upstream (this system depends on)

| System | Hard / soft | Interface | Status |
|---|---|---|---|
| Building (11) | Hard | Stash piece, container lifecycle, `IsSheltered`, removal rule | Designed |
| Ore & Item Economy (4) | Hard | Container contract, `Move`, `Clear`, `Remove`, F2, F3, F5 | Designed (Needs Revision) |
| Pack (8) | Hard | The pack's container beside the stash | Designed |
| Save & Load (7) | Hard | `containers` part | Designed |
| Tools & Gear (9) | Soft | Tool slots in the panel | Designed |
| Session & Authority (2) | Hard | Requests, home-action gate, save points | Designed (Needs Revision) |
| Input (3) | Hard | Interact, panel actions | Designed (Needs Revision) |
| Player Controller (6) | Soft | View ray, position | Designed |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Storms (14) | Hard | `ClearStash(pieceId, remove)` | Not written: provisional (ADR-0003 fixes the shape) |
| Run Flow (22) | Hard | The haul stays in the pack (R6) | Not written: provisional |
| Home HUD & Panels (15) | Hard | Panel data, unpacking sequence | Not written: provisional |
| Crafting (13) | Soft | Stashes as sources or targets, by its rules | Not written: provisional |
| Visual Feedback & Lighting (25), Audio (26) | Soft | World display, unpack beats | Not written: provisional |

Bidirectional check: Ore & Item Economy's container table lists the stash
(Stash, 24, 10, all kinds), matching R2, and asks Stash to show contents in
the world, met by R8. Building places the stash piece, creates and removes its
container, and refuses removal while not empty, matching R1 and R9. Pack's
Interactions list "Stash (12) | Both | `Move` between pack and stash; the stash
panel shows the pack | Stash", matching; Pack's Open Question 2 is answered by
R6. Tools & Gear lists the tool slots beside the stash, matching. Save & Load
lists Stash as owner of `containers`, matching. The systems index lists
Building, Save & Load, Pack and Ore & Item Economy as Depends On; Input and
Session & Authority are missing (Open Questions, 5).

## Tuning Knobs

### This system's tuning set: `tuning.stash`

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `stash_reach_m` | float | 2.5 | 1.0 | 5.0 | 0.1 | m | live | Fiddly to open | Opens through walls of a busy hall | Same reach as every Interact |
| `unpack_step_s` | float | 0.12 | 0.05 | 0.3 | 0.01 | s | live | The count-up blurs | Unpacking drags | A full pack in about 2 s |
| `unpack_max_s` | float | 4.0 | 1 | 8 | 0.5 | s | live | Big hauls flash past | A huge haul keeps the player waiting | Caps future bigger packs |
| `display_models_max` | int | 5 | 1 | 10 | 1 | count | live | Fullness unreadable | Render cost in big homes | Reads empty, some, half, most, full |
| `w_haul` | float | 40 | 10 | 120 | 1 | credits | live (report only) | F1 over-states fill time | F1 under-states it | Estimate: 600 worth over 15 pieces |
| `runs_to_fill_min` / `runs_to_fill_max` | float | 5 / 40 | 1 / 10 | 20 / 200 | 1 | count | live | Warns too rarely | Warns on sane stashes | F1's warning band |

**Constraint:** `runs_to_fill_min < runs_to_fill_max`; `unpack_step_s ≤
unpack_max_s`.

### Knobs on definitions (the stash piece)

| Field | Value | Range | Rationale |
|---|---|---|---|
| `container.slots` | 24 | 1 to 200 | Economy's provisional value; F1 gives 16 hauls |
| `container.stack_scale` | 10 | 1 to 100 | Ten ore of a kind per slot |
| `container.accepts` | all holdable kinds | Economy's kinds | A stash takes anything |

### Knobs owned elsewhere (pointed to, not duplicated)

| Knob | Owner | Used here in |
|---|---|---|
| Stash piece cost, storm stats | Building | R1 |
| `pack_slots` | Pack | F1 |
| `pacing_haul_worth` (H) | Ore & Item Economy | F1 |
| `stack_max`, `worth` | Ore & Item Economy | F1, F3, R3 |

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
| Panel opens | Lid lifts on the piece; slate panel slides in | Wooden lid creak |
| Move into stash | Item model appears in its slot place | Soft stone or wood set |
| Unpack, each ore | Ore arcs from the pack into its slot place; worth ticks up | The run's pop, rising slightly in pitch through the sequence |
| Unpack ends | Worth settles with a short glint on the stash | A warm low chord |
| Stash full | The rows that did not fit flash once in the pack | Muted thud |
| Not sheltered | Grey "Not sheltered" line; no world change beyond the visible lack of roof | None |

📌 **Asset Spec**: Visual/Audio requirements are defined. After the art bible
is approved, run `/asset-spec system:stash` for the stash crate, its slot
layout and the small per-item display models.

## Game Feel

- **The unpack is the payoff.** Under 2 s for a full pack, one pop per ore,
  the worth counting up, faster while a key is held. It must feel like a reward every time.
- **Panel speed.** Opens in under 0.15 s; every move updates on the next tick.
- **Fullness at a glance.** A stash's contents read from 10 m without opening
  it (F3).
- **Playtest question:** after unpacking, does the player want to go straight
  back out (core hypothesis)?

## UI Requirements

- **Stash panel** (R3): shelter line, stash worth, 24 slot rows, overflow rows;
  pack and tool slots beside; Unpack button with focus when the pack holds ore
  or materials. Keyboard: Navigate, Confirm (Unpack or the focused button),
  Quick Move (F), Alternate Click (G), Back.
- **Messages:** No room, Can't go there, Not enough [item], Pack empty,
  Nothing to unpack, Stash full: some left in the pack, Saving…, The stash was
  lost in the storm.
- **Interaction prompt** on the piece: "E  Open stash", shared pattern with
  Gathering and Crafting.
- **Accessibility:** shelter shown by words, not colour; tier marks by shape;
  the count-up runs fast while a key is held (never a wait).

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
| `design/gdd/save-and-load.md` | R2, R5 | `containers` part; removed ids and retired stash pieces |
| `design/gdd/input.md` | Action table | Interact, Quick Move, Alternate Click, Confirm, Panel context |
| `design/gdd/game-concept.md` | Core hypothesis; Recovery from failure | Unpacking must make the player go back out; the stash is untouched by death |
| `design/art/art-bible.md` | Sections 1, 3, 6, 7 | Stash silhouette, home brightens, unpacking, panel |

## Acceptance Criteria

**QA lens applied** (`lens-qa-lead.md`, in-session) against Sections C, D and
E as written: every rule and formula has a criterion; F1 and F3 at a boundary;
criteria 5, 9, 10, 13, 14, 15 and 16 cross into dependencies.

1. **GIVEN** a stash piece placed, **THEN** a container keyed by its piece id
   exists with 24 slots, scale 10, accepting all five kinds, empty. *(Logic)*
2. **GIVEN** a stash 2.4 m away, **WHEN** Interact is pressed on it, **THEN** the
   panel opens; at 2.6 m, refused Too far. *(Logic)*
3. **GIVEN** the panel open on a sheltered stash, **THEN** the top line reads
   "Sheltered"; for a stash on open ground, "Not sheltered". *(UI)*
4. **GIVEN** 7 gild in the pack (7 slots), **WHEN** Quick Move is used on one,
   **THEN** that 1 gild moves to the stash's first slot holding gild below 10,
   or its first empty slot. *(Logic)*
5. **GIVEN** a stash slot of 10 gild and a pack with 3 empty slots, **WHEN**
   Quick Move is used on it, **THEN** 3 gild move (one per pack slot) and 7
   stay. *(Integration with Pack)*
6. **GIVEN** a stash slot of 20 rock, **WHEN** Alternate Click is used, **THEN**
   1 rock moves to the pack. *(Logic)*
7. **GIVEN** a tool in the stash and a free tool slot, **WHEN** Quick Move is
   used, **THEN** the tool goes to the tool slot; with the tool slots full, No
   room. *(Integration with Tools & Gear)*
8. **GIVEN** a pack of 12 ore, 2 stick slots and 1 canister slot, **WHEN**
   Unpack is pressed, **THEN** the ore and sticks move into the stash in one
   change list, the canister stays, and the panel's worth equals the old worth
   plus the ore's worth. *(Logic)*
9. **GIVEN** Unpack accepted, **WHEN** the process is killed during the
   sequence and restarted, **THEN** the ore is in the stash and not in the pack.
   *(Integration with Save & Load)*
10. **GIVEN** a stash with 2 free slots and a pack of 5 different ores,
    **WHEN** Unpack is pressed, **THEN** the first 2 move, 3 stay, and "Stash
    full: some left in the pack" shows. *(Integration with Ore & Item Economy)*
11. **GIVEN** 16 ore unpacked, **THEN** the sequence lasts 1.92 s ± 0.05 with
    one pop per ore; 40 ore (a future pack) lasts 4.0 s; holding a key runs it
    4 times faster, never straight to the end. *(Logic for the timing, Visual for the look)*
12. **GIVEN** a pack holding only a canister, **THEN** Unpack is greyed with
    "Nothing to unpack". *(UI)*
13. **GIVEN** an unsheltered stash holding ore, **WHEN** Storms calls
    `ClearStash(id, false)`, **THEN** it is empty, the storm sink posts the ore,
    and the container still exists. *(Integration with Storms)*
14. **GIVEN** a stash whose piece fell, **WHEN** `ClearStash(id, true)` runs,
    **THEN** the container no longer exists and its id is never reused.
    *(Integration with Storms and Building)*
15. **GIVEN** the panel open, **WHEN** a storm destroys the stash's piece,
    **THEN** the panel closes with "The stash was lost in the storm". *(Integration
    with Storms)*
16. **GIVEN** a run extracted with 10 ore, **WHEN** the player arrives home,
    **THEN** the ore is in the pack, not in any stash. *(Integration with Run
    Flow)*
17. **GIVEN** a stash holding 1 rock, **WHEN** its removal is attempted,
    **THEN** refused Empty it first. *(Integration with Building)*
18. **GIVEN** F1 with MVP values, **THEN** it reports 16 runs with no warning;
    with `stack_scale` 3, 4.8 and a warning. *(Logic)*
19. **GIVEN** F3, **THEN** a slot of 1 ore shows 1 model, 6 gild shows 3, 10
    ore shows 5, 20 rocks of 200 shows 1, an empty slot shows 0. *(Logic)*
20. **GIVEN** a stash with 6 full ore slots, **THEN** the crate in the world
    shows 5 glossy ore models in each of those slot places and bare places
    elsewhere. *(Visual)*
21. **GIVEN** a waited write pending, **WHEN** a move is attempted, **THEN**
    refused Saving and nothing moves. *(Integration with Session & Authority)*
22. **GIVEN** 40 stashes of 24 full slots, **THEN** the home renders their
    display models within the home scene's frame budget in a built player
    (instanced). *(Performance, playtest on target hardware)*

## Open Questions

| # | Question | Owner | Target |
|---|---|---|---|
| 1 | Run Flow must agree that the haul stays in the pack at extraction (R6). If it chose a stash, the unpacking moment would need another trigger. | Run Flow (22) | Run Flow design doc |
| 2 | Removing a non-empty stash: keep Building's refusal (MVP) or move its contents into the pack in the same step (ADR-0003 allows it). | Designer | First playable |
| 3 | A sort or "stack all" button for stashes; Economy reserves sorting as a separate operation owned here. | ux-designer | `/ux-design` for the stash panel |
| 4 | `w_haul` (40) and Economy's `pacing_haul_worth` (600) are placeholders; F1's 16 hauls per stash needs re-checking once Milestone B runs are played. | economy-designer | First Milestone B playtest |
| 5 | The systems index's Depends On for Stash omits Input and Session & Authority. | `/map-systems` (producer) | Next systems-index update |
| 6 | Shelves (art bible, Section 7) as a second storage piece with the same panel; out of the MVP piece list (Building, Open Questions 12). | Designer | Tier 1a planning |
| 7 | **Answered by Home HUD & Panels (2026-11-28): no.** No home-wide wealth total on the HUD; worth shows only on the stash being used (Pillar 5). | Home HUD & Panels (15) | Done |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

Taken under the designer's standing approval, each the recommended option, each
logged. The designer reviews them at the first playable.

1. Player Fantasy: "Home safe", with "A hoard you can walk past" as what
   lasts.
2. Economy's values: 24 slots, ten ore per slot, every kind accepted.
3. **The haul stays in the pack at extraction; the player unpacks at a
   stash.** *Major: answers Pack's Open Question 2; Run Flow must agree.*
4. One-press Unpack moves ore and materials; canisters and tools stay.
5. Quick Move moves a stack, Alternate Click one unit; no target slot.
6. Removing a non-empty stash stays refused.
7. Contents shown in the world, up to 5 models per slot.
8. No sort button in the MVP.
9. **The count-up runs fast while held, never skipped** (revised 2026-11-28
   with Home HUD & Panels, to match the art bible's designer decision).
   *Major: changes R5.*
