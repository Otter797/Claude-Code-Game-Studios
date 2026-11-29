# Health & Damage

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-29 (later-tier additions requested by Farming, Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: a CI-enforced one-hit cap so death needs at least two hits (R6, F2), a suffocation floor long enough to use a canister (F3), health always visible with a hit-direction cue and a low-health cue a hit or two before death (R7, F4). Pillar 3 by no regeneration and no healing during a run (R8) and death costing everything carried through Run Flow (R5). No anti-pillar touched. Looked hardest for a softened loss: health resets at the next run, which is a fresh attempt, not a softening; the cost of death is the haul. Flagged for Hunter Escalation: its prototype scaling breaks the cap at tier 5 (Open Questions, 2).

## Summary

Health & Damage is the player's health on a run (100, full at every run start,
never regenerating) and the single path by which creatures, hunters and
suffocation hurt or kill them. It applies damage in tick order, raises one
death with its cause, and guarantees by a build check that no single hit takes
more than half of full health, so every death follows hits the player saw. It
exists so the run's danger is countable and its losses are real.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Session & Authority, Game Data & Tuning`

## Overview

Health & Damage is the player's health on a run and the one path by which
anything hurts or kills them. Each player has health from 0 to `max_health`
(100). Creature bites, a spitter's splash and suffocation all reach health the
same way: their owner (Creature AI, Hunter Escalation, Oxygen) asks this
system to apply a damage amount with a cause, on the host. When health reaches
0 the player is dead, once, with the cause recorded; Run Flow then ends the run
and everything carried is lost (Pillar 3). Health is full at the start of every
run, never regenerates during one, and does not exist at home, where nothing
can hurt the player (Storms, R10).

The system owns the health number, the order damage is applied in, the death
event and its cause, the rule that no single hit can take more than half of
full health, and the hit and low-health signals that Run HUD, Visual Feedback &
Lighting and Audio turn into what the player sees and hears. It owns no damage
values: each source owns its own (Creature AI the bite, Oxygen the suffocation
rate). It is small on purpose (the systems index sizes it S): Oxygen kills
through it so there is one death path (TD-SYSTEM-BOUNDARY), and melee combat
(Full Vision) will reuse it.

## Player Fantasy

**Every hit is a warning you can still act on.** A burrower's bite lands, the
screen edge points to where it came from, the inner ring of the oxygen readout
drops by a fifth, and the player knows exactly how many more they can take.
They sprint for the ship with the pack full and two bites' worth of health
left, and they make it, or they do not, and either way they knew.

*Pillar 2*: "Danger is always readable and can be scouted before it is
lethal." No single hit takes more than half of full health, so death is always
the end of a sequence the player saw, never one surprise.
*Pillar 3*: "Debating softening a loss to match the art or keeping the sting,
this pillar picks the sting." Health does not come back during a run; damage
taken early is carried all the way home.

Specialist lens (creative direction, in-session; framing **Direct**, the
recommended option for a Gameplay system). Three framings were weighed:

1. **"Every hit is a warning"** (chosen): damage as information. Asks of the
   design: a one-hit cap, a hit direction cue, health always visible.
2. **"Fragile explorer"**: a few hits kill, so the player sneaks. Rejected as
   the lead: with no weapons in the MVP, it would push the player to avoid
   every den and flatten "one more seam"; its good part survives as health
   that never regenerates.
3. **"Tough suit"**: health is plentiful and oxygen is the clock. Rejected:
   creatures would stop being a threat, against the retest's finding that the
   drill stun alone made the designer wary (a good tension).

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Gameplay, *Combat, damage, health* row: game-designer primary;
systems-designer (formulas), ai-programmer (enemy damage) and art-director
(hit feedback) supporting. The systems index assigns systems-designer.

- **game-designer.** Health is the second clock of a run, next to oxygen, and
  it only goes down. Its job is to make "how much more can I take?" always
  answerable. Warns: regeneration would let a player wait out danger,
  removing the cost of being hit.
- **systems-designer.** One entry point, `Damage`, applied in a fixed order
  inside the tick; one death event; integer health so tests are exact. A CI
  check on every damage source against the one-hit cap.
- **ai-programmer.** Creatures need a clean hit result (applied, refused
  because dead or safe) and the direction to the target for their own
  behaviour; hunters scale their bite, so the cap must hold at the highest
  tier.
- **art-director.** The art bible's run HUD has four elements and no health
  bar (Section 7). Hit feedback uses the warning chevron at the screen edge
  (triangles and chevrons are warnings only, Section 3) and a short shake;
  low health greys the screen edges, never magenta (magenta is for living
  threats and low oxygen).

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) a separate health bar (a fifth HUD element) or health as the
inner arc of the oxygen ring: **the inner arc**, so the art bible's four
elements hold (chosen; Run HUD and the art bible confirm); (b) health
regenerating slowly or never during a run: **never** (chosen); (c) a one-hit
cap or none: **a cap at half of full health** (chosen); (d) fall damage:
**none** (Player Controller's choice A stands; Asteroid World has no falls).

**R1. Health.** Each player on a run has `hp`, an integer from 0 to
`max_health` (100, `tuning.health_and_damage`). It is Simulation state on the
host (ADR-0001), published to that player's client and, in co-op later, to
teammates. Integer health makes every damage test exact; damage amounts are
integers too (Game Data & Tuning's `hp` unit).

**R2. Health exists only on a run.** When Run Flow starts a run,
`ResetForRun(playerId)` sets `hp` to `max_health`. At home there is no health:
no system at home deals damage (storms never hurt the player, Storms R10;
there is no fall damage, Player Controller), and a `Damage` call while the
session is At Home is refused and logged. Health is never saved: a run is not
saved mid-way (Save & Load), and the next run starts full.

**R3. Damage.** `Damage(playerId, amount, cause)` is the one way anything
reduces health, called on the host by the source's owner:

- `amount` is a positive integer (`hp`); 0 or less is Malformed and refused.
- `cause` carries a kind (`bite`, `splash`, `suffocation`; more later), the
  source's definition id (`creature.burrower`, `tuning.oxygen`) and, for
  creatures, the source's position (for the direction cue, R7).
- The source decides whether it hits (reach, wind-up, splash radius, oxygen at
  0); this system only applies the result.

**R4. Order inside a tick.** Damage is applied in the order the calls arrive
during the tick (sources run in Session & Authority's fixed system order).
Each call: if the player is dead, it is ignored (R5); else `hp = max(0, hp −
amount)` (F1). Every applied call raises a **Damaged** event (amount, cause,
`hp` after). Damage is never queued to a later tick.

**R4a. Damage over time.** A continuous source (suffocation) does not call
`Damage` with fractions. It sets `SetDamageRate(playerId, hp_per_s, cause)`
and clears it with rate 0. Each tick this system adds `rate × tick_dt_s` to the
player's owed amount and applies its whole part as one `Damage` call with that
cause, keeping the remainder (F3). The owed amount resets when the rate is
cleared or the run ends, so a brief dip to 0 oxygen never leaves hidden damage
waiting.

**R5. Death.** The call that brings `hp` to 0 makes the player **Dead** and
raises one **Died** event with that call's cause (the cause shown on the death
screen: "Killed by a burrower", "Suffocated"). A dead player takes no more
damage, has no health to restore during the run, and stays dead until the run
ends: Player Controller stops their input (its R10), Run Flow ends the run as
a death, and carried items are lost (Run Flow, Pack, Tools & Gear). In solo
there is no revive; co-op's downed-and-revived state is reserved for Tier 2a
and would sit between Alive and Dead here.

**R6. The one-hit cap.** No single damage call may exceed `one_hit_max_share`
(0.5) of `max_health`. This is checked at build time, not clamped at run time:
a CI check reads every damage source's largest possible single amount
(Creature AI's bites and splashes; Hunter Escalation's bite at its highest
tier) and fails the build if any exceeds 50 hp. Suffocation is not one hit: it
is checked by F3. So a player at full health always survives at least two
hits, and death always follows a hit the player felt (Pillar 2).

**R7. Signals for presentation.** This system publishes, per player:

- the health share `hp / max_health` (F4);
- **Damaged** events with the amount, cause kind and the direction from the
  player to the source (when the cause has a position);
- **Low health**: true while the share is at or below `low_health_share`
  (0.3), with its moment of entry;
- **Died** with its cause.

Run HUD shows the health share as the inner arc of the oxygen ring (Open
Questions, 1); Visual Feedback & Lighting and Audio make the hit and
low-health cues (Visual/Audio). Health is always visible on a run.

**R8. No healing in the MVP.** Nothing restores health during a run: no
regeneration, no medkits, and an oxygen canister restores oxygen only
(Oxygen). `Heal(playerId, amount, cause)` is reserved in the interface for
later items (Tier 1a gear) and is not called by any MVP system.

**R9. Safe ground.** This system does not special-case the landing area:
creatures cannot reach it (Creature AI, Asteroid World R5), and whether
suffocation can happen there is Oxygen's decision. A damage call for a player
on safe ground is applied like any other and logged in development builds, so
a source that breaks the safe rule is visible.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Fed runs (Alpha; Farming R9, F3).** `ResetForRun(playerId, fed_hp)` sets
  `hp` to `max_health + fed_hp` (0 when not fed; at most 0.5 × `max_health`).
  The share `hp / max_health` may exceed 1; the one-hit cap (R6) and the
  low-health threshold (R7) stay against `max_health`. R8 is unchanged:
  nothing restores health during a run, including health above 100.
- **New causes (Tier 2b and 3).** `bolt` (a warden's stun bolt), and on
  planets `swing`, `lunge`, `sweep`, `slam` and `charge`, each with the
  source's position. Every source is in the cap check (R6): the largest is the
  titan's slam at 45 hp.

### States and Transitions

Per player, during a session:

| State | Meaning | Damage | Health shown |
|---|---|---|---|
| **None** | At home, or not in a run | Refused (logged) | No |
| **Alive** | On a run, `hp` > 0 | Applied | Yes, as the inner arc |
| **Low** (sub-state of Alive) | `hp / max_health` ≤ `low_health_share` | Applied | Yes, with the low-health cues |
| **Dead** | `hp` reached 0 this run | Ignored | The arc empty; the HUD drains to grey with the world (art bible, Section 7) |

| From | To | Trigger |
|---|---|---|
| None | Alive | Run Flow starts a run (`ResetForRun`: `hp` = `max_health`) |
| Alive | Low | A Damaged event leaves the share at or below `low_health_share` |
| Low | Alive | Only through `Heal` (none in the MVP), so not in the MVP |
| Alive or Low | Dead | A damage call brings `hp` to 0 (Died raised once) |
| Alive, Low or Dead | None | Run Flow ends the run (extraction, death or abandon) |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Session & Authority (2) | In | The tick and its fixed system order; host-only calls; the session state (At Home refuses) | Session & Authority |
| Game Data & Tuning (1) | In | `tuning.health_and_damage`; the `hp` and `hp_per_s` units | GDT owns the format |
| Creature AI (20) | In (calls) | `Damage` for bites and splashes, with the creature's position; reads the result and `IsDead` | This system owns `Damage`; Creature AI owns when and how much |
| Hunter Escalation (23) | In (calls) | `Damage` for hunter bites (its scaled amounts); the CI check reads its highest tier | Hunter Escalation owns the scaling |
| Oxygen (19) | In (calls) | `SetDamageRate` while oxygen is 0 (suffocation, R4a); F3's check reads its rate | Oxygen owns the rate (one death path: TD-SYSTEM-BOUNDARY) |
| Run Flow (22) | Both | In: `ResetForRun` at run start; run end. Out: Died with its cause | Run Flow ends the run and owns what is lost |
| Player Controller (6) | Out | Dead (input stops, the body still falls) | Player Controller |
| Run HUD (24) | Out | Health share, low-health flag, Damaged events, Died | Run HUD owns the look |
| Visual Feedback & Lighting (25), Audio (26) | Out | Damaged with direction, low health, Died | Presentation |
| Melee Combat & Bosses (34) | Out (Full Vision) | The same `Damage` entry point for future weapons and bosses | This system |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable run at its minimum, maximum and 0. Values from
`tuning.health_and_damage` unless a row names another owner. No feedback loop:
health only goes down during a run.

### F1. Applying damage

The apply_damage formula is defined as:

`hp' = max(0, hp − amount)`; the player is Dead when `hp'` = 0

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| hp | int, `hp` | 0 to `max_health` | calculated | Health before the call |
| amount | int, `hp` | 1 to `one_hit_max_share × max_health` | calculated (the source) | Damage of this call |
| max_health | int, `hp` | 20 to 300 | data file (100) | Full health |
| hp' | int, `hp` | 0 to `max_health` − 1 | calculated | Health after |

**Output Range:** 0 to 99 with MVP values. `amount` 0 or negative is refused
(Malformed, R3); an `amount` larger than `hp` gives 0, never a negative
health. A call on a dead player changes nothing (R5).
**Example:** `hp` 56, a burrower bite of 22: 34. `hp` 12, a spitter splash of
18: 0, Dead, cause "splash, creature.spitter".

### F2. Hits to die (design check)

The hits_to_die formula is defined as:

`n = ceil(max_health / amount)`; the CI check requires `amount ≤ one_hit_max_share × max_health` for every source, so `n ≥ 2`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| amount | int, `hp` | 1 to 300 | data file (Creature AI's definitions; Hunter Escalation's scaled bites) | The largest single hit a source can deal |
| one_hit_max_share | float, `share` | 0.2 to 1 | data file (0.5) | Most of full health one hit may take |
| n | int, `count` | 2 and up | calculated | Hits from full health to death |

**Output Range:** with the prototype's values (provisional until Creature AI
and Hunter Escalation are designed): burrower bite 22 → **5 hits**; spitter
splash 18 → **6 hits**; a hunter at tier k biting `round(22 × (1 + 0.3 k))`
(prototype's `hunter_bite_step`) → tier 1: 29 (4 hits), tier 2: 35 (3), tier 3:
42 (3), tier 4: 48 (3), **tier 5: 55, fails the cap**. So hunter tiers above 4
need a smaller step or a cap on the bite (Open Questions, 2). With
`one_hit_max_share` 1 the cap is off and a single hit could kill from full;
its minimum, 0.2, would forbid the prototype's burrower (22 > 20).
**Example:** a new creature with a 60 hp lunge fails the build: "creature.x
lunge 60 > 50 (one-hit cap)".

### F3. Damage over time (suffocation)

The damage_rate formula is defined as:

`owed' = owed + rate × tick_dt_s`; `amount = floor(owed')`; `owed = owed' − amount`; one `Damage(amount)` when `amount ≥ 1`. The design check requires `t_full = max_health / rate ≥ suffocate_grace_min_s`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| rate | float, `hp_per_s` | 0 to 100 | data file (Oxygen: suffocation, prototype 12) | Damage per second while set |
| tick_dt_s | float, `s` | 1/60 to 1/20 | calculated (Session & Authority: 1 / `tick_rate_hz`, default 1/30) | One tick |
| owed | float, `hp` | 0 to under 1 | calculated | Damage accumulated but not yet applied |
| suffocate_grace_min_s | float, `s` | 3 to 20 | data file (6) | Shortest time from full health to death by a rate |
| t_full | float, `s` | calculated | calculated | Time to die from full health at this rate |

**Output Range:** at 12 hp/s and 30 ticks per second, 0.4 hp per tick: 1 hp is
applied every 2 or 3 ticks, and a player at full health dies after 8.33 s
(250 ticks) at 0 oxygen, more than the 6 s floor, long enough to use a
canister (Oxygen). Rate 0 clears the source and resets `owed` to 0 (R4a). A
rate that makes `t_full` under 6 s fails the build (at 100 hp: any rate over
16.7 hp/s).
`owed` is kept as an integer count of thousandths of an hp, with each tick's
step `round(rate × 1000 × tick_dt_s)` (400 at 12 hp/s and 30 Hz), so sums are
exact and tests never depend on floating-point rounding.
**Example:** `owed` 0.8, a tick adds 0.4: 1.2 → applies 1, keeps 0.2.

### F4. Health share and low health

The health_share formula is defined as:

`share = hp / max_health`; `low = share ≤ low_health_share`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| hp | int, `hp` | 0 to `max_health` | calculated | Current health |
| max_health | int, `hp` | 20 to 300 | data file (100) | Full health |
| low_health_share | float, `share` | 0.1 to 0.6 | data file (0.3) | Where the low-health cues start |
| share | float, `share` | 0 to 1 | calculated | What Run HUD draws as the inner arc |

**Output Range:** 0 to 1. At 100 hp, low starts at 30 hp: one burrower bite
(22) or one splash (18) from there leaves the player with one or two more
hits, so the cue says "next hit or two kills you" (with F2's values). At 0 the
player is dead and the low flag no longer matters. `max_health` is never 0
(its range).
**Example:** 34 hp: 0.34, not low; a bite takes it to 12: 0.12, low.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If two damage calls in one tick together exceed the remaining health**:
  they apply in order; the one that reaches 0 is the cause of death; the later
  ones are ignored (R4, R5).
- **If a lethal hit and an extraction land in the same tick**: this system
  only applies damage in the order called; which wins is Run Flow's rule (Open
  Questions, 3; recommended: the request that arrived first in the tick wins,
  as Session & Authority processes them in order).
- **If damage arrives while the session is paused or Frozen**: it cannot; the
  tick does not run (Session & Authority). A rate set before the pause resumes
  with the tick.
- **If a `Damage` call arrives At Home**: refused and logged (R2); nothing at
  home deals damage.
- **If `amount` is 0, negative or not an integer**: refused as Malformed (R3);
  the source has a bug, the player sees nothing.
- **If a source deals more than the one-hit cap at run time** (a data patch
  that slipped past CI): the call is applied as given and an error is logged;
  the cap is a build check, not a run-time clamp, so a broken value is visible
  rather than silently softened.
- **If oxygen refills (canister) while suffocating**: Oxygen clears the rate;
  `owed` resets to 0 (R4a), so no hidden damage follows.
- **If the player is dead and the rate is still set**: ignored (R5); Run Flow
  ends the run.
- **If the player extracts with 1 hp**: the run is a success; health is not
  saved, and the next run starts at 100 (R2). No penalty carries home.
- **If a creature hits a player on safe ground** (a Creature AI bug): applied
  and logged in development builds (R9).
- **If a teammate (co-op, later) is hit**: per-player health; each player's
  events go to their client and teammates; nothing here changes for co-op
  except the reserved downed state (R5).
- **If the player abandons the run (quit or crash) with low health**: nothing
  is kept; Save & Load resolves the run as lost (ADR-0002).
- **If `max_health` is changed between runs** (a patch): the next run starts
  at the new value; nothing is stored to migrate.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Session & Authority (2) | Hard | The tick, its order and `tick_dt_s`; host-only calls; session state | In Review |
| Game Data & Tuning (1) | Hard | `tuning.health_and_damage`; `hp` and `hp_per_s` units | In Review |

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs from this system |
|---|---|---|
| Oxygen (19) | Hard | `SetDamageRate` for suffocation (the one death path) |
| Creature AI (20) | Hard | `Damage` for bites and splashes; `IsDead` |
| Hunter Escalation (23) | Hard | `Damage` for hunter bites; the one-hit cap it must respect |
| Run Flow (22) | Hard | `ResetForRun`; Died with its cause |
| Run HUD (24) | Hard | Health share, low flag, Damaged, Died |
| Player Controller (6) | Soft | Dead (its R10) |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Hit direction, low health, death |
| Melee Combat & Bosses (34) | Hard (Full Vision) | The same entry point |

Player Controller, Game Data & Tuning and Session & Authority already name
this system; the undesigned downstream systems must when written.

## Tuning Knobs

### This system's tuning set: `tuning.health_and_damage`

| Knob | Type | Default | Min | Max | Step | Unit | Reload | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `max_health` | int | 100 | 20 | 300 | 5 | hp | build | A couple of bites kill; every den is avoided | Creatures stop mattering; the walk back is safe | Prototype value; 5 burrower bites |
| `one_hit_max_share` | float | 0.5 | 0.2 | 1 | 0.05 | share | build | Creatures must hit for tiny amounts | One-shot deaths (Pillar 2) | F2: always at least two hits |
| `low_health_share` | float | 0.3 | 0.1 | 0.6 | 0.05 | share | live | The cue comes after the last safe hit | The cue is on half the run and stops meaning anything | F4: a hit or two left |
| `suffocate_grace_min_s` | float | 6 | 3 | 20 | 1 | s | build | Suffocation kills before a canister can be used | (only a floor) | F3 |
| `hit_cue_s` | float | 0.6 | 0.3 | 1.5 | 0.1 | s | live | The direction cue is missed | It lingers past the next hit | Visual/Audio |

**Interacting knobs:** `one_hit_max_share` and `max_health` together set the
largest allowed hit (50 hp); raising `max_health` loosens the cap for every
source. `low_health_share` should stay above one typical hit's share (0.22) so
the cue comes before the last hit.

### Knobs owned elsewhere (pointed to, not duplicated)

- Bite, splash and their timing (Creature AI's `creature.*` definitions).
- Hunter bite scaling (Hunter Escalation).
- Suffocation rate and oxygen values (Oxygen).
- `tick_rate_hz` (Session & Authority).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Sections 3, 4 and 7).

**Art bible principles that apply:** triangles and chevrons are warnings only
(Section 3); magenta for the living threat and low oxygen only (Section 4); "On
death the HUD drains to grey with the world" and death is "Blunt loss, no
softening" (Sections 2 and 7); the low-oxygen pulse no faster than about twice
a second (Section 7, UX view), applied to health too.

| Event | Visual | Audio |
|---|---|---|
| Damaged (with a source position) | A magenta chevron at the screen edge pointing to the source for `hit_cue_s`; a short camera kick (removed by Reduce motion); the inner arc drops at once | A hit thud with a suit crackle; louder for bigger hits |
| Damaged (suffocation) | No chevron; the arc ticks down; the oxygen ring's own low cues are already showing | A choking breath every few seconds (Oxygen and Audio) |
| Low health | Screen edges grey and slightly blurred (desaturation, not magenta), deepening as health falls; a thin crack line on the helmet's edge | A slow heartbeat, no faster than about twice a second |
| Died | Colour drains to grey in about a second; the dropped pack is the last colour, then goes out (art bible, Section 2) | Silence after one muffled impact |

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:health-and-damage` to produce
> per-asset visual descriptions, dimensions, and generation prompts from this
> section.

## Game Feel

- **The hit lands in the frame it happens.** The arc, chevron and sound start
  in the frame the client receives the Damaged event; in solo that is the same
  frame as the host's tick or the next.
- **Weight without stun.** A hit never takes control away: no knockback, no
  stagger, no slowed movement from damage in the MVP. The camera kick is under
  0.15 s and small. Fleeing must always be possible (Player Controller's escape
  targets).
- **Countable.** A player should be able to say "two more bites" from the arc
  alone; the arc is drawn in segments of one burrower bite's width as a
  reading aid (Run HUD decides; playtest).
- **Budget.** Health and damage logic cost under 0.01 ms per tick on the host.

## UI Requirements

- **Health arc** (Run HUD): the inner arc of the oxygen ring, cream, always
  visible on a run, draining with F4's share; never colour alone (its length
  is the information). Needs the art bible's and Run HUD's agreement (Open
  Questions, 1).
- **Hit direction chevron** at the screen edge (Visual/Audio).
- **Death screen** (Run Flow): the cause in plain words ("Killed by a
  burrower", "Suffocated") with what was lost, in grey.
- **Accessibility:** low health shown by arc length, edge desaturation and
  heartbeat, not by colour alone; the camera kick follows Reduce motion.

> **📌 UX Flag — Health & Damage**: include the health arc, the hit chevron
> and the death cause when `/ux-design` runs for the Run HUD
> (`design/ux/hud.md`) and the death screen, **before** writing epics.

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Tick, fixed order, `tick_rate_hz`, host authority, Malformed | [session-and-authority.md](session-and-authority.md) | R5, R7, F1 | R1, R3, R4, F3 |
| `hp`, `hp_per_s` units; `max_health` landing in `tuning.health_and_damage` | [game-data-and-tuning.md](game-data-and-tuning.md) | R5, prototype values table | R1, Tuning Knobs |
| Dead stops input; no fall damage (choice A) | [player-controller.md](player-controller.md) | R10, Core Rules | R5, tensions |
| Storms never hurt the player | [storms.md](storms.md) | R10 | R2 |
| Safe ground | [asteroid-world.md](asteroid-world.md) | R5 | R9 |
| Prototype bite, splash and suffocation values | [REPORT.md](../../prototypes/star-haul/REPORT.md) | Tension Retest; `config.js` | F2, F3 |
| One death path; Oxygen kills through this system | [systems-index.md](systems-index.md) | TD-SYSTEM-BOUNDARY | Overview |
| HUD elements, chevrons, death look | [art bible](../art/art-bible.md) | Sections 2, 3, 4, 7 | Visual/Audio |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`). Most are automated
(*Logic*); feel and look need a capture or playtest.

1. **GIVEN** a run starts, **WHEN** `ResetForRun` runs, **THEN** `hp` = 100 and
   the state is Alive. *(Logic)*
2. **GIVEN** the session At Home, **WHEN** `Damage(p, 10, bite)` is called,
   **THEN** it is refused, logged, and nothing changes. *(Logic)*
3. **GIVEN** `hp` 56, **WHEN** `Damage(p, 22, bite burrower)`, **THEN** `hp` = 34
   and one Damaged event carries 22, the cause and the direction to the
   creature. *(Logic)*
4. **GIVEN** `Damage` with amount 0, −5 or 2.5, **THEN** each is refused as
   Malformed. *(Logic)*
5. **GIVEN** `hp` 30, **WHEN** two calls of 18 and 22 arrive in one tick,
   **THEN** after the first `hp` = 12, the second brings it to 0, Died is raised
   once with the 22 hp bite as cause, and a third call that tick is ignored.
   *(Logic)*
6. **GIVEN** a dead player, **WHEN** any damage or rate is applied, **THEN**
   nothing changes and no event is raised. *(Logic)*
7. **GIVEN** every `creature.*` definition and Hunter Escalation's highest
   tier, **WHEN** the CI check runs, **THEN** no single hit exceeds 50 hp; a test
   definition with a 60 hp lunge fails naming it; a hunter tier 5 at the
   prototype's step (55) fails. *(Logic)*
8. **GIVEN** `SetDamageRate(p, 12, suffocation)` at 30 ticks per second from
   100 hp, **THEN** the player dies after 250 ticks (8.33 s), every applied
   call is a whole number, and the summed damage is exactly 100. *(Logic)*
9. **GIVEN** a rate set for 40 ticks then cleared (owed 0.0 to 0.99 at the
   time), **WHEN** it is set again, **THEN** `owed` starts at 0. *(Logic)*
10. **GIVEN** a suffocation rate of 20 hp/s in data, **WHEN** CI runs, **THEN**
    it fails (`t_full` 5 s < 6 s). *(Logic)*
11. **GIVEN** `hp` 34, **WHEN** a 22 bite lands, **THEN** the share is 0.12 and
    Low becomes true with its moment of entry; at 31 it is not low, at 30 it
    is. *(Logic)*
12. **GIVEN** a player extracts with 1 hp, **WHEN** the next run starts,
    **THEN** `hp` is 100 and nothing about health was saved. *(Integration
    with Run Flow and Save & Load)*
13. **GIVEN** a burrower bite from behind-left, **WHEN** the frame is captured,
    **THEN** a magenta chevron points behind-left, the inner arc has dropped
    by 22%, and with Reduce motion on no camera kick plays. *(UI + Visual)*
14. **GIVEN** low health, **WHEN** captured and recorded, **THEN** the screen
    edges are grey (no magenta added by health), and the heartbeat repeats no
    faster than twice a second. *(Visual)*
15. **GIVEN** the player dies to suffocation, **WHEN** the death screen shows,
    **THEN** it reads "Suffocated"; to a burrower, "Killed by a burrower".
    *(Integration with Run Flow)*
16. **GIVEN** a hit, **WHEN** the player presses Move the same frame, **THEN**
    movement is unchanged (no knockback or slow from damage). *(Logic)*
17. **GIVEN** a profiler capture with four creatures attacking, **THEN**
    health and damage logic takes under 0.01 ms per tick. *(Performance)*

**Playtest question:** can a player say how many more bites they can take
from the arc alone?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Health as the inner arc of the oxygen ring keeps the art bible's four HUD elements; the art bible (Section 7) and Run HUD must agree, or a fifth element is added. | art-director, Run HUD (24) | Run HUD design doc |
| 2 | With the prototype's hunter bite step (+30% per tier), tier 5 breaks the one-hit cap. Hunter Escalation must cap its tiers at 4, cap the bite at 50, or use a smaller step. | Hunter Escalation (23) | Its design doc |
| 3 | A lethal hit and an extraction request in the same tick: which wins? Recommended: whichever Session & Authority processed first. | Run Flow (22) | Run Flow design doc |
| 4 | Whether suffocation can happen on safe ground, and whether the ship refills oxygen, is Oxygen's call; this system applies whatever is called. | Oxygen (19) | Oxygen design doc |
| 5 | Healing items (Tier 1a gear) would use the reserved `Heal`; the Low → Alive transition exists only then. | Tools & Gear, game-designer | Tier 1a |
| 6 | Co-op's downed state (revive by a teammate) sits between Alive and Dead; not designed. | Co-op Sessions (32) | Tier 2a |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

1. Overview framed both ways; no ADR cited.
2. Player Fantasy "Every hit is a warning" (of three).
3. **No health regeneration during a run.** *Major.*
4. **One-hit cap at half of full health**, checked by CI. *Major.*
5. **Health shown as the inner arc of the oxygen ring**, not a fifth HUD
   element (pending the art bible and Run HUD). *Major: changes the HUD.*
6. No fall damage (Player Controller's choice stands).
7. Integer health; damage over time through an accumulator in this system.
8. No knockback or slow from damage in the MVP.
9. Health exists only on runs; full at every run start; never saved.
