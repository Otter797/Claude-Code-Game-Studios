# Stealth & Guard AI

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-29
> **Last Verified**: 2026-11-29
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 4 (Three trades, one fortune), Pillar 1 (The haul is the heartbeat), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-29 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: every guard shows its suspicion in the world at two steps before it searches, and at least 3 seconds always pass from first sight to the first shot (F3); light and shadow are visible, and the facility's security level is always shown (R9, F4). The concept's "heists may keep secrets" is bounded by a layout check that every crate has an approach a sneaking player can learn (F6). Pillar 4: heist goods sit in the amber and teal families and refine into ore everyone uses (R11). Pillar 1: the vault's lock is the heist's one-more-seam beat, loud and long (R10). Pillar 3: guards cannot be harmed and a heist death costs everything carried. No anti-pillar crossed: the security level rises with time, but nothing ends the run by itself.

## Summary

Stealth & Guard AI is the moon heist trade: a run into a guarded outpost where
warden robots walk fixed patrols, see in a cone that shrinks in shadow, and
hear footsteps, sprinting and drilling. Each warden's suspicion rises in two
visible steps to a search, and a clear sighting during a search raises the
alarm and starts it firing telegraphed stun bolts. The player sneaks, reads
patrols and light, drills open locked crates and the vault for goods, and
leaves by the ship. A security level that rises with alarms and every ten
minutes is the heist's worsening hazard.

> **Quick reference** — Layer: `Feature` · Priority: `Full Vision` (Tier 2b) · Key deps: `Perception, Creature AI, Run Flow, Ship & Destination Map, Oxygen, Mining, Player Controller`

## Overview

Stealth & Guard AI is the second trade of the concept's three: "moons are
stealth heists", "slow, careful stealth", 20 to 30 minutes, built after mining
and before planets (Pillar 4's build order). A heist is a run like any other
(Run Flow: launch, extract at the ship or die and lose everything carried) to
a hand-made **outpost** on a moon: pressurised buildings joined by open moon
surface, lit rooms and shadowed corridors, **locked crates** of goods and one
**vault**.

The outpost is guarded by **wardens**, security robots that walk fixed patrol
routes and look where the route tells them to. A warden notices the player by
the same noise and sight model Perception gives sleeping creatures, with one
addition: how far it sees depends on the **light** where the player stands.
Its **suspicion** rises in two visible steps to a **search** of the last place
it noticed something; seeing the player clearly during a search raises the
**alarm**, and an alarmed warden chases and fires **stun bolts** with a
visible wind-up. Wardens cannot be harmed: the counter to a warden is not
being seen.

The player gets one new verb, **Sneak** (a slow, silent walk), and reuses the
drill: a crate or the vault opens by drilling its lock, which is loud. The
outpost's **security level** (0 to 3) rises with every alarm and every ten
minutes of the run, adding patrols and sharpening sight; it is the heist's
"hazard that worsens the longer you stay", as oxygen and hunters are the
asteroid's. Oxygen still drains, at half rate inside the pressurised
buildings, so a heist can last the concept's half hour and no longer.

The player meets it as patrols to watch, shadows to move through and a vault
that is the loudest thing they will ever do. The data layer they never see:
guard definitions and routes, light zones baked into the layout, suspicion
values, the security schedule, and the checks that every warden warns before
it fires and every crate can be reached unseen by a careful player.

## Player Fantasy

**"I watched them long enough to walk right past them."** The heist is the
patient trade: the reward is for reading a place, not for reacting fast.

Framings and their anchor moments:

1. **"I know their route."** *Moment:* pressed behind a pillar in a dim
   corridor, the player counts the warden's pause at the window, three
   seconds, then slips past its back while it looks out. *Asks of the design:*
   fixed, learnable routes and pauses (R3), a visible sight cone and light
   (R5, Visual/Audio). Concept: "guard routes ... are learned; a veteran clears
   what a beginner can't".
2. **"It almost saw me."** *Moment:* a warden turns, its lamp flicks amber,
   a soft rising tone; the player freezes in the shadow and the lamp fades
   back to white. *Asks:* suspicion in two steps with decay (R6, F2), and
   shadow that really shortens sight (F1).
3. **"The vault."** *Moment:* the vault lock under the better drill, fifteen
   seconds of noise, a warden's lamp turning amber two rooms away, the pack
   half full. Finish, or run with what they have? *Asks:* the vault as the
   heist's one-more-seam beat (R10), loud by Perception's drilling noise.
4. **"Caught, and out."** *Moment:* the alarm sounds, the lights go red, a
   bolt's line paints the wall beside them; they sprint for the airlock and
   the ship with three crates' worth. *Asks:* an alarm that is survivable by
   leaving (F3, F5), never a locked-in trap.

Who it is for: the concept's Thief reference ("casing a place, staying
unseen") and its Competence motivation. What it must not become: a
trial-and-error puzzle that kills an unwarned player (Pillar 2's design
test), or a combat game by another name (weapons arrive with planets).

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Gameplay; *AI, pathfinding, behavior* row (game-designer primary;
ai-programmer for implementation, systems-designer for scoring), with
level-designer added for outposts and patrols and ux-designer for the
readouts.

- **game-designer.** Stealth is a bet like a seam: every action has a visible
  noise or sight cost, and the player decides how much to stake. Warns: a
  takedown or stun on wardens turns the heist into combat; give none.
- **ai-programmer.** Wardens reuse Perception's noise and sight functions and
  Creature AI's navigation and telegraphed attacks; one state machine, host
  only, deterministic (routes fixed, search points from the run seed).
- **systems-designer.** Suspicion is Perception's F2 with warden values;
  the time from first sight to first shot is a checked floor (F3); the run's
  length stays inside Storms' guarantee (F5).
- **level-designer.** Outposts are hand-made like asteroids; light zones and
  routes are authored, and a validation check proves every crate has an
  approach a sneaking player can use (F6).
- **ux-designer.** Each warden's lamp is its readout (white, amber, red), and
  the security level is shown on the HUD and in the outpost's lights.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) can wardens be stunned, disabled or killed: **no** (chosen;
*major*: the drill stuns creatures, Creature AI R7, but not wardens; combat
waits for planets); (b) a crouch or a sneak walk: **Sneak, a slow silent walk
with no height change** (chosen; no crouch means Building's shapes and
Player Controller's capsule are untouched); (c) the worsening hazard:
**security level from alarms and time** (chosen; Hunter Escalation does not
run on moons); (d) oxygen on a heist: **drains everywhere, at half rate
indoors** (chosen; keeps the run bounded, F5); (e) cameras, lasers and other
devices: **none in Tier 2b**, wardens only (chosen; Open Questions 5); (f)
heist loot: **new goods inside the amber and teal families that refine into
ore** (chosen; Pillar 4).

**R1. Heist destinations and outposts.** A heist destination is a Ship &
Destination Map `dest` definition with `trade: heist` (its R2) whose `layout` is
an **outpost** layout record (baked from the authored scene like Asteroid
World's, its R9; a Game Data & Tuning layout record, its R1, kind `layout`,
decided 2026-11-29). The outpost names: the landing pad, the ship and its exit
(Run Flow, R6; safe ground around the pad, `safe_radius`); **interior
volumes** (pressurised; R12); **light zones** (R5); **patrol routes** and
**reserve routes** (R3, R9); **locked crates** and one **vault** (R10);
navigation for wardens; and recovery points (Run Flow, R11). Which system
owns outpost layouts and their validation as a whole is Open Questions 1;
this document owns the guard, light, crate and vault content and the checks
in F6.

**R2. Wardens.** A warden is a `creature` definition with the id
`creature.guard.warden` (Game Data & Tuning, R2: there is no `guard` kind;
the guard fields are owned here) with Perception's `senses` block (its R5) and
these fields:

| Field | Warden | Meaning |
|---|---|---|
| `hears` | true | Gains suspicion from noise (Perception, R2) |
| `see_m` | 14 | Sight range in full light (F1) |
| `sight_cone_cos` | 0.5 | Cone of about 120° |
| `aggro_m` | 3 | Inside this, from any side, the alarm is raised at once (R7) |
| `patrol_speed` | 1.6 m/s | Walking a route |
| `search_speed` | 2.4 m/s | Going to and around a search point |
| `chase_speed` | 4.4 m/s | Alarmed; the burrower's speed, inside Creature AI's speed bracket (its F2: faster than a walk, 3.8, slower than a sprint, 6.2) |
| `bolt` | `windup_s` 0.8, `cooldown_s` 2.5, `damage_hp` 20, `speed_mps` 20, `range_m` 25, `radius_m` 0.3 | The stun bolt (R8) |

Its all-round circle is Perception's `near_share` (0.4, a Perception tuning
value for every senser, not a field on the definition): 5.6 m in full light.
Wardens move only on the outpost's navigation and open no doors the player
cannot (doors are open archways in Tier 2b). They are robots, never killed,
stunned, pushed or blocked by the player's drill (Mining's beam passes
through them with no effect).

**R3. Patrols.** Each warden at the run start stands at the start of its
authored **route**: an ordered loop or back-and-forth of waypoints, each with
a pause (0 to 10 s) and a facing to look along during it. A route never
changes during a run and is the same every run (hand-made, like seams: so it
can be learned). While patrolling, the warden walks at `patrol_speed`, its
facing following its path except during pauses.

**R4. Hearing and Sneak.** Wardens hear Perception's noises (its R1 and F1)
plus two new sources on outposts, requested here as rows on Perception's
table:

| Source | Raised by | Amount | Radius |
|---|---|---|---|
| Footsteps | Perception, from Player Controller's walking flag on an outpost | `walk_noise` × tick time (0.5 per second) | `walk_noise_radius_m` (8 m) |
| Drilling a lock | Mining (as drilling a seam) | `drill_noise` × tick time | `hear_radius` (26 m) |

**Sneak** (a new held action, requested from Input; Player Controller
applies it) moves the player at `sneak_speed_share` (0.5) of `walk_speed`
(1.9 m/s) and makes no footstep noise. It cannot be combined with sprinting
and does not change the player's height or capsule. Sneak exists on every
run but only matters where footsteps are noise (outposts). Sprinting on an
outpost is Perception's sprint noise as on the asteroid.

**R5. Light and sight.** The outpost's light zones are baked into the layout
as `lit`, `dim` or `dark` regions (each a volume with a level). A warden sees
the player by Perception's sight test (its F3) with an **effective range**
that depends on the light at the player's position and the security level
(F1): in the dark a warden sees only 4.2 m ahead at level 0. Light zones are
shown, not hidden: lit areas are bright, dim ones shadowed, dark ones nearly
black with the player's own suit lamp off (Visual/Audio). The player's suit
lamp never gives them away in Tier 2b (it is presentation only).

**R6. Suspicion.** Each warden has `suspicion` ≥ 0, computed each tick by
Perception's alert formula (its F2) with the warden's values (F2 here):
noise heard and sight add, `suspicion_decay` removes. Steps, each shown on
the warden's lamp and by a sound (Visual/Audio):

| Suspicion | State | What the warden does |
|---|---|---|
| Below `suspicious_share` × `search_threshold` | **Patrol** | Walks its route |
| From `suspicious_share` (0.4) × threshold | **Suspicious** | Stops; turns to face the strongest stimulus's position; lamp amber; "Hm?" |
| At `search_threshold` (6) | **Searching** | R7 |

Suspicion below the Suspicious step resumes the route from where it stopped.

**R7. Searching and the alarm.** A Searching warden walks at `search_speed`
to the **last known position** (where the stimulus that raised it came from),
then checks `search_points` (3) navigation points within `search_radius_m`
(8 m), chosen with the run seed, pausing 2 s at each, for at most `search_s`
(20 s); its suspicion decays at half rate while searching. Then it returns to
its route at the nearest waypoint (Patrol). The warden raises the **alarm**
when, while Searching, it **sees** the player continuously for `confirm_s`
(1.0 s), or at any time the player is within its `aggro_m` (3 m). Raising
the alarm: the warden stops for `shout_s` (0.6 s, a siren call), the
outpost's security level rises by 1 (R9), and every warden within
`call_radius_m` (30 m) goes Searching with the alarm point as its last known
position. The alarming warden is **Alarmed**.

**R8. Alarmed: chase and stun bolts.** An Alarmed warden chases the player
along navigation at `chase_speed` while it can see them (Perception's
`CanSee`, with F1's range), and fires its **bolt** whenever the player is in
range and seen: a `windup_s` wind-up during which a thin red line paints from
its emitter to its aim point (aim fixed at the start of the wind-up, at the
player's chest), then a bolt that flies at `speed_mps` and hits if it meets
the player's capsule (sidestepping during the wind-up dodges it, as a glob is
dodged: Creature AI, F4). A hit calls Health & Damage's `Damage` with cause
`bolt` (death screen "Stunned by a warden"; `damage_hp` within the one-hit
cap). After `lose_s` (12 s) without seeing the player, it goes Searching at
their last seen position. Wardens never enter safe ground (the pad); they stop
at its edge and return.

**R9. The security level.** The outpost has a level `L`, 0 to `level_max`
(3), shown on the HUD and by the outpost's light colour (white, amber trim,
amber, red). It rises (F4) by 1 at each alarm and by 1 at every
`shift_interval_s` (600 s) of the run clock (Run Flow, R5), never falls
during a run, and resets at every run start. Each level:

- activates the next **reserve route** in the layout's order: a new warden
  walks out of the guardhouse and joins its route (a level that has no
  reserve route left adds none);
- raises every warden's sight range by `level_sight_step` (10%; F1).

A shift change is announced 30 s before it lands ("Shift change in 0:30") so
the player can plan around the new warden.

**R10. Crates and the vault.** A **locked crate** is a fixed place in the
layout holding a fixed set of goods (R11). Its lock is a drill target with
`lock_toughness` and `lock_drill_tier`, drilled by Mining's rules as a seam
piece is (its reach, time per piece, noise: Perception's drilling noise; the
lock gives one "piece" that opens the crate), refused "Needs a better drill"
by Tools & Gear's gate (its F1). Opened, the crate's goods drop as pickups at
the crate (Pack's pick-up rule). The **vault** is a crate with a long lock:
`lock_toughness` 30 at `lock_drill_tier` 2, so 15 s of continuous drilling
with the better drill (Mining's time formula), heard to `hear_radius`
through walls. Stopping drilling keeps the progress made (as a seam
piece does: Mining keeps a stopped piece's progress). Crates are full at every run start.

**R11. Heist goods.** New holdables (Economy, R1), `kind: good`, inside the
existing families (Economy, R2: later trades add goods inside amber and teal):

| Id | Family | Tier | Worth (Economy F1) | Refines into (Crafting, R6 rule) |
|---|---|---|---|---|
| `good.alloy` | amber | 2 | 35 | 3 ochre |
| `good.circuit` | teal | 2 | 35 | 3 seaglass |
| `good.core.sun` | amber | 3 | 120 | 3 gild |
| `good.core.tide` | teal | 3 | 120 | 3 verdite |

Crates hold three tier 2 goods; the vault holds four tier 3 cores. Goods take
a pack slot each (`stack_max` 1, as ore). Through refine-down, a heist haul
pays every cost that names ore (Pillar 4: "a material only one trade yields
must be the input of something another trade's player wants"); recipes that
name goods directly are Open Questions 6.

**R12. Oxygen on an outpost.** Oxygen drains on the moon's surface as on an
asteroid, and at `indoor_drain_mult` (0.5) inside interior volumes (a request
to Oxygen, its R2). Canisters, Low and Empty are unchanged. This is what keeps
a heist's length bounded (F5).

**R13. Hunters and creatures.** Hunter Escalation and Creature AI's dens do
not run on outposts in Tier 2b; the security level is the escalation. The run
clock, Run Flow's states, death and extraction are unchanged.

**R14. Determinism and authority.** All of this runs in the Simulation on the
host (ADR-0001; concept: "guard perception runs on the host only"), in
Session & Authority's tick, after Perception and before Creature AI's
attacks. The only randomness is the search points, from the run seed (Run
Flow, F1). Routes, levels and shift times are pure functions of the layout
and the run clock.

### States and Transitions

Per warden:

| State | Lamp | Behaviour |
|---|---|---|
| **Inactive** | Off | A reserve warden in the guardhouse until its level (R9) |
| **Patrol** | White | Walks its route (R3) |
| **Suspicious** | Amber | Stopped, facing the stimulus (R6) |
| **Searching** | Amber, pulsing | Goes to the last known position and checks points (R7) |
| **Alarmed** | Red | Chases and fires bolts (R8) |

| From | To | Trigger |
|---|---|---|
| Inactive | Patrol | The security level reaches its reserve slot (R9) |
| Patrol | Suspicious | Suspicion ≥ `suspicious_share` × threshold |
| Suspicious | Patrol | Suspicion falls below that step |
| Suspicious or Patrol | Searching | Suspicion ≥ `search_threshold`, or another warden's alarm within `call_radius_m` |
| Searching | Patrol | `search_s` ends without a confirm |
| Searching | Alarmed | Seen continuously for `confirm_s` |
| Any active state | Alarmed | Player within `aggro_m` |
| Alarmed | Searching | `lose_s` without seeing the player |
| Any | (removed) | Run end |

The outpost: level 0 at the run start → +1 per alarm and per shift → at most
`level_max`.

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Perception (18) | Both | In: noise events, F1 heard, F2 alert maths, F3 seen, `CanSee`. Out: the warden `senses` values, two new noise rows, the light factor on sight | Perception owns the maths; this doc owns warden values and the light factor's use |
| Creature AI (20) | In | Navigation, the telegraphed ranged attack pattern and dodge check (its F4), the speed bracket (its F2) | Creature AI |
| Run Flow (22) | Both | Run start and end, run clock, seed, death and extraction; per-trade `max_run_s`, heist 1,800 (F5) | Run Flow |
| Ship & Destination Map (30) | In | Destinations with `trade: heist` and their layout | Ship & Destination Map |
| Oxygen (19) | Out | `indoor_drain_mult` inside interior volumes (R12) | Oxygen applies it |
| Mining (21), Tools & Gear (9) | Both | Lock drilling with Mining's rules and Tools & Gear's gate; drilling noise | Mining |
| Health & Damage (17) | Out | `Damage` with cause `bolt`; the one-hit cap | Health & Damage |
| Player Controller (6), Input (3) | Out | Sneak (held action, speed share, no footstep noise); walking flag | Player Controller, Input |
| Ore & Item Economy (4), Crafting (13) | Out | Four goods and their refine-down recipes; the death sink as for ore | Economy, Crafting |
| Pack (8) | In | Picking up goods | Pack |
| Visual Feedback & Lighting (25), Audio (26), Run HUD (24) | Out | Lamp states, light zones, bolt line, alarm, level, shift warning | Their docs |
| Accessibility & Options (29) | Out | Captions for warden cues; threat outline on wardens | Accessibility & Options |

## Formulas

F1, F2 and F4 are run-time rules; F3, F5 and F6 are design checks run by CI
(F3 and F5 fail the build; F6 fails the outpost's validation).

### F1. Effective sight range

The guard_sight_range formula is defined as:

`see_eff = see_m × light_mult(zone at the player) × (1 + level_sight_step × L)`
`near_eff = near_share × see_eff`; then Perception's F3 with `see_eff` and `near_eff`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `see_m` | float, `m` | 0 to 40 | data file (guard `senses`; warden 14) | Range in full light |
| `light_mult` | float | 0 to 1 | data file (`tuning.stealth`: lit 1.0, dim 0.6, dark 0.3) | How light the player's spot is |
| `level_sight_step` | float, share | 0 to 0.5 | `tuning.stealth` (0.10) | Sight added per security level |
| `L` | int | 0 to `level_max` (3) | calculated (F4) | Security level |
| `near_share` | float | 0 to 1 | Perception (`tuning.perception`: 0.4) | All-round circle share |

**Output Range:** 0 to 18.2 m with these values (lit, level 3).
**Example:** dark, level 0: 14 × 0.3 × 1.0 = **4.2 m** ahead, 1.68 m all
round. Dim, level 2: 14 × 0.6 × 1.2 = **10.08 m**. Lit, level 3: 14 × 1.3 =
**18.2 m**.
**Boundaries:** a player in two zones at once uses the zone at their chest
point. On asteroids every point is `lit` (no light zones) and `L` is 0, so
creatures see exactly as Perception says.

### F2. Suspicion

The guard_suspicion formula is defined as:

`s' = max(0, s + Σ heard + seen × sight_alert × dt − decay_eff × dt)`, with
`decay_eff = suspicion_decay × (0.5 while Searching, else 1)`; Suspicious at
`s ≥ suspicious_share × search_threshold`; Searching at `s ≥ search_threshold`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `Σ heard` | float, `level` | 0 and up | Perception F1 over this tick's noises (footsteps 1.0 per second to 8 m; sprint, drilling and breaks as Perception) | Noise this warden heard |
| `seen` | 0 or 1 | — | Perception F3 with F1's ranges | Whether the player is seen |
| `sight_alert` | float, per s | 0.5 to 12 | Perception (3) | Suspicion per second while seen |
| `suspicion_decay` | float, per s | 0.05 to 2 | `tuning.stealth` (0.5) | Lost per second |
| `search_threshold` | float | 2 to 20 | `tuning.stealth` (6) | Searching |
| `suspicious_share` | float | 0.1 to 0.9 | `tuning.stealth` (0.4) | First step: 2.4 |

**Output Range:** 0 and up (it keeps rising past the threshold while seen;
only the confirm in R7 uses that).
**Example:** seen from 0: Suspicious after 2.4 / (3 − 0.5) = **0.96 s**,
Searching after 6 / 2.5 = **2.4 s**. Walking (not sneaking) 1 m behind a
warden: heard 1.0 × (1 − 0.6 × 1/8) = 0.925 per second, net 0.425: Suspicious
after 5.6 s. Walking past it at 4 m for 3 s: heard 0.7, net 0.2 per second, 0.6
in all: nothing shows. Sneaking: 0.
**Why these numbers.** A warden must notice a player who stands in its light
within about two and a half seconds (the asteroid burrower's 2.3 s), and must
not notice one who walks briskly past its back; lingering close is what
gives a walker away, and Sneak removes even that.

### F3. Warning before the first shot (design check)

The guard_warning_time formula is defined as:

`t_first_bolt = search_threshold / (sight_alert − suspicion_decay) + confirm_s + shout_s + windup_s`, computed at the fastest case (lit, level 3, player seen from suspicion 0), and the check `t_first_bolt ≥ warning_min_s`
`t_kill = windup_s + (ceil(max_health / damage_hp) − 1) × (windup_s + cooldown_s)` and the check `t_kill ≥ time_to_kill_min_s` (Creature AI's F1, applied to the bolt)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `confirm_s` | float, s | 0.2 to 5 | `tuning.stealth` (1.0) | Seen continuously while Searching to raise the alarm |
| `shout_s` | float, s | 0 to 3 | `tuning.stealth` (0.6) | The alarm call |
| `windup_s`, `cooldown_s`, `damage_hp` | as R2 | | data file (warden bolt: 0.8, 2.5, 20) | |
| `warning_min_s` | float, s | 1 to 10 | `tuning.stealth` (3.0) | Least time from first sight to the first bolt |
| `time_to_kill_min_s` | float, s | 3 to 20 | Creature AI (6) | |

**Output Range:** seconds.
**Example:** 6 / 2.5 + 1.0 + 0.6 + 0.8 = **4.8 s** ≥ 3.0, pass. Time to kill
at full health: 0.8 + (5 − 1) × 3.3 = **14.0 s** ≥ 6, pass (two wardens
together: about 7 s, still above the floor only because each bolt can be
dodged).
**Boundaries:** the aggro path (the player within 3 m of a warden) is not
covered: it skips suspicion by design (Perception's R4 for creatures), and
the warden is in plain view with its threat outline (Accessibility &
Options, R5) before the player can walk into it.

### F4. Security level

The security_level formula is defined as:

`L = min( level_max, alarms + floor( t_run / shift_interval_s ) )`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `alarms` | int | 0 and up | calculated (R7) | Alarms raised this run |
| `t_run` | float, s | 0 and up | Run Flow's run clock (R5) | Play time on this run |
| `shift_interval_s` | float, s | 120 to 1,800 | `tuning.stealth` (600) | Time between shift changes |
| `level_max` | int | 0 to 5 | `tuning.stealth` (3) | Highest level |

**Output Range:** 0 to 3.
**Example:** 13 minutes in (780 s) with one alarm: 1 + floor(780 / 600) =
**2**: two reserve wardens out, sight +20%. A clean heist that leaves at 9
minutes never passes level 0.

### F5. A heist's longest run (design check)

The heist_longest_run formula is defined as:

`t_max_heist = oxygen_tank_s × (1 + canister_carry × canister_refill) / indoor_drain_mult + max_health / suffocate_hp_per_s` (the suffocation window at 0 oxygen, as Oxygen's F2), and the check `t_max_heist ≤ max_run_s(heist) < interval_min_s`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `oxygen_tank_s` | float, s | — | Oxygen (420) | Full tank at a walk |
| `canister_carry` | int | — | Oxygen (2) | Canisters per run |
| `canister_refill` | float, share | — | Oxygen (0.45) | Share of a tank per canister |
| `indoor_drain_mult` | float | 0.25 to 1 | `tuning.stealth` (0.5) | Drain inside interior volumes |
| `max_run_s(heist)` | float, s | — | Run Flow (requested: per trade, heist 1,800; Melee Combat & Bosses' F4) | Longest heist run |
| `interval_min_s` | float, s | — | Storms (3,000) | Shortest storm interval |
| `max_health` / `suffocate_hp_per_s` | float, s | — | Health & Damage (100) / Oxygen (12) | Suffocation window at 0 oxygen (8.33 s) |

**Output Range:** seconds; the worst case assumes the whole run indoors.
**Example:** 420 × (1 + 2 × 0.45) / 0.5 + 100 / 12 = 1,596 + 8.33 = **1,604 s**
(26.7 minutes), inside the concept's 20 to 30 minutes. It needs a heist
`max_run_s` of 1,800 (still below 3,000, so Storms' guarantee holds). With
Melee Combat & Bosses, this doc asks Run Flow for a per-trade `max_run_s`
(mining 900, heist 1,800, planet 2,700): First-Run Guidance's F5 reads
mining's (the first run is a mining run) and Storms' guarantee the largest
(Open Questions 3).

### F6. Every crate can be reached unseen (layout check)

The crate_approach formula is defined as:

`approachable(c) = ∃ a path P from the pad to c and back, and a start time t0, such that for every t in the walk: no active level 0 warden w sees the player at position P((t − t0) × sneak_speed)` (F1 at level 0), with the window of good start times at least `approach_window_min_s` long; plus the time to open `c`'s lock spent at `c` unseen

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `P` | navigation path | — | outpost navigation | A route the validator tries (shortest paths through dark and dim zones first) |
| `t0` | float, s | 0 to the routes' cycle length | calculated | When the player sets off in the patrols' cycle |
| `sneak_speed` | float, m/s | — | `sneak_speed_share` × `walk_speed` (0.5 × 3.8 = 1.9) | Player speed on the path |
| `approach_window_min_s` | float, s | 0.5 to 20 | `tuning.stealth` (4) | Smallest window of good start times |

**Output Range:** pass or fail per crate. The vault is exempt from the
"unseen while opening" part (its 15 s is the risk; R10), not from the
approach.
**Example:** a crate in a dim side room passed by one warden whose 24 s loop
leaves the doorway unseen for 9 s: approachable, window 9 s ≥ 4. A crate in a
lit room watched by two wardens whose pauses overlap: fails, and the
validator names the crate and the wardens.
**Why.** "Heists ... may keep secrets; a careful player could always have
seen it coming" (Pillar 2): a crate may be hard, never impossible to reach
unseen at level 0.

## Edge Cases

- **If two wardens alarm in the same tick**: each counts (two alarms, level
  +2), applied in warden id order; the level is capped at `level_max`.
- **If a shift change lands while a warden is Alarmed**: the reserve warden
  walks its route as normal; it is not alarmed by the shift.
- **If the player stands on the pad (safe ground)**: no noise, not seen
  (Perception, R7); wardens stop at its edge and return to Searching then
  Patrol. Extraction works as on an asteroid.
- **If the player is drilling the vault when a warden starts Searching
  toward them**: drilling continues to add noise to every warden in earshot;
  the player sees the lamp change and decides. Progress is kept if they stop.
- **If a bolt is in flight when the player extracts**: extraction is decided
  first if processed first (Run Flow, R8).
- **If a warden's search point is unreachable** (navigation): skipped; a
  warden with none reachable returns to its route.
- **If all reserve routes are used**: further levels raise sight only.
- **If the player's pack is full when a crate opens**: goods drop as pickups
  at the crate and stay until the run ends (Economy: left in the world).
- **If the player dies on an outpost**: Run Flow's death (everything carried
  lost); the death screen reads "Stunned by a warden" for a bolt.
- **If the player runs out of oxygen indoors**: Oxygen's Empty, as on the
  asteroid; indoor drain is slower, not zero.
- **If the player abandons a heist**: Run Flow's abandoned-run rule.
- **Degenerate strategy: waiting out patrols forever.** The shift changes
  (F4) and oxygen (F5) make waiting cost; nothing ends the run by itself.
- **Degenerate strategy: alarm then hide on the pad.** Wardens never enter
  safe ground, but the level stays raised; the player can only leave or go
  back into a harder outpost.
- **Degenerate strategy: blocking a doorway with the body.** Wardens path
  around the player as an obstacle; inside `aggro_m` the alarm is raised.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What it needs | Status |
|---|---|---|---|
| Perception (18) | Hard | Noise, F1 to F3, `CanSee`; two noise rows and the light factor (revised 2026-11-29) | Designed (revised 2026-11-29) |
| Creature AI (20) | Hard | Navigation; the telegraphed ranged attack and dodge check; speed bracket; time-to-kill check | Designed |
| Run Flow (22) | Hard | Run states, clock, seed, death, extraction; per-trade `max_run_s`, heist 1,800 (revised 2026-11-29) | Designed (revised 2026-11-29) |
| Ship & Destination Map (30) | Hard | `trade: heist` destinations on the map | Designed (its Open Questions 5) |
| Oxygen (19) | Hard | `indoor_drain_mult` (revised 2026-11-29) | Designed (revised 2026-11-29) |
| Mining (21), Tools & Gear (9) | Hard | Lock drilling; the drill gate | Designed |
| Player Controller (6), Input (3) | Hard | Sneak (revised 2026-11-29) | Designed (revised 2026-11-29) |
| Health & Damage (17) | Hard | `Damage` with cause `bolt` | Designed |
| Ore & Item Economy (4), Crafting (13) | Hard | `good` kind, four goods, refine-down recipes | In Review / Designed (revised 2026-11-29) |

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it uses |
|---|---|---|
| Visual Feedback & Lighting (25), Audio (26), Run HUD (24) | Hard | Lamps, light zones, bolt line, alarm, level, shift warning |
| Accessibility & Options (29) | Soft | Captions for warden cues; outlines on wardens |
| Co-op Sessions (32) | Soft (later) | Wardens noticing any crew member; per-player suspicion sources |
| Melee Combat & Bosses (34) | Soft (later) | Whether weapons ever work on wardens |

The systems index lists Perception, Creature AI and Run Flow for row 33;
Ship & Destination Map, Oxygen, Mining, Player Controller, Input and Health &
Damage are dependencies too (Open Questions 8).

## Tuning Knobs

### This system's tuning set: `tuning.stealth`

| Knob | Type | Default | Min | Max | Step | Unit | Applies | Too low | Too high | Source |
|---|---|---|---|---|---|---|---|---|---|---|
| `light_mult` (lit / dim / dark) | float | 1.0 / 0.6 / 0.3 | 0 | 1 | 0.05 | share | live | Shadows make the player invisible | Shadows do nothing | F1 |
| `level_sight_step` | float | 0.10 | 0 | 0.5 | 0.01 | share | live | Levels feel toothless | Level 3 is unplayable | F1 |
| `suspicion_decay` | float | 0.5 | 0.05 | 2 | 0.05 | per s | live | Wardens never calm down | Footsteps never matter | F2 |
| `search_threshold` | float | 6 | 2 | 20 | 0.5 | level | live | Instant searches | Wardens oblivious | F2 (matches Perception's `wake_noise`) |
| `suspicious_share` | float | 0.4 | 0.1 | 0.9 | 0.05 | share | live | Amber flickers constantly | Little warning before a search | F2 |
| `walk_noise` | float | 1.0 | 0 | 3 | 0.1 | per s | live | Walking is as quiet as sneaking | Walking anywhere alerts | F2 |
| `walk_noise_radius_m` | float | 8 | 2 | 20 | 0.5 | m | live | — | — | R4 |
| `sneak_speed_share` | float | 0.5 | 0.3 | 0.9 | 0.05 | share | live | Sneaking is a crawl | Sneak is free | R4, F6 |
| `confirm_s` | float | 1.0 | 0.2 | 5 | 0.1 | s | live | F3 fails | Searches never confirm | F3 |
| `shout_s` | float | 0.6 | 0 | 3 | 0.1 | s | live | — | — | F3 |
| `warning_min_s` | float | 3.0 | 1 | 10 | 0.5 | s | restart (CI) | — | — | F3 |
| `search_s`, `search_points`, `search_radius_m` | float, int, float | 20, 3, 8 | 5, 1, 2 | 60, 6, 20 | 1 | s, count, m | live | Searches end before they matter | Searches stall the outpost | R7 |
| `lose_s` | float | 12 | 3 | 40 | 1 | s | live | Losing a warden is trivial | A chase never ends | R8 |
| `call_radius_m` | float | 30 | 0 | 80 | 1 | m | live | Alarms stay local | One alarm wakes the outpost | R7 |
| `shift_interval_s` | float | 600 | 120 | 1,800 | 30 | s | live | Rising pressure every few minutes | No time pressure | F4 |
| `level_max` | int | 3 | 0 | 5 | 1 | count | restart | — | — | F4 |
| `indoor_drain_mult` | float | 0.5 | 0.25 | 1 | 0.05 | share | restart (CI) | F5 fails | Heists as short as mining runs | F5 |
| `approach_window_min_s` | float | 4 | 0.5 | 20 | 0.5 | s | restart (validation) | Pixel-perfect timing allowed | Few interesting rooms pass | F6 |

### Knobs on definitions

Warden `senses`, speeds and `bolt` fields (R2); route waypoints, pauses and
facings; light zones; crate contents and `lock_toughness` / `lock_drill_tier`
(Game Data & Tuning, R1). **Apply** (Game Data & Tuning R1, required per
field): warden senses, speeds and `bolt` fields and `lock_toughness` are `live`
in development builds (an action already started keeps its start values, R12);
`lock_drill_tier` is `live`; routes, light zones and crate placements are layout
data (restart-only); crate contents are references (frozen).

### Knobs owned elsewhere (pointed to)

`sight_alert`, `noise_falloff`, `drill_noise`, `hear_radius`, sprint noise
(Perception); `max_run_s` (Run Flow); oxygen values (Oxygen); `walk_speed`
(Player Controller); `time_to_kill_min_s` (Creature AI); worth (Economy).

## Visual/Audio Requirements

| Event | Visual | Audio |
|---|---|---|
| Warden | A rounded, friendly-shaped robot (Bright world) with a head lamp and a soft visible sight cone on the floor in dim and dark zones (the cone's length is F1's range) | Servo hum; footsteps on grating |
| Patrol / Suspicious / Searching / Alarmed | Lamp white / amber / amber pulsing / red | — / a rising "Hm?" chirp / a two-note search tone / a siren call |
| Light zones | Lit rooms bright and warm; dim zones shadowed; dark zones nearly black, readable only by their edges (art bible, Section 2's lighting rules apply) | Quieter room tone in dark zones |
| Bolt | A thin red line from emitter to aim point during the wind-up, then a fast teal-white bolt | A charging whine, then a snap |
| Alarm and level | The outpost's trim lights shift white → amber trim → amber → red with the level; a 30 s "Shift change" chime before a shift | Klaxon on alarm (2 s); chime on shift |
| Crates and vault | Crates with a glowing lock plate; the vault door with a large lock; goods are saturated amber or teal (the visual rule) | Lock drilling uses the drill's sound with a metal ring |

The threat colour (Threat Magenta) marks only the bolt's impact warning on
the HUD and the warden's threat outline when that option is on
(Accessibility & Options, R5); the lamp colours are diegetic.

## Game Feel

- **Patience is rewarded.** Watching one full loop of a route should always
  tell the player when it is safe to move; routes are short enough (20 to 40
  s loops) to learn in one watch.
- **The near miss is the core beat.** An amber lamp that fades back to white
  while the player holds still should be the heist's most common thrill.
- **The alarm is a sprint, not a fight.** Once red, the right move is almost
  always to leave; bolts are dodgeable so a good escape feels earned.
- **The vault is the loudest moment in the game.** Fifteen seconds of drill
  noise heard through walls, with every lamp in earshot visible.

## UI Requirements

1. **Security level** on the Run HUD: "Security 2" with four pips, and the
   shift warning "Shift change in 0:30".
2. **No suspicion meters on the HUD**: suspicion is read from lamps in the
   world (as creatures' stir is: Perception R8); with Accessibility &
   Options' captions on, "[Warden suspicious, left]" and "[Warden searching,
   behind]" are captioned with direction.
3. **Sneak indicator**: a small icon by the crosshair while Sneak is held.
4. **Lock progress** shown on the lock plate (as seam progress is shown on the
   rock: Mining), not on the HUD.
5. **Bolt warning**: the HUD's hit-direction cue fires on the wind-up start
   when the warden is off-screen, so an unseen shooter is still announced.
6. **Launch prompt**: a heist destination's card shows "Heist" and the
   number of wardens at level 0 (a request to Ship & Destination Map's card).

## Cross-References

| This doc's rule | Refers to | Their section | File |
|---|---|---|---|
| R4, R5, R6, F1, F2 | Perception | R1 to R5, R7 to R10; F1 to F3 | [perception.md](perception.md) |
| R2, R8, F3 | Creature AI | R6 (lob), R8 (navigation); F1, F2, F4 | [creature-ai.md](creature-ai.md) |
| R1, R9, R13, F5 | Run Flow | R5 (clock), R6, R8, R11, R13; F1, F2 | [run-flow.md](run-flow.md) |
| R1 | Ship & Destination Map | R2 (`trade`), Open Questions 5 | [ship-and-destination-map.md](ship-and-destination-map.md) |
| R12, F5 | Oxygen | R2, R5, R6 | [oxygen.md](oxygen.md) |
| R10 | Mining, Tools & Gear | Mining's drilling and progress; Tools & Gear F1 | [mining.md](mining.md), [tools-and-gear.md](tools-and-gear.md) |
| R11 | Ore & Item Economy, Crafting | Economy R1, R2, F1; Crafting R6 | [ore-and-item-economy.md](ore-and-item-economy.md), [crafting.md](crafting.md) |
| R4 | Player Controller, Input | Player Controller R12 (no crouch); Input's action list | [player-controller.md](player-controller.md), [input.md](input.md) |
| F5 | Storms, First-Run Guidance | Storms R9, F3; First-Run F5 | [storms.md](storms.md), [first-run-guidance.md](first-run-guidance.md) |

## Acceptance Criteria

1. **GIVEN** a warden at level 0 and a player in a dark zone 5 m ahead in its
   cone with a clear ray, **WHEN** sight is checked, **THEN** not seen (4.2 m
   range); at 4 m, seen. *Logic.*
2. **GIVEN** the same in a lit zone at level 3, **WHEN** the player is 18 m
   ahead, **THEN** seen; at 18.5 m, not seen. *Logic.*
3. **GIVEN** a warden seeing the player from suspicion 0, **WHEN** ticks run,
   **THEN** it becomes Suspicious at 0.96 s and Searching at 2.4 s (± one
   tick). *Logic.*
4. **GIVEN** a player sneaking 1 m behind a patrolling warden for 30 s,
   **THEN** suspicion stays 0; walking instead, **THEN** Suspicious after 5.6 s
   (± one tick). *Logic.*
5. **GIVEN** a Searching warden that sees the player continuously for 1.0 s,
   **THEN** it raises the alarm, the level rises by 1, and wardens within 30 m
   go Searching toward the alarm point. *Logic.*
6. **GIVEN** an Alarmed warden with the player in range, **WHEN** it fires,
   **THEN** the red line shows for 0.8 s before the bolt, and a player who
   moves 1 m sideways during the wind-up is not hit. *Integration.*
7. **GIVEN** the catalog, **WHEN** the Stealth CI test runs, **THEN** F3 gives
   4.8 s and 14.0 s and fails if either falls below its floor; F5 gives
   1,604 s and fails if it exceeds `max_run_s(heist)` or that reaches
   `interval_min_s`. *Logic.*
8. **GIVEN** a run at 780 s with one alarm, **WHEN** the level is computed,
   **THEN** it is 2, two reserve wardens are active, and sight is +20%.
   *Logic.*
9. **GIVEN** 570 s on the run clock, **THEN** "Shift change in 0:30" shows;
   at 600 s the level rises. *Logic + UI.*
10. **GIVEN** a crate lock with toughness 4 and the basic drill, **WHEN**
    drilled, **THEN** it opens after Mining's time, drops three tier 2 goods,
    and every warden within 26 m hears drilling noise. *Integration.*
11. **GIVEN** the vault and only the basic drill, **WHEN** drilled, **THEN**
    refused "Needs a better drill"; with the better drill it opens after 15 s
    of drilling, kept across pauses. *Logic.*
12. **GIVEN** a player indoors, **WHEN** 60 s pass, **THEN** the tank falls by
    30 s; outdoors by 60 s. *Logic.*
13. **GIVEN** an outpost layout, **WHEN** validation runs, **THEN** every
    crate passes F6 with a window of at least 4 s, or the validator names the
    crate and the wardens. *Logic.*
14. **GIVEN** the player on the pad, **WHEN** an Alarmed warden reaches the
    pad's edge, **THEN** it stops and goes Searching. *Integration.*
15. **GIVEN** a `good.core.sun` at a workbench, **WHEN** refined, **THEN** it
    gives 3 gild (Crafting's refine rule). *Logic.*
16. **GIVEN** the same seed and inputs, **WHEN** a heist is replayed, **THEN**
    every warden's state and position match tick for tick. *Logic.*
17. **GIVEN** each lamp state and the alarm lights, **WHEN** captured,
    **THEN** retained screenshots show white, amber, pulsing amber and red
    lamps and the level colours. *Visual.*
18. **GIVEN** captions on, **WHEN** a warden behind the player turns
    Suspicious, **THEN** "[Warden suspicious, behind]" shows. *UI.*

## Open Questions

| # | Question | Owner | Due |
|---|---|---|---|
| 1 | **Who owns outpost layouts.** Asteroid World owns asteroid layouts; no system owns moon outposts (their record format, validation beyond F6, landing pad, interior volumes, recovery points). A "Moon World" system, or Asteroid World widened to every run layout? | producer, level-designer | Before Tier 2b planning |
| 2 | **No harm to wardens** (a *major* decision on the designer's behalf): no stun, takedown or weapon. Revisit with Melee Combat & Bosses (34). | Designer, creative-director | Designer's review |
| 3 | **Per-trade `max_run_s`.** Heists need 1,800 (F5), planets 2,700 (Melee Combat & Bosses, F4), mining keeps 900. Run Flow is asked for a per-trade value, with First-Run Guidance's F5 reading mining's and Storms' guarantee the largest (both below 3,000). **Resolved 2026-11-29: Run Flow's later-tier additions make `max_run_s` per trade (mining 900, heist 1,800, planet 2,700); Storms and First-Run Guidance read it as asked.** | Run Flow, First-Run Guidance, Storms | Done |
| 4 | **Requested revisions**: Perception (two noise rows, the light factor), Oxygen (`indoor_drain_mult`), Player Controller and Input (Sneak, and its key: Left Ctrl provisional, gamepad left stick click), Economy (`good` kind, four goods), Crafting (four refine recipes), Run HUD (security level), Ship & Destination Map (heist cards, F3 and F4 for a trade with no dens). **Resolved 2026-11-29: Perception, Oxygen, Player Controller, Input (Sneak on Left Ctrl), Economy, Crafting, Run HUD, Hunter Escalation and Ship & Destination Map carry the additions.** | Owners | Done |
| 5 | **Other security**: cameras, laser trips, locked doors with keycards. Out of Tier 2b; each needs a readable telegraph and an F6 check. | game-designer | After the first heist playtest |
| 6 | **Recipes that name goods directly** (Pillar 4: something another trade's player wants): a ship upgrade, gear or a piece that needs circuits or cores. | economy-designer | Tier 2b planning |
| 7 | **Co-op**: suspicion from several players, alarms triggered by one player, bolts at the nearest player. The co-op ADR. | Co-op Sessions | Tier 2a |
| 8 | **Index row 33 dependencies**: add Ship & Destination Map, Oxygen, Mining, Player Controller, Input and Health & Damage. **Resolved 2026-11-29: the systems index row lists them.** | producer | Done |
| 9 | Values (warden sight, decay, routes) are first guesses; the first heist prototype should be a paper or greybox test of one outpost before any art. | game-designer | First heist prototype |

### Decisions taken on the designer's behalf (2026-11-29, autonomous mode)

1. Wardens cannot be harmed, stunned or pushed. *Major.*
2. Sneak is a slow silent walk with no crouch or height change.
3. The heist's worsening hazard is a security level from alarms and ten-minute shifts; no hunters on moons.
4. Oxygen drains at half rate indoors, bounding a heist to about 27 minutes; Run Flow is asked for a per-trade `max_run_s` (heist 1,800).
5. Wardens only in Tier 2b; no cameras or traps.
6. Heist goods sit in the amber and teal families and refine into ore.
7. Crates and the vault open by drilling their locks under Mining's rules.
8. Every crate must be reachable unseen at level 0 (F6), bounding the concept's "secrets".
