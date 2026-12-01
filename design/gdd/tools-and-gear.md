# Tools & Gear

> **Status**: Approved (2026-11-29, narrow lean re-review: the second review's 9 blocking items hold; no MVP rule contradicts another doc)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-30 (gate-concern fixes, cross-GDD review r2: Save & Load downstream row removed (upstream only); Stash row Soft; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review C3: R13 says the preview and launch line name the rack); 2026-11-29 (revised after the second `/design-review`, verdict NEEDS REVISION: a host-side waiting begin (`pendingBegin`), the re-press flag moved to the client, the equipped slot's contents changing without a selection, stow reasons split by who can see them, `repair` as a single press, Take hammer equips it, the rack's id rule, acceptance criteria extended; see the review log. Before that, revised after the first `/design-review`, verdict NEEDS REVISION: host-owned selection and equip timer, an orthogonal stow model, the swap guarantee restated, refusals routed through Session & Authority, acceptance criteria rebuilt; see the review log. Earlier the same day: later-tier additions requested by Ship & Destination Map, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 3 (Bright world, real stakes), Pillar 5 (Home is the scoreboard)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 1 is served by rules: the better drill alone opens tier 3 ore (R1, F1) and is twice as fast, with a warning if a later tier stops feeling better (F2). Pillar 3 by every carried tool being lost on death and on an abandoned run, the hammer included, with no durability or insurance softening it (R10). Pillar 2 by the launch prompt naming every carried tool and "No drill" (R11), since a hammer adds 0 to at risk. Pillar 5 by tools coming only from recipes and being moved only through stashes, which show their contents in the world (R4; Stash's rule); the "Made, not given" framing is held as a constraint, not left to fantasy text. No anti-pillar crossed: no upkeep (no durability, R2, States), no timer, nothing granted. Pillar 4 is not served directly and need not be.

## Summary

Tools & Gear defines the three MVP tools (the hammer, the basic drill and the
better drill) and the three carried tool slots they sit in, selected with keys
1 to 3 or the scroll wheel and used with the left mouse button. The better
drill mines twice as fast and is the only drill that opens tier 3 ore, so it is
the run's one piece of progression; like the pack, every carried tool is lost
on death, and the basic drill can always be re-made from valley materials.
Gear (wearables) is reserved for Tier 1a.

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Ore & Item Economy, Game Data & Tuning, Input, Session & Authority`

## Overview

Tools & Gear defines the things the player holds and uses, and the three
carried tool slots they sit in. In the MVP there are three tools: the
**hammer**, which repairs the home after a storm; the **basic drill**, which
mines tier 1 and 2 ore; and the **better drill**, which mines twice as fast and
is the only drill that opens tier 3 ore. Every tool is made at a workbench
(Crafting), lives in one of three tool slots selected with keys 1 to 3 or the
scroll wheel, and is used with Use Tool (left mouse button). What a use *does*
belongs to the system behind the tool's verb: a drill's use goes to Mining, the
hammer's to Building. This document owns what each tool is (its definition
fields: verb, drill tier, drill power), how the player carries, selects and
equips tools, and what happens to them on death: like the pack, every carried
tool is lost (concept, Recovery from failure). *Gear* (wearable suits and
upgrades) is a holdable kind reserved here for Tier 1a's gear tiers; the MVP
defines no gear.

As data, tools are `tool` definitions in the catalog (Game Data & Tuning, R2),
each carrying the four holdable fields Ore & Item Economy owns (`stack_max` 1,
`worth` 0, `family` none, `tier` 0) plus the fields owned here. The tool slots
are one container per player, `carried.<playerId>.tools` (Economy, R4), saved
at home in the save's `carried` part (ADR-0003, Decision 3). For the player,
the system is the hands-and-tool on screen and the choice of what to take out:
the better drill is a teal-ore investment that opens the richest seams and is
gone if the run fails.

Without it the game would have no way to say "a better drill opens harder rock
deeper in" (game brief), no repair for the home, and nothing at risk on a run
but the pack.

## Player Fantasy

**Framing: both.** The player uses tools directly (select, raise, drill,
repair), and beneath that sits a data layer they never see (definitions, tiers,
the slot container). The fantasy is about the first; the second exists to keep
it honest.

**Creative-director lens applied** (`lens-creative-director.md`, in-session):
three candidate framings, each tied to one moment and one pillar.

1. **"The right tool in my hand."** *Moment:* the airlock opens and the better
   drill is already rising into view (R7 equips it on arrival); deep on the
   asteroid, the sunstone seam that
   refused the basic drill last run now gives, one glowing piece every three
   seconds. *Pillar 1: "Every system exists to make loot more desirable or
   getting it home more tense."* Asks of the design: a visible gate (tier 3
   refuses the basic drill, with a clear reason) and a felt speed step (twice
   as fast).
2. **"Everything I carry can be lost."** *Moment:* at the launch prompt the
   player sees "Better drill" in the carried list, weighs the seams it opens
   against the teal it would cost to lose, and walks back to the stash to swap
   it for the basic drill (or does not). *Pillar 3: "It looks friendly and
   colourful; it plays seriously."* Asks of the design: tools are lost on
   death with nothing softening it, and what is carried is shown before launch.
3. **"Made, not given."** *Moment:* the first hammer appears on the stick
   workbench, lashed from four sticks; later, a teal-trimmed drill sits on the
   same bench. *Pillar 5: "Wealth is something you see and walk through, not a
   number."* Asks of the design: every tool comes from a recipe and is shown in
   the world, never from a menu (anti-pillar: "NOT gear sold or granted outside
   play").

**Chosen: 1, "The right tool in my hand", with 2 as the decision it creates**
(logged; the designer reviews it at the first playable). The better drill is
the run's one piece of progression in the MVP: it turns "a better drill opens
harder rock deeper in" into a felt moment. Framing 2 is what makes that drill
worth something: taking it out is a stake. Framing 3 holds as a constraint (no
tool is ever granted) rather than as the fantasy.

The fantasy is *competence and reach*, not power: a tool never kills, never
levels up, never wears out. The drill's one effect on a creature is Mining's
stun (Creature AI, R7), a defence, not an attack. A tool decides which seams
the player can open and how fast, and its loss is part of the sting.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session; Section 6
row *Progression, XP, skills*: game-designer primary, systems-designer and
economy-designer supporting).

- **game-designer.** The decision this system creates is *what to take out*:
  the better drill (fast, opens tier 3, costly to lose) or the basic drill
  (cheap, from valley materials). A spare is never a fallback (death clears
  every slot) and the hammer does nothing on a run, so neither is a real
  choice; the launch prompt makes them visible as mistakes (R11). Keep the
  number of tools tiny so the choice is readable; no tool should be strictly
  dominant *to carry*, which is why losing it must cost. Warns: a hammer that
  is silently lost on a run is a hidden loss (its replacement worth is 0, so
  the at-risk readout shows nothing) and breaks Pillar 2; show it at launch.
- **systems-designer.** Needs: one equipped slot at all times (an empty slot
  means bare hands), a defined equip delay so use cannot start mid-switch, a
  clean begin/end of use (Session & Authority, Open Questions 7: held actions
  as begin and end intents), and a single gate rule for drill tiers that
  Mining applies. Warns: auto-selecting a tool on events (pick-up, launch)
  must never interrupt a use in progress.
- **economy-designer.** Tools are a `per_death` sink (re-making a lost drill:
  Economy, R10) and the teal family's main recurring use. The better drill's
  recipe (Crafting) should land in Economy's "lost drill" band of 0.5 to 1.0
  runs. No durability (Economy, R5: items carry no state), so death is the
  only tool sink, which keeps upkeep out (anti-pillar). Warns: if the basic
  drill could mine tier 3 at all, the better drill becomes a luxury; keep the
  gate hard.

**Tensions put to the decision** (autonomous mode: recommended options taken
and logged): (a) at run launch, equip the best drill automatically (chosen)
or leave the player's selection; (b) let the hammer go on runs, as the
concept says, and list it at launch (chosen) or refuse to launch with it;
(c) tools cannot be used while sprinting (chosen, matching Player
Controller's lowered hands) or may be.

**R1. Tools in the MVP.** Three `tool` definitions:

| Id | Verb | `drill_tier` | `drill_power` | Made from (Crafting owns the recipe) | Role |
|---|---|---|---|---|---|
| `tool.hammer` | `repair` | 0 | 0 | Valley materials (rock and stick) | Repairs the home after a storm (Building, Storms) |
| `tool.drill.basic` | `drill` | 1 | 1.0 | Valley materials (rock and stick) | Mines tier 1 and 2 ore; always re-makeable from nothing |
| `tool.drill.better` | `drill` | 2 | 2.0 | Run ore, mainly teal (Economy, R2: teal is technical) | Mines every MVP ore, twice as fast |

**Two tiers, two words.** An ore has a value `tier` (1 to 3: Economy, R2) and
a `drill_tier` (the lowest drill tier that mines it: Economy, R3). In this
document "tier 3 ore" means ore of value tier 3 (sunstone, tidestone), whose
`drill_tier` is 2; every rule and formula compares `drill_tier` only. Ore
tiers 1 and 2 have `drill_tier` 1.

Drill power values are the prototype's (`drill_power` 1, `drill2_power` 2:
Game Data & Tuning, prototype table). Every tool has `stack_max` 1 and worth 0
(Economy, R11), so a tool's at-risk value is its replacement worth (Economy,
R9): 0 for the hammer and basic drill, the better drill's recipe worth for the
better drill.

**R2. Tool definition fields.** Besides the four holdable fields (Economy,
R1), every `tool` definition carries these, owned here. Ranges live once in
the field-limits record `limits.tool`, owned here (Game Data & Tuning, R1),
and the catalog checks every tool against it:

| Field | Type | Range (`limits.tool`) | Apply (Game Data & Tuning R1) | Meaning |
|---|---|---|---|---|
| `verb` | enum: `drill`, `repair` | (an enum) | — (frozen: an enum) | Which system a use goes to: `drill` to Mining, `repair` to Building |
| `drill_tier` | int, unit `count` (as on ores, Economy R3) | 0 to 3, step 1 | `live` | Highest ore `drill_tier` this tool can mine (F1). 0 for every non-drill tool |
| `drill_power` | float, unit `level` (scale: 1 = the basic drill) | 0 to 6, step 0.1 | `live` (a drilling use already started keeps its start value: Mining) | Toughness removed per second of drilling; Mining turns it into time per piece. 0 for every non-drill tool |

Two per-kind rules the data record cannot hold are checked by the Tools &
Gear CI test (Game Data & Tuning, R3): a `drill` tool has `drill_tier` ≥ 1
and `drill_power` ≥ 0.3; a `repair` tool has both at 0. The drill ladder check
(F2) also runs at catalog load. Display name, description, icon and the held
model are display data under the same id (Game Data & Tuning, R7).

**R3. The tool slots.** Each player has one tool container,
`carried.<playerId>.tools`: `tool_slots` slots (3), stack scale 1, accepts
`tool` only (Economy, R4). One tool per slot; the same tool may sit in two
slots (a spare drill). Tools never enter the pack (Pack, R1: it accepts ore,
material and item) and the tool slots never accept anything else. Every change
goes through Economy's container operations inside an accepted request
(Economy, R6; Session & Authority, R4).

**R4. Getting and moving tools.** A tool enters the slots in four ways:

1. **Crafted.** Crafting places the output in the first empty tool slot of the
   crafting player; if none is empty, Crafting's own rule decides (for
   example a stash beside the bench) and it must never destroy the tool.
2. **Moved at home.** In a stash panel, a tool moves between a stash (which
   accepts `tool`: Economy, R4) and the tool slots with Economy's `Move`.
   This and the hammer rack (R13, the hammer only) are the only ways to leave
   a tool at home.
3. **Restored from a save.** At load, `carried` refills the slots (Save &
   Load).
4. **Taken from the hammer rack** (R13), at home.

On a run, tools cannot be moved, dropped or swapped into the pack: there is no
place to put one. A tool leaves the game in exactly four ways in the MVP:
death on a run (R10), an abandoned run (R10), a stash (or the hammer rack,
R13) cleared or lost in a storm (Storms, Stash; Edge Cases), and Save & Load
removing a tool id the catalog no longer has (Save & Load, R5; Edge Cases).
There is no other way to destroy or sell one.

**R5. One equipped slot, owned by the host.** Exactly one slot index (0 to
`tool_slots` − 1, never an overflow slot) is *equipped* at any time. The host
owns the equipped index and the equip timer (R6); the client sends a
**select** intent and only predicts the hotbar outline (Session & Authority,
R3, R4: a select is accepted At Home and In Run, never refused as Wrong place,
refused only by Not now, Saving and Paused). The intent carries `{slot}` for
Select Tool and `{direction}` (next or previous) for Cycle Tool; the host
works out the target from its own index and slots, never from the client's.
The client's "already equipped" check (below) uses its predicted index; when
the host refuses a select, the client puts the outline back on the host's
index (Session & Authority, R4 step 6), so a refused press is never swallowed
twice. If the equipped slot is empty, the player has **bare
hands**: Use Tool does nothing and no tool is drawn (Gathering and pick-up use
Interact, not Use Tool, so bare hands lose nothing). A Use Tool press in bare
hands is not silent: the client flashes the hotbar's equipped (empty) slot
once, its outline pulsing once as the pack box's does on Pack full (Run HUD),
and a faded hotbar returns as on a use (decided 2026-11-29 by the designer,
Open Questions 14b). A flash only: no hand animation, no message, no host
request. This includes a select
refused with **Saving** (during a waited write): the client restores its
hotbar highlight to the host's index and shows nothing else (Session &
Authority, R4 step 6). Selection:

- **Select Tool 1 / 2 / 3** (Input) equips that slot, empty or not. A key on
  an empty slot unequips: the tool lowers and the hands are empty, at home
  and on a run alike (kept by the designer 2026-11-29, Open Questions 11c).
  A key above `tool_slots` (for example Select Tool 3 with `tool_slots`
  patched to 2) does nothing and sends no intent.
- **Cycle Tool** (scroll wheel, Input) moves to the next or previous
  *non-empty* slot after the equipped index, wrapping, and never onto an
  overflow slot; with no tools, it does
  nothing; with one tool, already equipped, it does nothing.
- Selecting the slot already equipped (including the slot an Equipping is
  heading to) does nothing: no restart, no intent.
- Select and Cycle are live wherever Input makes them live (On Foot,
  including while sprinting; not in a panel or Build). A selection made while
  Stowed (R9) starts the equip timer at once; the tool is drawn only when the
  stow ends (States).

**R6. Equipping takes time.** Every change of equipped index sets
`ready_tick` = the change tick + `equip_ticks` (F3): the old tool lowers and
the new one rises. This applies to every change, including a reversal to the
slot just left, a change between two slots holding the same tool id, and a
change between two empty slots: one rule, no partial credit, no gain from
switching. Selecting bare hands also takes `equip_ticks` (the tool lowers).

- **The change tick.** The host applies a select in Session & Authority's
  per-frame drain, between ticks (its R4). `change_tick` is the first
  simulation tick that runs after that drain, so a change always gives the
  full `equip_ticks`.
- **A change during a use** ends the use first, in the same drain and before
  the index changes, and the host publishes "use ended" (R9): the new tool
  never starts by itself, in hold or toggle mode.
- **The equipped slot's contents change without a selection.** When a tool
  arrives in or leaves the equipped slot with no change of index (a stash
  `Move`, the hammer rack, a craft into the equipped empty slot), the host
  sets `ready_tick` = max(`ready_tick`, the next tick + `equip_ticks`): the
  tool rises, or lowers out of the hands, over the same time as a swap, and an
  Equipping already under way is never shortened.
- **A fresh press before `ready_tick` waits on the host.** Use Tool cannot
  begin before `ready_tick`. The client sends the begin intent at the press,
  during Equipping as well as Ready, unless its predicted slot is empty or
  R8.1 applies (then nothing is sent); the host accepts it at once (one result, Session &
  Authority R4) and records it as **`pendingBegin`**. At the first tick at or
  after `ready_tick` with no host stow reason (R9), a `pendingBegin` becomes the
  use (`useActive`) if the equipped slot holds a tool whose verb can act here
  (R8.1), else it is dropped and the host publishes "use ended". An end intent,
  a select change, a host stow reason starting, or a session-state change
  (Session & Authority, R3) clears `pendingBegin`, so a drill press released
  before `ready_tick` starts nothing. A `repair` press is a single press with
  no end intent (R8), so it stays pending until `ready_tick` unless one of the
  other three clears it.

**R7. Automatic equips.** The host equips a tool for the player at two
moments, and only when no use is in progress (with a use in progress, the
automatic equip is skipped, not deferred):

- **Arriving on a run** (Run Flow's arrival): the drill with the highest
  `drill_tier` in the slots; ties go to the higher `drill_power`, then to the
  lower slot index. With no drill, the selection is unchanged. (Kept by the
  designer 2026-11-29, Open Questions 11a.)
- **Arriving home** (after extraction, a load, or a new game): the hammer if
  one is carried, else the lowest non-empty slot, else slot 0 (empty: bare
  hands). Naming slot 0 matters: a basic drill crafted after a death lands in
  the first empty slot (R4), slot 0, and so is drawn after `equip_ticks`.

An automatic equip on arrival or load is **instant**: `ready_tick` is the
arrival tick, with no lower-and-raise, because the player has just arrived and
cannot act yet. Besides these two moments, only **Take hammer** at the rack
(R13) changes the selection by itself: it equips the taken hammer, an explicit
act whose only purpose is repair (decided in the second review, 2026-11-29).
No other event changes the selection: crafting a tool, moving one at the
stash, or a tool appearing in an empty equipped slot does not re-select (a
tool moved into the equipped empty slot sets `ready_tick` by R6's contents
rule, so it is drawn after `equip_ticks`). The equipped index, `ready_tick`,
`pendingBegin` and the client's re-press flag are **not saved**; R7's home
rule sets the index at every load, so the save format gains no field.

**R8. Using a tool.** Use Tool (Input: hold, or toggle by setting) on the
equipped tool, when the held tool is **Ready**, or Equipping with the press
waiting (R6) (States). A `drill` use is **held**: it runs from the begin intent
to the end intent or an end the host makes. A `repair` use is a **single
press**: the begin intent goes to Building, which repairs immediately when
the player can pay for every damaged piece ("Repaired N") and otherwise opens
its Repair panel for a partial repair (Building, R10); nothing stays running,
so it sets no `useActive` and sends no end intent (a panel that opens is then
a stow on the client, R9).

1. **Where the verb has nothing to act on, no request is sent.** A `repair`
   tool on a run or a `drill` tool at home would be refused by Session &
   Authority's session check as Wrong place (its R5). Tools & Gear checks this
   on the client before sending: it sends nothing, shows no message, and the
   hands play a short empty swing so the press is not silent.
2. Otherwise, on press (or toggle on), Tools & Gear sends a *begin* intent to
   the verb's owner (a run action for `drill`, a home action for `repair`:
   Session & Authority, R5). The intent carries **no tool data and no ray**:
   the host reads the equipped tool from the player's tool slots and its
   `drill_tier` and `drill_power` from its own catalog, and the owner reads
   Player Controller's look every tick itself (Mining, R1). On release (or
   toggle off, or Input releasing it, its R5) it sends the *end* intent for a
   `drill`. The release is declared on the intent type: the drill use's begin
   intent is declared as having an end intent, the flag Session & Authority R5
   reads (applied as its open conflict 10 asked); the repair press declares
   none. End intents are always accepted, as a no-op when no use is running,
   so a release during Paused or Saving never leaves a use running (Session &
   Authority, R4 and its state table: end intents accepted in every state).
3. The owner decides everything that follows: what is in reach, what the use
   does, and any refusal and its message. For a `drill`, Mining handles every
   target in its ray: a seam (refused with **"Needs a better drill"** when
   F1 is false), a creature (contact time to Creature AI for the stun, Mining
   R3; this system adds nothing), or rock. For the hammer, Building repairs at
   once or opens its Repair panel for a partial repair (Building, R10).
4. **The owner may end a use itself** (the seam is spent, the run ends:
   Mining's States). It reports the end back; `useActive` clears and the state
   returns to Ready. A refusal ("Needs a better drill") does not end the use:
   it stays running, makes no progress and shows the message once, until the
   release (Edge Cases; Mining to match).
5. **Ending is idempotent.** A use can be ended by the release, a stow, a
   selection change, the owner, a session-state change or death, several in one
   tick. The first end applied clears `useActive`; every later end in that
   tick, and any end intent that arrives afterwards, is a no-op. The host
   publishes one **"use ended"** event per use in its change list, with the
   reason of the first end, in this priority when several land in one tick:
   death, session-state change, stow, selection change, owner, release. The
   client acts on it (R9).
6. **Per-tick order on the host.** Each simulation tick runs, in order: (1)
   Player Controller and Oxygen publish the sprinting and canister flags; (2)
   Tools & Gear evaluates host stow reasons, ending a use and clearing
   `pendingBegin` when one starts; (3) Tools & Gear promotes a `pendingBegin`
   whose `ready_tick` has come (R6); (4) the verb owner's step (Mining's
   drilling, Mining R3). So a use never gains progress in the tick a stow
   starts, and a use promoted at `ready_tick` drills in that same tick.
7. **Presentation.** The press frame plays a generic two-to-four-frame raise
   only; the owner's result picks the follow-through (work loop, refusal
   clunk or empty swing) when it arrives, so nothing shown is ever rolled
   back.

**R9. When tools cannot be used (stow).** Use Tool is not live, and a use in
progress ends (the host ends it), while any **stow reason** holds: the player
is sprinting (Player Controller's sprinting flag; the hands are lowered); a
panel is open (Input, R4: Look and tools stop, including the Run Pack panel);
Build mode is on (Building, R11); an oxygen canister is in use (Oxygen, R5);
the session is Frozen (Session & Authority, R3); or the player is dead.
Stow reasons are a set: the tool is stowed while any one holds.

**Who sees each reason.** The host can observe four, and only these end a use
or clear `pendingBegin` on the host:

| Reason | Host source | Counts on the host from |
|---|---|---|
| Sprinting | Player Controller's sprinting flag, which the host simulates from the movement stream and publishes each tick (Player Controller, R4 step 12) | The tick the flag is published true (R8.6 step 1) |
| Canister in use | Oxygen's canister flag (Oxygen, R5.3), set by the accepted Use Canister request | The tick the flag is set |
| Frozen | Session & Authority's Frozen flag (its R3) | The tick it is set |
| Dead | Health & Damage's death, then Run Flow's end sequence | The death tick |

The other two, **a panel open** and **Build mode**, are Input contexts on the
client (Input, R4; Building, R11). They are enforced there: entering either
context makes Input release Use Tool (Input, R5), which sends the end intent,
and Use Tool is not live in them, so no begin is sent. The host never needs to
see them. The client's drawn state (States) uses all six.

**The re-press flag** is owned here and lives **on the client**, because it is
input meaning: the host cannot see a release in toggle mode, and Input's latch
does not cover sprinting or a canister (it fires only on a context change,
regained focus or cursor capture: Input, R5). The client sets the flag when the
host's "use ended" event (R8.5) arrives with any reason other than release,
when its predicted selection changes during a use, and whenever a stow begins
while Use Tool is held or toggled on. While set, the client sends no begin
intent; the flag clears when Use Tool is released. In toggle mode the client
calls Input's `ClearToggle(UseTool)` when it sets the flag, so the toggle reads
off and the next press turns it on again. A toggle-on that cannot begin (bare
hands, stowed, flagged) is cleared the same way; before `ready_tick` it is sent
and waits on the host like a held press (R6), and if the host drops it at
`ready_tick` (the slot is now empty), the "use ended" event clears the toggle.

**R10. Death and abandoned runs.** On death, Run Flow empties the tool slots
with Economy's `Clear(death)` together with the pack (Economy, R8): every
carried tool is lost, the hammer included if it was taken. An abandoned run
(quit or crash) loses them the same way at the next start, because the run
marker lists everything carried at launch (ADR-0003, Decision 3). Tools left
in a stash are never at risk. After a death the player arrives home with bare
hands and rebuilds the basic drill from valley materials (concept, Recovery
from failure; Home Valley, F3).

**R11. Launch shows the tools.** Before a run launches, the launch prompt
(Run Flow) lists every carried tool by name, the hammer included, beside the
pack's worth and at risk. A hammer or basic drill adds 0 to at risk (their
inputs are worth 0), so the list is the only place a hammer on a run is
visible; it must be shown (Pillar 2: the risk is readable). Launching with
no drill is allowed (risk is a choice) and the prompt says **"No drill"**.

**Re-make hints** (decided 2026-11-29 by the designer, Open Questions 11e;
confirmed for the hammer and basic drill only, Open Questions 14c: the better
drill keeps its worth).
Wherever a carried hammer or basic drill would read as worth 0 (Pack's at-risk
line, the launch prompt's tool list, the death screen's lost list), it shows
its re-make cost instead: **"Re-make at home: 2 rock, 4 stick"** for the
hammer and **"Re-make at home: 4 rock, 4 stick"** for the basic drill. The
counts are read from the tool's cheapest recipe in the catalog (Crafting's
`recipe.hammer` and `recipe.drill.basic`), never written into the UI text, so
a recipe change updates the hint. "Cheapest" is the lowest replacement worth
(Economy, R9), then the lowest total input count, then the lowest recipe id,
so two recipes of worth 0 never tie. The rule covers any tool of replacement
worth 0 that a recipe makes (the Tier 3 club included), not only these two. A
tool with replacement worth above 0 (the better drill) shows its worth as
before. Pack's at-risk readout is one summed number, so there the hint sits on
the per-tool line under it, where that UI lists carried tools (Pack and Run
HUD to place it).

**R12. Gear is reserved.** `gear` is a holdable kind in the catalog (Game Data
& Tuning, R2) owned here, with no definitions in the MVP and no gear slot. Its
fields, slots and effects are designed with Tier 1a's gear tiers (concept,
Scope Tiers). Until then the catalog accepts zero `gear` definitions, and a
stash's `accepts` list keeps `gear` so no container contract changes later
(Economy, R4).

**R13. The hammer rack** *(decided 2026-11-29 by the designer, Open
Questions 11b)*. `piece.rack.hammer` is a stick piece in Building's catalog
(Building, R3: 3 rock, 4 stick; inside or open ground; 0 / 2; exposure
inside). It holds one hammer. Building creates it with a one-slot container
(`container.slots` 1, `stack_scale` 1, `accepts` tool), owned here. Economy's
`accepts` filters by kind, not id, so the "hammer only" rule is held by the
route instead: the rack is never offered as a `Move` target in any panel, and
the only request that adds to it is R13's Return, which moves only
`tool.hammer`. Its contents are saved in the save's `containers` part keyed by
piece id, as a stash's are (Save & Load, R2), so the save format gains no
field. **Interact** on the rack sends one `Move` request (Economy, R6). The
rack is targeted as Stash R3 targets a stash: the look ray picks the piece,
and `stash_reach_m` only gates it, so a rack beside a stash or workbench is
chosen by aiming at it. Interact is live wherever Input makes it live (On
Foot, including while sprinting and during Equipping; Interact is not Use
Tool):

- **Rack holds the hammer:** it moves into the first empty tool slot, never an
  overflow slot ("[Interact key]  Take hammer"), and **that slot becomes
  equipped** (R7's one exception; a change like any other, so the hammer rises
  over `equip_ticks`, R6). With no empty tool slot: refused **No room**
  (`no_room`).
- **Rack empty, a hammer carried:** the hammer in the lowest slot holding one,
  overflow slots included (a way to clear one), moves onto the rack
  ("[Interact key]  Return hammer"). If that slot was equipped, R6's contents
  rule applies: the hammer lowers over `equip_ticks`, then the state is Bare
  hands; the selection does not move.
- **Rack empty, no hammer carried:** no prompt; Interact does nothing.

No panel opens. The rack's container follows Building's container rules:
removal is refused while it holds the hammer (**Empty it first**, Building R6).
In a storm it is treated as a stash's contents are (Stash R7; Storms, step 3:
cleared when unsheltered at the storm's start, lost when the piece falls), so
a rack on open ground loses its hammer every storm; that is the same readable
rule as a stash, and the hammer costs only valley materials to re-make. The
player is told as for a stash *(decided 2026-11-30 by the designer, cross-GDD
review C3, option a)*: Storms' preview reads "the hammer will be lost" for a
rack holding the hammer that would be emptied or fall (Storms R5), and the
launch prompt names an exposed rack holding the hammer (Stash R12,
`ExposedStashes`), so "Nothing will be lost" never hides the hammer. The
rack costs more than the hammer it holds (3 rock, 4 stick against 2 rock, 4
stick) on purpose: it buys convenience (no panel, no slot to manage), not
protection, so do not "balance" it below the hammer.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Drill tiers and destinations (Alpha; Ship & Destination Map R5).** The
  drill a destination's best ore needs is shown on the launch prompt, never
  enforced: Mining's gate (F1) is the only drill gate.
- **The `strike` verb (Tier 3; Melee Combat & Bosses R2, R3).** A tool may have
  verb `strike` with the fields `damage_hp`, `windup_s`, `recovery_s`,
  `reach_m` and `arc_cos` (0 for every non-strike tool). Two weapons join the
  catalog:

  | Id | Verb | `damage_hp` | `windup_s` / `recovery_s` | `reach_m` | Made from |
  |---|---|---|---|---|---|
  | `tool.club` | `strike` | 12 | 0.35 / 0.45 | 2.2 | `recipe.club` (Crafting owns the cost) |
  | `tool.blade.teal` | `strike` | 25 | 0.30 / 0.40 | 2.4 | `recipe.blade.teal` (Crafting owns the cost) |

  Weapons sit in the three slots, are lost on death (R10) and follow R9 (no use
  while sprinting). R8's begin intent goes to Melee Combat & Bosses for
  `strike` tools. From Tier 3, R2's `verb` enum gains `strike` and
  `limits.tool` gains ranges for the five strike fields (set with Melee
  Combat & Bosses); a `strike` tool has `drill_tier` and `drill_power` 0, so
  F1 is false for it. The Tools & Gear CI test requires a `strike` tool to
  have `damage_hp` ≥ 1 and `windup_s` > 0. Whether three slots still hold
  with a hammer, a drill and a weapon, and the weapons' death cost under
  Economy's F4, are open (Open Questions, 12).

### States and Transitions

Per player, the host holds these independent fields, the client holds two
more, and the *held tool state* is derived from them, never stored:

| Field | Held by | Meaning | Set by |
|---|---|---|---|
| `equippedSlot` | Host (client predicts) | The equipped index (R5) | Select, Cycle, R7, Take hammer (R13) |
| `readyTick` | Host | First tick a use may begin (R6, F3) | Every change of `equippedSlot` (next tick + `equip_ticks`); a tool arriving in or leaving the equipped slot with no index change (max rule, R6); R7 (instant: the arrival tick) |
| `stowReasons` (host) | Host | The R9 reasons the host can see | Sprinting flag, canister flag, Frozen, dead (R9 table) |
| `useActive` | Host | A `drill` use is running | Promotion of a begin (R6); cleared by the first end (R8.5) |
| `pendingBegin` | Host | A begin intent accepted before `readyTick`, waiting (R6) | Begin intent during Equipping; cleared by promotion, an end intent, a select change, a host stow reason, a session-state change |
| `stowReasons` (client) | Client | The host's reasons plus a panel open and Build mode (Input contexts) | Input context; the host's flags |
| `repressFlag` | Client | A fresh press is needed (R9) | "Use ended" with a reason other than release; a predicted selection change during a use; a stow starting while Use Tool is held or toggled on; cleared on release |

None of these is saved (R7). The derived state is the first that matches, in
this order (on the host with its reasons; on the client with all six, which
is what is drawn):

| Order | State | Condition | Use Tool | Drawn |
|---|---|---|---|---|
| 1 | **Stowed** | `stowReasons` is not empty | Not live | Tool lowered (sprint) or hidden (panel, Build, canister, Frozen, dead) |
| 2 | **Equipping** | now < `readyTick` | Cannot begin; a press is sent and waits as `pendingBegin` (R6) | Old tool lowering, then the new one rising; when the target slot is empty, the tool lowers and the hands open |
| 3 | **Bare hands** | the equipped slot is empty | Does nothing; the hotbar's equipped slot flashes once (R5) | Hands only |
| 4 | **Using** | `useActive` | Held | Tool working (owner's animation) |
| 5 | **Ready** | otherwise | Live (unless the client's `repressFlag`) | Tool raised |

Consequences of the order, each one a rule:

- **Equipping continues under a stow.** The timer runs on ticks, whatever
  the state. If the stow ends before `readyTick`, the state is Equipping until
  `readyTick`, then Ready or Bare hands; a sprint tap never shortens an equip.
  A selection made while sprinting starts the timer and the tool stays
  lowered until the sprint ends.
- **Entering Stowed from Using** ends the use: the host ends it for a host
  reason; for a panel or Build mode, Input's release sends the end intent
  (R9). The client sets `repressFlag`.
- **Death** is a stow reason; Run Flow's `Clear(death)` then empties the
  slots in the end sequence, so the player arrives home in Bare hands (R10,
  R7). No end intent is needed: the host ends the use with the run and
  publishes "use ended" with reason death.
- **The owner ending a use** (R8.4) moves Using to Ready; the "use ended"
  event makes the client set `repressFlag`.
- **A `repair` press** never enters Using (R8): its begin opens Building's
  panel, which is a client stow.
- **Live change of `equip_time_s`** applies to the next change only; a
  `readyTick` already set is not moved.

| From | To | Trigger | Notes |
|---|---|---|---|
| Ready, Bare hands | Equipping | Select, Cycle or Take hammer changes `equippedSlot` (R5, R13) | `pendingBegin` cleared |
| Using | Equipping | Select or Cycle changes `equippedSlot` | End first, in the drain; "use ended" (selection); client sets `repressFlag` (R6) |
| Bare hands | Equipping | A tool arrives in the equipped empty slot | No selection change (R6 contents rule) |
| Ready | Equipping | The tool leaves the equipped slot with no index change (stash `Move`, Return hammer) | The tool lowers; then Bare hands (R6 contents rule) |
| Equipping | Equipping | Either contents change above, or a new selection | `readyTick` = max(current, next tick + `equip_ticks`) for a contents change; a new selection restarts from its own change tick |
| Equipping | Ready / Bare hands | `readyTick` reached, no host stow | A `pendingBegin` becomes Using if the slot holds a tool that can act here, else it is dropped with "use ended" (R6) |
| Ready | Using | Use Tool pressed (or toggled on) for a `drill`, client `repressFlag` clear | Begin intent (R8), or the local empty swing where the verb has nothing here (R8.1; stays Ready); a `repair` press stays Ready (R8) |
| Using | Ready | End intent (release or toggle-off); or the owner ends the use | "Use ended"; the client sets `repressFlag` unless the reason is release |
| Any | Stowed | A stow reason starts | From Using: end and `repressFlag`; `pendingBegin` cleared (host reasons) |
| Stowed | Equipping / Bare hands / Ready | The last stow reason ends | Never back to Using: a fresh press is needed |

There is no Broken or Worn state: tools have no durability (Economy, R5).

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Game Data & Tuning (1) | In | `tool` and `gear` definitions; `limits.tool`; `tuning.tools_and_gear` | This doc owns the fields and values; GDT owns ids, loading and validation |
| Ore & Item Economy (4) | In | The four holdable fields; the container contract and operations (R4, R6); replacement worth for at risk (R9); the death sink (R8) | Economy |
| Session & Authority (2) | Both | In: the select intent (accepted At Home and In Run); use begin and end intents (end always accepted); the per-frame drain that sets `change_tick` (R6); the session check that refuses Wrong place; the Frozen flag. Out: the "use ended" event in the change list (R8.5) | Session & Authority |
| Input (3) | In | Use Tool, Select Tool 1 to 3, Cycle Tool; contexts and the latch (R4, R5); `ClearToggle` | Input owns the actions; this doc decides what select and cycle do and owns the re-press flag (R9) |
| Player Controller (6) | In | The sprinting flag (R9); hand sway and lowering (the owner reads the look itself) | Player Controller |
| Save & Load (7) | Both | The tool slots in `carried`, at home only | Save & Load writes; this doc owns the contents |
| Mining (21) | Both | Out: begin and end intents for `drill` tools (the host resolves `drill_tier` and `drill_power` from the equipped slot); the gate F1; the per-tick order (R8.6). In: "use ended" when Mining ends a use itself (R8.4); a refusal does not end the use | Mining owns reach, targets (seams and creatures), drilling time and the refusal message |
| Building (11) | Both | Out: begin intent for `repair` tools at home (a single press, R8). In: Build mode as a client stow reason (R9); `piece.rack.hammer` and the creation of its one-slot container (R13) | Building owns what the hammer repairs, its cost and the rack piece; this doc owns the rack's container and what Interact on it does |
| Storms (14) | In | The hammer rack's container cleared or lost like a stash's (R13; Storms, step 3) | Storms |
| Crafting (13) | Out | Tool slots as a craft's output target | Crafting owns recipes and where an output goes when the slots are full |
| Stash (12) | Out | Tool slots beside the stash for `Move` | Stash owns the panel |
| Run Flow (22) | Out | The tools listed at launch (R11); `Clear(death)` of the slots (R10); arrival moment for R7 | Run Flow |
| Oxygen (19) | In | "Canister in use" as a stow reason (R9) | Oxygen |
| Creature AI (20) | In | The smallest creature `windup_s`, for the swap check (F4) | Creature AI |
| Pack (8) | Both | In: the pack refuses tools (Pack, R1). Out: the re-make hint on the per-tool line under the at-risk readout (R11) | Pack |
| Run HUD (24), Home HUD & Panels (15) | Out | Slot contents, equipped index, state | The HUDs own the look |
| Visual Feedback & Lighting (25) | Out | Held-tool state for hands and model | Presentation |
| Ship & Destination Map (30), Melee Combat & Bosses (34) | Out (later) | Drill tiers as gates for destinations; weapons as a later verb | Their design docs |

## Formulas

**Systems-designer lens applied** (`lens-systems-designer.md`, in-session):
every variable put at its minimum, its maximum and 0. No feedback loop: tools
do not improve with use, and the only loop they join is Economy's (better
drill → tier 3 ore → teal → re-make the drill after a death), which death
damps. Replacement worth and at risk are Economy's (R9, F5) and are not
restated. How long a piece takes to drill is Mining's formula (Mining, F1:
`t_piece = toughness / drill_power`), which F2 reads; it matches Economy's R3
definition of toughness ("drilling time per piece with a drill of power 1").

### F1. Drill gate

The `drill_gate` formula is defined as:

`can_mine = (verb = drill) AND (drill_tier_tool ≥ drill_tier_ore)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| verb | enum | `drill`, `repair` (`strike` from Tier 3) | data file (tool definition) | The tool's verb (R2) |
| drill_tier_tool | int, `count` | 0 to 3 | data file (tool definition) | Highest ore `drill_tier` the tool opens |
| drill_tier_ore | int, `count` | 1 to 3 | data file (ore definition, Economy R3) | Lowest drill tier that can mine the ore |
| can_mine | bool | true / false | calculated | Whether Mining may start on this ore with this tool |

**Output Range:** true or false. Mining applies it every tick of a drill use
to the seam targeted (its R3) and refuses with "Needs a better drill" (once
per press) when false for a `drill` tool.
**Boundaries:** a non-drill tool (tier 0) is always false; the ore range
starts at 1, so no ore is mineable by bare hands or the hammer. A drill of
tier 3 opens every ore in the limits.
**Example:** basic drill (`drill_tier` 1) on `ore.sunstone` (ore tier 3,
`drill_tier` 2): 1 ≥ 2 is false, refused. Better drill (`drill_tier` 2) on it:
true.

### F2. Drill ladder check (design check)

The `drill_ladder_check` formula is defined as:

`ladder_ratio_n = min_power(tier n + 1) / max_power(tier n)` for each pair of consecutive drill tiers present, and
`slowest_piece_s = max over ores o ( toughness_o / min_power(drills with drill_tier ≥ drill_tier_o) )`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| min_power(tier), max_power(tier) | float, `level` | 0.3 to 6 | data file (drill definitions) | Lowest and highest `drill_power` among drills of that tier |
| toughness_o | float, `s` | 0.5 to 20 | data file (ore definition, Economy R3) | Drilling time per piece at power 1 |
| min_power(drills with drill_tier ≥ drill_tier_o) | float, `level` | 0.3 to 6 | calculated | The weakest drill able to mine ore o |
| min_ladder_ratio | float | 1.1 to 4 | data file (`tuning.tools_and_gear`) | Smallest speed step a new drill tier must give (1.5) |
| max_piece_s | float, `s` | 2 to 15 | data file (`tuning.tools_and_gear`) | Longest acceptable time per piece at the weakest able drill (6.0) |
| ladder_ratio_n | float | 0.05 to 20 | calculated | How much faster the next tier is |
| slowest_piece_s | float, `s` | 0.08 to 67 | calculated | The slowest piece in the game at the weakest drill that can mine it |

**Output Range:** with MVP values `ladder_ratio_1` = 2.0 / 1.0 = **2.0**, and
`slowest_piece_s` = **3.5 s** (gild and verdite, 3.5 / 1.0; sunstone and
tidestone give 6.0 / 2.0 = 3.0 s). The step the player feels first is on ore
both drills mine: gild and verdite go from 3.5 s to 1.75 s, ochre and
seaglass from 2.0 s to 1.0 s. A catalog-load validation warning (not a
refusal) is raised when any `ladder_ratio_n` is below `min_ladder_ratio` (the
next drill does not feel better), when `slowest_piece_s` is above
`max_piece_s` (a seam drags on the run clock), or when an ore has no drill
able to mine it (reported by id as *unmineable*; allowed, since a later tier
may add the drill).
**Boundaries:** `drill_power` is at least 0.3 for any drill (R2's CI rule),
so no division by zero. With one drill tier only, no ratio exists and only
`slowest_piece_s` is checked. A ratio below 1 (a higher tier slower than a
lower one) is still only a warning; R7's arrival equip ranks by `drill_tier`
first, so it would then equip the slower drill, which the warning makes
visible. The 0.3 floor allows a piece of up to 20 / 0.3 = 66.7 s; Mining F1
now states its `t_piece` range as 0.08 to 67 s, matching. An unmineable ore
(no drill with `drill_tier` ≥ its own) is reported and left out of
`slowest_piece_s`, so `min_power` is never taken over an empty set.
**Example:** a designer lowers the better drill to power 1.4: ratio 1.4 < 1.5
→ warning "Better drill only 1.4× faster"; sunstone then takes 6.0 / 1.4 =
4.3 s, still under 6.0.

### F3. Equip timing

The `equip_ready` formula is defined as:

`equip_ticks = ceil(equip_time_s × tick_rate_hz − 0.0001)`, computed once when
the tuning set loads or changes (never per tick, never on raw floats in the
sim; `tick_rate_hz` is `restart`-only in Session & Authority, so it never
changes inside a session), and
`ready_tick = change_tick + equip_ticks` for a player's change (a select,
Cycle, Take hammer), or `max(ready_tick, change_tick + equip_ticks)` for a
contents change of the equipped slot (R6), or
`ready_tick = arrival_tick` for an automatic equip on arrival or load (R7)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| change_tick | int, `count` | 0 and up | calculated | The first host tick that runs after the drain in which the change was applied (R6) |
| arrival_tick | int, `count` | 0 and up | calculated | The tick of a run arrival or a home arrival (R7) |
| equip_time_s | float, `s` | 0.1 to 0.5 | data file (`tuning.tools_and_gear`) | Time to lower one tool and raise the next |
| tick_rate_hz | int, `hz` | 20 to 60 | data file (Session & Authority, `tick_rate_hz`) | Simulation ticks per second |
| equip_ticks | int, `count` | 2 to 30 | calculated | The delay in whole ticks |
| ready_tick | int, `count` | arrival_tick + 0 (automatic equip), or change_tick + 2 and up (any other change) | calculated | First tick at which Use Tool may begin |

**Output Range:** 9 ticks (0.3 s) with MVP values (0.3 × 30 = 9); 2 ticks at
the minimum (0.1 s at 20 Hz), 30 at the maximum (0.5 s at 60 Hz).
**Boundaries:** rounding up means the delay is never shorter than set; the
0.0001 tolerance stops a float32 value such as 0.3f (0.30000001) from rounding
up a whole extra tick (0.3 × 30 gives 9, not 10; 0.15 × 20 gives 3). A new
selection before `ready_tick` restarts the count from its own tick (R6); a
contents change never shortens it. The host owns `ready_tick`; a begin intent
arriving before it is accepted and waits as `pendingBegin` (R6), never
refused.
**Example:** selection changes at tick 1,200: Use Tool may begin at tick
1,209; a fresh press made at tick 1,203 begins at 1,209.

### F4. Swap check (design check)

The `swap_check` formula is defined as:

`swap_s = equip_ticks / tick_rate_hz` (the real swap, after F3's rounding up), and
`swap_ok = swap_s < min over attacks a with a windup_s ( windup_s_a )`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| equip_ticks | int, `count` | 2 to 30 | calculated (F3) | The swap in whole ticks |
| tick_rate_hz | int, `hz` | 20 to 60 | data file (Session & Authority) | Simulation ticks per second |
| swap_s | float, `s` | 0.1 to 0.5 | calculated | The swap as the player meets it |
| windup_s_a | float, `s` | 0.2 to 1.5 | data file (creature attack definition, Creature AI) | An attack's held tell; only attacks that define `windup_s` count (in the MVP the burrower's bite; the glob's ranged attack has `flight_s` instead and is left out; later attacks with a wind-up, such as Melee Combat & Bosses', join) |
| swap_ok | bool | true / false | calculated | Whether every swap is shorter than every wind-up |

**Output Range:** with MVP values 9 / 30 = 0.3 < 0.8 (the burrower's bite),
true. A catalog-load validation warning (not a refusal) names the attack when
false. Comparing ticks, not the raw `equip_time_s`, matters at the edges: 0.21
s at 20 Hz is 5 ticks, 0.25 s, which a 0.22 s wind-up would fail although the
raw value passes.
**Boundaries:** with no attack defining `windup_s` the check passes. It
promises only that a **swap alone** is shorter than a wind-up. A swap and then
a stun takes `equip_time_s` + `stun_drill_s` = 0.3 + 0.4 = 0.7 s, inside
the 0.8 s wind-up but with 0.1 s to spare, less than Creature AI's
`stun_margin_s` (0.25 s, its F3), so it is not promised: a player who swaps
to the drill *after* a bite's wind-up starts has no time to react and is
usually bitten; one who swaps as the creature closes (before the
tell) stops it (Creature AI, R7 and F3). That is the intended read: the tell
is the cue, and the drill must already be in hand when it comes.
**Example:** a designer sets `equip_time_s` to 0.5 (15 ticks at 30 Hz, 0.5 s)
and adds a creature attack with `windup_s` 0.4: warning "Swap 0.5 s is not
shorter than [creature] [attack] wind-up 0.4 s".

## Edge Cases

**Systems-designer lens applied** to Sections C and D as written; every case
found is included.

**Selecting**

- **If a select key for another slot is pressed while Equipping**:
  Equipping restarts toward the new slot, with a full `equip_ticks` from that
  press (F3), including a reversal to the slot just left. Spamming keys only
  delays the tool; there is no gain.
- **If the key of the slot being equipped is pressed while Equipping**:
  nothing happens (R5); the timer is not restarted.
- **If Cycle Tool is used while Equipping**: it steps from the slot being
  equipped (the equipped index), not the old one, and restarts the timer, so
  two quick notches move two slots.
- **If the player selects while sprinting**: the timer starts at once and
  the tool stays lowered; when the sprint ends the tool rises if `readyTick`
  has passed, else when it passes (States).
- **If a select key moves between two slots holding the same tool id, or two
  empty slots**: it is a change like any other and takes `equip_ticks` (R6).
- **If the equipped slot is emptied** (the tool moved to a stash at home, or
  the hammer returned to the rack): R6's contents rule sets `readyTick`, the
  tool lowers over `equip_ticks`, then the player has bare hands. At the stash
  this happens with the panel open (Stowed), so the hands are empty when it
  closes; at the rack there is no panel and the lowering is seen. The
  selection does not jump to another tool.
- **If a tool is moved into the equipped empty slot**: it is drawn after
  `equip_ticks` (States: Bare hands → Equipping), with no change of
  selection.
- **If a tool arrives in or leaves the equipped slot during Equipping**
  (taking the hammer into the slot being equipped, or returning it from that
  slot): `readyTick` = max(current, next tick + `equip_ticks`); an Equipping
  is never shortened.
- **If a select key above `tool_slots` is pressed** (after a patch lowers it):
  nothing happens and no intent is sent (R5).
- **If Use Tool is pressed with bare hands**: no request is sent and no
  message is shown; the hotbar's equipped (empty) slot flashes once (R5). It is
  not a refusal.
- **If a drill press is made during Equipping and released before
  `readyTick`**: the begin was accepted as `pendingBegin`; the end intent
  clears it, and nothing starts (R6). Held past `readyTick`, it begins then.
- **If a press waits through an Equipping toward an empty slot**: at
  `readyTick` the host drops the `pendingBegin` and publishes "use ended", and
  the client clears a toggle (R9). (The client normally sends nothing here,
  since its predicted slot is empty; this covers a prediction that was wrong.)
- **If a hammer press is made during Equipping toward the hammer**: it waits
  and opens Building's repair panel at `readyTick` (a single press, R8), unless
  a select change, a host stow or a session-state change clears it first.

**Using**

- **If the selection changes during a use** (a key, the scroll wheel): the
  host ends the use in the same tick, then Equipping starts, and the re-press
  flag is set (R6): a held or toggled Use Tool does not start the new tool by
  itself. Mining keeps whatever progress rules it owns.
- **If Sprint starts during a use**: the use ends and the re-press flag is
  set (R9); in toggle mode the toggle is cleared, so stopping the sprint never
  restarts drilling by itself, even with Use Tool still held.
- **If a canister is used, or Build mode or a panel opens, during a use**:
  the same as Sprint (R9).
- **If Use Tool is held through a stow during which an Equipping finishes**:
  the held press never begins anything; a fresh press is needed (R9).
- **If Use Tool is pressed and the owner refuses or there is nothing in
  reach** (rock, a seam out of range): the use stays running (Using) until
  release, making no progress; a refusal does not end it (R8.4). Mining's
  "Needs a better drill" reaches the player as an event in the change list
  during the use (it is not a Session & Authority refusal, since the begin was
  accepted), shows once per press, and re-aiming at another tier 3 seam while
  still holding does not show it again (Mining's rule; Mining's States to
  match).
- **If several ends land in one tick** (a canister, the run ending and death
  together): the first end applied ends the use and the rest are no-ops; one
  "use ended" event is published with the highest-priority reason (R8.5).
- **If the owner ends the use itself** (the seam is spent, the run ends):
  Ready, and the client sets the re-press flag on the "use ended" event (R8.4,
  R9). A canister is a stow reason here (R9), not an owner end.
- **If the window loses focus during a use**: Input releases Use Tool (its
  R5), which sends the end intent.
- **If the hammer is used on a run, or a drill at home**: no request is sent
  (Session & Authority would refuse it as Wrong place); the hands play a short
  empty swing (R8.1). No message; the hotbar already shows what is in hand.
- **If the basic drill is aimed at tier 3 ore** (`drill_tier` 2): Mining refuses with "Needs a
  better drill" (F1), shown once per press, never repeated every tick.

**Launching and dying**

- **If a run launches with no drill**: allowed; the launch prompt says "No
  drill" (R11). On arrival R7 leaves the selection unchanged. The player can
  still gather nothing and extract; risk is a choice.
- **If a run launches with only the hammer**: as above, and the hammer is
  listed at launch and lost if the player dies.
- **If two drills share the highest `drill_tier` at arrival**: R7 equips the
  one with the higher `drill_power`, then the one in the lower slot index.
- **If a use is in progress at an arrival**: R7's automatic equip is skipped
  (it cannot happen in the MVP, since arrival follows a load or a launch, but
  the rule is defined).
- **If the player dies during Equipping or a use**: death is a stow reason;
  the host ends the use with the run; the slots are cleared (R10); the player
  arrives home with bare hands.
- **If the game is quit or crashes during a run**: the next start resolves an
  abandoned run, and the tools listed in the run marker are lost (ADR-0003,
  Decision 3); the notice lists them (Save & Load, R4).

**Storage and data**

- **If a craft makes a tool with all tool slots full**: Crafting places it
  in the nearest stash in range, or refuses the craft with "No room" before
  spending anything (Crafting, Edge Cases); a tool is never destroyed (R4).
- **If a stash holding tools is lost in a storm** (unsheltered: Storms and
  Stash): the tools in it are lost with everything else in it. Tools have no
  special protection. A sheltered stash keeps them.
- **If the hammer rack is unsheltered at a storm's start, or falls**: its
  hammer is cleared or lost exactly as a stash's contents (R13; Storms, step
  3). A rack inside keeps it.
- **If Interact is pressed at the rack while sprinting or during Equipping**:
  it works (Interact is not Use Tool, R13); Take hammer starts a new Equipping
  toward the hammer's slot, and Return applies R6's contents rule.
- **If two hammers are carried and the rack is empty**: Return moves the one
  in the lowest slot, overflow slots included; the other stays.
- **If a hammer sits in an overflow slot**: Return can move it onto the rack
  (R13), one of the ways out of overflow; Take never places a hammer in an
  overflow slot.
- **If the rack stands beside a stash or workbench**: the look ray decides
  which piece Interact targets; reach only gates it (R13).
- **If a save names a tool id that no longer exists**: Save & Load removes it
  and shows its notice (Save & Load, R5); the slot is empty.
- **If a patch lowers `tool_slots` below the number filled**: the extra tools
  sit in overflow slots (Economy, Edge Cases); they cannot be selected or
  used, Cycle Tool skips them, and the stash panel lets the player move them
  into a stash. Nothing is deleted.
- **If a tool definition has `drill_power` below 0.3 with verb `drill`**: the
  Tools & Gear CI test fails the build (R2); the catalog never loads it.
- **If the catalog holds any `gear` definition in the MVP**: catalog load
  refuses it (R12).

**Degenerate strategies checked**

- **Carrying two better drills**: no benefit (tools do not wear out, and
  death clears every slot at once, so a spare is never a fallback) and twice
  the loss on death. Allowed.
- **Stockpiling spare better drills in a stash**: once teal is in surplus
  (after the ceiling, Economy F4 shows a teal surplus of about 149 worth a
  run), a player can pre-craft drills so a death costs only the walk to the
  stash. Allowed, and stated plainly: after the ceiling a lost better drill
  costs a walk home, not teal the player would miss, and a roofed stash keeps
  the spares through storms. From then on the death sting is the lost haul,
  not the drill; Economy's 0.5 to 1.0 run band for a lost drill holds only
  before the ceiling. Pre-crafting moves the spend earlier but each death still
  uses up one drill, so nothing in Economy's surplus needs re-counting.
  Playtest metric: better drills held in stashes per profile.
- **The better drill is near-dominant to carry once owned**: it is faster on
  every ore and opens tier 3; its only cost is the loss on death. This is
  accepted for the MVP as a stake, not a decision, and is watched: if
  playtest shows owners leave it home on under 1 launch in 10, the carry
  decision is not real (Open Questions, 8).
- **Leaving the better drill at home and mining tier 1 and 2 only**: a real,
  safer choice; the gate (F1) keeps tier 3 out of reach.
- **Switch-cancelling to skip a wind-up**: no gain; a use cannot begin while
  Equipping, and Mining owns any drilling progress.
- **Storing every tool to protect it, then re-making a basic drill for each
  run**: allowed and intended; the basic drill costs only valley materials,
  which is the recovery guarantee working.

## Dependencies

### Upstream (this system depends on)

| System | Hard / soft | Interface | Status |
|---|---|---|---|
| Game Data & Tuning (1) | Hard | `tool` and `gear` definitions, `limits.tool`, `tuning.tools_and_gear`; display data (R7) | Approved |
| Ore & Item Economy (4) | Hard | Holdable fields (R1), ore `drill_tier` and `toughness` (R3), container contract and operations (R4, R6), death sink (R8), replacement worth (R9) | Approved |
| Session & Authority (2) | Hard | Requests (a select intent accepted At Home and In Run, end intents always accepted: both now in its R4 state table); the per-frame drain; the change list for "use ended"; the Wrong place check; the Frozen flag; `tick_rate_hz` | Approved |
| Input (3) | Hard | Use Tool, Select Tool 1 to 3, Cycle Tool; contexts and their release of held buttons (R5); the latch; `ClearToggle` | Approved |
| Save & Load (7) | Hard | The tool slots in `carried` at home; the rack's contents in `containers` | Approved |
| Player Controller (6) | Soft | Sprinting flag (published each tick, its R4 step 12), hand motion | Approved |
| Pack (8) | Soft | The pack refuses tools (Pack, R1); the re-make hint line (R11) | Approved |
| Oxygen (19) | Soft | "Canister in use" as a host stow reason (its R5.3) | Designed |
| Creature AI (20) | Soft | Attack `windup_s` for F4 | Designed |
| Building (11) | Soft | `piece.rack.hammer` and its container's creation (R13) | Approved |
| Storms (14) | Soft | Clearing the rack's container like a stash's (R13) | Approved |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Mining (21) | Hard | Begin and end intents (tool resolved by the host); F1; reports a use it ends itself; the per-tick order (R8.6) | Designed: its R3 and Interactions match and it owns creature contact (closes Open Questions 9). Its R1 (Using), its States (a refusal stays inside the use, R8.4) and its list of ends (the canister is a stow reason here) were matched on 2026-11-29 |
| Building (11) | Hard | Begin intent for the hammer (`repair`, a single press); Build mode stows the tool | Approved: its R10 matches; its R3 lists `piece.rack.hammer` and names this doc as owner of the rack's container |
| Crafting (13) | Hard | The tool slots as an output target; tool ids for recipes | Approved: `recipe.hammer` now `per_death` (closes Open Questions 13); full slots go to the nearest stash in range, else No room (closes Open Questions 1) |
| Run Flow (22) | Hard | Tools listed at launch (R11); `Clear(death)` on the slots (R10); arrival for R7 | Designed: its R2 lists tools and "No drill" |
| Stash (12) | Soft | The tool slots beside the stash for `Move`; its R3 targeting, reused by the rack (R13) | Approved (Stash lists Tools & Gear as Soft) |
| Run HUD (24), Home HUD & Panels (15) | Hard | Slot contents, equipped index, state | Designed (Run HUD); Approved (Home HUD & Panels) |
| Visual Feedback & Lighting (25) | Soft | Held-tool state | Designed |
| Ship & Destination Map (30), Melee Combat & Bosses (34) | Soft (later) | Drill tiers; a later weapon verb | Designed |

Bidirectional check: Game Data & Tuning's Interactions list "Tools & Gear |
Out | `tool`, `gear` definitions; `tuning.tools_and_gear` | Owner",
matching. Ore & Item Economy's R4 names Tools & Gear as owner of the carried
tool slots (3, scale 1, accepts `tool`), matching R3. Input names Tools & Gear
as owner of Select Tool and Cycle Tool, and Mining and Building as the users
of Use Tool, matching R8's routing. Save & Load's R2 lists Pack and Tools &
Gear as owners of `carried`, matching. Mining, Building, Crafting, Run Flow
and Stash name Tools & Gear as a dependency, matching (checked 2026-11-29).
Session & Authority now lists the select intent and always-accepted end
intents (its R4 state table), matching. The systems index (Depends On re-derived 2026-11-30) lists this doc's Hard
upstream rows, matching; Soft rows are kept here only. (closes Open Questions 4) The second
review's mismatches were fixed in the owners' docs on 2026-11-29: Mining (see
its row); Oxygen R5.3 now names Tools & Gear as a reader of the canister
flag; Creature AI names Tools & Gear as a reader of `windup_s` (F4); Ore &
Item Economy's container table has a hammer-rack row.

## Tuning Knobs

### This system's tuning set: `tuning.tools_and_gear`

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `tool_slots` | int | 3 | 1 | 3 | 1 | count | restart | Cannot carry a drill and the hammer together | (capped: Input has only Select Tool 1 to 3) | Economy's provisional value; keys 1 to 3 (Input). Raise the max only with more Select actions |
| `equip_time_s` | float | 0.3 | 0.1 | 0.5 | 0.05 | s | live (next change) | Swaps feel weightless and unreadable | Swapping feels sluggish; a swap outlasts a wind-up (F4 warns) | A visible lower-and-raise, shorter than the burrower's 0.55 s wind-up (F4) |
| `min_ladder_ratio` | float | 1.5 | 1.1 | 4 | 0.1 | share | live | A new drill tier barely feels better | Every new tier must be huge; tuning room is gone | Validation only (F2); 2.0 passes with margin |
| `max_piece_s` | float | 6.0 | 2 | 15 | 0.5 | s | live | Warns on ordinary ores | Seams that eat the run clock pass silently | Validation only (F2); the MVP's slowest piece is 3.5 s, leaving 2.5 s of margin for new ores and drills |

**Constraints:** `tool_slots` ≤ the number of Select Tool actions in Input
(3). The swap in ticks (`equip_ticks / tick_rate_hz`) < the smallest attack
`windup_s` (F4, a catalog-load warning). **Interacts:** `drill_power` on each drill with every ore's
`toughness` (Economy) and Mining's time formula (F2): name both in any
balance pass. `equip_time_s` with Creature AI's wind-ups and `stun_drill_s`:
a swap alone beats a wind-up; a swap plus a stun does not (F4).

### Knobs on definitions (Game Data & Tuning, R1)

| Field | On | Value | Range (`limits.tool`) | Rationale |
|---|---|---|---|---|
| `drill_power` | `tool.drill.basic` / `tool.drill.better` | 1.0 / 2.0 | 0 to 6, step 0.1 | Prototype (`drill_power`, `drill2_power`) |
| `drill_tier` | `tool.drill.basic` / `tool.drill.better` | 1 / 2 | 0 to 3 | Matches the ores' `drill_tier` (Economy, R2): tier 3 ore needs the better drill |

### Knobs owned elsewhere (pointed to, not duplicated)

| Knob | Owner | Used here in |
|---|---|---|
| `stack_max`, `worth` of tools | Ore & Item Economy | R1 |
| `toughness`, `drill_tier` of ores | Ore & Item Economy | F1, F2 |
| Tool recipes (`recipe.drill.*`, `recipe.hammer`) | Crafting | R1, R4 |
| `tick_rate_hz` | Session & Authority | F3 |
| `mine_range` | Mining | R8 |

## Visual/Audio Requirements

**Art-director lens applied** (`lens-specialists.md`, Visual/Audio row;
art bible Sections 1 to 5 read by heading). Category Progression makes this
section optional; it is written because the held tool is on screen for the
whole game.

**Art bible principles that apply**

- **Section 1, rule 1, "Loot owns saturation and gloss."** Tools are not loot:
  every tool is matte, in stone and wood tones. The better drill, made mainly
  from teal ore, carries a **desaturated teal trim**, never faceted or glossy,
  so ore stays the only vivid thing on screen.
- **Section 1, rule 2, "One hue means danger."** No tool uses magenta, and no
  tool effect (sparks, refusal) uses it.
- **Section 5, The player:** the player is "hands, the tool in them (the drill
  on a run, the hammer at home) and a helmet lamp"; R7's automatic equips put
  exactly that on screen at each arrival.
- **Section 5, Detail at distance:** hands and the held tool are hero assets
  (Section 8: Hero tier, 2K), always next to the camera.
- **Section 3, Shape Language:** valley-made tools read as lashed and rough
  (a rock head bound to a stick haft); the better drill reads as machined, with
  straight edges and cream fittings (cream is "ours", Section 4).

**Events and their feedback**

| Event | Visual | Audio | Owner |
|---|---|---|---|
| Equip (R6) | Old tool lowers out of view and the new one rises over `equip_time_s`; bare hands open | A short soft clack per tool type (wood knock for valley tools, metal latch for the better drill) | This doc (timing); Presentation |
| Using a drill | Mining's drilling animation and particles | Mining's drill sound; the better drill is pitched higher so the step is heard | Mining |
| Using the hammer at home | A raised swing; Building's repair panel and pieces snapping straight (art bible, Section 7, Repair) | A solid hammer knock | Building |
| Empty use (R8: hammer on a run, drill at home) | A short empty swing or a two-frame drill spin-up that stops | A dry click, quiet | This doc |
| Tier gate refusal (F1) | Drill bites, stalls, recoils slightly; no sparks of a new hue | A dull clunk | Mining (message), this doc (recoil) |
| Stowed while sprinting (R9) | Hands lower (Player Controller's `sprint_hand_lower_m`) | None | Player Controller |
| Tools lost on death | Death screen lists them in grey with the pack (art bible, Section 7) | None beyond the death sting | Run Flow |
| Take or return the hammer at the rack (R13) | The hammer lifts off its pegs and rises into the hands over `equip_time_s`, or lowers out of the hands and appears on the pegs; an empty rack shows bare pegs and the hammer's lashed silhouette, the in-world sign that the hammer is out | The valley tool's wood knock, once | This doc (timing); Presentation |

📌 **Asset Spec**: Visual/Audio requirements are defined. After the art bible
is approved, run `/asset-spec system:tools-and-gear` for the hammer, the two
drills and their hotbar icons.

## Game Feel

- **Response.** A Use Tool press reaches the verb owner as a begin intent on
  the next simulation tick (at 30 Hz, within 34 ms). A generic raise starts on
  the same rendered frame as the press; the owner's result picks what follows
  (R8.7), so presentation never waits and never rolls back.
- **Weight of a swap.** 0.3 s to change tools (F3): long enough to see and
  hear, shorter than a burrower's 0.8 s wind-up (F4). A swap *and* a stun
  (0.7 s) leaves only 0.1 s, less than any reaction (F4): the drill must be
  in hand before the tell, so swapping as
  a creature closes is tense, and swapping after its tell is too late.
- **The better drill must feel better.** Pieces break at twice the rate and the
  drill note is higher; a designer lowering its power below 1.5× gets a
  warning (F2). Playtest question: does the first tier 3 seam feel like a
  reward for the drill?
- **No dead presses.** Every Use Tool press with a tool in hand gives a
  response: a use, a refusal clunk, or an empty swing (R8). Bare hands are the
  one silent case, and the hotbar shows them.
- **Sprint versus tool.** Hands drop when sprinting and the tool cannot be
  used (R9): drilling or running is a visible either-or.

## UI Requirements

- **Hotbar.** Three slots, bottom centre, on the Run HUD and the Home HUD
  (on a run it fades when idle and returns on a tool change or use: Run HUD
  R1, consistency fix 2026-11-28):
  each shows the tool's icon and its key number (1 to 3); an empty slot shows
  the number only. The equipped slot is marked by a thicker cream outline and
  a slight raise, never by colour alone (accessibility floor). While Equipping,
  the outline moves at once to the new slot.
- **Refusals.** "Needs a better drill" is Mining's message, shown near the
  crosshair once per press. Tools & Gear adds no message of its own; empty uses
  are silent apart from their sound (R8). A Use Tool press in bare hands
  flashes the hotbar's equipped slot once (R5); nothing else.
- **Launch prompt** (Run Flow): carried tools listed by name, the hammer
  included, and "No drill" when no drill is carried (R11).
- **Stash panel** (Stash, Home HUD & Panels): the three tool slots appear as a
  row beside the pack so tools can be moved with Economy's `Move`. Overflow
  tool slots (Edge Cases) appear after them, marked as overflow.
- **Death screen** (Run Flow): lost tools listed in grey with the pack.

📌 **UX Flag, Tools & Gear**: this system has UI requirements. In
Pre-Production, run `/ux-design` for the Run HUD and Home HUD hotbar and the
launch prompt **before** writing epics; stories should cite
`design/ux/[screen].md`, not this document.

## Cross-References

| Document | Section | What this doc relies on |
|---|---|---|
| `design/gdd/game-concept.md` | Recovery from failure; MVP scope; anti-pillars | Tools lost on death, the hammer only if taken; the drill and hammer are the only tools; no gear granted outside play |
| `design/game-brief.md` | Run loop | "A better drill opens harder rock deeper in"; death loses the pack and the tool |
| `design/gdd/ore-and-item-economy.md` | R1, R3, R4, R5, R6, R8, R9, R10, R11 | Holdable fields, ore `drill_tier` and `toughness`, the tool slot container (3, scale 1), no item state, operations, death sink, replacement worth, `per_death` recurrence |
| `design/gdd/game-data-and-tuning.md` | R1, R2, R3, R7; prototype table | `tool` and `gear` kinds owned here; limits records; owner CI tests; display data; `drill_power` 1 and `drill2_power` 2 |
| `design/gdd/input.md` | Action table; R4, R5 | Use Tool, Select Tool 1 to 3, Cycle Tool; tools stop in panels; release and latch |
| `design/gdd/session-and-authority.md` | R3, R4, R5; `tick_rate_hz`; Open Questions 7 | Requests, Frozen, the Wrong place check, begin and end intents for held actions |
| `design/gdd/player-controller.md` | Sprinting flag; hand motion | R9 |
| `design/gdd/mining.md` | R1, R3, R8, States, F1 | Mining reads the look each tick, owns creature contact and the refusal; `t_piece` |
| `design/gdd/building.md` | R10, R11 | Repair panel opened by the hammer; Build mode stows the tool |
| `design/gdd/crafting.md` | R1, Edge Cases | Tool recipes; full tool slots go to the nearest stash |
| `design/gdd/creature-ai.md` | R7, F3; creature table | Stun cancels a wind-up; `windup_s` 0.8, `stun_drill_s` 0.4 |
| `design/gdd/oxygen.md` | R5 | Canister in use stops tool use |
| `design/gdd/save-and-load.md` | R2, R4, R5 | `carried` ownership; abandoned-run notice; removed ids |
| `design/gdd/pack.md` | R1 | The pack refuses tools |
| `design/gdd/stash.md` | R3, R7 | Targeting and reach reused by the rack; storm clearing of a container |
| `design/gdd/storms.md` | Resolution step 3 | The rack's container cleared when unsheltered |
| `design/gdd/home-valley.md` | F3; Open Questions 5 | Rebuild set includes a hammer and a basic drill; removing pieces must not need the hammer |
| `docs/architecture/adr-0003-home-and-storm-persistence.md` | Decision 3 | Carried items saved at home, listed in the run marker, lost on an abandoned run |
| `design/art/art-bible.md` | Sections 1, 3, 5, 7, 8 | Loot owns saturation; no magenta; hands and tool; repair panel; Hero tier |

## Acceptance Criteria

**QA lens applied** (`lens-qa-lead.md`, in-session) and rebuilt after the
first `/design-review` (qa-lead findings). Criteria that cross into another
system are tested here against a **stub verb owner** (a test double
registered for `drill` or `repair` that records the intents it receives and
can end a use) and, re-checked in the second review, three more test
doubles: an **arrival event** (raises a run or home arrival), a **stow-reason
source** (sets and clears each host flag of R9, and the client's panel and
Build contexts) and a **Move request** driver (issues Economy's `Move` as a
stash panel or the rack would). The owner's own effect (Mining's message,
Building's panel) is that owner's criterion, not this one's. Slots are named by their key, 1 to
3 (index 0 to 2 in R5). *(Logic)* needs an automated test; *(Integration)* an
integration test or documented playtest; *(Visual)* and *(UI)* a retained
screenshot; *(Performance)* a PlayMode test in a Development player.

**Data**

1. **GIVEN** the MVP catalog, **WHEN** it loads, **THEN** `tool.hammer`,
   `tool.drill.basic` and `tool.drill.better` exist with verb, `drill_tier`
   and `drill_power` exactly as in R1, and each has `stack_max` 1 and worth 0.
   *(Logic)*
2. **GIVEN** the Tools & Gear CI test, **THEN** it fails naming the id for: a
   `drill` tool with `drill_power` 0.29, a `drill` tool with `drill_tier` 0,
   a `repair` tool with `drill_tier` 1, a `repair` tool with `drill_power`
   0.5; and passes a `drill` tool with `drill_tier` 1 and `drill_power` 0.3.
   *(Logic)*
3. **GIVEN** a player's tool slots, **THEN** the container is
   `carried.<playerId>.tools` with 3 slots, scale 1, and adding
   `material.rock` to it is refused with Can't go there. *(Logic)*
4. **GIVEN** a pack, **WHEN** `tool.hammer` is added to it, **THEN** it is
   refused with Can't go there. *(Logic)*
5. **GIVEN** a catalog with one `gear` definition, **WHEN** it loads, **THEN**
   the definition is refused naming its id; **GIVEN** the MVP catalog,
   **THEN** every stash's `accepts` lists `gear`. *(Logic)*

**Selecting and equipping** (host simulation, 30 Hz, `equip_time_s` 0.3; "a
select pressed at tick N" means one whose change tick, R6, is N)

6. **GIVEN** slot 2 empty and slot 1 equipped with a drill, **WHEN** Select
   Tool 2 is pressed, **THEN** 9 ticks later the state is Bare hands and a
   Use Tool press sends no intent. *(Logic)*
7. **GIVEN** tools in slots 1, 2 and 3 and slot 3 equipped, **WHEN** Cycle
   Tool moves next, **THEN** slot 1 is equipped (wrap); **WHEN** it moves
   previous from slot 1, **THEN** slot 3. **GIVEN** one tool, in slot 2,
   equipped, **THEN** a notch starts no Equipping. **GIVEN** slot 1 empty and
   equipped and a tool in slot 3 only, **THEN** next equips slot 3. **GIVEN**
   no tools, **THEN** a notch changes nothing. *(Logic)*
8. **GIVEN** a selection change at tick 1,200, **WHEN** a fresh press is made
   at tick 1,203 and held, **THEN** the begin intent is sent at tick 1,209 and
   not before. *(Logic)*
   8b. **GIVEN** `equip_time_s` 0.1 at 20 Hz, **THEN** `equip_ticks` is 2; 0.15
   at 20 Hz gives 3; 0.3 at 30 Hz gives 9 when `equip_time_s` is stored as
   float32; 0.5 at 60 Hz gives 30. *(Logic)*
9. **GIVEN** Equipping toward slot 2 (a tool in it) started at tick 100,
   **WHEN** Select Tool 3 (a tool in it) is pressed at tick 105, **THEN** slot
   3 becomes Ready at tick 114; **WHEN** instead Select Tool 2 is pressed at
   tick 105, **THEN** slot 2 is Ready at tick 109 (no restart). *(Logic)*
10. **GIVEN** tools in slots 1, 2 and 3, slot 1 equipped, **WHEN** Cycle Tool
    moves next twice within 9 ticks, **THEN** slot 3 is equipped and Ready 9
    ticks after the second notch. *(Logic)*
11. **GIVEN** a drill in slot 2, equipped and in use (stub owner), and a tool
    in slot 1, **WHEN** Select Tool 1 is pressed with Use Tool still held,
    **THEN** the stub receives the end in the drain that applies the select,
    before `equippedSlot` changes, a "use ended" event with reason selection
    is published, and no begin intent is sent for the new tool until Use Tool
    is released and pressed again. *(Logic)*
12. **GIVEN** the player sprinting with slot 1 equipped and a tool in slot 2,
    **WHEN** Select Tool 2 is applied with change tick 100 and the sprint ends at tick 103, **THEN** the
    state is Equipping until tick 109, then Ready; **WHEN** the sprint lasts
    past tick 109, **THEN** the state is Stowed until it ends, then Ready.
    *(Logic)*
13. **GIVEN** slots [hammer, basic drill, better drill] with slot 1 equipped,
    **WHEN** the player arrives on a run, **THEN** slot 3 is equipped and
    Ready in the arrival tick (instant). **GIVEN** two better drills in slots
    1 and 3, **THEN** slot 1. **GIVEN** a fixture `drill_tier` 2 drill of
    power 2.0 in slot 1 and one of power 2.5 in slot 2, **THEN** slot 2.
    **GIVEN** no drill, **THEN** the selection is unchanged. *(Logic)*
14. **GIVEN** the player arrives home with a hammer in slot 2, **THEN** slot 2
    is equipped; with no hammer and a drill in slot 3 only, slot 3; with no
    tools, Bare hands with slot 1 (index 0) equipped. Each holds for arrival
    by extraction, by load and by new game (arrival-event double), and in each
    the state is Ready (or Bare hands) in the arrival tick, with no Equipping.
    *(Logic)*
15. **GIVEN** the equipped slot is empty and the stash panel open, **WHEN** a
    tool is moved into that slot at tick 200 and the panel closes at tick
    203, **THEN** the state is Equipping until tick 209, then Ready, and
    `equippedSlot` has not changed; **WHEN** the panel closes at tick 215,
    **THEN** the state is Ready at tick 215. **WHEN** a tool is crafted into a
    different empty slot, **THEN** the selection does not change. *(Logic)*
16. **GIVEN** a save written with slots [basic drill, hammer] and slot 1
    equipped, **WHEN** it is loaded, **THEN** slot 2 (the hammer) is
    equipped. *(Integration with Save & Load)*
17. **GIVEN** a fixture save, **THEN** its schema holds no equipped-slot
    field. *(Logic)*

**Using and stowing** (stub verb owners)

18. **GIVEN** the better drill Ready on a run, **WHEN** Use Tool is pressed,
    **THEN** the stub `drill` owner receives one begin intent whose payload
    holds no tool data and no ray, and the host-resolved tool it reads is
    `tool.drill.better`, `drill_tier` 2, `drill_power` 2.0; on release it
    receives one end intent. *(Logic)*
19. **GIVEN** the hammer Ready at home, **WHEN** Use Tool is pressed and held,
    **THEN** the stub `repair` owner receives one begin intent, `useActive`
    stays false, and on release no end intent is sent. *(Logic)*
20. **GIVEN** the hammer equipped on a run, or a drill equipped at home,
    **WHEN** Use Tool is pressed, **THEN** no request is sent, no message is
    shown, the empty-swing event fires once and the state stays Ready.
    *(Logic)*
21. **GIVEN** criterion 20's case, **THEN** a retained screenshot or clip
    shows the empty swing. *(Visual)*
22. **GIVEN** F1, **THEN** basic drill on `ore.sunstone` (`drill_tier` 2) is
    false, better drill on it is true, basic drill on `ore.ochre` is true, the
    hammer on `ore.ochre` is false,
    and a fixture drill with `drill_tier` 3 on a fixture ore with
    `drill_tier` 3 is true. *(Logic)*
23. **GIVEN** a drill in use, **WHEN** each host stow reason starts in turn
    (sprinting, a canister, Frozen; stow-reason double), **THEN** the use ends
    in that tick before the stub's drilling step, "use ended" with reason stow
    is published, and the state is Stowed; **WHEN** each client reason starts
    (a panel, Build mode), **THEN** Input's release sends the end intent and
    the stub receives it. **WHEN** any reason ends with Use Tool still held,
    **THEN** no begin intent is sent until Use Tool is released and pressed
    again. *(Logic)*
   23b. **GIVEN** a drill in use, **WHEN** the player dies, **THEN** `useActive`
   is false in the death tick, "use ended" with reason death is published, the
   stub receives no end intent, and after Run Flow's end sequence the tool
   slots are empty. *(Logic)*
24. **GIVEN** toggle mode and a drill toggled on and in use, **WHEN** Sprint
    starts, **THEN** `ClearToggle(UseTool)` is called and the end intent sent;
    **WHEN** Sprint stops, **THEN** no begin intent is sent. **GIVEN** toggle
    mode and bare hands, **WHEN** Use Tool is toggled on, **THEN** the toggle
    is cleared. **GIVEN** toggle mode and Equipping, **WHEN** Use Tool is
    toggled on, **THEN** the begin intent is sent at `ready_tick`. *(Logic)*
25. **GIVEN** a drill in use, **WHEN** the stub owner ends the use itself,
    **THEN** the state is Ready and a held Use Tool begins nothing until
    pressed again. *(Logic)*
26. **GIVEN** a drill in use, **WHEN** the window loses focus, **THEN** the
    end intent is sent. *(Integration with Input)*
27. **GIVEN** a drill in use, **WHEN** the session is Paused, or Saving, and
    Use Tool is released, **THEN** the end intent is accepted and the use
    stops; **GIVEN** no use running, **THEN** an end intent is accepted as a
    no-op. *(Integration with Session & Authority)*
28. **GIVEN** the Run Pack panel open on a run, **THEN** a retained screenshot
    shows no tool drawn. *(Visual)*

**Launching, dying and storage**

29. **GIVEN** a run with the better drill and the hammer carried, **WHEN** the
    player dies, **THEN** the tool slots are empty at home and the state is
    Bare hands. *(Integration with Run Flow)*
30. **GIVEN** a run with the better drill carried, **THEN** the at-risk
    readout includes 215, the better drill's replacement worth (Economy, R9
    and F5; Crafting's `recipe.drill.better` inputs 40 + 105 + 70).
    *(Integration with Economy)*
31. **GIVEN** a run launched with a basic drill, **WHEN** the game is killed
    and restarted, **THEN** the abandoned-run notice lists the basic drill and
    the tool slots are empty. *(Integration with Save & Load)*
32. **GIVEN** a launch with the hammer and no drill, **WHEN** the launch
    prompt shows, **THEN** it lists "Hammer" and "No drill"; **GIVEN** a drill
    carried, **THEN** "No drill" is absent. *(UI)*
33. **GIVEN** an unsheltered stash holding a tool, **WHEN** a storm destroys
    the stash, **THEN** the tool is gone. *(Integration with Storms and
    Stash)*
34. **GIVEN** a save naming a tool id not in the catalog, **WHEN** it loads,
    **THEN** that slot is empty and Save & Load's removed-items notice names
    it. *(Integration with Save & Load)*
35. **GIVEN** a save with 3 tools and `tool_slots` patched to 2, **WHEN** it
    loads, **THEN** the third tool is in an overflow slot, cannot be selected,
    Cycle Tool skips it, and it can be moved to a stash; nothing is deleted.
    *(Logic)*

**Design checks and presentation**

36. **GIVEN** MVP values, **WHEN** the catalog loads, **THEN** F2 reports
    ladder ratio 2.0 and slowest piece 3.5 s with no warning; **GIVEN** the
    better drill at power 1.4, **THEN** a ladder warning names it; **GIVEN**
    an ore with `drill_tier` 3 and no tier 3 drill, **THEN** it is reported
    unmineable, left out of the slowest piece, and the catalog still loads;
    **GIVEN** a fixture ore with toughness 7.0 and `drill_tier` 1, **THEN** a
    slowest-piece warning names it (7.0 > 6.0). *(Logic)*
37. **GIVEN** MVP values, **THEN** F4 passes (9 / 30 = 0.3 < 0.8); **GIVEN**
    a fixture attack with `windup_s` 0.3, **THEN** a swap warning names it and
    the catalog still loads; **GIVEN** `equip_time_s` 0.21 at 20 Hz and an
    attack with `windup_s` 0.22, **THEN** the warning fires (5 ticks, 0.25 s);
    **GIVEN** no attack with a `windup_s`, **THEN** F4 passes. *(Logic)*
38. **GIVEN** the hotbar on the Run HUD, **WHEN** slot 2 is equipped and slot
    3 is empty, **THEN** slot 2 has the thicker outline and raise, and slot 3
    shows only "3". *(UI)*
39. **GIVEN** a documented playtest, **THEN** every Use Tool press with a tool
    in hand gives a use, a refusal clunk or an empty-swing click, and every
    equip plays its clack. *(Visual/Feel, documented playtest)*
40. **GIVEN** a Development player build and a PlayMode test that runs 100
    warm-up ticks then 10,000 ticks of scripted selecting and cycling,
    **THEN** a `ProfilerRecorder` on "GC Allocated In Frame" (or the
    Performance Testing package's allocation measure) reads 0 bytes on every
    measured frame. *(Performance; API to be confirmed against the Unity 6.3
    reference)*

**Decided 2026-11-29 (R5, R11, R13)**

41. **GIVEN** a hammer rack holding the hammer and tool slots [basic drill,
    empty, empty], **WHEN** Interact is pressed within reach, **THEN** slot 2
    holds the hammer and the rack is empty; **WHEN** Interact is pressed
    again, **THEN** the hammer is back on the rack and slot 2 is empty;
    **GIVEN** the rack holding the hammer and all 3 tool slots full, **THEN**
    Interact is refused `no_room` and nothing moves; **GIVEN** a stash panel
    open beside the rack, **THEN** the rack is not offered as a `Move` target.
    *(Logic, with the Move-request double)*
42. **GIVEN** a sound hammer rack (condition 0) holding the hammer, **WHEN**
    its removal is attempted, **THEN** it is refused "Empty it first"; **WHEN**
    empty, **THEN** it is removed and refunds 3 rock and 4 stick (Building
    F4 at full condition). *(Integration with
    Building)*
43. **GIVEN** at home slot 1 holding the hammer equipped and slot 3 empty,
    **WHEN** Select Tool 3 is applied with change tick 100, **THEN** the state
    is Equipping on ticks 100 to 108 and Bare hands from tick 109, and a Use
    Tool press then sends nothing (AC 6 covers the run case). *(Logic)*
44. **GIVEN** a hammer and a basic drill carried at launch, **THEN** the
    launch prompt shows "Re-make at home: 2 rock, 4 stick" beside the hammer
    and "Re-make at home: 4 rock, 4 stick" beside the basic drill, and no "0";
    and the better drill shows its worth, not a hint. *(UI, screenshot)*
   44b. **GIVEN** a fixture `recipe.hammer` costing 3 rock, 4 stick, **THEN**
   the hammer's hint text reads "3 rock, 4 stick"; **GIVEN** a second fixture
   hammer recipe of worth 0 costing 1 rock, 2 stick, **THEN** the hint uses it
   (lowest total count); **GIVEN** two of equal count, **THEN** the lower
   recipe id. The same hint text is produced for Pack's per-tool line and the
   death screen's lost list. *(Logic)*

**Added in the second review (2026-11-29)**

45. **GIVEN** a selection change with change tick 1,200 and a drill press sent
    at tick 1,203, **WHEN** Use Tool is released at tick 1,205, **THEN** the
    host accepted the begin as `pendingBegin`, the end intent clears it, and no
    use starts at tick 1,209; **WHEN** instead a select change, a host stow
    reason or a session-state change arrives at tick 1,205, **THEN**
    `pendingBegin` is cleared the same way. *(Logic)*
46. **GIVEN** slot 1 equipped holding the hammer and Ready at home, **WHEN** the
    hammer is returned to the rack with the change applied before tick 300,
    **THEN** `readyTick` is 309, the state is Equipping on ticks 300 to 308 and
    Bare hands from 309, and `equippedSlot` is unchanged. **GIVEN** Equipping
    toward slot 2 with `readyTick` 120, **WHEN** a tool arrives in slot 2 with
    next tick 105, **THEN** `readyTick` stays 120; with next tick 115, it
    becomes 124. *(Logic, Move-request double)*
47. **GIVEN** the rack holding the hammer and tool slots [basic drill (equipped),
    empty, empty], **WHEN** Take hammer is applied with change tick 400,
    **THEN** slot 2 holds the hammer, `equippedSlot` is slot 2, and the state is
    Equipping until tick 409, then Ready. **GIVEN** the rack empty and no hammer
    carried, **THEN** no prompt shows and Interact sends nothing. **GIVEN** the
    player beyond `stash_reach_m`, **THEN** no prompt shows. **GIVEN** hammers in
    slots 2 and 3 and the rack empty, **THEN** Return moves the one in slot 2.
    **GIVEN** a hammer in an overflow slot only, **THEN** Return moves it.
    *(Logic)*
48. **GIVEN** a hammer rack holding the hammer, **WHEN** a storm resolves with
    the rack unsheltered at its start, **THEN** the rack is empty; **WHEN** the
    rack falls, **THEN** the hammer is lost with it; **WHEN** sheltered, **THEN**
    the hammer stays. **GIVEN** a sheltered stash holding a tool, **THEN** the
    tool stays. *(Integration with Storms and Building)*
49. **GIVEN** a select intent, **WHEN** the session is Saving, or Paused, or has
    no session (Not now), **THEN** it is refused as Session & Authority's R4
    table says and the client's outline returns to the host's index. *(Logic)*
50. **GIVEN** tools in slots 1 and 2 with slot 1 equipped, **WHEN** Select Tool
    2 is applied with change tick 100 and Select Tool 1 with change tick 105,
    **THEN** slot 1 is Ready at tick 114. **GIVEN** the same tool id in slots 1
    and 2, or slots 2 and 3 both empty, **THEN** a change between them takes 9
    ticks. *(Logic)*
51. **GIVEN** `tool_slots` patched to 2, **WHEN** Select Tool 3 is pressed,
    **THEN** no intent is sent and nothing changes. *(Logic)*
52. **GIVEN** a drill in use, **WHEN** a canister, the run ending and death all
    land in one tick, **THEN** exactly one "use ended" event is published, with
    reason death, and the stub owner receives no second end. *(Logic)*
53. **GIVEN** a basic drill crafted after a death into tool slot 1 (index 0)
    while the player is in Bare hands with index 0 equipped, **THEN** the drill
    is drawn after 9 ticks with no selection change; **GIVEN** a tool crafted
    into a different empty slot, **THEN** the selection does not change.
    *(Logic)*
54. **GIVEN** `equip_time_s` changed live from 0.3 to 0.5 while `readyTick` is
    set, **THEN** that `readyTick` is unchanged and the next change uses 15
    ticks at 30 Hz. *(Logic)*
55. **GIVEN** a drill in use against a tier 3 seam with the basic drill,
    **WHEN** the stub owner reports a refusal, **THEN** `useActive` stays true,
    no "use ended" is published, and the use ends only on release. *(Logic)*
56. **GIVEN** the player sprinting, and separately a stash panel open, **THEN**
    retained screenshots show the tool lowered while sprinting and hidden in
    the panel. *(Visual)*
57. **GIVEN** bare hands (equipped slot 2 empty) on a run with the hotbar
    faded, **WHEN** Use Tool is pressed, **THEN** the hotbar returns, slot 2's
    outline pulses once, no begin intent is sent, no message shows and no
    hand animation plays; **AND GIVEN** the same press at home, **THEN** the
    same single flash shows on the Home HUD hotbar. *(UI, retained
    screenshots; R5)*

R7's "skipped, not deferred, with a use in progress" cannot happen in the MVP
(arrival follows a launch or a load) and is deliberately untested.

## Open Questions

| # | Question | Owner | Target |
|---|---|---|---|
| 1 | ~~Where a crafted tool goes when the tool slots are full.~~ **Closed 2026-11-29:** Crafting sends it to the nearest stash in range, else refuses with No room before spending (Crafting, Edge Cases). | Crafting | Done |
| 2 | **Closed (2026-11-29, Crafting re-price):** Crafting now costs the better drill 4 seaglass, 3 verdite, 2 gild (re-costed again after Economy's re-review priced `per_death` costs at basic-drill yields) and prices it with Economy's F4: **0.94 runs**, inside the `per_death` band; the canister is 0.11 runs. The follow-on question, whether the at-risk readout (Economy, R9) should show the F4 price rather than worth, is **closed as no** in the second review: at risk is a worth that adds to the pack's worth, while F4's price is a design-time number in runs; one readout cannot mix the two units. Economy's matching Open Question should close the same way. | Crafting, Ore & Item Economy | Crafting and Economy revisions; `/balance-check` |
| 3 | Run Flow's launch prompt lists carried tools and "No drill" (Run Flow, R2: matching). Should "No drill" also say what it means in creature terms ("No drill: no way to stun")? | Run Flow; ux-designer | `/ux-design` for the launch prompt |
| 4 | ~~The systems index's Depends On lists only Game Data & Tuning and Ore & Item Economy.~~ **Closed 2026-11-29:** it now lists Session & Authority, Input and Save & Load too. | `/map-systems` (producer) | Done |
| 5 | ~~Player Controller should confirm the sprinting flag is readable for R9.~~ **Closed 2026-11-29:** Player Controller publishes the sprinting flag every tick (its R4 step 12); R9's host-source table uses it. | Player Controller | Done |
| 6 | ~~Mining F1's `t_piece` range against the 0.3 power floor.~~ **Closed 2026-11-29:** Mining F1 now states 0.08 to 67 s and the registry's `piece_time` output range is [0.08, 67]. | Mining | Done |
| 7 | Gear for Tier 1a: fields, slots, a suit's oxygen, pack size upgrades (Pack, Open Questions 3). | Designer | Tier 1a planning |
| 8 | The better drill is near-dominant to carry once owned (Edge Cases). Should it be louder (more noise per second), making speed a noise trade, so the basic drill is the quiet choice near creatures? Out of the MVP unless the first playtest finds owners leave it home on under 1 launch in 10. **Decided 2026-11-30 by the designer: no; the better drill is not louder (Mining R3, Perception R1).** | Perception, Mining; designer | Done |
| 9 | ~~Who handles a creature in the drill's ray.~~ **Closed 2026-11-29:** Mining sends contact time to Creature AI (Mining, R3); this system adds nothing (R8). | Mining, Creature AI | Done |
| 10 | Removing a built piece must not need the hammer (Home Valley, Open Questions 5); the hammer's verb stays `repair`. Building R6 matches (removal needs no hammer). | Building | Done in Building; kept for the record |
| 11 | **Designer questions raised by the review (scope, not applied):** (a) R7's automatic drill equip on arrival removes the fantasy's "press 2" moment: keep it, or leave the player's selection? (b) A hammer rack at home (one bench-side slot), so leaving the hammer behind is not a chore at every launch (the creative director recommends it). (c) A number key on an empty slot unequips the drill (0.3 s, then 0.3 s back): keep it, or make an empty-slot key a no-op on a run? (d) `equip_time_s` 0.15 so that a swap plus a stun beats a wind-up, or keep 0.3 with the tell as the cue (F4)? (e) The hammer and basic drill have worth 0, so the at-risk readout and the death screen do not show the minutes it takes to re-make them; show a time instead? **Decided 2026-11-29 by the designer: (a) keep the automatic drill equip on arrival (R7); (b) yes, a hammer rack, `piece.rack.hammer` (R13; Building R3); (c) keep: a number key on an empty slot unequips (R5); (d) `equip_time_s` stays 0.3; (e) the hammer and basic drill show "Re-make at home: 2 rock, 4 stick" style hints from their Crafting costs where worth would read 0 (R11).** | Designer | Done |
| 12 | Later tiers: the hammer rack (R13) takes the hammer off runs, so the Tier 3 slot question is a spare drill against a weapon, not hammer plus drill plus weapon. Both weapons are priced through Economy's F4 (the blade, re-costed by Crafting to 4 verdite, 4 seaglass, 2 gild, prices at 0.89 runs; the club is 0). The blade is teal-main (amber share 28%) despite its name, and amber has no `per_death` sink: make it amber-main (for example 4 gild, 4 ochre, 2 verdite) and re-check its F4 price, or rename it. Decide whether `tool_slots` 3 holds at Tier 3 (it needs more Select actions in Input). | Melee Combat & Bosses, Ore & Item Economy | Tier 3 planning |
| 13 | ~~Crafting tags `recipe.hammer` as `one_off`.~~ **Closed 2026-11-29:** Crafting now tags it `per_death`. The hammer is worth 0, so this changes no surplus number; it makes the CI `recurrence` value honest. | Crafting | Done |
| 14 | **Raised in the second review, scope, not applied:** (a) the death screen shows "Spare at home" instead of a re-make hint when an identical tool is in a home container (the creative director recommends deferring past Milestone A); (b) a bare-hands Use Tool press flashes the hotbar so it is not silent (recommended: the hotbar flash only, no new gesture); (c) re-make hints for every tool, the better drill included, instead of its worth (recommended: keep decision 29 as decided). **Decided 2026-11-29 by the designer: (a) deferred past Milestone A; (b) yes, the hotbar flash only, no animation (R5, AC 57; Run HUD and Home HUD & Panels); (c) re-make hints stay on the hammer and basic drill only (decision 29).** | Designer | Done ((a) reopens after Milestone A) |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

Taken under the designer's standing approval, each the recommended option, each
logged. The designer reviews them at the first playable.

1. Player Fantasy: "The right tool in my hand", with "Everything I carry can be
   lost" as the decision it creates.
2. Three MVP tools (hammer, basic drill, better drill) with the prototype's
   drill powers 1 and 2.
3. Three tool slots, Economy's provisional value, keys 1 to 3.
4. An empty equipped slot is bare hands; Cycle Tool skips empty slots, number
   keys do not.
5. Equipping takes 0.3 s, shorter than the burrower's wind-up.
6. The best drill is equipped automatically on arriving on a run; the hammer on
   arriving home.
7. The equipped slot is not saved, so the save format gains no field.
8. The hammer may go on a run and is listed at launch; launching with no drill
   is allowed and shown.
9. Tools cannot be used while sprinting.
10. No durability: death is the only tool sink (Economy, R5).
11. Gear is a reserved kind with no MVP definitions.
12. The drill ladder check (F2) warns and never refuses.
13. Drilling time stays Mining's formula; this doc owns tier, power and the
    gate.

### Decisions taken in the first design review (2026-11-29, autonomous mode)

Taken under the same standing approval, each the reviewers' recommended
option; the review log has the findings behind them.

14. The host owns the equipped index and the equip timer; selection is a
    select intent (R5). The begin intent carries no tool data and no ray (R8).
15. The held-tool state is derived from independent fields (States); a stow
    never shortens an equip, and death is a stow reason.
16. Where the verb has nothing to act on, no request is sent and the empty
    swing plays locally (R8.1), matching Session & Authority's Wrong place.
17. Tools & Gear owns a re-press flag (R9) because Input's latch does not
    cover sprint or a canister; a selection change during a use also sets it.
18. Every change of slot costs the full `equip_ticks`, including reversals and
    same-id slots; pressing the slot already heading in does nothing.
19. Automatic equips on arrival and load are instant.
20. `equip_time_s` max 0.5 and a swap check (F4); the promise is restated as
    "a swap alone beats a wind-up", not "never a death sentence".
21. `tool_slots` max 3 until Input has more Select actions.
22. "A tool never fights" became "a tool never kills": the drill's stun is
    Mining's and Creature AI's.
23. `equip_ticks` is computed once with a 0.0001 tolerance (F3).
24. R7's arrival equip breaks `drill_tier` ties by `drill_power`.

### Decisions by the designer (2026-11-29)

25. The automatic drill equip on arriving on a run stays (R7).
26. **A hammer rack** at home, `piece.rack.hammer`, holding one hammer; Interact
    takes or returns it (R13).
27. A number key on an empty slot unequips (R5).
28. `equip_time_s` stays 0.3.
29. **Re-make hints** for the hammer and basic drill where worth would read 0
    (R11).

### Decisions taken in the second design review (2026-11-29, autonomous mode)

Taken under the designer's standing approval, each the reviewers' or the
creative director's recommended option; the review log has the findings.

30. A begin intent made before `ready_tick` is accepted at once and waits on
    the host as `pendingBegin`; an end intent, a select change, a host stow or
    a session-state change clears it (R6).
31. `change_tick` is the first tick after Session & Authority's drain that
    applies the change (R6, F3).
32. The re-press flag lives on the client; the host publishes one "use ended"
    event per use, and ending is idempotent with a fixed reason priority (R8.5,
    R9).
33. Stow reasons are split by who can see them: the host acts on sprinting, a
    canister, Frozen and death; a panel and Build mode are enforced by Input on
    the client (R9).
34. A tool arriving in or leaving the equipped slot without a selection sets
    `ready_tick` = max(current, next tick + `equip_ticks`) (R6).
35. R7's home rule ends at slot 0 (empty), not an unnamed bare hands.
36. `repair` is a single press: no `useActive`, no end intent (R8).
37. A fixed per-tick order: flags, host stow, promotion, the owner's step
    (R8.6).
38. **Take hammer equips the hammer** (R13; designer question 1 of the second
    review, the recommended option taken, so R7 gains one exception).
39. The rack's "hammer only" rule is held by the route (no panel offers it as
    a target), not by an id filter Economy does not have (R13).
40. F4 compares the swap in ticks and counts only attacks that define a
    `windup_s`.
41. Re-make hints take the cheapest recipe by worth, then total count, then id,
    and cover every worth-0 tool a recipe makes (R11).

### Decisions by the designer (2026-11-29, round 2)

42. **"Spare at home" on the death screen is deferred** past Milestone A
    (Open Questions 14a).
43. **A bare-hands Use Tool press flashes the hotbar's equipped slot once**:
    a flash only, no animation, no message (R5; Open Questions 14b).
44. **Re-make hints stay on the hammer and basic drill only** (R11; Open
    Questions 14c; decision 29 kept).

### Decisions by the designer (2026-11-30, Milestone B reviews)

45. **The better drill is not louder** than the basic drill (Mining's
    decision; Open Questions 8).

### Decisions by the designer (2026-11-30, cross-GDD review)

46. Decided 2026-11-30 by the designer: **the player is told the rack's
    hammer is at risk** as for a stash: Storms' preview and the launch
    warning name it (R13; cross-GDD review C3, option a). Storms still clears
    an unsheltered rack.
