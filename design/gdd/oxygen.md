# Oxygen

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-29 (later-tier additions requested by Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 1 is served by rules: every second spent drilling is oxygen not spent walking home (R2), and canisters cost run ore (Crafting) with a carry limit (R6). Pillar 2 by a ring that is always visible and a low line checked by CI to sit above Asteroid World's walk-home share (R3, F4), a steady drain with one heard multiplier (R2, R8), and a suffocation window long enough to use a canister (R4). Pillar 3 by no regeneration and no refill at the ship (R2), and suffocation losing the pack. Anti-pillar "no timers that force a run" is not crossed: the tank times a run already chosen, never forces one to start. Looked hardest for a softened loss: none.

## Summary

Oxygen is the clock of a run: a seven-minute tank at a walk that drains 2.4
times as fast while sprinting, only goes down, and is not refilled at the
ship. Below 35% the ring warns, just above the point where a full pack can
still walk home from the furthest seam; at 0 the player suffocates through
Health & Damage. Up to two crafted canisters each put back 45%. It exists to
make every seam cost something against the walk home.

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Player Controller, Health & Damage, Pack, Ore & Item Economy`

## Overview

Oxygen is the clock of a run. The player lands with a full tank that lasts
`oxygen_tank_s` (420 s, seven minutes) at a walk and drains 2.4 times as fast
while sprinting; it only goes down, everywhere on the asteroid, the landing
area included. Below `oxygen_low` (35%) the ring on the HUD turns magenta,
breaks into segments and a warning sounds. At 0 the player suffocates: Oxygen
asks Health & Damage to apply 12 hp per second until oxygen returns or the
player dies (the one death path, TD-SYSTEM-BOUNDARY). An oxygen canister,
crafted at home from teal and amber ore, puts back 45% of a tank; at most
`canister_carry` (2) can be taken on a run. At home there is air: no tank.

The system owns the tank, its drain, the low and empty states, what a canister
does and how many may be carried. It makes the core hypothesis' trade concrete:
"ore into the pack against oxygen spent" (concept, Moment-to-Moment). Asteroid
World sizes the map so a third of a tank always walks a full pack home; the low
warning sits just above that line, so it comes while the way home is still
safe (Pillar 2).

## Player Fantasy

**The ring tells you when to turn round.** The player is in the Deep with a
half-full pack and the ring at 40%. One more seam is three pieces and about
twenty seconds. They drill, the ring crosses into magenta with a short warning
tone, and they know: that was the line. They turn for the beacon, walking, not
sprinting, because sprinting burns the margin. Halfway home they hear a den
stir and decide whether to spend a canister now or save it.

*Pillar 1*: "make loot more desirable or getting it home more tense." Every
second of drilling is oxygen not spent walking home.
*Pillar 2*: "Danger is always readable." The ring is always on screen (art
bible, designer's decision 2026-11-26) and the low warning comes before the
safe point, not after it.
*Pillar 3*: oxygen never comes back on its own; a run that stays too long ends
in suffocation and loses the pack.

Specialist lens (creative direction, in-session; framing **Direct**). Three
framings were weighed:

1. **"The ring tells you when to turn round"** (chosen). Asks of the design:
   a warning tied to the walk home; a steady, predictable drain.
2. **"Breath as a resource you manage"**: holding breath, sprint trade-offs,
   refills as the core. Rejected as the lead: too much attention on a meter
   and away from the seam; its good part survives as the sprint cost.
3. **"Suffocating dread"**: oxygen as horror. Rejected: the game is bright and
   serious, not horror (Pillar 3's "looks friendly").

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Gameplay; oxygen is a player stat, so the *Character systems (stats,
archetypes)* row: game-designer primary; systems-designer (formulas) and
art-director (the ring's look) supporting; narrative-director has no stake in
the MVP. The systems index assigns game-designer and systems-designer.

- **game-designer.** Oxygen is the run's main clock and must make "one more
  seam" cost something every time. Warns: refilling at the ship would turn the
  landing area into a free reset and remove the turn-back decision.
- **systems-designer.** A steady drain with one multiplier (sprint), checked
  against Asteroid World's walk-home rule and Storms' longest run. Warns: the
  prototype's 30% low line is under Asteroid World's one-third rule; raise it.
- **art-director.** The ring is Haze Sky when healthy and magenta, segmented,
  with a warning triangle when low (art bible, Sections 4 and 7); the pulse no
  faster than about twice a second.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) the low line at the prototype's 30% or above Asteroid World's
third: **35%** (chosen); (b) the ship refills oxygen or not: **not**; the way
out is extraction (chosen); (c) a canister is instant or takes a moment:
**takes `canister_use_s` (0.8 s), moving allowed** (chosen), so using one in a
chase is a choice; (d) the carry limit enforced at launch or by refusing use:
**at launch** (Run Flow refuses to launch with more than `canister_carry`),
so the player knows the rule before leaving (chosen).

**R1. The tank exists only on a run.** Each player on a run has oxygen `o`,
in seconds of walking left, from 0 to `oxygen_tank_s` (420). Run Flow's run
start sets it full (`ResetForRun`). At home there is no tank and no drain; the
ring is not shown. Oxygen is Simulation state on the host (ADR-0001), never
saved (a run is not saved mid-way).

**R2. Drain.** Every tick on a run, `o` falls by the tick's length, times
`sprint_oxygen_mult` (2.4) while Player Controller's sprinting flag is set
(F1). Standing, walking, drilling, carrying and using the pack all drain at the
base rate; only sprinting costs more. Oxygen drains everywhere on the asteroid,
safe ground included: the landing area is safe from creatures, not from
running out. It never refills by itself, and the ship does not refill it.

**R3. Low.** While `o / oxygen_tank_s` is at or below `oxygen_low` (0.35)
the player is **Low**: the ring turns magenta, breaks into segments, shows the
warning triangle, and a warning sound plays once on entry and then a slow
breath cue (Visual/Audio). The line is 35% so it sits above Asteroid World's
`return_share_max` (a third: the full-pack walk home from the furthest seam),
and a CI check fails the build if `oxygen_low` < `return_share_max` (F4).

**R4. Empty: suffocation.** When `o` reaches 0 the player is **Empty**:
Oxygen calls `SetDamageRate(playerId, suffocate_hp_per_s, suffocation)` on
Health & Damage (12 hp per second; R4a there), and clears it (rate 0) the
moment `o` rises above 0. From full health that is 8.33 s to death (Health &
Damage F3, floor 6 s), enough to use a canister. Death by suffocation is Health
& Damage's Died with cause "suffocation".

**R5. Canisters.** `item.canister.oxygen` (Economy, R11; made by Crafting) is
carried in the pack. **Use Canister** (Q, run only; Input) sends a request:

1. Refused **"Tank full"** if `o` = `oxygen_tank_s`; refused **"No canister"**
   if the pack holds none; refused while dead.
2. Otherwise one canister is taken from the pack (`Take(item.canister.oxygen,
   1)`, Economy, R6) at once, and over `canister_use_s` (0.8 s) the tank rises
   by `canister_refill` (0.45) of a full tank in total, capped at full (F3).
   Suffocation stops the moment `o` > 0 (R4).
3. While a canister is in use the player can walk but cannot sprint, drill or
   use another canister (Player Controller, Mining and Tools & Gear read the
   flag: Tools & Gear treats it as a stow reason, its R9); a second
   press is refused "Already in use". Taking damage does not interrupt it.

A refill above full is wasted, and the HUD shows how much a canister gives
before the press (UI Requirements).

**R6. How many may be carried.** At most `canister_carry` (2) canisters may be
taken on a run. Run Flow checks the pack at launch and refuses with "Take at
most 2 canisters" if it holds more; the player leaves extras in a stash. With
the canister's `stack_max` 2 (Economy), a run's canisters fit in one pack slot.
The limit keeps the longest run inside Storms' guarantee (F2) and keeps
canisters a choice, not a stockpile.

**R7. A run without canisters is always possible.** The tank alone gives seven
minutes at a walk, enough to reach the Deep and back several times over
(Asteroid World, F1), so the rebuild path never needs a canister (Economy,
R10's rebuild guarantee).

**R8. Sprint breathing.** Oxygen owns the breathing sound that rises while
sprinting (Player Controller, Open Questions 6), because it tells the player
what sprinting costs: harder breathing while the sprint flag is set, from the
first tick.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Drain by place (Tier 2b and 3).** R2's drain is multiplied by the place's
  rate: inside an outpost's interior volumes `indoor_drain_mult` (0.5;
  Stealth & Guard AI R12) and on a planet's surface the destination's
  `air_drain_mult` (0.3; Melee Combat & Bosses R12); everywhere else 1. Sprint's
  multiplier still applies on top. F2's longest run is computed per trade at
  that trade's lowest rate (heist 1,596 s, planet 2,660 s) against Run Flow's
  per-trade `max_run_s`.
- **Dodge (Tier 3; Melee Combat & Bosses R5).** Each dodge takes
  `dodge_oxygen_s` (4 s) from the tank at once; refused "Not enough air" below
  that. Dodging is not allowed while a canister is in use (R5).

### States and Transitions

Per player, during a session:

| State | Condition | Drain | Shown |
|---|---|---|---|
| **None** | At home, or not on a run | None | No ring |
| **Normal** | On a run, share above `oxygen_low` | Base, ×2.4 sprinting | Haze Sky ring |
| **Low** | Share at or below 0.35, above 0 | Same | Magenta, segmented ring, triangle, warning then breath cue |
| **Empty** | `o` = 0 | — | Ring empty and pulsing; suffocation rate set on Health & Damage |
| **Refilling** (overlay) | A canister in use (0.8 s) | Base drain continues; the refill adds on top | Ring fills; no sprint, no drilling |

| From | To | Trigger |
|---|---|---|
| None | Normal | Run start (`ResetForRun`: full tank) |
| Normal | Low | Share falls to 0.35 (warning sound once) |
| Low | Empty | `o` reaches 0 (suffocation rate set) |
| Empty | Low or Normal | A canister raises `o` above 0 (rate cleared) |
| Low | Normal | A canister raises the share above 0.35 |
| Any on a run | None | Run Flow ends the run |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Session & Authority (2) | In | The tick; Use Canister requests; refusal reasons | Session & Authority |
| Game Data & Tuning (1) | In | `tuning.oxygen` | GDT owns the format |
| Player Controller (6) | Both | In: sprinting flag. Out: "canister in use" (no sprint) | Player Controller owns movement |
| Health & Damage (17) | Out (calls) | `SetDamageRate` for suffocation (set at 0, cleared above 0) | Health & Damage applies; Oxygen owns the rate |
| Ore & Item Economy (4), Pack (8) | Out (calls) | `Take(item.canister.oxygen, 1)` from the user's pack | Economy owns the operation |
| Input (3) | In | Use Canister (Q), run only | Input |
| Mining (21) | Out | "Canister in use" (no drilling) | Mining |
| Tools & Gear (9) | Out | "Canister in use" as a stow reason: no tool use, a running use ends (its R9) | Tools & Gear |
| Run Flow (22) | Both | In: run start and end. Out: the launch check rule (`canister_carry`); tank values for its longest-run figure (F2) | Run Flow enforces at launch |
| Asteroid World (16) | Out | `oxygen_tank_s` for its F1 | Asteroid World |
| Storms (14) | Out (indirect) | F2's longest run feeds Run Flow's `max_run_s` | Run Flow |
| Crafting (13) | None directly | Makes canisters; what they do is here | Crafting |
| Run HUD (24) | Out | Share, Low, Empty, Refilling, canister count and refill preview | Run HUD owns the look |
| Visual Feedback & Lighting (25), Audio (26) | Out | Low, Empty, sprint breathing | Presentation |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable run at its minimum, maximum and 0. Values from
`tuning.oxygen` (the prototype's, with `oxygen_low` raised to 0.35). No
positive feedback loop: oxygen only falls, and canisters are a fixed, limited
sink of ore.

### F1. Drain

The oxygen_drain formula is defined as:

`o' = max(0, o − tick_dt_s × m)`, with `m = sprint_oxygen_mult` while sprinting, else 1

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| o | float, `s` | 0 to `oxygen_tank_s` | calculated | Oxygen left, in seconds of walking |
| oxygen_tank_s | float, `s` | 120 to 1,200 | data file (420) | A full tank at the base rate |
| sprint_oxygen_mult | float, `multiplier` | 1 to 5 | data file (2.4) | Drain while sprinting |
| tick_dt_s | float, `s` | 1/60 to 1/20 | calculated (Session & Authority) | One tick |

**Output Range:** a full tank lasts 420 s at the base rate and 175 s
sprinting the whole time. Never below 0. With `sprint_oxygen_mult` 1,
sprinting is free and Pillar 1's walk-home cost disappears; at 5 a full tank
lasts 84 s sprinting.
**Example:** `o` 150, one tick sprinting at 30 Hz: 150 − 0.08 = 149.92.

### F2. The longest run

The longest_run formula is defined as:

`t_max = oxygen_tank_s × (1 + canister_carry × canister_refill) + max_health / suffocate_hp_per_s`; the CI check requires `t_max < interval_min_s` (Storms)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| canister_carry | int, `count` | 0 to 5 | data file (2) | Canisters a run may take |
| canister_refill | float, `share` | 0.1 to 1 | data file (0.45) | Share of a tank one canister gives |
| max_health | int, `hp` | 20 to 300 | data file (Health & Damage: 100) | Full health |
| suffocate_hp_per_s | float, `hp_per_s` | 1 to 100 | data file (12) | Suffocation rate |
| interval_min_s | float, `s` | 600 and up | data file (Storms: 3,000) | Shortest gap between storms |
| t_max | float, `s` | calculated | calculated | Longest a run can last, walking, every canister used without waste |

**Output Range:** 420 × 1.9 + 8.33 = **806 s (13.4 minutes)**, within the
MVP's 10 to 15 minute target and under Storms' 50 minutes, so a run sees at
most one storm (Storms, F3). Run Flow's `max_run_s` (provisional 900) can use
this figure. With `canister_carry` 0: 428 s; at its maximum 5 with refill 1:
2,528 s, still under 3,000. Sprinting only shortens a run.
**Example:** raising `oxygen_tank_s` to 1,200 with 2 canisters: 2,288 s:
passes, but Asteroid World's F1 and the 10 to 15 minute target would be
re-judged.

### F3. Canister refill

The canister_refill formula is defined as:

each tick of use: `o' = min(oxygen_tank_s, o + canister_refill × oxygen_tank_s × tick_dt_s / canister_use_s)`, for `canister_use_s`, with F1's drain applied as usual

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| canister_refill | float, `share` | 0.1 to 1 | data file (0.45) | Share of a tank per canister |
| canister_use_s | float, `s` | 0.1 to 3 | data file (0.8) | Time a canister takes |
| o' | float, `s` | 0 to `oxygen_tank_s` | calculated | Oxygen after the tick |

**Output Range:** one canister adds 189 s of walking (0.45 × 420) over 0.8 s,
minus 0.8 s of drain, capped at full. `canister_use_s` is never 0 (its range).
**Example:** `o` 0 (suffocating): after the first tick of use, `o` = 7.875 −
0.033 > 0, so the suffocation rate is cleared in that tick; after 0.8 s, `o` ≈
188.2.

### F4. The low line

The low_line formula is defined as:

`low = o / oxygen_tank_s ≤ oxygen_low`; the CI check requires `oxygen_low ≥ return_share_max` (Asteroid World)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| oxygen_low | float, `share` | 0.1 to 0.6 | data file (0.35) | Where the low warning starts |
| return_share_max | float, `share` | 0.2 to 0.5 | data file (Asteroid World: 1/3) | The tank share that walks a full pack home from the furthest seam |

**Output Range:** the warning starts at 147 s of walking left; Asteroid World
guarantees the furthest walk home takes at most 140 s, so the warning comes
with about 7 s of margin even from the worst spot, and far more from anywhere
nearer. Below `return_share_max` the CI check fails: the warning would come
after the point of no return (Pillar 2).
**Example:** `o` 150: 0.357, Normal; `o` 147: 0.35, Low.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If the player uses a canister at 90% oxygen**: allowed; the excess over
  full is wasted (R5). The HUD shows the refill preview so the waste is seen
  before the press.
- **If the player presses Use Canister at full**: refused "Tank full"; no
  canister is taken.
- **If the player is suffocating and has no canister**: they die after Health
  & Damage's F3 time (8.33 s from full health, less if hurt).
- **If a canister is used while suffocating**: the rate is cleared in the first
  tick of the refill (F3 example); no further suffocation damage.
- **If the player is hit or the pack is dropped mid-use**: the use continues;
  the canister was already taken at the start.
- **If the player dies during the 0.8 s use**: the use stops; nothing more is
  added.
- **If the run ends during a use** (extraction): the use stops; nothing is
  saved.
- **If the session is paused or Frozen**: no drain and no refill (the tick
  stops).
- **If sprint starts and stops within one tick**: the flag at the tick is what
  counts (Player Controller publishes it per tick).
- **If the player stands on safe ground at low oxygen**: the drain continues
  (R2); the only way to stop it is to extract.
- **If the pack holds 3 canisters at launch**: Run Flow refuses the launch
  with "Take at most 2 canisters" (R6); the player puts one in a stash.
- **If the player loses canisters by dropping them on a run**: allowed
  (Pack); the drop is the player's choice.
- **If a canister is in use and the player presses Sprint**: no sprint until it
  ends (Player Controller reads the flag); the held key then sprints (Input's
  Sprint is not latched in hold mode).
- **If oxygen is exactly at `oxygen_low`**: Low (≤).
- **If `oxygen_tank_s` changes in a patch**: the next run starts at the new
  full value; Asteroid World's F1 and F2 here are re-run by CI.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Player Controller (6) | Hard | Sprinting flag | Needs Revision |
| Health & Damage (17) | Hard | `SetDamageRate`; `max_health` for F2 | Designed |
| Session & Authority (2) | Hard | Tick, requests | In Review |
| Game Data & Tuning (1) | Hard | `tuning.oxygen` | In Review |
| Ore & Item Economy (4), Pack (8) | Hard | `item.canister.oxygen`, `Take` | In Review / Designed |
| Input (3) | Hard | Use Canister | In Review |
| Asteroid World (16) | Soft | `return_share_max` for F4 | Designed |
| Storms (14) | Soft | `interval_min_s` for F2 | Designed |

The systems index lists Player Controller and Health & Damage; the others are
named in their own docs as feeding Oxygen.

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs from this system |
|---|---|---|
| Run Flow (22) | Hard | Run start and end calls; the `canister_carry` launch check; F2 for `max_run_s` |
| Run HUD (24) | Hard | Share, states, canister count and preview |
| Mining (21) | Soft | "Canister in use" (no drilling) |
| Tools & Gear (9) | Soft | "Canister in use" as a stow reason (its R9) |
| Asteroid World (16) | Soft | `oxygen_tank_s` for its F1 |
| Crafting (13) | Soft | What a canister does (prices it) |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Low, Empty, breathing |

## Tuning Knobs

### This system's tuning set: `tuning.oxygen`

| Knob | Type | Default | Min | Max | Step | Unit | Reload | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `oxygen_tank_s` | float | 420 | 120 | 1,200 | 10 | s | live | Runs too short to reach the Deep | Runs drag; leaving is easy (round-1 retest: 540 was "leaving felt easy") | Retest round 2 |
| `sprint_oxygen_mult` | float | 2.4 | 1 | 5 | 0.1 | multiplier | live | Sprinting free | Fleeing a chase empties the tank | Prototype |
| `oxygen_low` | float | 0.35 | 0.1 | 0.6 | 0.05 | share | live | The warning comes after the safe point (CI fails below 1/3) | The warning is on for half the run | F4 |
| `suffocate_hp_per_s` | float | 12 | 1 | 100 | 1 | hp_per_s | live | Suffocation is a stroll | Death before a canister can be used (Health & Damage F3 fails above 16.7) | Prototype |
| `canister_refill` | float | 0.45 | 0.1 | 1 | 0.05 | share | live | Canisters not worth their ore | One canister is a second tank | Prototype; price 0.12 runs (Crafting) |
| `canister_carry` | int | 2 | 0 | 5 | 1 | count | live | No canister runs only | Runs stretch; stockpiling | F2 |
| `canister_use_s` | float | 0.8 | 0.1 | 3 | 0.1 | s | live | Instant; no chase decision | Useless in a chase | R5 |

**Interacting knobs:** `oxygen_tank_s` also moves Asteroid World's F1 (map
size) and F2's longest run; `oxygen_low` must stay at or above Asteroid World's
`return_share_max`; `suffocate_hp_per_s` with Health & Damage's `max_health`
sets the suffocation time (Health & Damage F3).

### Knobs owned elsewhere (pointed to)

- `max_health`, `suffocate_grace_min_s` (Health & Damage).
- `return_share_max` (Asteroid World).
- `interval_min_s` (Storms); `max_run_s` (Run Flow).
- The canister's recipe (Crafting) and `stack_max` (Economy).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Sections 4 and 7).

**Art bible principles that apply:** "Oxygen: a ring, bottom-left. Haze Sky
when healthy, magenta and broken into segments when low" (Section 7); the
colourblind backup for oxygen blue to magenta: the ring breaks into segments
and pulses, a warning triangle, a sound cue (Section 4); the pulse no faster
than about twice a second; the oxygen ring always visible (designer's decision
2026-11-26).

| State or event | Visual | Audio |
|---|---|---|
| Normal | Haze Sky ring, full circle draining clockwise; Health & Damage's health as its inner arc | Quiet suit hiss |
| Sprinting | No change to the ring beyond a faster drain | Harder breathing from the first tick (R8) |
| Enter Low | Ring turns magenta, breaks into segments, warning triangle appears; slow pulse (≤ 2 per second) | One warning tone, then a slow, tight breath every few seconds |
| Empty | Ring empty, triangle pulsing; screen edges darken | Choking breath; Health & Damage's hit sounds per tick of damage are suppressed in favour of the choke |
| Canister used | The ring fills over 0.8 s; a short hiss and a puff from the helmet valve | A pressurised hiss |

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:oxygen` to produce per-asset
> visual descriptions, dimensions, and generation prompts from this section.

## Game Feel

- **Predictable.** The drain is steady; the only change of rate is sprinting,
  and it is heard at once. A player can learn "a seam costs about 20 seconds".
- **The warning is a decision, not a panic.** It comes with time to walk home
  (F4) and plays once, then quietens to a breath cue; no alarm loop.
- **A canister is a beat.** 0.8 s with a hiss: short enough for a chase, long
  enough that using one is felt.
- **Budget.** Under 0.01 ms per tick on the host.

## UI Requirements

- **Oxygen ring** (Run HUD, bottom-left, always visible on a run): share of
  tank, states per Visual/Audio; Health & Damage's inner arc inside it.
- **Canister count and preview** beside the ring: a canister icon with the
  count carried and the key ("Q"), and, while the key is not pressed, a faint
  mark on the ring showing where one canister would fill it to.
- **Refusals** on the feedback line: "Tank full", "No canister", "Already in
  use".
- **Launch prompt** (Run Flow): canisters carried, and the refusal "Take at
  most 2 canisters".
- **Accessibility:** low shown by colour, segments, triangle and sound;
  readable at the art bible's 16 px floor and the UI scale.

> **📌 UX Flag — Oxygen**: include the ring, canister count and preview, and
> refusals when `/ux-design` runs for the Run HUD (`design/ux/hud.md`) and the
> launch prompt, **before** writing epics.

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| `SetDamageRate`, F3 floor, `max_health` | [health-and-damage.md](health-and-damage.md) | R4a, F3 | R4, F2 |
| `return_share_max`, walk home | [asteroid-world.md](asteroid-world.md) | F1 | R3, F4 |
| `interval_min_s`, `max_run_s`, the run guarantee | [storms.md](storms.md) | F3 | F2 |
| `item.canister.oxygen`, `Take`, rebuild guarantee | [ore-and-item-economy.md](ore-and-item-economy.md) | R6, R10, R11 | R5, R7 |
| Canister recipe and price | [crafting.md](crafting.md) | R1 | Tuning Knobs |
| Canisters in the pack; dropping | [pack.md](pack.md) | R3, Edge Cases | R5, Edge Cases |
| Sprinting flag; Open Questions 6 (breathing) | [player-controller.md](player-controller.md) | R4, Open Questions | R2, R8 |
| Use Canister (Q), run only | [input.md](input.md) | R2 | R5 |
| Prototype values; retest round 2 (420 s) | [REPORT.md](../../prototypes/star-haul/REPORT.md) | Tension Retest | Tuning Knobs |
| Ring look, colourblind backup | [art bible](../art/art-bible.md) | Sections 4, 7 | Visual/Audio |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`).

1. **GIVEN** a run starts, **THEN** `o` = 420 and the state is Normal; at home
   there is no tank and no ring. *(Logic + UI)*
2. **GIVEN** a full tank, walking or standing, **THEN** it empties after 420 s
   ±1 tick; sprinting the whole time, after 175 s ±1 tick. *(Logic)*
3. **GIVEN** a player on safe ground, **THEN** oxygen drains at the base rate.
   *(Logic)*
4. **GIVEN** `o` 147.02, **WHEN** one walking tick at 30 Hz takes it to
   146.99, **THEN** Low begins that tick with one warning event; at exactly
   147 it is already Low. *(Logic)*
5. **GIVEN** `oxygen_low` 0.3 in a test set with `return_share_max` 1/3,
   **WHEN** CI runs, **THEN** it fails naming both. *(Logic)*
6. **GIVEN** `o` reaches 0, **THEN** `SetDamageRate(12, suffocation)` is called
   once; **WHEN** a canister raises `o` above 0, **THEN** the rate is cleared in
   that tick. *(Logic, with a fake Health & Damage)*
7. **GIVEN** `o` 100 and 2 canisters, **WHEN** Use Canister is pressed,
   **THEN** one canister is taken at once, and after 0.8 s `o` ≈ 288.2 (100 +
   189 − 0.8); a second press during the use is refused "Already in use".
   *(Logic)*
8. **GIVEN** `o` 400, **WHEN** a canister is used, **THEN** `o` ends at 420 and
   the canister is spent; at 420 the press is refused "Tank full" and nothing
   is taken. *(Logic)*
9. **GIVEN** no canister in the pack, **WHEN** Q is pressed, **THEN** "No
   canister" is shown. *(Logic + UI)*
10. **GIVEN** a canister in use, **THEN** sprint and drilling are refused or
    held until it ends; walking continues. *(Integration with Player
    Controller and Mining)*
11. **GIVEN** a pack with 3 canisters, **WHEN** launch is requested, **THEN** Run
    Flow refuses "Take at most 2 canisters". *(Integration with Run Flow)*
12. **F2. GIVEN** the MVP values, **THEN** CI prints `t_max` 806 s and passes
    against `interval_min_s` 3,000; a test set making `t_max` 3,100 fails.
    *(Logic)*
13. **GIVEN** a player suffocating from full health with no canister, **THEN**
    they die after 8.33 s with cause "suffocation". *(Integration with Health
    & Damage)*
14. **GIVEN** a capture at Normal, Low and Empty, **THEN** the ring is Haze Sky;
    magenta, segmented, with the triangle; empty with the triangle pulsing; the
    pulse is no faster than twice a second. *(UI + Visual)*
15. **GIVEN** sprinting starts, **THEN** the harder breathing sound starts the
    same frame the flag reaches the client. *(Audio)*

**Playtest questions:** does the low warning feel like the moment to turn
back? Does a run last 10 to 15 minutes?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Run Flow enforces `canister_carry` at launch and can take F2's 806 s as its `max_run_s` (Storms' provisional 900 is safe). | Run Flow (22) | Run Flow design doc |
| 2 | Does a canister also need a world-space look (the player holding it), or is the helmet puff enough? | art-director | Asset spec |
| 3 | Gear tiers (Tier 1a) may add bigger tanks; F2 and Asteroid World's F1 must be re-run for each. | Tools & Gear | Tier 1a |
| 4 | Whether low oxygen should also slow the player (prototype: no). Not in the MVP. | game-designer | First Milestone B playtest |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

1. Overview framed both ways; no ADR cited.
2. Player Fantasy "The ring tells you when to turn round" (of three).
3. **Low line raised from the prototype's 30% to 35%**, above Asteroid World's
   third, with a CI check. *Major.*
4. **No refill at the ship**; oxygen drains on safe ground too. *Major.*
5. A canister takes 0.8 s, moving allowed, no sprint or drilling.
6. The carry limit (2) is enforced at launch by Run Flow.
7. Prototype values kept otherwise (420 s, ×2.4, 12 hp/s, 45%).
8. Oxygen owns sprint breathing (answers Player Controller OQ6).
