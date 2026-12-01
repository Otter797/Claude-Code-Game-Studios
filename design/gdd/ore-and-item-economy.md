# Ore & Item Economy

> **Status**: Approved (2026-11-29, narrow lean `/design-review` of revision 4; see the review log)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-30 (ADR-0007 accepted: AC 35 now names the reference machine (ADR-0007)); 2026-11-30 (cross-GDD review r3 W2: Asteroid World and Home HUD & Panels downstream rows Hard, matching their upstream rows); 2026-11-30 (gate-concern fixes, cross-GDD review r2: Storms, Asteroid World and Mining upstream (Soft, report only); decision 49 marked superseded in part (C4); dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review: C3 rack row; D1 Open Questions 1 retargeted past Milestone B; D5 decision); 2026-11-29 (revision 4: the salvage container finished as a container and the load rules made one; F4 prices first builds and `per_death` costs at basic-drill yields; stale lines from the 2026-11-29 decision pass corrected; criteria for salvage and the home discard)
> **Last Verified**: 2026-11-29
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 4 (Three trades, one fortune), Pillar 5 (Home is the scoreboard)
> **Creative Director Review (CD-GDD-ALIGN)**: REVISED 2026-11-28 — run in-session as a checklist (no agent spawned). CONCERNS found: Pillar 4 served only by the fantasy text with no rule (R2 now requires every family to be shared by at least two trades); the recurring-cost band in F4 could soften Pillar 3's sting (now named in Open Question 8). Pillars 1, 2, 3 and 5 and the anti-pillars are otherwise served by rules in R2, R6, R8, R9 and R10. Not re-run after revision 1. Second `/design-review` (2026-11-28): the creative-director ruled NEEDS REVISION with nine blocking items and rulings (a) to (n); all are applied in revision 2 (decisions 26 to 39), with the deferred items in Open Questions 1 and 13 to 18.

## Summary

Ore & Item Economy defines everything the player can carry, store and spend:
six ores in two families (amber builds the home, teal makes the tools) and
three tiers whose worth is read from colour, the valley's rock and stick, and
the oxygen canister. It also sets the one container rule that the pack, every
stash and the carried tools all follow, so nothing is ever duplicated or lost
by accident. It exists so a seam's worth can be priced at a glance, a full
pack forces a real choice, and the haul ends up as visible home rather than as
a number. There is no money in the MVP.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Game Data & Tuning, Session & Authority`

## Overview

Ore & Item Economy defines **what the player can pick up, carry, store and
spend**, and the one set of rules every container in the game follows. It
owns three things. First, the *materials*: the six ores mined on runs (two
families, amber and teal, of three tiers each), the two valley materials (rock
and stick), and the few other items that sit in a container, such as the oxygen
canister. Each has a definition in game data with its worth, how many fit in
one slot, and the fields Mining needs. Second, the *item-container contract*:
a container is a fixed number of slots, each holding a stack of one kind of
thing; adding, taking, moving and clearing work the same way in the pack, in
every stash and in what the player carries, so an item can never be copied or
silently destroyed between them (ADR-0003, Decision 3, names this system as the
contract's owner). Third, the *economy's shape*: where materials come from (the
faucets: gathering in the valley, mining on runs) and where they go (the sinks:
crafting, building, repair, canisters used up, what is lost on death or to
a storm, what is left in the world when a scene ends, and what Save & Load
removes at load), with a pacing report that prices every recipe and piece in
runs.

The player meets this system directly, without ever seeing it named. It is why
a seam's worth can be read at a glance (the tier is the saturation, the family
is the hue), why the pack fills and a better seam has no room, why a full pack
of top-tier ore is worth a long walk back, and why the haul turns into stronger
walls with amber trim at home rather than into a number. Without it, every
system that holds or spends anything (Pack, Gathering, Building, Stash,
Crafting, Mining, Run Flow, Storms) would invent its own idea of an item, and
the first co-op duplication bug would be designed in. There is **no money in
the MVP**: worth is a readout of what a haul is worth, not a currency, until
Market & Trading (Full Vision) gives it a price.

## Player Fantasy

**Framing: both.** The player engages with this system directly (reading ore,
choosing what to carry, unpacking) and indirectly through the rules beneath
(stacks, slots, nothing duplicated or lost by accident).

**Creative-director lens: three candidate framings considered.**

1. **"I can read a fortune at a glance."** *Moment:* deep in the asteroid, the
   helmet lamp catches a cluster of fully saturated amber facets in a crack,
   and the player knows before drilling that this one seam outweighs half the
   pack. *Pillar:* "The haul is the heartbeat... Every system exists to make
   loot more desirable or getting it home more tense." *Asks of the design:*
   worth must be legible from colour and shape alone, consistently, on every
   ore; the gap between tiers must be big enough to change a decision.
2. **"Every piece of my home came back in my pack."** *Moment:* at home, the
   player builds a wall whose amber trim is the ore they nearly died carrying,
   next to the rock-and-stick shelter it replaces. *Pillar:* "Home is the
   scoreboard: Wealth is something you see and walk through, not a number."
   *Asks of the design:* ore must have a visible use at home, each family a
   distinct one, and the economy must not reduce to a currency counter.
3. **"What I carry is what I stand to lose."** *Moment:* the pack is full of
   rich ore, a deeper seam glitters past the hunter's den, and going on for it
   or launching now is a real trade. (Revision 3: taking the highest tier for
   each slot is the scavenger's eye working, not a dilemma, because refine-down
   lets a rich piece pay a cheap cost, R2; the trade is depth and time exposed
   against what is already carried.) *Pillar:* "Bright world, real stakes... Debating softening a loss
   to match the art or keeping the sting, this pillar picks the sting."
   *Asks of the design:* slots must be scarce in the pack, every slot must hold
   a known worth, and the loss on death must be exactly what was carried.

**Chosen (autonomous, recommended): framing 1 as the headline, with 2 as the
payoff and 3 as the cost.** The three are one arc, and this system is the only
one that spans all of it:

> **The scavenger's eye.** You can read a fortune at a glance: the deeper the
> colour, the richer the ore; amber or teal tells you what it will build. Every
> slot in your pack is a choice you can price on sight, every piece you carry
> home becomes something you can stand inside, and everything you are carrying
> is exactly what you stand to lose.

Reference feel: the instant value read of loot rarity colours in extraction
games (Escape from Tarkov's "is this worth a slot?" moment), and Astroneer's
resources that become the base you walk around in. What creates the feeling is
the same in both: a value judgement made in under a second, then a decision
that costs something.

**What this fantasy is not.** Not a spreadsheet: the player never needs a
number to know which ore is better (the pack worth readout confirms, it does
not inform). Not a currency fantasy: in the MVP nothing is bought, and wealth
is shown by the home, the stash and the pack glow (Pillar 5).

**Full Vision note.** From Full Vision the market gives worth a price in chits
(Market & Trading). Chits are a means of exchange, not the fantasy: what they
buy that lasts is decor, a placed piece the player walks past, so wealth is
still something seen at home (Pillar 5).

## Detailed Design

### Core Rules

**Specialist lenses applied before drafting** (routing row Economy, loot,
crafting): `economy-designer` (primary), `systems-designer` and
`game-designer` (supporting).

- **economy-designer.** Every faucet needs a sink. MVP faucets: gathering (rock,
  stick; endless and slow, by the concept's rule that the valley can never be
  used up) and mining (ore; only on runs). Sinks found: building pieces,
  repair, crafting tools and canisters, canisters used up on runs, drills and
  carried items lost on death, unsheltered stash contents lost to storms.
  *Warning (carried from the concept review):* none of these is a lasting ore
  sink once the home is fully built in run materials and spare drills sit in
  the stash; the MVP has a ceiling. *Warning:* the art bible leaves open
  whether teal is worth more than amber; if the two families are worth the
  same and are used for the same things, one of them is decoration.
- **systems-designer.** One container rule, used everywhere, or duplication
  bugs follow. Integer counts only, no fractions of an item. Every operation is
  all-or-nothing or says exactly how much moved; an add never destroys what
  does not fit. Items must be interchangeable (no per-item state) or the save
  and the stack rule both get harder. *Warning:* one stack size everywhere
  means either the pack holds far more ore than the retested 16 pieces, or the
  stash fills after three runs.
- **game-designer.** The retested tension depends on 16 ore pieces filling the
  pack; keep "one piece, one slot" in the pack. The player's decision at a seam
  is worth against room and risk; the decision at home is which family to
  spend on what. Players must not be able to sort, split or juggle their way
  out of a full pack. A choice between families is only interesting if each
  builds something the other cannot.

**Where they pulled apart, and what was chosen** (autonomous, recommended
options; listed again under Open Questions):

1. *Stack size, pack versus stash* (game-designer against systems-designer).
   Options: one stack size everywhere (simple; breaks the pack's tension or
   floods the stash); per-container stack scale (one rule, one multiplier per
   container). **Chosen: per-container stack scale** (R4). The pack keeps
   "one ore piece, one slot"; a stash slot holds ten.
2. *Teal's worth* (art bible open question). Options: equal worth per tier,
   families differ by use; teal rarer and worth more; one family only in the
   MVP. **Chosen: equal worth per tier, families differ by use** (R2). Hue
   then names the use and saturation names the worth, as the art bible's table
   already assumes, and the player has a reason to want both.
3. *The lasting ore sink* (economy-designer warning). Options: accept an MVP
   ceiling with recurring sinks and a pacing target, and let Tier 1a's gear
   tiers add the lasting sink; add an ore upkeep cost at home; add a
   display-only sink. **Chosen: accept the ceiling, with recurring sinks and a
   pacing target** (R10, formula F4). An upkeep cost would break the
   anti-pillar ("nothing comes due"); a display-only sink is a scoreboard that
   is a number (Pillar 5). The designer reviews this at the first playable.

---

**R1. Holdable things.** A *holdable* is a definition that can sit in a
container. Holdable kinds are `ore`, `material`, `item`, `tool` and `gear`
(the kinds of Game Data & Tuning, R2), and from Tier 2b `good` (below). No
other kind is ever in a container:
pieces, recipes, creatures, storms, gatherables and zones are not things a
player holds. A built piece's materials are spent when it is placed, not held
by the piece.

Every holdable definition carries these four fields. This document owns them
on every holdable kind (Game Data & Tuning R2, shared holdable fields). Their
ranges are not written on each definition. The three numeric ones are limited
once, for every holdable kind alike, in the shared field-limits record
`limits.holdable`, which this document owns (Game Data & Tuning R1), and the
catalog checks every definition against it (Game Data & Tuning R9, checks 4,
6 and 8); `family` is an enum the catalog checks against its list.
`limits.holdable` holds one range per field, not one per kind, so the per-kind
rules in the last column are not catalog data: **the Ore & Item Economy CI
test fails the build** when a definition breaks them (R13; Game Data & Tuning
R3: a rule the data cannot hold is an owner CI test).

| Field | Type | `limits.holdable` (every holdable kind) | Apply (Game Data & Tuning R1) | Per kind (Ore & Item Economy CI test, R13) | Meaning |
|---|---|---|---|---|---|
| `stack_max` | int, unit `count` | 1 to 999, step 1 | `restart` (a lowered stack size needs Save & Load's overflow rule, never a live clamp) | ore: exactly 1; every other kind: any value in the limits | How many fit in one slot of a container with stack scale 1 (R4) |
| `worth` | int, unit `credits` | 0 to 100,000, step 1 | `live` | ore: 1 or more; every other holdable kind: 0 in the MVP | What one unit is worth as haul. Shown to the player as "worth", never as money (R9) |
| `family` | enum: `amber`, `teal`, `none` | (an enum, not limited) | — (frozen: an enum) | ore: `amber` or `teal`; every other kind: `none` | The ore family (R2). Only ore has a family; what a cost is "mainly made of" is computed from the cost (R10), never stored on the item |
| `tier` | int, unit `level` (a strength with no physical unit, Game Data & Tuning R5; the scale is the ore tier) | 0 to 3, step 1 | `restart` | ore: 1 to 3; every other kind: 0 | The ore tier |

If Game Data & Tuning later adds per-kind override rows to its limits
records, these per-kind rules move into them and leave the CI test.

**Later tiers (tier-gated; R13 rule 1 applies the row for the build's tier).**
From Tier 2b the holdable kinds gain `good` (heist goods and boss cores): a
good follows ore's per-kind rule (`stack_max` 1, `worth` 1 or more, family
`amber` or `teal`, `tier` 1 to 3) and carries no `drill_tier` or `toughness`.
From Full Vision a holdable of kind `item` may have `worth` 0 or more (crops,
meals and `item.chit`: Market & Trading R3), with family `none` and `tier` 0.
In the MVP neither exception exists, and every row of the table above holds
as written.

Ore definitions also carry the fields Mining reads (R3). Tool and gear
definitions carry these four fields plus whatever Tools & Gear defines.
Display name, description and icon are display data under the same id (Game
Data & Tuning, R7); the Simulation never reads them.

**R2. The ores: two families, three tiers.** The MVP has six ores. *Hue names
the family; saturation names the tier* (art bible, Section 4: "Hue names the
family, saturation names the tier").

| Id | Family | Tier | Art bible colour | Worth | Toughness | Drill tier needed |
|---|---|---|---|---|---|---|
| `ore.ochre` | amber | 1 | `#D9B46C` | 10 | 2.0 | 1 (basic) |
| `ore.gild` | amber | 2 | `#F2BC49` | 35 | 3.5 | 1 (basic) |
| `ore.sunstone` | amber | 3 | `#FFAE00` | 120 | 6.0 | 2 (better) |
| `ore.seaglass` | teal | 1 | `#61C2B5` | 10 | 2.0 | 1 (basic) |
| `ore.verdite` | teal | 2 | `#3AC2B0` | 35 | 3.5 | 1 (basic) |
| `ore.tidestone` | teal | 3 | `#00C2A8` | 120 | 6.0 | 2 (better) |

- **Names are provisional** and replace the prototype's four (Glint, Ember,
  Verdite, Sunstone); two prototype names are kept where they fit the new
  colours (note: Verdite was the prototype's tier 3 of 4 and is now teal tier
  2). The ids are fixed once released (Game Data & Tuning, R2); whether the
  ids should carry family and tier instead of names is Open Question 2.
- **Worth per tier is the same in both families**, from formula F1. Values are
  provisional until the run's pacing is played in Unity.
- **The families differ by use, not worth.** *Amber is structural*: the run
  materials Building uses for stronger pieces (repair costs only valley
  materials, Building F3, so a finished home spends no amber on repair). *Teal is
  technical*: the run materials Crafting uses for tools, canisters and
  workbenches. Building and Crafting set the actual costs; this rule is what
  they must respect. A cost may mix families; its *main* family (R10) must
  match its use. **Both families must keep a recurring use after the home is
  fully built** (R10's coverage rule): the canister and better-drill recipes
  carry an amber share as well as their teal main, so amber is still spent on
  ordinary runs and deaths, not only on repairs that a finished home no longer
  needs.
- **The families are shared by every trade** (Pillar 4: "Debating a material
  only one trade uses or one that links two, this pillar picks the link").
  Later trades (heists, planets) add new ores, tiers or goods *inside* the
  amber and teal families, or a new family that at least two trades produce;
  never a family only one trade can supply. A material that only one trade
  yields must be the input of something another trade's player wants.
- **Worth and exact costs agree through refining.** Worth prices a haul, but
  costs name exact ores, so a pack of tier-3 ore could otherwise be unable to
  pay a tier-1 cost, and the worth readout would tell the player to drop the
  tier-1 ore recipes need. Crafting therefore provides a **refine-down** recipe
  at the workbench for each family and each tier above 1: one ore of tier `t`
  becomes `floor(worth(t) / worth(t − 1))` ore of tier `t − 1` of the same
  family, per unit of input. With F1's worths, one tier-3 piece gives 3 tier-2
  pieces (120 worth in, 105 out) and one tier-2 piece gives 3 tier-1 pieces
  (35 in, 30 out). The loss is stated and accepted: 15 of 120 (12.5%) and 5
  of 35 (about 14%), so about 13% of worth per step; refining tier 3 all the
  way to tier 1 takes two steps and loses 25% (one sunstone gives 9 ochre,
  120 in, 90 out). From Tier 2b a good refines into ore of its own family
  one tier below it at the same rate (Crafting). Worth therefore never
  rises, and there is no refine-up and no refine across families. A rich haul
  can then always pay a cheap cost, and worth stays an honest guide to what to
  keep. Refining is a conversion, not a use: it never counts towards coverage
  and is not a ceiling sink (R10). The Ore & Item Economy CI test checks every
  recipe whose output is an ore (R13).
- **Tier roles.** Tier 1 is early-game ore and the filler that named recipes
  ask for; tier 3 is score, and the reason to make the better drill. That tier
  3's only use other than score is refining is accepted for the MVP and
  recorded in Open Questions 1. The Ore pacing report names any ore tier that
  no cost names directly (advisory, R13), so a tier that only refines is a
  visible balance question; re-costing an existing amber piece and an
  existing teal recipe to name a tier-3 ore is asked of Building and Crafting
  (Open Questions 19).
- **Tier 3 needs the better drill.** The ore's `drill_tier` field says the
  lowest drill tier that can mine it; Mining refuses lower ones and Tools &
  Gear defines drill tiers.
- Which ores appear where on the asteroid, and how many, belongs to Asteroid
  World; how a seam turns into pieces belongs to Mining.

**R3. Ore fields Mining reads.** Each ore definition also carries these two
fields. Their ranges live once in the field-limits record `limits.ore`, owned
by this document (Game Data & Tuning R1), not on each definition, and the
catalog checks every ore against it (Game Data & Tuning R9, checks 4, 6 and
8):

| Field | Type | Range (in `limits.ore`) | Apply (Game Data & Tuning R1) | Meaning |
|---|---|---|---|---|
| `toughness` | float, unit `s` | 0.5 to 20, step 0.1 | `live` (a drilling use already started keeps its start value: Mining) | Drilling time per piece with a drill of power 1, in seconds. Mining owns the formula that turns it into time for a given drill; this system owns the per-ore value (Game Data & Tuning, R1: one thing's numbers live on its definition) |
| `drill_tier` | int, unit `count` | 1 to 3, step 1 | `live` | Lowest drill tier that can mine it |

Toughness follows the prototype's curve (2.0, 3.0, 4.4, 6.0 seconds for four
tiers), refitted to three tiers. Tier 3 can only be mined with the better
drill (power 2 in the prototype), so at the weakest drill able to mine each
tier a piece takes 2.0, 3.5 and 3.0 seconds. Provisional.

**R4. Containers.** A *container* is a fixed, ordered list of slots with an
identity. It is described by:

| Property | Type | Set by | Meaning |
|---|---|---|---|
| `container_id` | string | The owning system | Stable id, never reused: a stash's is its piece's id (ADR-0003, Decision 3); a player's carried containers are `carried.<playerId>.pack` and `carried.<playerId>.tools`; the salvage container's is the fixed id `salvage` |
| `owner` | `playerId` or `shared` | The owning system | Carried containers belong to one player; stashes and salvage are `shared` (in the home) |
| `slots` | int, 1 to 200 (the save-only salvage container is unlimited) | The owning system (Pack, Stash, Tools & Gear for carried tool slots; Save & Load for salvage) | Number of slots |
| `stack_scale` | int, 1 to 100 | The owning system | Multiplies every item's `stack_max` in this container |
| `accepts` | set of holdable kinds | The owning system | Which kinds may enter (a tool slot accepts only `tool`) |

A slot is either **empty** or holds **one holdable id and a count** from 1 to
that slot's *stack cap*, `stack_max × stack_scale` (formula F2). Every slot of
a container has the same scale. Slots are indexed 0 to `slots − 1`; *overflow
slots* (Edge Cases) can sit only after the last index. Containers in the MVP
and their values (each set by its owning design doc; the values here are
provisional starting points):

| Container | Owner | `slots` | `stack_scale` | Accepts | Effect |
|---|---|---|---|---|---|
| A player's pack | Pack | 16 (prototype `pack_slots`) | 1 | ore, material, item; `good` from Tier 2b | One ore piece per slot, as retested |
| A stash | Stash | 24 | 10 | ore, material, item, tool, gear; `good` from Tier 2b | A slot holds 10 ore of one kind |
| The hammer rack (`piece.rack.hammer`) | Tools & Gear (Building creates it with the piece) | 1 | 1 | tool | Holds one hammer; "hammer only" is held by the route (only Tools & Gear R13's Return adds to it; never a `Move` target in a panel). Cleared or lost in a storm as a stash's contents are, and counted with them by Storms' preview and Stash's `ExposedStashes` (cross-GDD review C3, 2026-11-30) |
| A player's carried tools | Tools & Gear | 3 (keys 1 to 3, Input) | 1 | tool | One tool per slot |
| The salvage container (`salvage`, save only) | Save & Load | unlimited (outside the 1 to 200 range; it has exactly as many slots as it has filled ones) | 1 | none for any operation (Save & Load fills it at load, outside operations) | Take-only: a player may `Move` or `TakeSlot` out of it; any `Add` into it returns 0 and an `AddAll`, `Move` or `Exchange` output into it is refused `cant_go_there` (Stash R11); naming it as a source of a `TakeCost` or `Exchange` is Malformed (R6); never cleared by storms (R8); empty in normal play (Save & Load R2, R5) |

**The salvage container.** It holds what Save & Load R5 could place nowhere
at load, and the extra of any saved stack above its cap after a lowered
`stack_max` (Save & Load R5, decided 2026-11-29). Load writes each relocated stack into it split into slots of the
item's `stack_max` (its scale is 1, so every slot keeps the cap rule; its
slots are unlimited, so splitting never runs out of room), appended after its
last slot. It is always Live and never Removed (`Remove(salvage)` is
Malformed); a slot that empties is removed at once and the slots after it
close up, as overflow slots do, so it has no empty slots and a slot index past
its last slot is Malformed. Stash shows it as the salvage crate and hides the
crate while it is empty (presentation, not a state). Its length is bounded by
what load relocates (at most the slots of the containers it relocated, each
stack split by its stack cap, plus the extra of over-cap stacks), so F3 never applies to it (nothing is added)
and F5's 64-bit sum covers it.

**Who may touch which container.** A request may take from or add to only the
requesting player's own carried containers and the shared containers its
owning rule allows (a stash at home). No request can spend or move another
player's pack. ADR-0003's single `carried` becomes one set of carried
containers per player, which needs an ADR-0003 amendment before co-op (Open
Questions 10); in the MVP there is one player, so nothing changes on disk.

**R5. Items are interchangeable.** Every unit of a holdable is the same as
every other unit of that id. Nothing a player holds carries its own state in
the MVP: no durability, no quality, no owner, no stored charge. A slot is
fully described by an id and a count, and a container by its list of slots.
This keeps the save small and makes duplication checks a matter of counting.
Per-item state (for example tool durability) would need a new slot shape and a
save migration; it is out of scope (Open Questions).

**R6. The container operations.** Every change to any container goes through
one of these operations, called only by the owning system's rules inside an
accepted request (Session & Authority, R4). All counts are whole numbers of 1
or more. A call is **Malformed** (Session & Authority's `malformed`, its R5)
and never reaches the operation if it names: a count of 0 or less; an id the
catalog does not know; a container that has been removed (States); another
player's carried container (R4, who may touch which container); a slot index
that names no slot of the container (below 0, or past its last indexed or
overflow slot); a `Move` whose source and target are the same container
(except a `Move` out of an overflow slot into its own container, below); or
the same container listed twice in the source list of a `TakeCost` or an
`Exchange`; the salvage container in the source list of a `TakeCost` or an
`Exchange`, or as the container of a `Remove`; or a `Take`, `TakeSlot`, `TakeCost` or `Clear` with no
destination, or with a container as its destination.

**Results.** Every operation returns a *result*: the count it moved (0 when
nothing moved) and a reason-code id, which is empty on success and one of the
ids below on a refusal. A refused operation changes nothing and posts no
ledger row. Every operation that moves units posts them to the ledger (R7)
itself, so no caller can drop a returned unit and break conservation.

**Requests made of several operations.** An owning system may run a list of
operations inside one accepted request (Stash's unpack is a list of `Move`s).
Each operation is atomic on its own and sees the state the previous one
left; a refused one is skipped and nothing already done is rolled back, so
partial success is allowed. The owning system decides what to report (Stash:
"some left in the pack"). The one exception is `Exchange`, which is a single
operation: its cost and its output both happen or neither does.

**Load is not a request.** Save & Load restores containers before the session
opens (Save & Load R5), outside any request. Where it must place a stack
somewhere other than its saved slot, it follows Save & Load R5's order: stack
by stack, into the first slot that takes it (a slot of the same id with room,
or an empty slot), containers in ascending piece id, then the pack; what
cannot be placed goes to the salvage container (R4, split by `stack_max`).
Nothing a load places is ever destroyed: only units whose id is retired or
unknown go to the removed-at-load sink (R10). The ledger opens in the step
after load, posting the loaded rows and the removed-at-load rows together
(R7).

| Operation | Effect | All-or-nothing? |
|---|---|---|
| `Add(c, id, n, src)` | Puts up to `n` units into container `c`, from `src` (the *world*, or a named faucet, R10): first tops up indexed slots already holding `id` whose count is below the cap, in slot order (never an overflow slot), then fills empty indexed slots in slot order (never overflow slots). Returns the number placed, `p` (formula F3). The `n − p` units that did not fit stay wherever they came from: an add never destroys anything. Never refused: a container with no room returns 0, and the caller decides whether 0 is a refusal | No: returns `p`, which may be 0 |
| `AddAll(c, id, n, src)` | As `Add`, but only if all `n` fit; otherwise changes nothing | Yes: refused with `no_room` |
| `Take(c, id, n, dest)` | Removes `n` units of `id` from `c` to `dest` (the *world* or a named sink, R10; never a container, which is `Move`'s job), counting every slot holding `id`, overflow slots included, and drawing from the last matching slot backwards (so overflow slots first, the last one first, shrinking it); a slot that reaches 0 becomes empty, and an overflow slot that reaches 0 is removed at once (Edge Cases). Posts one ledger row (`c` to `dest`) and returns `n` | Yes: refused with `not_enough` if fewer than `n` are present, overflow units counted |
| `TakeSlot(c, slot, dest)` | Takes the whole stack in one slot of `c` (indexed or overflow) to `dest` (the world or a named sink), posts one ledger row and returns the count. Pack's drop of a chosen slot uses it (Pack R5) | Yes: refused with `not_enough` if the slot is empty; a slot index that names no slot is Malformed |
| `Move(from, slot, to, id, n)` | Takes up to `n` units of `id` from one slot of `from` (`n` is clamped to the slot's count) and `Add`s them to `to`, in `Add`'s order (there is no target slot: a drag onto a particular slot is not supported in the MVP); whatever does not fit stays in the source slot. Returns the number moved. A `Move` from an overflow slot into its own container's indexed slots is allowed, the one exception to the same-container rule, so an over-capacity stack can come back in when room appears | No: returns the number moved; refused only as below |
| `TakeCost(cost, sources, sink)` | Takes a whole *cost* (a list of id and count pairs) into one named sink (Building's for a piece or repair) from an ordered list of distinct containers, drawing each id from the first container first, and within a container in `Take`'s order (overflow slots first). Posts one ledger row per id and source container and returns what was taken | Yes: refused with `not_enough` naming the first missing id in the cost's order if the sources together, overflow units counted, hold too little of any id |
| `Exchange(cost, sources, out_id, out_n, target)` | Crafting's step: `TakeCost(cost, sources, crafting sink)` followed by `AddAll(target, out_id, out_n, crafting faucet)`, with the room for the output checked on the containers as they would be *after* the cost is taken. Both happen, or neither. A recipe whose output id is also one of its cost ids fails the Ore & Item Economy CI test (R13), so it never reaches `Exchange` | Yes: refused with `cant_go_there` (the target does not accept the output's kind), `not_enough` or `no_room`, in the precedence below; nothing is taken on any refusal |
| `Clear(container, sink)` | Empties every slot, overflow slots included, into one named sink (R10: death, storm), posting one ledger row per id (its summed count, from the container to the sink) and returning what was removed. Moving contents somewhere else is always `Move`, never `Clear` | Yes |
| `Remove(container)` | Deletes an empty container (no filled indexed slot and no overflow slot); its `container_id` is never used again | Yes: refused with `not_empty` otherwise, including when only an overflow slot is filled |

- *Moves are the only way between containers.* There is no "drop into the
  void": discarding an item is its own request owned by the system that
  allows it (Pack's drop puts a chosen slot into the world on a run with
  `TakeSlot` to the world; at home, Stash or Pack decide). Anything that leaves a container either enters another one,
  enters the world, or is consumed by a named sink (R10).
- *One step.* An operation and every container it touches change inside one
  Simulation step, and the whole result lands in one snapshot (ADR-0003,
  Decision 3), so a crash can never leave a unit in two places or none.
- *Slot order is stable.* Operations never reorder slots; there is no
  automatic sort. A player-facing sort or split, if wanted later, is a
  separate operation owned by Pack or Stash, not something built from `Move`
  (which has no target slot).
- **Refusal reasons owned here** (a closed list, added to Session & Authority's
  own). Each has a stable *reason-code id*, which the rules return and the
  acceptance tests assert, and a *display name*, which is UI text (localised,
  with the item's display name filled in) and is never compared by code:

  | Reason-code id | Display name | When |
  |---|---|---|
  | `no_room` | No room | An `AddAll` or `Exchange` whose output does not fit, or a `Move` whose target has room for no unit |
  | `not_enough` | Not enough [item] | A `Take`, `TakeSlot`, `TakeCost` or `Exchange` short of units (a `TakeSlot` on an empty slot), or a `Move` whose source slot is empty or holds a different id |
  | `not_empty` | Not empty | A `Remove` of a container with any filled slot, overflow slots included |
  | `cant_go_there` | Can't go there | The target does not accept that kind: an `AddAll`, a `Move`, or an `Exchange`'s output; or, for an `Add` (never refused itself), the caller's refusal when the kind is not accepted (Gathering R4 step 4; Pack's pick-up) |

  When several apply, the first in this order is given: `malformed`
  (Session & Authority's), `cant_go_there`, `not_enough`, `no_room`.

**R7. Conservation and the ledger.** Outside the named faucets (R10), no
operation creates a unit; outside the named sinks, no operation destroys one.
Every operation posts its movements to a **ledger**, a list of events each
holding an id, a count and where the units went from and to: a container, the
*world* (a unit lying loose on the asteroid or in the valley, owned by Mining
or Pack's drop), a faucet or a sink. A valley spot's units are not in the
world: they are outside the ledger until the gathering faucet `Add`s them. For every id, the units in all
containers plus the units recorded as in the world plus the units recorded as
consumed by sinks equals the units recorded from faucets. This is the rule
every acceptance test of this document counts against. Picking a unit up from
the world is atomic, per unit: when a world stack of `n` units is offered and
`Add` places `p`, exactly `p` leave the world in the same step they enter the
container, and the world stack keeps `n − p`. Units still in the world when
the run or scene ends are posted to the *left in the world* sink, and units
Save & Load removes at load because their id is retired or unknown to the
*removed at load* sink (R10), so no unit leaves the economy outside a named
sink. A stack Save & Load cannot place is not removed: it is in the salvage
container (R4, R6).

The ledger lives for one session and is never saved. It opens after load
with one *loaded* row per id in the containers (salvage included), which
counts as a faucet for the balance; in the same opening step, each unit
removed at load is posted as a loaded row and a removed-at-load sink row, so
every sink row has its faucet. Conservation then holds from the first
operation of every session without storing history. Rows hold an id, a summed count, a source and a
destination: one row per operation per id (and per source container, for
`TakeCost`), never one per unit.

**R8. Carried versus stored.** What a player holds is *carried*: that player's
pack and carried tool slots (ADR-0003, Decision 3: "every item is saved in
exactly one place, a container or `carried`"). Everything in a stash is
*stored*. On a player's death, Run Flow calls `Clear(…, death)` on **that
player's** carried containers only (both: `carried.<playerId>.pack` and
`carried.<playerId>.tools`); that is the death sink. An abandoned run (the
game quit mid-run) is resolved as a death at the next start: Session &
Authority calls the same `Clear(…, death)` as the first operation after load,
once the ledger has opened (Run Flow R10, Save & Load).
A storm calls `Clear(…, storm)` (and `Remove` for a destroyed piece) on an
unsheltered stash through Stash (ADR-0003, Decision 6); that is the storm
sink. Storms never clear the salvage container (it is not a stash piece:
Stash R11); it is take-only, so being storm-proof gives no exploit. Nothing
else in the MVP removes stored items without a player's request, except Save
& Load's removed-at-load row for retired or unknown ids (R10).

**R9. Worth is a readout, not money.** The worth of a container is the sum of
its units' worth (formula F5). It is used for: the pack's worth readout
(Pack, Run HUD; the pack glow counts ore slots, not worth: Pack F3), the haul total at extraction and the best-haul statistic
(Run Flow, Save & Load: ADR-0002's "best-haul and total statistics"), and the
pacing check (R10). It is never spent and never earned on its own: nothing in
the MVP buys or sells. Valley materials, tools, gear and canisters have worth
0 in the MVP, so a pack full of rocks reads as worthless haul and only ore
makes the pack glow (art bible: ore is "the only faceted, glossy, fully
saturated thing" in the world). Market & Trading (Full Vision) may later turn
worth into a price; until then the player-facing word is "worth", never
"credits" or a currency sign.

- **At risk is more than haul.** Losing a better drill or a canister must not
  read as free. A second readout, **at risk**, shows what the player stands to
  lose on death: the pack's worth plus, for each carried tool and canister,
  its *replacement worth*. The replacement worth of an id is that of the
  cheapest recipe that makes it: the worth of the recipe's inputs, with any
  crafted input valued by its own replacement worth (summed recursively),
  divided by the recipe's `out_n` and rounded down to a whole number (64-bit
  integers, floored at each recipe, so inputs worth 25 with `out_n` 2 give
  12). An id that no recipe makes has replacement worth 0, so a tool made
  only from valley materials counts 0 on purpose (its inputs are worth 0);
  Pack and Run HUD label such a carried tool with its re-make cost ("Re-make
  at home: 2 rock, 4 stick", read from the recipe: Tools & Gear R11's re-make
  hints) rather than showing it as free. It is computed once from the catalog when it is
  loaded; the Ore & Item Economy CI test refuses recipe cycles (R13), so the
  sum always ends. At risk is shown, not banked: it is never part of haul
  worth, the best-haul statistic or the pack glow. Pack and Run HUD decide
  how both readouts look; at risk stays on screen all run (Open Questions
  16, decided 2026-11-29).
- **Haul worth is crew-wide.** A run's *haul worth* is the sum of every crew
  member's pack worth at extraction minus the sum at launch, floored at 0 (F5
  applied per pack). Handing ore to a partner during a run cannot inflate it,
  and ore carried out and back is not counted. Run Flow records both sums.
- **Best haul.** In the MVP (one player) each profile records one best haul,
  as Run Flow (F3) and Save & Load store it. Tagging it `solo` or `crew`, so a
  crew haul never overwrites the solo best, is deferred to the co-op ADR,
  because it adds a save field (Open Questions 10).
- **Full Vision.** Chits and meals have worth from Full Vision (R1, later
  tiers), so a pack holding them reads as worth above 0; the pack glow stays
  an ore cue (Pack decides how), and "only ore makes the pack glow" holds in
  the MVP.

**R10. Faucets, sinks and pacing.** The MVP economy is this closed table. A
system that adds a faucet or a sink adds a row here.

| Flow | Kind | Owner | Recurs? |
|---|---|---|---|
| Gathering rock and stick in the valley | Faucet | Gathering, Home Valley | Renewable, bounded: every spot comes back (concept, Recovery from failure), but the valley holds 72 rocks and 120 sticks and returns at most 7.2 and 12 a minute (Home Valley F1, F2) |
| Mining ore on a run | Faucet | Mining, Asteroid World | Each run |
| The output of a craft (a tool, a canister, refined ore) | Faucet | Crafting | Each craft; always paired with its cost in one `Exchange` |
| Removing a built piece (its refund) | Faucet | Building | Each removal: `Add` returns up to the piece's cost, less for a damaged piece (Building F4), and an item-backed piece returns its item; like Gathering, the faucet row posts only the `p` units placed; never more than was paid, so building is partly reversible and a piece is a sink only while it stands |
| Building a piece (its cost) | Sink | Building | While the home grows. A piece is a sink only while it stands (its removal refunds it), except an **upgrade in place** (Building R6a): the stick piece's cost is sunk for good, since the upgrade refunds nothing and a later removal refunds only the amber cost |
| Repairing the home (one action, at a material cost) | Sink | Building | After storms, mostly for starter pieces |
| Crafting a tool, workbench, canister or refined ore (its cost) | Sink | Crafting | Each time a tool is lost, a canister used or ore refined |
| A canister used on a run | Sink (consumed) | Oxygen | Each run that uses one |
| Everything a player carries, on that player's death or an abandoned run | Sink (lost) | Run Flow (death); Session & Authority at the next start (abandoned run, R8) | Each failed run |
| An unsheltered stash's contents in a storm | Sink (lost) | Storms, through Stash | Rarely; preventable by a roof |
| A unit dropped or left in the world (ore that did not fit, a dropped item) | World (not a sink: it can be picked up again until the run or scene ends) | Mining, Pack | When a pack is full |
| Left in the world: whatever world units remain when the run or scene ends | Sink (lost), posted to the ledger at scene end | Run Flow | Each run that leaves something behind |
| Removed at load: units whose id is retired (mapped to nothing) or unknown, which Save & Load removes at load | Sink (lost), posted in the ledger's opening step (R7) | Save & Load | Rarely; only after a data change |
| Moved to salvage at load: a stack Save & Load cannot place, or the extra of a saved stack above a lowered `stack_max` (Save & Load R5) | Not a sink: the units stay in the salvage container (R4), take-only, until the player moves them out | Save & Load | Rarely; only after a data change |
| Discarded at home (rock, stick and surplus canisters): a stack the player discards from the pack at home; canisters only beyond `canister_carry` (Pack R5a) | Sink | Pack | When a full pack has nowhere to go |

Gathering's faucet row posts only `p`, the units it placed, never the `n`
offered: what did not fit was never taken from the valley's spot.

Rules on the table:

- **Main family.** A cost's *main family* is the family with the largest share
  of the cost's worth (count × worth per family); a cost whose two families
  tie fails the Ore & Item Economy CI test (R13), and a cost of worth 0
  (valley materials only) has no main family.
- **Recurring or one-off.** Every cost carries a `recurrence` field set by its
  owner: `per_run` (paid on an ordinary run, such as a canister), `per_death`
  (paid after a death, such as re-making a lost drill), `per_storm` (repair)
  or `one_off` (a piece or workbench built once). A cost with a missing or
  unknown `recurrence` fails the CI test.
- **Coverage.** Each ore family must be the main input of, or a share of at
  least `min_amber_share` (0.2, a fifth; the knob is Crafting's,
  `tuning.crafting`, and this rule reads it rather than keeping its own) of
  the worth of, at least one `per_run` or `per_death` cost, so it is still
  spent after the home is fully built; and the main input of at least one
  *first build*: a `one_off` cost, or the first craft of any recipe (the
  same rule F4 uses, since the first better drill is built once before it is
  ever re-made). In the MVP, teal's first build is the better drill. The
  share is tested in integers, never as a float: `100 × W_f ≥ round(100 ×
  min_amber_share) × W_total`, so a share of exactly a fifth (for example a
  cost of 8 seaglass and 2 ochre, 20 of 100: Acceptance Criteria 21) passes;
  Crafting's canister is 10 of 30 (33%) and its better drill 70 of 215
  (32.6%). The Ore & Item Economy CI test fails the build
  when either half fails for either family (R13), so neither family can become
  decoration. A `per_storm` repair does not count towards the recurring half,
  because a finished home of run materials needs little repair. A recipe
  whose output is an ore of the same family as one of its inputs (a
  refine-down, R2) never counts towards coverage; this is a rule derived from
  the recipe, not a `recurrence` value. The Milestone A catalog, which has no
  ore faucet, is exempt.
- **The MVP ceiling is accepted.** Once the home is built in run materials,
  the recurring sinks (canisters, re-making lost drills, repair, death) are
  the only ore sinks, and ore will pile up in the stash for a player who
  rarely dies. Refining is not a ceiling sink: it skims about 13% of worth per
  step and keeps the rest as ore (R2). Coverage counts whether a recurring use
  *exists*, not how often it is paid: a player who never takes a canister and
  never dies spends no amber at all. That is part of the accepted ceiling, and
  the per-family surplus in F4 makes it visible; requiring a recurring amber
  use that every player must pay would be a scope change and waits for Open
  Questions 1's lasting sink. The pile must be *visible wealth* (Pillar 5):
  Stash shows its contents in the world, a stash visibly filling with ore, not
  only as a panel (a requirement on the Stash design doc). The Ore pacing
  report (advisory, never fails the build) prints the projected surplus per
  family per run after the ceiling (F4). A placeable ore trophy or
  inlay piece with a rising cost is recorded as the lead candidate for a
  lasting sink (Open Questions 1). Tier 1a's gear tiers add first builds,
  not a lasting sink; the first lasting sink in the plan is Full Vision's
  decor (Later-tier additions), so the ceiling holds through Tier 3 unless
  Open Questions 1 brings one earlier, and the Ore pacing report prints the
  surplus for each tier's catalog.
- **No upkeep.** No sink comes due on its own: nothing decays, nothing is
  charged on a timer (anti-pillar). Repair is only needed after a storm, and
  storms are forecast.
- **Rebuild guarantee.** From empty containers, valley materials alone must
  reach a workbench, a hammer, a basic drill and a shelter repair (concept,
  Recovery from failure). This system supplies the stack sizes and worth that
  Building and Crafting price against (rock and stick: `stack_max` 20, worth
  0); the costs themselves belong to them, and Home Valley's rebuild check
  (its F3) proves the valley holds enough. It assumes a
  run on the suit's own oxygen, without a canister, is possible (Oxygen's
  rule), so canisters are not part of the rebuild set.

**R11. Valley materials and other items in the MVP.**

| Id | Kind | Family | Tier | `stack_max` | Worth | Notes |
|---|---|---|---|---|---|---|
| `material.rock` | material | none | 0 | 20 | 0 | Gathered in the valley; renewable |
| `material.stick` | material | none | 0 | 20 | 0 | Gathered in the valley; renewable |
| `item.canister.oxygen` | item | none | 0 | 2 | 0 | Made by Crafting, used by Oxygen; the stack of 2 matches the prototype's `canister_carry` so a single pack slot holds a run's canisters. Oxygen decides how many may be carried; the Ore pacing report (advisory, never fails the build) prints both values when `stack_max` differs from Oxygen's `canister_carry` (R13) |

Every ore has `stack_max` 1 (one piece per slot in the pack; ten per stash
slot through the stash's scale), which the Ore & Item Economy CI test checks
(R1, R13). Tools have `stack_max` 1 and worth 0;
their other fields belong to Tools & Gear.

**R12. Milestone A subset.** Milestone A (the valley home) has no runs, so it
uses only rock, stick, the hammer and the basic drill, the pack, stashes,
carried tools and every operation in R6. Ore definitions exist in the catalog
from the start (so Building and Crafting can name ore costs for later pieces),
but no faucet produces ore until Milestone B. The criteria that need ore *in
play* (mined on a run, or shown in a run's readouts and screenshots) are
marked [B] under Acceptance Criteria. Fixture-based Logic tests that build
ore in a test (worth, at risk, haul worth, coverage, the pacing report) are
not [B] and run from Milestone A.

**R13. Checks: the Ore & Item Economy CI test and the Ore pacing report.** The
runtime catalog only passes or fails, and it checks only what data can hold:
every numeric field against `limits.holdable` and `limits.ore`, the `family`
enum, references, and the constraints inside `tuning.ore_and_item_economy`
(Game Data & Tuning R9, checks 4 to 9b); there is no warning tier. A rule the
data cannot hold (across kinds, definitions, sets or systems) is an *owner CI
test*: an EditMode test that reads the loaded catalog, lives outside the
catalog, and may be advisory (Game Data & Tuning R3). This system has two
owner CI tests and nothing else at run time:

- **The Ore & Item Economy CI test** (blocking; story type Logic). The Ore &
  Item Economy CI test fails the build when any of these fails, naming the
  definition and the rule:
  1. *Per-kind ranges* (R1): ores have `tier` 1 to 3, `worth` 1 or more,
     `stack_max` 1 and family `amber` or `teal`; materials, items, tools and
     gear have `tier` 0, `worth` 0 and family `none`; tools have `stack_max`
     1 (R11). Tier-gated (R1, later tiers): from Tier 2b goods follow ore's
     rule; from Full Vision items may have `worth` 0 or more. The test reads
     the build's tier from the catalog's tier gate, so an MVP build still
     refuses a good or an item with worth.
  2. *Coverage* (R10), including a missing or unknown `recurrence`.
  3. *Main-family tie* (R10).
  4. *First-drill recipe* (Edge Cases): the recipe for the first drill of tier
     `k` needs no ore whose `drill_tier` is `k` or higher.
  5. *Refine-down* (R2): every recipe whose output is an ore takes only ore of
     the output's family, exactly one tier above the output, and gives
     `floor(worth(t) / worth(t − 1))` units per input unit, so its output
     worth is no more than its input worth. A recipe whose input is a good
     is rule 5b, not this rule.
  5b. *Goods refining* (R2, from Tier 2b): every recipe whose input is a
     good and whose output is an ore takes one good of the output's family,
     exactly one tier above the output, and gives `floor(worth(good) /
     worth(output))` units per good (`good.alloy` → 3 `ore.ochre`;
     `good.core.sun` → 3 `ore.gild`).
  6. *Replacement-worth cycles* (R9): no recipe needs, directly or through
     crafted inputs, the id it makes.
  7. *Output also a cost* (R6, `Exchange`): no recipe's output id is one of
     its cost ids.
- **The Ore pacing report** (advisory, never fails the build: "helpers emit
  observations, never verdicts"). The Ore pacing report prints: worth per
  second for every ore at its weakest capable drill, and any ore below the
  tier beneath it (F1); the canister's `stack_max` beside Oxygen's
  `canister_carry` when they differ (R11); and F4 for every cost (price in
  runs against its band and the yield set that priced it, unreachable costs,
  `ceiling_runs`, the worth share per family and tier, and the surplus per
  family in worth and as a share of that family's haul; `H_ref` beside
  `pacing_haul_worth` and Σ yield × worth beside `H_attempt`, so a hand-copied
  knob that drifts is visible); and every ore tier that
  no cost names directly (R2, tier roles). Each F4 value carries a status,
  `computed`, `not_computed` (an input such as Building's reference home or a
  yield is missing) or `unreachable`, which tests assert instead of display
  text. It is the only reader of
  `tuning.ore_and_item_economy` (whether such CI-only keys belong in the
  runtime catalog is Open Questions 13).
- *A cost that names the same id twice, or a count of 0,* is not checked
  here: it stays a Crafting and Building test, on the costs they own.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. Each item
applies from the tier named. The rules above carry the tier-gated clauses
these need (R1 later tiers, R2 goods refining, R9 Full Vision, R13 rules 1
and 5b); in the MVP every rule above holds as written.

- **New holdables.** `kind: good` (Tier 2b): `good.alloy` (amber, tier 2,
  35), `good.circuit` (teal, tier 2, 35), `good.core.sun` (amber, tier 3, 120),
  `good.core.tide` (teal, tier 3, 120), each `stack_max` 1 and refining down
  into its family's ore (Crafting). Farming's seeds, crops and meals (Alpha:
  `kind: item`, ids `item.seed.*`, `item.crop.*`, `item.meal.*`); from Full Vision crops and meals have worth (rootbulb 4,
  glowcap 10, root stew 24, glowcap broth 70: Market & Trading R3), seeds 0.
  `item.chit` (Full Vision; worth 1, `stack_max` 100) and `item.trophy.titan`
  (Tier 3; worth 0, `stack_max` 1).
- **R9's wording (Full Vision; Market & Trading R1).** From Full Vision worth
  has a price at the market and the money is "chits"; still never a currency
  sign. Every sellable holdable carries `demand_per_h` (Market & Trading).
- **New rows for R10's table.**

  | Flow | Kind | Owner | Recurs? |
  |---|---|---|---|
  | Upgrading the ship | Sink | Ship & Destination Map | Twice in Alpha (one-off) |
  | Gathering seeds | Faucet | Gathering, Home Valley | Renewable, bounded (Home Valley's seed spots) |
  | Harvesting a crop (crops and one seed) | Faucet | Farming | Each harvest |
  | Planting a seed | Sink | Farming | Each planting |
  | Eating a meal | Sink (consumed) | Farming | Each meal |
  | A crop on a plot that falls | Sink (lost) | Farming, through Building | Rarely; preventable by a roof |
  | Opening a crate or vault (goods) | Faucet | Stealth & Guard AI | Each heist |
  | The boss cache (cores, trophy) | Faucet | Melee Combat & Bosses | Each boss beaten |
  | Selling at the market (every sellable holdable: ore, goods, crops, meals) | Sink | Market & Trading | Each sale; selling surplus ore is the Full Vision ore sink |
  | Chits paid for a sale | Faucet | Market & Trading | Each sale |
  | Chits spent on ore, seeds or decor | Sink | Market & Trading | Each purchase |
  | Items bought at the market (ore, seeds, decor) | Faucet | Market & Trading | Each purchase |

  Market purchases are an exchange: the bought items come from the market
  faucet in the same step. **Spread rule:** for any holdable, its buy price
  is at least its sell price plus the refine loss (about 13% of worth, R2),
  so selling, buying and refining in any order can never raise worth (Market
  & Trading owns the prices; its CI test checks this). Decor (Market & Trading R7) is the lasting sink
  Open Questions 1 asked for, from Full Vision; the MVP ceiling stays accepted.

### States and Transitions

Items have no state (R5). Slots have two states, and containers have a short
life owned by the system that creates them.

**A slot**

| State | Holds | Becomes |
|---|---|---|
| Empty | Nothing | Filled, when an `Add` or `Move` places at least one unit |
| Filled | One id, count 1 to stack cap | Empty, when a `Take`, `TakeSlot`, `TakeCost`, `Move` or `Clear` brings the count to 0; stays Filled while the count changes |
| Overflow (only after the last index, Edge Cases) | One id and a count, kept after a patch lowered `slots` | Removed at once when a `Take`, `TakeSlot`, `TakeCost`, `Move` or `Clear` brings its count to 0; never Empty, never filled or topped up by an `Add` |

A Filled slot never changes id: to hold a different id it must become Empty
first. "Full" (count equal to the cap) is not a state; it is a test (F3).
There are no empty overflow slots: one that empties is removed in the same
step, and the overflow slots after it close up; the indexed slots never
shift.

**A container**

| State | Meaning | Entered when | Left when |
|---|---|---|---|
| Live | Exists, accepts operations | The owner creates it: a player's pack and carried tool slots with that player's profile; a stash when its piece is built (Stash, Building); the salvage container always (it never leaves Live, even when empty: R4) | Its owner removes it (never, for salvage) |
| Removed | Gone; its id is never used again, and any operation naming it (a second `Remove` included) is Malformed | `Remove` on an empty container (no filled indexed or overflow slot), or `Clear(…, storm)` then `Remove` when a storm destroys its piece (ADR-0003, Decision 3) | Never |

There is no "locked" state. Whether a request may touch a container at a given
moment is the session check (Session & Authority, R5: home actions are refused
during a run, run actions at home), not a property of the container. Stored
containers are not touched during a run because no request can reach them; a
storm resolved at the end of the run (ADR-0003, Decision 6) clears them
through Stash, inside the run-end order.

### Interactions with Other Systems

Every interaction is a plain call on the Simulation side (ADR-0001); no system
reads another's containers except through these.

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Game Data & Tuning (1) | In | Holdable definitions (`ore.*`, `material.*`, `item.*`, from Tier 2b `good.*`, plus the common fields on `tool.*` and `gear.*`), checked by the catalog against `limits.holdable` and `limits.ore` before the session starts (its R9); `tuning.ore_and_item_economy`, read only by the Ore pacing report | Game Data & Tuning owns loading and the catalog checks; this document owns the fields, `limits.holdable`, `limits.ore`, the Ore & Item Economy CI test and the Ore pacing report (R13) |
| Session & Authority (2) | In / out | Container operations run only inside an accepted request; this system's reason-code ids (R6: `no_room`, `not_enough`, `not_empty`, `cant_go_there`) are returned as the owning system's reason, beside Session & Authority's `malformed`; an abandoned run is resolved as a death at the next start, `Clear(…, death)` as the first operation after load (R8) | Session & Authority |
| Home Valley (5) | In / out | Its gatherables give `material.rock` and `material.stick` (half of the gathering faucet, R10); its rebuild check (its F3) reads their stack sizes and worth and proves the valley holds enough for the rebuild set | Home Valley owns gatherables and the rebuild check; this document owns the materials |
| Pack (8) | Out | Each player's pack is a container (16 slots, scale 1); pick-up uses `Add` from the world (per unit, R7), drop of a chosen slot uses `TakeSlot` into the world (Pack R5); worth (F5) for the readout (the glow counts ore slots: Pack F3), and at risk (R9) | Pack owns the container's values and its requests |
| Tools & Gear (9) | Out | Carried tool slots are a container; tool and gear definitions carry R1's fields; `drill_tier` on ore is compared with a drill's tier | Tools & Gear owns tool fields and drill tiers |
| Gathering (10) | Out | Faucet: `Add(pack, gives, p, gathering)` into the pack, from the gathering faucet (a named row in R10, not an id: there is no `faucet.gathering`); the faucet row posts only the `p` placed, and what does not fit stays in the valley's spot | Gathering |
| Building (11) | In / out | `TakeCost(…, building sink)` for a piece, an upgrade in place (`TryUpgrade` → `TakeCost` of the amber piece's full cost, `one_off`; Building R6a) or a repair; `Add(…, removal refund)` when a piece is removed (Building F4, the refund faucet, R10); `Remove` of an empty container when a stash piece is taken down; must follow R2's family use and R10's coverage, and tag each cost's `recurrence`; publishes the reference home and its repair for F4 (Open Questions 20) | Building owns piece costs |
| Stash (12) | Out | Each stash is a shared container (24 slots, scale 10); `Move` between pack and stash; `Clear(…, storm)` and `Remove` for Storms; shows its contents in the world (R10); presents the salvage container as the take-only salvage crate (R4; Stash R11) | Stash owns its containers and its requests |
| Crafting (13) | Out | `Exchange` for every recipe (cost and output in one operation; the cost goes to the Crafting sink and the output comes from the Crafting faucet, R10); the refine-down recipes at R2's rate; the amber share in canister and better-drill recipes (R10), whose knob `min_amber_share` is Crafting's and is read by R10's coverage rule; `recurrence` on each recipe; the Ore & Item Economy CI test's recipe rules (R13) | Crafting owns recipes |
| Storms (14) | Out (through Stash) | The storm sink: `Clear(…, storm)` on unsheltered stashes, then `Remove` on destroyed ones | Storms decides; Stash performs |
| Home HUD & Panels (15), Run HUD (24) | Out | Container contents (ids and counts), worth totals, refusal reasons; display data by id | HUDs own the look |
| Oxygen (19) | Out | Canister sink: `Take(pack, item.canister.oxygen, 1, oxygen sink)` from the user's pack when one is used; `canister_carry` compared with the canister's `stack_max` by the Ore pacing report (R11, R13) | Oxygen |
| Mining (21) | Out | Ore fields `toughness` and `drill_tier`; faucet: `Add(pack, ore.*, 1, mining faucet)` into the miner's pack when a piece breaks free, or the piece goes to the world (ledger, R7) | Mining owns the drilling formula and what happens to a piece that does not fit |
| Run Flow (22) | Out | Death sink: `Clear(…, death)` on both of the dying player's carried containers (an abandoned run is Session & Authority's, at the next start); the left-in-the-world sink at scene end (R10); crew haul worth (R9: the sum of F5 at extraction minus the sum at launch, floored at 0) and one best haul, for statistics; the move of the haul into a stash is Stash's | Run Flow |
| Save & Load (7) | Out | Container contents as id and count per slot, in slot order; ids are stable and never reused (ADR-0002); placement at load in its R5 order, outside any request, with the remainder to the salvage container (R4, R6) and only retired or unknown ids to the removed-at-load sink (R10); one best haul (R9) | This system owns the slot shape (id and count per slot, slot order); Save & Load owns the file format |
| Asteroid World (16) | In | `expected_yield` per ore (better-drill; F4 derives the basic-drill set from it, as its F3 describes) and `share_f` per family (its F3), and `H_ref`, which `pacing_haul_worth` follows; read only by the Ore pacing report (F4) | Asteroid World owns the distribution |
| Storms (14), for F4 | In | `storm_rate` (its F5), read only by the Ore pacing report | Storms |
| Market & Trading (35, Full Vision) | Out, later | Worth as the base of a price | Market & Trading |

## Formulas

Systems-designer and economy-designer lenses applied: every formula below was
worked at its minimum, its maximum and at zero; the boundary findings are
listed after each one. All counts and worth values are integers; no formula
here uses floating point at run time (F1 and F4 are computed only at design
time and by the Ore pacing report, R13). Every `count × worth` product, and
every sum of them, is done in 64-bit integers.

### F1. Worth per tier

The worth_per_tier formula is defined as:

`worth(t) = floor( W1 × R^(t − 1) / 5 ) × 5`, for `t` = 1, 2, 3

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `t` | int | 1–3 | data file (the ore's `tier`) | Ore tier |
| `W1` | int | 10–100, a multiple of 5 | design guideline (this formula) | Worth of a tier-1 ore piece: 10 |
| `R` | float | 2.5–6 | design guideline (this formula) | Worth ratio between tiers: 3.5 |
| `5` | int | — | constant | Rounding grain, so worths read as round numbers |

**Output Range:** 10, 35, 120 with the values above. With `R` at 2.5: 10, 25,
60; at 6: 10, 60, 360. With `W1` a multiple of 5 and `R` at least 2.5, no tier
floors to 0 and no two tiers tie.

**Example:** `t` = 3: 10 × 3.5² = 122.5; 122.5 / 5 = 24.5, floored to 24; 24 × 5
= **120**.

**Why these numbers.** F1 is a design rule for setting each ore's `worth`
field, not a run-time calculation: the field holds the result, and the
designer may override one ore's worth with a rationale. The test is *worth per
slot*, because what binds a run is the 16-slot pack and the time exposed, not
drilling seconds: worth per slot rises 3.5 times per tier, twelvefold from tier
1 to tier 3, which is what makes dropping cheap ore for a better seam a real
choice (Player Fantasy, framing 3). Tier 1 stays worth a slot because recipes
name it and refine-down makes it from higher tiers, not because of its worth
(R2). Worth per second of drilling, at the weakest drill able to mine each tier
(basic for tiers 1 and 2, better for tier 3), also rises: 10 / 2.0 = 5, 35 /
3.5 = 10 and 120 / (6.0 / 2) = 40 per second, so a deeper seam pays more for
the noise made. The prototype's four tiers ran 5, 10, 18, 37 per second.

**Boundaries.** `t` = 0 is not an ore tier (valley materials have worth 0 by
R11, not by F1). Below `R` 2.5 (outside the range), worth per slot gains too
little per tier to change a decision. The Ore pacing report (advisory, never
fails the build) prints an ore whose worth per second at its weakest capable
drill is lower than the tier below it (R13; Acceptance Criteria 19 and 36).

### F2. Stack cap

The stack_cap formula is defined as:

`cap(id, c) = stack_max(id) × stack_scale(c)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `stack_max(id)` | int | 1–999 | data file (holdable definition) | Units per slot at scale 1 |
| `stack_scale(c)` | int | 1–100 | data file (the owning system's container values) | The container's multiplier |

**Output Range:** 1 to 99,900, within a 32-bit integer. Typical: an ore in the
pack, 1 × 1 = 1; an ore in a stash, 1 × 10 = 10; rock in a stash, 20 × 10 =
200.

**Example:** `material.stick` in the pack: 20 × 1 = **20** per slot.

**Boundaries.** Both factors are at least 1, so the cap is never 0 and every
accepted kind always fits in an empty slot.

### F3. How many units an add places

The add_placed formula is defined as:

`room(id, c) = Σ over indexed slots s of c holding id ( max(0, cap(id, c) − count(s)) ) + empty(c) × cap(id, c)`

`p = 0` if `c` does not accept the kind of `id`; otherwise `p = min(n, room(id, c))`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `n` | int | 1–2,147,483,647 | calculated (the request) | Units offered |
| `count(s)` | int | 1–99,900 | calculated (container state) | Units in a slot holding `id`; can exceed the current cap after a patch (Edge Cases) |
| `empty(c)` | int | 0–slots | calculated (container state) | Empty indexed slots in `c` (overflow slots never count) |
| `cap(id, c)` | int | 1–99,900 | calculated (F2) | Stack cap |
| `p` | int | 0–`n` | calculated | Units placed; `n − p` stay at their source |

**Output Range:** 0 (no room, or the container does not accept the kind) to
`n`; never negative, because a slot at or above its cap (after a patch lowered
the cap) adds 0, not a negative room. `room` is at most 200 × 99,900 = 19,980,000, within a 32-bit integer.

**Example:** a pack (16 slots, scale 1) holding 3 sticks in slot 1, 15 other
slots full of ore, is offered 20 sticks: room = (20 − 3) + 0 × 20 = 17, so
**p = 17**; 3 sticks stay on the ground.

**Boundaries.** `n` = 0 never arrives (Malformed, R6). A full container gives
`room` = 0 and `p` = 0; `AddAll` is then refused with `no_room` and `Add`
returns 0 without being refused (the caller decides whether 0 is a refusal:
Mining and Gathering treat it as `no_room`). The `accepts` check comes before
the room check: an `Add` of a kind the container does not accept places 0
however much room it has, and a caller that turns that 0 into a refusal
reports `cant_go_there`, not `no_room` (R6's precedence; Gathering R4 step 4
checks `accepts` itself before it asks for room).

### F4. Pacing: a cost's price in runs

The price_in_runs formula is defined as:

`H_attempt = H × success_rate`
`worth_price(cost) = Σ over (id, count) in cost ( count × worth(id) ) / H_attempt`
`S_f,t = Σ over tiers s ≥ t of family f ( m(s, t) × expected_yield(f, s) )`, from the cost's yield set (`better` or `basic`, below)
`N_f,t(cost) = Σ over tiers s ≥ t of family f ( m(s, t) × count(f, s) )`
`yield_price(cost) = max over families f and tiers t with N_f,t > 0 ( N_f,t / S_f,t )`, or 0 if the cost holds no ore
`price(cost) = max(worth_price(cost), yield_price(cost))`, or *unreachable* if some `N_f,t` > 0 has `S_f,t` = 0
`ceiling_runs = price( Σ cost over the first-build set )`
`surplus_f = H_attempt × share_f − [ Σ over per_run costs k ( uses_k × W_f,k ) + (1 − success_rate) × Σ per_death W_f + storm_rate × W_f(reference repair) ]`

where `m(s, t)` is the product of R2's refine-down rates from tier `s` down to
tier `t` (`m(t, t)` = 1; with F1's worths every step is 3, so `m(3, 1)` = 9).

`worth_price` alone treats ore as interchangeable, but ore converts only
*down* (R2): a cost of 24 seaglass needs 24 seaglass, or verdite and
tidestone refined into it, never ochre. `yield_price` captures that: `S_f,t`
is family `f`'s average supply per attempted run of tier `t` or anything
that refines into it, counted in tier-`t` units, and `N_f,t` is what the cost
needs at tier `t` or above, in the same units. Each `N_f,t / S_f,t` is the
number of average attempts that family's haul needs to cover that part of
the cost even if everything above it is refined down; the largest is the
binding one. Refining's worth loss (R2) is already inside `m`: three
seaglass come from one verdite worth 35, not from 30 worth of seaglass. It is
over **ore ids only**: valley materials have no yield and are skipped.

**Two yield sets.** Asteroid World's yields assume the better drill (its F3:
a basic-drill player cannot mine tier 3, so their yield shifts to tier 2).
F4 therefore has two sets of `expected_yield`: **`better`**, Asteroid
World's values, and **`basic`**, the same values with each family's tier-3
yield added to its tier-2 yield and tier 3 set to 0. A cost is priced with
`basic` when it is in the first-build set or tagged `per_death` (the first
better drill, and every re-make after a death, are paid by a player who holds
only the basic drill, because the better drill is lost on death), and with
`better` otherwise (`per_run`, `per_storm`). The report prints which set
priced each cost. A `basic` price is conservative for home pieces built after
the first better drill; it is the honest price for the drill itself.

`expected_yield` comes from Asteroid World (its F3); if any ore id has no
`expected_yield` recorded, `yield_price` has status `not_computed` and the
report names the missing ids. An `expected_yield` of 0 only lowers the
supply sums; the cost is *unreachable* only when a needed sum is 0, which the
report flags instead of dividing.

The **first-build set** is Building's *reference home* (a named list of
pieces and counts, which Building publishes for this report; Open Questions
20) plus one first craft of every recipe whose output is not an ore (the
first better drill is built once before it is ever re-made). Recipes whose
output is an ore (refine-down, R2) are conversions and are never in it, the
same rule as coverage (R10). `ceiling_runs` prices the set's summed cost
once, at `basic` yields, so it reads as "runs to build the home and its tools once", not one of
each piece type; until the reference home exists it has status
`not_computed`. `surplus_f` is printed per family: the family's expected haul
worth per attempted run minus its expected recurring spend, so the MVP
ceiling (R10) is a known number for amber and for teal.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `count`, `count(f, s)` | int | 0–999 | data file (a piece's or recipe's cost) | Units of one input; of family `f`'s tier-`s` ore |
| `worth(id)` | int | 0–100,000 | data file (holdable definition) | Worth of one unit |
| `H` | int | 100–5,000 | data file (`pacing_haul_worth`) | Expected haul worth of one *successful* MVP run: 622, Asteroid World's `H_ref` (its F3), an estimate from the layout, not yet measured in play |
| `success_rate` | float | 0.1–1 | data file (`pacing_success_rate`) | Share of runs that extract: 0.7, placeholder |
| `H_attempt` | float | 10–5,000 | calculated | Expected haul worth per run attempted, deaths included: 435.4 |
| `expected_yield(f, s)` | float | 0–16 | Asteroid World F3 (`better`); derived (`basic`) | Average units of family `f`'s tier-`s` ore brought home per attempted run. `better`: ochre 1.53, gild 3.39, sunstone 0.70, seaglass 1.47, verdite 3.42, tidestone 0.70. `basic`: ochre 1.53, gild 4.09, sunstone 0, seaglass 1.47, verdite 4.12, tidestone 0 |
| `m(s, t)` | int | 1–9 with F1's worths | calculated (R2's rates) | Tier-`t` units one tier-`s` unit refines into |
| `S_f,t`, `N_f,t` | float, int | 0 and up | calculated | Supply per attempt and need, in tier-`t` units |
| `price` | float | 0 and up, or unreachable | calculated | How many average runs the cost takes |
| `ceiling_runs` | float | 0 and up, or not computed | calculated | Runs to build the first-build set once |
| `share_f` | float | 0–1 | Asteroid World F3 | Family `f`'s expected share of haul worth: amber 0.499, teal 0.501 |
| `W_f,k`, `Σ per_death W_f` | int, 64-bit | 0 and up | calculated (costs and their `recurrence`) | Worth of family `f`'s ore in cost `k`; summed over every `per_death` cost |
| `uses_k` | float | 0 and up | Oxygen (for the canister); 1 until it publishes one | Expected uses of `per_run` cost `k` per attempted run |
| `W_f(reference repair)` | int | 0 and up | Building F3 | Family `f`'s worth in one repair of the reference home after one storm |
| yield set | enum `better`, `basic` | — | derived from the cost's `recurrence` and the first-build set | Which `expected_yield` set prices the cost (above) |
| `storm_rate` | float | 0.03–6 | Storms F5 | Storms per attempted run: 0.33. Storm repair costs no run ore (Building F3 repairs amber from its stick twin's valley materials), so `W_f(reference repair)` is 0 with MVP pieces |
| `surplus_f` | float | at most 5,000; unbounded below | calculated | Family `f`'s worth left over per attempted run once every one-off cost is paid; negative means the family is spent faster than it is mined |

Supplies from the `better` yields: amber `S_1` = 1.53 + 3 × 3.39 + 9 × 0.70
= 18.00, `S_2` = 3.39 + 3 × 0.70 = 5.49, `S_3` = 0.70; teal `S_1` = 18.03,
`S_2` = 5.52, `S_3` = 0.70. From the `basic` yields: amber `S_1` = 1.53 + 3 ×
4.09 = 13.80, `S_2` = 4.09, `S_3` = 0 (a cost naming tier 3 is unreachable at
`basic`, correctly: a basic-drill player cannot mine it); teal `S_1` = 1.47 +
3 × 4.12 = 13.83, `S_2` = 4.12, `S_3` = 0.

**Output Range:** 0 for costs paid only in valley materials (worth 0, no ore
id, so no yield price). `surplus_f` is at most `H_attempt` (5,000, with
`share_f` 1 and no recurring spend) and has no floor; a negative value is
printed as a deficit, not clamped, because it is an observation. Target bands, which Building and Crafting price against, are tuning
values (Tuning Knobs):

| Cost | Band | Why |
|---|---|---|
| A canister (`per_run`) | 0.15 runs or less | Paid most runs; must not tax every outing |
| Re-making a lost drill (`per_death`) | 0.5 to 1.0 runs | Losing the better drill should sting (Pillar 3: "this pillar picks the sting"); the prototype's better drill cost about 0.66 of its retested haul |
| A repair after a storm (`per_storm`) | 0.25 runs or less | Storms are forecast and preventable; repair must not become a chore (systems index: one action repairs the whole home) |
| A one-off *structure* (a named set of pieces Building publishes, such as a room) or a workbench | 0.5 to 3 runs | Priced per structure, not per piece: a modular piece is a small part of a room (an amber wall is 65 worth, under 0.5 runs by F4: 0.15 by worth, 0.33 by yield at `better`, 0.43 at `basic`) and is not banded on its own |
| `ceiling_runs` | `pacing_ceiling_runs_min` to `pacing_ceiling_runs_max` (15 to 30, about 2.5 to 7.5 hours of 10 to 15-minute runs) | |

A death already costs everything carried, on average about one successful
haul and up to 1,920 worth (a pack of tier 3), plus the drill; the bands do not
claim that a failed run is cheap, only that recovering the *tools* takes a
known amount of play. The surplus counts every `per_death` cost as lost on
each death, which assumes every such item is carried; a `per_death` item not
carried on a typical run is its owner's to flag.

**Example:** a better drill costing 6 `ore.seaglass`, 3 `ore.verdite` and 2
`ore.gild` (Crafting's first re-price; it has since re-costed to 4 seaglass, 3
verdite and 2 gild, as below), tagged `per_death` (teal-main, as R2 asks of a tool, with an
amber share that passes coverage): worth 60 + 105 + 70 = 235; amber share
70 / 235 = 29.8%, at least a fifth; worth price 235 / (622 × 0.7) = 235 /
435.4 = **0.540 runs**. It is `per_death`, so it is priced at `basic`
yields: teal `N_1` = 6 + 3 × 3 = 15, 15 / 13.83 = 1.085; teal `N_2` = 3, 3 /
4.12 = 0.728; amber `N_1` = 3 × 2 = 6, 6 / 13.80 = 0.435; amber `N_2` = 2, 2
/ 4.09 = 0.489. Price = max(0.540, 1.085) = **1.085 runs**, just above the
`per_death` band (0.5 to 1.0): a balance flag for Crafting, whose recipe is
exactly this one until Crafting re-costed it (Open Questions 24) to 4 seaglass,
3 verdite and 2 gild, worth 215, amber 70 of 215 = 32.6%, prices at max(215
/ 435.4 = 0.494, teal `N_1` 13 / 13.83 = 0.940) = 0.94 runs, inside the band. At
`better` yields the same cost would read 15 / 18.03 = 0.832, which is why the
set matters: it is the price for a player who still has the drill, not for
the one re-making it. Crafting's canister, 2 seaglass and 1 ochre, is
`per_run` and priced at `better`: max(30 / 435.4 = 0.069, 2 / 18.03 = 0.111)
= 0.11 runs, inside its band.

**Surplus example** (Asteroid World's shares, Crafting's canister and better
drill, one canister per attempted run, Storms' `storm_rate` 0.33, and an
amber repair of 0 because repair spends only valley materials, Building F3):
amber spend = 1 × 10 + 0.3 × 70 + 0.33 × 0 = 31, `surplus_amber` = 435.4 ×
0.499 − 31 = **186.3 worth per run**; teal spend = 1 × 20 + 0.3 × 145 = 63.5 (the re-costed drill's teal worth),
`surplus_teal` = 435.4 × 0.501 − 63.5 = **154.6 worth per run** (176.3 and
134.6 with two canisters per run). As a share of each family's expected haul
worth per attempt (`H_attempt × share_f`, 217.3 amber and 218.1 teal), that is
86% of amber and 71% of teal left over; the report prints `surplus_f` both in
worth and as this percentage. Both families pile up once the home is built;
that is the accepted MVP ceiling (R10), now a known size. The surplus is an
upper bound: it assumes the home is always repaired, and an amber piece left
unrepaired until it falls (Building) is an optional sink F4 does not count.
At this rate (about 341 worth, about 8.8 ore units, per attempt) one 24 × 10
stash fills in about 27 runs, so stash room (Open Questions 18) binds before
the pile does.

**Why these numbers.** `H` = 622 is Asteroid World's reference successful
haul (`H_ref`, its F3), computed from the seam layout, the 16-slot pack and
visit shares; with its yields, Σ yield × worth = 436.4 per attempt against
`H_attempt` 435.4, so the two agree. It replaces the retest's single pack of
590, which was valued at the prototype's four-tier worths (10, 30, 80, 220)
(`prototypes/star-haul/REPORT.md`). It is still an estimate, not a
measurement: `H` follows the median logged haul once Run Flow logs at least
three real successful hauls, and `success_rate` is a guess until it logs
attempts. The 15 to 30 run ceiling is a guess at how long the MVP's
progression should last before Tier 1a's gear tiers take over; provisional,
for the designer's review before Milestone B. The home is the host profile's
in the MVP; whether a crew shares one home or each player has their own, and
how crew size scales `H`, is the co-op ADR's.

**Boundaries.** `H` is at least 100 and `success_rate` at least 0.1, so
`H_attempt` is at least 10 and never 0; a supply sum of 0 is never divided
by (unreachable). The `count × worth` products are 64-bit: one stash slot of
99,900 units of worth 100,000 is about 10¹⁰, past 32 bits before any sum. F4
is printed for every cost by the Ore pacing report (advisory, never fails the
build: "helpers emit observations, never verdicts"); a value outside its band
is a balance question for the cost's owner. The report also prints, per
family and tier, the share of each cost's worth, every unreachable cost, and
`surplus_f` for each family.

### F5. Worth of a container

The container_worth formula is defined as:

`W(c) = Σ over every filled indexed slot and every overflow slot s of c ( count(s) × worth(id(s)) )`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `count(s)` | int | 1–99,900 | calculated (container state) | Units in the slot |
| `worth(id(s))` | int | 0–100,000 | data file | Worth of one unit |
| `W(c)` | int, 64-bit | 0 to about 2 × 10¹² | calculated | Total worth |

**Output Range:** a pack with tier-3 ore in every slot: 16 × 1 × 120 =
1,920. Haul worth (R9) applies F5 to every crew member's pack at launch and at
extraction. An empty container, or one holding only worth-0 items, is 0.

**Example:** a pack with 6 `ore.ochre`, 5 `ore.gild`, 2 `ore.sunstone` and 3
sticks: 60 + 175 + 240 + 0 = **475**.

**Boundaries.** Each `count(s) × worth(id(s))` product is computed in 64
bits, not only the sum (one slot of 99,900 × 100,000 ≈ 10¹⁰ already
overflows 32 bits). The sum is kept as a 64-bit integer: the theoretical maximum
(200 slots × 99,900 × 100,000) overflows 32 bits even though no MVP container
comes near it. Lifetime haul statistics built from F5 are 64-bit for the same
reason (Save & Load).

## Edge Cases

Systems-designer lens applied to the Core Rules and Formulas as written: zero,
maximum, out of range, two requests at once, a data change under a save, and
degenerate strategies. Revised after the first reviews.

**Full and partial containers**

- **If an ore piece breaks free while the miner's pack has no room** (F3 gives
  0): this system places nothing and destroys nothing; the piece stays in the
  world (ledger, R7). Mining owns what the piece does there and the "pack full"
  cue (Run HUD). If it is still in the world when the run or scene ends, Run
  Flow posts it to the left-in-the-world sink (R10).
- **If a gather or a move offers more than fits** (F3 gives `p` < `n`): `p`
  units move and `n − p` stay where they were (on the ground, in the source
  slot). The result reports `p` so Presentation can show "3 sticks left".
- **If a craft's output would only fit in a slot its own cost empties**:
  `Exchange` checks the output's room on the containers as they would be after
  the cost is taken, so the craft is accepted; if the output would not fit even
  then, neither happens and the craft is refused with `no_room`. If the target
  does not accept the output's kind (a tool into the pack), it is refused with
  `cant_go_there` and nothing is taken.
- **If `TakeCost` draws one id from several sources**: the first source in the
  order gives all it has before the next is touched (Building and Crafting
  choose the order, for example pack first, then the nearest stash). Within
  one container, units come from the last matching slot backwards, overflow
  slots first (R6). The same container listed twice, in `TakeCost` or
  `Exchange`, is Malformed.
- **If a request offers an enormous count** (up to the 32-bit maximum):
  `p` is bounded by `room`, at most 19,980,000 (F3), so nothing overflows.
- **If a `Move` names a source slot holding a different id, or an empty one**:
  refused with `not_enough`; **if its target does not accept the kind**:
  `cant_go_there`, which is checked first (R6's precedence).
- **If a `Move` names the same container as source and target**: Malformed;
  rearranging slots is not an MVP feature. The one exception is a `Move` out
  of an overflow slot into the same container's indexed slots (R6).
- **If a `TakeSlot` names an empty slot**: `not_enough`; a slot index that
  names no slot: Malformed.

**Two things at once**

- **If two requests touch the same slot in the same tick** (co-op, or a double
  click): Session & Authority runs requests one at a time in arrival order
  (its R4); each operation sees the state the previous one left. The second
  gets what remains, possibly `not_enough` or `no_room`. No unit is ever
  moved twice.
- **If a player's request names another player's pack**: refused as
  Malformed (R4, who may touch which container).
- **If a storm clears a stash while the player is on a run**: no request can
  touch a stored container during a run, and the storm is resolved at the end
  of the run (ADR-0003, Decision 6), before the haul is placed. The haul then
  goes wherever Stash puts it, never into a container already removed.
- **If the player removes a stash piece that still holds items**: refused with
  `not_empty` (ADR-0003, Decision 3; Stash R9 keeps this refusal in the MVP:
  "Empty it first"). Moving the contents out first is the player's own `Move`
  requests; an automatic move into the pack is Stash's Open Question 2. `Clear`
  is never used to relocate units.
- **If the player quits mid-run** (an abandoned run): at the next start
  Session & Authority resolves it as a death, `Clear(…, death)` on that
  player's carried containers as the first operation after load (R8).

**Data changes under a save**

- **If a patch lowers an item's `stack_max` below a count already saved**:
  Save & Load splits the stack at load (its R5, decided 2026-11-29, Game Data
  & Tuning Open Question 12): the slot keeps its new cap and the extra goes
  to the salvage container (R4), so nothing is destroyed, nothing is clamped
  silently, and no unit is posted to a sink (the extra is counted in the
  loaded rows, as other salvage is). A slot over its cap therefore never
  comes from a save; if one exists anyway (a test factory), `Add` skips it
  while its count is at or above the cap (its room counts as 0, F3), and
  `Take` and `Move` out work normally.
- **If a patch lowers a container's `slots` below a filled slot**: it depends
  on the container. *A stash* (a container piece): Save & Load R5 keeps its
  first slots and moves the stacks beyond them out (other containers, the
  pack, then salvage, which always has room), so a stash never opens with
  overflow slots. *A carried pack or tool container* (not a piece; Save & Load
  R5 does not relocate it): each filled slot beyond the last index is kept,
  in its order, as an *overflow slot* after the last index (Pack, Edge
  Cases); extra empty slots are dropped (a container with items in slots 12, 14
  and 15, slot 13 empty, lowered to 12 slots, has three overflow slots). They
  accept only `Take`, `TakeSlot`, `TakeCost`, `Clear` and `Move` out, and are
  drawn first, the last one first (R6); a `Move` from one into the same
  container's indexed slots is allowed. They are never counted as empty and
  are never topped up or filled by an `Add`. An overflow slot that empties is
  removed at once, so there are no dead slots, the indexed slots never shift
  and the save's slot order stays valid. A container with a filled overflow
  slot cannot be removed (`not_empty`). Pack and Stash show them as over
  capacity (UI Requirements).
- **If a holdable id is retired** (Game Data & Tuning, R14): its release must
  include a Save & Load migration that maps it to another id, or removes the
  units with a notice to the player; removed units go to the removed-at-load
  sink (R10).
- **If Save & Load deletes a stack at load** (an id that is retired and mapped
  to nothing, or unknown): those units are posted to the removed-at-load sink
  in the ledger's opening step (R7, R10), so the ledger still balances. **If
  it cannot place a known stack** (a removed piece's items with nowhere to
  go): nothing is destroyed; the stack goes to the salvage container (R4),
  counted in the loaded rows. Catalog validation cannot see migrations
  (they are pure functions on the save), so this is checked by Save & Load's
  migration-coverage test, not here.
- **If a patch changes an ore's `worth`**: saved statistics keep the numbers
  recorded at the time; readouts use the new value from then on.

**Zero and boundaries**

- **If a container holds only worth-0 items**: its worth is 0, so the pack does
  not glow and an extraction with only rocks and sticks records a haul of 0.
- **If a cost is paid only in valley materials**: its price in runs is 0 (F4),
  which is correct for the rebuild set (R10); the Ore pacing report prints 0.
- **If a cost needs an ore that neither the asteroid yields nor a higher tier
  of its family refines into** (a supply sum of 0, F4): the Ore pacing report
  shows the cost as unreachable and never divides by 0.
- **If a cost names the same id twice, or a count of 0**: Crafting's and
  Building's own tests refuse it (they own the costs; R13), so a malformed
  cost never reaches `TakeCost`. **If two families tie for its main family**:
  the Ore & Item Economy CI test fails the build (R13).
- **If a recipe's output id is also one of its cost ids**: the Ore & Item
  Economy CI test fails the build (R13), so an `Exchange` never takes and
  gives the same id.
- **If a recipe for the first drill of tier `k` needs an ore whose `drill_tier`
  is `k` or higher**: that drill could never be made, because its ingredients
  need it. The Ore & Item Economy CI test fails the build (R13; Acceptance
  Criteria 20). Refined ore
  counts: a recipe may need tier-2 ore that refine-down makes from tier 3 only
  if tier 2 can also be mined with a lower drill.
- **If the kind does not fit the container** (a tool offered to the pack, ore
  to a tool slot): `Add` returns 0 (never refused) and `AddAll`, `Move` or an
  `Exchange` output is refused with `cant_go_there`. Gear follows `accepts`
  the same way: the pack refuses it, a stash accepts it.
- **If an operation names a removed container** (a second `Remove`
  included): Malformed.
- **If a request tries to put something into the salvage container, or to
  pay a cost from it**: `Add` returns 0, an `AddAll`, `Move` or `Exchange`
  output is refused `cant_go_there` (it accepts no kind), and a `TakeCost` or
  `Exchange` listing it as a source is Malformed (R4, R6). A cost the player
  cannot pay while the units sit in salvage is refused `not_enough` like any
  other; moving them out first is the player's `Move` (a "N in salvage" mark
  on cost displays is for Crafting and Building to decide).

**Degenerate strategies**

- **Inflating the haul by carrying ore out and back, or passing it between
  players.** Haul worth is the crew's total pack worth at extraction minus the
  total at launch, floored at 0 (R9), so neither counts. The pack readout
  during the run still shows the pack's full worth, because that is what the
  player stands to lose.
- **Keeping valuables in the pack at home to dodge storms.** What is carried at
  home is kept by storms (ADR-0003: "what the player carries at home is
  kept"), so the pack is 16 storm-proof slots. *Accepted:* it holds one ore
  piece per slot, it all goes out at risk on the next run unless moved, and a
  roof protects far more. It stays minor only while the pack's `stack_scale` is
  1: raising it would need Storms to cover carried items (a dependency noted
  for the Pack and Storms design docs).
- **Refining to dodge pacing or coverage.** Refine-down gives
  `floor(worth(t) / worth(t − 1))` units and loses about 13% of worth per
  step (R2), so it can only turn a rich haul into cheaper ore, never the
  reverse; it never counts towards coverage (R10) or `ceiling_runs` (F4), and
  the CI test refuses a refine recipe that breaks R2's rate (R13).
- **Always taking the highest tier.** One tier-3 slot refines into 9 tier-1
  units, so the highest tier is the best piece for a slot whatever the
  player needs. *Accepted* (Player Fantasy, framing 3): this is the
  scavenger's eye paying off, and the run's trade is depth and time exposed
  against what is carried, not which piece to pick up. Refining several units
  at home is a chore risk for Crafting (one-action refining is asked of it).
- **Placing and removing a piece to launder materials.** Building's refund is
  never more than the cost (Building F4) and is a named faucet (R10), so a
  place-remove cycle can only lose units.
- **Stockpiling and never dying.** Once the home is built, ore piles up (the
  accepted MVP ceiling, R10). It is visible in the stash in the world, and is
  the expected end state of the MVP's progression, not an exploit.
- **Splitting stacks to fake room.** Not possible: operations never split a
  stack into a new slot except to fill an empty slot when the existing stacks
  are full, and there is no player split action in the MVP.

## Dependencies

### Upstream (this system depends on)

| System | Hard / soft | Interface | Design doc |
|---|---|---|---|
| Game Data & Tuning (1) | Hard | Loads every holdable definition, `limits.holdable`, `limits.ore` and `tuning.ore_and_item_economy` and checks them (its R9; cross-kind and cross-system rules are this system's CI test, its R3); hands them over as plain values (its R10); the kinds `ore`, `material`, `item` are assigned to this system by its R2 | [game-data-and-tuning.md](game-data-and-tuning.md) (approved) |
| Storms (14), Asteroid World (16), Mining (21) | Soft (report only) | `storm_rate` (Storms F5); `expected_yield` and `share_f` (Asteroid World F3); faucet events (Mining) for the pacing figures | [storms.md](storms.md), [asteroid-world.md](asteroid-world.md), [mining.md](mining.md) |
| Session & Authority (2) | Hard, Authority side only | Container operations run only inside a request it has accepted (its R4, R5); the rules themselves never depend on it (ADR-0001's assembly rule, as the systems index notes) | [session-and-authority.md](session-and-authority.md) |

Constraints from accepted ADRs:

| Source | Constraint |
|---|---|
| ADR-0001 | Container rules are Simulation code in plain C#, unit-tested without the engine; every change goes through the host |
| ADR-0002 | Items are saved by stable string id; ids are never reused; renames go through migrations |
| ADR-0003, Decision 3 | Every item is saved in exactly one place, a container or `carried`; containers are keyed by their piece's id; a container never outlives its piece; this system owns the item-container contract Building uses to refuse or remove |

Engine: none. This system is rules and data only. No engine reference module
covers it (`docs/engine-reference/unity/modules/` has no scripting or core
file), so nothing was checked against the pinned engine, and nothing here
needs an engine feature.

### Downstream (systems that depend on this one)

| System | Hard / soft | Interface | Design doc |
|---|---|---|---|
| Home Valley (5) | Soft | Rock and stick definitions its gatherables give; their stack sizes and worth for its rebuild check (its F3) | [home-valley.md](home-valley.md) |
| Pack (8) | Hard | The pack container; `Add` from the world, `TakeSlot` to the world for drops, F5 worth, at risk | [pack.md](pack.md) |
| Tools & Gear (9) | Hard | Carried tool slots (`carried.<playerId>.tools`); R1's fields on tool and gear definitions; ore `drill_tier` against drill tiers 1 and 2 | [tools-and-gear.md](tools-and-gear.md) |
| Gathering (10) | Hard | Rock and stick definitions; `Add` into the pack from the gathering faucet | [gathering.md](gathering.md) |
| Building (11) | Hard | `TakeCost` into the building sink, the removal refund faucet, `Remove`; family use (R2) and coverage (R10) for piece and repair costs; the reference home for F4 | [building.md](building.md) |
| Stash (12) | Hard | Stash containers; `Move` (unpack as a list of `Move`s, R6), `Clear`, `Remove`; removal refused while not empty | [stash.md](stash.md) |
| Crafting (13) | Hard | `Exchange`; family use and coverage for recipes; refine-down at R2's rate; the CI test's recipe rules (R13); F4 pacing bands; `min_amber_share` | [crafting.md](crafting.md) |
| Storms (14) | Soft (through Stash) | The storm sink; `storm_rate` for F4 | [storms.md](storms.md) |
| Asteroid World (16) | Hard | Ore definitions it places (ids, worth, tier, family); it supplies `expected_yield`, `share_f` and `H_ref` to F4 | [asteroid-world.md](asteroid-world.md) |
| Oxygen (19) | Hard | `item.canister.oxygen`; `Take` into the oxygen sink when used | [oxygen.md](oxygen.md) |
| Mining (21) | Hard | `toughness`, `drill_tier`; `Add(pack, ore, 1, mining faucet)` or the world | [mining.md](mining.md) |
| Run Flow (22) | Hard | `Clear` on carried containers at death; the left-in-the-world sink; crew haul worth (F5 at launch and extraction); one best haul | [run-flow.md](run-flow.md) |
| Save & Load (7) | Hard | Container contents as id and count per slot (this system's slot shape); placement at load; retired-id migrations for holdables; the removed-at-load sink; one best haul | [save-and-load.md](save-and-load.md) |
| Home HUD & Panels (15) | Hard | Contents, worth, refusal reasons, display data | [home-hud-and-panels.md](home-hud-and-panels.md) |
| Run HUD (24) | Soft | Contents, worth, refusal reasons, display data | [run-hud.md](run-hud.md) |
| Market & Trading (35, Full Vision) | Soft | Worth as a price base; the sale sink and chit faucet (later tiers) | [market-and-trading.md](market-and-trading.md) |

**Bidirectional check (revision 4).** Every downstream doc above is written
and names this system (Pack, Tools & Gear, Gathering, Building, Stash,
Crafting, Mining, Storms, Oxygen, Run Flow, Save & Load, Asteroid World,
the two HUDs and Market & Trading). The systems index (Depends On re-derived 2026-11-30)
lists Ore & Item Economy wherever a doc's upstream row for it is Hard, and
row 4 lists Game Data & Tuning and Session & Authority (Open Questions 4,
answered). Game Data & Tuning
lists this system as a hard dependent and Session & Authority lists the
owning systems' `Try…` methods, which call these operations; both match. The
contract mismatches found in the third review were fixed in their docs (Open
Questions 21, closed). Left for others after the fourth review: Crafting's
better drill prices above its band at basic-drill yields (F4); Stash R11
still asks whether salvage is a container (R4 answers yes); Save & Load R5
should say load splits a salvaged stack by `stack_max`.

## Tuning Knobs

### This system's tuning set: `tuning.ore_and_item_economy`

These values are read only by the Ore pacing report (F4, R13); nothing at
run time reads them, so a change takes effect at the next start-up. Whether
such CI-only keys belong in the runtime catalog is Open Questions 13.

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high |
|---|---|---|---|---|---|---|---|---|---|
| `pacing_haul_worth` | int | 622 | 100 | 5,000 | 1 | `credits` | `restart` | Every cost looks expensive in runs; owners under-price | Every cost looks cheap; the MVP ceiling arrives early |
| `pacing_ceiling_runs_min` | float | 15 | 1 | 200 | 1 | `level` | `restart` | The report never flags a progression that is too short | Every honest progression is flagged short |
| `pacing_ceiling_runs_max` | float | 30 | 1 | 200 | 1 | `level` | `restart` | Every honest progression is flagged long | The report never flags a grind |
| `pacing_success_rate` | float | 0.7 | 0.1 | 1 | 0.05 | `share` | `restart` | Every cost looks expensive; deaths over-counted | Deaths ignored; costs look cheap |
| `band_canister_max_runs` | float | 0.15 | 0.01 | 1 | 0.01 | `level` | `restart` | Canisters flagged even when trivial | Canisters tax every run without a flag |
| `band_drill_loss_min_runs` | float | 0.5 | 0.05 | 5 | 0.05 | `level` | `restart` | A lost drill can be nearly free without a flag | Honest drill costs flagged cheap |
| `band_drill_loss_max_runs` | float | 1.0 | 0.05 | 5 | 0.05 | `level` | `restart` | Honest drill costs flagged dear | A lost drill can cost several runs without a flag |
| `band_repair_max_runs` | float | 0.25 | 0.01 | 2 | 0.01 | `level` | `restart` | Repairs flagged even when trivial | Repair becomes a chore without a flag |
| `band_one_off_min_runs` | float | 0.5 | 0.05 | 10 | 0.05 | `level` | `restart` | Trivial structures never flagged | Honest cheap structures flagged (per structure, not per piece, F4) |
| `band_one_off_max_runs` | float | 3 | 0.05 | 10 | 0.05 | `level` | `restart` | Honest structures flagged dear | A grind of a structure goes unflagged |

Constraints: `pacing_ceiling_runs_min ≤ pacing_ceiling_runs_max`,
`band_drill_loss_min_runs ≤ band_drill_loss_max_runs`,
`band_one_off_min_runs ≤ band_one_off_max_runs`. Owner: Ore & Item Economy.
Rationale: `pacing_haul_worth` is Asteroid World's `H_ref` (622, its F3), an
estimate from the layout, not yet measured in play (F4); it replaces the
retest's pack of 590, valued at the prototype's old worths. The success rate is
a guess; the bands come from F4's table. Every runs-valued key (the six bands
and the two ceiling keys) is measured in *average runs* and uses Game Data &
Tuning's `level` unit (float, min ≥ 0), whose rationale names the scale:
"average runs". `multiplier` would be wrong, since 1 is not "no change" for a
band; a `runs` unit may be requested from Game Data & Tuning later (Open
Questions 14). The ceiling band is a first guess at 2.5 to 7.5 hours of MVP
progression (15 to 30 runs of 10 to 15 minutes). **All are provisional**
until real runs record haul worths. `pacing_haul_worth` should follow the
typical haul once Run Flow logs it: if the median successful haul moves, F4's
prices move with it.

### Knobs on definitions (Game Data & Tuning, R1: one thing's numbers live on it)

| Field | On | MVP values | Safe range | Too low | Too high | Interacts with |
|---|---|---|---|---|---|---|
| `worth` | each ore | 10 / 35 / 120 per tier (F1) | 1 to 100,000 for ore (`limits.holdable` allows 0 to 100,000 for every holdable; ore's floor of 1 is the Ore & Item Economy CI test, R13) | Deep seams stop paying for their risk; "one more seam" loses its pull | A single seam outweighs the pack; tier-1 ore is kept only because recipes need it | Worth per slot (F1); `pacing_haul_worth` (F4); refine-down rates (R2) |
| `toughness` | each ore | 2.0 / 3.5 / 6.0 s per tier at drill power 1 | 0.5 to 20 s (`limits.ore`) | Drilling is no bet: little noise and time per piece | Seams feel like a chore; hunters arrive before a pack fills | Worth (F1); Mining's drill power; Perception's noise per second of drilling |
| `drill_tier` | each ore | 1 / 1 / 2 per tier | 1 to 3 (`limits.ore`) | Top tier needs no better drill; the drill recipe loses its point | A tier that no MVP drill can mine | Tools & Gear's drill tiers; Acceptance Criteria 20 |
| `stack_max` | every holdable | ore 1, rock and stick 20, canister 2, tools 1 | 1 to 999 (`limits.holdable`); ore exactly 1 (CI test, R13) | Rock and stick fill the pack before a wall is affordable | Ore stacks in the pack and the 16-slot tension is gone | Every container's `stack_scale` (F2) |
| `worth` | valley materials, items, tools | 0 | 0 in the MVP (CI test, R13; `limits.holdable` itself allows up to 100,000) | — | Rocks count as haul | Haul statistics (the pack glow counts ore slots, Pack F3, so worth does not move it) |

### Knobs owned elsewhere (pointed to, not duplicated)

| Value | Owner | Starting value | Effect here |
|---|---|---|---|
| Pack `slots` (`pack_slots`) and `stack_scale` | Pack (`tuning.pack`) | 16, 1 | The run's main scarcity |
| Stash `slots` and `stack_scale` | Stash (`tuning.stash`) | 24, 10 | How often the player builds another stash |
| Carried tool `slots` | Tools & Gear (`tuning.tools_and_gear`) | 3 | Matches keys 1 to 3 (Input) |
| How many canisters may be taken on a run (`canister_carry`) | Oxygen (`tuning.oxygen`) | 2 | Separate from the canister's `stack_max` |
| Every piece, repair and recipe cost | Building, Crafting | — | Priced against F4's bands; must satisfy R2 and R10
| `min_amber_share` | Crafting (`tuning.crafting`) | 0.2 | The least family share R10's coverage rule accepts (a fifth) |
| `expected_yield`, `share_f`, `H_ref` | Asteroid World (its F3) | as F4 | F4's yield price and surplus; `pacing_haul_worth` follows `H_ref` |
| `storm_rate` | Storms (its F5) | 0.33 | F4's surplus |

## Visual/Audio Requirements

Optional for the Economy category, written because the ores are the most
watched objects in the game. Art-director lens applied with art bible
Sections 1 to 4.

**Visual: the ores.**

- **Family by hue, tier by saturation** (art bible, Section 4, "Semantic
  usage": "Hue names the family, saturation names the tier"), using the six
  colours in R2's table exactly. Violet, pink and red stay out of the ore arc,
  so no ore can read as a threat.
- **Tier backups that survive colour blindness** (art bible, "Colourblind
  risks and backups": "Facet count and cluster size rise with tier; brighter
  glint"). Every tier is told apart by facet count and cluster size as well as
  saturation (Acceptance Criteria 32).
- **Ore is a surface, not a light** (art bible: ore "never lights the rock
  around it"; in the deep zone "a seam is found by its glint in the player's
  lamp"). Ore is faceted, glossy, set in cracks in matte rock.
- **Ore never moves when idle** (retest note, `prototypes/star-haul/REPORT.md`:
  the designer disliked the ore moving on its own). It shakes and cracks only
  under the drill (Mining owns that feedback).
- **Valley materials are matte and neutral** (art bible: wood at or below 25%
  saturation), never faceted, so a rock or stick can never be mistaken for
  ore.
- **Ore at home becomes trim** on pieces built from it (art bible, "Built-piece
  trim": the ore's hue as matte trim at or below 35% saturation, no more than a
  fifth of a piece's face). Building owns the pieces; this system's family
  rule (R2) is why amber trim marks structural pieces and teal trim marks
  workbenches and tool racks.
- **Icons** for each holdable share the same code: family hue, tier by
  saturation and a facet-count mark, so the pack and stash panels read the
  same way as the world.

**Audio.**

- An ore piece entering the pack has a short pickup cue whose pitch rises
  with **the piece's tier**, so a tier-3 piece is heard as well as seen. This
  per-piece cue is owned here. Pack's worth band drives a separate
  pack-fullness layer, never the pickup pitch (a note for Pack and Audio;
  Pack's owner aligns pack.md). A refused pickup (`no_room`) has its own soft,
  distinct sound (Pack and Run HUD own the refusal cue; this system supplies
  the tier and the reason).
- No sound for worth-0 materials beyond a plain pickup.
- Audio direction belongs to the Audio system (26, Vertical Slice); these are
  requirements on it.

> 📌 **Asset Spec**: Visual/Audio requirements are defined. After the art bible
> is approved, run `/asset-spec system:ore-and-item-economy` to produce
> per-asset visual descriptions, dimensions, and generation prompts from this
> section.

## Game Feel

Optional for this category; written because two moments depend on it.

- **The read.** A seam's tier must be readable at the distance the player
  decides to approach it: from 10 m in mid-zone light and in the helmet lamp's
  reach in the deep zone. The target is under a second from seeing the seam to
  knowing its tier, without a tooltip. Verified by playtest question, not
  automation: "Did you know which seams were worth more before you drilled
  them?"
- **The full pack.** A refused pickup must be felt at once (sound and the Run
  HUD's cue on the same frame as the refusal) and never mistaken for a missed
  drill. The piece that did not fit stays visibly in the world, so the choice
  to come back for it, or to drop something, is the player's.
- **The unpack.** Moving the haul into the stash should feel like counting
  coins: each stack lands with its own small sound whose pitch rises with
  tier, in slot order (slot order is stable, R6, so the sequence is the same
  every time). This is Stash's and Audio's to deliver.

## UI Requirements

This system has no screen of its own; it defines what the screens show.

- **Item names, descriptions and icons** come from display data by id (Game
  Data & Tuning, R7). Every holdable has all three before a release build.
- **Counts** are shown as whole numbers; a stack at its cap shows that it is
  full. Overflow slots (Edge Cases) are shown as over capacity, with a clear
  mark that nothing more can be added.
- **At risk** (R9) is shown beside the pack's worth during a run: the pack's
  worth plus the replacement worth of carried tools and canisters, labelled
  as what a death would cost, never as haul. A carried tool whose
  replacement worth is 0 (made only of valley materials) is listed as "re-make
  at home", not as free. At risk stays on screen all run (Pack, Run HUD;
  Open Questions 16, decided 2026-11-29).
- **The stash pile is visible in the world** (R10): a stash shows how full it
  is, and with what family, without opening its panel (Stash and Building
  decide how).
- **Worth** is labelled "worth", shown in amber (art bible UI palette: "Amber
  only for haul and pack value"), never with a currency sign or the word
  "credits" (R9; Acceptance Criteria 33).
- **Refusal reasons** owned here (`no_room`, `not_enough`, `not_empty`,
  `cant_go_there`, R6) have short player-facing display names (No room, Not
  enough [item], Not empty, Can't go there) with the item's display name
  filled in, and are localisable. The display strings belong to UI; code and
  tests use only the ids.
- **Costs** (pieces, repairs, recipes) are shown as icon and count pairs, with
  what the player has beside what is needed, and the missing ones marked by
  shape as well as colour (accessibility floor: nothing by colour alone).

> 📌 **UX Flag — Ore & Item Economy**: This system has UI requirements. In
> Pre-Production, run `/ux-design` to create a UX spec for each screen or HUD
> element this system contributes to (the pack panel, stash panel, cost
> display, pack worth readout) **before** writing epics. Stories that reference
> UI should cite `design/ux/[screen].md`, not the GDD directly.

## Cross-References

| This document | References | What | Where |
|---|---|---|---|
| R1, R2, R3, R13, Tuning Knobs | Game Data & Tuning | Kinds, id rules, R1 (numbers on definitions; field-limits records `limits.holdable`, owned here, and `limits.ore`), R2 shared holdable fields and the `limits` kind, R3 (rules across sets or systems are owner CI tests; the runtime catalog only passes or fails), R5 units (`credits`, `count`, `level`, `s`, `share`), R7 display data, R9 checks 4, 6, 8 and 9, R14 retired ids | [game-data-and-tuning.md](game-data-and-tuning.md) |
| R6, R10, Interactions | Pack | R5 drop of a chosen slot (`TakeSlot`); Open Question 1, a home discard (Open Questions 15) | [pack.md](pack.md) |
| R7, R10, Interactions | Save & Load | Slot format owned here, file format there; removal at load; 64-bit statistics | [save-and-load.md](save-and-load.md) |
| R10, Interactions | Home Valley | Gatherables; F3 rebuild check | [home-valley.md](home-valley.md) |
| R6, Edge Cases | Session & Authority | R4 request handling, R5 session check and its refusal list | [session-and-authority.md](session-and-authority.md) |
| R4 | Input | Tool keys 1 to 3, which set the carried tool slots | [input.md](input.md) |
| R2, Visual/Audio | Art bible | Ore colour table, trim rule, colourblind backups | [art-bible.md](../art/art-bible.md) Section 4 |
| R3, F1, F4 | Browser prototype | Toughness and worth curves; retest pack worth 590 | `prototypes/star-haul/config.js`, `prototypes/star-haul/REPORT.md` |
| R8, Interactions | ADR-0003 | Decision 3 (containers, `carried`, the contract's owner), Decision 6 (storm resolution) | [adr-0003](../../docs/architecture/adr-0003-home-and-storm-persistence.md) |
| R5, Edge Cases | ADR-0002 | Stable ids, migrations, best-haul statistics | [adr-0002](../../docs/architecture/adr-0002-persistence.md) |
| R10 | Game concept | Recovery from failure (rebuild guarantee; the valley never runs out), anti-pillars | [game-concept.md](game-concept.md) |

## Acceptance Criteria

QA lens applied to Sections C, D and E as revised: one criterion or more per
core rule and per formula, boundary values for every formula, cross-system
criteria, and a story type for each. **Logic** criteria are EditMode unit
tests on the Simulation, on the Ore & Item Economy CI test's rules or on the
Ore pacing report's code (R13; no engine,
no files: ADR-0001), built from factory functions and a minimal cost schema
owned by this document (a list of `{id, count}` with a `recurrence` tag), not
from the shipped catalog or from Building and Crafting's undesigned recipes;
**Config** criteria read the shipped catalog (advisory, a smoke check);
**Integration** needs two systems or the save; **Visual/UI** needs a retained
screenshot in `production/qa/evidence/`. **[B]** marks criteria that need ore
*in play* and cannot run before Milestone B (R12); fixture-based Logic tests
are not [B]. Refusals are asserted by reason-code id (R6), never by display
string. Where a criterion writes an operation without its container or its
source or destination (for example `Add(material.stick, 20)`), they are the
container the GIVEN names and the world or a test sink (R6's full
signatures).

**Holdables and data (R1 to R3, R11)**

1. *(Logic)* **GIVEN** a stash container and the known piece id
   `piece.wall.stick`, **WHEN** `AddAll(piece.wall.stick, 1)` is called,
   **THEN** it is refused with `cant_go_there` and the container is
   unchanged; `Add` with the same arguments returns 0 and is not refused.
2. *(Logic)* **GIVEN** holdable definitions checked by the catalog against
   `limits.holdable` and `limits.ore` (Game Data & Tuning R9, check 8), one per
   case: `stack_max` 0 or 1,000; `worth` −1 or 100,001; `tier` −1 or 4;
   `toughness` 0.4 or 21; `drill_tier` 0 or 4, **THEN** each fails naming the
   id and the field; `stack_max` 1 and 999, `worth` 0 and 100,000, `tier` 0
   and 3, `toughness` 0.5 and 20 and `drill_tier` 1 and 3 pass. **GIVEN**
   definitions that pass the catalog, run through the Ore & Item Economy CI
   test's per-kind rules (R1, R13), one per case: an ore with `worth` 0,
   `tier` 0, `stack_max` 2 or family `none`; a material with `worth` 5, `tier`
   1 or family `amber`; a tool with `tier` 1, **THEN** each fails naming the
   id, the kind and the field; an ore with `worth` 1, an ore with `worth`
   100,000, ores with `tier` 1 and `tier` 3 (each `stack_max` 1, family
   `amber`), and a material with `tier` 0, `worth` 0 and family `none` pass;
   a tool with `stack_max` 2 fails. **GIVEN** the tier gate at Tier 2b, a
   `good` with family `amber`, `tier` 2 and `worth` 35 passes and a good with
   family `none` fails (each good `stack_max` 1); the same good in an
   MVP-gated catalog fails. **GIVEN**
   the tier gate at Full Vision, an item with `worth` 4 passes; at the MVP gate
   it fails.
3. *(Config)* **GIVEN** the shipped catalog, **WHEN** it is loaded, **THEN** it
   holds exactly the six ores of R2 with the family, tier, worth, toughness and
   drill tier in R2's table, and the three items of R11 with their
   `stack_max` and worth 0.
4. *(Logic)* **GIVEN** a canister with `stack_max` 2 and Oxygen's
   `canister_carry` 3, **WHEN** the Ore pacing report runs, **THEN** its
   entries hold one canister entry with both values (2 and 3) and the build
   is not failed; **GIVEN** `canister_carry` 2 (equal), **THEN** it holds no
   canister entry. (Entries are asserted as values, never as printed text.)

**Containers and operations (R4, R6, F2, F3)**

5. *(Logic)* **GIVEN** a container with scale 1 and one with scale 10, **WHEN**
   the cap is asked for an ore (`stack_max` 1) and for `material.stick`
   (`stack_max` 20), **THEN** the caps are 1 and 10 for the ore and 20 and 200
   for the stick; **GIVEN** `stack_max` 999 and scale 100, **THEN** 99,900.
6. *(Logic)* **GIVEN** a 16-slot pack (scale 1) with 3 sticks in slot 0 and the
   other 15 slots each holding one ore, **WHEN** `Add(material.stick, 20)` is
   called, **THEN** it returns 17, slot 0 holds 20, and the caller still holds
   3 sticks; **WHEN** `Add(test item, 2,147,483,647)` is called for a factory
   test item of `stack_max` 999 on an empty 200-slot container of scale 100,
   **THEN** it returns 19,980,000 (999 × 100 × 200).
7. *(Logic)* **GIVEN** a 4-slot container (scale 1) whose only filled slot is
   slot 2, holding 5 sticks, **WHEN** `Add(material.stick, 30)` is called,
   **THEN** slot 2 is topped up to 20 first, then slot 0 receives 15, and slots
   1 and 3 stay empty.
8. *(Logic)* **GIVEN** a full container, **WHEN** `AddAll(id, 1)` is called,
   **THEN** it is refused with `no_room` and every slot is unchanged.
9. *(Logic)* **GIVEN** a container with 4 rocks in slot 0 and 4 in slot 2,
   **WHEN** `Take(material.rock, 6)` is called, **THEN** slot 2 becomes empty,
   slot 0 holds 2 and 6 rocks are returned; **WHEN** `Take(material.rock, 3)` is
   then called, **THEN** it is refused with `not_enough` naming
   `material.rock` and slot 0 still holds 2.
10. *(Logic)* **GIVEN** a pack slot with 5 sticks and a stash with room for
    only 2 more sticks, **WHEN** `Move(pack, slot, stash, stick, 5)` is called,
    **THEN** it returns 2 and the pack slot holds 3; **GIVEN** a pack slot with
    5 sticks and a target with room for 20, **WHEN** `n` is 9, **THEN** it
    returns 5 and the source slot becomes empty.
11. *(Logic)* **GIVEN** one fixture per case: a `Move` from an empty slot; from
    a slot holding a different id; into a full target; into a target that does
    not accept the kind; from an empty slot into a target that does not accept
    the kind; with the same container as source and target, **THEN** the
    refusals are `not_enough`, `not_enough`, `no_room`, `cant_go_there`,
    `cant_go_there` (precedence) and `malformed`, and both containers are
    unchanged each time.
12. *(Logic)* **GIVEN** a pack with 3 `ore.gild` and a stash with 5, and a cost
    of 6 `ore.gild` and 1 `ore.verdite` with neither container holding verdite,
    **WHEN** `TakeCost(cost, [pack, stash])` is called, **THEN** it is refused
    with `not_enough` naming `ore.verdite` and both containers are unchanged;
    with one verdite added to the stash, the same call takes all 3 from the
    pack, 3 from the stash and the verdite; **GIVEN** `[pack, pack]` as
    sources, **THEN** `malformed`.
13. *(Logic)* **GIVEN** a 24-slot stash (scale 10) whose slots 0 to 22 are
    each full of ore and whose slot 23 holds 4 `material.stick`, and a recipe
    costing 4 `material.stick` from `[stash]` and producing 1 `tool.hammer`
    into the stash, **WHEN** `Exchange` runs, **THEN** it is accepted and slot
    23 holds the hammer; **GIVEN** the same stash and a recipe producing 11 of
    a factory test tool of `stack_max` 1 (cap 10 in the stash, so two slots),
    **THEN** it is refused with `no_room` and nothing is taken; **GIVEN** the
    hammer recipe with a pack as target (the pack does not accept tools),
    **THEN** it is refused with `cant_go_there` and nothing is taken.
14. *(Logic)* **GIVEN** a stash holding items, **WHEN** `Remove` is called,
    **THEN** it is refused with `not_empty`; **WHEN** `Clear(stash, storm)`
    and then `Remove` are called, **THEN** `Clear` returns exactly the units
    that were there, the ledger records them as consumed by the storm sink, the
    container no longer exists, and any later operation naming it (a second
    `Remove` included) is `malformed`.
15. *(Logic)* **GIVEN** a tool and an ore, **WHEN** `AddAll`, `Add` and `Move`
    offer the tool to the pack and the ore to a carried tool slot, **THEN**
    `AddAll` and `Move` are refused with `cant_go_there` and `Add` returns
    0.
16. *(Logic)* **GIVEN** two players' packs, **WHEN** player A's request names
    player B's pack in a `TakeCost` or `Move`, **THEN** it is `malformed` and
    nothing changes. *(R4)*

**Conservation and interchangeability (R5, R7)**

17. *(Logic)* **GIVEN** a pack, two stashes, a world stub and a fixed,
    committed list of 1,000 operations covering every operation in R6
    (generated once and stored as a test fixture), whose starting contents are
    posted to the ledger from a test faucet at step 0, **WHEN** they are run
    in order, **THEN** after every operation, for each id, the units in the
    containers plus the ledger's world and sink totals equal the ledger's
    faucet total, and every slot not named by the operation's stated effect
    is byte-identical to its state before the operation.
18. *(Logic)* **GIVEN** any container, **WHEN** its contents are read for
    saving, **THEN** each slot is either empty or exactly an id and a count;
    no other per-item field exists.

**Worth and pacing (R9, R10, F1, F4, F5)**

19. *(Logic)* **GIVEN** a test catalog where a tier-2 ore's worth per second
    at its weakest capable drill is lower than its tier-1 ore's, **WHEN** the
    Ore pacing report runs, **THEN** its entries hold that ore's id under
    the worth-per-second check, the build is not failed, and the catalog
    still becomes Ready (a report, not a refusal).
    (The shipped catalog's values moved to criterion 36.)
20. *(Logic)* **GIVEN** a test
    recipe whose output is the first drill of tier 2 and whose inputs include
    an ore with `drill_tier` 2, **WHEN** the Ore & Item Economy CI test runs,
    **THEN** it fails naming the recipe and the ore; the same recipe with only
    `drill_tier` 1 ore passes.
21. *(Logic)* **GIVEN** `min_amber_share` 0.2 injected and cost sets built
    from the minimal cost schema, **WHEN**
    the Ore & Item Economy CI test's coverage and main-family rules run (R10,
    R13): a passing set (a `per_death` cost of 6 `ore.seaglass`, 3
    `ore.verdite` and 2 `ore.gild`, amber 70 of 235 = 29.8%; one `one_off`
    cost mainly amber; one `one_off` cost mainly teal) passes. Changed one
    case at a time: amber's only recurring share at exactly a fifth (a
    `per_run` cost of 8 `ore.seaglass` and 2 `ore.ochre`, 20 of 100 = 20%)
    passes, and just below (2 `ore.gild`, 2 `ore.tidestone`, 1 `ore.verdite`
    and 2 `ore.seaglass`, 70 of 365 = 19.2%) fails naming amber; teal's only
    recurring share at exactly a fifth (a `per_run` cost of 8 `ore.ochre` and 2
    `ore.seaglass`, 20 of 100) passes, and just below (2 `ore.verdite`, 2
    `ore.sunstone`, 1 `ore.gild` and 2 `ore.ochre`, 70 of 365) fails naming
    teal; amber's only recurring use a `per_storm` repair fails; amber's only
    recurring use a refine-down recipe (1 `ore.sunstone` → 3 `ore.gild`,
    tagged `per_run`) fails, because refining never counts; no first build
    mainly amber (no `one_off` cost and no recipe first craft) fails naming
    amber (the first-build half), though the recurring half passes; teal whose
    only first build is the first craft of a `per_death` recipe mainly teal,
    with no teal `one_off` cost, passes; teal whose only first build is a
    refine-down recipe fails; a cost with a missing or an unknown `recurrence` fails naming
    the cost; a cost of 2 `ore.ochre` and 2 `ore.seaglass` (20 and 20, a tie)
    fails; a cost of 10 `ore.ochre` and 1 `ore.tidestone` (100 amber, 120
    teal) has main family teal. **GIVEN** the Milestone A catalog with no ore
    faucet, **THEN** the coverage rule is skipped.
22. *(Logic)* **GIVEN** a `per_death` cost of 6 `ore.seaglass`, 3
    `ore.verdite` and 2 `ore.gild` (a set that passes coverage, criterion 21),
    `pacing_haul_worth` 600 and `pacing_success_rate` 0.7, and no
    `expected_yield` recorded, **WHEN** the Ore pacing report runs, **THEN** it
    entries hold a worth price of 0.560 runs (± 0.001), the yield price with status
    `not_computed` naming the six ore ids, the cost's worth share per family
    and tier (teal 165, amber 70), and `ceiling_runs` with status
    `not_computed` (no reference home); a cost of rock and stick only shows 0.
    **GIVEN** fixture (`better`) yields ochre 1.53, gild 3.39, sunstone 0.70,
    seaglass 1.47, verdite 3.42 and tidestone 0.70, **THEN** the derived
    `basic` yields are gild 4.09, verdite 4.12 and both tier 3 at 0, and the
    `per_death` cost is priced with yield set `basic`: yield price 1.085 (±
    0.001; teal 15 / 13.83), price 1.085, status `computed`, flagged outside
    `band_drill_loss_max_runs`; the same cost tagged `per_run` is priced with
    yield set `better` at 0.832 (± 0.001; teal 15 / 18.03); **GIVEN** verdite
    and tidestone yields of 0, **THEN** the cost is `unreachable` (teal `S_2`
    = 0 in both sets) and no division happens. **GIVEN**
    `share_amber` 0.5, `H_attempt` 420, a `per_run` cost holding 10 amber
    worth (`uses` 1), the `per_death` cost above (amber 70), a reference
    repair holding 35 amber worth and `storm_rate` 0.1, **THEN**
    `surplus_amber` is 175.5 (± 0.01). **GIVEN** a fixture reference home of
    four pieces each costing 3 `ore.ochre` and 1 `ore.gild`, a test recipe
    with the cost above and output 1 test drill as the only recipe whose
    output is not an ore, a refine-down recipe and the fixture yields above,
    **THEN** `ceiling_runs` prices their summed cost once (12 ochre, 6 gild, 6
    seaglass, 3 verdite) at `basic` yields, leaves the refine recipe out and
    is 2.174 (± 0.001; amber `N_1` 30 / 13.80), status `computed`. Statuses
    are asserted as values, never as display text. (The set constraint
    `pacing_ceiling_runs_min ≤ pacing_ceiling_runs_max` is Game Data & Tuning's
    check 9b, tested there.)
23. *(Logic)* **GIVEN** a pack with 6 `ore.ochre`, 5 `ore.gild`, 2
    `ore.sunstone` and 3 sticks, **WHEN** its worth is asked, **THEN** it is
    475; an empty container is 0; a test container of 200 slots, each holding
    99,900 units of a factory item of worth 100,000 (built by a factory that
    skips catalog checks), returns 1,998,000,000,000 with no overflow.
24. *(Logic)* **GIVEN** a pack worth 300 and a carried better drill whose
    recipe inputs are worth 235, **WHEN** at risk is asked, **THEN** it is 535;
    the pack's worth is still 300 and its glow input (the ore-slot count,
    Pack F3) is unchanged. *(R9)*
25. *(Logic)* **GIVEN** `HaulWorth(launch_totals, extract_totals)` with player
    A launching with 240 and extracting with 0 after handing the ore to player
    B, who launched with 0 and extracted with 700, **THEN** the crew haul is
    460; launching with 240 and extracting with 200 in total records 0. *(R9)*

**Cross-system (R8, edge cases)**

26. *(Logic)* **GIVEN** player A's and player B's carried containers and a
    stash, **WHEN** `Clear(…, death)` runs for player A's death, **THEN** A's
    pack and tool slots are empty, B's are unchanged, the stash is unchanged,
    and the ledger records A's units as consumed by the death sink. *(R8)*
27. *(Logic)* **GIVEN** a 3-slot stash built by a test factory, slot 2
    holding 15 sticks with a stash cap of 10 (a patched-down `stack_max`), and
    slots 0 and 1 empty, **WHEN** `Add(stash, material.stick, 25, world)` is
    called, **THEN** it returns 20 (the over-cap slot adds 0, slots 0 and 1
    take 10 each) and slot 2 still holds 15; **WHEN** `Take(stash,
    material.stick, 6, sink)` is then called, **THEN** slot 2 (the last
    matching slot) holds 9 and slots 0 and 1 still hold 10.
28. *(Logic)* **GIVEN** a container built with items in slots 12 to 15 and its
    `slots` lowered to 12, **WHEN** `Add` is called for the same ids, **THEN**
    nothing enters slots 12 to 15 and they do not count as empty; **WHEN** the
    items are moved out, **THEN** no item is lost, each overflow slot is
    removed as soon as it empties, and slots 0 to 11 keep their indices.
29. *(Integration)* **GIVEN** two requests in the same tick, in this arrival
    order, that each move the only 3 sticks from the same stash slot into the
    pack, **WHEN** the tick runs, **THEN** the first moves 3, the second is
    refused with `not_enough` naming `material.stick`, and the total number of
    sticks is unchanged.
30. *(Logic)* **GIVEN** a test catalog holding the Milestone A gatherables
    and recipes (the only data-driven faucets before runs: R10's Gathering and
    Crafting rows), **THEN** no gatherable gives an `ore.*` id, every recipe
    whose output is an ore takes ore as its input (so no ore enters without
    ore), and the six ore definitions are present.
31. *(Integration)* **GIVEN** a run
    in progress with ore and a canister in the pack, a drill in a carried tool
    slot and items in a stash at home, **WHEN** the player dies and the save is
    reloaded, **THEN** every carried container is empty and the stash holds
    exactly what it held at launch. **[B]**

**What the player sees**

32. *(Visual, provisional on Asteroid World's zones and the helmet lamp)*
    **GIVEN** the six ores placed side by side in the mid zone's light and
    again in the helmet lamp in the deep zone, **WHEN** screenshots are taken,
    **THEN** an unhinted viewer (the art lead) names the family of each and
    orders each family's three ores correctly by tier in both shots (all six
    right); a greyscale copy still
    shows the tier order by facet count and cluster size. Retained in
    `production/qa/evidence/`; art lead sign-off. **[B]**
33. *(UI, provisional on the Run HUD and haul summary UX specs)* **GIVEN** the
    pack readout during a run and the haul summary at extraction, **WHEN**
    screenshots are taken, **THEN** the value is labelled worth, with no
    currency sign and no word "credits" (MVP; Full Vision's "chits" is Market
    & Trading's), and the at-risk readout carries the Run HUD spec's at-risk
    label (what a death would cost, never haul); screenshots at run start,
    mid-run and just before extraction each show the at-risk readout (R9:
    on screen all run). **[B]**

**Performance**

34. *(Logic, blocking)* **GIVEN** a 200-slot container and a ledger
    preallocated for at least 22,000 rows (two per call for 11,000 calls),
    **WHEN** a fixed, committed sequence of 10,000 mixed `Add`, `Take` and
    `Move` calls (stored as a test fixture, as in criterion 17), refused ones
    included, runs after a warm-up of 1,000 calls, **THEN** they allocate no
    managed memory (a refusal allocates no object), asserted with the Unity
    Test Framework's `Assert.That(() => …, Is.Not.AllocatingGCMemory())` in
    an EditMode test.
35. *(Performance, advisory; outside the CI gate)* **GIVEN** the same benchmark, **THEN** it finishes in
    under 10 ms in total on the reference machine (ADR-0007); advisory, because timings vary
    by machine.

**Added in revision 2**

36. *(Config)* **GIVEN** the shipped catalog, **WHEN** the Ore pacing
    report runs, **THEN** it shows 5, 10 and 40 worth per second for tiers 1,
    2 and 3 in both families (tier 3 at the better drill's power 2).
37. *(Logic)* **GIVEN** test recipes run through the Ore & Item Economy CI
    test's refine-down rule (R2, R13), **THEN** 1 `ore.sunstone` → 3
    `ore.gild` (120 in, 105 out) and 1 `ore.gild` → 3 `ore.ochre` (35 in, 30
    out) pass; 1 `ore.sunstone` → 4 `ore.gild` (worth rises to 140), 1
    `ore.sunstone` → 2 `ore.gild` (below R2's rate), 1 `ore.sunstone` → 9
    `ore.ochre` (two tiers down) and 1 `ore.gild` → 3 `ore.seaglass` (across
    families) each fail naming the recipe. **GIVEN** the Tier 2b gate, rule 5b
    and fixture goods `good.alloy` (amber, tier 2, worth 35) and
    `good.core.sun` (amber, tier 3, worth 120), each `stack_max` 1, 1 `good.alloy` → 3 `ore.ochre` and 1 `good.core.sun` → 3 `ore.gild`
    pass; 1 `good.alloy` → 3 `ore.seaglass` (across families) and 1
    `good.core.sun` → 9 `ore.ochre` (two tiers down) fail.
38. *(Logic)* **GIVEN** a 16-slot pack with 4 sticks in slot 3, **WHEN**
    `TakeSlot(pack, 3)` is called, **THEN** it returns 4 sticks, slot 3 is
    empty and the ledger holds one row of 4 sticks out of the pack; **WHEN**
    it is called again on slot 3, **THEN** `not_enough` and nothing changes;
    **WHEN** it names slot 16 or −1 on that pack (no overflow slots), **THEN**
    `malformed`.
39. *(Logic)* **GIVEN** one call per case: an unknown id; a count of 0; a
    count of −1; a removed container (including a second `Remove`); another
    player's pack; a slot index past the last slot; an `Exchange` whose
    sources list the same stash twice, **THEN** each is `malformed` and no
    container or ledger row changes.
40. *(Logic)* **GIVEN** a container of 12 indexed slots, slot 5 holding 3
    sticks, and two overflow slots holding 4 and 2 sticks (cap 20), **WHEN**
    `Add(material.stick, 30)` is called, **THEN** slot 5 is topped up to 20
    and slot 0 (the first empty indexed slot) receives 13, and neither
    overflow slot changes; **WHEN**
    `Take(material.stick, 3)` is called on the starting container, **THEN** it
    draws the last overflow slot first (2, which is removed at once), then 1
    from the other, leaving one overflow slot of 3; `Take(material.stick, 9)`
    counts all 9 and succeeds, while 10 is `not_enough`; on the starting
    container, `TakeCost` of 3 sticks leaves the same one overflow slot of 3
    and slot 5 untouched; `Move` from an overflow slot into the same
    container's indexed slots is accepted; `Remove` on a container whose only
    filled slot is an overflow slot is `not_empty`.
41. *(Logic)* **GIVEN** a carried pack built with items in slots 12, 14 and
    15, slot 13 empty, and its `slots` lowered to 12 (a carried container,
    which Save & Load does not relocate), **THEN** it has exactly three
    overflow slots holding the former slots 12, 14 and 15 in that order, and
    no empty overflow slot.
42. *(Logic)* **GIVEN** a world stack of 5 sticks and a pack with room for 3,
    **WHEN** it is picked up, **THEN** 3 enter the pack and leave the world in
    one step, the world stack keeps 2, and no faucet row is posted; **GIVEN**
    a gather offering 5 sticks with room for 3, **THEN** the Gathering faucet
    row posts 3, not 5.
43. *(Logic)* **GIVEN** an accepted `Exchange` of 4 sticks for 1 hammer,
    **THEN** the ledger holds 4 sticks to the Crafting sink and 1 hammer from
    the Crafting faucet, and conservation (R7) holds; **GIVEN** a test recipe
    whose output id is also one of its cost ids, **WHEN** the Ore & Item
    Economy CI test runs, **THEN** it fails naming the recipe.
44. *(Logic)* **GIVEN** a world stub holding 3 ore at scene end, **WHEN** the
    left-in-the-world sink is posted, **THEN** the ledger moves 3 from world
    to that sink and conservation holds; **GIVEN** a load fixture holding a
    stack whose id is retired and mapped to nothing, and one whose id is
    unknown, **THEN** both are posted to the removed-at-load sink in the
    ledger's opening step, each with its loaded row, and conservation holds.
45. *(Integration, with Stash and Building)* **GIVEN** a stash piece holding
    items and a pack with room for all of them, **WHEN** its removal is
    requested, **THEN** it is refused with `not_empty` (Stash R9) and nothing
    moves; **WHEN** the player first moves every unit out with `Move`
    requests, **THEN** the removal is accepted and the container removed.
46. *(Logic)* **GIVEN** a pack worth 300, a carried better drill made by two
    test recipes with inputs worth 235 and 300, two canisters from a recipe
    with inputs worth 20 and `out_n` 2, and a hammer made only of rock and
    stick, **WHEN** at risk is asked, **THEN** it is 300 + 235 + 2 × 10 + 0 =
    555; **GIVEN** a test item made by a recipe with inputs worth 25 and
    `out_n` 2, **THEN** its replacement worth is 12 (rounded down); **GIVEN**
    two recipes that each need the other's output, **WHEN** the
    Ore & Item Economy CI test runs, **THEN** it fails naming both.
47. *(Integration, with Save & Load and Session & Authority)* **GIVEN**
    player A quits mid-run carrying ore and a drill, **WHEN** the game is
    started again and the save loaded, **THEN** both of A's carried containers
    are empty and the session's ledger shows the units moved from them to the
    death sink after the loaded rows.
48. *(Logic)* **GIVEN** a gear item, **WHEN** `AddAll` offers it to the pack,
    **THEN** `cant_go_there` and `Add` returns 0; **WHEN** `AddAll` offers it
    to a stash, **THEN** it is accepted.

**Added in revision 3**

49. *(Logic)* **GIVEN** a pack with 5 sticks in slot 0 and a stash with room
    for 2 more sticks and none for ore, and a request made of three `Move`s
    (the 5 sticks, then an ore from slot 1, then a rock from an empty slot 2),
    **WHEN** it runs, **THEN** the first returns count 2 and an empty reason,
    the second returns count 0 and `no_room`, the third count 0 and
    `not_enough`, the first's 2 sticks stay moved (nothing rolls back), and the
    refused `Move`s post no ledger row.
50. *(Logic)* **GIVEN** a `Take`, a `TakeSlot`, a `TakeCost` and a `Clear`
    each called with no destination, and each called with a container as the
    destination, **THEN** all eight are `malformed` and nothing changes;
    **GIVEN** an accepted `TakeCost` of 3 rock from `[pack, stash]` (2 in the
    pack, 5 in the stash) into the building sink, **THEN** the ledger holds two
    rows, 2 rock pack → building sink and 1 rock stash → building sink.
51. *(Logic)* **GIVEN** a removal refund of 3 `ore.ochre` and 1 `ore.gild`
    added with `Add` to a pack with room for only 2 units, from the
    removal-refund faucet, **THEN** 2 are placed, the faucet rows post only
    those 2 (as Gathering posts only `p`), and conservation (R7) holds;
    **GIVEN** an item-backed piece's refund of its 1 item into a pack with
    room, **THEN** one row of 1 from the same faucet. (That a refund is never
    more than was paid is Building's criterion, on its F4.)
52. *(Logic)* **GIVEN** a container of 12 indexed slots, slot 0 holding 2
    `ore.gild` and one overflow slot holding 3 `ore.sunstone` (worth 35 and
    120), **WHEN** its worth is asked, **THEN** it is 430 (the overflow slot
    counts, F5).
53. *(Logic)* **GIVEN** a session opened on loaded containers holding 4 rock
    and 2 `ore.ochre`, **WHEN** the ledger opens, **THEN** it holds one loaded
    row per id (4 rock, 2 ochre) and the conservation sum holds before any
    operation; **WHEN** a load fixture cannot place a stack of 3 sticks (a
    known id), **THEN** they are in the salvage container, the loaded rows
    include them (3 sticks) and no removed-at-load row is posted.
54. *(Logic)* **GIVEN** a test catalog whose costs name ochre, gild, seaglass
    and verdite but neither tier-3 ore, **WHEN** the Ore pacing report runs,
    **THEN** its unused-tier entries hold exactly `ore.sunstone` and
    `ore.tidestone`, and the build is not failed.

**Added in revision 4**

55. *(Logic)* **GIVEN** a load fixture that relocates a stash slot of 10
    `ore.gild` and a slot of 25 `material.stick` (a patched-down stash) with
    nowhere else to go, **THEN** the salvage container holds 10 slots of 1
    gild and slots of 20 and 5 sticks (split by `stack_max`, scale 1), no
    empty slot, and nothing destroyed. **GIVEN** that salvage container,
    **WHEN** `Add(salvage, stick, 1, world)`, **THEN** it returns 0; **WHEN**
    `AddAll` or a `Move` from the pack names salvage as the target, **THEN**
    `cant_go_there`; **WHEN** a `TakeCost` or an `Exchange` lists salvage as
    a source, or `Remove(salvage)` is called, **THEN** `malformed`; **WHEN**
    `Move(salvage, slot of 5 sticks, stash, stick, 5)` with room, **THEN** 5
    move, that slot is removed and the slots after it close up; **WHEN**
    every slot is moved out, **THEN** the salvage container is still Live
    (an operation naming it is not `malformed`); **WHEN** `Clear(…, storm)`
    runs on every stash, **THEN** salvage is unchanged.
56. *(Logic)* **GIVEN** a pack at home with 7 `material.rock` in slot 4,
    **WHEN** `TakeSlot(pack, 4, discarded-at-home sink)` runs, **THEN** it
    returns 7, slot 4 is empty, the ledger holds one row of 7 rock from the
    pack to that sink, and conservation holds. (Refusing anything but rock
    and stick and surplus canisters, `cant_discard`, is Pack's criterion, on
    its R5a.)

**Traceability** (every rule, formula, state and edge case to its criteria):

| Item | Criteria |
|---|---|
| R1 holdable fields, `limits.holdable`, per-kind rules, later-tier gates | 1, 2, 3, 48 |
| R2 ores, refine-down rate (ore and goods), tier roles | 3, 37, 54; refine recipes themselves: Crafting (Open Questions 5) |
| R3 `limits.ore` | 2, 3 |
| R4 containers, `accepts`, who may touch, the salvage container | 1, 13, 15, 16, 39, 48, 55 |
| R5 interchangeable | 18 |
| R6 operations, Malformed list (salvage included), reason codes, precedence, results, requests of several operations, load placement (salvage for what cannot be placed) | 6 to 16, 38, 39, 40, 43, 49, 50, 53, 55 |
| R7 ledger, atomic pick-up, world sink, removed-at-load sink (retired or unknown ids only, opening step), ledger lifetime and rows | 14, 17, 42, 43, 44, 50, 53 |
| R8 death and storm sinks (salvage never cleared), abandoned run at the next start | 14, 26, 31, 47, 55 |
| R9 worth, at risk, replacement worth and its rounding, crew haul | 23, 24, 25, 46, 52; best haul: Run Flow and Save & Load |
| R10 coverage (first build, integer share), main family, refine exclusion, faucets and sinks (removal refund posting `p`, discarded at home, moved to salvage), ceiling | 21, 22, 30, 43, 44, 51, 53, 56; rebuild guarantee: Home Valley F3, Building, Crafting |
| R11 canister vs `canister_carry` (both sides) | 3, 4 |
| R12 Milestone A | 21 (skip), 30 |
| R13 CI test rules 1 to 7 and 5b, in rule order; pacing report | 2, 21, 21, 20, 37, 37, 46, 43; 4, 19, 22, 36, 54 |
| F1 | 3, 19, 36 |
| F2 | 5 |
| F3 | 6, 7, 8, 27 |
| F4 (worth price, yield through refine-down, the `better` and `basic` yield sets, unreachable, statuses, first-build ceiling, surplus) | 22 |
| F5 (overflow slots included) | 23, 52 |
| States: slot, overflow slot, container (salvage always Live) | 14, 28, 40, 41, 55 |
| Edge Cases: full and partial | 6, 10, 11, 12, 13, 42 |
| Edge Cases: two at once, another player's pack, stash removal refused, abandoned run | 16, 29, 39, 45, 47 |
| Edge Cases: data changes (over-cap, overflow on carried containers, load removal of retired or unknown ids, salvage for what cannot be placed) | 27, 28, 40, 41, 44, 53, 55; retired ids: Save & Load |
| Edge Cases: putting into or paying from salvage | 55 |
| Edge Cases: zero and boundaries | 1, 15, 20, 22, 39, 43, 48; cost with same id twice or count 0: Crafting and Building tests |
| Performance | 34, 35 |
| Later-tier additions (goods, item worth, refining goods, new rows) | 2, 37; the rows themselves: their owning docs |

**Gaps the QA lens found, and where they went:** the rebuild guarantee (R10)
cannot be tested here because the costs belong to Building and Crafting and
sufficiency to Home Valley's F3; it is carried to their acceptance criteria
(Open Questions 5). Refine-down's rule is tested here (37); the recipes
themselves are Crafting's. The retired-id migration check belongs to Save &
Load's migration-coverage test (Edge Cases). F1 is a design rule, so it is
covered by criteria 3 and 36 (the shipped values) and 19 (the report), not by
a run-time test. Stash's visible pile (R10) is the Stash design doc's
criterion.

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | **Is the accepted MVP ceiling right, and what is the lasting sink?** Once the home is built in run materials, only recurring sinks take ore (R10). The lead candidate for a lasting sink is a placeable ore trophy or inlay piece with a rising cost (a Building sink the player walks past, not a number); a cost of acting at launch (ship or pad prep) is an option for Run Flow. The Ore pacing report's surplus per family (F4) gives the size of the pile. Also open here (revision 2): tier 3's only non-score use is refining (R2), accepted for the MVP; coverage counts existence, not frequency, so a required recurring amber use would be a scope change that waits for the lasting sink (R10); and equal worth per tier misprices the families once the home is built (amber's use ends, teal's continues), which an in-run "home needs" cue from Crafting or the Run HUD could correct (a scope change, Open Questions 22, decided no on 2026-11-29). Revision 3 sized the pile with the written docs, revised with Crafting's re-costed recipes: about 186 amber and 155 teal worth per attempted run (86% and 71% of each family's haul) is left over once the home is built (F4), and both families pile up; one stash fills in about 27 runs at that rate (Open Questions 18). The first lasting sink in the plan is Full Vision's decor; Tier 1a's gear tiers add first builds only (R10). **Retargeted 2026-11-30 by the designer (cross-GDD review D1): the MVP keeps the ceiling for Milestone B, which tests the core loop; the lasting sink comes after it. Still open.** | Designer, Building, Run Flow, Crafting, Run HUD | After Milestone B |
| 2 | **Ore names and ids** (ochre, gild, sunstone; seaglass, verdite, tidestone) are provisional. The senior review recommends ids that carry family and tier instead of names (for example `ore.amber_t1`), with the names as display data, so a rename never needs a save migration. Not applied here because it changes registry ids, an always-ask schema change: **the designer decides** before the first build that writes a save with ore | Designer | Before the first build that writes a save with ore |
| 3 | **The art bible's open question on teal's worth is answered here** (equal worth per tier; families differ by use). The art bible's note in Section 4 should point to R2 | Art director | Next art bible revision |
| 4 | **Answered (2026-11-29):** the systems index now lists this system for Save & Load (7), Storms (14), Oxygen (19) and Run Flow (22), and row 4 lists Session & Authority. | Producer (`/map-systems` owns the index) | Done |
| 5 | **The rebuild guarantee and refine-down recipes** (R2, R10) can only be tested where the costs live. The Building and Crafting design docs must each carry an acceptance criterion that the starter set (workbench, hammer, basic drill, one shelter repair) costs only rock and stick, which Home Valley's F3 checks against the valley's stock; Crafting must define the refine-down recipes at R2's rate (checked by the CI test, criterion 37), the amber share in the canister and better-drill recipes, and tests that no cost names an id twice or a count of 0; every cost carries its `recurrence` tag | Building, Crafting design docs | When they are written |
| 6 | ~~Wording in Game Data & Tuning~~ **Closed (2026-11-28):** Game Data & Tuning's revision 2 renamed the set `tuning.ore_and_item_economy`, put worth on definitions, gave container sizes to their owners and made this system the owner of the four holdable fields on every holdable kind | — | — |
| 7 | **Per-item state.** Tool durability, ore quality or anything else held per unit is out of scope (R5). Tier 1a's gear tiers may want it; it would need a new slot shape and a save migration | Tools & Gear, Save & Load | Before Tier 1a design |
| 8 | **Pacing values** (`pacing_haul_worth` 622, Asteroid World's layout estimate `H_ref`, not yet measured in play, `pacing_success_rate` 0.7, ceiling 15 to 30 runs, the cost bands) and all ore worth and toughness values are provisional until real runs are played in Unity. If playtests find death too soft, raise the drill-loss band before softening anything else (Pillar 3) | Designer, economy review | After Milestone B's first playtests (at least three logged successful hauls) |
| 9 | **The pack is storm-proof at home** (Edge Cases): accepted as minor while the pack's `stack_scale` is 1. The Stash and Storms design docs should confirm they agree | Stash, Storms design docs | When they are written |
| 10 | **One set of carried containers per player.** ADR-0003 saves a single `carried`; co-op needs one per player (R4) and per-player death clears (R8). Needs an ADR-0003 amendment. The best haul tagged `solo` or `crew` (R9) is deferred here too: it adds a save field (a save schema change). **The solo or crew tag: Deferred to the co-op ADR (decided 2026-11-29); no save change now.** | technical-director, co-op ADR | Before Tier 2a |
| 11 | **Replication of containers**: absolute slot values with a full snapshot on join, no client prediction for containers | network-programmer, co-op ADR | Before Tier 2a |
| 12 | **Tier legibility under the helmet lamp**: the three teal colours share one brightness and differ only by saturation; cluster size and glint should be the primary tier cue (Acceptance Criteria 32) | Art director | Next art bible revision |
| 13 | **CI-only keys in the runtime catalog.** `tuning.ore_and_item_economy` is read only by the Ore pacing report (R13), never at run time. Does it belong in the runtime catalog, given Game Data & Tuning's rule that the schema matches the code that reads it? | Game Data & Tuning | Before the pacing report is implemented |
| 14 | **A `runs` unit.** The pacing bands and ceiling keys use `level` with "average runs" as the scale (Tuning Knobs); a dedicated `runs` unit (float, min ≥ 0) may be requested in Game Data & Tuning's R5 | Game Data & Tuning | Next Game Data & Tuning revision |
| 15 | **A home discard as a sink row** (Pack's Open Question 1): rocks and sticks only, discarded at home when a full pack has no stash. If wanted, it becomes a new sink row in R10. **Decided 2026-11-29 by the designer: yes. R10 gains the row "Discarded at home (rock and stick only)", owner Pack (Pack R5a).** | Designer, Pack | Done |
| 16 | **Where at risk is shown.** Pack and Run HUD show at risk on screen all run; the third review's game-designer and creative-director recommend showing it only at the launch prompt and on the death screen, so the run is read from the glow and fullness, not two numbers (Pillar 5). Not applied: it changes the approved Pack and the Run HUD designs. **Decided 2026-11-29 by the designer: keep at risk on the pack box all run (the current design); Pack and Run HUD drop their "provisional" marks.** | Pack, Run HUD, Run Flow, designer | Done |
| 17 | **Tier-legibility playtest criterion**: new players read tiers at 10 m and in lamp light (amber tiers 2 and 3 are close under a warm lamp); add as a playtest criterion beside criterion 32 | Designer, Art director | Milestone B's first playtests |
| 18 | **Stash display and overflow of the haul**: whether the visible stash pile shows tier as well as family, and where the haul goes when every stash is full. At F4's surplus (about 8.8 ore units per attempt), one 24 × 10 stash fills in about 27 runs, so this binds before the ore pile does | Stash design doc | Before Milestone B |
| 19 | **Tier 3 has no direct use in the MVP.** Building's amber pieces cost ochre and gild; Crafting's better drill and canister cost seaglass, verdite, gild and ochre, so sunstone and tidestone are only score or refined (R2). Re-costing one existing amber piece and one existing teal recipe to name a tier-3 ore is asked of Building and Crafting (not a new piece); the Ore pacing report names the unused tiers meanwhile | Building, Crafting | Before Milestone B |
| 20 | **Building's reference home** for F4's `ceiling_runs` and the per-structure one-off band: a named list of pieces and counts (the reference shelter grown into a reference home with amber pieces), and its repair after one storm for `surplus_f`. Until it exists `ceiling_runs` is `not_computed` and no first-build pacing has been checked, so it is a **hard gate before Milestone B stories** are written; it is priced at basic-drill yields (F4) | Building | Before Milestone B stories |
| 21 | **Contract mismatches in written docs.** **Closed (2026-11-29):** Run Flow F3 now subtracts launch and its R7 names the containers; Pack cites the left-in-the-world sink, pitches the pickup by piece tier and counts ore slots for the glow; Save & Load names the removed-at-load sink and drops gear from `carried`; Run Flow and Stash say worth, not credits; Crafting re-costed the blade teal-main (0.89 runs) and the better drill (0.83) and canister (0.11) inside their bands; Crafting R5 now picks one target with room before a single `Exchange`, so no second `Exchange` is needed. (Revision 4: the better drill is `per_death` and now prices at basic-drill yields, 1.085 runs, above its band; Open Questions 24.) | Crafting | Done |
| 24 | **Closed (2026-11-29): Crafting re-costed the better drill to 4 seaglass, 3 verdite, 2 gild (0.94 runs); its tables and the registry follow.** **The better drill above its band at basic-drill yields** (F4, revision 4): 6 seaglass, 3 verdite and 2 gild prices at 1.085 runs, since the player re-making it holds only the basic drill. Re-cost it (for example 4 seaglass, 3 verdite, 2 gild: 0.94 runs, amber 32.6%) or widen the band with a rationale. Crafting's own tables (0.83) and the registry's `price_in_runs` note then follow | Crafting | Before Milestone B |
| 22 | **A "home needs" cue in the MVP** (Open Questions 1): telling the player in a run which family the home needs would correct equal worth once the home is built. A scope change, not applied. **Decided 2026-11-29 by the designer: no (scope).** | Designer | Done |
| 23 | **Closed as no (Tools & Gear's second review, 2026-11-29):** at risk is a worth that adds to the pack's worth, while F4's price is a design-time number in runs; one readout cannot mix the two units (Tools & Gear Open Questions 2). **At risk as a price, not worth** (from Tools & Gear's review, 2026-11-29): should R9's at-risk readout show a carried drill's F4 price (0.83 runs to re-make) instead of its recipe worth, since worth understates the loss (Pillar 2)? The creative director leans yes. Recorded, not changed | Designer, creative-director | Before the Run HUD is built |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

The designer's standing instruction (2026-11-27) is to take the recommended
option and review everything at the first playable. Each is also in the
decision log.

1. **Framing**: both data layer and player effect (Overview, Player Fantasy).
2. **Player Fantasy**: "the scavenger's eye", with the home payoff and the
   carried-loss cost as one arc.
3. **Six ores**, two families of three tiers, matching the art bible's table;
   names provisional.
4. **Equal worth per tier across families; amber is structural, teal is
   technical** (answers the art bible's open question).
5. **Per-container stack scale**: the pack keeps one ore piece per slot as
   retested; a stash slot holds ten.
6. **Interchangeable items**, no per-item state in the MVP.
7. **No money in the MVP**: worth is a readout, labelled "worth".
8. **Accept the MVP ceiling** with recurring sinks and a pacing target, instead
   of an upkeep cost or a display-only sink. Marked major in the log; Open
   Question 1.
9. **Worth curve** 10, 35, 120 (ratio 3.5), so worth per second of drilling
   rises per tier (5, 10, 40 per second).
10. **Pacing bands** as a report, never a refusal.
11. **Haul worth** is extraction minus launch, floored at 0.
12. **The storm-proof pack at home** is accepted as a minor edge.
13. **Missing index dependencies** raised as a question, not edited.
14. **All optional sections** written.

Added in revision 1 (2026-11-28), from the creative-director's rulings in the
two parallel first `/design-review`s (one recorded in commit aeef1f7, one in
this session); also logged in the decision log:

15. **Amber keeps a recurring use**: coverage counts only `per_run` and
    `per_death` costs, each family needs a main or a fifth-share use there, and
    the canister and better-drill recipes carry an amber share (R2, R10).
    Storm repair needing amber was rejected as upkeep that comes due.
16. **Worth and exact costs agree through refine-down** at the workbench,
    never raising worth (R2).
17. **At risk** shows tools and canisters at replacement worth, apart from
    haul worth and glow (R9).
18. **Haul worth is crew-wide**: total extraction minus total launch, floored
    at 0 (R9).
19. **Containers have ids and owners**; a request can touch only its player's
    carried containers and shared stashes; death clears only the dying
    player's (R4, R8).
20. **Operations made exact**: `Move` carries an id and clamps its count,
    `Exchange` added, `Clear` only into a named sink, a refusal precedence,
    `Add` never refused, F3 clamped, overflow slots after the last index (R6,
    F3, Edge Cases).
21. **A ledger** of faucet, sink and world events backs conservation; craft
    output is a faucet row and the world a tracked place (R7, R10).
22. **F4 rebuilt**: worth per attempt (`H` × success rate), a yield price from
    Asteroid World's distribution, and split bands as tuning values (canister
    ≤ 0.15, lost drill 0.5 to 1.0, repair ≤ 0.25, one-off 0.5 to 3); `H` is
    an unmeasured placeholder.
23. **The ceiling stays accepted**; Stash must show the pile in the world; a
    rising-cost trophy or inlay piece is the lead lasting sink (Open Questions
    1).
24. Toughness is in seconds (`s`), family is limited to ore, and worth limits
    differ by kind (R1, R3); F1's bounds narrowed so no tier floors to 0. (How
    the per-kind limits are checked: decision 26.)
25. **Not applied, for the designer**: ids that carry family and tier instead
    of names (Open Questions 2), because it changes registry ids.

Added in revision 2 (2026-11-28), from the creative-director's rulings in the
second `/design-review`; also logged in the decision log:

26. **(a) Limits aligned with Game Data & Tuning** — *for designer review.*
    `limits.holdable` limits `stack_max` 1 to 999, `worth` 0 to 100,000 and
    `tier` 0 to 3; `limits.ore` holds `toughness` (0.5 to 20, `s`) and
    `drill_tier` (1 to 3, `count`); the per-kind rules are a blocking Ore & Item
    Economy CI test, moving into Game Data & Tuning if it adds per-kind rows
    (R1, R3, R13).
27. **(b) Two tiers of checks**: a blocking Ore & Item Economy CI test and an
    advisory Ore pacing report, both owner CI tests (Game Data & Tuning R3);
    nothing extra at run time. Same-id-twice costs stay Crafting's and
    Building's tests (R13).
28. **(c) Coverage example rebuilt**: 6 seaglass, 3 verdite, 2 gild, tagged
    `per_death`: worth 235, amber 29.8%, 0.560 runs (F4, criteria 21, 22).
29. **(d) Refine-down rate fixed** at `floor(worth(t) / worth(t − 1))` per
    unit, about 13% loss per step; refining never counts for coverage and is
    not a ceiling sink; tier 3's only non-score use being refining is
    accepted (R2, R10, Open Questions 1).
30. **(e) Sink rows added**: left in the world (Run Flow, at scene end) and
    removed at load (Save & Load); Gathering posts only `p` (R7, R8, R10).
31. **(f) `TakeSlot(container, slot)` added** — *for designer review*: a new
    operation taking a slot's whole stack, for Pack's drop (R6).
32. **(g) F4 corrected**: yield price over ore ids only, `expected_yield` 0
    is unreachable, each recipe's first craft counts as one-off, and a
    per-family surplus with Storms' `storm_rate`.
33. **(h) Band units**: every runs-valued knob uses `level` (scale: average
    runs); a `runs` unit may be requested later (Open Questions 14).
34. **(i) Replacement worth**: cheapest recipe, recursive through crafted
    inputs, divided by `out_n`; no recipe gives 0; cycles fail the CI test
    (R9).
35. **(j) Reason-code ids** `no_room`, `not_enough`, `cant_go_there`,
    `not_empty` beside Session & Authority's `malformed`; criteria assert ids,
    display strings are UI's (R6).
36. **(k) Traceability table** added after the criteria.
37. **(l) Overflow slots**: never topped up, drawn first by `Take` and
    `TakeCost`, removed at once when empty, may `Move` into their own
    container, and block `Remove` (R6, States, Edge Cases).
38. **(m) Coverage counts existence, not frequency**: accepted as part of the
    MVP ceiling, shown by the per-family surplus (R10). *Not applied, for
    designer sign-off:* an explicit `conversion` recurrence tag; refining is
    excluded by a derived rule instead.
39. **(n) Best haul** recorded solo or crew, a crew haul never overwriting the
    solo best (R9); the pickup cue is pitched by the piece's tier, and Pack's
    worth band drives a separate pack-fullness layer (Visual/Audio).

Added in revision 3 (2026-11-29), from the creative-director's rulings in the
third `/design-review`; also logged in the decision log:

40. **Teal coverage**: a recipe's first craft counts as a first build for
    coverage, as in F4, so the better drill is teal's lasting one-off; the
    family share is tested in integers against Crafting's `min_amber_share`
    (R10).
41. **Removal refund** is a named faucet (R10).
42. **F4 yield through refine-down** (supply from the top of each family
    down), `H` = 622 from Asteroid World's `H_ref`, real yields, shares and
    `storm_rate`, statuses instead of display text, and `ceiling_runs` over
    Building's reference home with the one-off band per structure (F4).
43. **Later tiers made tier-gated** in R1, R2, R9 and R13 (rules 1 and 5b);
    the sale row covers every sellable.
44. **Operations**: every operation names its container; takes need a world
    or sink destination and post their own ledger rows; results and requests
    of several operations defined; load placement outside requests; the
    ledger is per session with loaded rows (R6, R7).
45. **Refine-down dominance accepted**: framing 3 restated as depth against
    risk; the rate unchanged.
46. **Abandoned run** cleared by Session & Authority at the next start (R8).
47. **Best haul** stays one per profile; the solo or crew tag waits for the
    co-op ADR (a save schema change, Open Questions 10). Supersedes decision 39's solo or crew record.
48. **Not applied** (reported instead): at risk only at launch and death
    (Open Questions 16, changes approved Pack and Run HUD), tier-3 re-costing
    (Open Questions 19), the reference home (Open Questions 20), the "home
    needs" cue (scope change, Open Questions 22).

Decided by the designer (2026-11-29):

49. **Home discard**: a new R10 sink row, "Discarded at home (rock and stick
    only)", owner Pack (Open Questions 15; Pack R5a). *Superseded in part by
    decision 61 (surplus canisters added); noted 2026-11-30, cross-GDD review C4.*
50. **At risk stays on screen all run** (Open Questions 16). Decision 48's
    "not applied" for it is settled: the current design stands.
51. **Solo or crew best-haul tag**: deferred to the co-op ADR; no save change
    (Open Questions 10).
52. **No in-run "home needs" cue** (scope; Open Questions 22).

Added in revision 4 (2026-11-29), from the creative-director's rulings in the
fourth `/design-review`; also logged in the decision log:

53. **Load placement is one rule**: what Save & Load R5 cannot place goes to
    the salvage container; only retired or unknown ids go to the
    removed-at-load sink, posted with their loaded rows in the ledger's
    opening step; placement follows Save & Load R5's "first slot that takes
    it" (R6, R7, R10, Edge Cases).
54. **Salvage is a full container**: fixed id `salvage`, owner shared,
    always Live, accepts no kind for any operation (so a put is
    `cant_go_there` or 0), Malformed as a cost source or in `Remove`, empty
    slots close up, never cleared by storms (R4, R6, R8, States).
55. **Salvage splits stacks by `stack_max`** (scale 1, unlimited slots), so
    the cap rule keeps one invariant; "largest scale" and "exempt like
    overflow" were rejected.
56. **Overflow slots arise only on carried containers**; stashes are
    relocated at load (Edge Cases).
57. **F4 has two yield sets**: first builds and `per_death` costs are priced
    at basic-drill yields (no tier 3), everything else at better-drill
    yields. The better drill now prices at 1.085 runs, above its band;
    re-costing it is Crafting's (Open Questions 24).
58. **Stale lines fixed**: R2's amber repair claim, the canister share, the
    amber wall's price, the ceiling hours, when the lasting sink arrives,
    the bidirectional note, the UI at-risk line, Open Questions 1, 18, 20
    and 21; a market purchase faucet row and a spread rule in the later-tier
    table; surplus also printed as a share of each family's haul.
59. **Not applied (reported)**: tier 3 has no home use (Open Questions 19,
    the game-designer asked for a blocker; overruled, the gate before
    Milestone B holds); at-risk worth versus price (Open Questions 23).

### Decisions by the designer (2026-11-29, round 2)

60. **A lowered `stack_max` splits the saved stack at load**: the slot keeps
    its new cap and the extra goes to the salvage container, not a sink
    (Edge Cases, R4, R10; Save & Load R5; Game Data & Tuning Open Question
    12). Supersedes "Save & Load does not split or trim it".
61. **The home discard also takes surplus canisters**: the sink row reads
    "rock, stick and surplus canisters", canisters only beyond
    `canister_carry` (R10; Pack R5a and its Open Questions 13).

### Decisions by the designer (2026-11-30, cross-GDD review)

62. Decided 2026-11-30 by the designer: **ore piling up with nothing to
    buy after about 11 to 30 runs is accepted for Milestone B**, which tests
    the core loop; a lasting ore sink comes later (Open Questions 1 stays
    open, retargeted past Milestone B; cross-GDD review D1).
63. Decided 2026-11-30 by the designer: **"always dive to the Deep" is
    acceptable for the MVP** and is a playtest signal (F1's worth per slot;
    Asteroid World, Open Questions 9; cross-GDD review D5).
