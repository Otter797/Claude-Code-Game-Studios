# Run Flow

> **Status**: Approved (design review 2026-11-30, narrow lean re-review)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (ADR-0011 and ADR-0009 sync, designer confirmed: R11 a rooted creature (the spitter) never refuses Return to a recovery point, and the refusal is computed each tick and published (ADR-0011 D7); R7 names Input's Death screen context); 2026-11-30 (gate-concern fixes, cross-GDD review r2: N1: AC 22 holds once the run-end write lands; N2: `safe_radius` gives its `restart` reason; C13: Game Data & Tuning upstream; Input, Crafting, Home HUD upstream, Mining, Oxygen downstream; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review C1: "build" apply values now `restart`, column headed Apply; S2: a quit from the death screen counts as a death (R7, AC 22); C3: the launch line names the hammer rack; D2 playtest item); 2026-11-30 (designer decisions from the Milestone B reviews: "Killed by a hunter" on the death screen, R11's refusal only for an awake creature with a path to the player); 2026-11-29 (design review, lean: run-start count moved into `BeginRun`, first-prompt rule, death-screen press and timing, R11 wording, ACs 16 to 22; earlier: profileSeed in the save; later-tier additions requested by Ship & Destination Map, Farming, Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 3 (Bright world, real stakes), Pillar 2 (Risk is a choice), Pillar 1 (The haul is the heartbeat)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 3 is served by rules: death and abandoning both lose everything carried (R7, R10) with a plain death screen and no consolation; no abandon option that keeps tools. Pillar 2 by a launch prompt that cannot be skipped without showing the forecast, the preview, home readiness and the stake (R2), with nothing but the canister limit refusing a launch (R3). Pillar 1 by extraction in one press with the haul kept in the pack (R6). Anti-pillars hold: the run clock is never shown as a countdown and never ends a run (R5); no missions. Note: R1 answers the designer's open question on where runs launch (the ship in the valley); flagged for the designer's review (Open Questions, 1).

## Summary

Run Flow is the run from start to finish: the ship in the valley opens a
launch prompt showing the storm forecast, what the player carries and what is
at risk; the player lands on the asteroid with a full tank, full health and
the best drill; they extract with one press at the ship's exit or die and
lose everything carried. It owns the run's states and single outcome, the
launch checks, the death screen, the run seed and clock, and the statistics,
and hands the end of the run to Session & Authority, which applies storms
first and then saves.

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Session & Authority, Save & Load, Health & Damage, Oxygen, Asteroid World, Pack, Tools & Gear`

## Overview

Run Flow is the run from start to finish: the player uses the ship in the
valley, reads the launch prompt (the storm forecast, what they carry and what
is at risk) and commits; they land on the asteroid at the ship's ramp with a
full tank, full health and the best drill in hand; they play until they
**extract** by using the ship's exit, or **die**; and the run ends. On a death
everything carried is lost: the pack, every tool, every canister (Pillar 3).
On extraction the haul comes home in the pack. Quitting or crashing mid-run is
an abandoned run, resolved as a death at the next start (Save & Load).

Run Flow is a state machine and a coordinator (TD-SYSTEM-BOUNDARY: "Run Flow
stays a state machine"). It owns the run's states and outcome, the launch
prompt's content and its checks, the extraction and death rules, the death
screen's content, the run's seed and clock, `safe_radius`, the pause-menu
return to a recovery point on a run, and the run statistics. It never calls
Storms or Stash itself: it raises the end of the run and Session & Authority
carries out the sequence (storms first, then the haul, then the write), as
ADR-0003 fixes.

In Milestone A there are no runs: the ship can stand in the valley; its launch
prompt opens but Launch is refused with "The asteroid run is not ready yet"
(R3, Edge Cases), and nothing else
in the valley depends on this system.

## Player Fantasy

**The airlock closing behind you with a full pack.** The run is a story with a
beginning, a turn and an end the player chooses. At the ramp the prompt
says what they are staking: "Carrying: basic drill, hammer, 2 canisters · At
risk 95 · Storm in 41:12, Normal · Nothing will be lost". In the Deep, the turn:
the pack is worth 590 and the ring is in magenta. The walk back. The ramp.
"E  Leave with 590". The door seals, the sun floods in (art bible, Section 2),
and they are home with the haul still on their back. Or the screen drains to
grey and a plain line says "Killed by a burrower. Lost: 590 worth, basic drill,
hammer, 1 canister."

*Pillar 3*: "Debating softening a loss to match the art or keeping the sting,
this pillar picks the sting." A death loses everything carried and says so
plainly.
*Pillar 2*: "The player always decides how much to stake." The launch prompt
shows the stake and the storm before the player commits; leaving is always one
press away once at the ship.
*Pillar 1*: the run exists to bring the haul home; extraction is the moment the
whole game builds to.

Specialist lens (creative direction, in-session; framing **Both**, a
coordinator with direct moments). Three framings were weighed:

1. **"The airlock closing behind you"** (chosen): the run as a chosen story,
   ending in relief or a plain loss. Asks: a launch prompt that shows the
   stake; extraction in one press; a death screen with no softening.
2. **"Mission control"**: objectives, timers, a briefing. Rejected: anti-pillar
   "NOT a story campaign with fixed missions" and "NOT timers that force a
   run".
3. **"Roguelike descent"**: escalating floors and run modifiers. Rejected: one
   asteroid in the MVP; the escalation is Hunter Escalation's.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Core; *Foundation/Infrastructure* row (systems-designer primary;
gameplay-programmer and engine-programmer supporting), with game-designer
added for the run's beats and ux-designer for the launch and death screens.

- **systems-designer.** A small state machine with one entry (launch) and
  three exits (extract, die, abandon), each mapped onto Session & Authority's
  sequence; one end-of-run event per run; the outcome decided once.
- **gameplay-programmer.** Every run-start reset in one place (tank, health,
  creatures, seams, equip, placement) in a fixed order; deterministic run seed.
- **engine-programmer.** The run scene loads after the marker write (ADR-0003);
  the home scene after the end write; both behind "Saving…" (Session &
  Authority).
- **game-designer.** The launch prompt is where the bet is placed; the exit is
  where it is cashed. Warns: an "abandon run" button that keeps tools would be
  a free escape; quitting must cost what death costs.
- **ux-designer.** The launch prompt cannot be skipped without having shown the
  forecast (art bible, Section 7); the death screen says exactly what was lost
  and why; the exit press needs no confirmation (the player is safe there).

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) where runs launch from (Home Valley's Open Question 1, the art
bible's Section 6 open question): **the ship stands in the valley** on the
primary arrival point's reserved clearance, and using it opens the launch
prompt (chosen; *major*: answers a question the designer had left open); (b)
extraction by stepping into the exit or by pressing: **one press of Interact
inside the exit volume** (chosen; no accidental extraction); (c) a deliberate
"Abandon run" option: **none in the MVP**; quitting already costs what a death
costs (chosen); (d) a lethal hit and an extraction in the same tick: **the one
Session & Authority processed first wins** (chosen; Health & Damage OQ3).

**R1. The ship in the valley.** The ship stands on Home Valley's primary
arrival point clearance, the landing pocket outside the building ground (its
R3 reserved that space for a launcher). Its footprint and ramp must fit that
clearance with 2 m to spare: footprint radius plus ramp length at most
`arrival_clearance_radius_m` − 2 m (8 m with Home Valley's provisional 10 m);
the exact sizes come from the ship's model, and Home Valley's radius follows
them (its Open Questions 11). The player spawn is at the ramp's foot, 12 to
16 m horizontally from the building ground's corner, and the landing pocket
reaches about 30 m out from that corner (Home Valley R3). The one
made, straight-edged thing in the valley, with its cream beacon (art bible,
Section 6). It is not a building piece, cannot be moved or damaged, and storms
never touch it. Interact on its ramp ("E  Launch run") opens the **launch
prompt**. The player arrives home standing at its ramp (Home Valley's arrival
point). The ship is not flyable in the MVP (concept: "The ship as a flyable
vehicle" is not in the MVP); launching cuts to the run.

**R2. The launch prompt.** A slate panel (Home HUD & Panels' frame) showing,
top to bottom, and never skippable without being shown (art bible, Section 7):

1. **The storm forecast, large**: countdown, strength pips and word, and the
   preview line (Storms, R4 and R5), with "Home ready" or "Home not ready"
   (Building's `IsHomeReady`, R12).
2. **What you carry**: every tool by name ("No drill" if none: Tools & Gear,
   R11), canisters "2 of 2", and the pack's contents summary.
3. **At risk**: Economy's at-risk worth (its R9), the number in Haul Amber.
   In the MVP, every launch prompt opened while `stats.runsStarted` is 0
   (the profile's first launch prompt, and again after a Stay or a cancelled
   launch, which leave the count at 0) adds two lines under it:
   "Quitting or crashing from launch loses everything you carry." and
   "A crash just after extracting can lose the haul until the save lands."
   (Session & Authority owns the disclosure, its decision 32 and open
   conflict 8: "from launch" covers a cancelled launch too.)
   When any stash holding items, or the hammer rack holding the hammer, is
   not sheltered, a line in the warning style: "N stashes are exposed and
   hold items", "N stashes and the hammer rack are exposed and hold items"
   or "The hammer rack is exposed and holds the hammer" (Stash R12, decided
   2026-11-29; the rack added 2026-11-30, cross-GDD review C3). Information
   only: it never refuses a launch (R3).
4. Buttons: **Launch** (Confirm) and **Stay** (Back).

**R3. Launch checks.** Launch is refused, with the reason on the prompt's
message line, if:

- more than `canister_carry` (2) canisters are carried: "Take at most 2
  canisters" (Oxygen, R6);
- the session is not At Home or a waited write is pending ("Saving…",
  Session & Authority);
- Milestone A: "The asteroid run is not ready yet".

Nothing else refuses a launch: no drill, a damaged home, an imminent storm and
a full pack of ore are all allowed and shown (Pillar 2: the player decides the
stake). A launch with no drill shows "No drill" in the carry list.

**R4. Starting the run.** Launch sends Session & Authority's launch run
request (its R12). `BeginRun(carried)` writes the run marker (everything
carried) **and `stats.runsStarted` += 1 into the model together**, so the
snapshot written and waited for holds both: this is the run-start write. If
the launch is cancelled (the write fails or times out, or the scene load
fails), the marker is removed and `stats.runsStarted` is put back in the same
step, so the marker-free snapshot holds neither and a cancelled launch counts
as no run. Then the run scene loads; then, in this order, in one Simulation
step before In Run's first tick:

1. Draw the run seed (F1, from the count before this launch's increment:
   `stats.runsStarted` − 1) and start the run clock at 0.
2. Asteroid World loads fresh (its R8): seams full; Creature AI places every
   den's creature asleep at its den.
3. Health & Damage `ResetForRun` (full health); Oxygen `ResetForRun` (full
   tank).
4. Player Controller places the player at Asteroid World's landing point.
5. Tools & Gear's arrival equip (best drill, its R7).

The count is never raised again in this step (it rose in `BeginRun`). If the
run-start write is lost and Save & Load R7 rebuilds the launch save from the
play-time note, the rebuild adds the same 1, so F3's counter identity holds
for a crash at any point: a run that reached the marker is counted started
exactly once and resolves as extracted, died or abandoned exactly once.

**R5. The run clock.** Run Flow counts the run's play time from 0 (ticks, so
it stops while paused). It is read by Hunter Escalation (when hunters rise) and
by the run statistics; it is never shown as a countdown and never ends a run by
itself (anti-pillar: no timers that force a run). Oxygen is the run's clock for
the player.

**R6. Extraction.** Inside the exit volume at the ship's ramp (Asteroid World,
R5; always on safe ground) the prompt reads "E  Leave with [worth]", where
[worth] is the pack's current worth (Economy F5, the same number the Run HUD
shows; not F3's haul, which subtracts the launch worth). Interact
there raises the end of the run with outcome **extracted**. Nothing else
extracts: walking past the ship does not. There is no confirmation and no hold:
the player is safe there, and the press is the decision. The haul stays in the
pack (Stash, R6); tools and canisters come home with the player.

**R7. Death.** When Health & Damage raises Died, Run Flow:

1. Shows the **death screen** in the In Run scene (the body still falls; the
   world drains to grey, art bible): "Killed by a burrower" / "Suffocated" /
   "Killed by a spitter" / "Killed by a hunter" (a bite whose cause carries a
   hunter level, Health & Damage R3 and R5), then "Lost:" with the pack's worth, every tool by
   name and the canisters, in grey, with no consolation.
2. After `death_screen_min_s` (3 s), a fresh press of Confirm, Interact or
   Click (one that starts after the screen appears; a button held from before
   does not count), or `death_screen_max_s` (12 s), raises the end of the run
   with outcome **died**. Pause is not a dismiss press: it opens the pause
   menu, where Quit first raises the end of the run with outcome **died**, as
   a dismiss would, and then quits: a quit from the death screen counts as a
   death (decided 2026-11-30 by the designer, cross-GDD review S2; Input's
   Death screen context, its R4, makes these presses live, designer
   2026-12-01, ADR-0009 choice B), and
   Session & Authority handles it as a quit in Ending Run after a death (no
   confirmation; the run-end write is waited for). Both times are counted in
   ticks from Died, so they stop while paused. The cause line comes from a
   string table keyed by the cause's kind and source definition; a cause with
   no entry shows "Killed" and logs the missing key.
3. In the end sequence, the player's two carried containers are cleared
   through Economy's death sink: `Clear(carried.<playerId>.pack, death)` (ore,
   materials and the canisters, which ride in the pack) and
   `Clear(carried.<playerId>.tools, death)` (Pack R3, Tools & Gear R10).
   Loose units on the asteroid go to the left-in-the-world sink.

**R8. One outcome per run.** The first of extraction or death that Session &
Authority processes in a tick decides the outcome; anything after it in the
same tick is ignored, and exactly one end-of-run event is raised (Session &
Authority's edge case). A player who dies on the tick after pressing Leave has
extracted; one whose lethal hit was processed first has died.

**R9. The end of a run.** Run Flow raises the end with its outcome and never
calls Storms or Stash; Session & Authority's Ending Run then, in order: calls
`AdvanceTo` (storms that passed during the run, before anything else); places
the haul (nothing to place: it stays in the pack, Stash R6; on a death the
death sink has run); calls `EndRun(outcome)`, which updates the statistics
(F3) and clears the marker; writes and waits; loads the home scene. The player
is placed at the ship's ramp; Tools & Gear's home equip runs; Home HUD & Panels
shows any statements in order (abandoned run first, then "While you were away"
from Storms). **No extraction result is shown before the run-end save is
written**: the haul's worth and any result line or statement appear only
after the waited write lands, so the game never shows a result a crash could
still take back.

**R10. Abandoned runs.** Quitting during a run (except from the death screen,
which R7 ends as a death with no confirmation) asks Session & Authority's
confirmation ("Quitting now ends the run. Everything you carry will be lost.").
A quit or crash leaves the marker; at the next start Session & Authority
resolves it (storms for the time actually played, carried items lost, marker
cleared) and Run Flow's part is the statistics: `stats.abandonedRuns` += 1.
The abandoned-run notice is Save & Load's (its UI Requirements 4), not Run
Flow's. The
loss equals a death's; there is no other way to end a run early in the MVP.

**R11. Getting unstuck on a run.** The pause menu on a run offers **Return to
a recovery point**: Asteroid World's F4 choice. It is refused with "Not now:
something is close" while any awake creature within `recovery_refuse_m`
(20 m) of the player has a navigation path to them (Creature AI R8), so it is
never an escape (Player Controller, Open Questions 11). An awake creature
nearby that has no path to the player (a player in a pit it cannot enter)
does not refuse it (designer, 2026-11-30). **A rooted creature (the spitter)
never refuses it**: it cannot move, so it has no navigation path to anyone,
and walking away also escapes it (designer, 2026-12-01, ADR-0011 choice A). A
player further than `target_snap_m` (1.0 m) from ground a creature fits on
has no path (Creature AI R8). The refusal is computed in Run Flow's tick
step every tick of a run and published, so the pause menu reads the state at
the moment of pausing (ADR-0011 D7). The option is always listed in the
pause menu on a run; the refusal lifts as soon as no awake creature within
`recovery_refuse_m` has a path to the player.
Player Controller's automatic stuck rule (a player Sliding without net
movement) places the player itself and is never refused; the pause option is
for what that rule does not detect, a player standing in a pit or a ring of
their own walls (Player Controller R9).

**R12. Safe ground.** Run Flow owns `safe_radius` (34 m, `tuning.run_flow`;
Game Data & Tuning R4), passed to Asteroid World, which answers `IsSafe`.

**R13. The longest run.** `max_run_s` (provisional 900 s) is the longest a run
can last; Storms' pacing warning (its F3) reads it. A CI check requires it to be at
least Oxygen's longest run and less than Storms' shortest interval (F2).


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **The destination (Alpha; Ship & Destination Map R4 to R6, R11).** The
  launch prompt (R2) gains, directly under the forecast, a **destination row**
  ("Destination: [name], richness and danger pips, [Change]") and, when the
  chosen destination's best ore needs a drill tier above every carried drill,
  the line "Best ore here needs the better drill" (information, never a
  refusal: R3 is unchanged). A fourth button, **Ship**, opens the ship panel.
  R4's step 2 loads the chosen destination's layout. A launch request naming a
  destination whose `range_tier` is above the ship's tier is Malformed. The run
  marker records the destination id (Save & Load, format version 2).
- **Fed (Alpha; Farming R9).** The prompt shows "Fed: +N health" under the
  carry list, or "Not fed" when a meal is in the pack or a stash in range. R4's
  step 3 calls `ResetForRun` with the fed bonus (Health & Damage), and fed is
  cleared in that step whatever the outcome; a launch that fails before the run
  starts keeps it.
- **Per-trade longest run (Tier 2b and 3; Stealth & Guard AI F5, Melee Combat &
  Bosses F4).** `max_run_s` becomes a value per trade: mining 900, heist 1,800,
  planet 2,700. F2 is checked per trade against that trade's longest run
  (Oxygen's tank and canisters at that trade's drain); every value stays below
  Storms' `interval_min_s` (3,000), and Storms' pacing warning (its F3) reads
  the largest.
  First-Run Guidance's F5 reads mining's, since the first run is a mining run.
  Until heists ship only the mining value exists, so the MVP is unchanged.
- **Death causes (Tier 2b and 3).** The death screen adds "Stunned by a
  warden" (`bolt`) and, on planets, "Killed by a brute", "Killed by a skitter"
  and "Killed by the Grove Titan" (`swing`, `lunge`, `sweep`, `slam`, `charge`).

### States and Transitions

Run Flow's run states (inside Session & Authority's session states):

| Run state | Session state | Meaning |
|---|---|---|
| **Home** | At Home | No run; the ship's launch prompt available |
| **Prompt** | At Home | The launch prompt is open (Input: Panel context) |
| **Launching** | Launching Run | Marker write, run scene load (Session & Authority) |
| **Out** | In Run | Playing: tank and health running, creatures live |
| **Dead** | In Run | Died raised; the death screen is showing |
| **Ending** | Ending Run | End raised (extracted or died); Session & Authority's sequence |

| From | To | Trigger |
|---|---|---|
| Home | Prompt | Interact on the ship's ramp |
| Prompt | Home | Stay or Back |
| Prompt | Launching | Launch, checks pass (R3) |
| Launching | Home | Marker write or scene load failed (Session & Authority; a message names the failure); the marker and the `runsStarted` increment are both undone (R4) |
| Launching | Out | Run scene loaded; R4's start step done |
| Out | Ending (extracted) | Interact in the exit volume (R6) |
| Out | Dead | Died (R7) |
| Dead | Ending (died) | A fresh press after 3 s, or 12 s |
| Ending | Home | Home scene loaded (R9) |
| Out or Dead | (session Stopping) | Quit confirmed: an abandoned run (R10) |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Session & Authority (2) | Both | Out: launch run request, the end-of-run event with its outcome. In: session states, the run hooks `BeginRun(carried)` / `EndRun(outcome)`, "Saving…", the quit confirmation | Session & Authority carries out the sequences |
| Save & Load (7) | Out | `runMarker` content (through `BeginRun`), `stats` | Save & Load owns the store |
| Health & Damage (17) | Both | Out: `ResetForRun`. In: Died with cause | Health & Damage |
| Oxygen (19) | Both | Out: `ResetForRun`. In: `canister_carry` for the launch check; F2's longest run | Oxygen |
| Asteroid World (16) | Both | Out: `safe_radius`, run start. In: landing point, exit volume, recovery choice (F4) | Asteroid World |
| Creature AI (20) | Both | Out: run start (spawn asleep), seed, run end. In: whether an awake creature has a navigation path to the player (R11) | Creature AI |
| Pack (8), Tools & Gear (9), Ore & Item Economy (4) | Out | The death sink `Clear(death)`; carried list and at risk for the prompt; arrival equips | Economy owns sinks |
| Stash (12) | None directly | The haul stays in the pack (Stash, R6) | Stash |
| Storms (14) | None directly | Forecast and preview on the prompt (read); `max_run_s` for its pacing warning (F3); Session & Authority calls `AdvanceTo` | Storms |
| Building (11) | In | `IsHomeReady` for the prompt | Building |
| Home Valley (5) | In | The primary arrival point (the ship's place and the player's return) | Home Valley |
| Hunter Escalation (23) | Out | The run clock, run start and end | Hunter Escalation |
| Player Controller (6) | Out | Placement at the landing point; Dead stops input (from Health & Damage) | Player Controller |
| Home HUD & Panels (15), Run HUD (24) | Out | Launch prompt content, exit prompt, death screen content | HUDs own the look |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable run at its minimum, maximum and 0. Run Flow is a
state machine; its formulas are the seed, one cross-system check and the
statistics. No feedback loop.

### F1. The run seed

The run_seed formula is defined as:

`run_seed = hash64(profile_seed, runs_started)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| profile_seed | int, 64-bit | any | save (`profileSeed`, Save & Load R2: drawn once when the profile is created) | The profile's seed |
| runs_started | int, 64-bit, `count` | 0 and up | Save & Load `stats` (`runsStarted` − 1 at R4 step 1, since `BeginRun` already counted this run) | Runs started before this one |
| run_seed | int, 64-bit | any | calculated | Seeds the run's generator (Creature AI's roam points; Hunter Escalation if it uses randomness) |

**Output Range:** any 64-bit value; the same profile and run number always give
the same seed, so a bug can be replayed. A new run (runs_started + 1) always
gets a new seed. `hash64` is a fixed, documented hash (not the engine's string
hash, which can change between versions).
**Example:** profile seed 7, third run (runs_started 2): `hash64(7, 2)`, the
same on every machine.

### F2. The run window (design check)

The run_window formula is defined as:

`t_max_oxygen ≤ max_run_s < interval_min_s`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| t_max_oxygen | float, `s` | calculated | Oxygen, F2 (806) | Longest a run can last on oxygen |
| max_run_s | float, `s` | 60 and up | data file (`tuning.run_flow`: 900) | The longest run the game designs for |
| interval_min_s | float, `s` | 600 and up | data file (Storms: 3,000) | Shortest gap between storms |

**Output Range:** 806 ≤ 900 < 3,000: passes. If Oxygen's tank grows so that
`t_max_oxygen` passes 900, the check fails until `max_run_s` is raised; if
`max_run_s` reaches 3,000 the check fails: a run could span a whole storm
interval. Storms no longer depends on it for its one-storm guarantee (Storms
R9 schedules one storm at a time) and reports the same condition as a pacing
warning (Storms F3); this check stays a failure. `max_run_s` does not end a run; it is a
design bound other systems read.
**Example:** a 600 s tank with 2 canisters: 600 × 1.9 + 8.3 = 1,148 > 900:
fails, naming both.

### F3. Run statistics

The run_stats formula is defined as, at `EndRun(outcome)`:

`haul_worth = max(0, Σ extract_worth − Σ launch_worth)` over the crew (Economy R9: worth at extraction minus worth carried at launch, floored at 0). extracted: `extractions += 1`; `total_haul += haul_worth`; `best_haul = max(best_haul, haul_worth)`. died: `deaths += 1`. Abandoned (resolved at start-up): `abandoned_runs += 1`.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| extract_worth, launch_worth | int, 64-bit, worth | 0 and up | calculated (Economy F5: the pack's worth at extraction; at launch, from the run marker) | Per player |
| haul_worth | int, 64-bit, worth | 0 and up | calculated | Worth brought home beyond what was taken out |
| best_haul, total_haul | int, 64-bit, worth | 0 and up | Save & Load `stats` | Saved statistics |
| extractions, deaths, abandoned_runs, runs_started | int, 64-bit, `count` | 0 and up | Save & Load `stats` | Saved counters |

**Output Range:** counters only rise; `runs_started = extractions + deaths +
abandoned_runs` after every resolution (CI and a load-time check log any
difference). An extraction with an empty pack counts with `haul_worth` 0.
**Example:** launch with an empty pack, extract with 590, after a best of 410:
haul 590, best 590, total + 590. Launch with 120 of ore and extract with 590:
haul 470.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If the player launches with no drill**: allowed; the prompt says "No
  drill" (Tools & Gear, R11); they can still pick up nothing and come back.
- **If the player launches with ore in the pack**: allowed; it is at risk and
  shown; it comes home if they extract but does not count as haul (F3
  subtracts what was carried at launch).
- **If a storm is due within the run**: allowed; the prompt shows the forecast
  and the preview; the storm resolves at the run's end (Storms, R8).
- **If the marker write fails at launch**: the player stays home with a
  message (Session & Authority, R12); nothing is lost.
- **If the player dies on the same tick they press Leave**: R8: whichever
  Session & Authority processed first.
- **If the player presses Leave while dead**: ignored (the death screen is up).
- **If the player quits from the death screen**: it counts as a death (R7,
  decided 2026-11-30): the end of the run is raised with outcome died before
  the quit, so `deaths` rises, not `abandonedRuns`. A crash or power loss
  while the death screen shows, before that end is raised, still leaves only
  the marker and resolves as an abandoned run (R10). So does a quit from the
  death screen whose run-end save fails: the rare fallback to an abandoned run
  is accepted (decided 2026-11-30 by the designer, cross-GDD review r2).
- **If the player crashes during Ending Run after the write landed**: the save
  has the outcome; the next start loads at home (Session & Authority).
- **If a canister is in use at extraction**: the run ends; nothing is saved
  about oxygen.
- **If loose ore lies by a seam at extraction**: it is left (Economy's
  left-in-the-world sink); the player chose not to pick it up.
- **If the player uses Return to a recovery point while a creature is 25 m
  away**: allowed (beyond 20 m); at 15 m refused if it has a path to the
  player, allowed if it has none (a pit-stuck player, R11).
- **If the player opens the launch prompt during the storm show**: allowed; the
  storm already resolved (Storms, R7); the forecast shows the next storm.
- **If the ship's clearance is occupied by a piece** (impossible: Home Valley's
  R2 refuses pieces there): logged; the ship still stands.
- **If the session pauses during a run**: the run clock, tank and creatures
  stop (ticks stop).
- **If Milestone A's build has no asteroid**: the prompt opens and Launch is
  refused with "The asteroid run is not ready yet".

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Save & Load (7) | Hard | `runMarker`, `stats`, abandoned-run resolution | Designed |
| Health & Damage (17) | Hard | `ResetForRun`, Died with cause | Designed |
| Asteroid World (16) | Hard | Landing point, exit volume, recovery choice | Designed |
| Pack (8) | Hard | Contents, death sink, at risk | Designed |
| Tools & Gear (9) | Hard | Carried tools, arrival and home equips, death sink | Designed |
| Stash (12) | Hard (rule) | The haul stays in the pack (R6 there) | Designed |
| Session & Authority (2) | Hard | Launch and end sequences, quit confirmation | Approved |
| Oxygen (19) | Hard | `ResetForRun`, `canister_carry`, F2 | Designed |
| Creature AI (20) | Hard | Spawning at run start | Designed |
| Storms (14), Building (11) | Soft | Forecast and preview; `IsHomeReady` for the prompt | Designed |
| Home Valley (5) | Soft | The primary arrival point | Designed |
| Ore & Item Economy (4) | Hard | `Clear(death)`, at risk, worth | Approved |
| Player Controller (6) | Hard | Placement at the landing point and at the ramp on return; the stuck rule | Approved |
| Game Data & Tuning (1) | Hard | `tuning.run_flow` (`safe_radius`, `max_run_s` and the rest of this doc's knobs), validation, the F2 load check | Approved |
| Input (3) | Hard | Interact at exits (its R2); Pause / Back on the death screen | Approved |
| Crafting (13) | Soft | A basic drill always re-makeable after a death (the launch rules assume it) | Approved |
| Home HUD & Panels (15) | Soft | The forecast block at large size for the launch prompt | Approved |

The systems index (2026-11-30) lists this doc's Hard rows; Soft rows are
checks and reads and are kept here only (cross-GDD review C13 and the
dependency pass).

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs from this system |
|---|---|---|
| Storms (14) | Soft | `max_run_s`; the end-of-run event (through Session & Authority) |
| Hunter Escalation (23) | Hard | The run clock, run start and end |
| Run HUD (24) | Hard | Exit prompt, death screen content |
| Home HUD & Panels (15) | Soft | The launch prompt content; arrival statements order |
| Asteroid World (16) | Soft | `safe_radius` |
| Perception (18), Creature AI (20) | Soft | `safe_radius` through `IsSafe`; run start and end |
| Mining (21) | Soft | Run start and end (ends a use; loose units to the sink) |
| Oxygen (19) | Soft | `max_run_s` for its F2 check |

## Tuning Knobs

### This system's tuning set: `tuning.run_flow`

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `safe_radius` | float | 34 | 10 | 60 | 1 | m | restart | Creatures crowd the ship; extraction becomes a fight | The Shallows become safe; landing seams free | Prototype; Asteroid World validates dens and points against it. `restart` because Asteroid World's layout check (no den within `safe_radius` + `den_clear_m`, its R5) is run against it at load, and a live change could put a den or a sleeping creature inside safe ground that check never saw (cross-GDD review N2) |
| `max_run_s` | float | 900 | 60 | 2,999 | 30 | s | restart | F2 fails (below Oxygen's longest run) | F2 fails at Storms' interval | F2 |
| `death_screen_min_s` | float | 3 | 1 | 6 | 0.5 | s | live | The loss flashes past (Pillar 3) | The player feels stuck | R7 |
| `death_screen_max_s` | float | 12 | 6 | 30 | 1 | s | live | The list cannot be read | A wait | R7 |
| `recovery_refuse_m` | float | 20 | 0 | 40 | 1 | m | live | The recovery is an escape | A stuck player cannot get out | R11 |

### Knobs owned elsewhere (pointed to)

- `canister_carry`, oxygen values (Oxygen); `max_health` (Health & Damage).
- `interval_min_s` (Storms).
- The landing point, exit volume and recovery points (Asteroid World's layout).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Sections 2, 6 and 7). Visual/Audio is optional for a Core system; the run's
beats are written because the art bible gives them.

| Beat | Visual | Audio |
|---|---|---|
| The ship in the valley | Straight-edged, cream beacon; the only made thing there (Section 6) | A low hum near the ramp |
| Launch | Cut from the valley to the asteroid landing at the ramp, warm high sun | Door seal, engine swell, then the asteroid's open wind |
| Exit prompt | The ramp's lit edge; "E  Leave with 590" | None |
| Extraction | The door seals; the sun floods in on lift-off (Section 2: "Run back / extraction … sun floods on lift-off"); cut home | Door seal, release, engine |
| Death | Colour drains to grey in about a second; the dropped pack is the last colour, then goes out (Section 2) | One muffled impact, then silence |
| Death screen | Grey plain text on the grey world, no icon, no consolation | Silence |

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:run-flow` to produce per-asset
> visual descriptions, dimensions, and generation prompts from this section.

## Game Feel

- **Committing feels deliberate, leaving feels instant.** Launch is a prompt
  with the stake on it; extraction is one press at the ramp, no hold, no
  confirm.
- **No waiting beyond the save.** The run starts within Session & Authority's
  launch time; "Saving…" only if the write takes longer than 0.3 s.
- **The death screen is read, not skipped.** At least 3 s before a press ends
  it, at most 12 s.
- **Budget.** Run Flow's own logic is negligible (state changes only).

## UI Requirements

- **Launch prompt** (Home HUD & Panels' frame, R2): forecast large with
  preview and home readiness; carried tools ("No drill"), canisters "2 of 2";
  at risk; the exposed-stash warning when it applies (Stash R12); Launch and
  Stay; the refusal line.
- **Ship prompt**: "E  Launch run" on the ramp (shared interaction prompt).
- **Exit prompt** (Run HUD): "E  Leave with [worth]" in the exit volume.
- **Death screen** (Run HUD): cause, "Lost:" list, grey.
- **Pause menu on a run** (Menus & Settings): Return to a recovery point, with
  its refusal.
- **Statements on return** (Home HUD & Panels): abandoned run, then storms.

> **📌 UX Flag — Run Flow**: run `/ux-design` for the launch prompt, the exit
> prompt and the death screen **before** writing epics.

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Session states, launch and end sequences, quit confirmation, one end event | [session-and-authority.md](session-and-authority.md) | R12, States, Edge Cases, UI Requirements | R4, R8 to R10 |
| `runMarker`, `stats`, abandoned-run notice | [save-and-load.md](save-and-load.md) | R2, UI Requirements | R10, F3 |
| Storms first at the run's end; `max_run_s`; forecast and preview | [storms.md](storms.md) | R4, R5, R8, F3 | R2, R9, F2 |
| The haul stays in the pack; the exposed-stash warning | [stash.md](stash.md) | R6, R12 | R2, R6, R9 |
| Carried tools at launch, "No drill", equips, death | [tools-and-gear.md](tools-and-gear.md) | R7, R10, R11 | R2, R4, R7 |
| Death sink, at risk | [ore-and-item-economy.md](ore-and-item-economy.md) | R8, R9, R10 | R2, R7 |
| `ResetForRun`, Died, same-tick question | [health-and-damage.md](health-and-damage.md) | R2, R5, Open Questions 3 | R4, R7, R8 |
| `ResetForRun`, `canister_carry`, longest run | [oxygen.md](oxygen.md) | R1, R6, F2 | R3, R4, F2 |
| Landing point, exit volume, recovery choice, `IsSafe` | [asteroid-world.md](asteroid-world.md) | R5, R7, F4, Open Questions 2 | R6, R11, R12 |
| The primary arrival point reserved for a launcher; Open Question 1 | [home-valley.md](home-valley.md) | R3, Open Questions | R1 |
| `IsHomeReady` | [building.md](building.md) | R12 | R2 |
| Launch prompt and statements frame | [home-hud-and-panels.md](home-hud-and-panels.md) | R8, R10, Open Questions 7 | R2, R9 |
| Unstuck on a run | [player-controller.md](player-controller.md) | Open Questions 11 | R11 |
| Owner of `safe_radius` | [game-data-and-tuning.md](game-data-and-tuning.md) | R4 | R12 |
| Where runs launch (open question); light beats | [art bible](../art/art-bible.md) | Sections 2, 6, 7 | R1, Visual/Audio |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`).

1. **GIVEN** the player at the ship's ramp at home, **WHEN** Interact is
   pressed, **THEN** the launch prompt opens showing the forecast with preview
   and home readiness, the carried tools, canisters and at risk. *(UI +
   Integration)*
2. **GIVEN** 3 canisters carried, **WHEN** Launch is pressed, **THEN** it is
   refused "Take at most 2 canisters" and nothing is written. *(Logic)*
3. **GIVEN** no drill and a damaged home, **WHEN** Launch is pressed, **THEN**
   the run launches; the prompt had shown "No drill" and "Home not ready".
   *(Logic)*
4. **GIVEN** a launch accepted with `runsStarted` N, **THEN** the snapshot
   written and waited for before the run scene loads holds the marker and
   `runsStarted` N + 1, and on In Run's first tick: health `max_health` (100),
   tank `oxygen_tank_s` (420), every seam full, every den creature asleep at
   its den, the player at the landing point holding the best drill,
   `runsStarted` still N + 1, and the run seed `hash64(profile_seed, N)`.
   *(Integration)*
5. **GIVEN** the same profile seed and run number, **THEN** the run seed is the
   same; the next run's differs. *(Logic)*
6. **GIVEN** the player in the exit volume, **WHEN** Interact is pressed,
   **THEN** one end event with outcome extracted is raised; walking through
   the volume without pressing raises nothing. *(Logic)*
7. **GIVEN** an extraction with a pack worth 590 and a storm due during the
   run, **THEN** Session & Authority calls `AdvanceTo` before `EndRun`, the
   pack still holds the 590 haul at home, best and total haul update, and the
   player stands at the ship's ramp with the hammer equipped if carried.
   *(Integration with Session & Authority, Storms, Stash)*
8. **GIVEN** Died with cause bite from a burrower, **THEN** the death screen
   shows "Killed by a burrower" and the lost list; a press at 2 s does nothing,
   a press at 3.5 s raises the end with outcome died; untouched, at 12 s; a
   Confirm held down from before Died and still held at 3.5 s does nothing;
   pausing for 10 s at 1 s leaves the screen up until 3 s of ticks have
   passed. *(Logic + UI)*
9. **GIVEN** a death, **WHEN** the run ends, **THEN** the pack, tool slots and
   canisters are empty through `Clear(death)` and `deaths` + 1. *(Integration
   with Economy)*
10. **GIVEN** a lethal hit processed before Leave in the same tick, **THEN** the
    outcome is died; Leave first, then the hit, **THEN** extracted; exactly one
    end event either way. *(Logic)*
11. **GIVEN** a quit confirmed during a run, **WHEN** the game starts again,
    **THEN** the run resolves as abandoned (carried items lost) and
    `abandonedRuns` + 1. *(Integration with Save & Load)*
12. **GIVEN** the pause menu on a run with an awake creature 15 m away,
    **THEN** Return to a recovery point is refused "Not now: something is
    close"; at 25 m it places the player at Asteroid World's F4 point; with
    the creature at 15 m and the fake navigation finding no path from it to
    the player, it places the player too. *(Logic)*
13. **GIVEN** the CI run, **THEN** F2 passes (806 ≤ 900 < 3,000); a test set with
    `max_run_s` 3,000 or a 600 s tank fails naming the values. *(Logic)*
14. **GIVEN** any sequence of resolved runs, **THEN** `runsStarted` equals
    extractions + deaths + abandoned runs. *(Logic)*
15. **GIVEN** a Milestone A build, **WHEN** Launch is pressed, **THEN** it is
    refused "The asteroid run is not ready yet". *(Logic)*
16. **GIVEN** the session At Home with a waited write pending, **WHEN** Launch
    is pressed, **THEN** it is refused with "Saving…" and no launch request is
    sent. *(Logic)*
17. **GIVEN** a launch with `runsStarted` N whose marker write fails, **THEN**
    the player stays home with the failure message, the marker-free snapshot
    holds no marker and `runsStarted` N, and nothing carried is lost.
    *(Integration with Session & Authority)*
18. **GIVEN** a crash after the run-start write landed, **WHEN** the game
    starts again and the run resolves as abandoned, **THEN** `runsStarted`
    equals extractions + deaths + abandoned runs. *(Integration with Save &
    Load)*
19. **GIVEN** `runsStarted` 0, **THEN** the launch prompt shows both
    disclosure lines under At risk, and again after Stay is pressed and the
    prompt reopened; **GIVEN** `runsStarted` 1, **THEN** neither line shows.
    **GIVEN** one unsheltered stash holding items, **THEN** the prompt shows
    "1 stash is exposed and holds items" and Launch is still accepted;
    **GIVEN** only an unsheltered hammer rack holding the hammer, **THEN**
    it shows "The hammer rack is exposed and holds the hammer".
    *(UI + Logic)*
20. **GIVEN** a run, **THEN** no run clock or countdown is drawn on any HUD;
    pausing for 60 s leaves the run clock unchanged; with the clock at
    `max_run_s` + 1 the run continues. *(Logic)*
21. **GIVEN** an extraction whose run-end write is delayed 2 s, **THEN** no
    haul worth, result line or statement is shown until the write returns
    success. *(Integration with Session & Authority)*
22. **GIVEN** the death screen, **WHEN** the player pauses and quits, **THEN**
    the run ends as died before the quit (`deaths` + 1, `abandonedRuns`
    unchanged) and, once the run-end write lands, the next start loads at
    home with no abandoned-run notice (if that write fails, the run resolves
    as abandoned: Edge Cases).
    *(Integration with Session & Authority and Save & Load)*

**Playtest questions:** does the launch prompt make the stake feel chosen?
Does extraction feel like relief?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | **The ship in the valley** answers Home Valley's Open Question 1 and the art bible's Section 6 open question (where runs launch). Home Valley and the art bible should record it. | designer, art-director, Home Valley | Next revision of both |
| 2 | Should extraction show a summary screen (haul worth, run time, storms) before the home scene, or go straight home (current)? | ux-designer | `/ux-design` for the run end |
| 3 | A deliberate "Abandon run" (Session & Authority OQ5) is left out; revisit if playtesters ask for one. | game-designer | First Milestone B playtest |
| 4 | Row 22 of the systems index should also list Session & Authority, Oxygen, Creature AI and Ore & Item Economy. | producer | Next systems-index update |
| 5 | Save & Load's `stats` list (its OQ6) is settled here: runs started, extractions, deaths, abandoned runs, best haul, total haul, plus Storms' storms weathered; add `profile_seed` to the save for F1. **Resolved 2026-11-29: Save & Load format 1 holds `profileSeed`.** | Save & Load (7) | Done |
| 6 | A player standing in a pit (not caught by the automatic stuck rule) while an awake creature that cannot reach them stays within `recovery_refuse_m` is refused Return to a recovery point until it leaves (R11). Should a pit-stuck check lift the refusal, or does Creature AI guarantee such a creature gives up and returns to its den? (design review 2026-11-29) **Decided 2026-11-30 by the designer: the player may return whenever no awake creature within `recovery_refuse_m` has a path to them (R11).** | game-designer, Creature AI (20) | Done |
| 7 | Session & Authority R12 and Save & Load R7 should state that `BeginRun` raises `stats.runsStarted` in the run-start snapshot and that a cancelled launch undoes it (R4, design review 2026-11-29). **Answered 2026-11-29: both now state it (Session & Authority R12, Save & Load R7).** | Session & Authority (2), Save & Load (7) | Done |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

1. Overview framed both ways; no ADR cited (Session & Authority carries the
   ADR sequences).
2. Player Fantasy "The airlock closing behind you" (of three).
3. **The ship stands in the valley and opens the launch prompt** (answers an
   open designer question). *Major.*
4. Extraction is one press of Interact in the exit volume, no confirmation.
5. **No "Abandon run" option in the MVP.** *Major.*
6. Same-tick death and extraction: the first processed wins.
7. Nothing but the canister limit refuses a launch.
8. Return to a recovery point on a run, refused within 20 m of an awake
   creature.
9. A deterministic run seed from the profile seed and run number.

### Decisions by the designer (2026-11-30, Milestone B reviews)

10. **A hunter's kill reads "Killed by a hunter"** on the death screen (R7;
    Health & Damage, Open Questions 10).
11. **A pit-stuck player may return to a recovery point whenever no nearby
    awake creature has a path to them** (R11; Open Questions, 6); decision 8
    now counts only creatures with a path.

### Decisions by the designer (2026-11-30, cross-GDD review)

12. Decided 2026-11-30 by the designer: **a quit from the death screen
    counts as a death** (R7, Edge Cases, AC 22; cross-GDD review S2).
13. Decided 2026-11-30 by the designer: **the median run length (about 5
    minutes under current hunter pacing, against the concept's 10 to 15) is
    a playtest item for the first Milestone B playtest**; hunter pacing is
    tuned there, with Hunter Escalation (cross-GDD review D2). No rule
    changes now.
