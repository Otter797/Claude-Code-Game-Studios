# Ship & Destination Map

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-30 (gate-concern fixes, cross-GDD review r2: report-only keys apply `restart (report only)` (Info)); 2026-11-29 (later-tier additions requested by Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-29
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 2 (Risk is a choice), Pillar 5 (Home is the scoreboard), Pillar 4 (Three trades, one fortune)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-29 — run in-session as a checklist (no agent spawned). Pillar 1 is served by rules: a further destination pays more per run only by being more dangerous, and that step is checked in data (F3, F4). Pillar 2: every destination shows calculated richness and danger pips and the best drill it needs before launch (R4, F4); nothing refuses a launch that the player can reach (R6). Pillar 5: the ship's range is built from run ore at the ship and the ship visibly changes with each tier (R7, R8). Pillar 3 untouched: every destination keeps Run Flow's loss rules. No anti-pillar crossed: no fuel, no upkeep, no timers, travel costs no play time (R10).

## Summary

Ship & Destination Map turns the ship in the valley into the fourth progression
track. The ship has a range tier, raised two times in Alpha by fitting upgrades
paid in run ore at the ship; each tier opens a ring of further asteroids on a
destination map. Further destinations are richer and more dangerous, shown
before launch as calculated pips, and the player picks one on the launch
prompt. There is no fuel and no upkeep, and the flight is a short sequence over
the loading time, not a piloted vehicle.

> **Quick reference** — Layer: `Feature` · Priority: `Alpha` · Key deps: `Run Flow, Tools & Gear, Asteroid World, Ore & Item Economy, Crafting, Save & Load`

## Overview

Ship & Destination Map is the concept's fourth progression track: "**Ship**,
which unlocks further and more dangerous destinations". In the MVP the ship
stands in the valley and goes to one asteroid (Run Flow, R1). Alpha gives the
ship a **range tier** (1 to 3) and a **destination map**: rings of asteroids,
one ring per range tier, each asteroid a hand-made layout with Asteroid World's
rules and checks. The player raises the range by fitting **upgrades** at the
ship, paid in run ore through the same exchange Crafting uses (pack first, then
stashes near the ship). Each upgrade changes how the ship looks in the valley.

On the launch prompt the player picks a destination on the map. Each one shows
its **richness** and **danger** as pips worked out from the layout's data, its
leaning towards amber or teal ore, and the best drill its ore needs. Further
destinations pay more per run because they hold more tier 3 ore, and are
dangerous because they hold more dens and longer walks; the run's rules (oxygen,
death, extraction, hunters, storms) are the same everywhere. Nothing refuses a
launch to a destination the ship can reach: the player decides the stake.

There is **no fuel, no upkeep and no travel time**. The flight is a short
lift-off and landing sequence shown over the loading the game already does; the
ship is not piloted in Alpha.

The player meets it as a choice before every run ("the near rock for teal, or
the far ridge for the chance of a pack of sunstone?") and as a goal between
runs ("eleven more tidestone and the ship reaches the outer ring"). The data
layer they never see: destination definitions, range gates, calculated pips,
the upgrade costs priced in runs, and the CI checks that keep each ring richer
and more dangerous than the last.

## Player Fantasy

**"The ship takes me further, and further is worth it if I'm good enough."**
The ship is the thing every haul is slowly turning into. The map is a promise:
the outer ring is visible from the first time it opens, labelled with what the
ship needs to reach it.

Framings and their anchor moments:

1. **"The map is the stake."** *Moment:* the launch prompt open, the forecast
   saying 31 minutes, the cursor resting between the near rock (three danger
   pips) and the ridge (four richness pips, four danger pips, "best ore needs
   the better drill", which the player has). They take the ridge. *Asks of the
   design:* pips that are honest because they are calculated, not authored
   (F4), and a launch prompt that shows the destination with the forecast.
2. **"The ship grew."** *Moment:* the player fits the long-range tanks; two
   cream fuel pods lock onto the hull with a clank, the beacon pulses, and the
   next ring of the map lights up. Walking back from the stash, the ship looks
   different from across the valley. *Asks:* upgrades that change the model
   (Pillar 5: "a workshop you build and stand in"), fitted at the ship, never
   in a menu away from it.
3. **"I know this rock."** *Moment:* the third run to the same teal asteroid,
   the player takes the left gully without thinking, because that is where the
   two tidestone seams are. *Asks:* hand-made layouts that stay the same, with
   one rule set, so what is learned on one asteroid transfers to the next
   (Pillar 2: danger is readable because it behaves the same everywhere).

Who it is for: the concept's Explorers ("new destinations, learning each one's
routes and secrets") and Achievers (a visible ship track). What it must not
become: a fuel economy, a timer, or a gate that stops a player from taking a
risk they can see (anti-pillars: "NOT busywork upkeep", "NOT timers that force
a run").

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Progression; *Progression/XP/skills* row (game-designer primary;
systems-designer for curves, economy-designer for sinks), with ux-designer
added for the map and level-designer for the destinations.

- **game-designer.** One hard gate (range) and one soft line (the drill the
  ore needs); a further destination must be a better bet only for a better
  player. Warns: a drill gate on top of the range gate would stack two locks on
  one choice and refuse launches Run Flow allows.
- **systems-designer.** Reward and danger must both rise per ring, checked in
  data (F3, F4), and every destination must pass Asteroid World's walk-back
  check so Storms' run guarantee still holds (Run Flow, R13).
- **economy-designer.** Upgrades are the largest one-off sinks in the game,
  priced against the best haul reachable before them (F2); each uses one
  family as its main input so both families matter. Warns: fuel per launch
  would be upkeep (anti-pillar) and a tax on every run.
- **ux-designer.** The destination is one row on the launch prompt with
  "Change": the MVP's two presses still launch; the map is one step away and
  never in front of the forecast.
- **level-designer.** New destinations are new hand-made layouts with a
  character (a family leaning, a shape), not the same rock with bigger numbers.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) a piloted, flyable ship or a launch sequence: **a sequence over
the load** (chosen; *major*: the concept lists "the ship as a flyable vehicle",
so piloting is deferred, not dropped; Open Questions 1); (b) fuel per launch:
**none** (chosen; anti-pillar); (c) drill tier as a second gate: **shown, not
enforced** (chosen; Run Flow R3: nothing else refuses a launch); (d) danger by
layout or by per-destination multipliers on creatures: **by layout only**, one
rule set (chosen); (e) show moons and planets as locked markers: **no**, only
trades that exist appear (chosen; no promises the build cannot keep); (f) where
ship state lives: a new save part (**approved by the designer on
2026-11-29** and made in Save & Load's format version 2: R11).

**R1. The ship's range tier.** The ship has a `ship_tier`, an integer from 1
to `ship_tier_max` (3 in Alpha). A new game starts at 1. It never goes down:
the ship cannot be damaged (Run Flow, R1), storms never touch it, and nothing
is lost from it on death. In the MVP the ship is fixed at tier 1 with one
destination; this system adds the rest.

**R2. Destinations.** A destination is a `dest` definition (id `dest.*`; Game Data &
Tuning, R2; owned here) with:

| Field | Type | Meaning |
|---|---|---|
| `id` | string | `dest.*`, fixed once released (Game Data & Tuning, R2) |
| `name` | localised string key | Shown on the map and launch prompt |
| `trade` | enum: `mining` in Alpha | Which trade's run it is; heists and planets add values later (Pillar 4) |
| `range_tier` | int, 1 to `ship_tier_max` | The ship tier needed to reach it (F1) |
| `layout` | layout record id | The hand-made layout Asteroid World loads (its R9); a Game Data & Tuning layout record (its R1, kind `layout`, decided 2026-11-29) |
| `map_angle` | float, degrees | Where it sits on its ring on the map (presentation only) |
| `pacing_haul_worth`, `pacing_success_rate` | int, float | Pacing inputs for F2 and Economy's Ore pacing report (placeholders until measured, as Economy's `H`); never shown |

The pips, family leaning and best-ore tier are **not fields**: they are
calculated from the layout record at authoring time (F4) and baked with it, so
they cannot drift from the content.

**R3. The Alpha destinations.** Four asteroids; names provisional.

| Id | Name | Range tier | Character | Den count (target) | Layout haul `H_ref` (Asteroid World F3) |
|---|---|---|---|---|---|
| `dest.rock.near` | The Near Rock | 1 | The MVP asteroid (Asteroid World's layout), unchanged | 18 | 622 (measured from the layout) |
| `dest.rock.cinder` | Cinder Shelf | 2 | Amber-leaning: wide open shelves, long sightlines, sunstone in the far pits | 22 | 900 (target) |
| `dest.rock.tide` | Tidewall | 2 | Teal-leaning: narrow gullies and caves, tidestone deep in, shorter sightlines | 24 | 900 (target) |
| `dest.rock.far` | The Far Ridge | 3 | Both families; the most tier 3 seams, the darkest Deep, the longest walks inside the limit | 28 | 1,350 (target) |

Two destinations at tier 2 make the first upgrade a choice by need (the family
the player is short of), not only a bigger number. Every layout is authored by
hand and must pass Asteroid World's validation (its R2 to R7 and F1, F2, F3,
F5) on its own; its rules ("Asteroid World's R1, one asteroid") are read per
layout from Alpha (Open Questions 3). All four use the MVP's six ores
(Economy, R2), in both families (Pillar 4: no ore only one destination
yields that nothing else needs).

**R4. Choosing a destination.** Run Flow's launch prompt (its R2) gains one
row, directly under the forecast: **"Destination: [name]  [richness pips]
[danger pips]  [Change]"** (a button, reached with Navigate and Confirm or the mouse like the prompt's other buttons; no new key binding, so Input is unchanged). The row defaults to the last destination
launched to (the Near Rock in a new game). Change opens the **destination
map** (UI Requirements): the rings, every destination the ship can reach, and
the next ring's destinations dimmed with "Needs ship tier N". Picking a
reachable destination and confirming returns to the launch prompt with the row
updated; the forecast, carry list and at risk stay as they were. A
destination's card on the map shows: name, range tier, richness and danger
pips with their words, the family leaning (an amber/teal bar), the best ore
tier with "needs the better drill" when it is tier 3, and the player's best
haul there if any. With only one destination reachable, the row still shows
and Change opens the map (so the next ring is visible from the first run).

**R5. The drill line.** When the chosen destination's best ore tier needs a
drill tier above every drill the player carries (Tools & Gear, F1), the
launch prompt shows, under the destination row, **"Best ore here needs the
better drill"** in the warning style. It is information, never a refusal.

**R6. Launching to a destination.** Run Flow's launch checks (its R3) are
unchanged, plus one that the map already prevents: a destination whose
`range_tier` is above `ship_tier` is refused as Malformed (Session &
Authority, R5) if a request names one. Run Flow's run start (its R4) loads the
chosen destination's layout in step 2 instead of the one asteroid; every other
step is unchanged. The run marker records the destination id (Save & Load's
format version 2, R11), so an abandoned run's statistics name it.

**R7. Upgrades.** An upgrade is an `upgrade` definition (id `upgrade.ship.*`; owned here):
`id`, `name`, `from_tier`, `cost` (id and count pairs, Economy's cost format
with `recurrence: one_off`), and `parts` (the model pieces it adds, R8). Alpha
has two:

| Id | Name | Tier | Cost | Worth | Main family | Price (runs, F2) |
|---|---|---|---|---|---|---|
| `upgrade.ship.tanks` | Long-range tanks | 1 → 2 | 6 sunstone, 6 gild, 3 tidestone | 720 + 210 + 360 = 1,290 | amber (930 of 1,290, 72%) | 1,290 / 420 = **3.07** |
| `upgrade.ship.drive` | Deep-range drive | 2 → 3 | 8 tidestone, 10 verdite, 4 sunstone | 960 + 350 + 480 = 1,790 | teal (1,310 of 1,790, 73%) | 1,790 / 540 = **3.31** |

Both need tier 3 ore, so the better drill comes before the first upgrade (the
drill is the MVP's progression; the ship follows it). The tanks are amber
(structural: the hull, Economy R2) and the drive teal (technical), so each
family has a large one-off use beyond the home. Costs are provisional until
`/balance-check`.

**R8. Fitting an upgrade.** Interact on the ship's ramp opens the launch
prompt; its **Ship** button (a fourth button beside Launch and Stay) opens the **ship panel**: the current tier, the
next upgrade with its cost as "have / need" per input (counting the pack and
every stash within `craft_stash_range_m` of the ship, as Crafting's R4 does
for a bench), and **Fit**. Fit asks once more ("Fit Long-range tanks? This
uses 1,290 worth of ore." Confirm / Back), because it is the largest spend in
the game and cannot be undone. Then the host checks, in order:

1. **Session.** At Home only, with no waited write pending (Session &
   Authority).
2. **Next tier.** The upgrade's `from_tier` equals `ship_tier`; otherwise
   Malformed.
3. **Reach.** The player within the ship's interaction reach (Run Flow's
   ramp prompt).
4. **Exchange.** Economy's `Exchange` with the cost, no output, and sources:
   the player's pack first, then each stash within `craft_stash_range_m` of
   the ship, nearest first (ties by piece id). Refusal: **Not enough [item]**
   (the first missing input); nothing is taken.

On success the cost goes to the new **ship upgrade sink** (Economy, R10 gains
the row), `ship_tier` rises by 1, and it is a save point (ADR-0003,
Decision 9). Fitting is instant (anti-pillar: no waiting). The new parts
appear on the ship with a short presentation (Visual/Audio), and the map's
next ring lights up the next time it opens, with a "New" badge on each
destination not yet launched to.

**R9. The ship shows its tier.** Each upgrade's `parts` add pieces to the
ship's model in the valley and on every asteroid's landing area: tier 2 adds
two cream fuel pods along the hull; tier 3 adds a drive ring at the stern and
a second beacon light. The ship stays the only straight-edged made thing in
the valley besides the player's pieces (art bible, Section 6). Pillar 5: the
ship's range is seen from across the valley, not read in a menu.

**R10. No fuel, no upkeep, no travel time.** Launching costs nothing beyond
Run Flow's stake. No destination takes longer in play time to reach: range is
a gate, not a distance cost. The flight is a **sequence** shown during Run
Flow's Launching and Ending states (Session & Authority loads behind it): the
ship lifts off, crosses a short stretch of sky and belt, and lands at the
layout's landing point; on extraction it lifts off from the asteroid and
lands in the valley. Its length is F5: never shorter than `flight_min_s` (so
it reads), and otherwise exactly the load time, so it adds no waiting. Any
press skips the part of it beyond the load. With Reduce motion on, it is a
still card of the ship and the destination's name.

**R11. What is saved.** Save & Load's format version 2 (its R2 and R6;
approved by the designer on 2026-11-29) holds this system's `ship` part:
`tier` (int), `destination` (the last destination id), and `launched` (the
ids launched to at least once, for the "New" badge and the best-haul line);
the run marker's `destination` field; and `stats.bestHaulByDestination`. The
`1 → 2` migration writes tier 1, the Near Rock and an empty list, and copies
the version 1 best haul to the Near Rock. This system maps the part to and
from its model; Save & Load owns the framing and the migration.

**R12. What this system does not do in Alpha.** No piloting, no fuel, no
travel time, no per-destination creature or oxygen multipliers, no new ores,
no moons or planets on the map, no destination that changes between runs
(seeded variation stays Asteroid World's Open Questions 7), and no way to
move or damage the ship.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Other trades (Tier 2b and 3).** `trade` gains `heist` and `planet`. F3 and
  F4 compare destinations **within one trade**: for heists the danger count
  `D_d` is the number of wardens at security level 0, for planets dens plus 5
  for the boss. A heist card shows "Heist" and its warden count; a planet card
  shows "Boss" when the layout has one. Which rings moons and planets sit on is
  still Open Questions 5.

### States and Transitions

The ship's tier is a counter, not a state machine: it moves 1 → 2 → 3 by R8
and never back. The destination choice lives inside Run Flow's run states:

| Run state (Run Flow) | Ship & Destination Map's part |
|---|---|
| **Home** | The ship shows its tier's parts; Interact on the ramp opens the prompt |
| **Prompt** | Destination row and drill line shown (R4, R5); Change opens the **Map** sub-panel; Ship opens the **Ship panel** |
| Prompt → Map | The Change button. Back or a confirmed pick returns to Prompt |
| Prompt → Ship panel | The Ship button. Back returns to Prompt; Fit → confirm → R8's checks |
| **Launching** | The lift-off sequence over the load (R10, F5); the chosen layout loads (R6) |
| **Out**, **Dead** | Nothing from this system (the ship stands at the landing point with its parts) |
| **Ending** | The return sequence over the load (R10, F5) |

| Ship tier | Destinations reachable | How it changes |
|---|---|---|
| 1 | The Near Rock | Fit Long-range tanks |
| 2 | + Cinder Shelf, Tidewall | Fit Deep-range drive |
| 3 | + The Far Ridge | None in Alpha (`ship_tier_max` 3) |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Run Flow (22) | Both | Out: the chosen destination for R4's run start, the destination row and drill line on the launch prompt, the flight sequences. In: run states, launch request, run end | Run Flow owns the run; this system owns the choice |
| Asteroid World (16) | Both | Out: which layout to load. In: each layout record and its baked pips, family share, best ore tier (F4), and its validation | Asteroid World owns layouts and their checks |
| Tools & Gear (9) | In | Drill tiers carried, for the drill line (R5; its F1) | Tools & Gear |
| Ore & Item Economy (4) | Both | Out: upgrade costs (one-off), the ship upgrade sink row. In: `Exchange`, worth, `H_attempt` for F2 | Economy owns containers, sinks and the pacing report |
| Crafting (13) | In (rule) | The source rule: pack, then stashes within `craft_stash_range_m`, nearest first | Crafting owns the rule; this system reuses it |
| Save & Load (7) | Out | `ship` part, run marker `destination`, per-destination best haul (R11) | Save & Load (format version 2) |
| Session & Authority (2) | Both | Requests (pick destination, fit upgrade), Malformed refusals, save points, Launching and Ending states | Session & Authority |
| Storms (14) | None directly | Every layout passes the walk-back check, so `max_run_s` and the run guarantee hold everywhere (F3's precondition) | Storms |
| Hunter Escalation (23), Creature AI (20) | None directly | Same rules on every layout; dens and rise points come from each layout | Their docs |
| Home HUD & Panels (15) | Out | Destination row, map sub-panel, ship panel content | Home HUD & Panels owns the look |
| Visual Feedback & Lighting (25), Audio (26) | Out | Ship parts, fit presentation, flight sequence events | Their docs |
| First-Run Guidance (28) | Out | A request for one tip when the second ring opens (Open Questions 8) | First-Run Guidance |
| Accessibility & Options (29) | In | Reduce motion (still card), screen reader text for the map | Accessibility & Options |

## Formulas

F1 is a run-time rule; F2 to F4 are design checks computed at authoring time
and printed or enforced by CI; F5 is presentation timing. Values marked
placeholder wait for real hauls, as Economy's `H` does.

### F1. Reachable

The ship_reachable formula is defined as:

`reachable(d) = range_tier_d ≤ ship_tier`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `range_tier_d` | int, `count` | 1 to `ship_tier_max` | data file (destination definition) | Ship tier destination `d` needs |
| `ship_tier` | int, `count` | 1 to `ship_tier_max` | save (`ship.tier`, R11) | The ship's current tier |

**Output Range:** true or false.
**Example:** ship tier 2, Tidewall (range 2): 2 ≤ 2, reachable; the Far Ridge
(range 3): 3 ≤ 2 is false, shown dimmed with "Needs ship tier 3".
**Boundaries:** a catalog destination with `range_tier` above `ship_tier_max`
fails the catalog check (Game Data & Tuning, R9), so every destination is
reachable once the ship is at its top tier.

### F2. Upgrade price in runs (design check)

The ship_upgrade_price formula is defined as:

`H_attempt_d = pacing_haul_worth_d × pacing_success_rate_d`
`best_before(n) = max over destinations d with range_tier_d ≤ n − 1 of H_attempt_d`
`price(upgrade to n) = Σ (count × worth) over the upgrade's cost / best_before(n)`
and the check `ship_price_min_runs ≤ price ≤ ship_price_max_runs`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `pacing_haul_worth_d` | int | 100 to 5,000 | data file (destination definition, pacing field; placeholder) | Expected worth of one successful run there. For the Near Rock it is Economy's `pacing_haul_worth` (600); for the others it starts at the layout's `H_ref` (F3) rounded, until measured |
| `pacing_success_rate_d` | float | 0.1 to 1 | data file (destination definition, pacing field; placeholder) | Share of runs there that extract: 0.7, 0.6, 0.6, 0.5 by ring |
| `n` | int | 2 to `ship_tier_max` | the upgrade's `from_tier` + 1 | The tier the upgrade reaches |
| `count`, `worth` | int | as Economy F4 | data file | One input of the cost |
| `ship_price_min_runs`, `ship_price_max_runs` | float | 0.5 to 10 | `tuning.ship` | The band: 2.0 to 4.0 runs |

**Output Range:** 0 and up (runs). Outside the band is reported by Economy's
Ore pacing report (advisory, never fails the build: "helpers emit
observations, never verdicts").
**Example:** Long-range tanks: 1,290 / (600 × 0.7) = 1,290 / 420 = **3.07
runs**. Deep-range drive: the best destination before tier 3 is a ring 2
asteroid, 900 × 0.6 = 540; 1,790 / 540 = **3.31 runs**. Both in the band.
**Why these numbers.** An upgrade is priced against the best run the player
can already take, so the second upgrade is bigger in ore but about the same
number of runs: each ring costs roughly three good runs to leave. Economy's
one-off band is 0.5 to 3 runs; an upgrade is allowed slightly more because it
opens a ring, the largest step in the game. The two together add about 6.4
runs to Economy's `ceiling_runs`, inside its 15 to 30 run range once the
MVP's costs are summed (Open Questions 6). F4 of Economy (the yield price)
applies as well: an upgrade's scarcest ore may take more runs than its worth
suggests, and the pacing report prints both.

### F3. Each ring pays more and is more dangerous (design check)

The destination_reward_step formula is defined as:

`for each ring r ≥ 2: min over d in r of H_ref_d ≥ min_reward_step × max over d in r − 1 of H_ref_d`
`and min over d in r of D_d > max over d in r − 1 of D_d`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `H_ref_d` | float | 0 to 5,000 | calculated (Asteroid World F3, on destination `d`'s layout) | The layout's reference haul: pack slots × Σ zone visit share × zone average worth |
| `D_d` | int, `count` | 0 to 100 | calculated (dens in the layout record) | The layout's den count |
| `min_reward_step` | float | 1.05 to 3 | `tuning.ship` | Smallest richness step between rings: 1.3 |
| `r` | int | 2 to `ship_tier_max` | destination `range_tier` | A ring |

**Output Range:** pass or fail. Fails the Ship CI test (a build check: a ring
that is not richer or not more dangerous breaks the reason the ship exists).
**Example:** ring 1 the Near Rock, `H_ref` 622, 18 dens; ring 2 targets 900
and 900 with 22 and 24 dens: 900 ≥ 1.3 × 622 = 808.6, and 22 > 18, pass.
Ring 3 the Far Ridge, target 1,350 with 28 dens: 1,350 ≥ 1.3 × 900 = 1,170,
and 28 > 24, pass.
**Precondition:** every layout separately passes Asteroid World's walk-back
check (`asteroid_walk_back`: the furthest seam's walk home is at most a third
of the tank), so no destination's run is longer than Run Flow's `max_run_s`
allows and Storms' run guarantee (its R9) holds everywhere. The Far Ridge is
larger and harder by more dens and darker zones, never by a longer walk than
that limit.

### F4. Richness and danger pips

The destination_rating_pips formula is defined as:

`rich_pips_d = clamp( round( 5 × H_ref_d / H_ref_max ), 1, 5 )`
`danger_pips_d = clamp( round( 5 × D_d / D_max ), 1, 5 )`
`lean_d = share_amber_d` (Asteroid World F3), shown as a bar from teal to amber
`best_tier_d = max ore tier over the layout's seams`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `H_ref_d`, `D_d` | as F3 | | calculated | Destination `d`'s reference haul and den count |
| `H_ref_max`, `D_max` | float, int | > 0 | calculated | The largest over every destination of the same `trade` in the catalog |
| `share_amber_d` | float | 0 to 1 | calculated (Asteroid World F3) | Amber's share of the layout's expected haul worth |
| `best_tier_d` | int | 1 to 3 | calculated | Highest ore tier in the layout; tier 3 shows "needs the better drill" |

**Output Range:** 1 to 5 pips each; lean 0 to 1; best tier 1 to 3. `round`
is half away from zero.
**Example:** the Near Rock: 5 × 622 / 1,350 = 2.30 → **2** richness; 5 × 18 /
28 = 3.21 → **3** danger. Cinder Shelf: 5 × 900 / 1,350 = 3.33 → **3**; 5 × 22
/ 28 = 3.93 → **4**. Tidewall: 3 and 5 × 24 / 28 = 4.29 → **4**. The Far
Ridge: **5** and **5**.
**Why calculated.** Pips are baked from the layout record, never typed by
hand, so a layout edit that adds dens raises the danger shown (Pillar 2:
"Danger is always readable"). They compare destinations of one trade with
each other; a new destination can shift the others' pips, which is accepted
and noted on the release's change list.

### F5. Flight sequence time

The flight_sequence_time formula is defined as:

`t_seq = max( flight_min_s, t_load )`, and a press after `t_load` ends it at once

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `t_load` | float, `s` | 0 to 60 | measured (Session & Authority's scene load, behind "Saving…" and the load) | How long the write and scene load take |
| `flight_min_s` | float, `s` | 0.5 to 6 | `tuning.ship` | Shortest the sequence plays so it reads: 2.0 |

**Output Range:** `flight_min_s` to 60 s.
**Example:** a 3.4 s load shows 3.4 s of flight; a 0.8 s load shows 2.0 s,
or 0.8 s if the player presses after the load.
**Boundaries:** the sequence never holds the game after the load except for
the `flight_min_s` floor, and a press removes even that. A failed load
follows Run Flow's Launching → Home failure; the sequence stops and the
message shows.

## Edge Cases

- **If a fit is refused because ore sits in a stash just beyond
  `craft_stash_range_m`**: "Not enough [item]" names the first missing
  input; the have / need line counted only what was in range, so the panel
  already showed the shortfall before Fit.
- **If the player fits with haul in the pack**: the pack is drawn from first,
  as Crafting does; the confirmation names the total worth spent, and the
  have / need list shows "from pack" and "from stashes" counts per input.
- **If a storm resolves at home while the ship panel is open**: it never
  touches the ship (Run Flow, R1). If it empties an unsheltered stash in
  range, the have / need list updates, and a Fit after it counts only what
  is left.
- **If the save names a destination the catalog no longer has**: Save & Load's
  R5 handles retired ids; the destination falls back to `dest_default` (the
  Near Rock), logged. A retired id in `launched` is dropped.
- **If the save's ship tier is above `ship_tier_max`** (a data change lowered
  it): clamped to `ship_tier_max`, logged; nothing is refunded (no tier was
  lost to the player's knowledge: every destination stays reachable).
- **If the chosen layout fails to load**: Run Flow's Launching → Home failure
  with the message; the run marker is cleared by Session & Authority's
  existing rule; nothing is lost.
- **If the player opens the map with nothing new reachable**: the map still
  shows the next ring dimmed; at `ship_tier_max` every ring is lit and no
  "Needs" label shows.
- **If the player carries no drill at all**: the drill line shows only for
  a destination whose best ore is tier 3; Run Flow's "No drill" in the carry
  list already covers the rest.
- **If a request names an unreachable destination** (a modified client or a
  bug): Malformed (Session & Authority, R5); the prompt keeps the last valid
  destination.
- **If an abandoned run's marker has no destination** (a version 1 marker
  read after the migration): the statistics treat it as the Near Rock.
- **If a destination's pips change after a data update**: the map shows the
  new values; nothing in the save stores pips.
- **Degenerate strategy: farming the Near Rock forever.** Allowed; it is the
  safest and poorest, and F3 makes every further ring richer. The player
  decides the stake (Pillar 2).
- **Degenerate strategy: fitting the drive with ore from the Far Ridge.**
  Impossible: the Far Ridge needs tier 3; the drive's tidestone comes from
  Tidewall or the Near Rock.
- **Co-op (later):** whose ship it is follows the co-op ADR (systems index,
  row 32, blocked); in Alpha the ship is the host profile's, like the home.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What it needs | Status |
|---|---|---|---|
| Run Flow (22) | Hard | Launch prompt, run start step 2, Launching and Ending states, run marker | Designed (revision requested: Open Questions 4) |
| Asteroid World (16) | Hard | Layout records per destination; F1 walk-back and F3 `H_ref`, `share_amber`; validation per layout | Designed (revision requested: Open Questions 3) |
| Tools & Gear (9) | Hard | Drill tiers carried; F1 | Designed |
| Ore & Item Economy (4) | Hard | `Exchange`, worth, cost format, sink table row, Ore pacing report | In Review |
| Crafting (13) | Soft | The source rule and `craft_stash_range_m` | Designed |
| Save & Load (7) | Hard | The `ship` part, marker field and best haul by destination (R11) | Designed (format version 2 added 2026-11-29) |
| Session & Authority (2) | Hard | Requests, Malformed, save points, load states | In Review |
| Game Data & Tuning (1) | Hard | `dest` and `upgrade` kinds; `tuning.ship`; catalog checks | In Review |

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it uses |
|---|---|---|
| Home HUD & Panels (15) | Hard | Destination row, map sub-panel, ship panel |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Ship parts, fit and flight sequences |
| First-Run Guidance (28) | Soft | The second-ring tip (revised 2026-11-29) |
| Stealth & Guard AI (33), Melee Combat & Bosses (34) | Soft (later) | `trade` values for moons and planets on the map |

The systems index lists only Run Flow and Tools & Gear for row 30; Asteroid
World, Ore & Item Economy and Save & Load are hard dependencies too (Open
Questions 7).

## Tuning Knobs

### This system's tuning set: `tuning.ship`

| Knob | Type | Default | Min | Max | Step | Unit | Applies | Too low | Too high | Source |
|---|---|---|---|---|---|---|---|---|---|---|
| `ship_tier_max` | int | 3 | 1 | 5 | 1 | count | restart | Fewer rings than the catalog names (catalog check fails) | Tiers with nothing to reach | Alpha has three rings |
| `ship_price_min_runs` | float | 2.0 | 0.5 | 10 | 0.1 | runs | restart (report only) | An upgrade is a trivial purchase | — | F2; a ring should cost several good runs |
| `ship_price_max_runs` | float | 4.0 | 1 | 10 | 0.1 | runs | restart (report only) | — | The next ring feels out of reach | F2 |
| `min_reward_step` | float | 1.3 | 1.05 | 3 | 0.05 | share | restart (CI) | A further ring is not worth its danger | Layouts must be extreme; little room | F3; Tools & Gear uses 1.5 for drill speed |
| `flight_min_s` | float | 2.0 | 0.5 | 6 | 0.1 | s | live | The flight flashes by unread | Adds waiting (anti-pillar) | F5 |
| `dest_default` | id | `dest.rock.near` | — | — | — | — | restart | — | — | R4, Edge Cases |

### Knobs on definitions

`range_tier`, `layout`, `map_angle`, `pacing_haul_worth`,
`pacing_success_rate` on each `dest`; `cost` and `parts` on each
`upgrade` (Game Data & Tuning, R1: one thing's numbers live on it).
**Apply** (Game Data & Tuning R1, required per field): `range_tier`,
`map_angle` and the pacing fields are `next_run` (a run in progress keeps the
destination it launched to); `layout` is a reference (frozen); upgrade `cost`
is `live` and `parts` `restart` (saved ship progress counts against it).

### Knobs owned elsewhere (pointed to)

`craft_stash_range_m` (Crafting), `max_run_s` and `safe_radius` (Run Flow),
`return_share_max` and zone visit shares (Asteroid World), worth (Economy),
Reduce motion (Accessibility & Options).

## Visual/Audio Requirements

| Event | Visual | Audio |
|---|---|---|
| The ship at each tier | Tier 1 as MVP; tier 2 adds two cream fuel pods along the hull; tier 3 adds a stern drive ring and a second beacon light. Straight-edged, cream and slate (art bible, Sections 4 and 6) | The hum near the ramp gains a lower layer per tier (Audio, Ship row) |
| Fitting an upgrade | 2 s: ore icons fly from the player toward the hull, the new part slides into place, the beacon pulses once (Reduce motion: the part simply appears) | Clank, seal, a rising tone |
| Lift-off and landing (F5) | The ship lifts, the valley or asteroid falls away, a short belt crossing, the landing at the ramp. Reduce motion: a still card with the ship and the destination name | Door seal, engine swell, lift-off (Audio, Ship row); a landing thump |
| Map | A slate chart: the home world at the centre, three thin rings, destinations as cream markers; locked rings dimmed to 40% with their label | Panel open and close as Home HUD & Panels; a soft tick on selection |
| "New" badge | A small cream dot on a destination not yet launched to | None |

No new colour is introduced: richness pips use Haul Amber, danger pips Threat
Magenta's outline style as text-backed icons, so neither relies on colour
alone (Accessibility & Options, R5).

## Game Feel

- **The map is quick.** Opening it, picking and returning takes three presses
  at most; the last destination is remembered so most launches stay the MVP's
  two presses (Interact, Launch).
- **The fit is a moment.** The confirmation, the clank and the part appearing
  should feel like the end of a project, the payoff of three runs; the next
  ring lighting on the map is the reward's second beat.
- **The flight is a breath, not a wait.** It covers loading and nothing else;
  it is where the stake sinks in on the way out and the relief on the way
  back.
- **A new rock feels new and readable.** The first landing on Tidewall should
  feel unfamiliar in shape and familiar in rules: the same creatures, the same
  oxygen, the same exit at the ramp.

## UI Requirements

1. **Destination row** on the launch prompt (R4), under the forecast and
   never above it (art bible, Section 7: the forecast first), with name,
   richness and danger pips with words ("Rich 3, Danger 4"), and a Change
   button.
2. **Drill line** (R5) in the warning style under the row when it applies.
3. **Map sub-panel**: rings, markers, a card for the selected destination
   (name, ring, pips with words, family bar labelled "Mostly amber" / "Mixed"
   / "Mostly teal", best ore and drill note, best haul here, "New").
   Navigate moves between reachable markers in ring order; locked markers can
   be selected to read their card, but Confirm on one does nothing and the
   card says "Needs ship tier N". Back returns without changing the choice.
4. **Ship panel**: the ship's tier, the next upgrade's name, a picture of the
   part, its cost as have / need per input with ticks, "from pack / from
   stashes" counts, Fit, and the confirmation line (R8). At top tier: "The
   ship is at its best range" (Alpha).
5. **Screen reader**: every marker's card is one text line ("Tidewall, ring 2,
   rich 3 of 5, danger 4 of 5, mostly teal, best ore needs the better drill,
   reachable"), for Accessibility & Options' menu screen reader (its R11).
6. **Localisation**: destination names and every line here are string keys;
   pips always carry their numbers as text.

## Cross-References

| This doc's rule | Refers to | Their section | File |
|---|---|---|---|
| R1, R6, R10 | Run Flow | R1 (the ship), R2 (prompt), R3 (checks), R4 (run start), states | [run-flow.md](run-flow.md) |
| R2, R3, F3, F4 | Asteroid World | R1, R5, R9; F1, F3; Open Questions 7 | [asteroid-world.md](asteroid-world.md) |
| R5 | Tools & Gear | F1 (`can_mine`), drill table | [tools-and-gear.md](tools-and-gear.md) |
| R7, R8, F2 | Ore & Item Economy | R2 (families), R6 (`Exchange`), R10 (sinks, one-off), F4 (price in runs) | [ore-and-item-economy.md](ore-and-item-economy.md) |
| R8 | Crafting | R4 (sources, `craft_stash_range_m`) | [crafting.md](crafting.md) |
| R11 | Save & Load | R2 (parts), R5 (retired ids), R6 (migrations) | [save-and-load.md](save-and-load.md) |
| F3 | Storms | R9 (run guarantee) | [storms.md](storms.md) |
| R10, UI 5 | Accessibility & Options | Reduce motion, R11 (menu screen reader) | [accessibility-and-options.md](accessibility-and-options.md) |
| UI 1 to 4 | Home HUD & Panels | Panel frame and prompt | [home-hud-and-panels.md](home-hud-and-panels.md) |
| R9 | Art bible | Sections 4, 6, 7 | [art-bible.md](../art/art-bible.md) |

## Acceptance Criteria

1. **GIVEN** a new game, **WHEN** the launch prompt opens, **THEN** the
   destination row reads the Near Rock with its pips, below the forecast.
   *Logic + UI (screenshot).*
2. **GIVEN** ship tier 1, **WHEN** the map opens, **THEN** the Near Rock is
   selectable, Cinder Shelf and Tidewall are dimmed with "Needs ship tier 2",
   and Confirm on a dimmed marker changes nothing. *Logic + UI.*
3. **GIVEN** F1, **WHEN** tested for ship tiers 1 to 3 against every
   destination, **THEN** reachable is exactly `range_tier ≤ ship_tier`.
   *Logic.*
4. **GIVEN** a launch request naming the Far Ridge at ship tier 2, **WHEN**
   processed, **THEN** it is Malformed and no marker is written. *Logic.*
5. **GIVEN** a chosen destination, **WHEN** a run starts, **THEN** that
   destination's layout loads in Run Flow's step 2 and every other run-start
   step happens in its usual order. *Integration.*
6. **GIVEN** the pack and stashes in range hold the tanks' cost, **WHEN** Fit
   is confirmed, **THEN** exactly 6 sunstone, 6 gild and 3 tidestone leave
   the containers (pack first, then nearest stash), `ship_tier` becomes 2, the
   ship upgrade sink posts 1,290 worth, and a save is written. *Logic.*
7. **GIVEN** one gild short, **WHEN** Fit is confirmed, **THEN** it is refused
   "Not enough Gild" and nothing is taken. *Logic.*
8. **GIVEN** a stash holding the missing sunstone 1 m beyond
   `craft_stash_range_m`, **WHEN** the ship panel opens, **THEN** have / need
   shows the shortfall and Fit is refused. *Logic.*
9. **GIVEN** ship tier 2, **WHEN** the valley is viewed, **THEN** the fuel
   pods are on the ship; at tier 3 the drive ring and second beacon too.
   *Visual (screenshot).*
10. **GIVEN** the catalog, **WHEN** the Ship CI test runs, **THEN** F3 passes
    for every ring, every destination's layout passes Asteroid World's
    validation, and a destination with `range_tier` above `ship_tier_max`
    fails the catalog check. *Logic.*
11. **GIVEN** a layout fixture with 18 dens and `H_ref` 622 and a catalog
    maximum of 28 dens and 1,350, **WHEN** F4 runs, **THEN** it gives 2
    richness pips and 3 danger pips. *Logic.*
12. **GIVEN** the Ore pacing report, **WHEN** run, **THEN** it prints 3.07 runs
    for the tanks and 3.31 for the drive (F2) and flags any upgrade outside
    2.0 to 4.0. *Logic.*
13. **GIVEN** a chosen destination with tier 3 ore and only the basic drill
    carried, **WHEN** the prompt shows, **THEN** "Best ore here needs the
    better drill" appears and Launch still works. *Logic + UI.*
14. **GIVEN** a load of 0.8 s, **WHEN** launching, **THEN** the sequence lasts
    2.0 s, or 0.8 s if a press comes after the load; **GIVEN** a load of
    3.4 s, **THEN** 3.4 s. *Integration.*
15. **GIVEN** Reduce motion on, **WHEN** launching, **THEN** a still card shows
    instead of the flight, for the same time. *UI (screenshot).*
16. **GIVEN** a save naming a retired destination id, **WHEN** loaded, **THEN**
    the destination is the Near Rock and the log names the id. *Logic.*
17. **GIVEN** the last launch went to Tidewall, **WHEN** the prompt next
    opens, **THEN** the row reads Tidewall and Interact then Launch starts a
    run there in two presses. *Integration.*
18. **GIVEN** the screen reader on, **WHEN** a marker is selected, **THEN** its
    card is read as one line with ring, pips as numbers, lean, drill note and
    whether it is reachable. *UI.*

## Open Questions

| # | Question | Owner | Due |
|---|---|---|---|
| 1 | **A flyable ship.** The concept lists "the ship as a flyable vehicle" as a post-MVP feature. This doc makes the flight a sequence over the load and defers piloting (a *major* decision on the designer's behalf). Should a later tier add piloting, and what would it be for (Pillar 1: it must touch the haul)? | Designer, creative-director | Designer's review at the first playable |
| 2 | ~~**Save schema change.**~~ **Resolved 2026-11-29:** the designer approved it; Save & Load's format version 2 adds the `ship` part, `runMarker.destination` and `stats.bestHaulByDestination` with a `1 → 2` migration (R11). | Designer, Save & Load | Done |
| 3 | **Asteroid World per layout.** Its R1 ("exactly one asteroid") and validation must be read per destination layout; three new layouts (Cinder Shelf, Tidewall, the Far Ridge) need authoring and the F3 targets checking against their real `H_ref`. Also overlaps Tier 1a's "several asteroids" (concept, Scope Tiers). **Partly resolved 2026-11-29: Asteroid World now reads its rules and validation per layout and records the three layouts' targets (its later-tier additions); the layouts themselves still need authoring and measuring.** | level-designer, Asteroid World | Layout authoring |
| 4 | **Run Flow revision.** R2 gains the destination row, drill line and Ship button; R4 step 2 loads the chosen layout; the marker carries the destination. **Resolved 2026-11-29: Run Flow's later-tier additions carry the destination row, drill line, Ship button, layout load and marker field.** | Run Flow | Done |
| 5 | **Other trades on the map.** Moons (heists) and planets (melee) arrive in Tiers 2b and 3; their rings, `trade` values and whether ship tiers 4 and 5 gate them. | game-designer | Tier 2b planning |
| 6 | **Economy's lasting sink** (its Open Questions 1). Upgrades are one-off: about 6.4 runs of ore, then none. They delay the MVP ceiling but do not remove it. | economy-designer | `/balance-check` |
| 7 | **Index row 30 dependencies**: add Asteroid World, Ore & Item Economy, Crafting and Save & Load. **Resolved 2026-11-29: the systems index row lists them.** | producer | Done |
| 8 | **A tip when the second ring opens** ("New destinations in range: open the map from the launch prompt"), for First-Run Guidance's tip list. **Resolved 2026-11-29: First-Run Guidance adds T14 `tip.new_ring`.** | First-Run Guidance | Done |
| 9 | **Tier placement.** The concept puts several asteroids in Tier 1a and the ship and map in 1b; the index makes this one Alpha system. The producer should reconcile the scope tiers. | producer | Next scope review |
| 10 | Placeholder hauls and success rates per destination (F2) must be replaced by logged real runs, as Economy's `H` is. | systems-designer | After the first Alpha playtests |

### Decisions taken on the designer's behalf (2026-11-29, autonomous mode)

1. The flight is a sequence over the load; the ship is not piloted in Alpha. *Major.*
2. No fuel, no upkeep, no travel time for any destination.
3. The range tier is the only gate; the drill a destination's ore needs is shown, not enforced.
4. Danger comes from each layout's content, with one rule set everywhere; no per-destination multipliers.
5. Only trades that exist appear on the map.
6. Four destinations in three rings; two in ring 2, one amber-leaning and one teal-leaning.
7. Upgrades are priced at 2 to 4 runs of the best haul reachable before them; tanks amber-main, drive teal-main.
8. Fitting reuses Crafting's source rule and asks one confirmation.
9. Ship state needs a save change; proposed and left to the designer, who approved it on 2026-11-29 (made in Save & Load's format version 2).
