# Pack

> **Status**: Approved (2026-11-29, narrow lean re-review after Revision 2)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (UX conflict fixes, decided by the designer: Run HUD R3 wins, so R8 shows at risk on the run box all run, also when equal to worth (UI Requirements, AC 26, AC 47, decision 18 updated); Visual/Audio cross-reference R11 corrected to Run HUD R3; run hint duration has no lengthening option); 2026-11-30 (ADR-0006 sync: Interact arbiter presence offer, loose units behind walls, surface margin); 2026-11-30 (cross-GDD review r3 W2: Crafting downstream row Hard, matching Crafting's upstream row); 2026-11-30 (gate-concern fixes, cross-GDD review r2: C13: Game Data & Tuning upstream; Save & Load moved upstream; C5 gaps marked reconciled; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-29 (re-review revisions: Discard integrated, regrab cone, F4 warnings, F6 window, salvage, ACs; earlier: design review revisions, later-tier additions requested by Farming)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 1 is served by rules: 16 one-ore slots (R1), fill slows the player (R6, F2, with the F4 crossover check), worth is the largest number and the glow is on the player's back (R7, R8). Pillar 3 by the death sink emptying the whole pack (R3, States) with nothing softening it. Pillar 2 by worth and at risk always shown on a run (R8). No drop at home (R5) avoids a hidden loss. No anti-pillar crossed; Pillars 4 and 5 are not served directly and need not be. Re-checked after the 2026-11-28 revision (slow raised to 0.5, run only, F5 escape times): Pillars 1 and 3 are served more strongly, the home payoff no longer drags; APPROVED stands, with the harsher crossover named in Open Question 7.

## Summary

The Pack is the player's 16-slot carried container: ore goes in as it is mined,
rocks and sticks as they are gathered, and everything in it is lost on death.
It glows amber as ore fills it, slows the player on a run as it fills (up to
50% sprinting, 30% walking), and shows its worth as the largest number on
screen. The player picks up loose items with Interact and drops them on a run
with G (the cheapest slot, or the selected slot with the panel open) or a
right-click; at home it empties into a stash, by spending, or by discarding
rock, sticks and canisters beyond `canister_carry` (R5a).

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Ore & Item Economy, Session & Authority, Input`

## Overview

The Pack is the box on the player's back: 16 slots that hold everything they
carry except their tools. On a run, ore goes into it as each piece breaks free;
it glows brighter as ore fills it, slows the player as it fills, and is lost
entirely if the player dies or quits before extracting. At home it holds rocks
and sticks gathered from the valley and the haul until it is moved into a
stash. The player uses it constantly: by filling it (Mining and Gathering put
things in), by opening it (Tab) to see and drop what is inside, by picking up
loose items, and by feeling its weight.

Underneath, it is one container in Ore & Item Economy's sense (that doc's R4:
"A player's pack | Pack | 16 | 1 | ore, material, item"). This doc owns its
values, its fill and glow, the pick-up and drop requests, and what the HUD's
pack box shows. It does not own how ore is mined (Mining), what a stash does
(Stash), the death rule (Run Flow), or how fast the player moves (Player
Controller applies the slow this doc defines).

Without it there is no haul: the pack is where "one more seam or leave now"
(the MVP's core hypothesis) is decided, because it fills, it shows the stake,
and it can be lost (Pillar 1, Pillar 3).

## Player Fantasy

**Framing:** Direct. The player watches the pack, chooses what goes in it, and
feels its weight.

**Creative-direction lens applied** (`lens-creative-director.md`, in-session,
no agent spawned). Three candidate framings:

1. **"My fortune, on my back."** Anchor moment: deep in the asteroid, the pack
   box bottom-right reads 590 and glows amber, and the ship is a long walk away.
   Pillar 1: *"Every system exists to make loot more desirable or getting it
   home more tense."* Asks of the design: the worth number is the biggest thing
   on the HUD (art bible, Section 7), the glow is visible in the world, and
   everything in the pack is lost on death.
2. **"Sixteen choices."** Anchor moment: the pack is full, a richer seam is
   right there, and the player opens the pack to drop a cheap ore for it.
   Ore & Item Economy's fantasy: *"every slot in your pack is a choice you can
   price on sight"*. Asks of the design: drop must be quick, ore keeps one slot
   per piece, worth reads by colour.
3. **"Bottomless bag."** Rejected: it removes the choice and the stake (a clash
   with Pillars 1 and 3, not a style choice).

**Chosen (autonomous, recommended):** framing 1, with framing 2 as the
decision it creates.

> *The pack is your fortune made visible and made vulnerable. Every piece of
> ore you break free lands in it with a pop, the number climbs, the glow on
> your back brightens, and your stride gets heavier. When it is full, getting
> more means choosing what to leave behind. When you die, all of it stays on
> the rock.*

What it serves:

- **Pillar 1.** The pack's worth is the largest number on screen and its glow
  is visible on the player's back (a teammate's, later); its fill slows the
  player, so value carried is pressure felt.
- **Pillar 3.** Death or quitting empties it (Run Flow's death sink, Ore & Item
  Economy R8); nothing in this doc softens that.
- **Pillar 2.** The stake is always readable before it is risked: worth and
  "at risk" are always on screen during a run.

## Detailed Design

### Core Rules

**Specialist lenses applied before drafting** (in-session, no agents spawned).
The `Gameplay` routing rows do not name inventory; the closest row is
**Economy, loot, crafting**, used with `game-designer` as primary because the
pack is operated moment to moment: `game-designer` (primary),
`economy-designer`, `systems-designer`, plus `ux-designer` for the panel and
the HUD box.

- **game-designer.** The pack exists for one decision, repeated: take this,
  leave, or swap. Sixteen ore slots and the speed penalty were retested in the
  prototype (round 2: full-pack slow raised from 0.2 to 0.35). *Warning:* any
  auto-sort, auto-drop or "smart" pick-up that decides for the player removes
  the decision.
- **economy-designer.** The pack is the carried half of the economy and the
  only container the death sink touches. Rocks and sticks are worth 0, so a
  pack of rocks must not glow or count as haul (Ore & Item Economy, R9).
  *Warning:* dropping at home would put items in the valley that the save does
  not hold (it keeps containers, not loose items), so they would vanish on
  reload: an unlisted sink.
- **systems-designer.** Every change is an Ore & Item Economy operation inside
  an accepted request; pick-up from the world is atomic (Economy, R7). Fill
  must be counted in slots, not units, or 20 sticks would weigh twenty times
  one ore.
- **ux-designer.** The pack box (bottom-right, art bible Section 7) shows
  worth, fill and glow; the panel on a run must not trap the player (Input:
  "Run Pack is not modal"). Dropping must be one key and must say what it
  dropped.

**Tensions found and how they were settled** (autonomous mode: the recommended
option, logged; the designer reviews at the first playable):

| Tension | Options | Chosen |
|---|---|---|
| What makes the pack glow? (art bible: "glows brighter as it fills" · Economy: only ore glows) | A: slots filled with anything · B: slots holding ore · C: worth | **B** (2026-11-29: "ore", not "worth more than 0", so later-tier meals never glow). Brighter as it fills, as the art bible says, and a pack of rocks stays dark, as Economy says. Worth itself is the number |
| What counts as fill for the slow? | A: slots filled · B: units carried · C: worth | **A.** The prototype's rule; a slot of 20 sticks weighs as much as one ore. Simple and readable |
| Dropping at home (economy-designer's warning) | A: drop into the valley as on a run · B: no drop at home; move to a stash instead · C: a discard that destroys | **B.** No loose items at home, so the save loses nothing. A full pack at home is emptied into a stash or spent by building. *2026-11-29: C was added for rock, sticks and surplus canisters only (R5a, designer's decisions on Open Questions 1 and 13); B still stands for everything else* |
| What Drop Item (G) drops with the panel closed | A: the last filled slot · B: a slot selected on the HUD · C: the lowest-worth slot | **C** (revised by the 2026-11-29 design review; was A). `Add` refills gaps first, so the last slot is not "the last thing picked up", and it is usually the richest, deepest ore: a panic press threw away the best piece. The cheapest slot serves "Sixteen choices" (drop a cheap ore for a richer seam). It is a target rule named in the box before the press, not an automatic drop. With the panel open, G drops the selected slot (Input) |
| Picking up loose items | A: walk over to collect · B: Interact (E) on the item | **B.** Never fills the pack by accident while fleeing; every pick-up is a choice |

---

**R1. The pack container.** Each player has one pack, an Ore & Item Economy
container (its R4) with:

| Property | Value | Notes |
|---|---|---|
| `container_id` | `carried.<playerId>.pack` | Economy, R4 |
| `owner` | that player | Only their own requests touch it (Economy, R4) |
| `slots` | `pack_slots`, 16 | Prototype `pack_slots`, retested |
| `stack_scale` | 1 | One ore piece per slot; 20 rocks or sticks; 2 canisters (Economy, R11) |
| `accepts` | ore, material, item; from Tier 2b also good (heist goods, Stealth & Guard AI R11) | Tools live in the carried tool slots (Tools & Gear). `item` covers Farming's seeds (`item.seed.*`) from Alpha, so the pack takes seeds with no change |

It is created with the profile, never removed, and saved in `carried` at home
(Save & Load, R2). During a run it is not saved; the run marker lists what was
in it at launch (ADR-0003, Decision 3).

**R2. What fills it.** Units enter the pack only through Economy operations in
accepted requests:

- **Mining** adds a piece of ore when it breaks free (`Add(ore, 1)`); if there
  is no room, Mining puts the piece in the world (Economy, Interactions).
- **Gathering** adds rocks or sticks from a valley spot (`Add`, partial).
- **Pick up** (R4) adds a loose unit lying in the world.
- **Stash** moves items from a stash into the pack at home (`Move`).
- **Crafting** may place its output in the pack (`Exchange`), as Crafting
  decides.
- **Building** puts a removed piece's refund into the pack first, then the
  stashes (Building, F4; refused **No room** if it does not all fit).
- **Save & Load** puts items from a piece removed at load into the pack when
  no other container has room (Save & Load, R5); whatever still does not fit
  goes to the `salvage` part, shown at home as the salvage crate, and is never
  destroyed (Save & Load R2, R5; Economy R4). Load is not a request (Economy
  R6).
- **Salvage crate** at home: the player moves items out of it into the pack
  (`Move` or `TakeSlot`; the crate is take-only, Economy R4, Stash).
- **Extraction** adds nothing: the haul is already in the pack and stays there
  until the player unpacks it (Stash, R6; Run Flow, R6).

**R3. What empties it.**

- **Drop** (R5) puts units into the world on a run.
- **Stash** moves units from the pack into a stash at home: `Move`, Quick
  Move, and **Unpack**, one request that moves every slot holding ore or a
  material and leaves items (canisters) in the pack (Stash, R5).
- **Building, Crafting** spend costs from it (`TakeCost`, `Exchange`), in the
  source order they define.
- **Discard** (R5a), at home only, rock, stick and surplus canisters only: `TakeSlot` to
  Economy's discarded-at-home sink (Economy R10).
- **Oxygen** takes a canister when one is used (`Take`).
- **Run Flow** clears it on death or an abandoned run (`Clear`, death sink,
  Economy R8).

**R4. Picking up a loose unit.** Loose units lie in the world on a run: ore that
did not fit when mined, and anything dropped. The player looks at one and
presses Interact (E). **Targeting:** of the loose units within
`pickup_range_m`, the one nearest the crosshair ray is targeted and drawn with
the shared cream rim. Its offer distance is the closest approach of its centre
along the view ray, and it is targetable only when that distance is less than
the `InteractBlock` hit distance, so a unit behind a rock or wall cannot be
picked up through it; as a surface offer it gets the arbiter's surface margin
over gather volumes (Gathering R2; ADR-0006 choice 7; designer, 2026-11-30). **Regrab grace:** for `drop_regrab_s` (3 s) after a
drop, the unit just dropped is targeted when it is in range **and no other
loose unit lies within `drop_regrab_cone_deg` (5°) of the crosshair ray**; the
crosshair always wins, so the swap "drop the cheap stack, press E on the rich
piece in front" takes the rich piece (revised 2026-11-29 by the re-review).
While the grace runs, the drop's feedback line reads "Dropped [item] × [n],
E to take back". Same-item drops at one spot stay separate units (never
merged), each targetable. The request `PickUp(worldUnitId)` is checked by Pack:

1. **Too far** (reason code `too_far`, owned here) if the unit is out of
   reach of the player's reported position (the feet point, Player
   Controller R8), by Gathering's reach rule (its F3): horizontal distance
   more than `pickup_range_m` (2.5 m), or a height difference more than
   Gathering's `gather_height_m` (1.5 m). Exactly `pickup_range_m` is in
   range.
2. Otherwise `Add(pack, id, count, world)` (Economy, R6). If it places 0:
   refused `no_room` (Economy's code), shown as "Pack full". If some fit, the
   rest stays in the world as a smaller loose unit.
3. The unit leaves the world in the same step (Economy, R7).

At home there are no loose units (R5), so pick-up applies only on a run.
Gathering's valley spots are not loose units; they are Gathering's.

**R5. Dropping.** On a run, the player drops in two ways:

- **Drop Item (G), panel closed:** drops the whole stack in the **drop
  target**, chosen by these keys in order:
  1. the last overflow slot, if any exist (so the pack returns within
     capacity first);
  2. otherwise a slot holding ore or a material (or, from Tier 2b, a good)
     before a slot holding an item (canisters, later meals): items are
     dropped last, even at worth 0;
  3. among those, the **lowest worth per unit** (Economy F5's per-unit
     worth);
  4. among equals, the highest index.

  A pack holding rocks drops rocks first; a pack of ore drops its cheapest
  ore. Two slots of the same item are interchangeable, so the box names the
  item and count, never a slot number. The pack box names the drop target
  before the press (UI Requirements).
- **Drop Item (G), panel open (Run Pack):** drops the whole stack in the
  **selected** slot (Input, Drop Item). The selection opens on the drop
  target and moves with Navigate (arrow keys) or the mouse hover.
- **Alternate Click (right mouse) in the pack panel (Run Pack):** drops the
  whole stack in the clicked slot.

The request `Drop(slot)` uses Economy's `TakeSlot(pack, slot, world)`: it takes
that slot's whole stack and creates a loose unit in the world `drop_distance_m`
in front of the player, on the ground. At home it never reaches Pack: drop is
a run action, so the session check refuses it **Wrong place** (Session &
Authority R5), which Pack's hint shows as "Put it in a stash" on Home HUD's
feedback line (Home HUD & Panels R6). On a run it is refused `not_enough` if
the slot is empty (Economy). Every accepted drop writes "Dropped [item] × [n]"
to Run HUD's feedback line, so a drop is named even while the pack box is
faded. A dropped unit can be picked up again (R4) until the run's scene ends;
whatever is still loose then goes to Economy's **left-in-the-world sink**
(Economy R10, "Left in the world"), posted to the ledger by Run Flow. While it
lies in the world during the run it is not a sink (Economy R10, "A unit
dropped or left in the world").

**R5a. Discarding at home** *(decided 2026-11-29 by the designer, Open
Questions 1)*. At home the pack panel offers **Discard** on a slot holding
`material.rock` or `material.stick`, or on a slot of `item.canister.oxygen`
whose whole stack is surplus: the pack's canisters minus that stack still
number at least Oxygen's `canister_carry` (decided 2026-11-29 by the
designer, Open Questions 13, so a full pack of canisters can always be
emptied down to what a run may take). Never on ore, other items or tools.
The request `Discard(slot)` uses `TakeSlot(pack, slot, discard)`: the
whole stack goes to Economy's discarded-at-home sink (Economy R10,
"Discarded at home (rock, stick and surplus canisters)") and is gone. Discard is a home
action in Session & Authority's R5 table, so on a run the session check
refuses it **Wrong place** before Pack runs (the player drops instead, R5).
At home Pack refuses it `cant_discard` (reason code owned here) on a slot
holding anything else, and on a canister stack whose discard would leave
fewer than `canister_carry` canisters in the pack (only the surplus may go),
and `not_enough` on an empty slot.

- **Refusal order** for Pack's requests (`PickUp`, `Drop`, `Discard`): the
  session check first (Session & Authority R4: Unknown player → Duplicate →
  Malformed → Saving → Paused → its R5 cell), then Pack's own codes
  (`too_far`, `cant_discard`), then Economy's (`not_enough`, `no_room`).
- **Feedback:** an accepted Discard writes "Discarded [item] × [n]" on the
  panel's message line (Home HUD & Panels R10.2); a `cant_discard` refusal
  writes "Only rock, sticks and spare canisters can be discarded" there.
- **Button and focus:** Discard is its own focusable button beside the
  selected slot, with no key binding (Input). Focus never opens on it, and
  Navigate reaches it only from its slot. After a discard, focus returns to
  the emptied slot (the button is gone). G and Alternate Click never trigger
  it. There is no confirmation: rock and sticks are worth 0 and gathered
  again in seconds, and a surplus canister (worth 0) is one no run could
  take.

It is the way out of a full pack at home with no stash: the player discards
rocks or sticks, then gathers what a stash costs.

**R6. Fill and weight.** The pack's **fill** is the share of its slots that
hold anything (F1), from 0 to 1. Player Controller reads it with the slow for
the current gait, both owned here, and slows the player (F2; Player
Controller, F1): **sprinting** by up to `full_pack_slow` (0.5), **walking** by
up to `full_pack_walk_slow` (0.3), so a full walk (2.66 m/s) is a walk someone
chooses and a full sprint (3.1 m/s) stays faster than it (F6). The split
answers Player Controller's revision 2 request (its R5 and Open Question 18;
revised 2026-11-29); `full_pack_slow` keeps its name as the sprint slow, so
every escape check that reads it stays valid. Fill counts slots, not units: 20
sticks in one slot weigh as one ore. **The slow applies on a run only**, not
at home, so carrying a haul to the stash never drags (requested by the Player
Controller revision, which resolved its Open Question 8 that way; revised
2026-11-28). Pack offers Player Controller one read-only, injected interface,
the *pack load*: `Fill` (0 to 1, F1), `SprintSlow` (`full_pack_slow`) and
`WalkSlow` (`full_pack_walk_slow`); Player Controller decides from the session
state when the slow applies and which gait share applies. **Every gait that
is not a sprint uses the walk slow:** Sneak and Block apply
`full_pack_walk_slow` with Player Controller's gait share `g`, and holding
Sprint off the forward line (below its `sprint_min_forward`) is a walk.

**R7. Glow.** The pack glows Haul Amber on the player's back (seen by
teammates, later) and its HUD box brightens, in proportion to the share of
slots holding **ore** (F3; Economy's ore kind, not "worth above 0", so
later-tier meals and chits with worth never make it glow). A pack of rocks,
sticks and canisters does not glow. The glow is presentation only; no rule
reads it. Visual Feedback & Lighting owns the glow on the player's back (its
F4); Run HUD owns the box brightening.

**R8. The readouts.** On a run, whenever the pack box is visible (it fades
when idle and returns on any change, Run HUD R1 and Home HUD & Panels F3), it
shows the pack's **worth** (Economy, F5), the largest number on screen (art
bible, Section 7), **at risk** (Economy, R9: worth plus the replacement worth
of carried tools and canisters), fill as filled slots out of 16, and the drop
target (R5). At risk stays on the box all run (decided 2026-11-29 by the
designer: Ore & Item Economy Open Question 16; Open Questions, 8). **Presentation**
(decided 2026-12-01 by the designer: Run HUD R3 wins): the at-risk line is on the
box all run, also while it equals worth; the 2026-11-29 re-review rule that hid it
while equal is withdrawn. A carried tool made only
from rock and stick has a replacement worth of 0; the pack panel (not the box)
shows it on a **per-tool line under the at-risk total**, one line per such
tool, with its re-make cost ("Re-make at home: 2 rock, 4 stick" for the
hammer, Tools & Gear R11) instead of a number (Economy, R9). At home the box shows worth and fill only (Home HUD & Panels,
R1): nothing is at risk and nothing can be dropped there.

**R9. The pack panel.** Open Pack (Tab) opens the panel:

- **On a run (Run Pack):** not modal. Move, Sprint and Use Canister stay live;
  Look and tools stop; the cursor is free (Input, R4). The panel shows the 16
  slots in slot order (no sorting, Economy R6), each with its item and count,
  then any overflow slots in a separate row marked as over capacity, and the
  worth and at-risk readouts. One slot is **selected** (cream focus ring with
  "G Drop" on it); it opens on the drop target (R5) and is the only
  highlight, so the slot G drops is always the one marked. The pointer moves
  the selection only when it moves or clicks; a resting pointer never takes
  it (Home HUD & Panels R10.3's rule), so a cursor left over a rich slot does
  not retarget G. G drops the selected slot; right-click drops the clicked
  slot (R5). The overflow row is labelled "Over capacity" in text and its
  slots have a dashed outline, so it does not rely on colour.
- **At home (Panel):** modal. The same slots with no drop (right-click and G
  do nothing to the pack), worth only, and a **Discard** button on the
  selected slot when it holds rock, sticks or surplus canisters (R5a); Home HUD & Panels places the tool
  slots and the storm details beside it (its R10). When a stash or workbench
  is open, its panel shows the pack beside it and owns the moves (Stash,
  Crafting); Open Pack does nothing while such a panel is open.
- Closing: Open Pack again, or Pause / Back (Escape), which closes the panel
  back to the context it was opened from (Input).

**R10. What the pack does not do in the MVP.** No sorting, splitting, slot
dragging, auto-pickup, auto-drop, using items from the pack (canisters are
used with Q, Oxygen), weight per item, or size upgrades. Pack size upgrades
are a Tier 1a gear question (Open Questions, 3).

**R11. What other systems read from the pack** (pointed to, not redefined):

- **Published pack state.** The pack's slots (ids and counts), fill and drop
  target are published state, read by the HUDs, Visual Feedback & Lighting
  and Player Controller through Session & Authority's state publication (its
  Dependencies row for Pack). Only accepted requests change it.
- **Full.** When an accepted `Add` brings the pack to 16 of 16 filled slots,
  Run HUD pulses the box once, shows "Pack full" and plays the full cue (Run
  HUD, R3).
- **Canisters at launch.** Run Flow checks the pack at launch and refuses a
  run with more than `canister_carry` canisters (Oxygen, R6).
- **Dodge.** Player Controller refuses a dodge at full fill (its dodge rule,
  Tier 3).
- **Death.** The dropped pack is the last thing with colour as the world
  drains (Visual Feedback & Lighting, R5; Run Flow).


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Eat (Alpha; Farming R9).** At home a meal stack in the pack panel offers
  **Eat** (a panel button) with its bonus ("+35 health next run"); none on a
  run.
- **Plant and harvest (Alpha; Farming).** Planting takes one seed from the
  pack (the planting sink); a harvest `Add`s the crop and one seed into the
  pack and is refused "No room" if the whole harvest does not fit. Meals and
  seeds are items or materials, never ore, so they add fill but never glow
  (R7, F3).

### States and Transitions

A pack slot is Empty or Filled (Ore & Item Economy, States). The pack:

| State | Meaning | Saved? |
|---|---|---|
| **At home** | Session At Home: pick-up has nothing to pick, drop is refused by the session check (Wrong place), Discard of rock, sticks and surplus canisters allowed (R5a), stash and crafting moves allowed | Yes, in `carried` at every save point |
| **On a run** | Session In Run: pick-up and drop allowed | No; the run marker holds its launch contents |
| **Frozen** | Launching Run, Ending Run or paused: every Pack request refused by the session check (Session & Authority, R5) | — |

| From | To | Trigger |
|---|---|---|
| At home | On a run | The run launches; the run marker records the pack's contents (ADR-0003, Decision 3) |
| On a run | At home | Extraction: the pack keeps its contents; the haul stays in it until the player unpacks into a stash (Stash, R6; Run Flow, R6) |
| On a run | At home, emptied | Death, or an abandoned run found at start-up: `Clear(death)` (Run Flow) |
| At home or On a run | Frozen | Session state or pause |
| Frozen | The state it left | The session allows requests again |

The panel is Closed, Open on a run (not modal) or Open at home (modal).
Entering Frozen closes it (Input).

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Ore & Item Economy (4) | In | The container contract, operations, refusals, worth (F5), at risk (R9), the discarded-at-home sink (R10) | Ore & Item Economy |
| Session & Authority (2) | In | Requests `PickUp`, `Drop` (run actions) and `Discard` (a home action); the session check; save points at home | Session & Authority |
| Input (3) | In | Open Pack, Drop Item, Interact, Alternate Click, Navigate and Confirm (the Discard button); the Run Pack and Panel contexts | Input |
| Player Controller (6) | Both | Out: fill, `full_pack_slow` (sprint) and `full_pack_walk_slow` (walk) (R6). In: position for the pick-up range | Pack owns the values; Player Controller applies them |
| Creature AI (20), Asteroid World (16) | Out | `full_pack_slow` and `full_pack_walk_slow` for their own escape and walk-back checks | Pack owns the values; they own their checks |
| Mining (21) | In | `Add(ore, 1)` on break; overflow goes to the world | Mining |
| Gathering (10) | In | `Add` rock or stick | Gathering |
| Stash (12) | Both | `Move`, Quick Move and Unpack between pack and stash; the stash panel shows the pack | Stash |
| Building (11), Crafting (13) | Both | The pack as a cost source; Crafting's output target; Building's removal refund | Building, Crafting |
| Farming (Alpha) | Both | Seeds taken on planting; harvest added; Eat on a meal stack | Farming |
| Oxygen (19) | Out | `Take(item.canister.oxygen, 1)` | Oxygen |
| Run Flow (22) | Both | `Clear(death)`; worth at launch and at extraction for haul worth (Economy, R9); the canister check at launch; the left-in-the-world sink at scene end | Run Flow |
| Save & Load (7) | Out | The pack in `carried`, at home | Save & Load (frame); Pack (contents) |
| Run HUD (24), Home HUD & Panels (15) | Out | The pack box: worth, at risk, fill, glow, the next drop | The HUDs place it; Pack defines it |
| Visual Feedback & Lighting (25) | Out | Glow level (F3) | Visual Feedback & Lighting |

## Formulas

**Systems-designer lens applied** (`lens-systems-designer.md`, in-session;
re-checked by the 2026-11-29 design review with a spawned `systems-designer`):
every variable put at its minimum, its maximum and 0. One intended loop: a
fuller pack is slower (F2), which makes carrying more riskier; the player damps
it by leaving or dropping. A second, slower loop is not modelled here: a slower
walk back also spends more oxygen (Open Questions, 9). Worth and at risk are
Ore & Item Economy's (its F5 and R9) and are not restated.

**Overflow slots** (Economy, Edge Cases: kept after a patch lowers capacity)
are excluded from F1 and F3 and counted in worth (Economy F5). So fill and
glow never exceed 1 by definition, not by capping.

**Name used here.** `burrower_speed` is Creature AI's burrower
`move_speed_mps` while chasing (4.4); `chase_time` is its `chase_time_s` (16);
`aggro_m` is its burrower `aggro_m` (6). The registry entry `burrower_speed`
names the same value.

### F1. Fill

The `pack_fill` formula is defined as:

`fill = filled_slots / pack_slots`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| filled_slots | int, `count` | 0 to `pack_slots` | calculated | Indexed slots holding anything (any count); overflow slots never count |
| pack_slots | int, `count` | 8 to 40 | data file (`tuning.pack`) | Slots in the pack |
| fill | float, share | 0 to 1 | calculated | How full the pack is |

**Output Range:** 0 (empty) to 1 (every slot used), in steps of 1/16 with MVP
values.
**Boundaries:** `pack_slots` has no 0 in range, so no division by zero.
Overflow slots are not counted, so fill never exceeds 1.
**Example:** 12 slots of ore and 1 slot of 20 sticks: 13 / 16 = **0.8125**.

### F2. Speed factor passed to Player Controller

The `pack_speed_factor` formula is defined as:

`factor = 1 − slow_gait × fill`, where `slow_gait` is `full_pack_slow` when
sprinting and `full_pack_walk_slow` when walking

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| full_pack_slow | float, share | 0 to 0.6 | data file (`tuning.pack`) | Share of sprint speed lost when full (0.5) |
| full_pack_walk_slow | float, share | 0 to 0.6 | data file (`tuning.pack`) | Share of walk speed lost when full (0.3) |
| fill | float, share | 0 to 1 | calculated (F1) | How full the pack is |
| factor | float | 0.4 to 1 | calculated | Multiplier on the gait's speed (Player Controller, F1, which also applies its gait share `g` for Sneak and Block) |

**Output Range:** sprint 1 (empty) to 0.5 (full), walk 1 to 0.7 (MVP values);
never below 0.4 at the range limits, so a full pack never stops the player.
**Boundaries:** a slow of 0 makes that gait weightless (allowed for a
playtest; a sprint slow of 0 removes the escape checks, F4). At 0.6 a full
pack moves at 40% speed.
**Example:** fill 0.8125: sprint 1 − 0.5 × 0.8125 = **0.594**, 6.2 × 0.594 =
3.68 m/s; walk 1 − 0.3 × 0.8125 = 0.756, 3.8 × 0.756 = 2.87 m/s. At home the
factor is not applied (R6).

### F3. Glow

The `pack_glow` formula is defined as:

`glow = ore_slots / pack_slots`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| ore_slots | int, `count` | 0 to `pack_slots` | calculated | Indexed slots holding an item of Economy's **ore** kind; overflow slots never count |
| pack_slots | int, `count` | 8 to 40 | data file | Slots in the pack |
| glow | float, share | 0 to 1 | calculated | Glow level handed to Presentation |

**Output Range:** 0 (no ore) to 1 (every slot ore). Presentation maps it to
brightness (Visual Feedback & Lighting, F4); the mapping is art, not rules.
**Boundaries:** a pack full of rocks has glow 0 and fill 1: heavy and dark, by
design (Economy, R9). Glow never depends on which ore, so tier reads from the
worth number and the ore's own colour, not the glow (a worth-based glow for
co-op is Open Question 5). Later-tier items with worth (meals, chits) are not
ore and never glow.
**Example:** 12 ore and 1 stick slot: glow 12 / 16 = **0.75**.

### F4. Escape checks: long-race crossover and catch fill (design checks)

Two related checks, both warnings from Pack's CI tests (below), never refusals.

**F4a.** The `escape_crossover_fill` formula (the long-race limit: the fill
above which a sprinting player loses ground at all) is defined as:

`f* = (1 − burrower_speed / sprint_speed) / full_pack_slow`

**F4b.** The `escape_catch_fill` formula (the fill above which a burrower that
starts `d` metres behind actually catches a sprinting player before its chase
times out) is defined as:

`f_catch(d) = (1 − (burrower_speed − d / chase_time) / sprint_speed) / full_pack_slow`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| burrower_speed | float, m/s | 1 to 10 | data file (Creature AI, burrower `move_speed_mps`) | The fastest chaser in the MVP |
| sprint_speed | float, m/s | 3 to 12 | data file (Player Controller) | Empty-pack sprint |
| full_pack_slow | float, share | 0 to 0.6 | data file | This doc's sprint slow |
| chase_time | float, s | 1 to 60 | data file (Creature AI, `chase_time_s`) | How long a burrower chases before giving up (16) |
| d | float, m | `aggro_m` (6) and 10 | Creature AI's `aggro_m`; Player Controller's escape target distance | Starting gap |
| f*, f_catch | float, share | any real number, or infinite; meaningful 0 to 1 | calculated | Fills at which escape fails |

**Output Range (MVP values):** `f*` = (1 − 4.4 / 6.2) / 0.5 = **0.581** (9.3
of 16 slots); `f_catch(10)` = (1 − 3.775 / 6.2) / 0.5 = **0.782** (12.5
slots); `f_catch(6)` = (1 − 4.025 / 6.2) / 0.5 = **0.702** (11.2 slots). So
between about 9 and 11 slots the player loses ground but the chase times out
first; from about 11 to 13 slots up a burrower that starts close catches them.

**Warnings.** The CI test reports **every** warning that applies (revised
2026-11-29 by the re-review: stopping at the first one hid a second failure);
the numbers give the display order only.

1. Empty-pack speed:
   - **1a.** `burrower_speed − aggro_m / chase_time ≥ sprint_speed`: a
     burrower catches even an empty pack from `aggro_m` before its chase
     times out: warned "caught even when empty".
   - **1b.** Otherwise, `burrower_speed ≥ sprint_speed`: an empty pack never
     gains ground (F5's `t_gain` is infinite): warned "empty pack never
     gains". This is the same test as F5's gain target failing on its
     denominator, reported once here.
2. `full_pack_slow` = 0: no crossover: warned "no crossover"; F4a and F4b
   are not computed (they divide by the slow) and are reported as infinite,
   so rules 3 and 4 are skipped; F5 reports its own results.
3. `f*` < 0.5: a half-full pack already loses the long race: warned.
4. `f_catch(aggro_m)` > 0.75: Player Controller's mid-fill target fails (fill
   0.75 must be caught from `aggro_m` within `chase_time`, its R5): warned,
   with F5's mid-fill `t_caught` attached. It is exactly F5's mid-fill check
   (for a positive slow, `f_catch(aggro_m)` > 0.75 if and only if
   `t_caught(0.75, aggro_m)` > `chase_time`), so it is reported once, here.
   At MVP speeds it passes for any `full_pack_slow` of at least **0.468**.

**Boundaries:** `f*` and `f_catch` can be negative (burrower faster than an
empty sprint) or above 1 (a full pack escapes; for example 18.3 with burrower
1, sprint 12, slow 0.05), so the registry's range for them must not be
[0, 1]. When `d / chase_time` > `burrower_speed`, `f_catch(d)` exceeds
`1 / full_pack_slow`: the burrower can never close `d` in time, at any fill.
`aggro_m`'s range is Creature AI's (its burrower tuning table).
**Example:** with 9 slots full the player still gains on a burrower (4.46 m/s
against 4.4); with 10 (fill 0.625, 4.26 m/s) they lose ground at 0.14 m/s and
a burrower 10 m back would need 73 s, past its 16 s chase; with 13 (fill
0.8125, 3.68 m/s) it closes 0.72 m/s and catches them from 10 m in 13.9 s.

### F5. Escape times (design check)

The `escape_times` formula is defined as:

`t_caught = d / (burrower_speed − sprint_speed × (1 − full_pack_slow × fill))`
at full fill (fill 1, d 10 m) and at the mid-fill target (fill 0.75, d =
`aggro_m`), and
`t_gain = d / (sprint_speed − burrower_speed)` with an empty pack (d 10 m)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| d | float, `m` | 10, or `aggro_m` (6) | Player Controller's escape target distance; Creature AI's `aggro_m` | Starting gap to the burrower |
| fill | float, share | 1 or 0.75 | Player Controller's targets (R5) | The fill checked |
| burrower_speed | float, m/s | 1 to 10 | data file (Creature AI) | Chaser speed |
| sprint_speed | float, m/s | 3 to 12 | data file (Player Controller) | Empty-pack sprint |
| full_pack_slow | float, share | 0 to 0.6 | data file | This doc's sprint slow |
| t_caught | float, `s` | 0 and up; infinite if the pack is not slower than the burrower | calculated | Time for a burrower to close `d` on a sprinting player |
| t_gain | float, `s` | 0 and up; infinite if sprint is not faster than the burrower | calculated | Time for an empty-pack sprinter to open 10 m more (quoted from Player Controller: it does not involve Pack's values) |

**Output Range:** with MVP values `t_caught`(full, 10 m) = 10 / (4.4 − 3.1) =
**7.7 s**; `t_caught`(0.75, 6 m) = 6 / (4.4 − 3.875) = **11.4 s**; and
`t_gain` = 10 / 1.8 = **5.6 s**. Player Controller's targets are full
`t_caught` ≤ 8 s, mid-fill `t_caught` ≤ `chase_time` (16 s) and `t_gain` ≤ 6 s;
Pack's CI test warns (does not fail the catalog) when any is missed. A mid-fill miss is
reported as F4 rule 4 and an infinite `t_gain` as F4 rule 1b (the same tests),
so each failure appears once; a finite `t_gain` above 6 s is reported here, and
so is the mid-fill result when F4 rule 2 (slow 0) skips rule 4. With the prototype's
0.35, full `t_caught` would be 27 s, longer than the burrower's `chase_time`
(16 s): a full pack would get away, which is why the slow was raised.
**Scope:** an ideal straight sprint at full speed. It leaves out the start ramp,
which makes both checks slightly worse, not better: a player starting from rest
loses about half a ramp of distance. At full fill the ramp is Player
Controller's `accel_time` × its `full_pack_accel_mult` (0.12 × 1.5 = 0.18 s),
which costs about 0.28 m of gap, so `t_caught` is about **7.5 s** (still inside
8 s, a thin margin: Open Question 7). With an empty pack the 0.12 s ramp costs
about 0.37 m, so `t_gain` is about **5.8 s** (still inside 6 s). Also left
out: dodge (Tier 3, refused at full fill but
faster than a burrower at 15 of 16), and Hunter Escalation's speed steps; each
of those docs re-runs this check when it adds speed.
**Boundaries:** a denominator of 0 or less means never caught (or never
gaining): reported as infinite and warned. `full_pack_slow` must be at least
**0.492** (exactly 1 − 3.15 / 6.2) for full `t_caught` ≤ 8 s at MVP speeds; at
0.49 it is 8.08 s, a miss. The smallest value on the knob's 0.05 grid that
passes is 0.5.
**Example:** slow 0.45: full-pack sprint 3.41 m/s, `t_caught` = 10 / 0.99 =
10.1 s: warned.

### F6. Gait order (design check)

The `full_pack_gait_order` check is defined as:

`walk_speed × (1 − full_pack_walk_slow) < sprint_speed × (1 − full_pack_slow)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| walk_speed | float, m/s | Player Controller's range | data file (Player Controller) | Empty-pack walk (3.8) |
| sprint_speed | float, m/s | 3 to 12 | data file (Player Controller) | Empty-pack sprint (6.2) |
| full_pack_walk_slow, full_pack_slow | float, share | 0 to 0.6 | data file | This doc's slows |

**Output:** true or false. MVP values: 3.8 × 0.7 = **2.66** < 6.2 × 0.5 =
**3.1**: true. False raises a CI-test warning: a full walk at least as fast
as a full sprint means sprinting stops paying off with a heavy pack.
**Example:** walk slow 0.1: 3.42 ≥ 3.1: warned.

**Who runs F4 to F6, and when.** They read three tuning sets (Pack, Player
Controller, Creature AI), so they are **Pack's own CI tests** reading the
loaded catalog, not runtime validation: the runtime catalog has no warning
tier, and checks spanning two systems' values are owner CI tests (Game Data &
Tuning, R3). Pack owns the formulas, the tests and their warning text. A live
change to a key they read (`full_pack_slow` and `full_pack_walk_slow` apply
live) is not re-checked at runtime; the next CI run reports it.

## Edge Cases

**Systems-designer lens applied** to Sections C and D as written; every case
found is included. Cases added by the 2026-11-29 design review are marked
*(review)*.

**Filling**

- **If a piece of ore breaks free with the pack full**: Mining puts it in the
  world at the seam (Economy, Interactions); the player can drop something and
  pick it up (R4, R5).
- **If a pick-up only partly fits** (a dropped stack of 20 sticks, room for
  7): 7 enter, 13 stay in the world as a smaller loose unit.
- **If two players pick up the same loose unit in one tick** (co-op, later):
  arrival order (Session & Authority, R4); the second gets what is left or
  `no_room`/nothing. A unit never splits into more than it held.
- **If the player is just outside `pickup_range_m`**: `too_far`. The interact
  prompt (Gathering's and Pack's shared cream rim) is shown only within range,
  so a refusal is rare. Exactly at `pickup_range_m` is in range.
- **If several loose units are in range** *(review)*: the one nearest the
  crosshair ray is targeted (R4); for `drop_regrab_s` after a drop the unit
  just dropped wins only when no other unit lies within
  `drop_regrab_cone_deg` of the ray, so a swap takes the piece the player
  looks at.

**Dropping**

- **If Drop Item is pressed with an empty pack**: refused `not_enough`;
  nothing shown but a short "Pack empty" on the feedback line.
- **If the drop point is inside a wall or off a ledge** (the player faces a
  wall, or stands at an edge): the unit is placed at the nearest open ground
  between the player and the drop point; never inside geometry and never in
  the air.
- **If the player drops a canister**: allowed; it is an item like any other,
  and the whole stack goes (2 canisters in one slot drop together; the box
  names the count). G with the panel closed drops items last (R5).
- **If the player drops at home**: refused by the session check, **Wrong
  place** (drop is a run action, Session & Authority R5), shown as "Put it in
  a stash".
- **If the player comes home with a full pack and no stash** (Open Question 1,
  decided): they discard a stack of rock or sticks (R5a), then gather the
  stash's cost (Building). A pack of only ore and items has no discard beyond
  surplus canisters; it is
  spent by building or crafting, or taken on the next run, where the player
  drops what they choose. First Run Guidance has the player build a stash
  before the first launch (its G5), so this is rare for a guided player.
- **If the pack at home is full, holds more than `canister_carry` canisters
  and no rock or sticks, and the player owns no stash** *(re-review; decided
  2026-11-29, Open Question 13)*: Run Flow refuses the launch ("Take at most
  2 canisters", Oxygen R6), so the player discards surplus canister stacks
  (R5a) until the pack holds no more than `canister_carry`, which frees slots
  for a stash's cost and allows the launch. Discard never takes the pack
  below `canister_carry` canisters, so a player cannot strip the canisters a
  run may take by mistake.
- **If Discard is pressed on rock or sticks while a stash or workbench panel
  is open**: the Discard button lives in the home pack panel only (R9);
  the stash panel owns its own moves, so there is no Discard there.
- **If the pack has overflow slots on a run** *(review)*: G with the panel
  closed drops the last overflow slot first (R5); fill and glow ignore
  overflow slots (F1, F3).
- **If loose units are left when the run ends** (extraction or death): they go
  to Economy's left-in-the-world sink at scene end, posted by Run Flow (Economy
  R10), and are not counted as haul.
- **If the player presses G by accident on a valuable stack** *(review)*: the
  unit lands `drop_distance_m` ahead and is targeted first for
  `drop_regrab_s`, so one E press takes it back; the feedback line names what
  dropped. There is no confirmation and no undo beyond that.

**Weight and glow**

- **If the pack holds only rocks and sticks**: full weight on a run (fill
  counts slots), no glow. Accepted: rocks are heavy, not valuable.
- **If a patch lowers `pack_slots` below the filled count** (an old save):
  overflow slots (Economy, Edge Cases) hold the extra; fill and glow count
  indexed slots only, so they reach 1 at most; worth still counts the overflow
  (Economy F5); nothing is deleted. The player empties overflow into a stash.
- **If `full_pack_slow` is set to 0 in a playtest**: no sprint slow; F4
  reports "no crossover" and F5 infinite.
- **If a later-tier meal or chit with worth is in the pack**: it adds fill and
  worth but no glow (F3 counts ore only).

**Panel**

- **If the player is chased with the panel open** *(review)*: legs stay live
  (Move, Sprint) but Look does not, so the player can only run where they face;
  closing with Tab or Escape restores the view at once. Accepted: the panel is
  a choice to look down; a hit while it is open does not close it (Run HUD's
  hit chevron still shows).
- **If Open Pack is pressed while a stash or workbench panel is open at
  home**: nothing happens; that panel already shows the pack (R9).

**Death, quit, launch, extraction**

- **If the player dies with the panel open**: the panel closes (Frozen), the
  pack is cleared by Run Flow.
- **If the player quits mid-run**: the next start resolves the run as abandoned
  and the pack's launch contents, already listed in the marker, are lost
  (ADR-0002, Decision 4). Anything picked up during the run was never saved
  and is gone too.
- **If the game crashes during extraction (Ending Run)** *(review)*: the pack
  is Frozen; which side of the extraction save point the crash lands on is Run
  Flow's and Save & Load's order (ADR-0003): before the home save is written,
  the marker still stands and the run resolves as abandoned; after it, the
  marker is gone and the haul is home. Never both, never neither.
- **If the player launches a run with rocks in the pack**: allowed; they take
  slots and slow the player and are lost on death, though at worth 0 their
  loss costs nothing: the real cost is speed (ADR-0003, Decision 3: the marker
  lists them).
- **If the player launches with last run's haul still in the pack**
  *(review)*: allowed; it is at risk again and is not part of this run's haul
  worth (Economy, R9). Whether the launch prompt warns about it is Open
  Question 8.
- **If the player extracts with a full pack**: the haul stays in the pack
  (Stash, R6); its contents are counted for haul worth at extraction (Economy,
  R9).

**Degenerate strategies checked**

- **Dropping ore to sprint away, then coming back for it**: allowed and good:
  a real choice with a cost (time, risk of losing it when the run ends).
- **Leaving the pack at home empty to be fast on runs**: the pack starts empty
  anyway; no gain.
- **Stuffing the pack with rocks to "hide" ore worth**: no effect; worth is the
  sum of ore worth.
- **Filling slots with single sticks to block ore pick-up on purpose**: no
  benefit to the player.
- **Using ore left in the world as free storage during a run** *(review)*:
  allowed; it is lost at scene end (Economy R10), so it only defers a choice.
- **Pressing G repeatedly to dump cheap slots before a fight**: allowed and
  intended; each press drops the current cheapest slot and names it.

## Dependencies

### Upstream (this system depends on)

| System | Hard / soft | Interface | Status |
|---|---|---|---|
| Ore & Item Economy (4) | Hard | Container contract (R4), operations and refusals (R6: `Add`, `TakeSlot`, `Move`, codes), worth (F5), at risk (R9), death sink (R8), left-in-the-world and discarded-at-home sinks (R10), the salvage container (R4) | Designed |
| Session & Authority (2) | Hard | Requests (`PickUp` and `Drop` as run actions, `Discard` as a home action), the session check and its refusal order, state publication | Designed |
| Input (3) | Hard | Open Pack, Drop Item, Interact, Alternate Click, Navigate, Pause / Back; Run Pack and Panel contexts | Designed |
| Player Controller (6) | Soft | Position for the pick-up range | Designed |
| Creature AI (20) | Soft | Burrower `move_speed_mps`, `chase_time_s`, `aggro_m` for the escape checks (F4, F5) | Approved |
| Game Data & Tuning (1) | Hard | `tuning.pack` (`pack_slots`, `full_pack_slow`, `full_pack_walk_slow`, `drop_regrab_s`, `drop_regrab_cone_deg`), validation, the F4 to F6 CI checks | Approved |
| Save & Load (7) | Hard | The pack in `carried` saved at home; items removed at load (overflow to the `salvage` crate) | Approved; its R2 names Pack as owner of `carried`, matching (moved from Downstream 2026-11-30, cross-GDD review: Save & Load lists Pack as its dependent) |

### Downstream (systems that depend on this one)

Status as checked by the 2026-11-29 re-review (all these docs exist).

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Player Controller (6) | Hard | Fill and the slow per gait (R6) | Designed; lists Pack. Its Open Question 18 (gait split and mid-fill target) is closed as answered here (R6, F2, F5) |
| Gathering (10) | Hard | The pack as the target of `Add` | Designed; lists Pack |
| Mining (21) | Hard | The pack as the target of `Add(ore, 1)`; overflow to the world | Designed; lists Pack |
| Stash (12) | Hard | The pack beside the stash; `Move`, Quick Move, Unpack; the haul stays in the pack (its R6) | Designed; lists Pack |
| Run Flow (22) | Hard | `Clear(death)`; worth at launch and extraction; canister check; left-in-the-world sink | Designed; lists Pack |
| Oxygen (19) | Hard | Canisters in the pack; `canister_carry` | Designed; lists Pack |
| Run HUD (24), Home HUD & Panels (15) | Hard | The pack box and panel (R8, R9); full cue (Run HUD R3); idle fade | Designed; both list Pack |
| Visual Feedback & Lighting (25) | Soft | Glow level (F3); the dropped pack at death | Designed; lists Pack; its F4 uses F3 |
| Crafting (13) | Hard | The pack as a cost source and output target | Designed; lists Pack (Hard) |
| Building (11) | Hard | The pack as first cost source and refund target | Designed; lists Pack (hard) |
| Creature AI (20), Asteroid World (16) | Soft | `full_pack_slow` (and, after this revision, `full_pack_walk_slow`) for their checks | Designed; both list Pack (soft) |
| Tools & Gear (9) | Soft | The pack refuses tools (`cant_go_there`) | Designed; lists Pack (soft); its Interactions row numbers Pack "(5)", not (8) |
| Farming (Alpha) | Hard | Seeds, harvest, Eat | Designed; lists Pack (hard) |

Input (3) and Session & Authority (2) are upstream (above), not dependents: they
read Pack's requests and published state. Reconciled 2026-11-30 (cross-GDD
review C5): Session & Authority's home-action row names Discard, and Input's
Drop Item row uses the cheapest-slot drop target, so neither gap remains.

Bidirectional check: Ore & Item Economy's Interactions list "Pack (8)", with
`Add` from the world and `TakeSlot` to the world, matching. Game Data &
Tuning lists `tuning.pack` (pack_slots 16, `full_pack_slow` 0.5, pointing to
this doc) with Pack as owner, also listing `full_pack_walk_slow` and
`drop_regrab_s`, matching; `drop_regrab_cone_deg` (added by the re-review) is
not yet listed. Building, Tools & Gear and Farming list Pack. The systems index (Depends On re-derived 2026-11-30) lists this doc's Hard
upstream rows, matching; Soft rows are kept here only. Since 2026-11-30 that adds
Game Data & Tuning and Save & Load (Open Questions, 4).

## Tuning Knobs

### This system's tuning set: `tuning.pack`

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `pack_slots` | int | 16 | 8 | 40 | 1 | count | restart | Every seam forces a drop; runs end at once | No choice; the 16-slot tension is gone | *Prototype*, retested (Economy, R4) |
| `full_pack_slow` | float | 0.5 | 0 | 0.6 | 0.05 | share | live | Below 0.492: a full pack outlasts the escape target (at 0.35 it takes 27 s to be caught from 10 m, past `chase_time` 16 s); below 0.468 the mid-fill target fails too (F4 rule 4) | Above 0.571 (with the walk slow at 0.3): a full sprint is no faster than a full walk (F6); above 0.581: F4a `f*` drops below 0.5, a half-full pack loses the long race | The **sprint** slow. Raised from the prototype's 0.35 (itself raised from 0.2 in retest round 2) to meet Player Controller's escape targets (F5); provisional, unplayed in Unity. Safe window at MVP speeds 0.492 to 0.571: 0.5 or 0.55 on the grid |
| `full_pack_walk_slow` | float | 0.3 | 0 | 0.6 | 0.05 | share | live | Full walk as fast as a full sprint (F6 fails at or below 0.184 with the sprint slow at 0.5): sprinting stops paying off | Above about 0.455: a full walk (below 2.07 m/s) can no longer dodge a glob (Creature AI F4, with its 0.25 s `dodge_reaction_s`); higher still, Asteroid World's walk-back limit shrinks and players hold Sprint all the way home | Added 2026-11-29 at Player Controller's request (its R5, revision 2, creative director's choice B); provisional |
| `pickup_range_m` | float | 2.5 | 1.0 | 5.0 | 0.1 | m | live | Fiddly pick-ups | Picks up through walls of rock | Arm's reach plus a step; below Mining's 3.6 m |
| `drop_distance_m` | float | 1.0 | 0.5 | 3.0 | 0.1 | m | live | Drops at the feet, hard to see | Drops out of sight | In view, easy to pick up again |
| `drop_regrab_s` | float | 3.0 | 0 | 10 | 0.5 | s | live | An accidental drop is hard to retarget in clutter | A stale grace retargets a unit the player has walked away from | Added 2026-11-29 (UX review): one press takes back an accidental drop |
| `drop_regrab_cone_deg` | float | 5 | 0 | 15 | 1 | deg | live | 0: the grace only applies with nothing else in range at all | The just-dropped unit steals the prompt from the unit under the crosshair, breaking the swap | Added 2026-11-29 by the re-review (creative director): the crosshair always wins over the grace |

**Constraints:** `full_pack_slow` within the F4 to F6 window (0.492 to 0.571
at MVP speeds with the walk slow at 0.3, checked by Pack's CI tests F4 to F6,
not by a hard limit); F6:
`walk_speed × (1 − full_pack_walk_slow) < sprint_speed × (1 − full_pack_slow)`;
`drop_distance_m` ≤ `pickup_range_m`, so a drop can always be picked up from
where the player stands. **Interacts:** `full_pack_slow` with Player
Controller's `sprint_speed` and Creature AI's burrower `move_speed_mps`,
`chase_time_s` and `aggro_m` (F4, F5): name all of them in any balance pass.
`full_pack_walk_slow` with `walk_speed` (F6) and with Creature AI's and
Asteroid World's walk checks. `pack_slots` with every ore's `stack_max`
(Economy): ore at 1 per slot is what makes 16 slots a choice. Pack owns no
definition kind: its container's numbers are the `tuning.pack` keys above, each
with its own `apply` (`pack_slots` `restart`: a lowered capacity needs Save &
Load's overflow rule, Edge Cases).

### Knobs owned elsewhere (pointed to, not duplicated)

| Knob | Owner | Used here in |
|---|---|---|
| `stack_max` per item, `worth`, kind | Ore & Item Economy | Slot capacity; worth; drop target (R5); glow counts ore kind (F3) |
| `walk_speed`, `sprint_speed` | Player Controller | F2 examples, F4 to F6 |
| burrower `move_speed_mps` (`burrower_speed`), `chase_time_s`, `aggro_m` | Creature AI | F4, F5 |
| `canister_carry` | Oxygen | How many canisters may be carried (R11) |
| `run_pack_idle_s`, `fade_s` | Run HUD, Home HUD & Panels | When the pack box fades (R8) |

## Visual/Audio Requirements

**Art-director lens applied** (`lens-specialists.md`, Visual/Audio row; art
bible Sections 1, 4, 5 and 7 read by heading). Required for this `Gameplay`
system.

**Art bible principles that apply most directly:**

- **Visual rule:** "The most saturated thing on screen is always something you
  could carry home." The pack's glow is Haul Amber `#FFAE00`, "the pack glow:
  fortune" (Section 4).
- **Section 5:** the pack is "the only box on a living silhouette", square and
  straight-edged, and "its glow shows each teammate's stake".
- **Section 7:** the pack box sits bottom-right, "a filling box with its worth
  as a number"; the worth is "the largest text on screen"; "The worth ticks up
  with a small pop for each ore; the pack box brightens as it fills"; on death
  "the HUD drains to grey with the world".

**Visual feedback for this system's events:**

| Event | What the player sees | Constraint |
|---|---|---|
| Ore enters the pack | The piece flies to the pack (Mining owns the flight); the worth number ticks up with a small pop; one more slot segment fills **solid** in the box | Fixed-width digits, so the number does not jitter |
| Rock, stick or canister enters | A slot segment fills **hollow** (outlined, not solid); no pop on the worth, no glow change | Worth 0 must look like worth 0, by shape as well as by glow, so it does not rely on colour or brightness alone |
| Glow rises (F3) | The box's amber brightens; on a teammate (later) the pack's back panel glows amber, visible at 30 m (Section 5, Detail at distance) | Uses bloom (art bible, Section 8: bloom-dependent glow needs the performance check) |
| Drop | The stack appears on the ground in front with a soft thud; the worth ticks down; the slot empties; "Dropped [item] × [n]" on Run HUD's feedback line | No magenta, no warning colour: dropping is a choice, not a danger |
| Pick-up refused (`no_room`, `too_far`) | A short text on Run HUD's feedback line ("Pack full", "Too far") | Not by colour alone |
| Death | The box drains to grey with the world (Section 7); the dropped pack is the last thing with colour (Visual Feedback & Lighting, R5) | — |
| Pack panel | Slate panel (Section 7, home screens), 16 slots in a 4 × 4 grid in slot order, overflow slots (if any) in a row below marked as over capacity, item icons with counts, worth and at risk at the top, the selected slot in a cream focus ring with "G Drop" (run only) | Item icons follow Section 7: flat, rounded outlines; ore icons carry the ore's colour, the only colour in the panel. One highlight only |

**Audio:** each ore entering plays Ore & Item Economy's per-piece pickup cue,
whose pitch rises with **the piece's tier** (Economy owns that cue and its
pitch). Pack owns a separate **fullness layer** under it, driven by the pack's
worth band, so a rich pack sounds richer without changing the per-piece pitch
(bands: Open Questions, 6). A dull tap for rocks and sticks; a soft thud for a
drop; a muted "full" knock when a pick-up or a mined piece finds no room (Run
HUD owns the full cue at 16 / 16, R3). The pack makes no sound the creatures hear in the
MVP (Perception owns noise; carrying is silent).

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:pack` to produce per-asset visual
> descriptions, dimensions, and generation prompts from this section.

## Game Feel

Required for this `Gameplay` system.

- **Every gain is felt.** Each ore entering the pack produces the pop, the
  tick and a filled segment within one frame of Mining's add (no batching).
- **The stake is glanceable.** Worth, at risk and fill are readable in under
  half a second without opening the panel; the worth number is the largest
  text on screen.
- **Dropping is instant.** Drop Item (G) acts on the press with no hold and no
  confirmation; the box names what will drop, so there is nothing to confirm.
  If the box has faded, the drop still happens and the feedback line names it
  (the box returns on the change); an accidental drop is taken back with one E
  press within `drop_regrab_s`.
- **Weight is felt in the legs, not shown in a meter.** No weight bar: the
  slow (F2) is the feedback (Player Controller, Game Feel: noticed within 3 s).
- **The panel never traps.** On a run, opening the pack never stops the
  player's legs (Input: Run Pack is not modal); closing it returns the view at
  once.

## UI Requirements

- **Pack box (HUD, bottom-right), by context.** Both fade when idle and return
  on any change (Run HUD R1, Home HUD & Panels F3).
  - *On a run* (Run HUD places it): worth (largest text), at risk (smaller,
    labelled "at risk", R8, shown all run, also when equal to worth), filled
    slots "13 / 16" as 16
    segments (solid for ore, hollow for anything else), amber brightness from
    F3, and the drop target with a G keycap and its count ("G  Drop 2
    canisters"). The drop-target line hides while the panel is open.
  - *At home* (Home HUD & Panels places it): worth and fill only (its R1).
- **Pack panel:** 4 × 4 slots in slot order, overflow row below, icon and
  count per slot, worth and at risk; one selected slot (focus ring); on a run
  G drops the selected slot and right-click the clicked one; keyboard Navigate
  moves the selection to every slot (Input); a carried tool of replacement
  worth 0 shows its "Re-make at home: …" label (R8); the overflow row is
  labelled "Over capacity" with dashed slots (R9). At home, no drop; a
  Discard button shows beside a selected slot of rock, sticks or surplus
  canisters, reached
  with Navigate and Confirm, never focused on open (R5a).
- **Hints on a run** (Run HUD's feedback line, its standard duration, Home
  HUD & Panels F2; no option lengthens it, decided 2026-12-01 by the
  designer): "Pack full" (`no_room`), "Too
  far" (`too_far`), "Pack empty" (`not_enough` on a drop), and "Dropped
  [item] × [n]" (with ", E to take back" while the regrab grace runs, R4).
- **Hints at home:** "Put it in a stash" (the session's Wrong place on a
  drop) on Home HUD's feedback line (its R6); "Discarded [item] × [n]" and
  "Only rock, sticks and spare canisters can be discarded" (`cant_discard`) on the pack
  panel's message line (Home HUD & Panels R10.2).
- **Interact prompt on a loose unit:** the shared cream rim on the targeted
  unit (R4) and "E  Pick up [item] × [count]", only within `pickup_range_m`.

> 📌 **UX Flag — Pack**: This system has UI requirements. In Phase 4
> (Pre-Production), run `/ux-design` to create a UX spec for each screen or
> HUD element this system contributes to **before** writing epics: the pack
> box in `design/ux/hud.md` and the pack panel. Stories that reference UI
> should cite `design/ux/[screen].md`, not the GDD directly.

## Cross-References

| This doc | References | Mechanic, value or rule | Where |
|---|---|---|---|
| R1 to R5, F3 | Ore & Item Economy | Container contract (R4), operations and refusals (R6), ledger and world (R7), death sink (R8), worth and at risk (R9, F5), loose units during a run, the left-in-the-world sink at scene end and the discarded-at-home sink (R10), the salvage container (R4), stack sizes (R11), `TakeSlot` and reason codes (R6), the per-piece pickup cue (Audio) | [ore-and-item-economy.md](ore-and-item-economy.md) |
| R4, R5, R9 | Input | Open Pack (Tab), Drop Item (G), Interact (E), Alternate Click; Run Pack not modal | [input.md](input.md) |
| R4, R5, R5a, States | Session & Authority | Requests, the session check (drop at home is Wrong place; Discard is a home action), refusal order | [session-and-authority.md](session-and-authority.md) |
| R6, F2, F4 to F6 | Player Controller | F1 applies the factor per gait; position for range; walk and sprint speed; escape targets and the gait-split request (R5, Open Question 18) | [player-controller.md](player-controller.md) |
| F4, F5 | Creature AI | Burrower `move_speed_mps`, `chase_time_s`, `aggro_m` | [creature-ai.md](creature-ai.md) |
| R2, R3, States | Stash, Run Flow | Unpack (Stash R5); the haul stays in the pack (Stash R6, Run Flow R6); death clear, canister check, left-in-the-world sink | [stash.md](stash.md), [run-flow.md](run-flow.md) |
| R8, R11, UI | Run HUD, Home HUD & Panels | Pack box placement, idle fade, full cue, feedback line | [run-hud.md](run-hud.md), [home-hud-and-panels.md](home-hud-and-panels.md) |
| R7, F3 | Visual Feedback & Lighting | Glow on the back (its F4); the dropped pack at death (R5) | [visual-feedback-and-lighting.md](visual-feedback-and-lighting.md) |
| R1, States | Save & Load | `carried` part (R2) | [save-and-load.md](save-and-load.md) |
| R1, States, Edge Cases | ADR-0002, ADR-0003 | Leaving a run is a death; the marker lists the pack at launch; the pack is not saved during a run | [adr-0003-home-and-storm-persistence.md](../../docs/architecture/adr-0003-home-and-storm-persistence.md) |
| Tuning Knobs | Game Data & Tuning | `tuning.pack` starting values; Pack owns `full_pack_slow` | [game-data-and-tuning.md](game-data-and-tuning.md) |
| Visual/Audio, UI | Art bible | Visual rule, Haul Amber, Sections 5 and 7 | [art-bible.md](../art/art-bible.md) |
| Player Fantasy | Game concept | Pillars 1, 2, 3; core hypothesis | [game-concept.md](game-concept.md) |

## Acceptance Criteria

**QA-lead lens applied** (`lens-qa-lead.md`; rewritten after the 2026-11-29
design review with a spawned `qa-lead`). Every rule R1 to R11, R5a and formula F1
to F6 has at least one criterion. Refusals are checked by **reason code**,
never by display text (Economy, R6); the text is checked only where the AC
says so. Story types: **Logic** (EditMode, against the container model with a
fake world, fake session and an injected clock), **Integration**, **UI** and
**Visual** (each with a retained screenshot in `production/qa/evidence/`),
**Playtest**. Numbers: ± 0.001 for shares, ± 0.05 for m/s, s and m unless
stated. *(Re-review, 2026-11-29: ACs 5, 8, 12, 14, 16, 17, 26, 28, 30 to 32,
35, 37, 38, 41 and 42 revised; 43 to 49 added.)*

**Container (R1, R2, R3)**

1. **GIVEN** a new profile, **THEN** its pack has id
   `carried.<playerId>.pack`, 16 empty slots, scale 1; **AND WHEN**
   `AddAll(pack, tool.hammer, 1, world)` or `Move(stash, s, pack, tool.hammer,
   1)` is applied, **THEN** each is refused `cant_go_there` and the pack is
   unchanged. *(Logic)*
2. **GIVEN** an empty pack, **WHEN** `Add(pack, ore.ochre, 1, world)` is
   applied 16 times, **THEN** 16 slots each hold 1; **WHEN** a 17th is
   applied, **THEN** it returns 0 and the pack is unchanged. *(Logic; Mining's
   overflow to the world is a Mining AC)*
3. **GIVEN** a pack with 3 sticks in slot 0, **WHEN** Gathering adds 20 sticks,
   **THEN** slot 0 holds 20 and slot 1 holds 3. *(Logic)*
4. **GIVEN** a pack with ore in slots 0 to 3 and a canister stack in slot 4,
   **WHEN** Stash's Unpack runs into an empty stash, **THEN** slots 0 to 3 are
   empty and slot 4 still holds the canisters. *(Integration with Stash)*

**Pick-up (R4)**

5. **GIVEN** on a run a loose `ore.gild` exactly 2.5 m away, **WHEN** the
   player picks it up, **THEN** it is in the pack and gone from the world in
   the same tick; **AND GIVEN** it is 2.6 m away, **THEN** the request is
   refused `too_far` and nothing changes; **AND GIVEN** it is 1.0 m away
   horizontally with a height difference from the feet point of 1.5 m,
   **THEN** it is accepted, and at 1.6 m it is refused `too_far`. *(Logic)*
6. **GIVEN** a loose stack of 20 sticks and room for 7, **WHEN** picked up,
   **THEN** 7 enter and a loose stack of 13 remains. *(Logic)*
7. **GIVEN** 16 ore-filled slots and a loose `ore.gild` 1.0 m away, **WHEN**
   `PickUp` is requested, **THEN** it is refused `no_room`, the loose unit is
   unchanged, and "Pack full" shows on the feedback line. *(Logic + Integration)*
8. **GIVEN** two loose units in range, one 0.2 m and one 1.0 m from the
   crosshair ray, **THEN** the nearer is targeted and rimmed. **GIVEN** a
   unit dropped (injected clock) and the ray hitting no other unit within
   5°, **THEN** at 2.9 s the dropped unit is targeted even though another
   unit is nearer the ray but outside the cone, and at 3.1 s the
   nearer-to-the-ray rule applies again. **GIVEN** a full pack and a Mining
   overflow `ore.sunstone` under the crosshair, **WHEN** G drops the
   cheapest slot and E is pressed 1 s later, **THEN** the sunstone enters
   the pack and the dropped unit stays in the world (the swap). *(Logic +
   Integration)*
9. **GIVEN** a loose unit, **WHEN** the player stands 2.5 m away, **THEN** the
   prompt "E  Pick up [item] × [n]" shows; **AND AT** 2.6 m, **THEN** it does
   not. *(Integration, screenshot)*

**Drop (R5)**

10. **GIVEN** on a run a pack with `ore.gild` in slot 0, `ore.ochre` in slot 1,
    `ore.verdite` in slot 5 and canisters in slot 6, **WHEN** Drop Item is
    pressed with the panel closed, **THEN** slot 1 (ochre, worth 10) empties
    and a loose `ore.ochre` lies 1.0 m ± 0.05 in front of the player on the
    ground; **AND** the ledger shows one `TakeSlot` row pack → world; **AND
    WHEN** it is picked up again, **THEN** the ledger shows world → pack and
    the unit count over pack plus world is unchanged. *(Logic)*
11. **GIVEN** slots 0 (gild) and 3 (gild) filled, **WHEN** G is pressed with
    the panel closed, **THEN** slot 3 empties (equal worth: highest index);
    **AND GIVEN** only canisters and a rock, **THEN** the rock drops first.
    *(Logic)*
12. **GIVEN** slots 0 to 5 holding gild, gild, ochre, gild, 20 rock and 2
    canisters, and the mouse cursor resting over slot 0, **WHEN** the Run Pack
    panel opens, **THEN** the selection is on slot 4 (rock) and stays there
    while the cursor does not move; **WHEN** Navigate moves it to slot 2 and G
    is pressed, **THEN** slot 2 empties. *(Integration with Input)*
13. **GIVEN** the pack panel open on a run, **WHEN** slot 4 is right-clicked,
    **THEN** slot 4's whole stack is dropped. *(Integration)*
14. **GIVEN** at home, **WHEN** `Drop` is requested, **THEN** the session check
    refuses it **Wrong place** and the pack is unchanged *(Logic)*; **AND**
    "Put it in a stash" shows on Home HUD's feedback line; **AND WHEN** a slot
    is right-clicked or G is pressed in the home panel, **THEN** nothing
    happens to the pack and no Discard fires. *(Integration)*
15. **GIVEN** an empty pack on a run, **WHEN** Drop Item is pressed, **THEN** it
    is refused `not_enough` and "Pack empty" shows. *(Logic)*
16. **GIVEN** the drop test scene with the player facing a wall 0.4 m away,
    **WHEN** they drop, **THEN** 2 s later the unit is at rest, a penetration
    test against the level geometry reports no overlap, and it lies within
    0.05 m above the ground between the player and the wall. *(Integration)*
    **Separately, GIVEN** the same scene with the player at a ledge and the
    drop point over the drop, **WHEN** they drop, **THEN** 2 s later the unit
    is at rest within 0.05 m above the ground on the player's side of the
    edge. *(Integration, its own test)*
17. **GIVEN** an accepted drop of 2 canisters while the pack box is faded,
    **THEN** "Dropped Oxygen canister × 2, E to take back" shows on the
    feedback line and the box returns; **AND WHEN** E is pressed 1 s later
    with nothing else within 5° of the ray, **THEN** the canisters are back in
    the pack. *(Integration with Run HUD)*
18. **GIVEN** loose units left in the world, **WHEN** the run ends by
    extraction, **THEN** they are not in any container or the haul worth, and
    the ledger posts them to the left-in-the-world sink. *(Integration with Run
    Flow)*

**Fill, slow and glow (R6, R7, F1, F2, F3, F6)**

19. **GIVEN** 12 ore slots and 1 stick slot, **THEN** fill is 0.8125, the
    sprint factor 0.594, the walk factor 0.756 and glow 0.75. *(Logic)*
20. **GIVEN** 16 slots of rock, **THEN** fill 1, sprint factor 0.5, walk factor
    0.7, glow 0. *(Logic)*
21. **GIVEN** an empty pack, **THEN** fill 0, factors 1, glow 0. *(Logic)*
22. **GIVEN** `pack_slots` lowered to 12 under a save with 14 ore stacks (12
    indexed, 2 overflow), **THEN** fill and glow are 1, worth counts all 14,
    and the 2 overflow stacks are untouched; **AND WHEN** G is pressed on a
    run, **THEN** the last overflow slot drops first. *(Logic)*
23. **GIVEN** a meal stack (worth above 0, Alpha) and 3 ore slots, **THEN** glow
    is 3 / 16, not 4 / 16. *(Logic, Alpha)*
24. **GIVEN** fill 0.8125, **WHEN** the player sprints forward, **THEN** Player
    Controller's speed, averaged over 2 s after reaching steady speed, is
    3.68 m/s on a run and 6.2 m/s at home; walking, 2.87 m/s on a run.
    *(Integration with Player Controller)*
25. **GIVEN** walk 3.8, sprint 6.2, walk slow 0.3, sprint slow 0.5, **WHEN**
    Pack's CI test runs, **THEN** F6 passes (2.66 < 3.1); **AND GIVEN** walk slow
    0.1, **THEN** it warns. *(Logic)*

**Readouts and panel (R8, R9)**

26. **GIVEN** on a run a pack with 6 ochre, 5 gild, 2 sunstone and 3 sticks
    (placed by the fixture) and a basic drill carried (replacement worth 0,
    Economy R9), **THEN** the box's model has worth 475, at risk 475 (equal;
    the at-risk line is still shown, R8) and "14 / 16" with 13 solid and 1 hollow
    segments *(Logic)*; **AND** the pack panel shows the drill with "Re-make
    at home: …" and no number, and the box shows worth and "at risk 475" *(UI,
    screenshot)*.
27. **GIVEN** at home, **THEN** the box shows worth and fill but not at risk or
    a drop target. *(Visual)*
28. **GIVEN** the pack panel open on a run, **WHEN** the player holds W and
    Shift, **THEN** they move and sprint; the view does not turn with the
    mouse; **AND WHEN** Q is pressed with a canister in the pack, **THEN** the
    canister is used (Oxygen). *(Integration with Input)*
29. **GIVEN** a stash panel open at home, **WHEN** Open Pack is pressed,
    **THEN** nothing changes. *(Integration)*
30. **GIVEN** a pack with stacks in slots 0 to 5, **WHEN** a scripted sequence
    of `Add`, `PickUp`, `Drop`, `TakeCost` and `Discard` runs, **THEN** every
    stack the sequence did not touch keeps its slot index *(Logic; R10, no
    sorting)*; **AND GIVEN** a player capsule moved through a loose unit for
    2 s without pressing E, **THEN** the pack is unchanged *(Integration; R10,
    no auto-pickup)*.

**Frozen, death, launch, extraction (States, R11)**

31. **GIVEN** Launching Run or Ending Run, **WHEN** `PickUp`, `Drop` or
    `Discard` is requested, **THEN** each is refused **Saving** and the pack is
    unchanged; **AND GIVEN** paused on a run (or at home for `Discard`),
    **THEN** each is refused **Paused** and the pack is unchanged. *(Logic)*
31b. **GIVEN** the pack panel open, **WHEN** the session enters Frozen
    (pause, Launching Run or Ending Run), **THEN** the panel is closed.
    *(Integration with Input)*
32. **GIVEN** a pack on a run with `ore.ochre` in slots 0 and 1 and
    `ore.gild` in slot 2, and the panel open, **WHEN** the player dies,
    **THEN** the pack is empty, the ledger posts exactly 2 death-sink rows
    (ochre × 2 summed, gild × 1), and the panel is closed. *(Integration with
    Run Flow)*
33. **GIVEN** 40 rocks (2 slots) in the pack at home, **WHEN** a run launches,
    **THEN** the run marker lists them; **AND WHEN** an ore is picked up and
    the process is killed and restarted, **THEN** the rocks are lost and listed
    in the abandoned-run notice and the ore is not in the pack. *(Integration
    with Save & Load)*
34. **GIVEN** a pack with ore at home, **WHEN** the game saves and reloads,
    **THEN** the pack in `carried` holds the same slots and counts. *(Integration
    with Save & Load)*
35. **GIVEN** an `Add` that brings the pack to 16 of 16, **THEN** Run HUD's full
    cue fires once; **AND WHEN** a further `Add` returns 0, **THEN** it does
    not fire again; **AND WHEN** a slot is dropped and refilled to 16, **THEN**
    it fires once more. *(Integration with Run HUD)*
35b. **GIVEN** 2 canisters in the pack at launch, **THEN** Run Flow accepts the
    launch; **AND GIVEN** 3, **THEN** it refuses it. *(Integration with Run
    Flow; `canister_carry` 2)*

**Design checks (F4, F5)**

36. **GIVEN** sprint 6.2, burrower 4.4, chase 16 s, `aggro_m` 6, slow 0.5,
    **WHEN** Pack's CI test runs, **THEN** F4a reports 0.581, F4b 0.782 (10 m) and
    0.702 (6 m), F5 7.7 s (full, 10 m), 11.4 s (0.75, 6 m) and 5.6 s, with no
    warning. *(Logic)*
37. **GIVEN** AC36's values with one change each, **WHEN** Pack's CI test runs
    (F4 to F6), **THEN** exactly these warnings are reported, and no others:
    - slow 0.6: {F4 rule 3 (`f*` 0.484), F6 (full walk 2.66 ≥ full sprint
      2.48)};
    - slow 0.45: {F4 rule 4 (`f_catch(6)` 0.780, mid-fill `t_caught` 20.5 s),
      F5 full 10.1 s};
    - slow 0: {F4 rule 2 "no crossover", F5 full infinite, F5 mid-fill
      infinite};
    - burrower 6.5: {F4 rule 1b "empty pack never gains", F4 rule 3 (`f*`
      −0.097)};
    - slow 0.6 and `chase_time` 2: {F4 rule 3, F4 rule 4 (`f_catch(6)` 1.29,
      mid-fill 6.1 s), F6} (several F4 rules at once, all reported);
    - slow 0.55: none (F4a 0.528, F4b(6) 0.638, F5 full 6.2 s, mid-fill
      7.9 s, F6 2.66 < 2.79). *(Logic)*

**Look and feel**

38. **GIVEN** the default HUD at 1920 × 1080, **WHEN** screenshots are taken with
    an empty pack, a pack of rocks and a pack of 12 ore, **THEN** the worth is
    the largest text, the rocks pack's box has no amber glow, and the ore
    pack's box region has a mean luminance at least 1.5 × the empty pack's;
    **AND** a greyscale copy of a pack with 6 ore and 6 rock slots still shows
    solid and hollow segments told apart by shape; retained in
    `production/qa/evidence/` with lead sign-off. *(Visual)*
39. **GIVEN** five testers on a test asteroid, **WHEN** asked after a run,
    **THEN** at least 4 can say their pack's worth, within 10%, at the moment
    they turned back, without opening the panel. *(Playtest; Milestone B)*
40. **GIVEN** a meal stack in the pack at home (Alpha), **THEN** the panel
    shows Eat on it; **AND** on a run it does not. *(Integration, Alpha)*

**Home discard (R5a)**

41. **GIVEN** at home a pack with 20 sticks in slot 0, `ore.ochre` in slot 1
    and a canister stack in slot 2, **WHEN** `Discard(0)` is requested,
    **THEN** slot 0 is empty and the ledger shows one `TakeSlot` row pack →
    discarded-at-home sink for 20 sticks; **AND WHEN** `Discard(1)` or
    `Discard(2)` is requested, **THEN** each is refused `cant_discard` and the
    pack is unchanged; **AND WHEN** `Discard` names an empty slot, **THEN** it
    is refused `not_enough`; **AND GIVEN** on a run, **WHEN** `Discard(0)` is
    requested, **THEN** the session check refuses it **Wrong place**. *(Logic;
    needs Session & Authority's home-action row to list Discard)*
42. **GIVEN** the home pack panel opened with keyboard only and 20 sticks in
    slot 0, **THEN** focus opens on a slot, never on Discard; **WHEN**
    Navigate selects slot 0, **THEN** a Discard button shows beside it;
    **WHEN** Navigate moves to it and Confirm is pressed, **THEN** slot 0
    empties, "Discarded Stick × 20" shows on the panel's message line, and
    focus is on slot 0; **AND WHEN** the selection is on ore, or on
    canisters that are not surplus (R5a), **THEN** no Discard button shows.
    *(UI, screenshots)*

**Added by the 2026-11-29 re-review**

43. **GIVEN** on a run a pack with gild, 20 rock and 2 canisters, **THEN** the
    box reads "G  Drop Rock × 20"; **WHEN** G is pressed, **THEN** it reads
    "G  Drop Gild ore × 1" (ore before items, R5); **AND WHEN** the panel
    opens, **THEN** the line hides. *(UI, screenshots)*
44. **GIVEN** a refused `PickUp`, **THEN** no new pack state is published;
    **GIVEN** an accepted one, **THEN** the published slots, fill and drop
    target match the model in the same tick. *(Integration with Session &
    Authority; R11)*
45. **GIVEN** the Run Pack panel open, **WHEN** Open Pack or Pause / Back is
    pressed, **THEN** the panel closes and Look is live again the same frame.
    *(Integration with Input; R9)*
46. **GIVEN** a pack holding 2 gild from the last run at launch, **WHEN** the
    player mines 3 ochre and extracts, **THEN** the run's haul worth is 30,
    not 100. *(Integration with Run Flow; Economy R9)*
47. **GIVEN** on a run a pack worth 100 and a carried better drill
    (replacement worth above 0), **THEN** the box shows the at-risk line with
    worth plus the drill's replacement worth; **WHEN** the drill is not
    carried, **THEN** the line shows at risk equal to worth (still shown, R8).
    *(UI, screenshots; R8)*
48. **GIVEN** at home a full pack with no stash and a slot of 20 rock,
    **WHEN** the player discards it and gathers 4 rock and 8 sticks, **THEN**
    the gather is accepted into the freed slots. *(Integration with
    Gathering; Edge Cases)*
49. **GIVEN** 2 loose units, one 3° and one 8° off the crosshair ray, and the
    unit at 8° dropped 1 s ago, **THEN** the 3° unit is targeted (inside the
    cone, the crosshair wins); **AND GIVEN** the other unit at 6°, **THEN**
    the dropped unit is targeted. *(Logic; R4, `drop_regrab_cone_deg` 5)*

**Added for the designer's decision on Open Question 13 (2026-11-29)**

50. **GIVEN** at home, `canister_carry` 2, and a full pack whose slots 2, 3
    and 4 hold canister stacks of 2, 2 and 1 (5 canisters), **WHEN**
    `Discard(3)` is requested, **THEN** slot 3 is empty, 3 canisters remain
    and the ledger shows one `TakeSlot` row of 2 canisters to the
    discarded-at-home sink; **AND WHEN** `Discard(4)` is requested, **THEN**
    it is accepted (2 remain); **AND WHEN** `Discard(2)` is then requested,
    **THEN** it is refused `cant_discard` ("Only rock, sticks and spare
    canisters can be discarded"), the pack still holds 2 canisters, and Run
    Flow accepts the launch. *(Logic; Oxygen R6 for the launch check)*

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | **Full pack at home with no stash** (Edge Cases). No drop at home means a player who comes home with 15 or 16 slots full and owns no stash cannot gather the rock and sticks a stash costs (Building: 4 rock, 8 stick, 2 slots); today the way out is a run spent dropping things. Options: **A, a starter stash on a new profile (recommended by the 2026-11-29 review's creative director)**; B, Building may draw a stash's cost straight from a valley spot; C, a home discard of worth-0 items only (a new sink row in Ore & Item Economy R10; does not help a pack of ore). Each changes Building, Home Valley or Economy, so it is the designer's call; R5's "no drop at home" stands meanwhile. **Decided 2026-11-29 by the designer: C, a home discard of rock and sticks only (R5a), into a new Ore & Item Economy R10 sink row, "Discarded at home (rock and stick only)". No drop at home still stands.** | Designer; Building, Home Valley, Ore & Item Economy | Done |
| 2 | ~~Does the haul at extraction go into the pack or straight to a stash?~~ **Resolved:** it stays in the pack until the player unpacks (Stash R6, Run Flow R6). | — | — |
| 3 | Pack size upgrades (more slots) are a natural Tier 1a gear item. Out of the MVP; `pack_slots` stays a tuning value until then. | Designer, Tools & Gear | Tier 1a planning |
| 4 | **Answered (2026-11-29):** the systems index's Depends On for Pack now lists Input. | `/map-systems` (producer) | Done |
| 5 | Glow counts ore slots (F3). In co-op, teammates read a player's stake from the glow on their back, where worth would say more (four tier-3 ore, 480, glow at 25% while sixteen tier-1, 160, glow at full). Revisit a worth-based glow (`min(1, worth / glow_full_worth)`) for the co-op tier. | art-director, designer | Co-op tier planning |
| 6 | The fullness layer under the pickup cue (Visual/Audio) needs its worth bands. | audio-director | Audio design doc |
| 7 | `full_pack_slow` 0.5 is unplayed. The review showed the threshold players will meet is the catch fill (F4b: about 11 to 12.5 of 16 slots), not the long-race crossover (about 9). The first Milestone B playtest checks both slows against the escape targets. *Re-review (2026-11-29):* the margins are thin. With the start ramp, full `t_caught` is about 7.5 s against 8 s on an ideal straight line, so real terrain will probably miss it (0.55 is still inside the 0.492 to 0.571 window). A full sprint is only 16% faster than a full walk (3.1 against 2.66 m/s); if sprinting gains any cost, players may walk home full. The playtest decides whether F6 needs a margin (for example a full sprint at least 1.15 × a full walk). | Designer | First run playtest |
| 8 | **At risk all run or only at the launch prompt and death screen** (Ore & Item Economy Open Question 16, its decision 48). Pack keeps it on the box while visible (Pillar 2: the stake readable before it is risked). Also: should the launch prompt warn about last run's haul still in the pack, or slots holding worth-0 items that will only slow the player? **Decided 2026-11-29 by the designer: at risk stays on the box all run (R8); the "provisional" marks are removed. The launch-prompt warnings about the pack were not part of the decision and stay open for Run Flow.** | Designer; Pack, Run HUD, Run Flow together | Done |
| 9 | Weight and oxygen: a slower walk back spends more oxygen, and canister slots raise launch fill. Not modelled (Formulas); a return-trip check (full-pack walk time against the oxygen budget, canister slots counted) may be wanted. | Oxygen, Asteroid World, systems-designer | Milestone B balance pass |
| 10 | A slow with a free band (`factor = 1 − slow × max(0, fill − free) / (1 − free)`) would put the tension in the last slots instead of spreading it evenly. Not adopted; F4 and F5 would need re-running. | Designer, game-designer | After the first run playtest |
| 11 | A danger mark on the box at the catch fill (game-designer) was declined: the catch fill moves with distance and creature (0.70 to 0.78 for one burrower), and Game Feel keeps weight in the legs. Revisit if playtesters cannot feel the threshold. | Designer | First run playtest |
| 12 | Co-op death: drop the dead player's pack as loose units a teammate can recover, instead of clearing it? Would change Economy R8's sink row and this doc's States. | Designer, co-op ADR | Co-op tier planning |
| 13 | **Canister soft-lock at home** (Edge Cases, re-review 2026-11-29). A full pack holding more than `canister_carry` canisters, no rock or sticks and no stash cannot launch (Oxygen R6), drop or discard. Options: **A, Oxygen or Crafting caps the canisters a pack may take at home at `canister_carry`, so the state cannot happen (recommended by the re-review's creative director)**; B, Discard also accepts canisters above `canister_carry` (changes the designer's R5a and Economy's R10 row); C, Run Flow's launch refusal offers to leave the surplus at the arrival point (a new sink). Each changes another doc or a designer decision. **Decided 2026-11-29 by the designer: B. Discard also accepts canister stacks beyond `canister_carry`, only the surplus (R5a, Edge Cases, AC 50); Economy's sink row and Home HUD & Panels' Discard strings follow.** | Designer; Oxygen, Crafting, Run Flow, Ore & Item Economy | Done |
| 14 | **Drop-and-reclaim is a free escape** (Player Controller's fourth review, its Open Questions 25): five drops take a full pack to 11 slots, under the 11.2-slot catch edge (F4b at `aggro_m`), so the player escapes through the burrower's 16 s give-up, walks back and picks the ore up again at no cost. Options: loose ore draws the chaser, a give-up that leaves the burrower guarding the drop, or a pick-up cost. | Pack, Creature AI | Before Milestone B stories |
| 15 | **Give pick-up the same host slack as Gathering** (Gathering re-review; its Open Questions 23): Pack's pick-up shares Gathering F3's reach but has no host slack, so an edge press while sprinting can be refused Too far after the prompt showed. Take `host_range_slack_m` (0.6 m), or Pack's own. | Pack | Next Pack revision |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

Taken under the designer's standing approval, each the recommended option, each
logged. The designer reviews them at the first playable. Items marked
*(revised 2026-11-29)* were changed by the design review.

1. Player Fantasy: "My fortune, on my back", with "Sixteen choices" as the
   decision it creates.
2. Glow by the share of slots holding **ore** *(revised 2026-11-29: was
   "worth more than 0", which later-tier meals would have lit)*.
3. Fill counts slots, not units (the prototype's rule).
4. **No drop at home.** *Major: a full pack at home empties into a stash or
   by spending (and, since 2026-11-29, by discarding rock, sticks and surplus canisters, R5a).*
   The no-stash case is Open Question 1 *(decided 2026-11-29
   by the designer: a home discard of rock and sticks, R5a; see 15)*.
5. Drop Item (G) with the panel closed drops the whole stack in the
   **cheapest slot** (overflow first, items last, ties to the highest index);
   with the panel open, the selected slot; right-click drops the clicked slot
   *(revised 2026-11-29: was the last filled slot)*.
6. Loose items are picked up with Interact, never by walking over them; the
   unit nearest the crosshair ray is targeted, the just-dropped unit first for
   3 s *(targeting added 2026-11-29)*.
7. 16 slots (prototype); **full-pack slow raised to 0.5** from the prototype's
   0.35, at the Player Controller revision's request (revised 2026-11-28).
   *Major: it changes a retested value.* **Split by gait** *(2026-11-29, at
   Player Controller's request)*: `full_pack_slow` 0.5 stays as the sprint
   slow; `full_pack_walk_slow` 0.3 is new.
8. Pick-up range 2.5 m; drop distance 1.0 m.
9. Escape checks *(revised 2026-11-29)*: F4a long-race crossover warns below
   0.5; F4b catch fill warns above 0.75 from `aggro_m`; F5 warns above 8 s
   (full), 16 s (mid-fill) and 6 s (gain); F6 warns when a full walk is not
   slower than a full sprint.
10. No sorting, splitting, dragging, auto-pickup or size upgrades in the MVP.
11. The slow applies on a run only (revised 2026-11-28, with Player
    Controller).
12. At risk stays on the run box while visible (Open Question 8)
    *(2026-11-29; confirmed by the designer 2026-11-29, no longer
    provisional)*.
13. Loose units left at scene end are Economy's left-in-the-world sink, not
    "no sink" *(corrected 2026-11-29)*.
14. Every drop is named on the feedback line; segments show ore solid and
    everything else hollow *(2026-11-29, UX review)*.
15. **Home discard** *(decided 2026-11-29 by the designer)*: at home, Discard
    on a stack of rock or sticks only, into Economy's discarded-at-home sink
    (R5a; Open Question 1).

16. *(Re-review, 2026-11-29, creative director's adjudications taken under the
    standing approval.)* The regrab grace stays, but the crosshair wins: it
    applies only with no other loose unit within `drop_regrab_cone_deg` (5°,
    new knob) of the ray.
17. Discard has its own button, no confirmation, focus never opens on it, and
    it reports on the panel's message line; drop at home is the session's
    Wrong place (`cant_drop_here` retired: it could never fire).
18. At risk shows on the run box only while it differs from worth
    (presentation only; at risk all run still stands); the re-make label moves
    to the panel. *(Superseded 2026-12-01 by the designer: Run HUD R3 wins, the
    at-risk line is shown all run, also when equal; the re-make label stays on
    the panel.)*
19. F4 reports every warning that applies; rule 1 split into 1a "caught even
    when empty" and 1b "empty pack never gains"; rule 4 and 1b carry F5's
    paired results so each failure is reported once.
20. Every non-sprint gait uses the walk slow; the drop-target keys are written
    in order (overflow, non-items before items, worth, index).

### Decisions by the designer (2026-11-29, round 2)

21. **Discard also takes surplus canisters**: a canister stack whose discard
    leaves at least `canister_carry` canisters in the pack, never fewer, so
    the canister soft-lock cannot happen (R5a, Edge Cases; Open Question 13,
    option B).
