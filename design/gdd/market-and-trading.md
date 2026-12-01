# Market & Trading

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-30 (gate-concern fixes, cross-GDD review r2: report-only keys apply `restart (report only)` (Info)); 2026-11-29 (save change approved by the designer and made in Save & Load, format version 3)
> **Last Verified**: 2026-11-29
> **Implements Pillar**: Pillar 5 (Home is the scoreboard), Pillar 1 (The haul is the heartbeat), Pillar 4 (Three trades, one fortune)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-29 — run in-session as a checklist (no agent spawned). Pillar 1 is protected by a checked cap: everything a stay-home player can sell in an hour buys at most a quarter of what an average hour of runs brings home (F4), and tier 3 ore, tools, weapons and ship upgrades are never sold (R6). Pillar 5: money is a physical item (chits) that piles up visibly in stashes, and the market's lasting sink is decor the player places and walks past (R7). Pillar 4: every trade's goods sell into the same chits. Anti-pillars held: no real money, no gear sold outside play, no timers (demand recovers with play time but never blocks a sale that has a price; R4).

## Summary

Market & Trading turns worth into money for the first time. A trade post
built at home opens a market where the player sells ore, heist goods, crops
and meals for **chits**, a physical currency carried and stored like any item,
and buys tier 1 and 2 ore, seeds and decor. Each good has a demand that its
own sales use up and play time restores, which caps how much a stay-home
player can earn. It gives the concept's stay-home path a slow, safe income
that never outpaces runs, and gives runners a lasting place to spend surplus.

> **Quick reference** — Layer: `Feature` · Priority: `Full Vision` · Key deps: `Ore & Item Economy, Stash, Building, Crafting, Farming, Storms, Save & Load`

## Overview

Market & Trading answers the concept's open question "How a stay-home player
earns: trading with crews, a market, or both?" for solo play: **a market**.
Until now worth was "a readout, not money" (Economy, R9). This system adds
money as a **physical item**, the **chit**: carried in the pack, stored in
stashes, shown in the world as stacks, at risk on a run like anything else.

A **trade post** is a piece built at home (from run ore, once). Its panel
**sells** ore, heist goods, crops and meals for chits, and **buys** tier 1 and
2 ore, seeds and **decor** pieces for chits. Prices come from worth: selling
gives half of an item's worth, buying costs twice it, so the market is always
a poor converter and never beats refining or a run. Each sellable good has a
**demand**: every unit sold lowers the next unit's price, and play time
restores it. Demand is what caps a stay-home player's income (F4): a farm of
any size earns at most what the market's demand pays.

The market never sells tier 3 ore, tools, weapons, canisters, ship upgrades
or anything else that would let chits replace runs (Pillar 1; anti-pillar
"NOT gear sold or granted outside play"). What it does sell, decor, is the
lasting sink Economy has been missing (its Open Questions 1): wealth turned
into lamps, banners and a fountain the player walks past (Pillar 5).

The player meets it as a stall by the house: sell the surplus, buy the teal
ore a recipe is short of, put up a fountain. The data layer they never see:
sell and buy prices from worth, demand and its recovery, and the checks that
home income stays below a quarter of a runner's and that nothing can be
bought and sold back at a profit.

## Player Fantasy

**"I'm getting rich"** (the designer's words), and it shows. The market is
where wealth becomes a choice: what to keep, what to sell, what to turn into
something on the wall.

Framings and their anchor moments:

1. **"Chits on the shelf."** *Moment:* the stash by the door holds a growing
   stack of brass chits beside the ore; a full slot of 100 glints. *Asks of
   the design:* money as an item shown in the world (R1; Stash's R8).
2. **"The garden pays."** *Moment:* a stay-home evening: harvest, cook four
   broths, sell three, keep one for tomorrow's run; the chits buy the eight
   verdite the canister recipe needs. *Asks:* crops and meals worth selling
   (R3), tier 1 and 2 ore to buy (R6), a slow income (F4).
3. **"The fountain."** *Moment:* after a rich Far Ridge run, the player sells
   a pile of spare amber and puts a fountain in the courtyard. *Asks:* decor
   at real prices (R7), placed and walked past (Pillar 5).

Who it is for: the designer's stay-home player ("possible to stay on your
home planet ... the whole game just crafting and farming"), and runners with
a surplus. What it must not become: a way to skip runs, an arbitrage puzzle,
or a number on a menu instead of a richer home.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Economy; *Economy, loot, crafting* row (economy-designer primary;
systems-designer for curves, game-designer for loops), with ux-designer added
for the market panel.

- **economy-designer.** One price rule from worth, a wide buy and sell gap,
  and a demand cap; the market is a sink (decor, the gap) more than a faucet.
  Warns: an unlimited sell price turns any farm into an ore faucet.
- **systems-designer.** Demand recovers on the play-time clock as a pure
  function of the last sale, so nothing is simulated while away; checks for
  arbitrage over every recipe (F5) and for the home income cap (F4).
- **game-designer.** The stay-home path must be real but slower; a quarter of
  a runner's hourly worth keeps runs the heartbeat while making a garden
  worth tending.
- **ux-designer.** Show the next unit's price and how it will fall before the
  sale; one Sell button per stack, one Buy per line.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) money as a number or an item: **an item, chits** (chosen;
Pillar 5); (b) what the market sells: **tier 1 and 2 ore, seeds, decor only**
(chosen; *major*: runs stay the only source of tier 3 ore, tools and
upgrades); (c) how income is capped: **per-good demand restored by play time**
(chosen; no daily limits, no waiting to sell at all: a sale is always possible
while the price is above 0); (d) prices: **from worth with fixed shares**
(chosen; one rule, no hand-priced table except seeds and decor); (e) market
state in the save: **approved by the designer on 2026-11-29** and made in
Save & Load's format version 3 (R9); (f) trading
between players: **the co-op ADR** (Open Questions 6).

**R1. Chits.** `item.chit` is a holdable (Economy, R1): `kind: item`, family
none, worth 1, `stack_max` 100 (a stash slot holds 1,000 through its scale).
Chits are carried and stored like any item, count in a container's worth, are
at risk on a run and lost on death (Economy, R8). The player-facing word is
"chits" (Economy R9's "never credits or a currency sign" becomes "chits, never
a currency sign": a request to Economy).

**R2. The trade post.** `piece.tradepost` joins Building's catalog: Inside, or
open ground; cost 6 verdite, 4 seaglass, 2 gild, 4 stick (worth 320; teal
250, 78%; `one_off`, 320 / 420 = 0.76 runs); `storm_resist` / `storm_hp` 0 /
2, exposure inside. Interact within `bench_reach_m` opens the **market panel**
(Input: Panel context). Like Crafting's bench (its R4), the market uses the
player's pack first, then every stash within `craft_stash_range_m` of the
trade post, nearest first, as sources; and pays into the pack, else the
nearest stash in range with room, else refuses "No room".

**R3. What sells.** Any holdable with worth above 0 except chits: ore, heist
goods (Stealth & Guard AI, R11), crops and meals. Crops and meals get worth
for the first time (a request to Farming and Economy; Farming's Open
Questions 4): rootbulb 4, glowcap 10, root stew 24, glowcap broth 70. Tools,
canisters, valley materials, seeds and trophies have worth 0 and do not sell.

| Good | Worth | Base sell (F1) | Demand per hour |
|---|---|---|---|
| Tier 1 ore (ochre, seaglass) | 10 | 5 | 40 |
| Tier 2 ore and goods (gild, verdite, alloy, circuit) | 35 | 18 | 20 |
| Tier 3 ore and cores (sunstone, tidestone, sun core, tide core) | 120 | 60 | 10 |
| Rootbulb | 4 | 2 | 30 |
| Glowcap | 10 | 5 | 12 |
| Root stew | 24 | 12 | 12 |
| Glowcap broth | 70 | 35 | 6 |

Demand is per id (each ore its own), stored on the definition as
`demand_per_h`.

**R4. Selling and demand.** **Sell** on a stack (or Sell all of an id) sends
`Sell(id, count, tradepostId)`. The host prices each unit in turn by F1 from
the id's current saturation (after F2's recovery to now), takes the units
from the sources, and pays the total in chits; each unit sold raises the
id's saturation by 1. When the next unit's price is 0, selling stops there
and the panel says **"No one's buying [good] right now"** with the time until
the price is back to half (F2). Selling is instant, a save point, and posts a
**market sink** for the goods and a **market faucet** for the chits (Economy,
R10 gains both rows). There is no daily limit, no timer and no wait: a sale
with a price always goes through.

**R5. Seeing the price.** The panel shows, per sellable stack: the next
unit's price, and what selling the whole stack would pay (F1 summed), so the
fall is visible before the press ("Sell 6 for 63 chits").

**R6. What can be bought.** The **Buy** tab lists, with prices in chits:

| Item | Price |
|---|---|
| Tier 1 ore (ochre, seaglass) | 20 each (F3) |
| Tier 2 ore (gild, verdite) | 70 each (F3) |
| `item.seed.rootbulb` / `item.seed.glowcap` | 4 / 10 each |
| Decor (R7) | Fixed |

Never for sale: tier 3 ore, heist goods, crops, meals, tools, weapons,
canisters, trophies, ship upgrades, pieces other than decor. Buying has no
stock limit and does not change any price. **Buy** sends `Buy(id, count,
tradepostId)`: chits are taken from the sources, the items placed by R2's
rule; refusals "Not enough chits" and "No room"; instant; a save point.

**R7. Decor, the lasting sink.** Decor pieces join Building's catalog, are
bought as an item (one per piece) and placed in Build mode from the pack like
the boss trophy (Melee Combat & Bosses, R11). They do nothing but stand, glow
and look rich (Pillar 5). Removing one returns its item. Alpha set (prices
provisional):

| Id | Name | Price (chits) | Look |
|---|---|---|---|
| `piece.decor.lantern` | Hanging lantern | 150 | A warm light |
| `piece.decor.banner` | Family banner | 300 | Amber or teal (choose when placing) |
| `piece.decor.rug` | Woven rug | 400 | Floor piece, patterned in both families' colours |
| `piece.decor.fountain` | Courtyard fountain | 1,200 | Open-ground centrepiece with a soft splash |

Decor is an Economy sink row ("chits spent on decor"). It is `inside`
exposure with `storm_resist` 1, so a storm rarely touches it.

**R8. Demand recovers with play time.** Each id's saturation falls at its
`demand_per_h` per hour of play (F2), on Storms' play-time clock (counts on
runs too, never while the game is closed). Nothing is simulated: saturation
is computed from the saved value and when it was last changed.

**R9. What is saved.** Save & Load's format version 3 (its R2 and R6;
approved by the designer on 2026-11-29) holds this system's `market` part:
per id with saturation above 0, the saturation and its `updatedAtMs`, so
quitting and reloading never resets demand. The `2 → 3` migration writes it
empty. Chits, the trade post and decor are new ids and need no format
change.

**R10. What the market does not do.** No real money, ever (anti-pillar). No
selling to or buying from other players (the co-op ADR). No price swings,
events or speculation. No market on a run. No rent, fee or upkeep.

### States and Transitions

Per sellable id: **Fresh** (saturation 0, full price) → (sales) → **Saturated**
(price falling) → (play time) → back toward Fresh; at the saturation where
the price is 0, **Closed** for that id until F2 brings it back. The market
panel: Closed → (Interact on the trade post) → **Sell** tab ↔ **Buy** tab ↔
**Decor** tab → (Back or walking out of reach) → Closed.

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Ore & Item Economy (4) | Both | Worth, `Take` and `Add`, the chit definition, new faucet and sink rows (market faucet, market sink, decor sink), R9's wording | Economy owns containers and sinks |
| Stash (12) | Both | Stashes as sources and destinations; chits shown in the world | Stash |
| Building (11) | Both | The trade post and decor pieces; placing decor from the pack | Building |
| Crafting (13) | In (rule) | The source rule and `craft_stash_range_m` | Crafting |
| Farming (31) | In | Crop and meal worth (revised 2026-11-29); seeds | Farming |
| Stealth & Guard AI (33), Melee Combat & Bosses (34) | In | Heist goods and cores that sell; the trophy (does not sell) | Their docs |
| Storms (14) | In | `playTimeMs` for demand recovery | Storms |
| Save & Load (7) | Out | `market` part (R9) | Save & Load (format version 3) |
| Session & Authority (2) | Both | `Sell`, `Buy` requests; save points | Session & Authority |
| Home HUD & Panels (15) | Out | The market panel | Home HUD & Panels |

## Formulas

F1 to F3 are run-time rules; F4 and F5 are design checks run by CI on the
catalog (F4 advisory in Economy's pacing report; F5 fails the build).

### F1. Sell price

The market_sell_price formula is defined as:

`base_sell(id) = ceil( worth(id) × sell_share )`
`s_full(id) = sat_full_h × demand_per_h(id)`
`p_k = floor( base_sell × max(0, 1 − (s + k) / s_full) )` for the k-th unit (k = 0, 1, …) of a sale starting at saturation `s`; the sale pays Σ p_k and stops at the first `p_k` = 0

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `worth` | int | 1 to 100,000 | data file (holdable) | Economy's worth |
| `sell_share` | float | 0.1 to 1 | `tuning.market` (0.5) | Share of worth a sale pays at full demand |
| `demand_per_h` | float, units per h | 1 to 1,000 | data file (holdable) | Units the market takes per hour of play at a good price |
| `sat_full_h` | float, h | 0.25 to 10 | `tuning.market` (2) | Hours of demand that drive the price to 0 |
| `s` | float, units | 0 to `s_full` | save (`market` part, R9) after F2 | Current saturation |

**Output Range:** 0 to `base_sell` chits per unit.
**Example:** root stew: base 12, demand 12, `s_full` 24. Selling 6 from 0:
12, 11 (11.5), 11, 10 (10.5), 10, 9 (9.5) = **63 chits**; saturation is then
6.

### F2. Demand recovery

The market_demand_recovery formula is defined as:

`s(now) = max( 0, s_saved − demand_per_h × (playTimeMs − updatedAtMs) / 3,600,000 )`
`t_half(id) = max(0, s − s_full / 2) / demand_per_h` hours, shown when an id is closed

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `s_saved`, `updatedAtMs` | float, int 64-bit | — | save (`market` part, R9) | Saturation at the last sale and when |
| `playTimeMs` | int 64-bit, ms | — | Storms (R1) | Play-time clock |

**Output Range:** 0 to `s_full`.
**Example:** stew at 6 after the sale above; 30 minutes of play later: 6 −
12 × 0.5 = **0**, full price again. Broth sold to closed (`s_full` 12): back
to half price after (12 − 6) / 6 = **1 hour** of play.

### F3. Buy price

The market_buy_price formula is defined as:

`buy(id) = ceil( worth(id) × buy_markup )` for tier 1 and 2 ore; seeds and decor have a fixed `buy_price` on their definition

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `buy_markup` | float | 1.1 to 10 | `tuning.market` (2.0) | Price over worth when buying |
| `buy_price` | int | 1 to 100,000 | data file (seed or decor) | Fixed price |

**Output Range:** chits.
**Example:** gild: ceil(35 × 2.0) = **70**; seaglass **20**.

### F4. Home income stays below runs (design check)

The home_income_cap formula is defined as:

`income_h = steady_share × Σ over home-made ids ( demand_per_h × base_sell )` chits per hour
`run_worth_h = H_attempt × 3,600 / farm_cycle_s`
and the check `(income_h / buy_markup) ≤ home_income_share × run_worth_h`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| home-made ids | set | — | calculated: holdables a player can make without a run (crops and meals in Full Vision) | What a stay-home player can sell |
| `steady_share` | float | 0.5 to 1 | `tuning.market` (0.75) | Average share of base price when selling an hour's demand in one batch (F1: 1 − about a quarter) |
| `H_attempt` | float | — | Economy F4 (420, placeholder) | Worth per attempted run |
| `farm_cycle_s` | float, s | — | Farming (1,200) | One home visit plus a run |
| `home_income_share` | float | 0.05 to 1 | `tuning.market` (0.25) | Most a stay-home hour may earn, as a share of a run hour |

**Output Range:** pass or fail (printed with both sides).
**Example:** income_h = 0.75 × (30 × 2 + 12 × 5 + 12 × 12 + 6 × 35) = 0.75 ×
474 = **355.5 chits per hour**, which buys 355.5 / 2.0 = **177.75 worth** of
ore. A run hour: 420 × 3,600 / 1,200 = **1,260 worth**. 177.75 ≤ 0.25 × 1,260
= 315: pass, at 14% of a runner's hour. A farm bigger than demand earns no
more (F1 falls to 0).

### F5. No arbitrage (design check)

The market_no_arbitrage formula is defined as:

`for every buyable id: base_sell(id) < buy(id)`
`for every recipe whose inputs are all buyable: Σ base_sell(outputs) < Σ buy(inputs)`
`round_trip_loss = 1 − sell_share / buy_markup ≥ round_trip_loss_min`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `round_trip_loss_min` | float | 0 to 1 | `tuning.market` (0.5) | Least loss buying and selling back |

Growth (planting a bought seed) is not a recipe: its output is bounded by
demand (F4), not checked here.

**Output Range:** pass or fail; failures name the id or recipe.
**Example:** ochre sells 5 < buys 20. Refining a bought gild (70) gives 3
ochre selling 15 < 70. Round trip: 1 − 0.5 / 2.0 = **0.75** ≥ 0.5. Pass.

## Edge Cases

- **If a sale would overflow chits into no room**: refused "No room" before
  anything is taken (as Crafting's R5).
- **If a sale is partly at price 0**: it sells the units with a price and
  stops; the rest stay in their container; the panel says how many sold.
- **If the player sells and the trade post falls in a storm the same tick**:
  Session & Authority's order; a sale accepted before the storm stands.
- **If the trade post is destroyed**: no market until another is built;
  saturation is profile-wide, not per post, so building a second post does
  not reset demand.
- **If two trade posts exist**: both work, sharing demand.
- **If chits are carried on a run**: at risk and lost on death like any item;
  carried out and back, they do not count as haul (Economy, R9).
- **If a data change gives an id a new worth or demand**: prices follow at
  once; saved saturation is kept and clamped to the new `s_full`.
- **If the save holds saturation for a retired id**: dropped (Save & Load, R5).
- **If the clock goes backwards** (a restored older save): F2 treats a
  negative elapsed time as 0.
- **Degenerate strategy: sell everything, buy back later.** Loses 75% each
  way (F5); allowed and pointless.
- **Degenerate strategy: a field of beds for broth.** Earns at most the
  broth's demand per hour (F1, F4); more plots add meals to eat, not chits.
- **Degenerate strategy: farm chits, buy teal ore for the drill and ship.**
  Tier 1 and 2 only; the better drill's and the upgrades' tier 3 ore still
  needs runs (R6).

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What it needs | Status |
|---|---|---|---|
| Ore & Item Economy (4) | Hard | Worth, containers, sink and faucet rows, the chit, R9 wording (revised 2026-11-29) | In Review (revised 2026-11-29) |
| Stash (12) | Hard | Sources and destinations; chits shown in the world | Designed |
| Building (11) | Hard | Trade post and decor pieces; placing decor from the pack (revised 2026-11-29) | Designed (revised 2026-11-29) |
| Crafting (13) | Soft | Source rule | Designed |
| Farming (31) | Soft | Crop and meal worth (revised 2026-11-29) | Designed (revised 2026-11-29) |
| Storms (14) | Hard | Play-time clock | Designed |
| Save & Load (7) | Hard | `market` part (R9) | Designed (format version 3 added 2026-11-29) |
| Session & Authority (2) | Hard | Requests, save points | In Review |
| Game Data & Tuning (1) | Hard | `demand_per_h` on holdables, `tuning.market`, validation | In Review |

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it uses |
|---|---|---|
| Home HUD & Panels (15) | Hard | The market panel |
| Co-op Sessions (32) | Soft (later) | Player-to-player trading; whose chits |

The systems index lists Ore & Item Economy and Stash for row 35; Building,
Farming, Storms and Save & Load are dependencies too (Open Questions 7).

## Tuning Knobs

### This system's tuning set: `tuning.market`

| Knob | Type | Default | Min | Max | Step | Unit | Applies | Too low | Too high | Source |
|---|---|---|---|---|---|---|---|---|---|---|
| `sell_share` | float | 0.5 | 0.1 | 1 | 0.05 | share | live | Selling is pointless | F5 fails; market is a faucet | F1, F5 |
| `buy_markup` | float | 2.0 | 1.1 | 10 | 0.1 | share | live | F5 fails | Buying is pointless | F3, F5 |
| `sat_full_h` | float | 2 | 0.25 | 10 | 0.25 | h | live | Prices crash after a few units | Demand barely matters; F4 risk | F1 |
| `steady_share` | float | 0.75 | 0.5 | 1 | 0.05 | share | restart (report only) | — | — | F4 |
| `home_income_share` | float | 0.25 | 0.05 | 1 | 0.05 | share | restart (report only) | Stay-home path is hollow | Runs stop mattering | F4 |
| `round_trip_loss_min` | float | 0.5 | 0 | 1 | 0.05 | share | restart (CI) | — | — | F5 |

### Knobs on definitions

`demand_per_h` on every sellable holdable; `buy_price` on seeds and decor;
worth (Economy); piece costs (Building). **Apply** (Game Data & Tuning R1,
required per field): `demand_per_h` and `buy_price` are `live` in development
builds; a trade already accepted keeps the price it was offered at.

### Knobs owned elsewhere (pointed to)

`craft_stash_range_m`, `bench_reach_m` (Crafting); `H_attempt` (Economy);
`farm_cycle_s` (Farming); worth of crops and meals (Farming, requested).

## Visual/Audio Requirements

| Event | Visual | Audio |
|---|---|---|
| Chits | Small brass discs; a stack in the pack's slot; in a stash, piles that grow by 100s (Stash's in-world display) | A soft clink when moved |
| Trade post | A small kiosk with an awning and a landing pad for a courier drone that lands while the panel is open | Drone hum while open |
| Sale | Goods fly into the drone's crate; chits drop into the tray | A ring of coins, longer for bigger sales |
| Purchase | The drone sets the bought items in the tray | A short beep and set-down |
| Decor | Warm, saturated details in both families' colours; the fountain splashes and catches light | Lantern crackle; fountain splash nearby |

## Game Feel

- **Selling is satisfying.** A big sale's chit ring and pile should feel like
  the haul paying out a second time.
- **The falling price is honest.** Seeing "Sell 6 for 63" before the press
  keeps it a choice, never a surprise.
- **Decor is a reward, not a tax.** Placing the fountain should feel like the
  home getting richer, a moment like fitting a ship upgrade.

## UI Requirements

1. **Market panel** (Home HUD & Panels' frame): Sell, Buy and Decor tabs;
   the player's chits (pack and stashes in range) at the top.
2. **Sell tab**: each sellable stack in the pack and stashes in range, with
   the next unit's price and the whole stack's total; "No one's buying …"
   with the time to half price when closed.
3. **Buy tab**: items and prices, a count selector, have / need chits.
4. **Decor tab**: a picture of each piece, its price and "Place it in Build
   mode".
5. **Words**: "chits" everywhere, never a currency sign (Economy, R9 as
   revised).

## Cross-References

| This doc's rule | Refers to | Their section | File |
|---|---|---|---|
| R1, R3, F1 | Ore & Item Economy | R1, R8, R9, R10; F4 | [ore-and-item-economy.md](ore-and-item-economy.md) |
| R2 | Crafting | R4, R5 | [crafting.md](crafting.md) |
| R2, R7 | Building | R3 (catalog), R6 (removal) | [building.md](building.md) |
| R3, F4 | Farming | R3, F5; Open Questions 4 | [farming.md](farming.md) |
| R3 | Stealth & Guard AI | R11 | [stealth-and-guard-ai.md](stealth-and-guard-ai.md) |
| R7 | Melee Combat & Bosses | R11 (placing a trophy) | [melee-combat-and-bosses.md](melee-combat-and-bosses.md) |
| R8, F2 | Storms | R1 | [storms.md](storms.md) |
| R9 | Save & Load | R2, R5 | [save-and-load.md](save-and-load.md) |
| Overview | Game concept | Open Questions ("How a stay-home player earns") | [game-concept.md](game-concept.md) |

## Acceptance Criteria

1. **GIVEN** a trade post and 6 stews in the pack at saturation 0, **WHEN**
   Sell all, **THEN** 63 chits enter the pack, the stews leave, and stew
   saturation is 6. *Logic.*
2. **GIVEN** stew saturation 6, **WHEN** 30 minutes of play pass, **THEN** it
   is 0. *Logic.*
3. **GIVEN** broth saturation at its `s_full` (12), **WHEN** Sell, **THEN**
   refused "No one's buying glowcap broth right now" with 1 hour to half
   price. *Logic.*
4. **GIVEN** 70 chits, **WHEN** Buy 1 gild, **THEN** the chits leave and the
   gild enters the pack; with 69, refused "Not enough chits". *Logic.*
5. **GIVEN** the Buy tab, **THEN** it lists no tier 3 ore, goods, crops,
   meals, tools, weapons, canisters or upgrades. *Logic + UI.*
6. **GIVEN** 1,200 chits in a stash within 12 m, **WHEN** Buy the fountain,
   **THEN** the fountain item enters the pack and places in Build mode.
   *Integration.*
7. **GIVEN** the catalog, **WHEN** the Market CI test runs, **THEN** F5 passes
   (round trip 0.75) and fails for any id whose sell is at least its buy or
   any all-buyable recipe that sells for more than it costs. *Logic.*
8. **GIVEN** Economy's pacing report, **WHEN** run, **THEN** it prints F4 at
   355.5 chits per hour, 177.75 worth against 315: pass. *Logic.*
9. **GIVEN** chits in the pack on a run, **WHEN** the player dies, **THEN**
   they are lost with the pack. *Integration.*
10. **GIVEN** a sale, **THEN** the ledger posts the market sink for the goods
    and the market faucet for the chits in one step. *Logic.*
11. **GIVEN** the market panel, **WHEN** captured, **THEN** a retained
    screenshot shows the three tabs, prices and "Sell 6 for 63". *UI.*
12. **GIVEN** a stash holding 300 chits, **WHEN** viewed in the world, **THEN**
    three visible chit piles show. *Visual.*

## Open Questions

| # | Question | Owner | Due |
|---|---|---|---|
| 1 | **What the market sells** (a *major* decision on the designer's behalf): tier 1 and 2 ore, seeds and decor only; never tier 3, goods, tools or upgrades. Confirm. | Designer | Designer's review |
| 2 | ~~**Save change**~~ **Resolved 2026-11-29:** the designer approved it; Save & Load's format version 3 adds the `market` part with a `2 → 3` migration (R9). | Designer, Save & Load | Done |
| 3 | **Requested revisions**: Economy (chit, R9 wording, three rows, `demand_per_h` field), Building (trade post, decor, placing from the pack), Farming (crop and meal worth). **Resolved 2026-11-29: Economy, Building and Farming's worth carry the additions.** | Owners | Done |
| 4 | **Does Economy's MVP ceiling still need its trophy sink?** Decor answers its Open Questions 1 for Full Vision; the MVP has no market, so the ceiling stays accepted there. | economy-designer | `/balance-check` |
| 5 | **Values** (demand, decor prices, the 25% cap) are first guesses; tune after the first stay-home playtest. | economy-designer | First Full Vision playtest |
| 6 | **Trading between players** (the concept's "trading with crews"): direct trades or a shared board, under the co-op ADR. | Co-op Sessions | Tier 2a |
| 7 | **Index row 35 dependencies**: add Building, Farming, Storms and Save & Load. **Resolved 2026-11-29: the systems index row lists them.** | producer | Done |

### Decisions taken on the designer's behalf (2026-11-29, autonomous mode)

1. Money is a physical item, the chit, stored and lost like anything carried.
2. The market sells only tier 1 and 2 ore, seeds and decor. *Major.*
3. Prices come from worth: sell at half, buy at double.
4. Per-good demand restored by play time caps income; no limits or waits.
5. Home income is checked to stay under a quarter of a runner's hour.
6. Decor is the lasting sink.
7. Market state needs a save change; proposed and left to the designer, who approved it on 2026-11-29 (made in Save & Load's format version 3).
