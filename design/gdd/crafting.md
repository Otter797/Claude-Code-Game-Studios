# Crafting

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-29 (later-tier additions requested by Farming, Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 5 (Home is the scoreboard), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 1 is served by rules: run ore becomes the better drill that opens tier 3 and the canisters that stretch a run (R1), with recipes appearing as their ore is first held (R3). Pillar 3 by the better drill priced to sting when lost (0.77 runs, R1) while the hammer and basic drill stay valley-made and always known, so a loss never ends a save (R3, R7, F2). Pillar 5 by crafting only at a placed workbench with the result shown on the bench (R2, Visual/Audio). Pillar 4's link rule is kept by the amber share in teal recipes (F3). No anti-pillar crossed: crafting is instant (no waiting), nothing is sold or granted.

## Summary

Crafting turns materials into the things the player carries: at a workbench
they build, they make the hammer and the basic drill from rocks and sticks,
the better drill and oxygen canisters from teal ore with an amber share, and
refine a higher-tier ore down into three of the tier below. A craft is instant
and all or nothing, pays from the pack and nearby stashes, and the made thing
appears on the bench. Recipes become known the first time the player holds
the ore they need.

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

1. **"Teal into reach."** *Moment:* back from a run with eight seaglass and
   five verdite, the player stands at the bench, sees the better drill's "have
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
  band (0.5 to 1.0 runs) and the canister inside 0.15 runs; keep an amber
  share of at least a fifth in both so amber stays spent after the home is
  built (Economy, R10). Refine-down exactly at R2's rate. Warns: replacement
  worth of the better drill shows in at risk (Economy, R9); it should sting.

**Tensions put to the decision** (autonomous: recommended taken, logged):
(a) crafting is instant (chosen) or takes time; (b) recipes are known when
their ore is first held (chosen) or all known from the start; (c) when the
tool slots or pack are full the output goes to the nearest stash in range
(chosen) or the craft is refused; (d) one workbench type crafts everything in
the MVP (chosen) or the better drill needs a teal workbench.

**R1. Recipes in the MVP.** Each is a `recipe` definition owned here: `cost`
(id and count pairs), `out_id`, `out_n`, `station` (the workbench piece type),
`recurrence` (Economy, R10) and `known_from` (R3).

| Id | Cost | Output | Recurrence | Worth in / replacement worth | Price (runs, Economy F4) |
|---|---|---|---|---|---|
| `recipe.hammer` | 2 rock, 4 stick | 1 `tool.hammer` | `one_off` | 0 | 0 |
| `recipe.drill.basic` | 4 rock, 4 stick | 1 `tool.drill.basic` | `per_death` | 0 | 0 |
| `recipe.drill.better` | 8 seaglass, 5 verdite, 2 gild | 1 `tool.drill.better` | `per_death` | 80 + 175 + 70 = 325 | 325 / 420 = **0.77** (band 0.5 to 1.0) |
| `recipe.canister.oxygen` | 4 seaglass, 1 ochre | 1 `item.canister.oxygen` | `per_run` | 40 + 10 = 50 | 50 / 420 = **0.12** (band ≤ 0.15) |
| `recipe.refine.gild` | 1 gild | 3 ochre | `one_off` | 35 → 30 | conversion |
| `recipe.refine.sunstone` | 1 sunstone | 3 gild | `one_off` | 120 → 105 | conversion |
| `recipe.refine.verdite` | 1 verdite | 3 seaglass | `one_off` | 35 → 30 | conversion |
| `recipe.refine.tidestone` | 1 tidestone | 3 verdite | `one_off` | 120 → 105 | conversion |

(Ore ids are `ore.*`, materials `material.*`: Economy, R2 and R11. 420 is
Economy's `H_attempt`, 600 × 0.7, a placeholder.) The better drill maps the
prototype's 8, 5 and 2 pieces of its tiers 1, 2 and 3 onto teal tier 1, teal
tier 2 and amber tier 2. It needs no ore that only the better drill can mine
(Economy's first-drill rule, CI check 4): seaglass, verdite and gild all have
`drill_tier` 1. Its amber share is 70 / 325 = 21.5%, the canister's 10 / 50 =
20% (F3). All costs are provisional until `/balance-check`.

**R2. The workbench.** Every MVP recipe's `station` is `piece.workbench.stick`.
Interact (E) on a workbench within `bench_reach_m` (2.5 m) opens the
**workbench panel** (Input: Panel context). A craft is accepted only while
that panel is open, so crafting always happens at a placed piece (Pillar 5).
No workbench, no crafting: the first workbench is built with rocks and sticks
(Building, R3).

**R3. Known recipes.** A recipe is *known* when every ore in its cost has at
some time been in one of the player's containers (pack, tool slots or any
stash). Recipes with no ore in their cost (`known_from: start`: the hammer
and the basic drill) are known from a new game. When an ore first enters a
container (Economy's ledger, R7, posts a faucet row for it), Crafting adds
every recipe that ore completes to the `recipes` part (Save & Load, R2) in the
same step. Known recipes are never forgotten, not on death and not when the
ore is gone. The panel lists known recipes only; an unknown recipe is not
hinted at in the MVP (Open Questions, 4).

**R4. Crafting.** The panel's **Craft** (Click or Confirm on the chosen recipe)
sends `Craft(recipeId, benchId, count = 1)`. The host checks, in order:

1. **Session.** Home actions only At Home (Session & Authority).
2. **Known and at its station.** An unknown recipe or a bench of the wrong
   type: Malformed. The bench farther than `bench_reach_m`: **Too far**.
3. **Target.** Choose where the output goes (R5).
4. **Exchange.** `Exchange(cost, sources, out_id, out_n, target)` (Economy,
   R6), with sources: the player's pack first, then every stash within
   `craft_stash_range_m` (12 m, the same as Building's) of the bench, nearest
   first (ties by piece id). Refusals are Economy's: **Not enough [item]**
   (the first missing input), **No room**, **Can't go there**; nothing is
   taken on any refusal.

On success the cost goes to the Crafting sink and the output comes from the
Crafting faucet (Economy, R10), all in one step; it is a save point (ADR-0003,
Decision 9). Crafting is **instant**: there is no craft timer (anti-pillar:
no waiting). A short presentation plays (the item appears on the bench, then
goes where it was placed: Visual/Audio).

**Craft several** (Quick Move, F, on a recipe) sends `count` =
`craft_batch_max` (10): Crafting runs up to that many exchanges one after
another in the same request and step, stopping at the first refusal, and
reports how many were made ("Made 4"). Refine-down recipes are where this
matters.

**R5. Where the output goes.** Before the exchange Crafting picks the first of
these that has room for the whole output *after* the cost is taken (Economy,
F3 applied to the containers as they would be):

1. A **tool**: the crafter's tool slots (Tools & Gear, R4). An **item or ore**:
   the crafter's pack.
2. Otherwise the nearest stash within `craft_stash_range_m` of the bench that
   accepts the kind.
3. Otherwise none: refused **No room** before anything is spent (answers
   Tools & Gear, Open Questions 1). A crafted thing is never destroyed or
   dropped.

**R6. Refining.** Refine-down recipes are exactly Economy's R2 rule: one ore of
tier `t` gives `floor(worth(t) / worth(t − 1))` ore of tier `t − 1` of the same
family (3 with MVP worths); there is no refine-up and no refine across
families, so worth never rises. Their output goes to the pack (each ore
needs its own pack slot), else a stash in range (R5): refining a stack of ten
sunstone in a stash into thirty gild is therefore done straight into a stash.
Refining counts towards no coverage (Economy, R10).

**R7. The rebuild path.** The hammer and basic drill cost only rocks and
sticks and are known from the start (R3), so from nothing the player can
always reach them once a workbench stands (Building, F6). Crafting's share of
Home Valley's rebuild need is F2.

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
  | `recipe.meal.stew` | 4 rootbulb | 1 `meal.stew` | `per_run` | Cookfire | Alpha |
  | `recipe.meal.broth` | 3 glowcap, 2 rootbulb | 1 `meal.broth` | `per_run` | Cookfire | Alpha |
  | `recipe.club` | 3 rock, 6 stick | 1 `tool.club` | `per_death` | Workbench | Tier 3 |
  | `recipe.blade.amber` | 6 gild, 4 ochre, 2 verdite | 1 `tool.blade.amber` | `per_death` | Workbench | Tier 3 |
  | `recipe.refine.alloy` / `.circuit` | 1 good | 3 ochre / 3 seaglass | `one_off` | Workbench | Tier 2b |
  | `recipe.refine.core.sun` / `.tide` | 1 core | 3 gild / 3 verdite | `one_off` | Workbench | Tier 2b |

  The meals and the club have no ore in their cost, so R3 makes them known from
  the start; the blade is known once gild, ochre and verdite have been held. The
  refine recipes follow R6 (worth never rises). The blade's price is 320 / 420
  = 0.76 runs (Economy F4's `per_death` band).

### States and Transitions

**A recipe for a profile:**

| State | Meaning | Transition |
|---|---|---|
| **Unknown** | Some ore in its cost never held | → Known when the last of its ores first enters a container (R3) |
| **Known** | Listed in the panel; saved in `recipes` | Never leaves |

**The workbench panel:**

| From | To | Trigger |
|---|---|---|
| Closed | Open | Interact on a workbench in reach, At Home |
| Open | Open (crafted) | `Craft` accepted: the have / need numbers refresh; the item shows on the bench |
| Open | Closed | Interact, Back; session Frozen; the bench's piece falls in a storm ("The workbench was destroyed in the storm") |

Within the panel a recipe is shown as **Ready** (every input covered from the
sources and room for the output), **Missing** (an input short: its "have"
number in plain grey with "need" beside it) or **No room** (inputs covered,
no target with room).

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
it is damped by refining's 13% loss per step and by death taking the drill.
No recipe's output is worth more than its input (refine) and none makes ore
from materials, so no loop creates worth. Price in runs and replacement worth
are Economy's F4 and R9 and are not restated.

### F1. How many a craft can make

The `craft_count` formula is defined as:

`n_max = min( min over (id, c) in cost of floor(have(id) / c), room_out / out_n )` and `made = min(count, n_max)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| have(id) | int, `count` | 0 and up | calculated (pack plus stashes in range, overflow counted: Economy) | Units of an input available |
| c | int, `count` | 1 to 999 | data file (recipe cost) | Units of that input per craft |
| room_out | int, `count` | 0 and up | calculated (Economy, F3, over the targets of R5 after the costs) | Units of output the targets can take |
| out_n | int, `count` | 1 to 999 | data file (recipe) | Output per craft |
| count | int, `count` | 1 or `craft_batch_max` | calculated (Craft or Craft several) | Crafts asked for |
| made | int, `count` | 0 to `count` | calculated | Crafts made |

**Output Range:** 0 (refused with the first failing reason) to 10. The batch
runs exchange by exchange and stops at the first refusal, which gives the same
count as `n_max` capped at `count`.
**Boundaries:** `c` and `out_n` are never 0 (Crafting CI test, Edge Cases).
**Example:** 10 gild in a stash in range and a pack with 6 empty slots: Craft
several on `recipe.refine.gild` makes 2 into the pack (3 ochre each, 6 slots),
then the third and later go to the stash (R5); with the stash able to take
them all, made = 10, 30 ochre in all.

### F2. Crafting's share of the rebuild set (design check)

The `rebuild_crafting_need` formula is defined as:

`need(m) = cost(recipe.hammer, m) + cost(recipe.drill.basic, m)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| cost(r, m) | int, `count` | 0 to 999 | data file (recipe) | Units of m in recipe r |
| need(m) | int, `count` | 0 and up | calculated | Crafting's part of Home Valley's F3 rebuild need |

**Output Range:** with MVP values **rock 6, stick 8**. With Building's F6 (rock
6, stick 14) the rebuild set needs **rock 12, stick 22**, which replaces Home
Valley's provisional 40 and 40: its F3 passes (stock 72 against 1.25 × 22 =
27.5), and its F4 gathering time is 12 pickups × 3.1 s + 15.8 s ≈ **53 s**,
far under 300 s.
**Boundaries:** if either recipe gains an ore, F2 stops being valley-only and
the Crafting CI test fails the build (Edge Cases: the rebuild recipes must
cost valley materials only).
**Example:** see Output Range.

### F3. Amber share of a recurring recipe

The `recipe_amber_share` formula is defined as:

`share = W_amber / (W_amber + W_teal)`, with `W_f = Σ over ore ids of family f in the cost of count × worth`; the recipe passes if `W_teal > W_amber` and `share ≥ min_amber_share`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| W_amber, W_teal | int, credits | 0 and up | calculated (recipe cost and ore worth) | Worth of each family in the cost |
| min_amber_share | float, share | 0 to 0.5 | data file (`tuning.crafting`) | Least amber share in a tool or canister recipe (0.2, Economy's "a fifth") |
| share | float, share | 0 to 1 | calculated | Amber's share |

**Output Range:** better drill 70 / 325 = **0.215**, canister 10 / 50 =
**0.20**; both pass. **The Crafting CI test fails the build** for any
`per_run` or `per_death` recipe that holds ore and fails this check. Recipes
with no ore (the hammer, the basic drill) and refine-down recipes are not
checked.
**Boundaries:** a cost of teal only gives share 0 and fails; a cost where
amber outweighs teal fails the teal-main half.
**Example:** a designer cuts the better drill's gild to 1: 35 / 290 = 0.12,
fails.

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
  reports "Made n"; what was made stays made.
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
  from Mining's faucet; recipes it completes are added in the same step, so
  the better drill shows at the bench on return (if verdite and gild were also
  held).
- **If a death loses the only seaglass ever held**: the recipe stays known (R3).
- **If a patch adds a recipe whose ores the player already holds or held**:
  it becomes known at load, checked against the containers' current contents;
  ore held in the past but not now does not count, because past holdings are
  not saved. The new recipe shows once that ore is held again.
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

**Degenerate strategies checked**

- **Refine down, then refine down again to get lots of tier 1**: allowed;
  each step loses about 13% of worth, so it is only worth doing to pay a cost.
- **Crafting spare basic drills to dodge loss**: they are free (valley
  materials) and identical; the loss on death is the better drill. Allowed.
- **Canister farming**: each costs 50 worth of ore; it is a sink, not a
  faucet.

## Dependencies

### Upstream (this system depends on)

| System | Hard / soft | Interface | Status |
|---|---|---|---|
| Ore & Item Economy (4) | Hard | `Exchange`, F3, refusals, ledger, refine rule, coverage, CI rules | Designed (Needs Revision) |
| Building (11) | Hard | Workbench pieces | Designed |
| Stash (12) | Hard | Stashes as sources and targets | Designed |
| Tools & Gear (9) | Hard | Tool definitions and tool slots | Designed |
| Pack (8) | Hard | Source and target | Designed |
| Save & Load (7) | Hard | The `recipes` part | Designed |
| Session & Authority (2) | Hard | Requests, home-action gate, save points | Designed (Needs Revision) |
| Input (3) | Hard | Interact, Click, Confirm, Quick Move, Back | Designed (Needs Revision) |
| Game Data & Tuning (1) | Hard | `recipe` definitions | Designed (Needs Revision) |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Home Valley (5) | Hard | F2 for its F3 and F4 | Designed: its F3 waits for Crafting and Building, matching |
| Oxygen (19) | Hard | Canisters made here | Not written: provisional |
| Run Flow (22) | Soft | A basic drill always re-makeable after a death | Not written: provisional |
| Home HUD & Panels (15) | Hard | Workbench panel | Not written: provisional |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Craft events | Not written: provisional |

Bidirectional check: Ore & Item Economy lists "Crafting (13) | Out |
`Exchange` for every recipe …; the refine-down recipes at R2's rate; the amber
share in canister and better-drill recipes (R10); `recurrence` on each
recipe; the Ore & Item Economy CI test's recipe rules (R13)", matching R1, R4,
R6 and F3. Tools & Gear's Open Questions 1 and 2 are answered by R5 and R1.
Building's workbench piece is the station, matching; Building's Open Question
10 (a teal workbench) stays open. Save & Load names Crafting as owner of
`recipes`, matching R3. The systems index lists Building, Stash, Tools & Gear
and Ore & Item Economy; Pack, Save & Load, Input and Session & Authority are
missing (Open Questions, 5).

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

| Field | MVP values | Range | Rationale |
|---|---|---|---|
| `cost` | R1 table | 1 to 999 per id | Prototype counts mapped to the new ores; priced in Economy's bands |
| `out_n` | 1 (tools, canister), 3 (refine) | 1 to 999 | Refine rate is Economy's R2 |
| `recurrence` | R1 table | Economy's four values | Economy R10 |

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
  need" (have counts the pack and stashes in range), the output, and where it
  will go ("To your tool slots", "To your pack", "To the stash"). Buttons:
  Craft (Click / Confirm) and Craft several (Quick Move, F).
- **Messages:** Not enough [item], No room, Too far, Made n, Saving…, The
  workbench was destroyed in the storm.
- **Interaction prompt:** "E  Use workbench", shared with Gathering and Stash.
- **Accessibility:** missing inputs shown by number and words, not colour.

📌 **UX Flag, Crafting**: run `/ux-design` for the workbench panel **before**
writing epics.

## Cross-References

| Document | Section | What this doc relies on |
|---|---|---|
| `design/gdd/ore-and-item-economy.md` | R2, R4, R6, R7, R9, R10, R11, R13, F3, F4 | Family use, refine-down rate, `Exchange`, ledger, replacement worth, recurrence and coverage, canister stack, recipe CI rules, room, price bands |
| `design/gdd/tools-and-gear.md` | R1, R4, Open Questions 1 and 2 | Tool ids; output into tool slots; band for the better drill |
| `design/gdd/building.md` | R3, F6, Open Questions 10 | The workbench piece; Building's rebuild share |
| `design/gdd/stash.md` | R2, R10 | Stashes as sources and targets |
| `design/gdd/home-valley.md` | F3, F4 | The rebuild checks Crafting feeds |
| `design/gdd/save-and-load.md` | R2, R5 | `recipes` part; removed ids |
| `design/gdd/game-data-and-tuning.md` | R2, prototype table | `recipe` kind owned here; prototype drill2 and canister counts |
| `design/gdd/game-concept.md` | Recovery from failure; anti-pillars | Rebuild path; no waiting |
| `design/art/art-bible.md` | Sections 1, 3, 7 | Bench panel, item on the bench |

## Acceptance Criteria

**QA lens applied** (`lens-qa-lead.md`, in-session) against Sections C, D and
E as written: every rule and formula has a criterion, F1 and F3 at a
boundary; criteria 5, 7, 8, 10, 12, 16 and 17 cross into dependencies.

1. **GIVEN** a new game, **THEN** the known recipes are exactly the hammer and
   the basic drill. *(Logic)*
2. **GIVEN** a workbench 2.4 m away, **WHEN** Interact is pressed, **THEN** the
   panel opens; at 2.6 m, Too far. *(Logic)*
3. **GIVEN** 2 rock and 4 stick in the pack, **WHEN** the hammer is crafted,
   **THEN** the pack holds no rock or stick and a tool slot holds the hammer.
   *(Logic)*
4. **GIVEN** 3 stick, **WHEN** the hammer is crafted, **THEN** refused Not
   enough Stick and nothing changes. *(Logic)*
5. **GIVEN** 2 stick in the pack and 2 in a stash 8 m from the bench (rock in
   the pack), **WHEN** the hammer is crafted, **THEN** 2 come from each; with
   the stash 14 m away, Not enough Stick. *(Integration with Stash)*
6. **GIVEN** the tool slots full and a stash in range with room, **WHEN** a
   basic drill is crafted, **THEN** it lands in the stash; with no stash in
   range, refused No room and the inputs remain. *(Logic)*
7. **GIVEN** the pack has held seaglass, verdite and gild, **THEN** the better
   drill is known; with only seaglass and verdite held, it is not. *(Integration
   with Ore & Item Economy's ledger)*
8. **GIVEN** a known better drill, **WHEN** the player dies and loses all ore,
   **THEN** it is still known after the next load. *(Integration with Save &
   Load)*
9. **GIVEN** 8 seaglass, 5 verdite, 2 gild, **WHEN** the better drill is
   crafted, **THEN** they are gone and `tool.drill.better` is in a tool slot.
   *(Logic)*
10. **GIVEN** a better drill carried on a run, **THEN** the at-risk readout
    includes 325 for it. *(Integration with Ore & Item Economy and Pack)*
11. **GIVEN** 1 sunstone and 3 empty pack slots, **WHEN** it is refined,
    **THEN** the pack holds 3 gild. *(Logic)*
12. **GIVEN** 10 gild in a stash in range and 6 empty pack slots, **WHEN**
    Craft several runs `recipe.refine.gild`, **THEN** "Made 10" shows, 6 ochre
    are in the pack and 24 in the stash. *(Integration with Stash)*
13. **GIVEN** 4 gild and room, **WHEN** Craft several runs, **THEN** "Made 4"
    and the batch stops. *(Logic)*
14. **GIVEN** F3, **THEN** the better drill reports 0.215 and the canister
    0.20; a test catalog with the drill at 1 gild fails the Crafting CI test.
    *(Logic)*
15. **GIVEN** a test catalog where the basic drill costs 1 ochre, **THEN** the
    Crafting CI test fails naming it. *(Logic)*
16. **GIVEN** MVP values, **THEN** F2 reports rock 6, stick 8, and Home Valley's
    F3 and F4 with Building's F6 report need 12 rock and 22 stick and about
    53 s. *(Integration with Home Valley and Building)*
17. **GIVEN** a craft accepted, **WHEN** the process is killed at any moment
    after, **THEN** the restarted save holds the inputs or the output, never
    both and never neither. *(Integration with Save & Load)*
18. **GIVEN** a recipe with `out_n` 0, **THEN** the Crafting CI test fails.
    *(Logic)*
19. **GIVEN** the panel open, **WHEN** the workbench falls in a storm, **THEN**
    the panel closes with "The workbench was destroyed in the storm". *(Logic)*
20. **GIVEN** a craft, **THEN** the item shows on the bench for 0.8 s and the
    next craft can be pressed at once. *(Visual)*
21. **GIVEN** the better drill chosen with 7 of 8 seaglass, **THEN** its row
    reads "7 / 8" and Craft is disabled. *(UI)*
22. **GIVEN** an empty profile, **WHEN** a tester gathers, builds a workbench
    and crafts a hammer and a basic drill, **THEN** it takes 5 minutes or less.
    *(Playtest)*

## Open Questions

| # | Question | Owner | Target |
|---|---|---|---|
| 1 | What a canister does and how many may be carried (`canister_carry` 2) are Oxygen's; the recipe makes one per craft. | Oxygen (19) | Oxygen design doc |
| 2 | Prices use Economy's placeholder `H` 600 and success rate 0.7. Re-price at the first Milestone B playtest and run `/balance-check`. | economy-designer | First Milestone B playtest |
| 3 | A teal workbench for later recipes (Building, Open Questions 10); every MVP recipe uses the stick workbench. | Designer | Tier 1a planning |
| 4 | Should unknown recipes be hinted ("Needs teal ore") so the player knows teal is worth bringing home? Not in the MVP. | ux-designer, designer | First playable |
| 5 | The systems index's Depends On for Crafting omits Pack, Save & Load, Input and Session & Authority. | `/map-systems` (producer) | Next systems-index update |
| 6 | Home Valley's F3 and F4 still use provisional 40 rock and 40 stick; they should read Building's F6 plus Crafting's F2 (12 and 22). | Home Valley owner | Next Home Valley revision |
| 7 | Tier 1a gear recipes (suits, pack upgrades) and Economy's lasting-sink candidate (an ore trophy) will add recipes here. | Designer | Tier 1a planning |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

Taken under the designer's standing approval, each the recommended option, each
logged. The designer reviews them at the first playable.

1. Player Fantasy: "Teal into reach", with "Start again from sticks" as its
   floor.
2. Eight MVP recipes: hammer, basic drill, better drill, canister, four
   refine-downs.
3. Better drill 8 seaglass, 5 verdite, 2 gild (0.77 runs); canister 4
   seaglass, 1 ochre (0.12 runs).
4. Crafting is instant.
5. Recipes are known once their ore is first held; valley recipes from the
   start.
6. Costs from the pack, then stashes within 12 m of the bench.
7. Output to the tool slots or pack, else the nearest stash in range, else
   refused before spending.
8. Craft several runs up to 10 in one request.
9. One workbench type for every MVP recipe.
10. Amber share of at least a fifth in tool and canister recipes, checked by
    the Crafting CI test.
