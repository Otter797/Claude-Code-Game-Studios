# Crafting

> **Status**: Approved (narrow lean re-review, 2026-11-29)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-30 (gate-concern fixes, cross-GDD review r2: C12: Home Valley row Soft; Oxygen, Player Controller, Gathering upstream (Soft); dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-29 (design-review revisions: known-recipe rule, re-priced better drill, canister and blade, `made` by simulation, output target and refusal order, batch limits, F2 against Home Valley's summed rebuild set, F3 integer test, hammer `per_death`, acceptance criteria; earlier the same day, later-tier additions requested by Farming, Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 5 (Home is the scoreboard), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 1 is served by rules: run ore becomes the better drill that opens tier 3 and the canisters that stretch a run (R1), with recipes appearing as their ore is first held (R3). Pillar 3 by the better drill priced to sting when lost (0.94 runs after the 2026-11-29 re-costs, R1) while the hammer and basic drill stay valley-made and always known, so a loss never ends a save (R3, R7, F2). Pillar 5 by crafting only at a placed workbench with the result shown on the bench (R2, Visual/Audio). Pillar 4's link rule is kept by the amber share in teal recipes (F3). No anti-pillar crossed: crafting is instant (no waiting), nothing is sold or granted.

## Summary

Crafting turns materials into the things the player carries: at a workbench
they build, they make the hammer and the basic drill from rocks and sticks,
the better drill and oxygen canisters from teal ore with an amber share, and
refine a higher-tier ore down into three of the tier below. A craft is instant
and all or nothing, pays from the pack and nearby stashes, and the made thing
appears on the bench. A recipe becomes known the first time the player holds
any ore it needs.

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Ore & Item Economy, Building, Stash, Tools & Gear, Pack, Save & Load`

## Overview

Crafting is the workbench's verb. The player builds a workbench (Building,
`piece.workbench.stick`), presses E at it, and the **workbench panel** lists the
recipes they know, each with its inputs as "have / need". Pressing Craft runs
one `Exchange` (Ore & Item Economy, R6): the whole cost is taken from the pack
and then from stashes within 12 m, and the output is placed in the tool slots,
the pack, or a nearby stash, in one step, or nothing happens at all. The MVP
has eight recipes: the **hammer** and **basic drill** from valley materials
(always known, so a player who lost everything can always start again), the
**better drill** and the **oxygen canister** from run ore, and four
**refine-down** recipes that turn one ore of tier 2 or 3 into three of the tier
below (Economy, R2).

Crafting owns the `recipe` definitions (Game Data & Tuning, R2), which
recipes are known (saved in the `recipes` part: Save & Load, R2), the panel's
rules, where an output goes, and its share of the rebuild path (concept:
"Gathering and Crafting (the rebuild path and its time)"). Costs follow
Economy's rules: teal is the main family of tools and canisters with an amber
share (Economy, R2 and R10), and every recipe carries a `recurrence`.

Without Crafting, run ore would have nothing to become but walls; there would
be no better drill to open tier 3, no canister to stretch a run, and no way to
re-make a lost drill.

## Player Fantasy

**Framing: both.** The player crafts directly; underneath sit recipe data,
costs and the known-recipes list.

**Creative-director lens applied** (`lens-creative-director.md`, in-session):

1. **"Teal into reach."** *Moment:* back from a run with six seaglass and
   three verdite, the player stands at the bench, sees the better drill's "have
   / need" turn complete, presses Craft, and the drill appears on the bench,
   teal-trimmed; next run, the sunstone seam gives. *Pillar 1: "Home is part
   of this: farming and crafting feed the haul."* Asks of the design: a clear
   have / need, an instant craft, a visible result.
2. **"Start again from sticks."** *Moment:* after a death, bare-handed, the
   player gathers a few sticks and rocks, and the bench makes a basic drill in
   one press. *Pillar 3: "It looks friendly and colourful; it plays
   seriously."* Asks of the design: valley recipes always known and cheap.
3. **"A workshop I built."** *Moment:* the bench stands in the hall the player
   built, tools on it. *Pillar 5: "this pillar picks the workshop".* Asks of
   the design: crafting happens at a placed piece, never from a menu.

**Chosen: 1, "Teal into reach", with 2 as its floor** (logged). The better
drill is the run's progression (Tools & Gear) and this is where it is made;
the always-known valley recipes are the promise that a loss never ends a
save. Framing 3 holds as a rule (crafting needs a workbench in reach).

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session; Section 6
row *Progression*: game-designer primary, systems-designer and
economy-designer supporting, matching the systems index's assignment).

- **game-designer.** Eight recipes is enough: the choice is spend teal on the
  better drill now, or on canisters for longer runs. Craft must be instant (no
  waiting: anti-pillar "NOT timers that force a run"). Warns: hiding recipes
  behind unlocks the player cannot see confuses; unlock by holding the ore,
  which is visible and natural.
- **systems-designer.** One `Exchange` per craft, all or nothing, with the
  output target chosen before the call so room is checked after the cost
  (Economy, R6). Batch crafting as repeated exchanges in one request, stopping
  at the first refusal. Warns: the known-recipes list must not block the
  rebuild path.
- **economy-designer.** Price the better drill inside Economy's "lost drill"
  band (0.5 to 1.0 runs) and the canister inside 0.15 runs, by Economy's F4
  (the larger of the worth price and the yield price); keep an amber
  share of at least a fifth in both so amber stays spent after the home is
  built (Economy, R10). Refine-down exactly at R2's rate. Warns: replacement
  worth of the better drill shows in at risk (Economy, R9); it should sting.

**Tensions put to the decision** (autonomous: recommended taken, logged):
(a) crafting is instant (chosen) or takes time; (b) recipes are known when
any of their ore is first held (chosen at design review 2026-11-29; first
written as "when all of it has been held") or all known from the start; (c) when the
tool slots or pack are full the output goes to the nearest stash in range
(chosen) or the craft is refused; (d) one workbench type crafts everything in
the MVP (chosen) or the better drill needs a teal workbench.

**R1. Recipes in the MVP.** Each is a `recipe` definition owned here: `cost`
(id and count pairs), `out_id`, `out_n`, `station` (the workbench piece type),
`recurrence` (Economy, R10) and `known_from`
(R3: `start` when the cost names no ore, else `ore`; derived from the cost
and checked by the Crafting CI test, never set by hand against it).

| Id | Cost | Output | Recurrence | Worth in / replacement worth | Price (runs, Economy F4: max of worth price and yield price) |
|---|---|---|---|---|---|
| `recipe.hammer` | 2 rock, 4 stick | 1 `tool.hammer` | `per_death` | 0 | 0 |
| `recipe.drill.basic` | 4 rock, 4 stick | 1 `tool.drill.basic` | `per_death` | 0 | 0 |
| `recipe.drill.better` | 4 seaglass, 3 verdite, 2 gild | 1 `tool.drill.better` | `per_death` | 40 + 105 + 70 = 215 | max(215 / 435.4 = 0.494, teal `N_1` 13 / 13.83 = 0.940 at basic-drill yields) = **0.94** (band 0.5 to 1.0) |
| `recipe.canister.oxygen` | 2 seaglass, 1 ochre | 1 `item.canister.oxygen` | `per_run` | 20 + 10 = 30 | max(30 / 435.4 = 0.069, teal `N_1` 2 / 18.03 = 0.111) = **0.11** (band ≤ 0.15) |
| `recipe.refine.gild` | 1 gild | 3 ochre | `one_off` | 35 → 30 | conversion |
| `recipe.refine.sunstone` | 1 sunstone | 3 gild | `one_off` | 120 → 105 | conversion |
| `recipe.refine.verdite` | 1 verdite | 3 seaglass | `one_off` | 35 → 30 | conversion |
| `recipe.refine.tidestone` | 1 tidestone | 3 verdite | `one_off` | 120 → 105 | conversion |

(Ore ids are `ore.*`, materials `material.*`: Economy, R2 and R11. 435.4 is
Economy's `H_attempt` (`H` 622 × `success_rate` 0.7) and 18.03 its teal
tier-1 supply `S_1`, both from Economy F4, which owns the price; the column
restates F4's output and is re-read from it, not kept here.) **Re-priced at
design review (2026-11-29):** the first costs (better drill 8 seaglass, 5
verdite, 2 gild; canister 4 seaglass, 1 ochre) were priced by worth alone
against 420 and came out at 1.28 and 0.22 runs under F4's yield price, above
both bands. **Re-costed again (2026-11-29, Economy re-review):** Economy F4
prices `per_death` costs at basic-drill yields (teal tier-1 supply 13.83, not
18.03), where 6 seaglass, 3 verdite and 2 gild came to 1.085 runs, above the
band; 4 seaglass, 3 verdite and 2 gild prices at 0.94 runs (Economy F4's
suggested re-cost). It
needs no ore that only the better drill can mine (Economy's first-drill rule,
CI check 4): seaglass, verdite and gild all have `drill_tier` 1. Its amber
share is 70 / 215 = 32.6%, the canister's 10 / 30 = 33.3% (F3); both are
teal-main as Economy R2 asks of tools and canisters. The hammer is
`per_death` because every carried tool is lost on death (Tools & Gear, R10).
Refine-down recipes carry `one_off` only because every cost needs a tag;
Economy excludes them from F4 and from coverage by a rule derived from the
recipe (Economy, R10). All costs are provisional until `/balance-check`.

**R2. The workbench.** Every MVP recipe's `station` is `piece.workbench.stick`.
Interact (E) on a workbench within `bench_reach_m` (2.5 m) opens the
**workbench panel** (Input: Panel context). A craft is accepted only while
that panel is open, so crafting always happens at a placed piece (Pillar 5).
No workbench, no crafting: the first workbench is built with rocks and sticks
(Building, R3).

**R3. Known recipes.** A recipe becomes *known* the first time **any** ore in
its cost enters one of the player's containers (pack, tool slots or any
stash). Recipes with no ore in their cost (`known_from: start`: the hammer
and the basic drill) are known from a new game. Whenever an ore enters a
player's container (any `Add` or `Move` that the ledger records: Economy,
R6 and R7), Crafting adds every not-yet-known recipe whose cost names that
ore to the `recipes` part (Save & Load, R2) in the same step. The check needs
no history: it looks only at the ore arriving and the saved known list, so
nothing new is saved. Known recipes are never forgotten, not on death and not
when the ore is gone. The panel lists known recipes only. A known recipe's
inputs the player does not have show by name with "0 / n", so the first
seaglass ever brought home puts the better drill on the bench as a goal,
with its verdite and gild still to find (Player Fantasy 1). **Changed at
design review (2026-11-29):** the first rule ("known when every ore in its
cost has at some time been held") needed a saved history of held ores that
no part of the save keeps; this rule replaces it and closes Open Questions 4.

**R4. Crafting.** The panel's **Craft** (Click or Confirm on the chosen recipe)
sends `Craft(recipeId, benchId, count = 1)`. The host checks, once per
request and in order:

1. **Session.** Home actions only At Home (Session & Authority).
2. **Known and at its station.** An unknown recipe, a bench of the wrong
   type, or `count` above 1 on a recipe whose output is a tool (below):
   **Malformed**. The bench farther than `bench_reach_m` from the player:
   **Too far**. The panel does not close when the player walks away from the
   bench (it closes only as States says), so Too far is what a craft from
   out of reach gets.

Then, for each craft of the request (one, or up to `count`):

3. **Inputs.** Every input of the cost counted over the sources: the
   player's pack first, then every stash within `craft_stash_range_m` (12 m,
   the same as Building's) of the bench, nearest first (ties by piece id).
   The first input short: **Not enough [item]**. Inputs are checked before
   room, the same order as Economy's `Exchange` (R6: `not_enough` before
   `no_room`).
4. **Target.** Choose where the output goes (R5), with the containers as they
   would be after this craft's cost is taken. None with room: **No room**.
5. **Exchange.** `Exchange(cost, sources, out_id, out_n, target)` (Economy,
   R6). Its own refusals (**Can't go there**, or one of the above if the
   state changed) are passed through; nothing is taken on any refusal.

On success the cost goes to the Crafting sink and the output comes from the
Crafting faucet (Economy, R10). Crafting is **instant**: there is no craft
timer (anti-pillar: no waiting). A short presentation plays (the item appears
on the bench, then goes where it was placed: Visual/Audio). The whole request
is one step and **one save point** (ADR-0003, Decision 9), taken after its
last craft: a request that made any craft is saved with every craft it made,
and a crash before that save restores the state before the request.

**Craft several** (Quick Move, F, on a recipe) sends `count` =
`craft_batch_max` (10). It is offered only for recipes whose output is an ore
or an item (refine-down, canisters), never for a tool, so one press cannot
make ten drills. Crafting runs steps 3 to 5 up to `count` times in the same
request, stopping at the first refusal, and reports how many were made
("Made 4") followed by the refusal that stopped it, if any. Refine-down
recipes are where this matters.

**R5. Where the output goes.** Before each exchange Crafting picks the first
of these that has room for the **whole** output *after* this craft's cost is
taken (Economy, F3 applied to the containers as they would be). The output is
never split between containers (Economy's `Exchange` places it in one
target).

1. A **tool**: the crafter's tool slots (Tools & Gear, R4). A
   **refine-down** output: the container that pays this craft's input (the
   pack, or the stash it is drawn from: R4's source order). Any other
   **item or ore**: the crafter's pack.
2. Otherwise, for a refine-down output whose input came from a stash: the
   crafter's pack.
3. Otherwise the stashes within `craft_stash_range_m` of the bench that
   accept the kind, nearest first (ties by piece id): the first with room
   for the whole output.
4. Otherwise none: refused **No room** before anything is spent (answers
   Tools & Gear, Open Questions 1). A crafted thing is never destroyed or
   dropped.

**R6. Refining.** Refine-down recipes are exactly Economy's R2 rule: one ore of
tier `t` gives `floor(worth(t) / worth(t − 1))` ore of tier `t − 1` of the same
family (3 with MVP worths); there is no refine-up and no refine across
families, so worth never rises, and value can never cross from amber to teal
or back (a refine-across recipe would break this rule and is a CI failure,
F3's companion check below). Each step loses 35 → 30 (14.3%) at tier 2 and
120 → 105 (12.5%) at tier 3; two steps lose 120 → 90 (25%). Their output goes
back to the container that pays the input, else the pack, else a stash in
range (R5): refining a stack of ten sunstone in a stash into thirty gild is
therefore done straight into that stash, and the pack stays free for the
run. Refining counts towards no coverage and is not priced by F4 (Economy,
R10).

**R7. The rebuild path.** The hammer and basic drill cost only rocks and
sticks and are known from the start (R3), so from nothing the player can
always reach them once a workbench stands (Building, F6). If a storm has
also taken the workbench, the floor is gather, build a stick workbench (4
rock, 6 stick: Building), then craft: still valley materials only, inside
Home Valley's rebuild set (its F3 and F4). Crafting's share of that rebuild
set is F2.

**R8. What Crafting cannot do.** It never makes pieces (Building places
pieces from their own costs), never makes ore from materials, never repairs
(Building, R10), never runs on a run (there is no workbench there), and never
crafts from another player's pack (Economy, R4: who may touch which
container).


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **A second station (Alpha; Farming R8).** R2's "every MVP recipe's station
  is the stick workbench" holds for the MVP; from Alpha a recipe's `station` may
  also be `piece.cookfire.stick`, with the same reach, sources and output rules
  (R2, R4, R5).
- **New recipes.**

  | Id | Cost | Output | Recurrence | Station | Tier |
  |---|---|---|---|---|---|
  | `recipe.meal.stew` | 4 rootbulb | 1 `item.meal.stew` | `per_run` | Cookfire | Alpha |
  | `recipe.meal.broth` | 3 glowcap, 2 rootbulb | 1 `item.meal.broth` | `per_run` | Cookfire | Alpha |
  | `recipe.club` | 3 rock, 6 stick | 1 `tool.club` | `per_death` | Workbench | Tier 3 |
  | `recipe.blade.teal` | 4 verdite, 4 seaglass, 2 gild | 1 `tool.blade.teal` | `per_death` | Workbench | Tier 3 |
  | `recipe.refine.alloy` / `.circuit` | 1 good | 3 ochre / 3 seaglass | `one_off` | Workbench | Tier 2b |
  | `recipe.refine.core.sun` / `.tide` | 1 core | 3 gild / 3 verdite | `one_off` | Workbench | Tier 2b |

  The meals and the club have no ore in their cost, so R3 makes them known from
  the start; the blade is known once any of verdite, seaglass or gild has been
  held. **The blade was re-costed at design review (2026-11-29):** as first
  written (6 gild, 4 ochre, 2 verdite) it was amber-main (250 of 320), which
  fails F3's teal-main half and Economy R2 (a tool's main family is teal), and
  priced at 1.22 runs under F4. Re-costed it is worth 140 + 40 + 70 = 250,
  teal-main with an amber share of 70 / 250 = 28%, and priced at max(250 /
  435.4 = 0.574, teal `N_1` 16 / 18.03 = 0.887) = **0.89 runs** at `better`
  yields. **Open (narrow re-review, 2026-11-29):** Economy F4 now prices every
  `per_death` cost at `basic` yields, where the blade reads 16 / 13.83 =
  **1.157 runs**, above the 0.5 to 1.0 band (a balance flag, not a CI failure);
  re-cost or accept at Tier 3 planning (Open Questions 9). It is now
  `tool.blade.teal` (Melee Combat & Bosses owns the look). The refine recipes follow R6 (worth never rises);
  a good or core used as a refine input is valued at its catalog `worth`
  (Economy, R2), and the CI check that output worth does not exceed input
  worth applies to them like any refine.

### States and Transitions

**A recipe for a profile:**

| State | Meaning | Transition |
|---|---|---|
| **Unknown** | No ore in its cost has entered a container since R3's rule applied | → Known when **any** ore in its cost first enters a container (R3) |
| **Known** | Listed in the panel; saved in `recipes` | Never leaves |

**The workbench panel:**

| From | To | Trigger |
|---|---|---|
| Closed | Open | Interact on a workbench in reach, At Home |
| Open | Open (crafted) | `Craft` accepted: the have / need numbers refresh; the item shows on the bench |
| Open | Closed | Interact, Back; session Frozen; the bench's piece falls in a storm ("The workbench was destroyed in the storm"). Walking out of reach does not close it (R4: Too far) |

Within the panel a recipe is shown as **Ready** (one craft would succeed:
steps 3 and 4 of R4 pass for a single craft against the current containers),
**Missing** (an input short: its "have" number in plain grey with "need"
beside it; an input never held reads "0 / n") or **No room** (inputs covered,
no target with room for the whole output after the cost).

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Ore & Item Economy (4) | Both | `Exchange`, room (F3), refusal names, faucet and sink rows, ledger rows that trigger R3; coverage and recipe CI rules (R13); pacing report (F4) | Economy |
| Building (11) | In | Workbench pieces (type, position); falls in storms | Building |
| Stash (12) | In | Stashes as cost sources and output targets in range | Stash (containers), Crafting (which) |
| Pack (8) | Both | Cost source; target for items and ore | Pack |
| Tools & Gear (9) | Out | Tools into the tool slots | Tools & Gear |
| Oxygen (19) | Out | Canisters in the pack | Oxygen (what a canister does) |
| Home Valley (5) | Out | F2 for its F3 and F4 rebuild checks | Home Valley |
| Save & Load (7) | Both | The `recipes` part (known recipe ids) | Crafting |
| Game Data & Tuning (1) | In | `recipe` definitions, `tuning.crafting` | GDT (format), Crafting (values) |
| Session & Authority (2) | In | Request path, home-action gate, save points | Session & Authority |
| Input (3) | In | Interact, Click, Confirm, Quick Move, Back; Panel context | Input |
| Player Controller (6) | In | View ray, position | Player Controller |
| Home HUD & Panels (15) | Out | Panel data | Home HUD owns the look |
| Visual Feedback & Lighting (25), Audio (26) | Out | Craft events | Presentation |

## Formulas

**Systems-designer and economy-designer lenses applied**
(`lens-systems-designer.md`, in-session): every variable at its minimum,
maximum and 0; prices checked against Economy's bands (R1's table). One loop:
better drill → tier 3 ore → refine → more teal → canisters and spare drills;
it is damped by refining's 12.5 to 14.3% loss per step and by death taking
the drill. No recipe's output is worth more than its input (refine) and none
makes ore from materials, so no loop creates worth. Crafting adds no growing
sink: Economy's surplus example (its F4) shows both families piling up once
the home is built (about 186 amber and 102 teal worth per attempted run with
the first canister and drill costs), the accepted MVP ceiling (Economy, R10);
the re-priced canister drains less teal, and how many canisters a run uses
(`uses_k`) is Oxygen's to publish. Price in runs and replacement worth are
Economy's F4 and R9 and are not restated.

### F1. How many a craft can make

**Revised at design review (2026-11-29).** The first closed form pooled the
room of every target and had no floor, but an output is never split (R5) and
room changes after each craft's cost is taken (an ore taken from the pack
frees a slot; one taken from a stash slot of ten usually does not). `made` is
therefore defined by simulation, and the closed form is kept only as an upper
bound.

The `craft_count` formula is defined as:

`made = the number of times R4 steps 3 to 5 succeed in a row, starting from the current containers and stopping at the first refusal or at count`, with the bound `made ≤ min(count, min over (id, c) in cost of floor(have(id) / c))`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| have(id) | int, `count` | 0 and up | calculated (pack plus stashes in range, overflow counted: Economy) | Units of an input available when the request arrives |
| c | int, `count` | 1 to 999 | data file (recipe cost) | Units of that input per craft |
| out_n | int, `count` | 1 to 999 | data file (recipe) | Output per craft, placed whole in one target (R5) |
| count | int, `count` | 1, or `craft_batch_max` (1 to 50) for an ore or item output | calculated (Craft or Craft several) | Crafts asked for |
| made | int, `count` | 0 to `count` | calculated (simulation above) | Crafts made |

**Output Range:** 0 (refused with the first failing reason) to `count`, at
most `craft_batch_max`'s maximum of 50 (10 with MVP values). The input bound
is reached only when room never runs out first.
**Boundaries:** `c` and `out_n` are never 0 (Crafting CI test, Edge Cases),
so the bound never divides by 0. `have` 0 for any input gives 0 (Not enough).
**Example:** a stash in range holds 10 gild in one slot and has 3 empty
slots; the pack has 6 empty slots. Craft several on `recipe.refine.gild`:
each craft's input comes from the stash, so its 3 ochre go back to that stash
(R5, 1); the stash's three empty slots take 10 ochre each, so **made = 10**,
30 ochre in the stash and the pack untouched. With only **1** empty stash
slot: crafts 1 to 3 fill it to 9 ochre; craft 4 cannot fit 3 in the stash (1
room), so it goes to the pack (R5, 2: 3 slots); craft 5 the same (pack full);
craft 6 has no target: **made = 5**, "Made 5", then No room, with 5 gild
left in the stash.

### F2. Crafting's share of the rebuild set (design check)

The `rebuild_crafting_need` formula is defined as:

`need(m) = cost(recipe.hammer, m) + cost(recipe.drill.basic, m)`

The tools are not hardcoded: Home Valley's `set.rebuild` record (Game Data &
Tuning kind `set`; Home Valley F3, decided 2026-11-29) lists `tool.hammer`
and `tool.drill.basic`, and validation costs each through the recipe that
makes it.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| cost(r, m) | int, `count` | 0 to 999 | data file (recipe) | Units of m in recipe r |
| need(m) | int, `count` | 0 and up | calculated | Crafting's part of Home Valley's F3 rebuild need |

**Output Range:** with MVP values **rock 6, stick 8**. Home Valley's F3 sums
these with Building's F6 terms (reference shelter 14 rock, 33 stick;
workbench 4, 6; stick stash 4, 8, in the set since 2026-11-29) straight from
the catalog, giving the flattened-home rebuild set **rock 28, stick 55**; its
F3 passes (rock 35 ≤ 72, stick 69 ≤ 120 at `rebuild_margin` 1.25) and its F4
gathering time is about **143 s**, under 300 s.
Those results are Home Valley's and are re-read from it, not kept here.
**Revised at design review (2026-11-29):** this section used to claim rock
12, stick 22 and about 53 s from Building's old F6 (a workbench plus one
repair); Building and Home Valley have since re-based the rebuild on a
flattened home.
**Boundaries:** if either recipe gains an ore, F2 stops being valley-only and
the Crafting CI test fails the build (Edge Cases: the rebuild recipes must
cost valley materials only).
**Example:** see Output Range.

### F3. Amber share of a recurring recipe

The `recipe_amber_share` formula is defined as:

`share = W_amber / W_total`, with `W_f = Σ over ore ids of family f in the cost of count × worth` and `W_total = W_amber + W_teal`; the recipe passes if `W_teal > W_amber` and, in integers as Economy R10 tests it, `100 × W_amber ≥ round(100 × min_amber_share) × W_total`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| W_amber, W_teal | int, credits | 0 and up | calculated (recipe cost and ore worth) | Worth of each family in the cost |
| min_amber_share | float, share | 0 to 0.5 | data file (`tuning.crafting`) | Least amber share in a tool or canister recipe (0.2, Economy's "a fifth") |
| share | float, share | 0 to 1 | calculated | Amber's share |

**Output Range:** better drill 70 / 215 = **0.326** (7,000 ≥ 4,300), canister
10 / 30 = **0.333** (1,000 ≥ 600), Tier 3 blade 70 / 250 = **0.28** (7,000 ≥
5,000); all pass. **The Crafting CI test fails the build** for any `per_run`
or `per_death` recipe that holds ore (a cost id whose kind is ore) and fails
this check. Recipes with no ore (the hammer, the basic drill, the club, the
meals) and refine-down recipes are not checked; a recurring recipe whose ore
gives `W_total` = 0 cannot occur (every ore has a family and a worth of at
least 10: Economy, R2) and fails the CI test as malformed if it ever does.
**Boundaries:** a cost of teal only gives share 0 and fails; a cost where
amber outweighs teal, or ties it, fails the teal-main half (Economy R10 fails
a tie too). The integer form keeps the canister's or any share exactly on
the threshold from failing by floating-point error.
**Companion check (refine recipes).** The same CI test fails a refine-down
recipe whose input is an ore of another family than its output, or whose output worth
(`out_n` × worth) exceeds its input worth (R6).
**Example:** a designer cuts the better drill's gild to 1: 35 / 180 = 0.194
(3,500 < 3,600), fails.

## Edge Cases

**Systems-designer lens applied** to Sections C and D as written; every case
found is included.

**Crafting**

- **If the inputs are split across the pack and two stashes**: `Exchange`
  draws each id from the pack first, then stashes nearest first; all or
  nothing (R4).
- **If a stash in range is unsheltered**: it still pays; shelter matters only
  when a storm resolves.
- **If the tool slots are full when a drill is crafted**: the drill goes to the
  nearest stash in range; with none, No room before anything is spent (R5).
- **If Craft several runs out part-way**: it stops at the first refusal and
  reports "Made n" and that refusal; what was made stays made, and the one
  save point after the request holds all n (R4).
- **If both an input is short and there is no room**: Not enough [item] (R4
  checks inputs first, as Economy does).
- **If the player walks out of reach with the panel open**: the panel stays
  open; a craft is refused Too far until the player steps back (R4).
- **If a Craft several request arrives for a tool recipe** (a modified
  client): Malformed; nothing is made (R4).
- **If two players craft from the same stash in one tick** (co-op later):
  arrival order; the second is checked against the changed stash.
- **If a waited write is pending**: Saving (Session & Authority); try again.
- **If the workbench falls in a storm while its panel is open**: the panel
  closes with "The workbench was destroyed in the storm".
- **If the player crafts a canister while carrying 2** (Oxygen's carry limit,
  provisional 2): the canister goes to the pack if a slot has room (stack 2:
  Economy, R11) or a stash; how many may be taken on a run is Oxygen's rule.

**Known recipes**

- **If the first teal ore enters the pack on a run**: the ledger row comes
  from Mining's faucet; every recipe naming it (the better drill, the canister
  for seaglass) is added in the same step, so it shows at the bench on return,
  marked "New", with any input not yet held reading "0 / n".
- **If a death loses the only seaglass ever held**: the recipe stays known (R3).
- **If a patch adds a recipe whose ores the player already holds or held**:
  at load it becomes known if any of its ores is in a container now; ore held
  in the past but not now does not count, because past holdings are not
  saved, so the recipe shows the next time one of its ores enters a container.
- **If the player has died and a storm has taken the workbench**: the
  hammer and basic drill are still known; the player gathers, builds a stick
  workbench and crafts (R7).
- **If a save names a recipe id the catalog no longer knows**: Save & Load
  removes it (its R5).

**Data**

- **If a recipe has `out_n` 0, a cost count of 0, or the same id twice in its
  cost**: the Crafting CI test fails the build (Economy leaves these to the
  owner: its R13).
- **If the hammer's or basic drill's recipe gains an ore**: the Crafting CI
  test fails: the rebuild recipes must cost valley materials only (R7, F2).
- **If a recipe's station is not a workbench piece type**: Game Data &
  Tuning's reference check fails it (GDT, R9).
- **If a recipe's `known_from` disagrees with its cost** (`start` with an ore
  in the cost, or `ore` with none): the Crafting CI test fails it (R1).

**Degenerate strategies checked**

- **Refine down, then refine down again to get lots of tier 1**: allowed;
  each step loses 12.5 to 14.3% of worth (25% over two), so it is only worth
  doing to pay a cost.
- **Pre-crafting spare better drills into a stash**: allowed; each is paid in
  full up front (215 worth, 0.94 runs), so a death still costs a drill's
  worth of ore, paid earlier. Accepted as a planning choice, not a dodge.
- **Crafting spare basic drills to dodge loss**: they are free (valley
  materials) and identical; the loss on death is the better drill. Allowed.
- **Canister farming**: each costs 30 worth of ore; it is a sink, not a
  faucet.

## Dependencies

### Upstream (this system depends on)

| System | Hard / soft | Interface | Status |
|---|---|---|---|
| Ore & Item Economy (4) | Hard | `Exchange`, F3, refusals, ledger, refine rule, coverage, F4 prices, CI rules | Approved |
| Building (11) | Hard | Workbench pieces | Approved |
| Stash (12) | Hard | Stashes as sources and targets | Approved |
| Tools & Gear (9) | Hard | Tool definitions and tool slots | Approved |
| Pack (8) | Hard | Source and target | Approved |
| Save & Load (7) | Hard | The `recipes` part | Approved |
| Session & Authority (2) | Hard | Requests, home-action gate, save points | Approved |
| Input (3) | Hard | Interact, Click, Confirm, Quick Move, Back | Approved |
| Game Data & Tuning (1) | Hard | `recipe` definitions | Approved |
| Oxygen (19) | Soft | What a canister does, to price its recipe (Oxygen lists Crafting downstream, Soft; it names Crafting as the canister's maker) | Approved |
| Player Controller (6) | Soft | The player's position and view for the bench's reach | Approved |
| Gathering (10) | Soft | Rocks and sticks reaching the pack and stashes, which its valley recipes cost; the rebuild path (Gathering R9) | Approved |

(Statuses as the systems index read on 2026-11-29.)

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Home Valley (5) | Soft | The hammer and basic drill recipe costs for its F3 and F4 (F2), read by validation | Approved: its F3 sums them from the catalog and its upstream table lists Crafting (Soft), matching |
| Run Flow (22) | Soft | A basic drill always re-makeable after a death | Designed |
| Home HUD & Panels (15) | Hard | Workbench panel | Designed: draws the panel from Crafting R3 to R5, matching |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Craft events | Designed |

Bidirectional check: Ore & Item Economy lists "Crafting (13) | Out |
`Exchange` for every recipe …; the refine-down recipes at R2's rate; the amber
share in canister and better-drill recipes (R10); `recurrence` on each
recipe; the Ore & Item Economy CI test's recipe rules (R13)", matching R1, R4,
R6 and F3. Tools & Gear's Open Questions 1 and 2 are answered by R5 and R1.
Building's workbench piece is the station, matching; Building's Open Question
10 (a teal workbench) stays open. Save & Load names Crafting as owner of
`recipes`, matching R3. The systems index (Depends On re-derived 2026-11-30) lists this doc's Hard
upstream rows, matching; Soft rows are kept here only. (Open Questions, 5)

## Tuning Knobs

### This system's tuning set: `tuning.crafting`

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `bench_reach_m` | float | 2.5 | 1.0 | 5.0 | 0.1 | m | live | Fiddly to open | Opens through walls | Same reach as every Interact |
| `craft_stash_range_m` | float | 12 | 0 | 40 | 1 | m | live | Every craft needs a stash trip (0: pack only) | Any stash pays; stashes stop being places | Same as Building's `cost_stash_range_m` |
| `craft_batch_max` | int | 10 | 1 | 50 | 1 | count | live | Refining a stash of ore is many presses | One press empties a stash by mistake | One stash slot of ore |
| `min_amber_share` | float | 0.2 | 0 | 0.5 | 0.05 | share | restart (CI) | Amber stops being spent after the home is built | Tools become amber-made, against Economy R2 | Economy's "a fifth" (R10) |
| `craft_show_s` | float | 0.8 | 0.2 | 2.0 | 0.1 | s | live | The item on the bench is missed | Next craft feels delayed (it is not) | Presentation only |

**Constraint:** keep `craft_stash_range_m` equal to Building's
`cost_stash_range_m` so "nearby stashes" means the same everywhere.

### Knobs on definitions (recipes)

| Field | MVP values | Range | Apply (`limits.recipe`, Game Data & Tuning R1) | Rationale |
|---|---|---|---|---|
| `cost` | R1 table | 1 to 999 per id | `live` (a craft already accepted keeps what it took) | Prototype counts mapped to the new ores; priced in Economy's bands |
| `out_n` | 1 (tools, canister), 3 (refine) | 1 to 999 | `live` | Refine rate is Economy's R2 |
| `recurrence` | R1 table | Economy's four values | — (frozen: an enum) | Economy R10 |

### Knobs owned elsewhere (pointed to, not duplicated)

| Knob | Owner | Used here in |
|---|---|---|
| `worth`, refine rate, bands, `H`, `success_rate` | Ore & Item Economy | R1, R6, F3 |
| Workbench piece cost | Building | R2 |
| `canister_carry` | Oxygen | Edge Cases |
| Stash container size | Stash | R5 |

## Visual/Audio Requirements

**Art-director lens applied** (`lens-specialists.md`, Visual/Audio row; art
bible Sections 1, 3, 7). Optional for Progression; written because crafting's
result is shown in the world.

- **Section 7, Crafting bench:** "One panel. Recipes on the left; on the right
  the chosen recipe, with each ore it needs as an icon and "have / need"
  numbers. The crafted item appears physically on the bench, not in a pop-up."
- **Section 3:** workbenches are supporting shapes: "plain, broad and quiet".
- **Section 1, rule 1:** crafted tools are matte (Tools & Gear's Visual/Audio);
  only ore glints.

| Event | Visual | Audio |
|---|---|---|
| Panel opens | Slate panel; recipes list | A soft wooden knock |
| Recipe Ready | "have / need" complete for every input; Craft enabled | None |
| Craft | Inputs leave (small arcs from pack or stash toward the bench), the item appears on the bench for `craft_show_s`, then goes to its target | Tool: a short hammering burst; canister: a hiss and click; refine: stone cracking into pieces |
| Craft refused | The missing input's row pulses once | A muted clunk |
| Recipe becomes known | On return home, the new recipe shows "New" in the list once | A short chime the first time the panel opens after |

📌 **Asset Spec**: Visual/Audio requirements are defined. After the art bible
is approved, run `/asset-spec system:crafting` for the bench display and
craft effects.

## Game Feel

- **Instant.** A craft lands on the accepting tick; the bench display never
  delays the next craft.
- **Readable want.** "have / need" shows exactly what is missing; a Ready
  recipe is unmistakable.
- **A new recipe is a moment.** The first time the better drill appears in the
  list, the player should want to go and get the teal.
- **Playtest question:** after the first run with teal, does the player know
  where to go to make the better drill without being told?

## UI Requirements

- **Workbench panel:** known recipes on the left (icon, name, "New" once);
  the chosen recipe on the right: each input with icon, tier mark, "have /
  need" (have counts the pack and stashes in range; when an input would draw
  on a stash, its line adds "N from stash", Stash's request), the output, and where it
  will go ("To your tool slots", "To your pack", "To the stash"). An input
  never held reads "0 / n" with its name. Buttons: Craft (Click / Confirm)
  and Craft several (Quick Move, F), the second shown only for recipes whose
  output is an ore or an item (R4). A recipe list longer than the panel
  scrolls to keep the selection in view as Navigate moves it, and with the
  mouse wheel (Input has no separate scroll action in Panel).
- **Messages:** Not enough [item], No room, Too far, Made n (with the refusal
  that stopped a batch), Saving…, The workbench was destroyed in the storm.
- **Interaction prompt:** "E  Use workbench", shared with Gathering and Stash.
- **Accessibility:** missing inputs shown by number and words, not colour.

📌 **UX Flag, Crafting**: run `/ux-design` for the workbench panel **before**
writing epics.

## Cross-References

| Document | Section | What this doc relies on |
|---|---|---|
| `design/gdd/ore-and-item-economy.md` | R2, R4, R6, R7, R9, R10, R11, R13, F3, F4 | Family use, refine-down rate, `Exchange`, ledger, replacement worth, recurrence and coverage, canister stack, recipe CI rules, room, price bands |
| `design/gdd/tools-and-gear.md` | R1, R4, R10, Open Questions 1 and 2 | Tool ids; output into tool slots; every carried tool lost on death; band for the better drill |
| `design/gdd/oxygen.md` | R5, R6 | What a canister does; `canister_carry` |
| `design/gdd/melee-combat-and-bosses.md` | Weapon table | The club and blade this doc's later-tier recipes make |
| `design/gdd/building.md` | R3, F6, Open Questions 10 | The workbench piece; Building's rebuild share |
| `design/gdd/stash.md` | R2, R10 | Stashes as sources and targets |
| `design/gdd/home-valley.md` | F3, F4 | The rebuild checks Crafting feeds (need 28 rock, 55 stick; about 143 s) and the `set.rebuild` record |
| `design/gdd/save-and-load.md` | R2, R5 | `recipes` part; removed ids |
| `design/gdd/game-data-and-tuning.md` | R2, prototype table | `recipe` kind owned here; prototype drill2 and canister counts |
| `design/gdd/game-concept.md` | Recovery from failure; anti-pillars | Rebuild path; no waiting |
| `design/art/art-bible.md` | Sections 1, 3, 7 | Bench panel, item on the bench |

## Acceptance Criteria

**QA lens applied** (`lens-qa-lead.md`, in-session) against Sections C, D and
E as written: every rule and formula has a criterion, F1 and F3 at a
boundary. **Rewritten at design review (2026-11-29)** with complete setups
(pack, tool slots and stashes named), tolerances, and criteria for the session
gate, Malformed, room after cost, a batch stopping on No room, the "New"
marker, the later-tier recipes and a rebuild with the workbench gone. Unless
a criterion says otherwise, the pack has 16 slots, ore takes one pack slot
per unit and a stash slot holds ten ore of a kind (Economy, R11; Stash).

1. **GIVEN** a new game with the MVP catalog, **THEN** the known recipes are
   exactly the hammer and the basic drill. *(Logic)*
2. **GIVEN** a workbench 2.4 m away, **WHEN** Interact is pressed, **THEN** the
   panel opens; at 2.6 m there is no prompt and no panel. *(Logic)*
3. **GIVEN** the panel open and the hammer's inputs in the pack, **WHEN** the
   player moves to 2.6 m from the bench and presses Craft, **THEN** it is
   refused Too far, nothing changes and the panel stays open. *(Logic)*
4. **GIVEN** 2 rock and 4 stick in the pack, a free tool slot and no stash in
   range, **WHEN** the hammer is crafted, **THEN** the pack holds no rock or
   stick and a tool slot holds the hammer. *(Logic)*
5. **GIVEN** 2 rock and 3 stick in the pack and no stash in range, **WHEN** the
   hammer is crafted, **THEN** it is refused Not enough Stick and nothing
   changes. *(Logic)*
6. **GIVEN** 2 rock and 2 stick in the pack and 2 stick in a stash 8 m from the
   bench, **WHEN** the hammer is crafted, **THEN** 2 stick come from each; with
   the stash 14 m away, Not enough Stick. *(Integration with Stash)*
7. **GIVEN** the tool slots full, free pack slots, and a stash in range that
   accepts tools and has room, **WHEN** a basic drill is crafted, **THEN** it
   lands in the stash, not the pack; with no stash in range, refused No room
   and the inputs remain. *(Logic)*
8. **GIVEN** the session is not At Home, **WHEN** a `Craft` request arrives,
   **THEN** it is refused by the home-action gate and nothing changes.
   *(Integration with Session & Authority)*
9. **GIVEN** a `Craft` naming an unknown recipe id, or a bench of the wrong
   type, or `count` 10 on `recipe.drill.basic`, **THEN** each is refused
   Malformed and nothing changes. *(Logic)*
10. **GIVEN** a new game, **WHEN** the first seaglass enters the pack, **THEN**
    the better drill and the canister become known in the same step, the
    refine recipes do not, and the better drill's panel rows read seaglass
    "1 / 4", verdite "0 / 3", gild "0 / 2". *(Integration with Ore & Item
    Economy's ledger)*
11. **GIVEN** a known better drill, **WHEN** the player dies and loses all ore
    and the game is reloaded, **THEN** it is still known. *(Integration with
    Save & Load)*
12. **GIVEN** a recipe first known on a run, **WHEN** the panel is opened for
    the first time after returning home, **THEN** the recipe shows "New"; at
    the second opening it does not. *(UI)*
13. **GIVEN** 4 seaglass, 3 verdite and 2 gild in the pack and a free tool
    slot, **WHEN** the better drill is crafted, **THEN** they are gone and
    `tool.drill.better` is in a tool slot. *(Logic)*
14. **GIVEN** a better drill carried on a run, **THEN** the at-risk readout
    includes 215 for it (40 + 105 + 70; Tools & Gear's matching criterion). *(Integration with Ore & Item Economy and Pack)*
15. **GIVEN** every pack slot full, three of them holding 2 seaglass and 1
    ochre, and no stash in range, **WHEN** a canister is crafted, **THEN** it
    goes to the pack (the cost freed the room). *(Logic)*
16. **GIVEN** 1 sunstone in the pack, exactly 2 empty pack slots and no stash
    in range, **WHEN** it is refined, **THEN** the pack holds 3 gild and no
    sunstone. *(Logic)*
17. **GIVEN** one stash in range holding 10 gild in one slot with 3 empty
    slots, and 6 empty pack slots, **WHEN** Craft several runs
    `recipe.refine.gild`, **THEN** "Made 10" shows, the stash holds 30 ochre
    and no gild, and the pack is unchanged. *(Integration with Stash)*
18. **GIVEN** the same with only 1 empty stash slot, **WHEN** Craft several
    runs, **THEN** "Made 5" and No room show; the stash holds 5 gild and 9
    ochre and the pack 6 ochre. *(Integration with Stash)*
19. **GIVEN** 4 gild in the pack, 12 empty pack slots and no stash in range,
    **WHEN** Craft several runs `recipe.refine.gild`, **THEN** "Made 4" and Not
    enough Gild show and the pack holds 12 ochre. *(Logic)*
20. **GIVEN** F3, **THEN** the better drill reports 0.326 and the canister
    0.333 (each ± 0.001); a test catalog with the better drill at 1 gild
    fails the Crafting CI test, as do a `per_death` test recipe of 2 gild and
    1 seaglass (amber-main) and a refine recipe from sunstone to seaglass
    (across families). *(Logic)*
21. **GIVEN** a test catalog where the basic drill costs 1 ochre, **THEN** the
    Crafting CI test fails naming it. *(Logic)*
22. **GIVEN** test recipes with `out_n` 0, with a cost count of 0, with the
    same id twice in a cost, and with `known_from: start` and an ore in the
    cost, **THEN** the Crafting CI test fails each, naming it. *(Logic)*
23. **GIVEN** MVP values, **THEN** F2 reports rock 6 and stick 8, and Home
    Valley's F3 reports a need of 28 rock and 55 stick. *(Integration with
    Home Valley and Building)*
24. **GIVEN** a Craft several request that makes 5 accepted, **WHEN** the
    process is killed before its save point completes, **THEN** the
    restarted save holds the state before the request; killed after it,
    all 5 crafts; never part of the batch, never inputs and output both,
    never neither. *(Integration with Save & Load)*
25. **GIVEN** the panel open, **WHEN** the workbench falls in a storm,
    **THEN** the panel closes with "The workbench was destroyed in the
    storm". *(Integration with Building and Storms)*
26. **GIVEN** a craft, **THEN** the item shows on the bench for `craft_show_s`
    (0.8 s, ± one frame) and a second Craft pressed within that time is
    accepted on the next tick; a screenshot of the item on the bench is kept
    in `production/qa/evidence/`. *(Visual)*
27. **GIVEN** the better drill chosen with 3 of 4 seaglass, **THEN** its row
    reads "3 / 4" in numbers and words, Craft is disabled, and Craft several
    is not shown; with the tool slots full and a stash in range, the
    destination reads "To the stash". Screenshots kept in
    `production/qa/evidence/`. *(UI)*
28. **GIVEN** the Alpha catalog, **THEN** a new game knows stew and broth, and
    a cookfire recipe sent with a workbench's bench id is Malformed.
    *(Logic, Alpha)*
29. **GIVEN** the Tier 3 catalog, **THEN** the blade becomes known when the
    first verdite, seaglass or gild enters a container, and F3 reports 0.28
    (± 0.001) for it. *(Logic, Tier 3)*
30. **GIVEN** an empty profile, **WHEN** each of 3 first-time testers,
    unbriefed, plays from the profile's start until a basic drill is in a
    tool slot, **THEN** the median time is 300 s or less and no run exceeds
    450 s (half of the concept's 10-minute rebuild; Home Valley F4 budgets
    the gathering half); each run is logged in `production/qa/evidence/`.
    *(Playtest)*
31. **GIVEN** a save where the player has just died, the workbench has
    fallen in a storm and every stash is empty, **WHEN** each of 3 testers
    plays until a basic drill is in a tool slot, **THEN** the median time is
    300 s or less; each run is logged in `production/qa/evidence/`.
    *(Playtest)*

## Open Questions

| # | Question | Owner | Target |
|---|---|---|---|
| 1 | What a canister does and how many may be carried (`canister_carry` 2) are Oxygen's; the recipe makes one per craft. | Oxygen (19) | Oxygen design doc |
| 2 | Prices read Economy's F4 (`H` 622 from Asteroid World, success rate 0.7, yield prices), both still estimates. Re-price at the first Milestone B playtest and run `/balance-check`. | economy-designer | First Milestone B playtest |
| 3 | A teal workbench for later recipes (Building, Open Questions 10); every MVP recipe uses the stick workbench. | Designer | Tier 1a planning |
| 4 | ~~Should unknown recipes be hinted?~~ **Closed at design review (2026-11-29):** R3 now makes a recipe known when any of its ore is first held, with never-held inputs shown as "0 / n", so the goal is on screen without a hint. Whether the "New" marker should survive a reload before the panel is opened (it would need a saved seen flag, a save change) is left for the first playable. | ux-designer, designer | First playable |
| 5 | ~~The systems index's Depends On for Crafting omits Pack, Save & Load, Input and Session & Authority.~~ **Closed 2026-11-30:** the index now lists every Hard upstream row. | `/map-systems` (producer) | Next systems-index update |
| 6 | ~~Home Valley's F3 and F4 use provisional 40 and 40.~~ **Resolved 2026-11-29:** Home Valley's F3 now sums the catalog costs of the flattened-home rebuild set (24 rock, 47 stick; 28 rock, 55 stick with the stash since 2026-11-29), Crafting's recipes included. | — | Closed |
| 7 | Tier 1a gear recipes (suits, pack upgrades) and Economy's lasting-sink candidate (an ore trophy) will add recipes here. | Designer | Tier 1a planning |
| 8 | Should the last crafted tool stay on the bench as decoration until the next craft (Pillar 5: "tools on it"), rather than for `craft_show_s` only? Presentation only. | art-director, designer | First playable |
| 9 | The Tier 3 blade (4 verdite, 4 seaglass, 2 gild) prices at 1.157 runs under Economy F4's `basic` yields for `per_death` costs, above the band; Melee Combat & Bosses' weapon table and Tools & Gear Open Question 12 still read 0.89. Re-cost (for example to teal `N_1` ≤ 13) or accept the flag. | Designer, economy-designer | Tier 3 planning |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

Taken under the designer's standing approval, each the recommended option, each
logged. The designer reviews them at the first playable.

1. Player Fantasy: "Teal into reach", with "Start again from sticks" as its
   floor.
2. Eight MVP recipes: hammer, basic drill, better drill, canister, four
   refine-downs.
3. Better drill 8 seaglass, 5 verdite, 2 gild (0.77 runs); canister 4
   seaglass, 1 ochre (0.12 runs). *Superseded at design review: decision 13.*
4. Crafting is instant.
5. Recipes are known once their ore is first held; valley recipes from the
   start. *Superseded at design review: decision 11.*
6. Costs from the pack, then stashes within 12 m of the bench.
7. Output to the tool slots or pack, else the nearest stash in range, else
   refused before spending.
8. Craft several runs up to 10 in one request.
9. One workbench type for every MVP recipe.
10. Amber share of at least a fifth in tool and canister recipes, checked by
    the Crafting CI test.

### Decisions taken at design review (2026-11-29, autonomous mode)

Taken under the designer's standing approval from the creative-director's
ruling on the first `/design-review` (verdict NEEDS REVISION); logged in
`design/gdd/reviews/crafting-review-log.md`.

11. A recipe is known when **any** ore in its cost is first held, never-held
    inputs showing "0 / n" (R3). Chosen over saving an `ores_seen` set (a save
    schema change) and over "all held at once" (hides the goal).
12. The hammer is `per_death` (Tools & Gear, R10).
13. Re-priced by Economy F4: better drill 6 seaglass, 3 verdite, 2 gild (0.83
    runs); canister 2 seaglass, 1 ochre (0.11 runs); Tier 3 blade 4 verdite,
    4 seaglass, 2 gild (0.89 runs, teal-main), with no weapons exception to
    Economy R2. *The drill was re-costed again the same day to 4 seaglass,
    3 verdite, 2 gild (0.94 runs at `basic` yields: R1).*
14. `made` is defined by simulating the crafts one by one (F1); an output is
    never split between containers.
15. Inputs are checked before room (Not enough before No room), as Economy's
    `Exchange` does (R4).
16. Refine-down output goes back to the container that pays the input, else
    the pack, else the first stash in range with room (R5, R6).
17. Craft several is offered only for ore and item outputs, never tools; one
    request is one save point; session, known and range are checked once
    (R4).
18. The panel stays open when the player walks out of reach; a craft from
    there is refused Too far (R4).
19. F3 uses Economy R10's integer test; refine recipes get a companion CI
    check (same family, worth never rises).
20. F2 defers to Home Valley's summed rebuild set (24 rock, 47 stick, about
    115 s; now 28 rock, 55 stick, about 143 s, decision 21).

### Decisions by the designer (2026-11-29, round 2)

21. The stick stash joins Home Valley's rebuild set (need 28 rock, 55 stick,
    F4 about 143 s); F2's own terms are unchanged (rock 6, stick 8), and the
    tools it costs are read from Home Valley's `set.rebuild` record (F2).
