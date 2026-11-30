# Farming

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-30 (gate-concern fixes, cross-GDD review r2: report-only keys apply `restart (report only)` (Info)); 2026-11-29 (save change approved by the designer and made in Save & Load, format version 2)
> **Last Verified**: 2026-11-29
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 5 (Home is the scoreboard), Pillar 2 (Risk is a choice)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-29 — run in-session as a checklist (no agent spawned). Pillar 1 is served by rules: farming's only output is meals, and a meal's only use is a larger health margin on the next run, checked to be worth at least one more bite (F4); the concept's "farming and crafting feed the haul". Pillar 5: plots, planter beds and the cookfire are pieces built and walked past, with crops visibly growing (R1, R2). Pillar 2: the meal is eaten at home and shown on the launch prompt, so the stake is chosen. Anti-pillar "NOT busywork upkeep" held: ripe crops never spoil, nothing needs watering, and nothing comes due (R6). Pillar 3 looked at hardest: health still never comes back during a run (R9); the meal raises the starting margin only. Flagged as a major decision for the designer (Open Questions 1).

## Summary

Farming adds plots to the valley home: the player gathers wild seeds, plants
them in soil plots or ore-built planter beds, and harvests crops that grow on
the play-time clock (also while away on a run) and never spoil. Crops are
cooked at a cookfire into meals; eating a meal at home makes the player
**fed**, which starts the next run with extra health above the normal
maximum. It is a slow, safe, no-upkeep way to raise the stake of a run, and
the first piece of the concept's stay-home path.

> **Quick reference** — Layer: `Feature` · Priority: `Alpha` · Key deps: `Building, Stash, Save & Load, Crafting, Gathering, Health & Damage, Storms`

## Overview

Farming is the concept's "farm plots" in the home and its promise that
"farming and crafting feed the haul". It adds three pieces to Building's
catalog (a **soil plot**, an ore-built **planter bed** and a **cookfire**),
two wild **seed** spots to the valley's margin, two crops and two meals. The
player gathers seeds like rocks and sticks, plants one in a plot, and comes
back to a ripe crop: crops grow on the play-time clock Storms already keeps,
so they grow while the player is out on a run, and a ripe crop waits forever.
Crops are cooked at the cookfire through Crafting into meals.

A meal has one use. Eaten at home, it makes the player **fed**: the next run
starts with extra health above `max_health` (15 for a root stew, 35 for a
glowcap broth). Health still never comes back during a run (Health & Damage,
R8); the meal only raises the margin the player starts with, so it is an
extra bite or two of room for one more seam. The run uses it up whatever the
outcome.

Farming has no upkeep: no watering, no spoiling, no crop that dies of
neglect (anti-pillar). Its one risk is the home's one risk, storms: a plot is
a piece like any other, takes storm damage when it is not under a roof, is
repaired with the hammer, and a plot that falls loses the crop on it.

The player meets it as a garden by the house: plant before launching, come
home to something ripe, cook, eat, launch with a fuller ring. The data layer
they never see: crop and plot definitions, growth times and yields, the fed
bonus, and the checks that each meal is worth a bite and that a small farm
feeds a run.

## Player Fantasy

**"I came home to a harvest."** The farm is the calm half of the game: it
works while the player is away, never punishes them for being away, and
turns what the valley gives into a little more courage on the asteroid.

Framings and their anchor moments:

1. **"It grew while I was out."** *Moment:* the player extracts with a thin
   haul, walks from the ship past the garden, and the two root plots have gone
   from green shoots to fat bulbs with a soft glow at the top. *Asks of the
   design:* growth on the play-time clock, visible stages, no spoilage (R4,
   R6).
2. **"One more bite."** *Moment:* deep in the Far Ridge, five bites taken, the
   ring at 25 of 135; without the broth the fifth bite would have killed
   them. The broth bought the next seam. *Asks:* a fed bonus that is felt (F4: at least one extra bite) and
   shown on the launch prompt and the ring (R8, UI).
3. **"My garden, my home."** *Moment:* a row of amber planter beds under a
   roof beside the stash, glowcaps glowing in the shade. *Asks:* plots that
   are pieces, built from run ore for the better bed, protected by roofs like
   everything else (Pillar 5).

Who it is for: the concept's Submission motivation ("farming and crafting at
home between runs, with no timers") and the designer's stay-home wish, in a
form that still points at the asteroid. What it must not become: a chore
list (watering, weeding, spoilage), a timer that forces the player home, or
a way around a run's danger (anti-pillars; Pillar 3).

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Progression; *Progression/XP/skills* row (game-designer primary;
systems-designer for curves, economy-designer for sinks), with ux-designer
added for the plot interactions.

- **game-designer.** Farming must touch the haul (Pillar 1) or it is a
  separate game; the meal is the bridge. Warns: healing during a run would
  soften every death the CD review protected (Health & Damage, R8); a bonus
  at the start keeps the run's rule intact.
- **systems-designer.** Growth must be a pure function of the saved
  play-time clock and the planting time, so nothing is simulated while the
  home scene is not loaded (ADR-0003: home state is session-level data).
- **economy-designer.** Seeds, crops and meals are worth 0 until a market
  exists; ore enters only through the planter bed (a one-off cost), so the
  farm cannot become an ore faucet.
- **ux-designer.** One Interact plants, one harvests; the plot says what it
  needs ("Needs a seed", "Ripe") so no panel is needed for the common case.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) what food does: **a starting health bonus for the next run**
(chosen; *major*: the concept's "pack food" left the effect open; healing
during a run was rejected to keep Health & Damage's R8); (b) spoilage or
watering: **none** (chosen; anti-pillar); (c) storms and crops: **a plot is a
piece; it can fall, and its crop with it** (chosen; one rule for the home);
(d) where seeds come from: **wild spots in the valley, and one seed back from
every harvest** (chosen; no ore needed to start, the planter bed is where the
haul pays in); (e) crops' worth: **0 until Market & Trading** (chosen; Open
Questions 4); (f) farm state in the save: a new save part (**approved by the
designer on 2026-11-29** and made in Save & Load's format version 2: R12).

**R1. Plots and the cookfire.** Three piece definitions join Building's
catalog (its R3; costs set here, rules Building's):

| Id | Socket | Cost | `storm_resist` / `storm_hp` | Exposure | `plot_tier` | Role |
|---|---|---|---|---|---|---|
| `piece.plot.soil` | Inside, or open ground | 4 rock, 4 stick | 0 / 2 | inside | 1 | Grows tier 1 crops at speed 1.0, yield ×1.0 |
| `piece.plot.bed` | Inside, or open ground | 5 ochre, 3 gild, 2 verdite (worth 225; amber 155, 69%) | 1 / 3 | inside | 2 | Grows every crop at speed 1.5, yield ×1.5 |
| `piece.cookfire.stick` | Inside, or open ground | 6 rock, 4 stick | 0 / 2 | inside | — | Crafting station for meal recipes (R7) |

The bed's cost is `one_off`, priced at 225 / 420 = **0.54 runs** (Economy F4;
inside the one-off band). Plots are `inside` pieces, so (Building, R9) they
take storm damage only when not sheltered: a plot on open ground is never
sheltered (Building, R8), so a garden in the open needs repair after storms,
and a roofed garden does not. Nothing about a plot needs light or water.

**R2. Seeds from the valley.** Home Valley's wild margin gains two kinds of
gather spot (its R4 and R5 rules, regrowth included; counts provisional):
`layout.valley.spot.root.*` (8 spots, `item.seed.rootbulb`, 2 per full spot) along the
meadow edges (the valley has no water), and `layout.valley.spot.glowcap.*` (3 spots, `item.seed.glowcap`, 1 per
full spot) in the shade under the tree line. Gathering's request, lock and
feedback apply unchanged (its R4 to R7; units go into the pack).

**R3. Crops, seeds and meals.** Holdable definitions (Economy, R1), all
`kind: item`, family none, worth 0:

| Id | `stack_max` | Notes |
|---|---|---|
| `item.seed.rootbulb` | 20 | Plants a rootbulb |
| `item.seed.glowcap` | 20 | Plants a glowcap |
| `item.crop.rootbulb` | 20 | Harvested; cooked |
| `item.crop.glowcap` | 20 | Harvested; cooked |
| `item.meal.stew` | 5 | Root stew; eaten (R8) |
| `item.meal.broth` | 5 | Glowcap broth; eaten (R8) |

Crop definitions (owned here, `crop` kind) carry `seed_id`, `crop_id`,
`plot_tier` (the lowest plot tier it grows in), `grow_s` and `base_yield`:

| Crop | `plot_tier` | `grow_s` | `base_yield` | On soil | On a bed |
|---|---|---|---|---|---|
| Rootbulb | 1 | 1,200 (20 min) | 3 | 20 min, 3 | 13 min 20 s, 4 |
| Glowcap | 2 | 2,400 (40 min) | 2 | Refused: "Needs a planter bed" | 26 min 40 s, 3 |

**R4. Planting.** Interact (E) on an empty plot within `bench_reach_m` with a
seed the plot accepts in the pack sends `Plant(plotId, seedId)`. With several
seed kinds in the pack, the highest-tier crop the plot accepts is planted;
the plot's prompt names it ("E  Plant glowcap"). The host checks: At Home
(Session & Authority); the plot standing and empty; reach; the crop's
`plot_tier` ≤ the plot's ("Needs a planter bed"); one seed in the pack
("Needs a seed"). On success one seed leaves the pack (the planting sink),
the plot records the crop and `plantedAtMs` = Storms' `playTimeMs`, and it is
a save point (ADR-0003, Decision 9).

**R5. Growth.** A planted plot is **ripe** when F1 says so. Nothing is
simulated: ripeness is worked out from the saved planting time and the
play-time clock whenever it is asked, at home or when the home scene loads.
The clock counts on runs too (Storms, R1), so crops planted before a launch
grow during the run, including an abandoned run's played time. The plot
shows three stages by the share of growth done: sprout (under 1/3), growing
(under 1), ripe (art: Visual/Audio).

**R6. No upkeep, no spoiling.** A ripe crop stays ripe forever. No watering,
weeding, fertiliser or decay; a crop is never lost except by its plot falling
(R10) or the player removing the plot (R11). Nothing about the farm asks the
player to come home (anti-pillar: no timers that force a run).

**R7. Harvesting.** Interact on a ripe plot ("E  Harvest rootbulb") sends
`Harvest(plotId)`. The host places F2's yield of the crop and **one seed** of
it into the pack (Economy's `Add`, F3 of Economy for how many fit). If the
pack cannot take the whole harvest, it is refused **"No room"** and the crop
stays ripe in the plot: never dropped, never lost. On success the plot is
empty and it is a save point. Harvesting a growing plot is refused ("Not
ripe yet: 6 min").

**R8. Cooking.** Two recipes join Crafting (its R1 format, its R4 and R5
rules), at the cookfire station:

| Id | Cost | Output | Recurrence | Station |
|---|---|---|---|---|
| `recipe.meal.stew` | 4 rootbulb | 1 `item.meal.stew` | `per_run` | `piece.cookfire.stick` |
| `recipe.meal.broth` | 3 glowcap, 2 rootbulb | 1 `item.meal.broth` | `per_run` | `piece.cookfire.stick` |

Neither has ore in its cost, so both are `known_from: start` under
Crafting's R3 as written (only ore makes a recipe known), and the cookfire
lists them from its first use. Worth in and out is 0, so they count toward
no coverage and no price band.

**R9. Eating and being fed.** In the pack panel at home, a meal stack offers
**Eat** (a panel button, Navigate and Confirm or the mouse; no new key
binding). Eating sends `Eat(mealId)`: one meal leaves the pack (the eating
sink) and the player becomes **fed** with that meal (`fed_hp`: stew 15, broth
35). Rules:

- One meal at a time. Eating a meal whose `fed_hp` is not higher than the
  current one is refused: **"Already fed"**. Eating a better one asks once
  ("Replace your stew? Its bonus is lost.") and then replaces it.
- Eating is refused on a run (no pack Eat during a run: health never comes
  back during a run, Health & Damage R8).
- Fed lasts until the next run starts. At the run start, Health & Damage's
  `ResetForRun` sets `hp` to `max_health + fed_hp` (F3) and fed is cleared,
  whatever the run's outcome. An abandoned run clears it too.
- The launch prompt shows **"Fed: +35 health"** under the carry list, or
  "Not fed" when a meal is in the pack or a stash in range and the player has
  not eaten (information, never a refusal: Run Flow R3).

**R10. Storms and plots.** Building's storm rules apply to plots as to any
piece (its R7 to R10): an unsheltered soil plot is damaged by one storm and
falls after two unrepaired; the bed resists a normal storm. When a plot falls,
its crop is lost (a new sink row: "a crop on a fallen plot"); the repair panel
counts damaged plots like other pieces. Storms' preview (its R5) names plots
that would fall ("2 plots would fall") so the player can roof or repair them.

**R11. Removing a plot.** Building's removal (its R6) refuses a plot with a
growing or ripe crop: "Harvest it first" for a ripe crop; for a growing one
the hold asks once more ("The crop will be lost") and then removes it. The
refund is Building's rule for the piece.

**R12. What is saved.** Save & Load's format version 2 (its R2 and R6;
approved by the designer on 2026-11-29) holds this system's `farm` part:
`plots`, keyed by plot piece id (crop id and `plantedAtMs`), and `fed` (a
meal id or none). The `1 → 2` migration writes no plots and not fed. An entry
whose plot piece is gone is dropped at load (Save & Load, R5). New item and
piece ids need no format change.

**R13. What Farming does not do in Alpha.** No animals, no watering or
seasons, no crops on runs, no meals eaten on a run, no healing during a run,
no selling, no fertiliser from ore, no automation (sprinklers, harvesters).

### States and Transitions

A plot's states:

| State | Meaning | Shown |
|---|---|---|
| **Empty** | No crop | Bare tilled soil; prompt "E  Plant [crop]" or "Needs a seed" |
| **Growing** | Planted; F1 not yet true | Sprout or growing stage; prompt "Growing: 6 min" |
| **Ripe** | F1 true | Ripe stage with a soft glow; prompt "E  Harvest [crop]" |
| **Fallen** | The plot fell (storm) or was removed | Leaves the model; any crop is lost |

| From | To | Trigger |
|---|---|---|
| Empty | Growing | `Plant` accepted (R4) |
| Growing | Ripe | `playTimeMs` passes F1's ripe time (derived, not an event in the save) |
| Ripe | Empty | `Harvest` accepted (R7) |
| Growing or Ripe | Fallen | Storm falls the plot (R10), or removal confirmed (R11) |
| Empty | Fallen | Storm or removal |

The player's fed status: **Not fed** → (Eat) → **Fed (meal)** → (Eat a better
meal) → Fed (better meal) → (run start) → **Not fed**.

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Building (11) | Both | Plot and cookfire piece definitions; placement, storm damage, repair, removal, `IsSheltered` | Building owns pieces; this doc sets their costs and plot fields |
| Home Valley (5), Gathering (10) | In | Seed spots and their regrowth; the gather request | Home Valley owns spots; Gathering owns gathering |
| Crafting (13) | Both | Meal recipes at the cookfire station; known-recipe rule | Crafting |
| Ore & Item Economy (4) | Both | Holdable definitions, `Add` and `Remove`; new faucet and sink rows (seed gathering, harvest, planting, eating, crop on a fallen plot) | Economy |
| Storms (14) | In | `playTimeMs` for growth; storms damaging plots through Building; preview naming plots | Storms owns the clock |
| Health & Damage (17) | Out | `fed_hp` at `ResetForRun` (F3) | Health & Damage applies it |
| Run Flow (22) | Out | Fed line on the launch prompt; fed cleared at run start | Run Flow |
| Pack (8) | Both | Seeds, crops and meals in the pack; the Eat button on a meal stack | Pack |
| Save & Load (7) | Out | `farm` part with `plots` and `fed` (R12) | Save & Load (format version 2) |
| Session & Authority (2) | Both | `Plant`, `Harvest`, `Eat` requests; save points | Session & Authority |
| Home HUD & Panels (15), Run HUD (24) | Out | Plot prompts, the fed line on the launch prompt; the health arc above 100% | The HUDs own the look |

## Formulas

F1 to F3 are run-time rules; F4 and F5 are design checks run by CI on the
catalog (F4 fails the build; F5 is printed by the Farm pacing line of
Economy's Ore pacing report, advisory).

### F1. Ripe

The crop_ripe formula is defined as:

`grow_eff_s = grow_s(crop) / speed(plot)`
`ripe = (playTimeMs − plantedAtMs) ≥ 1000 × grow_eff_s`
`stage = sprout if share < 1/3, growing if share < 1, ripe otherwise`, where
`share = (playTimeMs − plantedAtMs) / (1000 × grow_eff_s)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `grow_s` | float, `s` | 60 to 14,400 | data file (crop definition) | Growth time at speed 1: rootbulb 1,200, glowcap 2,400 |
| `speed` | float | 0.5 to 4 | data file (plot piece, `plot_speed`) | Soil 1.0, bed 1.5 |
| `playTimeMs` | int, 64-bit, `ms` | 0 and up | Storms (R1, saved) | Play-time clock; runs on runs, not while closed |
| `plantedAtMs` | int, 64-bit, `ms` | 0 to `playTimeMs` | save (`farm` part, R12) | When the seed was planted |

**Output Range:** ripe true or false; stage one of three.
**Example:** a glowcap on a bed: 2,400 / 1.5 = 1,600 s; planted at 3,000,000
ms, it is ripe at 4,600,000 ms (26 min 40 s of play later); at 3,400,000 ms
the share is 400 / 1,600 = 0.25, a sprout.
**Boundaries:** a `plantedAtMs` above `playTimeMs` (a corrupted save) is
clamped to `playTimeMs` and logged, so the crop restarts rather than ripening
early. 64-bit arithmetic throughout (Storms' clock is 64-bit).

### F2. Harvest yield

The harvest_yield formula is defined as:

`yield = floor( base_yield(crop) × yield_mult(plot) )`, plus `seed_return` (1)
seed of the crop

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `base_yield` | int, `count` | 1 to 10 | data file (crop) | Rootbulb 3, glowcap 2 |
| `yield_mult` | float | 1 to 3 | data file (plot piece, `plot_yield_mult`) | Soil 1.0, bed 1.5 |
| `seed_return` | int, `count` | 0 to 3 | `tuning.farming` | Seeds returned per harvest: 1 |

**Output Range:** 1 to 30 crops, plus the seeds.
**Example:** rootbulb on a bed: floor(3 × 1.5) = floor(4.5) = **4** rootbulb
and 1 seed; glowcap on a bed: floor(2 × 1.5) = **3** and 1 seed.
**Why these numbers.** With one seed back, a plot keeps itself going: wild
spots start a garden, they are not needed to keep it.

### F3. Fed starting health

The fed_start_hp formula is defined as:

`hp_start = max_health + fed_hp(meal)` (0 when not fed)
`share = hp / max_health` (may exceed 1 on a fed run); the one-hit cap
(`one_hit_max_share × max_health`) and the low-health threshold
(`low_health_share × max_health`) stay against `max_health`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `max_health` | int, `hp` | 50 to 300 | Health & Damage (100) | Normal full health |
| `fed_hp` | int, `hp` | 0 to `fed_max_share × max_health` | data file (meal definition) | Stew 15, broth 35 |
| `fed_max_share` | float | 0 to 1 | `tuning.farming` | Largest bonus any meal may give, as a share of `max_health`: 0.5 |

**Output Range:** 100 to 150 with these values.
**Example:** broth: 100 + 35 = **135** at the run start; the one-hit cap
stays 50 hp and low health stays at or below 30 hp.
**Boundaries:** a meal whose `fed_hp` exceeds `fed_max_share × max_health`
fails the catalog check (Game Data & Tuning, R9). Health above 100 is never
restored once lost (Health & Damage, R8).

### F4. A meal is worth a bite (design check)

The meal_bite_margin formula is defined as:

`extra_bites(meal) = ceil( (max_health + fed_hp) / bite_ref ) − ceil( max_health / bite_ref )`
and the check `extra_bites ≥ 1` for every meal

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `bite_ref` | int, `hp` | 1 to 50 | Creature AI (the burrower's bite: 22) | The commonest hit a fed player will take |
| `max_health`, `fed_hp` | as F3 | | | |

**Output Range:** 0 and up (bites); 0 fails the build (a meal that buys
nothing is not worth the farm).
**Example:** stew: ceil(115 / 22) − ceil(100 / 22) = 6 − 5 = **1**; broth:
ceil(135 / 22) − 5 = 7 − 5 = **2**. The better meal buys twice the room.
**Why these numbers.** A bite is what the player counts on a run ("I can take
one more"), so the bonus is checked in bites, not hit points.

### F5. A small farm feeds a run (design check)

The farm_plots_needed formula is defined as:

`plots_needed(meal, crop) = ceil( need(meal, crop) × farm_cycle_s / ( yield × grow_eff_s ) )`, summed over the meal's crops on their best plot

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `need(meal, crop)` | int, `count` | 1 to 20 | data file (meal recipe cost) | Units of the crop one meal needs |
| `farm_cycle_s` | float, `s` | 300 to 3,600 | `tuning.farming` | One home visit plus one run, in play time: 1,200 (a 10 to 15 minute run plus about 5 minutes at home) |
| `yield`, `grow_eff_s` | as F1, F2 | | calculated | On the plot the crop would use |
| `farm_plots_target` | int, `count` | 1 to 12 | `tuning.farming` | Most plots one meal per run should need: 4 |

**Output Range:** 1 and up (plots). Above `farm_plots_target` is printed as a
warning (advisory).
**Example:** a stew every cycle on soil: ceil(4 × 1,200 / (3 × 1,200)) =
ceil(1.33) = **2** soil plots. A broth every cycle: glowcap on a bed,
ceil(3 × 1,200 / (3 × 1,600)) = ceil(0.75) = 1, plus rootbulb on soil,
ceil(2 × 1,200 / (3 × 1,200)) = 1: **2** plots. Both within 4.

## Edge Cases

- **If the pack is full at harvest**: refused "No room"; the crop stays ripe
  (R7). Never dropped.
- **If a plot falls in a storm while the player is on a run**: storms during
  a run resolve at its end (Storms, R8); the plot and its crop are gone when
  the player walks home, and "While you were away" lists "Plot fell (glowcap
  lost)" (Home HUD & Panels' statement).
- **If a crop ripens during a run**: it is simply ripe on return; nothing is
  lost (R6).
- **If the player eats then quits before launching**: fed is saved (R12) and
  kept for the next run.
- **If the player eats, launches, and the launch fails** (a marker write or
  load failure, Run Flow): fed is cleared only once the run starts (Run Flow
  R4's step), so a failed launch keeps it.
- **If the player dies with a meal in the pack**: the meal is carried, so it is
  lost like anything carried (Run Flow, R7). Fed itself was already used at
  the start.
- **If the player tries to eat on a run**: the pack panel shows no Eat button
  during a run; a request is refused (Malformed) and logged.
- **If two seed kinds fit a plot**: the higher-tier crop is planted (R4);
  to plant the lower one, the player moves the other seeds out first. Accepted
  for Alpha (Open Questions 6).
- **If a plot is moved**: pieces are not moved in Building, only removed and
  placed (its R6); R11 applies.
- **If the save holds a crop id the catalog no longer has**: Save & Load's
  R5 removes it; the plot is empty, logged.
- **If the clock goes backwards** (a restored older save): F1's clamp; crops
  restart, never ripen early.
- **Degenerate strategy: a field of beds for broth every run.** Allowed and
  intended: it costs 0.54 runs of ore per bed once, and broth's +35 is capped
  by `fed_max_share`. A fed run is still lost on death.
- **Degenerate strategy: never leaving, only farming.** Possible, and safe;
  it produces nothing but meals in Alpha (worth 0), so no progress without
  runs until a market exists (concept: the stay-home path; Open Questions 4).

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What it needs | Status |
|---|---|---|---|
| Building (11) | Hard | Piece catalog, placement, storm damage, repair, removal, `IsSheltered` | Designed (catalog rows added: Open Questions 3) |
| Stash (12) | Soft | Stashes in range as Crafting sources for cooking; a home for crops | Designed |
| Save & Load (7) | Hard | `farm` part with `plots` and `fed` (R12) | Designed (format version 2 added 2026-11-29) |
| Crafting (13) | Hard | Recipes at a new station type (the cookfire) | Designed (revision requested: R2 says every station is the workbench) |
| Gathering (10), Home Valley (5) | Hard | Seed spots, regrowth, the gather request | Designed (revisions requested: Gathering R1 and Home Valley R10) |
| Storms (14) | Hard | `playTimeMs`; preview listing plots | Designed |
| Health & Damage (17) | Hard | `ResetForRun` with `fed_hp`; share above 1 | Designed (revision requested: R2) |
| Ore & Item Economy (4) | Hard | Holdables, `Add` and `Remove`, new faucet and sink rows | In Review |
| Pack (8) | Hard | Seeds, crops and meals held in the pack (Pack accepts `kind: item` before Alpha); the Eat button on a meal stack in the pack panel | In Review |
| Run Flow (22) | Soft | The fed line on the launch prompt; clearing fed at run start | Designed (revised 2026-11-29) |

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it uses |
|---|---|---|
| Home HUD & Panels (15), Run HUD (24) | Hard | Plot prompts, fed line, the health arc above 100% |
| Market & Trading (35) | Soft (later) | Crops and meals as goods a stay-home player sells |
| Co-op Sessions (32) | Soft (later) | Whose farm and who is fed (the co-op ADR) |

The systems index lists Building, Stash and Save & Load for row 31; Crafting,
Gathering, Home Valley, Storms and Health & Damage are dependencies too (Open
Questions 7).

## Tuning Knobs

### This system's tuning set: `tuning.farming`

| Knob | Type | Default | Min | Max | Step | Unit | Applies | Too low | Too high | Source |
|---|---|---|---|---|---|---|---|---|---|---|
| `seed_return` | int | 1 | 0 | 3 | 1 | count | live | A garden needs constant seed gathering | Seeds pile up; wild spots pointless | F2 |
| `fed_max_share` | float | 0.5 | 0 | 1 | 0.05 | share | restart (catalog check) | Meals cannot buy a bite (F4 fails) | Fed runs ignore danger (Pillar 3) | F3 |
| `farm_cycle_s` | float | 1,200 | 300 | 3,600 | 60 | s | restart (report only) | — | — | F5; a 10 to 15 minute run plus home time |
| `farm_plots_target` | int | 4 | 1 | 12 | 1 | count | restart (report only) | Farming must be tiny | A farm is a chore of many plots | F5 |

### Knobs on definitions

`grow_s`, `base_yield`, `plot_tier` on each crop; `plot_tier`, `plot_speed`,
`plot_yield_mult` and costs on each plot piece; `fed_hp` on each meal; spot
counts and units on Home Valley's seed spots (Game Data & Tuning, R1).
**Apply** (Game Data & Tuning R1, required per field): crop, plot and meal
numbers are `live` in development builds, except `plot_tier` (`restart`: it
gates what a saved plot may hold); a crop already growing keeps the `grow_s`
it was planted with (Game Data & Tuning R12). Seed-spot counts are layout data
(restart-only).

### Knobs owned elsewhere (pointed to)

`max_health`, `one_hit_max_share`, `low_health_share` (Health & Damage);
`bench_reach_m`, `craft_stash_range_m` (Crafting); regrowth (Home Valley);
storm strengths (Storms).

## Visual/Audio Requirements

| Event | Visual | Audio |
|---|---|---|
| Soil plot | A low frame of sticks around dark tilled soil (stick tier look) | — |
| Planter bed | A raised amber-trimmed box (amber tier look, art bible Section 4) | — |
| Growth stages | Sprout: small green shoots. Growing: full leaves. Ripe: rootbulbs swell above the soil with a warm top; glowcaps glow soft teal. Ripe crops are saturated (the visual rule: the most saturated thing is something you could carry home), growing ones muted | A soft rustle when walking past ripe plants |
| Planting, harvesting | Seed drops in with a puff of soil; harvested crops pop up and fly toward the player | Soil thump; a pluck and a soft chime |
| Cookfire | A small stone ring with a pot; flames when a meal is cooked | Crackle near it; a bubbling on cook |
| Eating | The pack panel's meal stack ticks down; a warm pulse on the health icon | A short sip-and-sigh |
| Fed on a run | The health arc shows the part above 100 as a gold overfill segment (Run HUD) | None |

## Game Feel

- **Coming home is rewarding.** Ripe plots are visible from the ship's ramp:
  the glow pulls the player past the garden on the way to the stash.
- **One press per action.** Plant, harvest and cook each take one press;
  nothing holds, nothing waits (anti-pillar).
- **The fed bonus is felt at the start.** The overfill on the ring at the
  landing should be the first thing the player notices, so the meal reads as
  courage, not a number.
- **Calm, never nagging.** No reminders, no "your crops are ready"
  notifications on a run; the garden waits.

## UI Requirements

1. **Plot prompts** (shared interaction prompt): "E  Plant [crop]", "Needs a
   seed", "Needs a planter bed", "Growing: [m] min", "E  Harvest [crop]".
2. **Eat** button on a meal stack in the pack panel at home, with the meal's
   bonus ("+35 health next run"); the replace confirmation (R9).
3. **Fed line** on the launch prompt (R9) only, where the decision to launch
   is made; no fed icon on the home HUD (Home HUD & Panels, Later-tier
   additions).
4. **Health arc above 100%** on the Run HUD: the overfill segment in gold, a
   request to Run HUD (its health arc).
5. **Storm preview** naming plots that would fall (R10), a request to Home
   HUD & Panels' forecast panel.
6. **Screen reader and captions**: plot prompts are text; no farm sound is a
   danger cue, so none is captioned (Accessibility & Options, R4).

## Cross-References

| This doc's rule | Refers to | Their section | File |
|---|---|---|---|
| R1, R10, R11 | Building | R3 (catalog), R6 (removal), R7 to R10 (storms, shelter, repair) | [building.md](building.md) |
| R2 | Home Valley, Gathering | HV R4, R5, R10; Gathering R1, R4 to R7 | [home-valley.md](home-valley.md), [gathering.md](gathering.md) |
| R3 | Ore & Item Economy | R1 (holdables), R10 (faucets and sinks) | [ore-and-item-economy.md](ore-and-item-economy.md) |
| R5, F1 | Storms | R1 (play-time clock), R5 (preview), R8 (storms during a run) | [storms.md](storms.md) |
| R8 | Crafting | R1 to R5 | [crafting.md](crafting.md) |
| R9, F3 | Health & Damage | R2 (`ResetForRun`), R6 (cap), R7 (low health), R8 (no healing) | [health-and-damage.md](health-and-damage.md) |
| R9 | Run Flow | R2 (prompt), R3 (checks), R4 (run start) | [run-flow.md](run-flow.md) |
| R12 | Save & Load | R2, R5, R6 | [save-and-load.md](save-and-load.md) |
| F4 | Creature AI | The burrower's bite | [creature-ai.md](creature-ai.md) |

## Acceptance Criteria

1. **GIVEN** a soil plot and a rootbulb seed in the pack, **WHEN** Interact,
   **THEN** one seed leaves the pack, the plot records rootbulb and the
   current `playTimeMs`, and a save is written. *Logic.*
2. **GIVEN** a soil plot and only a glowcap seed, **WHEN** Interact, **THEN**
   it is refused "Needs a planter bed" and the seed stays. *Logic.*
3. **GIVEN** a glowcap planted on a bed at 3,000,000 ms, **WHEN** ripeness is
   asked at 4,599,999 and 4,600,000 ms, **THEN** false then true; at
   3,400,000 ms the stage is sprout. *Logic.*
4. **GIVEN** a rootbulb planted before a launch, **WHEN** a 15-minute run ends,
   **THEN** the plot shows 15 of 20 minutes grown (stage growing). *Integration.*
5. **GIVEN** a ripe rootbulb on a bed, **WHEN** harvested with room, **THEN** 4
   rootbulb and 1 seed enter the pack and the plot is empty. *Logic.*
6. **GIVEN** a ripe plot and a full pack, **WHEN** harvested, **THEN** refused
   "No room" and the crop stays ripe. *Logic.*
7. **GIVEN** a ripe crop, **WHEN** 10 hours of play pass, **THEN** it is still
   ripe and harvestable. *Logic.*
8. **GIVEN** 4 rootbulb in the pack at a cookfire, **WHEN** Craft on the stew,
   **THEN** a stew is made (Crafting's exchange) and no ore moves. *Logic.*
9. **GIVEN** a broth in the pack at home, **WHEN** Eat, **THEN** the player is
   fed (+35), and at the next run start `hp` is 135 and fed is cleared.
   *Integration.*
10. **GIVEN** fed with broth, **WHEN** Eat on a stew, **THEN** refused "Already
    fed"; **GIVEN** fed with stew, **WHEN** Eat on a broth and the replace is
    confirmed, **THEN** fed becomes broth and one broth leaves the pack.
    *Logic.*
11. **GIVEN** a fed run at 135 hp, **WHEN** a 22 hp bite lands, **THEN** `hp` is
    113, the low-health cue does not show, and the one-hit cap check is still
    against 100. *Logic.*
12. **GIVEN** an unsheltered soil plot with a ripe crop, **WHEN** two
    unrepaired storms resolve, **THEN** the plot falls, the crop is lost, and
    the ledger posts the "crop on a fallen plot" sink. *Logic.*
13. **GIVEN** a soil plot under a roof, **WHEN** a storm resolves, **THEN** it
    takes no damage. *Logic.*
14. **GIVEN** the catalog, **WHEN** the Farming CI test runs, **THEN** F4 gives
    1 for stew and 2 for broth and fails any meal with 0, and any `fed_hp`
    above 50 fails the catalog check. *Logic.*
15. **GIVEN** the Ore pacing report, **WHEN** run, **THEN** the farm line
    prints 2 plots for stew and 2 for broth (F5). *Logic.*
16. **GIVEN** a home with plots at each stage, **WHEN** viewed, **THEN** the
    three stages and a ripe glow are visible. *Visual (screenshot).*
17. **GIVEN** a fed player, **WHEN** the launch prompt opens, **THEN** it reads
    "Fed: +35 health"; on landing the health arc shows the gold overfill.
    *UI (screenshots).*
18. **GIVEN** a failed launch after eating, **WHEN** back at home, **THEN** the
    player is still fed. *Integration.*

## Open Questions

| # | Question | Owner | Due |
|---|---|---|---|
| 1 | **What food does.** This doc makes a meal a starting health bonus for the next run, never healing during a run (a *major* decision on the designer's behalf; the concept's "pack food" left it open). Confirm, or choose oxygen, speed or carry effects instead (each touches other systems' checks: oxygen the run window and Storms' guarantee). | Designer, creative-director | Designer's review at the first playable |
| 2 | ~~**Save schema change.**~~ **Resolved 2026-11-29:** the designer approved it; Save & Load's format version 2 adds the `farm` part (`plots`, `fed`) with a `1 → 2` migration (R12). | Designer, Save & Load | Done |
| 3 | **Catalog rows in other docs.** Building's catalog (three pieces and the plot fields), Crafting's R2 (a second station type), Gathering's R1 and Home Valley's R10 (seed spots), Economy's R10 (five new rows), Health & Damage's R2 (`fed_hp`) and Run Flow's R2 (fed line) need revisions. **Resolved 2026-11-29: Building, Crafting, Gathering, Home Valley, Economy, Health & Damage, Run Flow, Pack, Storms, Run HUD and Home HUD & Panels carry the additions.** | Owners of each | Done |
| 4 | **Stay-home income.** Crops and meals are worth 0; the concept's stay-home player earns only with Market & Trading (system 35) or co-op crews. Whether meals get a worth then is that doc's. **Resolved 2026-11-29: Market & Trading gives crops and meals worth (rootbulb 4, glowcap 10, stew 24, broth 70) and sells them for chits.** | economy-designer | Done |
| 5 | **Rootbulb and glowcap names and look**: provisional; art-director to check against the art bible's palette (glowcap's teal must not read as teal ore). | art-director | Art pass |
| 6 | **Choosing which seed to plant** when two fit: Alpha plants the higher tier; a small choice panel may be wanted after playtests. | ux-designer | After first Alpha playtest |
| 7 | **Index row 31 dependencies**: add Crafting, Gathering, Home Valley, Storms and Health & Damage. **Resolved 2026-11-29: the systems index row lists them.** | producer | Done |
| 8 | **Co-op**: whose farm, and is each player fed separately (the co-op ADR). | Co-op Sessions | Tier 2a |

### Decisions taken on the designer's behalf (2026-11-29, autonomous mode)

1. A meal gives a starting health bonus for the next run; no healing during a run. *Major.*
2. No watering, spoiling or upkeep; ripe crops wait forever.
3. Plots are pieces under Building's storm rules; a fallen plot loses its crop.
4. Seeds come from wild valley spots, with one seed back per harvest.
5. Two crops, two plots (soil and an ore-built bed), one cookfire, two meals.
6. Crops and meals are worth 0 until a market exists.
7. Farm state needs a save change; proposed and left to the designer, who approved it on 2026-11-29 (made in Save & Load's format version 2).
