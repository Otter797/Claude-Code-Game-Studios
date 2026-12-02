# Oxygen

> **Status**: Approved (design review 2026-11-30, narrow lean re-review)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (HUD spec decision by the designer: Open Questions 9, no walk-home mark in the MVP); 2026-11-30 (ADR-0005 sync: F1's integer form, `o` in thousandths of a tick; Open Questions 8 closed); 2026-11-30 (gate-concern fixes, cross-GDD review r2: D2: F4's margin covers terrain, not a hunter chase; playtest criterion (decision 4); dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review C1: "build" apply values now `restart`, column headed Apply); 2026-11-30 (designer decisions from the Milestone B reviews: the tank-only run of about seven minutes and the 0.40 low line kept, integer `o` deferred to architecture); 2026-11-29 (design review 1 revisions; earlier the same day, later-tier additions requested by Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 1 is served by rules: every second spent drilling is oxygen not spent walking home (R2), and canisters cost run ore (Crafting) with a carry limit (R6). Pillar 2 by a ring that is always visible and a low line checked by CI to sit above Asteroid World's walk-home share (R3, F4), a steady drain with one heard multiplier (R2, R8), and a suffocation window long enough to use a canister (R4). Pillar 3 by no regeneration and no refill at the ship (R2), and suffocation losing the pack. Anti-pillar "no timers that force a run" is not crossed: the tank times a run already chosen, never forces one to start. Looked hardest for a softened loss: none. *Re-confirmed 2026-11-29 (design review 1, creative-director):* the low line now keeps `low_margin_s` (25 s) above the walk home (R3, F4), so the Pillar 2 evidence holds with a real margin.

## Summary

Oxygen is the clock of a run: a seven-minute tank at a walk that drains 2.4
times as fast while sprinting, only goes down, and is not refilled at the
ship. Below 40% the ring warns, at least 25 s before the point where a full
pack can no longer walk home from the furthest seam; at 0 the player suffocates through
Health & Damage. Up to two crafted canisters each put back 45%. It exists to
make every seam cost something against the walk home.

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Player Controller, Health & Damage, Pack, Ore & Item Economy`

## Overview

Oxygen is the clock of a run. The player lands with a full tank that lasts
`oxygen_tank_s` (420 s, seven minutes) at a walk and drains 2.4 times as fast
while sprinting; it only goes down, everywhere on the asteroid, the landing
area included. Below `oxygen_low` (40%) the ring on the HUD turns magenta,
breaks into segments and a warning sounds. At 0 the player suffocates: Oxygen
asks Health & Damage to apply 12 hp per second until oxygen returns or the
player dies (the one death path, TD-SYSTEM-BOUNDARY). An oxygen canister,
crafted at home from teal and amber ore, puts back 45% of a tank; at most
`canister_carry` (2) can be taken on a run. At home there is air: no tank.
A run on the tank alone lasts at most about seven minutes; the concept's 10
to 15 minute mining run is a run that uses its canisters (F2).

The system owns the tank, its drain, the low and empty states, what a canister
does and how many may be carried. It makes the core hypothesis' trade concrete:
"ore into the pack against oxygen spent" (concept, Moment-to-Moment). Asteroid
World sizes the map so a third of a tank always walks a full pack home; the low
warning sits at least `low_margin_s` (25 s) above that line, so it comes while
the way home is still safe, with room for a detour or a short sprint (Pillar 2).

## Player Fantasy

**The ring tells you when to turn round.** The player is in the Deep with a
half-full pack and the ring at 45%. One more seam is three pieces and about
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
third: **40%** (chosen; 35% at first, raised in design review 1 so the warning
keeps `low_margin_s` 25 s above the walk home); (b) the ship refills oxygen or not: **not**; the way
out is extraction (chosen); (c) a canister is instant or takes a moment:
**takes `canister_use_s` (0.8 s), moving allowed** (chosen), a felt beat
that blocks sprinting and drilling for its length; (d) the carry limit enforced at launch or by refusing use:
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

**R3. Low.** While `o` is at or below `oxygen_low × oxygen_tank_s` (0.40 ×
420 = 168 s; the product computed once per run, so the test is one comparison
of seconds) the player is **Low**: the ring turns magenta, breaks into
segments, shows the warning triangle, and a warning sound plays once on entry
and then a slow breath cue (Visual/Audio). Every entry into Low raises the
warning again, including after a canister lifted the tank above the line and
it drained back. The line is 40% so it sits at least `low_margin_s` (25 s)
above Asteroid World's `return_share_max` (a third: the full-pack walk home
from the furthest seam), leaving room to finish a drill, take a worse route or
sprint briefly from a creature; a CI check fails the build if
`oxygen_low × oxygen_tank_s < return_share_max × oxygen_tank_s + low_margin_s`
(F4).

**R4. Empty: suffocation.** When `o` reaches 0 the player is **Empty**:
Oxygen calls `SetDamageRate(playerId, suffocate_hp_per_s, suffocation)` on
Health & Damage (12 hp per second; R4a there), and clears it (rate 0) the
moment `o` rises above 0. From full health that is 8.33 s to death (Health &
Damage F3, floor 6 s), enough to use a canister. Death by suffocation is Health
& Damage's Died with cause "suffocation".

**R5. Canisters.** `item.canister.oxygen` (Economy, R11; made by Crafting) is
carried in the pack. **Use Canister** (Input; Q by default, shown by its
bound key) sends a request:

1. Refused **"Only on a run"** when the player is not on a run (Input raises
   the press at home and leaves the refusal to Oxygen, Input AC 8); refused
   **"Tank full"** if the space left, `oxygen_tank_s − o`, is no more than one
   tick of base drain (`tick_dt_s`); refused **"No canister"** if the pack
   holds none; refused while dead (no feedback line: the death screen is up).
2. Otherwise one canister is taken from the pack at once
   (`Take(pack, item.canister.oxygen, 1, oxygen sink)`, Economy, R6) and over
   `canister_use_s` (0.8 s, a whole number of ticks: F3) the tank rises by
   `canister_refill` (0.45) of a full tank in total, capped at full (F3).
   Suffocation stops the moment `o` > 0 (R4).
3. While a canister is in use the player can walk but cannot sprint, drill or
   use another canister (Player Controller, Mining and Tools & Gear read the
   flag: Tools & Gear treats it as a stow reason, its R9); a second
   press is refused "Already in use". Taking damage does not interrupt it.

A refill above full is wasted, and the HUD shows how much a canister gives
before the press (UI Requirements).

**R6. How many may be carried.** At most `canister_carry` (2) canisters may be
taken on a run. Run Flow checks the pack at launch and refuses with "Take at
most `canister_carry` canisters" ("Take at most 2 canisters" with MVP values)
if it holds more; the player leaves extras in a stash. While `canister_carry`
is at or below the canister's `stack_max` (2, Economy), a run's canisters fit
in one pack slot. The limit keeps the longest run within Run Flow's
`max_run_s` (F2; Run Flow F2) and keeps canisters a choice, not a stockpile.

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
  that trade's lowest rate (heist 1,596 + 8.33 = 1,604 s, planet 2,660 + 8.33
  = 2,668 s; Health & Damage's fed bonus, where it applies, lengthens the
  suffocation term) against Run Flow's per-trade `max_run_s`.
- **Dodge (Tier 3; Melee Combat & Bosses R5).** Each dodge takes
  `dodge_oxygen_s` (4 s) from the tank at once; refused "Not enough air" below
  that. Dodging is not allowed while a canister is in use (R5).

### States and Transitions

Per player, during a session:

| State | Condition | Drain | Shown |
|---|---|---|---|
| **None** | At home, or not on a run | None | No ring |
| **Normal** | On a run, share above `oxygen_low` | Base, ×2.4 sprinting | Haze Sky ring |
| **Low** | `o` at or below 0.40 × `oxygen_tank_s` (168 s), above 0 | Same | Magenta, segmented ring, triangle, warning then breath cue |
| **Empty** | `o` = 0 | — | Ring empty and pulsing; suffocation rate set on Health & Damage |
| **Refilling** (overlay) | A canister in use (0.8 s) | Base drain continues; the refill adds on top | Ring fills; no sprint, no drilling |

| From | To | Trigger |
|---|---|---|
| None | Normal | Run start (`ResetForRun`: full tank) |
| Normal | Low | `o` falls to 168 s or below (warning sound once, on every entry) |
| Low | Empty | `o` reaches 0 (suffocation rate set) |
| Empty | Low or Normal | A canister raises `o` above 0 (rate cleared) |
| Low | Normal | A canister raises `o` above 168 s |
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
`tuning.oxygen` (the prototype's, with `oxygen_low` raised to 0.40). No
positive feedback loop: oxygen only falls, and canisters are a fixed, limited
sink of ore.

### F1. Drain

The oxygen_drain formula is defined as:

`o' = max(0, o − tick_dt_s × m)`, with `m = sprint_oxygen_mult` while sprinting, else 1

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| o | int64, thousandths of a tick (`o_mt`); shown in `s` | 0 to the full tank | calculated | Oxygen left; seconds of walking are a display conversion (below) |
| oxygen_tank_s | float, `s` | 120 to 1,200 | data file (420) | A full tank at the base rate |
| sprint_oxygen_mult | float, `multiplier` | 1 to 5 | data file (2.4) | Drain while sprinting |
| tick_dt_s | float, `s` | 1/60 to 1/20 | calculated (Session & Authority) | One tick |

**Tick order:** each tick on a run, F1's drain is applied first, then any
canister refill (F3), then the cap at `oxygen_tank_s`; Low and Empty are judged
on the result.

**Integer form (decided 2026-11-30 by ADR-0005 D7; Open Questions 8):** the
Simulation keeps `o` as a `long` count of thousandths of a tick (`o_mt`; one
tick of base drain = 1,000). The seconds in this document (R3, R5, F1 to F4)
are the design reading; the rule runs on these integers:
- full tank = `oxygen_tank_s × tick_rate_hz × 1000` (12,600,000 at 420 s and 30 Hz);
- a walking tick drains 1,000; a sprinting tick drains
  `round(sprint_oxygen_mult × 1000)` (2,400);
- a canister's refill total `round(canister_refill × tank)` is spread over its
  `canister_use_s × tick_rate_hz` ticks by integer division with the remainder
  carried (as Session & Authority F2), so the total is exact (F3);
- the Low line is `round(oxygen_low × tank)` (R3, F4); "Tank full" is space
  ≤ 1,000;
- seconds shown to the player are `o_mt / (1000 × tick_rate_hz)`.
Conversions are made once per run from the catalog's exact decimals, half away
from zero (ADR-0004 D1). `o` is never saved and `tick_rate_hz` is `restart`, so
the unit never changes under a live value.

**Output Range:** a full tank lasts 420 s at the base rate and 175 s
sprinting the whole time. Never below 0. With `sprint_oxygen_mult` 1,
sprinting is free and Pillar 1's walk-home cost disappears; at 5 a full tank
lasts 84 s sprinting.
**Example:** `o` 150, one tick sprinting at 30 Hz: 150 − 0.08 = 149.92.
In `o_mt`: 4,500,000 − 2,400 = 4,497,600 (149.92 s shown).

### F2. The longest run

The longest_run formula is defined as:

`t_max = oxygen_tank_s × (1 + canister_carry × canister_refill) + max_health / suffocate_hp_per_s`; the CI check requires `t_max ≤ max_run_s` (Run Flow, F2, which also keeps `max_run_s` below Storms' `interval_min_s`)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| canister_carry | int, `count` | 0 to 5 | data file (2) | Canisters a run may take |
| canister_refill | float, `share` | 0.1 to 1 | data file (0.45) | Share of a tank one canister gives |
| max_health | int, `hp` | 85 to 300 | data file (Health & Damage: 100) | Full health |
| suffocate_hp_per_s | float, `hp_per_s` | 1 to 16 | data file (12) | Suffocation rate |
| max_run_s | float, `s` | 60 to 2,999 | data file (Run Flow: 900) | The longest run the game designs for |
| t_max | float, `s` | calculated | calculated | Longest a run can last, walking, every canister used without waste |

**Output Range:** 420 × 1.9 + 8.33 = **806 s (13.4 minutes)**, the 10 to 15
minute mining run of the concept when both canisters are used; under Run
Flow's `max_run_s` (900), so the check passes. With `canister_carry` 0: 428 s
(about seven minutes), the longest a run on the tank alone can last. The knob
ranges allow 120 × 1 + 85 / 16 = 125.31 s at the bottom and 1,200 × 6 + 300 /
1 = 7,500 s at the top; anything over `max_run_s` fails this check, so the
ranges are bounded by the check, not by the table. Clearing the suffocation
rate resets Health & Damage's `owed` (its R4a), so each suffocation spell can
add up to 1 hp of slack: at most (`canister_carry` + 1) / `suffocate_hp_per_s`
(0.25 s with MVP values), inside the check's margin. Sprinting only shortens a
run. Storms no longer needs this bound for its one-storm guarantee (Storms,
R9); its pacing warning reads `max_run_s`.
**Example:** raising `oxygen_tank_s` to 540 (the round-1 retest value) with 2
canisters: 540 × 1.9 + 8.33 = 1,034 s > 900: fails until Run Flow raises
`max_run_s`; at 1,200: 2,288 s, which fails against 900 and needs Asteroid
World's F1 re-run.

### F3. Canister refill

The canister_refill formula is defined as:

`n = max(1, round(canister_use_s / tick_dt_s))` ticks; on each tick of use, after F1's drain: `o' = min(oxygen_tank_s, o + q)`, with `q = canister_refill × oxygen_tank_s / n` on the first n − 1 ticks and the remainder `canister_refill × oxygen_tank_s − (n − 1) × q` on the last, so the total given is exact

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| canister_refill | float, `share` | 0.1 to 1 | data file (0.45) | Share of a tank per canister |
| canister_use_s | float, `s` | 0.1 to 3 | data file (0.8) | Time a canister takes |
| n | int, `ticks` | 1 to 180 | calculated | Ticks of use (24 at 30 Hz, 16 at 20 Hz, 48 at 60 Hz; 18 at 22 Hz, from 17.6) |
| q | float, `s` | calculated | calculated | Oxygen added on one tick of use |
| o' | float, `s` | 0 to `oxygen_tank_s` | calculated | Oxygen after the tick |

**Output Range:** one canister adds 189 s of walking (0.45 × 420) over 0.8 s,
minus the drain of those ticks, capped at full. `canister_use_s` is never 0
(its range), and `n` is at least 1. Because the cap comes after the drain, a
refill that reaches full ends the tick exactly at full.
**Example:** `o` 0 (suffocating), 30 Hz: the first tick drains nothing (already
0) and adds 7.875, so `o` = 7.875 > 0 and the suffocation rate is cleared in
that tick; after 24 ticks, `o` = 189 − 23 × 0.0333 ≈ 188.23. From `o` 100: 100
+ 189 − 24 × 0.0333 = 288.2.

### F4. The low line

The low_line formula is defined as:

`low = o ≤ oxygen_low × oxygen_tank_s`; the CI check requires `oxygen_low × oxygen_tank_s ≥ return_share_max × oxygen_tank_s + low_margin_s` (Asteroid World's walk home plus a margin)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| oxygen_low | float, `share` | 0.1 to 0.6 | data file (0.40) | Where the low warning starts |
| low_margin_s | float, `s` | 10 to 60 | data file (25) | Least time the warning must leave beyond the furthest walk home |
| return_share_max | float, `share` | 0.2 to 0.5 | data file (Asteroid World: 0.333) | The tank share that walks a full pack home from the furthest seam |

**Output Range:** the warning starts at 168 s of walking left; Asteroid World
guarantees the furthest walk home takes at most 0.333 × 420 = 139.86 s, so the
warning comes with about 28 s of margin even from the worst spot (25 s
required), enough to finish a drill, take a worse route or sprint away from
a creature for several seconds (each sprinting second costs 2.4), and far more from anywhere nearer. With
`low_margin_s` 25 the check passes for `oxygen_low` 0.40 and fails at 0.39
(163.8 < 164.86): the warning would come too close to the point of no return
(Pillar 2).
**The margin covers terrain, not hunters** (stated 2026-11-30, cross-GDD
review D2). The 25 s (about 28 s at MVP values) pays for a worse route, a
finished drill or a few seconds of sprinting. It does not pay for a full-pack
walk home from the furthest seam with a level-3 hunter chasing: sending one
away takes about 15 s of standing and drilling (Hunter Escalation F3), and a
longer chase costs more. In that worst case Asteroid World F1's "turn back
now and you will make it" can fail; whether it does in play is a first
Milestone B playtest item (decision 4). No value changes.
**Example:** `o` 170: Normal; `o` 168: Low (≤).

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
- **If oxygen is exactly at the low line** (168 s): Low (≤).
- **If Use Canister is pressed at home**: refused "Only on a run"; nothing is
  taken (Input raises the press, Oxygen refuses it).
- **If the tank is within one tick of full** (`oxygen_tank_s − o` ≤
  `tick_dt_s`): refused "Tank full"; no canister is taken, so a press on the
  tick after a run starts does not waste one.
- **If a canister lifts the tank above the low line and it drains back**: Low
  is entered again and the warning plays again (R3).
- **If the player waits for 0 before using a canister**: allowed and
  deliberate. Below 55% nothing is wasted anyway; waiting costs health (12 hp
  per second at 0) and risks death, and the reason to wait is the chance of
  extracting with the canister unspent, a Pillar 2 choice.
- **If `oxygen_tank_s` changes in a patch**: the next run starts at the new
  full value; Asteroid World's F1 and F2 here are re-run by CI.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Player Controller (6) | Hard | Sprinting flag; reads "canister in use" (no sprint) | Approved |
| Health & Damage (17) | Hard | `SetDamageRate`; `max_health` for F2 | Approved |
| Session & Authority (2) | Hard | Tick, requests | Approved |
| Game Data & Tuning (1) | Hard | `tuning.oxygen` | Approved |
| Ore & Item Economy (4), Pack (8) | Hard | `item.canister.oxygen`, `Take` | Approved / Approved |
| Input (3) | Hard | Use Canister | Approved |
| Asteroid World (16) | Soft | `return_share_max` for F4 | Approved |
| Run Flow (22) | Soft | `max_run_s` for F2's check | Approved |
| Storms (14) | Soft | `interval_min_s` for F2's longest-run check | Approved |

The systems index (Depends On re-derived 2026-11-30) lists this doc's Hard
upstream rows, matching; Soft rows are kept here only.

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

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `oxygen_tank_s` | float | 420 | 120 | 1,200 | 10 | s | live | Runs too short to reach the Deep | Runs drag; leaving is easy (round-1 retest: 540 was "leaving felt easy") | Retest round 2 |
| `sprint_oxygen_mult` | float | 2.4 | 1 | 5 | 0.1 | multiplier | live | Sprinting free | Fleeing a chase empties the tank | Prototype |
| `oxygen_low` | float | 0.40 | 0.1 | 0.6 | 0.05 | share | live | The warning comes too close to the safe point (CI fails below the walk home plus `low_margin_s`: 0.39 with MVP values) | The warning is on for half the run | F4 |
| `low_margin_s` | float | 25 | 10 | 60 | 5 | s | restart | A detour or a short sprint after the warning kills | The low line rises until the warning is ignored | F4; design review 1 |
| `suffocate_hp_per_s` | float | 12 | 1 | 16 | 1 | hp_per_s | live | Suffocation is a stroll | Death before a canister can be used (ceiling `max_health / suffocate_grace_min_s`: 16.7 at 100 hp; Health & Damage F3 fails above it) | Prototype |
| `canister_refill` | float | 0.45 | 0.1 | 1 | 0.05 | share | live | Canisters not worth their ore | One canister is a second tank | Prototype; price 0.12 runs (Crafting) |
| `canister_carry` | int | 2 | 0 | 5 | 1 | count | live | No canister runs only | Runs stretch past `max_run_s` (F2 fails at 3 with MVP values: 995 s); above `stack_max` the canisters need a second slot | F2 |
| `canister_use_s` | float | 0.8 | 0.1 | 3 | 0.1 | s | live | Instant; no chase decision | Useless in a chase | R5 |

**Interacting knobs:** `oxygen_tank_s` also moves Asteroid World's F1 (map
size) and F2's longest run against Run Flow's `max_run_s`; `oxygen_low` must
stay at or above Asteroid World's `return_share_max` plus `low_margin_s` (F4); `suffocate_hp_per_s` with Health & Damage's `max_health`
sets the suffocation time (Health & Damage F3).

### Knobs owned elsewhere (pointed to)

- `max_health`, `suffocate_grace_min_s` (Health & Damage).
- `return_share_max` (Asteroid World).
- `max_run_s` (Run Flow), which Run Flow keeps below Storms' `interval_min_s`.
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
| Enter Low | Ring turns magenta, breaks into segments, warning triangle appears; slow pulse (≤ 2 per second) | One warning tone on each entry, then a slow, tight breath every few seconds |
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
  tank, states per Visual/Audio; Health & Damage's inner arc inside it; a small
  tick on the ring at the low line (`oxygen_low`) so the line is seen coming
  while Normal.
- **Canister count and preview** beside the ring: a canister icon with the
  count carried and the bound key's name (Input; "Q" by default), and, whenever
  a canister is carried and the tank is not full, a faint mark on the ring
  showing where one canister would fill it to (Run HUD F1); hidden while
  Refilling, when the fill itself shows it.
- **Refusals** on the feedback line: "Only on a run", "Tank full", "No
  canister", "Already in use".
- **Launch prompt** (Run Flow): canisters carried, and the refusal "Take at
  most `canister_carry` canisters".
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
| `interval_min_s` | [storms.md](storms.md) | F3 | F2 |
| `max_run_s`, the launch check, `ResetForRun` | [run-flow.md](run-flow.md) | R3, R4, R13, F2 | R1, R6, F2 |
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
2. **GIVEN** a 30 Hz fixed tick and a full tank, walking or standing,
   **THEN** it reaches 0 on tick 12,600 ±1; sprinting the whole time, on tick
   5,250 ±1. *(Logic)*
3. **GIVEN** two players with the same `o`, one on safe ground and one not,
   **WHEN** one walking tick runs, **THEN** both lose the same amount (±0.001 s).
   *(Logic)*
4. **GIVEN** a 30 Hz tick and `o` 168.02, **WHEN** one walking tick takes it to
   167.987, **THEN** Low begins that tick with one warning event; a tank set to
   exactly 168 is already Low (the test compares `o` with `oxygen_low ×
   oxygen_tank_s`, computed once). *(Logic)*
5. **GIVEN** `oxygen_low` 0.39 in a test set with `return_share_max` 0.333 and
   `low_margin_s` 25, **WHEN** CI runs, **THEN** it fails naming `oxygen_low`,
   `return_share_max` and `low_margin_s`; with the MVP values it passes.
   *(Logic)*
6. **GIVEN** a fake Health & Damage, **WHEN** `o` reaches 0, **THEN**
   `SetDamageRate(playerId, 12, suffocation)` is called exactly once over the
   following Empty ticks; **WHEN** a canister tick raises `o` above 0, **THEN**
   `SetDamageRate(playerId, 0, suffocation)` is called in that tick. *(Logic)*
7. **GIVEN** a 30 Hz tick, `o` 100 and 2 canisters, **WHEN** Use Canister is
   pressed, **THEN** one canister is taken at once, and after exactly 24 ticks
   `o` = 288.2 ±0.001 (100 + 189 − 24 × 1/30); a second press during the use is
   refused "Already in use". *(Logic)*
8. **GIVEN** a 30 Hz tick and `o` 400, **WHEN** a canister is used, **THEN**
   `o` ends the 24th tick at exactly 420 and the canister is spent; at 420, or
   within one tick of drain of it, the press is refused "Tank full" and nothing
   is taken. *(Logic)*
9. **GIVEN** no canister in the pack, **WHEN** Use Canister is pressed,
   **THEN** "No canister" is shown and no `Take` call is made. *(Logic + UI)*
10. **GIVEN** a canister in use, **THEN** sprint and drilling are refused or
    held until it ends; walking continues. *(Integration with Player
    Controller and Mining)*
11. **GIVEN** a pack with `canister_carry` + 1 canisters, **WHEN** launch is
    requested, **THEN** Run Flow refuses "Take at most `canister_carry`
    canisters" (3 and "2" with MVP values). *(Integration with Run Flow)*
12. **F2. GIVEN** the MVP values, **THEN** CI prints `t_max` 806.33 s and passes
    against Run Flow's `max_run_s` 900; a test set with `oxygen_tank_s` 540
    (`t_max` 1,034 s) fails, naming `t_max`, `max_run_s` and Run Flow F2.
    *(Logic)*
13. **GIVEN** a player suffocating from full health with no canister, **THEN**
    they die after 8.33 s with cause "suffocation". *(Integration with Health
    & Damage)*
14. **GIVEN** retained screenshots in `production/qa/evidence/` at Normal
    (with the low-line tick and the preview mark), Low and Empty, **THEN** the
    ring is Haze Sky; magenta, segmented, with the triangle; empty with the
    triangle and darkened edges; lead sign-off. A data check confirms every
    configured pulse period for Low and Empty is at least 0.5 s. *(UI + Visual)*
15. **GIVEN** the sprinting flag goes true at tick T, **THEN** the sprint
    breathing event is raised at tick T and stops at the first tick the flag is
    false *(Logic)*; that the sound is heard at once is a documented playtest
    note *(Audio)*.
16. **GIVEN** no run (at home), **WHEN** Use Canister is pressed, **THEN** it is
    refused "Only on a run" and no `Take` call is made. *(Logic)*
17. **GIVEN** a canister in use at tick 10 of 24, **WHEN** the player dies,
    **THEN** no further oxygen is added and the canister is not returned;
    **WHEN** instead the run ends at tick 10, **THEN** the use stops, the state
    is None and the ring is hidden. *(Logic)*
18. **GIVEN** a canister in use, **WHEN** damage is applied or the pack is
    dropped, **THEN** the refill completes all 24 ticks. *(Logic)*
19. **GIVEN** the session Frozen for 300 ticks, with or without a canister in
    use, **THEN** `o` and the refill's progress are unchanged. *(Logic)*
20. **GIVEN** Low, **WHEN** a canister raises `o` above 168 and it then drains
    to 168, **THEN** a second warning event is raised. *(Logic)*
21. **GIVEN** run 1 ended Low with a canister in use, **WHEN** run 2 starts,
    **THEN** `o` = 420, Normal, no use in progress; and no save file written
    at any point holds an oxygen value. *(Logic)*
22. **GIVEN** a canister accepted, **THEN** the canister-in-use flag is true for
    exactly 24 ticks at 30 Hz and false after. *(Logic; the sprint and drill
    refusals themselves are tested in Player Controller and Mining, AC 10)*

**Playtest questions:** does the low warning feel like the moment to turn
back, with time to spare? Does a run with canisters last 10 to 15 minutes, and
does a run on the tank alone (about six to seven minutes) feel too short?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Run Flow enforces `canister_carry` at launch and can take F2's 806 s as its `max_run_s` (Storms' provisional 900 is safe). | Run Flow (22) | Run Flow design doc |
| 2 | Does a canister also need a world-space look (the player holding it), or is the helmet puff enough? | art-director | Asset spec |
| 3 | Gear tiers (Tier 1a) may add bigger tanks; F2 and Asteroid World's F1 must be re-run for each. | Tools & Gear | Tier 1a |
| 4 | Whether low oxygen should also slow the player (prototype: no). Not in the MVP. | game-designer | First Milestone B playtest |
| 5 | Co-op (Full Vision, Co-op Sessions #32): teammates could hand canisters over on a run, so the launch check alone would not bound F2. Count canisters used per player per run (`canisters_used ≤ canister_carry`) when crews are designed, and say how one player's suffocation affects the others. | game-designer | Co-op Sessions design doc |
| 6 | The concept gives mining runs 10 to 15 minutes; a run on the tank alone lasts at most about seven (F2). Kept on purpose (540 s "felt easy" in the round-1 retest); the designer confirms, or the tank is retuned. **Decided 2026-11-30 by the designer: kept; canisters stretch a run.** | designer | Done |
| 7 | The alternative to raising `oxygen_low` to 0.40: keep 0.35 and lower Asteroid World's `return_share_max` to about 0.27 (a smaller map). Asteroid World's decision if the designer prefers it. **Decided 2026-11-30 by the designer: `oxygen_low` stays 0.40; Asteroid World keeps its size.** | designer, Asteroid World | Done |
| 8 | Keep `o` as an integer (for example thousandths of a second, as Health & Damage keeps `owed`) for exact tests, or keep float seconds with the ACs' tolerances. | lead-programmer | **Decided 2026-11-30 by ADR-0005 (D7): integer `o_mt`, thousandths of a tick; seconds are display only (F1).** |
| 9 | Whether the ring should also mark the walk-home share from the player's position (from Asteroid World's routes), with the fixed low line as the backstop. **Decided 2026-12-01 by the designer: no walk-home mark in the MVP** (`design/ux/hud.md` HD9); revisit with Milestone B playtest evidence. | game-designer, ux-designer | Done for the MVP |
| 10 | Whether a canister should sit in the pack at all on a 2-canister run that always pays back its ore (Crafting's price check: 0.12 runs each). | economy-designer | Crafting / Economy pacing report |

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

### Decisions taken in design review 1 (2026-11-29, autonomous mode)

1. **Low line raised from 35% to 40%**, with a `low_margin_s` (25 s) knob and a
   CI check that the warning leaves at least that much beyond the furthest walk
   home (creative-director, game-designer). *Major.* Alternative left to the
   designer: a smaller Asteroid World (Open Questions, 7).
2. F2's CI check retargeted from Storms' `interval_min_s` to Run Flow's
   `max_run_s`.
3. Each tick: drain, then refill, then the cap; a canister's ticks are
   `round(canister_use_s / tick_dt_s)` with the remainder on the last.
4. Use Canister refused "Only on a run" at home; "Tank full" within one tick
   of drain of full.
5. The warning replays on every entry into Low.
6. `suffocate_hp_per_s` capped at 16.
7. The key shown is the bound key; the low line gets a tick on the ring.

### Decisions by the designer (2026-11-30, Milestone B reviews)

1. **Oxygen alone lasts about seven minutes, kept**; canisters stretch a run
   (F2; Open Questions, 6).
2. **The low oxygen line stays at 0.40** (design review 1's decision 1
   confirmed; no value change; Open Questions, 7).
3. Whether `o` is stored as whole numbers is deferred to architecture (Open
   Questions, 8).
4. Decided 2026-11-30 (designer's standing approval, cross-GDD review D2):
   **the low-line margin is sized for terrain, not for a hunter chase** (F4).
   First Milestone B playtest criterion: from the furthest seam with a full
   pack and one level-3 hunter chasing, a player who turns back at the low
   warning reaches the ship. If not, retune `low_margin_s` or `oxygen_low`
   then; no value changes now.
