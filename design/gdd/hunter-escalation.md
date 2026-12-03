# Hunter Escalation

> **Status**: Approved (design review 2026-11-30, narrow lean re-review)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-03 (pre-production gate fix, designer's standing approval: R3 samples each rise candidate within `rise_sample_m` 1.0 m, added to the Tuning Knobs with its range; ADR-0011 D8's knob now has a value); 2026-12-03 (architecture review r2, designer approved: R3 names the event a rise raises, `HunterRose{level}`, now in ADR-0014 D4's published run events); 2026-11-30 (gate-concern fixes, cross-GDD review r2: N2: `scale_cap_level` gives its `restart` reason; C11: Creature AI is called, not a dependent; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review C1: "build" apply values now `restart`, column headed Apply; D2 run length made a Milestone B playtest item); 2026-11-30 (narrow lean re-review, APPROVED: the recovery edge case now follows Asteroid World's chased rule and Run Flow R11); 2026-11-30 (designer decisions from the Milestone B reviews: planet hunters get their own bite cap in Tier 3, dead-end traps a playtest signal, threat by minutes 4 to 5 deferred to playtest); 2026-11-29 (first design review, lean, NEEDS REVISION, revisions applied: `bite_step` 0.15 so hunters pass Creature AI F1, F3's 0.4 s stun drill, the pool counts every state but Gone, dependency statuses; earlier the same day: later-tier additions requested by Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 1 (The haul is the heartbeat), Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 1 is served by rules: pressure rising with run time, and so with the pack (R1, F1). Pillar 2 by announced rises behind the player with a 1.6 s climb, never in front or on safe ground (R3 to R5, R7), and CI caps that keep a top hunter escapable by an empty pack and under the one-hit cap (F2). Pillar 3 by hunters that never give up and a costly way to send them off (R6, F3). Anti-pillar "no timers that force a run" holds: hunters time a run already chosen and never block the exit (R7). Answers Creature AI OQ1 and Health & Damage OQ2.

## Summary

Hunter Escalation is the hazard that worsens the longer the player stays: 90
seconds into a run and every 45 seconds after, a hunter climbs out of the rock
behind the player over 1.6 s, announced by sound, a notice and a dimming light,
and chases without ever giving up. Each rise raises the threat level; hunters
get faster and bite harder up to level 3 and keep coming at that strength
after, so a late hunter still cannot outrun an empty-pack sprint or one-shot a
full-health player. It is the counterweight to "one more seam".

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Creature AI, Run Flow, Asteroid World, Player Controller`

## Overview

Hunter Escalation is the hazard that worsens the longer the player stays (the
MVP's required item 2). Ninety seconds into a run, and every 45 seconds after,
a **hunter** climbs out of the rock behind the player: a burrower that is
faster, bites harder and never gives up (Creature AI, R9). Each one raises the
run's **threat level** by one; the first three levels make hunters stronger,
and after that they keep coming at level-3 strength. A warning sound and a
line on the Run HUD announce each rise, the asteroid's fill light dims one
step, and the hunter needs a second and a half to climb out, so the player
always sees it coming (Pillar 2).

The system owns when hunters rise (the schedule), where (behind the player, on
walkable ground, never on safe ground), how strong each is (the tier scaling,
capped), how many may be out at once, and when a hunter gives up for good
(stuns to send it away). Creature AI owns how a hunter moves and bites; Run
Flow owns the run clock this system reads.

It is the counterweight to "one more seam" (concept, Short-Term: "hunters rise
the longer you stay, so pressure rises with the value carried"). The prototype's
retest tuned it (first hunter 150 → 90 s, interval 70 → 45 s) until leaving was
a hard choice.

## Player Fantasy

**We stayed too long.** Four minutes in, the pack two-thirds full, a grinding
roar comes from behind and the light dims a shade. The player turns: rock
splitting twenty metres back, something with more spines than the last one
pulling itself out. They have a second and a half. Run, or stand and drill it
in the face until it gives up? Every minute they stay, the next one is worse.

*Pillar 1*: "pressure rises with the value carried": the longer the run, the
fuller the pack and the worse the hunters.
*Pillar 2*: every rise is announced by sound, light and a climb-out the player
can see; hunters never appear in front of them or out of nowhere.
*Pillar 3*: hunters never give up; a player who stays too long with a full
pack will be caught.

Specialist lens (creative direction, in-session; framing **Direct**). Three
framings were weighed:

1. **"We stayed too long"** (chosen; the art bible's Section 2 phrase).
   Asks: a steady, announced schedule; visible growth per level; a counter
   (stuns) that costs noise and time.
2. **"The rock wakes up"**: escalation as the whole asteroid stirring.
   Rejected: den creatures already carry that; hunters must read as a
   different, chasing threat.
3. **"Boss timer"**: one big creature at a fixed time. Rejected: bosses are the
   planet trade's (Pillar 4, Tier 3); and a single spike is less readable than
   a steady climb.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Gameplay; *AI, pathfinding, behavior* row (game-designer primary,
ai-programmer and systems-designer supporting), plus art-director for the
per-level look the art bible already specifies.

- **game-designer.** The schedule is the run's pressure curve; it must make
  leaving a hard choice (retest round 2) without becoming a timer that forces
  the run to end early (hunters never stop the player leaving: the exit is on
  safe ground). Warns: unbounded scaling makes late runs unwinnable, not tense.
- **systems-designer.** Two prior findings bind this system: a level-5 hunter
  at the prototype's steps outruns a sprint (Creature AI F2) and bites over
  Health & Damage's 50 hp cap. Cap the scaling at level 3: speed 5.72 m/s
  (under 6.2), bite 32 hp (`bite_step` 0.15, so every level still needs 4
  bites and passes Creature AI F1's 6 s time to kill).
- **ai-programmer.** Rise points must be valid navigation, behind the player,
  outside safe ground and out of rock; a pool limit keeps the budget at 26
  creatures.
- **art-director.** Each level: leaner and larger, one more spine, more small
  magenta points (art bible, Section 5); the fill light dims and cools one step
  per level (Section 2), subject to the 60 fps check.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) uncapped tiers (prototype) or capped scaling: **capped at level
3**, hunters keep coming after it (chosen; answers Health & Damage OQ2 and
Creature AI OQ1); (b) hunters rise while the player is on safe ground or not:
**not**; the schedule waits (chosen; prototype); (c) a persistent threat
counter on the HUD or a notice per rise: **a notice per rise**, with level
shown by the hunter's body and the light (chosen; the art bible's four HUD
elements); (d) the stun limit to send a hunter away growing per level
(prototype) or fixed: **grows**, 2 + its scaled level (chosen).

**R1. The schedule.** From the run's start (Run Flow's run clock), the first
hunter rises at `hunter_first_s` (90 s) and each next one `hunter_interval_s`
(45 s) after the previous **rise** (F1). If a rise cannot happen at its time
(R4), it is retried every `rise_retry_s` (6 s) and the next interval counts
from when it does rise. The schedule runs only In Run, on ticks (paused time
does not count).

**R2. Threat level and scaling.** Each rise raises the run's **threat level**
by 1 (the first hunter is level 1). A hunter's **scaled level** is
`min(threat level, scale_cap_level)` (3). Its speed and bite are the burrower's
scaled by that (F2): level 1: 4.84 m/s, 25 hp; level 2: 5.28 m/s, 29 hp;
level 3 and above: 5.72 m/s, 32 hp. Its look follows the threat level (spines,
size, points; art bible), so the player still sees the climb after the cap.
The threat level resets to 0 at the next run.

**R3. Where a hunter rises.** A rise point is chosen (with the run's seeded
generator, Run Flow F1) behind the player: within ±`rise_arc_deg` (75°) of
directly behind their facing, at `rise_dist_m` (24 m) ±20%. The point must be on
the asteroid's navigation: each candidate is sampled onto the burrower's
creature navigation within `rise_sample_m` (1.0 m; ADR-0011 D8), and a
candidate with no navigation that close (inside rock, over a pit) is invalid.
It must also be outside safe ground by at least `rise_safe_margin_m`
(4 m), not inside rock, and not within `rise_clear_m` (2 m) of a creature. Up to
`rise_tries` (14) candidates are tried in one tick; if none is valid, the rise
waits (R1's retry). When a point is found the rise happens and raises the run
event **`HunterRose{level}`** (the new threat level) in that tick's change list
(ADR-0014 D4, amended 2026-12-03); the Run HUD notice, the light dim step and
the rise sound (R5) read that event.

**R4. When a hunter does not rise.** No rise while the player is on safe
ground, dead, or while `hunter_pool` (8) hunters are already out (in any of
Creature AI's hunter states but Gone: Rising, Chasing, Winding up, Stunned). The schedule then retries every 6 s (R1).

**R5. Rising.** The hunter is created by Creature AI at the point in its Rising
state for `rise_s` (1.6 s): it climbs out, with the rise sound and the Run HUD
notice ("Something bigger is coming", once per rise) and the light dim step
(Visual Feedback & Lighting). It cannot bite while rising. Then it chases
(Creature AI, R9) and never gives up.

**R6. Sending a hunter away.** A hunter stunned `stuns_to_flee + scaled level`
times (2 + level: 3, 4, 5) burrows away (Creature AI's Gone) when the last
stun ends and leaves the pool; the threat level does not fall. Otherwise a
hunter stays until the run ends (it waits at the safe edge if the player is on
safe ground, Creature AI R9).

**R7. What hunters never do.** Rise in front of the player or within view
straight ahead, rise on safe ground, enter safe ground, rise while the player
is safe, exceed the scaling cap, or carry over between runs. They never stop
the player from leaving: the exit is on safe ground.

**R8. Deterministic.** Rise times are pure functions of the run clock and the
waits; rise points come from the run's seeded generator, so the same run seed
and the same player path give the same hunters.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Where hunters rise (Tier 2b and 3).** Hunters do not rise on moon
  outposts (Stealth & Guard AI R13: the security level is the heist's
  escalation). On planets they rise as on asteroids with the destination's
  hunter definition (`creature.brute`; Melee Combat & Bosses R13); the scaled
  bite must stay within the one-hit cap at every tier (25 × (1 + bite step ×
  tier) ≤ 50) and meet Creature AI F1, the same checks as for burrowers (the
  brute fails F1 at level 3: Open Questions, 5).

### States and Transitions

The schedule (per run):

| State | Meaning | Ends when |
|---|---|---|
| **Waiting** | Before the next rise time | Run clock reaches it → Due |
| **Due** | A rise should happen | A valid point and room in the pool → Rising (threat level + 1) → Waiting; not possible → Retrying |
| **Retrying** | The player is safe, the pool is full or no point was valid | Every 6 s back to Due |
| **Off** | Not In Run | Run start → Waiting (threat level 0) |

Each hunter's own states (Rising, Chasing, Winding up, Stunned, Gone) are
Creature AI's.

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Run Flow (22) | In | Run clock, run start and end, run seed | Run Flow |
| Creature AI (20) | Out | Raise a hunter (point, threat level, scaled speed and bite, flee limit); In: hunter Gone, pool count | Creature AI owns the behaviour |
| Asteroid World (16) | In | `IsSafe`, navigation test, bounds | Asteroid World |
| Player Controller (6) | In | Player position and facing | Player Controller |
| Health & Damage (17) | In (check) | The one-hit cap (50 hp) F2 must meet; `IsDead` | Health & Damage |
| Session & Authority (2) | In | Tick, host authority | Session & Authority |
| Game Data & Tuning (1) | In | `tuning.hunter_escalation` | GDT |
| Run HUD (24) | Out | The rise notice | Run HUD owns the look |
| Visual Feedback & Lighting (25), Audio (26) | Out | Threat level (light step), rise events (`HunterRose{level}`, R3) | Presentation |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable run at its minimum, maximum and 0. Values are the
retest's (round 2), with the new scaling cap. One positive loop, intended and
bounded: the longer a run, the more hunters and the harder they hit; the cap
and the pool bound it, and the exit ends it.

### F1. Rise times

The rise_time formula is defined as:

`t_1 = hunter_first_s`; `t_n = t_(n−1, actual) + hunter_interval_s`; with no waits, `t_n = hunter_first_s + (n − 1) × hunter_interval_s`, and the count by run time `T` is `n(T) = floor((T − hunter_first_s) / hunter_interval_s) + 1` for `T ≥ hunter_first_s`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| hunter_first_s | float, `s` | 20 to 600 | data file (90) | First rise |
| hunter_interval_s | float, `s` | 10 to 300 | data file (45) | Gap between rises |
| T | float, `s` | 0 to `max_run_s` | calculated (Run Flow's run clock) | Run time |
| n(T) | int, `count` | 0 and up | calculated | Hunters risen by time T (without waits) |

**Output Range:** 90 s, 135 s, 180 s, 225 s… Level 3 (the scaling cap) at 3:00;
by Oxygen's longest run (806 s) 16 hunters have risen, of which at most 8 are
out at once (R4). A 10-minute run sees 12 rises. `hunter_interval_s` is never 0
(its range). Waits (the player safe, the pool full) only delay rises.
**Example:** T = 300 s: floor(210 / 45) + 1 = 5 hunters.

### F2. Scaled speed and bite

The hunter_scaling formula is defined as:

`k = min(threat_level, scale_cap_level)`; `speed = burrower_speed × (1 + speed_step × k)`; `bite = round(burrower_bite × (1 + bite_step × k))`; CI requires `speed < sprint_speed − escape_margin_mps` and `bite ≤ one_hit_max_share × max_health` at `k = scale_cap_level`, and Creature AI's F1 (`t_kill ≥ time_to_kill_min_s`, with the burrower's wind-up and cooldown) at every `k` = 1 to `scale_cap_level`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| threat_level | int, `count` | 1 and up | calculated (R2) | Rises so far this run |
| scale_cap_level | int, `count` | 1 to 10 | data file (3) | Highest level that still scales |
| burrower_speed, burrower_bite | float / int | — | data file (Creature AI: 4.4 m/s, 22 hp) | The base burrower |
| speed_step | float, `share` | 0 to 0.5 | data file (0.1) | Speed added per level |
| bite_step | float, `share` | 0 to 1 | data file (0.15) | Bite added per level |
| time_to_kill_min_s | float, `s` | 3 to 20 | data file (Creature AI: 6) | Shortest time one creature may take to kill a full-health player (Creature AI F1) |
| sprint_speed | float, `m_per_s` | 3 to 12 | data file (Player Controller: 6.2) | Sprint |
| escape_margin_mps | float, `m_per_s` | 0 to 1 | data file (0.3) | Least an empty-pack sprint must out-pace the top hunter by |
| one_hit_max_share, max_health | — | — | data file (Health & Damage: 0.5, 100) | The one-hit cap (50 hp) |

**Output Range:**

| Scaled level | Speed | Bite | Hits from full health | Time to kill (Creature AI F1) |
|---|---|---|---|---|
| 1 | 4.84 m/s | 25 hp | 4 | 7.7 s |
| 2 | 5.28 m/s | 29 hp | 4 | 7.7 s |
| 3 (cap) | 5.72 m/s | 32 hp | 4 | 7.7 s |

At the cap: 5.72 < 6.2 − 0.3 = 5.9 and 32 ≤ 50: passes; every level takes 4
bites, 0.8 + 3 × 2.3 = 7.7 s ≥ 6: passes. A bite of 34 or more (3 bites,
5.4 s) fails F1, so a `bite_step` above 0.17 fails at the cap: the earlier 0.3
(bites 29, 35, 42) failed at levels 2 and 3. The bite step is felt once the
player has taken other hits (on a player at 64 hp a level-3 bite is the
second of two, a level-1 bite the second of three). An empty-pack sprint
gains 0.48 m/s on a top hunter (10 m in 21 s), a full-pack sprint (3.1 m/s)
gains nothing, so stunning or the safe ground is the way out. A cap of 4 would
give 6.16 m/s and fail the margin; the prototype's uncapped steps fail both
checks at level 5 (Creature AI F2, Health & Damage F2). `speed_step` and
`bite_step` at 0 make every hunter a plain burrower that never gives up.
**Example:** threat level 7: k = 3: 5.72 m/s, 32 hp.

### F3. Stuns to send away

The flee_stuns formula is defined as:

`stuns = stuns_to_flee + k`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| stuns_to_flee | int, `count` | 1 to 6 | data file (Creature AI's burrower: 2) | The base limit |
| k | int, `count` | 1 to `scale_cap_level` | calculated (F2) | Scaled level |
| stuns | int, `count` | 2 and up | calculated | Stuns before the hunter burrows away |

**Output Range:** 3, 4, 5 for levels 1 to 3 and above. At 0.4 s of drilling
per stun and 2.6 s of stun each, sending a level-3 hunter away takes at least
5 stuns, about 15 s of standing and drilling with noise: a real cost, so
running for the ship is often better.
**Example:** a level-2 hunter: 4 stuns.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If the player is on safe ground when a rise is due**: no rise; retried every
  6 s; the next interval counts from the actual rise (R1, R4).
- **If 8 hunters are out**: no rise until one is sent away; the threat level
  waits too.
- **If no valid point exists behind the player** (backed against a wall at the
  Deep's end): up to 14 tries, then a retry in 6 s; never a point in front.
- **If the player turns round during the 1.6 s rise**: they see it climb out;
  that is the warning working.
- **If the player dies**: no more rises (R4); existing hunters stay until the
  run ends.
- **If the player is recovered (Asteroid World, R7 and F4)**: hunters keep
  chasing (they never give up). While a hunter chases, the chosen point ignores
  the chasers' clearance and is never closer to the ship than the player's last
  grounded position, so recovery never shakes a hunter; the pause-menu return
  is refused while an awake creature within 20 m has a path to the player
  (Run Flow, R11).
- **If a hunter cannot reach the player** (no path): Creature AI's rule; it
  waits at the nearest reachable point.
- **If the run is paused**: the schedule stops (ticks).
- **If a hunter is sent away**: the pool frees a place; the threat level stays.
- **If the player extracts with hunters chasing**: the run ends; nothing
  carries over.
- **If two rises are due at once** (after a long wait): one rise per due check;
  the next follows `hunter_interval_s` later (no catch-up burst).
- **If `scale_cap_level` is raised to 4**: F2's margin check fails in CI before
  it ships.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Creature AI (20) | Hard | Hunter behaviour (Rising, chasing, never giving up, Gone); burrower base values; F1's time to kill, met by F2 at every level | Approved |
| Run Flow (22) | Hard | Run clock, start, end, seed | Designed |
| Asteroid World (16) | Hard | `IsSafe`, navigation test | Approved |
| Player Controller (6) | Hard | Position, facing; `sprint_speed` for F2 | Approved |
| Health & Damage (17) | Soft | The one-hit cap for F2 | Approved |
| Session & Authority (2), Game Data & Tuning (1) | Hard | Tick; `tuning.hunter_escalation` | Approved |

The systems index (Depends On re-derived 2026-11-30) lists this doc's Hard
upstream rows, matching; Soft rows are kept here only.

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs from this system |
|---|---|---|
| Run HUD (24) | Soft | Rise notices |
| Visual Feedback & Lighting (25), Audio (26) | Soft | Threat level, rise events |

Creature AI is called, not a dependent (cross-GDD review C11, 2026-11-30: a
call is not a dependency): this system passes when and where to raise a hunter,
its scaled values and flee limit in its call, and depends on Creature AI
(upstream row).

## Tuning Knobs

### This system's tuning set: `tuning.hunter_escalation`

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `hunter_first_s` | float | 90 | 20 | 600 | 10 | s | live | No time to scout before pressure | Leaving is easy (retest round 1 at 150: "leaving felt easy") | Retest round 2 |
| `hunter_interval_s` | float | 45 | 10 | 300 | 5 | s | live | Runs collapse in a minute | Pressure plateaus | Retest round 2 |
| `scale_cap_level` | int | 3 | 1 | 10 | 1 | count | restart | Late hunters no worse than early ones | Unescapable, over-cap bites (F2 fails) | F2. `restart` because F2's CI and load checks (escape margin, one-hit cap, Creature AI F1) are proved only for levels 1 to this cap, and hunters already raised hold values scaled from it; a live change would scale hunters past a level no check ran (cross-GDD review N2) |
| `speed_step` | float | 0.1 | 0 | 0.5 | 0.01 | share | live | Hunters no faster than burrowers | F2 fails | Prototype |
| `bite_step` | float | 0.15 | 0 | 1 | 0.05 | share | live | Late hunters no deadlier | Creature AI F1 fails above 0.17 (3-bite kills under 6 s); F2's cap fails from 0.44 | F2, Creature AI F1 (was the prototype's 0.3) |
| `escape_margin_mps` | float | 0.3 | 0 | 1 | 0.05 | m_per_s | restart | A top hunter matches a sprint | Little room for scaling | F2 |
| `rise_dist_m` | float | 24 | 8 | 60 | 1 | m | live | Rises on top of the player | The rise is out of earshot | Prototype |
| `rise_arc_deg` | float | 75 | 30 | 120 | 5 | deg | live | Few valid points | Rises seen from the side, nearly in front | R3 |
| `rise_s` | float | 1.6 | 0.3 | 5 | 0.1 | s | live | No warning (Pillar 2) | A free head start | Prototype |
| `rise_safe_margin_m` | float | 4 | 0 | 15 | 1 | m | live | Rises at the safe edge | The landing approach is hunter-free | Prototype |
| `rise_clear_m` | float | 2 | 0 | 5 | 0.5 | m | live | Overlaps | Fewer points | R3 |
| `rise_sample_m` | float | 1.0 | 0.5 | 2 | 0.25 | m | live | Candidates beside a ledge or a 0.45 m step miss the ground and rises wait | A point inside rock or on a ledge above snaps to ground the player did not expect | R3, ADR-0011 D8. Chosen 2026-12-03 (designer's standing approval): equal to `target_snap_m` 1.0, the snap creature navigation already uses for a point off it; above `ground_snap_m` 0.75 and the burrower's `body_radius_m` 0.6. Min 0.5 is above `step_offset` 0.45 m. Max 2 stays within `rise_clear_m` (2 m) and well inside `rise_dist_m`'s ±20% (4.8 m), so a snap never moves a rise out of its arc |
| `rise_tries` | int | 14 | 1 | 40 | 1 | count | live | Rises fail in tight zones | Cost | Prototype |
| `rise_retry_s` | float | 6 | 1 | 30 | 1 | s | live | Rises the moment the player leaves safety | Long lulls | Prototype |
| `hunter_pool` | int | 8 | 1 | 16 | 1 | count | live | Pressure caps early | Budget (26 creatures) | Prototype |

### Knobs owned elsewhere (pointed to)

- `burrower_speed`, `burrower_bite`, `stuns_to_flee`, `stun_s` (Creature AI).
- `sprint_speed` (Player Controller); the one-hit cap (Health & Damage).
- The run clock and seed (Run Flow).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Sections 2 and 5).

**Art bible principles that apply:** "Hunter: same family, leaner and larger
per tier; spine count; more magenta points per tier, each still small; never a
new colour per tier" (Section 5); "Hunted / escalation: fill dims and cools one
step per hunter tier; shadows deepen" with "Magenta eye-points moving in the
dark" (Section 2), subject to the 60 fps check, with deepening shadows and the
eye-points as the fallback.

| Event | Visual | Audio |
|---|---|---|
| A hunter rises | Rock splits 24 m behind; the hunter climbs out over 1.6 s; dust | A deep grinding roar, positional, then the threat sound (CD note: "a warning sound when a hunter tier rises") |
| Threat level rises | Fill light dims and cools one step (Visual Feedback & Lighting) | A low tone under the ambience, one step lower each level |
| Hunter chasing | The burrower's tells, larger, more spines per level | The burrower's chase sound, deeper per level |
| Sent away | It burrows into the rock | A grinding retreat |

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:hunter-escalation` to produce
> per-asset visual descriptions, dimensions, and generation prompts from this
> section.

## Game Feel

- **A climb, not a cliff.** Pressure rises every 45 s in announced steps; the
  scaling stops at level 3 and only the numbers keep coming.
- **Always a warning.** 1.6 s of climb-out behind the player, with a roar; never
  a hunter in front or out of nowhere.
- **Leaving stays possible.** The exit is on safe ground hunters cannot enter;
  an empty-pack sprint out-paces even a top hunter (F2).
- **Budget.** Rise checks: up to 14 navigation tests in one tick, once per due
  check: under 0.1 ms.

## UI Requirements

- **Rise notice** (Run HUD): "Something bigger is coming", once per rise, on
  the notice line, with the warning sound; no persistent counter (level is
  shown by the hunter's body and the light).
- **Accessibility:** the rise is shown by sound, notice text, light and the
  visible climb; not by colour.

> **📌 UX Flag — Hunter Escalation**: include the rise notice when
> `/ux-design` runs for the Run HUD (`design/ux/hud.md`).

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Hunter behaviour, F1 time to kill, F2 speed bracket, Open Question 1 | [creature-ai.md](creature-ai.md) | R9, F1, F2, Open Questions | R2, R5, F2 |
| One-hit cap, Open Question 2 | [health-and-damage.md](health-and-damage.md) | R6, F2 | F2 |
| Run clock, seed, run start and end | [run-flow.md](run-flow.md) | R4, R5, F1 | R1, R8 |
| `IsSafe`, navigation | [asteroid-world.md](asteroid-world.md) | R5, R9 | R3 |
| `sprint_speed`, escape targets | [player-controller.md](player-controller.md) | R5 | F2 |
| Longest run (806 s) | [oxygen.md](oxygen.md) | F2 | F1 |
| Retest values (90 s, 45 s) | [REPORT.md](../../prototypes/star-haul/REPORT.md) | Tension Retest | Overview, Tuning Knobs |
| "Hunters rise the longer you stay" | [game-concept.md](game-concept.md) | Core Loop | Overview |
| Hunter look, escalation light | [art bible](../art/art-bible.md) | Sections 2, 5 | Visual/Audio |
| CD note: warning sound on a rise | [systems-index.md](systems-index.md) | Creative Director Note | Visual/Audio |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`).

1. **GIVEN** a run with the player never safe and the pool never full, **THEN**
   hunters rise at 90, 135, 180 and 225 s ±1 tick, each raising the threat
   level by 1. *(Logic)*
2. **GIVEN** the player on safe ground at 90 s until 100 s, **THEN** the first
   rise happens at the first retry after they leave (by 102 s at most) and the
   next 45 s after it. *(Logic)*
3. **GIVEN** levels 1, 2, 3 and 7, **THEN** hunters get 4.84 / 25, 5.28 / 29,
   5.72 / 32 and 5.72 / 32 (speed m/s / bite hp). *(Logic)*
4. **GIVEN** the CI run, **THEN** F2 passes at the cap (5.72 < 5.9; 32 ≤ 50) and
   Creature AI F1 passes at levels 1 to 3 (7.7 s ≥ 6); a test set with
   `scale_cap_level` 4 fails the margin, one with `bite_step` 0.3 fails F1 at
   level 2 (35 hp, 5.4 s), and one with `bite_step` 0.6 fails the cap.
   *(Logic)*
5. **GIVEN** a rise, **THEN** the point lies within 75° of directly behind the
   player, 19.2 to 28.8 m away, on navigation, at least 38 m from the ship's
   centre, and never within 2 m of a creature. *(Logic, with a fake
   navigation)*
6. **GIVEN** no valid point (a test map with a wall behind), **THEN** no hunter
   rises and the next try is 6 s later; none rises in front. *(Logic)*
7. **GIVEN** 8 hunters out, **THEN** no rise until one is sent away. *(Logic)*
8. **GIVEN** a rising hunter, **THEN** it cannot bite for 1.6 s, the notice and
   the rise sound are raised once. *(Logic + Audio)*
9. **GIVEN** a level-2 hunter, **WHEN** stunned 4 times, **THEN** it burrows away
   after the fourth stun ends; the threat level stays. *(Integration with
   Creature AI)*
10. **GIVEN** the same seed and the same recorded player path, **THEN** the same
    rise points and times. *(Logic)*
11. **GIVEN** the next run, **THEN** the threat level starts at 0 and no hunter
    is out. *(Logic)*
12. **GIVEN** a capture at levels 1 and 3, **THEN** the level-3 hunter is larger
    with more spines and points, the fill light is two steps dimmer, and no new
    colour appears. *(Visual, lead sign-off)*

**Playtest questions:** does leaving become a hard choice by minute 4 or 5?
Does a late run feel lost or tense?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | Creature AI's Open Question 1 and Health & Damage's Open Question 2 are answered here: scaling caps at level 3, and `bite_step` is 0.15 (bites 25, 29, 32; 7.7 s at every level). Both docs should mark them answered and replace the 42 hp top bite with 32. **Done 2026-11-29: both are marked answered and read 32.** | Creature AI, Health & Damage | Done |
| 2 | Is the light dim per level affordable at 60 fps in the Deep? If not, shadows and eye-points carry it. | technical-artist | First asteroid grey-box |
| 3 | Retest round 2 rests on one run. More runs may move `hunter_first_s` and `hunter_interval_s`. | game-designer | First Milestone B playtest |
| 4 | Should drilling noise speed the schedule up (louder runs draw hunters sooner)? Not in the MVP. | game-designer | Playtest |
| 5 | Later tier: a planet hunter on `creature.brute` (25 hp, 0.7 s wind-up, 1.8 s cooldown) at `bite_step` 0.15 bites 36 at level 3: 3 hits, 0.7 + 2 × 2.5 = 5.7 s, under Creature AI F1's 6 s. Give planet hunters their own bite step or cap, or a longer brute cooldown. **Decided 2026-11-30 by the designer: planet hunters get their own bite cap, set in Tier 3.** | game-designer, Melee Combat & Bosses | Deferred: Tier 3 (planet hunters) |
| 6 | With `bite_step` 0.15 every level kills in 4 bites from full health, so the bite step is felt only after other damage; the body, speed and stun limit carry the climb. Is that enough threat by minute 4 or 5? | game-designer | Deferred (decided 2026-11-30): playtest |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

1. Overview framed both ways; no ADR cited.
2. Player Fantasy "We stayed too long" (of three).
3. **Scaling capped at level 3; hunters keep rising after it.** *Major.*
4. No rises while the player is on safe ground (prototype).
5. A notice per rise, no persistent threat counter.
6. Stuns to send a hunter away grow with its level (prototype).
7. Retest round 2 values kept (90 s, 45 s, pool 8).
8. *(2026-11-29, design review)* `bite_step` lowered from the prototype's 0.3 to 0.15 so hunters meet Creature AI F1 at every level (Creature AI Open Questions, 1).

### Decisions by the designer (2026-11-30, Milestone B reviews)

9. **Hunters pinning a player in a dead-end passage are a playtest signal;
   no rule change** (Creature AI, Open Questions 8).
10. **Planet hunters get their own bite cap, set in Tier 3** (Open Questions,
    5).
11. Whether hunters feel threatening enough by minutes 4 and 5 is deferred to
    the playtest (Open Questions, 6).

### Decisions by the designer (2026-11-30, cross-GDD review)

12. Decided 2026-11-30 by the designer: **the median run length (about 5
    minutes, against the concept's 10 to 15) is a playtest item for the
    first Milestone B playtest**; `hunter_first_s` and `hunter_interval_s`
    are tuned there, with Run Flow (cross-GDD review D2; see also Open
    Questions, 6). No rule changes now.
