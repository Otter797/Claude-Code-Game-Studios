# Storms

> **Status**: Approved (2026-11-29: design review NEEDS REVISION, revisions applied; lean re-review NEEDS REVISION on the preview line order, fixed; confirming check APPROVED)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (UX conflict fix, decided by the designer: Open Questions 13 brought up to date (captions, reduced weather and flash limit answered by Accessibility & Options; lightning itself stays open); Open Questions 10 not in the MVP); 2026-12-01 (ADR-0009 sync, designer confirmed choice D: R5's `Preview()` returns ordered preview items and Home HUD & Panels draws the line and HUD forms; the HUD form is shortened by fit, not a fixed item count); 2026-12-01 (architecture review, designer approved: AC 24's 1% low aligned from 16.7 ms to the 16.6 ms frame budget, as amended in ADR-0007); 2026-11-30 (ADR-0005 sync: R2 names the generator `pcg32/1`, its state two int64 words in `clock.generator`; Open Questions 2 closed); 2026-11-30 (ADR-0007 accepted: ACs 23 and 24 now name the reference machine (ADR-0007)); 2026-11-30 (designer's architecture decision 4, cross-GDD S5: R8, a play-time note when a storm passes during a run); 2026-11-30 (gate-concern fixes, cross-GDD review r2: D4: Player Fantasy 2 reworded (decision 13); C10: Run Flow and Ore & Item Economy upstream (Soft); `interval_max_s` minimum a number; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review C3: the preview counts the hammer rack (R5, AC 7); C1: interval keys `next_run`, `pacing_cycle_s` `restart`; D3 decision); 2026-11-29 (design review fixes: generator contract, F1 `max` rule, `shelteredAtStart` and `SimulateStorm`, Passed state, preview line order, criteria rewritten; earlier the same day: seed and previousStormAtMs per Save & Load; later-tier additions requested by Farming, Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes), Pillar 5 (Home is the scoreboard)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: every storm is forecast with time, strength and an exact preview of its effect from the same pure function (R4, R5), with a ten-minute warning (F4) and a saved schedule that cannot be rerolled (R2). Pillar 3 by real losses (falling pieces, emptied stashes: R6) left standing until repaired. Pillar 1 by the forecast on runs pulling against "one more seam" (R4). Pillar 5 by amber walls that normal storms (three in four) never touch and that only a third strong storm could fell (R3); amber repair spends no ore (Building F3), so the payoff is less upkeep, not a saving at repair (design review note: strength matters only once the home has amber, Open Questions 8). Anti-pillars hold: storms are the one home threat, set a deadline for preparing and not for leaving, never come due while paused or closed (R1, R10), and a ready home survives any run (R9, F1). Looked hardest for a surprise loss: none; the preview equals the result.

## Summary

Storms are the one threat to the home: one arrives every 50 to 70 minutes of
play, always forecast with its strength and a countdown, and the forecast says
exactly what it will do to the home as it stands. When it hits, exposed
rock-and-stick pieces chip and then fall, strong storms scrape amber too, and
any stash not under a roof is emptied. Storms owns the play-time clock and the
saved schedule, so a storm can never be rerolled or dodged by quitting.

> **Quick reference** — Layer: `Feature` · Priority: `MVP` · Key deps: `Building, Stash, Session & Authority, Save & Load`

## Overview

Storms is the home's weather and its only danger (anti-pillar: "The one threat
to the home is storms: always forecast, prepared for by building, and
survivable by a home built for them"). It keeps the **storm clock**, a count of
play-time milliseconds that runs at home and on runs and stops when the game is
paused or closed (ADR-0003, Decision 4), and the **schedule**: the time and
strength of the next storm and the state of the random generator that draws
the ones after it, all saved (Decision 5). A storm comes every 50 to 70
minutes of play and is either **normal** (strength 1) or **strong** (strength
2).

The player always knows what is coming. The **forecast** is on screen at home
(icon, countdown, strength pips), on the run HUD during a run, and large on the
launch prompt; ten minutes out it turns to "on the way" and the sky over the
valley rim begins to darken. The forecast also shows a **preview**: what this
storm would do to the home as it stands now, pieces damaged, pieces falling,
stashes emptied. That preview is the same function that resolves the
storm (Building's `SimulateStorm`, which `ApplyStorm` commits), so the storm does exactly what was forecast.

When the clock reaches the storm, Storms' `AdvanceTo` resolves it in one step
(ADR-0003, Decision 6): Building applies the damage through
`IStructureDamage`, Stash's `ClearStash` empties any stash that is not under a
roof and removes any that fell, the next storm is drawn, and a report goes to
Presentation, which plays the storm over the valley and then says plainly what
was lost. At home it resolves on time; a storm that falls during a run is
resolved at the run's end, before the haul is placed.

Without Storms the home would be decoration: nothing to prepare for, no reason
to roof the stash or spend amber on walls, and no deadline competing with "one
more seam" on a run.

## Player Fantasy

**Framing: direct.** The player watches it come, prepares, and walks out
afterwards to see what stood.

**Creative-director lens applied** (`lens-creative-director.md`, in-session):

1. **"I saw it coming."** *Moment:* the forecast turns magenta, ten minutes
   out; the preview says "2 walls will fall, the stash will be lost". The
   player swings the hammer, carries the stash under the roof, and the preview
   changes to "Nothing will be lost". The grey wall crosses the rim; rain; the
   home holds. *Pillar 2: "they are always forecast, with their strength shown
   and time to prepare."* Asks of the design: an exact preview, ten minutes of
   warning, and strength the player can read.
2. **"I knew what I left out."** *Moment:* deep on the asteroid, the run HUD
   says "Storm at home in 9:40, strong"; the player remembers the launch
   prompt's warning that a stash is exposed and holds items, the stake they
   chose when they left, and goes
   for the tidestone seam anyway: the home they readied will stand, and only
   that stash is at risk. *Pillar 2: the storm is a deadline for preparing the
   home, not for leaving it* (concept anti-pillar; R9, decision 11). Asks of
   the design: the forecast and the launch preview visible on runs; the storm
   resolving at the run's end with the same result; a run of any length
   meeting at most one storm (F1). (Reworded 2026-11-30, cross-GDD review D4,
   decision 13.)
3. **"The rubble tells the story."** *Moment:* the player returns to a leaning
   lean-to and a rubble mound where last week's shed stood. *Pillar 3: "this
   pillar picks the sting".* Asks of the design: no softening, damage left
   standing until repaired.

**Chosen: 1, "I saw it coming", with 2 as its echo on runs** (logged). The
storm only works under Pillar 2 if it is never a surprise; the exact preview
makes preparing a real, readable choice. Framing 3 holds through Building's
damage shapes.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Gameplay; a storm is a hazard that damages, so the *Combat, damage, health*
row: game-designer primary, systems-designer (formulas) and art-director
(feedback) supporting; the systems index assigns game-designer and
systems-designer.

- **game-designer.** The storm is a deadline for preparing, never for leaving
  (anti-pillar: "A forecast storm sets a deadline for preparing the home, not
  for leaving it"). The decision is what to fix or move before it hits.
  Strength must change that decision, not just a number: a strong storm should
  reach the amber walls a normal one cannot. Warns: a storm that can flatten a
  ready home makes runs feel like gambling (concept: it must not).
- **systems-designer.** One deterministic function, `AdvanceTo`, with a fixed order;
  the preview must call the same code on a copy, so forecast and result can
  never differ. The generator is saved; no wall clock. Warns: with Building's
  damage as `strength − resist` uncapped, a strength 2 storm fells a sound
  stick piece in one hit, breaking Building's F2 guarantee; cap damage at one
  per storm (Building revised to match).
- **art-director.** Weather changes light, value and motion, never hue;
  magenta only on the warning icon; the grey wall rises over one horizon;
  inside under the roof the stash keeps calm-valley colour (art bible,
  Section 2).

**Tensions put to the decision** (autonomous: recommended taken, logged):
(a) two strengths, normal and strong, with damage capped at one per storm
(chosen) or one strength only; (b) an exact preview of the damage in the
forecast (chosen) or only strength and time; (c) the first storm of a new game
is always normal (chosen); (d) a ten-minute "on the way" warning (chosen).

**R1. The storm clock.** Storms owns `playTimeMs`, a 64-bit count of play time
advanced only by the Simulation's tick (Session & Authority, R7), at home and
on runs; it does not advance in menus, while paused or while the game is closed,
and never reads the wall clock or depends on the engine's time scale
(ADR-0003, Decision 4). Each tick adds whole milliseconds with the remainder
carried (Session & Authority, F2: 64-bit integer arithmetic, under 1 ms lost on
a load), so the clock never drifts and never uses floating point.
Save & Load keeps it in the `clock` part; the play-time note limits what a
crash can lose (ADR-0003, Decision 8).

**R2. The schedule.** The save holds `previousStormAtMs`, `nextStormAtMs` (both
64-bit integer milliseconds), `nextStormStrength` (a `storm.*` id) and
the generator's state, saved as `clock.generator` (ADR-0003, Decision 5;
ADR-0013; Save & Load R2). The generator is a
deterministic random generator whose whole state is saved; it is seeded once
when a new game starts, from the save's `profileSeed` (Save & Load R2). When a storm resolves, the next one is drawn at once:
its interval by F1 and its strength by F2. Loading the same save always gives
the same storms. A new game's first storm is drawn the same way, except that
it is always normal (R3).

The generator's contract (design review, 2026-11-29):

- It is a named, versioned algorithm, never `System.Random` or
  `UnityEngine.Random`, whose state is not ours to save. **Decided 2026-11-30
  by ADR-0005 (D6):** the algorithm is **`pcg32/1`** (PCG-XSH-RR, 64-bit state,
  32-bit output), the string written to `clock.generator.algorithm`; its state
  is saved in `clock.generator.state` as exactly **two int64 words**, `[0]` =
  `state` and `[1]` = `inc` (each the two's-complement bit pattern of the
  unsigned word; `inc` always odd). A new game seeds it with
  `profileSeed` and the stream name `"storms"` (ADR-0005 D6). A saved
  generator with another algorithm name, another array length or an even
  `inc` is inconsistent (Save & Load). Changing the algorithm, its constants
  or the layout is a new name and a save format change (Save & Load, ADR-0013).
- Every draw is a 32-bit unsigned integer `r`, and all schedule arithmetic is
  integer (F1, F2): no floating point touches the schedule, so Mono, IL2CPP and
  every platform give the same storms.
- Each storm takes exactly two draws, in this order: interval (F1), then
  strength (F2). The first storm of a new game takes both draws too and then
  discards the strength draw (it is forced to `storm.normal`), so every later
  storm is the same whether or not the first rule is ever retuned.
- F2 walks the `storm.*` definitions in ascending id order, never catalog load
  order, so a data patch that only reorders files changes nothing.

**R3. Strengths.** Storm strengths are `storm` definitions (Game Data &
Tuning, R2), owned here:

| Id | `strength` | `weight` | Pips | What it reaches (with Building's MVP pieces) |
|---|---|---|---|---|
| `storm.normal` | 1 | 3 | 1 | Exposed rock-and-stick pieces (1 damage each); amber untouched |
| `storm.strong` | 2 | 1 | 2 | Exposed rock-and-stick and amber pieces (1 damage each) |

Building applies at most one damage per piece per storm
(`max_damage_per_storm`, Building F1), so a strong storm does not fell a sound
stick piece in one hit; what strength changes is **which tiers** it reaches.
`max_storm_strength` (2) is the largest `strength` among the definitions; it
feeds Building's F2 catalog check (a ready home survives any one storm). The
first storm after a new game is always `storm.normal`, so the player's first
shelter meets the gentlest storm. Catalog validation (a Storms check run by
Game Data & Tuning) fails if `storm.normal` is missing or is not the
definition with the lowest `strength`, or if any `strength` is below 1 (a
storm that damages nothing would still empty stashes, which reads as a
surprise).

**R4. The forecast.** Always available at home, on runs and on the launch
prompt (art bible, Section 7), never hidden (Accessibility & Options, R10).

- **Countdown:** `nextStormAtMs − playTimeMs` in play time, shown by Home HUD &
  Panels' F5 (whole seconds rounded up, "m:ss", never "0:00" while pending).
- **Strength:** pips (1 or 2) and the word "Normal" or "Strong".
- **State:** *Clear* while more than `warning_lead_s` (600 s) away, *On the
  way* within it (F4): the icon turns magenta with the warning triangle (the
  only magenta in the home), the storm sound cue plays once, and the sky
  begins its "storm on the way" lighting (Visual/Audio).
- **Preview** (at home and on the launch prompt): R5.

- **Entering *On the way*:** the cue plays and the warning shows once per
  storm, whenever the player first sees the forecast inside the window: when
  the clock crosses into it, on loading a save already inside it, or on
  arriving home inside it (after the "While you were away" statement, never
  over it). The sky starts at the darkness F4's progress gives (Visual Feedback
  & Lighting, F6), never calm and then jumping. A storm whose cue already
  played on a run plays it again, at home volume, on arrival.

On a run, the run HUD shows countdown and strength; when the storm crosses
into *On the way* during the run, a one-line notice says "Storm at home in
m:ss, Strong", the time built from `warning_lead_s` ("10:00" with MVP values).
No preview is shown on a run (nothing at home can change until the player
returns). **Passed:** once `playTimeMs ≥ nextStormAtMs` on a run, the storm has
come due but is not resolved until the run ends (R8); the run HUD drops the
countdown and shows "Storm hit home, Strong: see on return" with the pips,
until the run ends. A second storm cannot come due on a run (F3).

**R5. The preview.** `Preview()` calls Building's `SimulateStorm(strength)`
for the next storm's strength (Building R7: the same steps `ApplyStorm`
commits, run on a scratch overlay) and derives R6's steps 2, 3 and 6 from its
`StormResult` and the stash contents as they stand: pieces that would be
damaged, pieces that would fall (including the cascade), container pieces
(every stash and the hammer rack, Tools & Gear R13) that would be emptied
(with their worth) or lost. It never runs steps 4 and 5: it draws
nothing from the generator, changes no stat and no schedule, and changes
nothing at all. It is recomputed after every home change (place, remove,
repair, stash move, deposit, withdrawal, craft) and shown as one line.

**The preview line.** Items in this order, each with its count: stashes lost
(their piece falls), pieces that fall (cascade falls included in the same
count), stashes emptied (with worth), pieces damaged but standing; the same
severity order as the HUD form below (re-review, 2026-11-29). Pieces are
named by their kind ("walls", "roofs", "floors"; mixed kinds as "pieces"),
singular for 1. Examples: "2 walls will fall · 1 stash will be emptied (worth
610) · 3 pieces chipped"; with no loss but some damage, **"Nothing will be
lost · 4 pieces chipped"**; with nothing at all, **"Nothing will be lost"**.
**The hammer rack is a container like a stash** *(decided 2026-11-30 by the
designer, cross-GDD review C3, option a)*: a rack holding the hammer that
would be emptied (unsheltered at the storm's start) or lost (its piece falls)
adds **"the hammer will be lost"** in the place its stash equivalent would
take (lost with the falls, emptied with the stashes emptied), with no worth
figure; an empty rack is never named. "Nothing will be lost" shows only when
no piece would fall and no container piece that holds anything, stash or
rack, would be emptied or lost.
**The HUD form.** `Preview()` returns the **ordered preview items**; Home HUD & Panels'
templates draw both forms from them, the line form above and the HUD form for the home
HUD (ADR-0009 choice 7, wording synced 2026-12-01). The HUD form has no worth
figure (Pillar 5: worth appears only on the stash in
use), each emptied or lost stash named by where it stands instead (for
example "1 stash will be emptied (by the workshop)"; the wording is Home HUD
& Panels'), the rack named as in the line ("the hammer will be lost"), and items in the same order (falls first: stashes lost, then
pieces that fall; then stashes emptied; then pieces damaged), so a cut never
hides the worst. The launch prompt and the Next storm detail keep the worth.
Home HUD & Panels owns the shortening and where the detail lives; the HUD
form is shortened **by fit, not by a fixed item count**: items are added in
the order above while the line fits its field, then "· +n more", and the
worst item always shows (designer, 2026-12-01, ADR-0009 choice D). The detail
lives in the panels (its R3 and R11, no new key); the order above decides what
survives a cut. Because preview and storm come from one function on the same
inputs, the storm does exactly what the last preview said, if the home does not
change in between (ADR-0003 verification 6: "the storms applied are the same
ones the forecast showed"). The promise is for the home as it stands after the
last request handled: requests are handled before ticks (Session & Authority,
R4), so a repair in the frame a storm comes due counts, and the preview has
already been recomputed for it.

**R6. Resolving storms: `AdvanceTo(playTimeMs)`.** Owned here and called only
by the Authority layer (ADR-0003, Decision 6; Session & Authority, R7): on
every home tick, once on entering At Home (from Loading, Resolving or Ending
Run, before any request), once at the end of a run (before the haul is
placed), and once after loading an abandoned run. If `nextStormAtMs ≤
playTimeMs`:

1. Building `ApplyStorm(strength)`: the start-of-storm snapshot, damage, falls
   and cascade (Building, R7); returns a `StormResult` with the damaged ids,
   the fallen ids (already out of the model) and `shelteredAtStart` for every
   standing container piece.
2. For each fallen piece that held a container: `ClearStash(pieceId,
   remove: true)` (Stash, R7).
3. For each standing container piece (stashes and the hammer rack, Tools &
   Gear R13) whose `shelteredAtStart` is false:
   `ClearStash(pieceId, remove: false)`. A stash whose roof falls in this storm
   keeps its contents this storm and is unsheltered from then on (Building R7,
   Stash R7: the player who saw a roof when the forecast came made the readable
   choice). The salvage crate is not a piece, never appears in a
   `StormResult` and is never cleared (Stash, R11).
4. `stats.stormsWeathered` += 1 (Save & Load, R2).
5. Draw the next storm (R2, F1, with `resolveAtMs` = the `playTimeMs` passed
   in).
6. Add a `StormReport` (storm id, strength, damaged, fallen, containers
   emptied or removed with what they held) to the list returned.

Because F1 schedules the next storm at least `warning_lead_s` after the
resolution, one call resolves at most one storm; the list holds zero or one
report (kept a list for the co-op ADR). It changes nothing else and reads only
the model, the clock and tuning data; it is deterministic given the saved
state (ADR-0003), not a pure function: it commits its result. At home a
resolution is a save point. During a run it is never called; the clock still
advances.

**R7. The storm at home, in the world.** The model resolves at one instant.
Presentation then plays the storm over the valley for `storm_show_s` (60 s):
the grey wall arrives over the rim (Home Valley's storm horizon), rain and
wind, and all the reported damage appears within the show's first 10 s
(pieces lean, fall to rubble, an emptied stash's display empties), so what the
Repair panel lists matches what the player sees for nearly all of the show.
When it ends, a plain grey statement lists what was damaged, destroyed or lost,
or "The home held"; a piece repaired during the show is listed with
"(repaired)". The player can move, build, repair and use stashes throughout:
the storm is already resolved, and nothing at home hurts the player. The
forecast already shows the next storm (Clear, cream icon) during the show.

**R8. A storm during a run.** Not resolved until the run ends (ADR-0003). At
the end of the run (extraction or death) the Authority layer calls
`AdvanceTo` first; the home the player returns to shows the result, and the
statement appears on arrival ("While you were away: …"), with no replay of the
weather. The haul is never touched (it is placed after). After a death the
death screen (Run Flow) lists only what the run lost; the storm's statement
shows at home on arrival, as after an extraction. If the next storm is already
inside `warning_lead_s` on arrival, its warning follows the statement (R4).

When a storm passes during a run (it enters Passed, R4), Session & Authority
requests a play-time note on that tick (its R7; Save & Load R7), so the note's
clock is never behind "Storm hit home": a crash or quit after the run HUD has
shown it reloads with that storm due, and `AdvanceTo` resolves it before the
player can act (decided 2026-11-30 by the designer, cross-GDD S5).

**R9. A run cannot flatten a ready home.** With at most one damage per piece
per storm (R3), no ready piece falls to one storm (Building, F2 and R12), and a
run meets at most one storm: only one storm is ever scheduled, it resolves at
the run's end, and the next is then drawn from that moment (F1, F3). A home
that is ready (Building's `IsHomeReady`, R12: no piece would fall to the
strongest storm, `SimulateStorm(max)` with no fallen pieces) with every
non-empty container piece sheltered (every stash and the hammer rack, Tools &
Gear R13) therefore loses nothing to a storm during a run of any length. The
launch prompt shows the preview, and Run Flow's "Home ready / Home not
ready" line from `IsHomeReady` (Run Flow R2), so the player can see this
before they go.

**Where loss is meant to come from** (design review, 2026-11-29). A player who
prepares at home before each storm loses nothing, by design: the home is
"survivable by a home built for them" (anti-pillar). Loss comes from choices
made under pressure, chiefly a run taken with the preview not reading "Nothing
will be lost", and from neglect (unrepaired pieces taking a second storm).
Strength matters only once the home has amber: against stick, normal and
strong storms do the same (resist 0, damage capped at 1); this is the upgrade
path, not a bug. Both are logged for the first playable (Open Questions 8
and 9).

**R10. What storms never do.** They never hurt the player, never touch the
valley's ground or gather spots (Home Valley, R5), never touch what the player
carries, never come without a forecast, and never come due while paused or
closed. Nothing else at home decays (anti-pillar).


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Plots (Alpha; Farming R10).** Plots are pieces, so R5's preview already
  counts those that would fall; the line adds the crop lost ("1 plot will fall
  (glowcap)").
- **Longest run (Tier 2b and 3).** Since the design review (2026-11-29) a run
  of any length meets at most one storm (F1's `max` rule, R9), so the per-trade
  `max_run_s` (planet 2,700 s) no longer carries the guarantee; F3 reads the
  largest for its pacing warning.

### States and Transitions

Two independent machines (split at design review, 2026-11-29): the forecast
for the next storm, and the presentation of the last one.

**The forecast** (derived from the clock and schedule, not saved):

| State | Condition | Shown |
|---|---|---|
| **Clear** | Time to the storm > `warning_lead_s` | Cream icon, countdown, pips |
| **On the way** | 0 < time to the storm ≤ `warning_lead_s` | Magenta icon with triangle, countdown, pips; sky darkening; cue on entry (R4) |
| **Passed** (run only) | `playTimeMs ≥ nextStormAtMs` during a run | "Storm hit home, Strong: see on return", pips, no countdown (R4) |

| From | To | Trigger |
|---|---|---|
| Clear | On the way | The clock crosses `nextStormAtMs − warning_lead_s`, or a load or arrival home lands inside the window (cue once per storm: R4) |
| On the way | Clear (next storm) | `AdvanceTo` resolves the storm (at home on time, or at a run's end); F1 puts the next storm at least `warning_lead_s` away |
| On the way | Passed | The storm comes due during a run |
| Passed | Clear or On the way (next storm) | The run ends and `AdvanceTo` resolves it; the next storm's state is set by F4 |

A storm resolving schedules the next at once, so the forecast never shows
"none" at home.

**The presentation** (home only):

| State | Condition | Shown |
|---|---|---|
| **Calm** | No storm show or statement | Valley light by the forecast state |
| **Show** | Within `storm_show_s` after a resolution at home | The weather plays (R7); the forecast already shows the next storm, cream |
| **Aftermath** | After the show, or on arrival home after a storm on a run | The grey statement (R7, R8) |

| From | To | Trigger |
|---|---|---|
| Calm | Show | `AdvanceTo` resolves a storm at home |
| Calm | Aftermath | Arrival home after a storm resolved at a run's end |
| Show | Aftermath | `storm_show_s` passes |
| Aftermath | Calm | Dismissed by a press after 2 s, or leaves on its own after 10 to 30 s by length (Home HUD & Panels owns the timing: R8, F6) |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Building (11) | Out (calls) | `ApplyStorm(strength)` and its `StormResult` (`shelteredAtStart`); `SimulateStorm(strength)` for `Preview`; `IsHomeReady` (R9) | Building; Storms calls, never the reverse |
| Stash (12) | Out (calls) | `ClearStash(pieceId, remove)` | Stash |
| Session & Authority (2) | In | The tick advancing the clock (its F2); calls to `AdvanceTo` (home ticks, entering At Home, run end, abandoned run); pause | Session & Authority owns when; Storms owns what |
| Save & Load (7) | Both | The `clock` part (clock, next storm, strength, generator); `stats.stormsWeathered` | Storms owns the contents |
| Run Flow (22) | Out | Forecast and preview on the launch prompt; the run-end order (Storms first) | Run Flow raises the run's end; never calls Storms |
| Home HUD & Panels (15), Run HUD (24) | Out | Forecast, preview line, notices, the aftermath statement | The HUDs own the look |
| Visual Feedback & Lighting (25), Audio (26) | Out | Forecast state, storm show, report | Presentation |
| Home Valley (5) | In | The storm horizon bearing (Presentation only) | Home Valley |
| Ore & Item Economy (4) | Out | Storm sink rows (through Stash's `Clear`); `storm_rate` for its F4 (F5 here) | Economy |
| Game Data & Tuning (1) | In | `storm` definitions, `tuning.storms` | GDT (format), Storms (values) |

## Formulas

**Systems-designer lens applied** (`lens-systems-designer.md`, in-session):
every variable at its minimum, maximum and 0. No positive loop: storms take,
never give, and the player damps them by building and repairing. The damage
itself is Building's F1 (with its cap) and the repair cost Building's F3; they
are not restated.

### F1. Storm interval

The `storm_interval` formula is defined as (64-bit unsigned integer arithmetic,
no floating point: R2):

`span_ms = 1000 × (interval_max_s − interval_min_s)`; `interval_ms = 1000 × interval_min_s + floor(r × (span_ms + 1) / 2^32)`; `nextStormAtMs = max(previousStormAtMs + interval_ms, resolveAtMs + 1000 × warning_lead_s)`

After the draw, `previousStormAtMs` becomes the due time of the storm just
resolved (the old `nextStormAtMs`).

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| r | int, 32-bit unsigned | 0 to 2^32 − 1 | calculated (the saved generator, first draw of the storm: R2) | A uniform draw |
| interval_min_s | int, `s` | 600 to 7,200 | data file (`tuning.storms`) | Shortest interval (3,000 s, 50 min) |
| interval_max_s | int, `s` | `interval_min_s` to 10,800 | data file (`tuning.storms`) | Longest interval (4,200 s, 70 min) |
| warning_lead_s | int, `s` | 60 to 1,800, below `interval_min_s` | data file (`tuning.storms`) | Warning time (600 s) |
| previousStormAtMs | int, `ms` | 0 and up | calculated (saved) | When the last storm was due (a new game uses 0) |
| resolveAtMs | int, `ms` | 0 and up | calculated | The `playTimeMs` passed to the `AdvanceTo` that resolved it (a new game uses 0) |
| interval_ms | int, `ms` | 600,000 to 10,800,000 | calculated | The drawn interval |

**Output Range:** intervals of 50 to 70 minutes of play inclusive, mean 60,
with MVP values. The next storm counts from when the last was *due*, so a storm
resolved at home (on its tick) keeps the drawn rhythm exactly. A storm resolved
late at a run's end also keeps it unless that would leave less than
`warning_lead_s` of warning: the `max` then puts the next storm a full warning
lead after the resolution (design review, 2026-11-29). So the player always
gets the full warning at home, and a run of any length meets at most one storm
(R9). No new save field: the inputs are the saved schedule and the clock.
**Boundaries:** `interval_min_s = interval_max_s` gives a fixed interval
(`span_ms` 0, the draw ignored). The `warning_lead_s < interval_min_s`
constraint (Tuning Knobs), not the 600 s floor, keeps every interval longer
than the warning. `r × (span_ms + 1)` is below 2^56, so 64-bit arithmetic
cannot overflow.
**Example:** r = 1,073,741,824 (a quarter of 2^32): floor(2^30 × 1,200,001 /
2^32) = 300,000, so `interval_ms` = 3,300,000. A storm due at 3,600,000 ms and
resolved at home at 3,600,000 schedules the next at max(6,900,000, 4,200,000)
= 6,900,000. The same storm resolved at a run's end at 6,500,000 schedules it
at max(6,900,000, 7,100,000) = 7,100,000.

### F2. Storm strength

The `storm_strength_draw` formula is defined as:

`k = floor(r × W / 2^32)` with `W = Σ weight`; the storm is the first `storm.*` definition, in ascending id order, whose running total of weights exceeds `k`; the first storm of a new game is `storm.normal` (its draw is taken and discarded: R2)

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| r | int, 32-bit unsigned | 0 to 2^32 − 1 | calculated (the saved generator, second draw of the storm: R2) | A uniform draw |
| weight(s) | int, `count` | 0 to 100 | data file (`storm` definition) | Relative chance (normal 3, strong 1) |
| W | int, `count` | 1 to 100 × definitions | calculated | Sum of weights |
| k | int | 0 to W − 1 | calculated | The bucket drawn |
| P(storm s) | share | 0 to 1 | calculated | `weight(s) / W`, the chance a drawn storm is s |

**Output Range:** normal 0.75, strong 0.25. In a new game's first four hours
(about four storms) the chance of at least one strong storm is 1 − 0.75³ ≈
0.58 (the first is always normal); in any later four hours, 1 − 0.75⁴ ≈ 0.68.
**Boundaries:** a weight of 0 removes a strength from the draw; all weights 0
fails Game Data & Tuning's validation (a Storms check: at least one positive
weight), so W ≥ 1 and k is always defined.
**Example:** W = 4, running totals normal 3, strong 4. r = 3,435,973,837 (0.8
of 2^32): k = floor(3.2) = 3, not below 3, so strong.

### F3. Storms in a window (pacing check)

The `storms_in_window` formula is defined as:

`n_max(L) = floor(L / interval_min_s) + 1` for a window L of play at home; a run meets at most one storm whatever its length (F1's `max` rule, R9); the pacing check warns when `max_run_s ≥ interval_min_s`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| L | int, `s` | 0 and up | calculated | Length of a window of play |
| interval_min_s | int, `s` | 600 to 7,200 | data file | Shortest interval |
| max_run_s | int, `s` | 60 and up | data file (Run Flow's `tuning.run_flow`: 900; per trade from Tier 2b, largest planet 2,700) | The longest run the game designs for |
| n_max | int, `count` | 1 and up | calculated | Most storms that can fall in the window |

**Output Range:** with a 15-minute window and a 50-minute minimum interval, 1.
Since the design review (2026-11-29) this is no longer what keeps a ready home
standing on a run: F1 schedules the next storm only when the last resolves, so
a run of any length meets one storm at most, and Run Flow's `max_run_s` (which
"does not end a run") need not be enforced for the guarantee. The catalog-load
check is a **pacing warning**, naming both values, when `max_run_s ≥
interval_min_s`: a run could then span a whole interval, most storms would land
while the player is away and unable to act, and F1's `max` would stretch the
schedule. Run Flow's own `run_window` check (its F2) stays as it is.
**Boundaries:** Run Flow owns `max_run_s`; oxygen bounds a run in practice
(Oxygen's F2 longest run, 806 s with MVP values).
**Example:** `max_run_s` 900: floor(900 / 3,000) + 1 = 1, no warning; 3,000:
warning.

### F4. On the way

The `storm_on_the_way` formula is defined as:

`on_the_way = (nextStormAtMs − playTimeMs) ≤ warning_lead_s × 1000`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| nextStormAtMs, playTimeMs | int, `ms` | 0 and up | calculated (saved) | The schedule and the clock |
| warning_lead_s | int, `s` | 60 to 1,800 | data file (`tuning.storms`) | Warning time (600 s) |
| on_the_way | bool | true / false | calculated | The forecast's state |

**Output Range:** true for the last 10 minutes before each storm.
**Boundaries:** `warning_lead_s` must stay below `interval_min_s` (a
constraint), or a storm would be on the way the moment the last one ended.
**Example:** next storm at 6,900,000 ms, clock 6,350,000: 550 s ≤ 600, on the
way.

### F5. Storms per run (for the pacing report)

The `storm_rate` formula is defined as:

`storm_rate = pacing_cycle_s / ((interval_min_s + interval_max_s) / 2)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| pacing_cycle_s | float, `s` | 300 to 3,600 | data file (`tuning.storms`, report only; estimate 1,200) | Play time per attempted run, home time included |
| interval_min_s, interval_max_s | int, `s` | as F1 | data file | Interval range |
| storm_rate | float | 0.03 to 6 | calculated | Storms per attempted run; Ore & Item Economy's F4 `storm_rate` |

**Output Range:** 1,200 / 3,600 = **0.33** storms per run with MVP values; the
extremes are 300 / 9,000 ≈ 0.03 and 3,600 / 600 = 6. F1's `max` rule can only
lengthen an interval after a run, so this is a slight overestimate (on the safe
side for Economy). Storm repair spends only valley materials (Building F3: an
amber piece repairs from its stick twin's rock and stick basis), so storms cost
run ore only through emptied stashes (Economy's storm sink), which a prepared
player avoids; the `per_storm` repair cost in runs is 0 with MVP values.
**Boundaries:** report only; no rule reads it.
**Example:** see Output Range.

## Edge Cases

**Systems-designer lens applied** to Sections C and D as written; every case
found is included.

**Timing**

- **If a Storms tuning key changes live** (development builds): an action
  already started keeps the values it started with (Game Data & Tuning R12): a
  storm already scheduled or being applied keeps the strength and time it was
  given. Exception: `storm.*` fields never change live at all (`limits.storm`
  has no `live` field; Tuning Knobs).

- **If a storm falls due on the tick the player launches a run**: Session &
  Authority's rule applies (its Edge Cases): the launch request holds the
  clock; the storm resolves at the run's end with the forecast result.
- **If a run lasts longer than an interval** (against F3's pacing warning):
  only one storm is ever scheduled, so one storm comes due (the run HUD shows
  Passed), it resolves at the run's end, and F1's `max` puts the next a full
  `warning_lead_s` after that. Two storms can never resolve in one call.
- **If the player comes home with the next storm close**: F1 guarantees at
  least `warning_lead_s`; if the next storm is inside the window on arrival,
  its warning and cue follow the "While you were away" statement (R4).
- **If a roof falls in a storm over a sheltered stash**: the stash keeps its
  contents that storm (`shelteredAtStart`, R6 step 3) and is unsheltered from
  then on; the next preview says so.
- **If the game is paused**: the clock stops; nothing comes due (R1).
- **If the game is closed**: the clock stops; on load the saved clock (or the
  later play-time note) continues it (ADR-0003, Decision 8).
- **If the game crashes at home after a storm resolved but before the save
  finished**: on restart the `AdvanceTo` on entering At Home (Session &
  Authority, R7) replays the same storm with the same result before any request
  (ADR-0003, Decision 6: deterministic given the saved state), and
  `stormsWeathered` rises once, not twice.
- **If a save is loaded already inside the warning window**: the forecast
  enters On the way, the cue plays once and the sky starts at its interpolated
  darkness (R4).

**Preview**

- **If the player changes the home after reading the preview**: it updates
  after every home change (R5); the storm does what the latest preview says.
- **If the preview runs during a waited write**: it reads the model, not the
  queue; nothing changes.
- **If the home is very large** (2,000 pieces): the preview is one resolution
  on a copy; budget in Acceptance Criteria (under 5 ms).

**At home during a storm**

- **If a panel is open on a stash that is emptied**: the rows empty at once
  (Stash, Edge Cases); if its piece fell, the panel closes with its notice.
- **If the player stands on a piece that falls**: Player Controller's rule
  (they drop to what is below: its Edge Cases).
- **If the player repairs during the 60 s show**: allowed; the storm already
  resolved, so the repair fixes the new damage and the remaining show plays
  over the repaired home.
- **If Build mode is on**: the ghost stays; any refusal recomputes against the
  changed home.

**Runs and deaths**

- **If the player dies on a run while a storm passed**: the run-end order
  applies storms first, then the death; the statement shows on arrival with
  the death screen's list.
- **If a run is abandoned and a storm passed**: Resolving applies it once
  after load (ADR-0003, Decision 6); the notice lists it with the lost items.

**Degenerate strategies checked**

- **Quitting to reroll a storm**: the schedule and generator are saved;
  nothing changes (ADR-0003, Decision 5).
- **Pausing to wait out a storm**: the clock stops with the game; the storm
  waits too.
- **Starting a new game for a gentler schedule**: loses the home (Save & Load).
- **Leaving the stash in the pack during a storm**: works (carried items are
  never hit) and blocks the pack; accepted (Stash, Edge Cases).
- **Staying on runs to avoid storms**: storms resolve at the run's end anyway.

## Dependencies

### Upstream (this system depends on)

| System | Hard / soft | Interface | Status |
|---|---|---|---|
| Building (11) | Hard | `ApplyStorm` and its `StormResult` (`shelteredAtStart`), `SimulateStorm` for `Preview`, `IsHomeReady` | Approved (its R7 asks for R5 and R6 step 3 as now written) |
| Stash (12) | Hard | `ClearStash` | Approved (its R7 shelter timing now met) |
| Session & Authority (2) | Hard | Tick and clock (its F2), pause, calls to `AdvanceTo` (its R7) | Approved |
| Save & Load (7) | Hard | `clock` part (`playTimeMs`, `previousStormAtMs`, `nextStormAtMs`, strength, generator), `profileSeed`, `stats` | Approved |
| Game Data & Tuning (1) | Hard | `storm` definitions, `tuning.storms`, the Storms catalog checks (R3, F2, F3) | Approved |
| Home Valley (5) | Soft | Storm horizon bearing | Approved |
| Run Flow (22) | Soft | `max_run_s` for F3's pacing warning (a check only); the run's end reaches Storms through Session & Authority, never from Run Flow | Approved |
| Ore & Item Economy (4) | Soft | The item-container contract, reached through Stash's `ClearStash` (R6 steps 2 and 3); the storm sink rows it reports | Approved |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Run Flow (22) | Soft | Forecast and preview at launch; storms resolved first at run end | Approved (its upstream row lists Storms as Soft) |
| Home HUD & Panels (15), Run HUD (24) | Hard | Forecast, preview line and its order, Passed state, notices, statements | Designed |
| Visual Feedback & Lighting (25), Audio (26) | Hard | Forecast state, approach progress, storm show | Designed |
| First-Run Guidance (28) | Hard | Forecast anchor; the first storm; `interval_min_s` for its F5 | Designed |
| Oxygen (19) | Soft | `interval_min_s` for its F2 longest-run check | Designed |
| Accessibility & Options (29) | Soft | Reduced weather that never hides the forecast | Designed |
| Farming (31) | Hard (Alpha) | `playTimeMs` for growth; preview naming plots | Designed |
| Ore & Item Economy (4) | Soft | `storm_rate` (F5) | Approved: its F4 names Storms as owner, matching |

Bidirectional check (re-run at design review, 2026-11-29): Building names
Storms as the caller of `ApplyStorm`, `SimulateStorm`, `IsSheltered` and
`IsHomeReady`; its R7 asked Storms to use `shelteredAtStart` and
`SimulateStorm`, now done (R5, R6). Stash names Storms as the only caller of
`ClearStash`, and its step 3 conflict is resolved. Save & Load names Storms as
owner of `clock` (with `previousStormAtMs`) and of storms weathered, and seeds
the generator from `profileSeed`, matching R2. Session & Authority calls
`AdvanceTo` at home ticks, on entering At Home, at run end and when resolving,
matching R6. Run Flow, both HUDs, Visual Feedback & Lighting, Audio, First-Run
Guidance, Oxygen, Accessibility & Options and Farming each list Storms. The
systems index (Depends On re-derived 2026-11-30) lists this doc's Hard
upstream rows, matching; Soft rows are kept here only.

## Tuning Knobs

### This system's tuning set: `tuning.storms`

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `interval_min_s` | int | 3,000 | 600 | 7,200 | 60 | s | next_run (the storm already scheduled keeps its time and strength) | Storms become upkeep; F3 warns | Storms rare; the home rarely tested | Concept: 50 to 70 minutes |
| `interval_max_s` | int | 4,200 | 600 | 10,800 | 60 | s | next_run (the storm already scheduled keeps its time and strength) | The schedule feels mechanical | Long quiet spells | Concept |
| `warning_lead_s` | int | 600 | 60 | 1,800 | 30 | s | live | No time to repair or move a stash | The warning loses urgency | Ten minutes: a repair, a stash move and a run decision |
| `storm_show_s` | float | 60 | 15 | 180 | 5 | s | live | The storm is a blink | It drags on | One minute of weather |
| ~~`aftermath_s`~~ | — | — | — | — | — | — | — | — | — | Moved (consistency fix 2026-11-28): the statement's timing is Home HUD & Panels' (`statement_min_s` 10, F6); not a Storms knob |
| `pacing_cycle_s` | float | 1,200 | 300 | 3,600 | 60 | s | restart (report only) | F5 understates storms | F5 overstates | Estimate: a 15-minute run plus 5 at home |

**Constraints:** `interval_min_s ≤ interval_max_s` (so `interval_max_s`'s own minimum is the number 600, `interval_min_s`'s minimum; corrected 2026-11-30, cross-GDD review Info); `warning_lead_s <
interval_min_s`. **Interacts:** `interval_min_s` with Run Flow's `max_run_s`
(F3, a pacing warning only); `warning_lead_s` with F1's `max` rule; storm strengths with Building's `storm_resist`, `storm_hp` and
`max_damage_per_storm` (Building, F1 and F2).

### Knobs on definitions (`storm.*`)

| Field | Values | Range | Apply (`limits.storm`, Game Data & Tuning R1; never `live`) | Rationale |
|---|---|---|---|---|
| `strength` | normal 1, strong 2 | 1 to 5 | `restart` (scheduled storms are saved by id) | Strong reaches amber (resist 1); `storm.normal` must be the lowest (R3) |
| `weight` | normal 3, strong 1 | 0 to 100 | `next_run` (weights only pick storms not yet scheduled) | A quarter of storms strong |
| `pips` | 1, 2 | 1 to 5 | `restart` | Shown on the forecast |

### Knobs owned elsewhere (pointed to, not duplicated)

| Knob | Owner | Used here in |
|---|---|---|
| `storm_resist`, `storm_hp`, `max_damage_per_storm` | Building | R3, R9 |
| `max_run_s` | Run Flow | F3 |
| `note_interval_s` | Save & Load | R1 |
| `tick_rate_hz` | Session & Authority | R1 |

## Visual/Audio Requirements

**Art-director lens applied** (`lens-specialists.md`, Visual/Audio row; art
bible Sections 1, 2, 4, 6, 7). Required for a Gameplay system.

- **Section 1 and 2: weather changes light, value and motion, not hue.**
  "Magenta appears only on the storm warning icon." The storm's grey comes
  from sky, fog and light, never a full-screen grey filter.
- **Section 2 states:** *Storm on the way*: "Sun still up but dimming as a
  cloud bank rises over the valley rim; contrast softening", wind rising.
  *Storm*: "No sun. Dim, cool, flat overcast key (about 7500K)"; "Under the
  roof, an interior fill keeps the stash and haul in calm-valley colour while
  everything outside greys."
- **Section 4 and 7, forecast:** cream text and countdown on the slate panel;
  the icon is cream while far off and magenta with the warning triangle only
  when on the way; strength by pip count (colourblind backup: shape and pips,
  plus the storm sound cue).
- **Section 6:** "A storm's mark stays until repaired" (Building's shapes).
- **Section 2 performance note:** storm weather needs a 60 fps check
  (technical-artist); if it fails the effect is reduced, not the rule.

| Event | Visual | Audio |
|---|---|---|
| Clear | Calm valley light | Valley ambience |
| On the way (entry) | Icon turns magenta with triangle; cloud bank begins to rise on the storm horizon; light dims over the 10 minutes | One storm cue (low distant thunder roll) on entry; wind rises gradually |
| Storm (60 s) | Grey wall crosses the rim; rain; strong wind sway; reported damage appears (lean, fall, rubble; an emptied stash's display empties) | Rain, gusts, thunder; impacts as pieces fall; muffled indoors |
| Aftermath | Light returns; damage stays; grey statement | Dripping, birds return |
| On a run: on the way | Run HUD line "Storm at home in 10:00, Strong" (time from `warning_lead_s`) | The same cue, quieter |
| On a run: passed | Run HUD "Storm hit home, Strong: see on return" | None |

📌 **Asset Spec**: Visual/Audio requirements are defined. After the art bible
is approved, run `/asset-spec system:storms` for the cloud wall, rain and the
forecast icon set.

## Game Feel

- **Dread you can act on.** The ten-minute warning should change what the
  player does next (repair, move the stash, cut a run short) without forcing
  it.
- **The preview flips.** Fixing the home visibly turns the preview line to
  "Nothing will be lost": the satisfying "ready" moment.
- **The storm is a show, not a fight.** One minute of weather; the player can
  watch from inside, under the roof, in calm colour.
- **Playtest questions:** does the player check the forecast before launching
  a run? Does a strong storm feel different enough from a normal one?

## UI Requirements

- **Forecast** (Home HUD, top centre, always): icon, countdown (mm:ss of
  play), pips and "Normal"/"Strong"; the preview line under it; detail on
  request (which pieces, which stashes, their worth).
- **Run HUD:** countdown and pips; the on-the-way notice; the Passed line once the storm has come due (R4).
- **Launch prompt** (Run Flow): the forecast large with the preview line
  (art bible, Section 7: "the forecast large, on the slate panel, before the
  player commits").
- **Aftermath statement:** grey plain text listing damage, destruction and
  loss, or "The home held"; on return from a run, "While you were away: …".
- **Accessibility:** never colour alone (icon shape, pips, words, sound cue);
  an option to reduce weather effects (Accessibility & Options) that never
  hides the forecast.

📌 **UX Flag, Storms**: run `/ux-design` for the forecast, the preview detail
and the aftermath statement **before** writing epics.

## Cross-References

| Document | Section | What this doc relies on |
|---|---|---|
| `docs/architecture/adr-0003-home-and-storm-persistence.md` | Decisions 4 to 6, 8; Key Interfaces; verification 6 | Play-time clock, saved schedule, `AdvanceTo`, `StormReport`, note, forecast equals result |
| `design/gdd/game-concept.md` | Storm answers; Pillar 2; anti-pillars | 50 to 70 minutes; strength shown; forecast before a run; a ready home survives a normal run; storms are the one home threat |
| `design/gdd/building.md` | R7, R8, R12, F1, F2, Open Questions 4 | Damage application, shelter, readiness, the cap, the one-storm guarantee |
| `design/gdd/stash.md` | R7 | `ClearStash` |
| `design/gdd/session-and-authority.md` | R7, R12, Edge Cases | Clock tick, call points, launch on the storm's tick |
| `design/gdd/save-and-load.md` | R2 | `clock` part, storms weathered |
| `design/gdd/ore-and-item-economy.md` | R10, F4 | Storm sink; `storm_rate`; `per_storm` band |
| `design/gdd/home-valley.md` | R1, R5, Visual/Audio | Storm horizon; storms never touch the valley |
| `design/art/art-bible.md` | Sections 1, 2, 4, 6, 7 | Weather by light; magenta icon only; forecast; marks stay |

## Acceptance Criteria

**QA lens applied** (`lens-qa-lead.md`, in-session) against Sections C, D and
E as written: every rule and formula has a criterion, F1 to F4 at a boundary;
criteria 8 to 13, 16 and 17 cross into dependencies. **Revised at design
review (2026-11-29, qa-lead):** fixtures named, real-time waits replaced by
injected clocks, the performance criteria given a statistic, and criteria 25
to 37 added. Fixtures live in the Storms test folder and are built from the
MVP catalog: **`shelter_ref`** is Building's reference shelter (its F3 example: one
cell, 1 stick foundation, 3 stick walls, 1 stick doorway, 1 stick roof) with
every piece sound and one chest inside; **`preview_a`** is two exposed stick walls at condition 1 and one
unroofed chest holding 610 worth, next storm normal; **`home_2000`** is 2,000
pieces with 40 chests.

1. **GIVEN** a new game, **THEN** the next storm is `storm.normal`, due between
   3,000,000 and 4,200,000 ms inclusive. *(Logic)*
2. **GIVEN** a saved schedule and generator, **WHEN** the save is loaded twice
   and played to the next three storms, **THEN** both runs give identical
   times and strengths, in Mono and IL2CPP x64 builds alike. *(Logic)*
3. **GIVEN** r = 1,073,741,824 and a storm due at 3,600,000 ms resolved at
   3,600,000, **THEN** the next is due at 6,900,000 ms; with `interval_min_s` =
   `interval_max_s` = 3,000, every interval is 3,000,000 ms. *(Logic)*
4. **GIVEN** `profileSeed` 12345 and 10,000 storms after the first, **THEN** the
   share of strong storms is 0.25 ± 0.015 and every interval lies in
   [3,000,000, 4,200,000] ms. *(Logic)*
5. **GIVEN** the session paused and a fake frame clock advanced 600,000 ms over
   36,000 frames, **THEN** `playTimeMs` is unchanged and `AdvanceTo` is not
   called. *(Logic, injected clock; Integration with Session & Authority)*
6. **GIVEN** the next storm 600,001 ms away, **THEN** the forecast is Clear; at
   600,000 ms, On the way, and the cue plays once. *(Logic)*
7. **GIVEN** `preview_a`, **THEN** the preview reads exactly "2 walls will fall
   · 1 stash will be emptied (worth 610)"; **WHEN** both walls are repaired and
   a roof is placed over the chest, **THEN** it reads "Nothing will be lost"
   plus the chipped count for any exposed piece; **AND GIVEN** a hammer rack
   on open ground holding the hammer, **THEN** it reads "the hammer will be
   lost" and never "Nothing will be lost", and the storm then empties the
   rack (R5, cross-GDD review C3, 2026-11-30). *(Integration with Building,
   Stash and Tools & Gear)*
8. **GIVEN** a preview, **WHEN** the storm resolves with no home change in
   between, **THEN** the report lists exactly the pieces and stashes the
   preview listed. *(Integration with Building and Stash)*
9. **GIVEN** `shelter_ref` and a strong storm, **WHEN** `AdvanceTo` resolves it,
   **THEN** each shell piece is at condition 1, none fell (damage cap), and the
   chest is untouched. *(Integration with Building)*
10. **GIVEN** an amber wall and a normal storm, **THEN** its condition stays 0;
    with a strong storm, 1. *(Integration with Building)*
11. **GIVEN** an unsheltered stash holding 600 worth, **WHEN** a storm resolves,
    **THEN** `ClearStash(id, false)` empties it and the report lists it; a
    sheltered stash is untouched. *(Integration with Stash)*
12. **GIVEN** a storm that fells a stash's piece, **THEN** `ClearStash(id,
    true)` runs and the container no longer exists. *(Integration with Stash
    and Building)*
13. **GIVEN** a storm due during a run, **WHEN** the run ends by extraction,
    **THEN** `AdvanceTo` runs before the haul is placed, the haul is untouched,
    and "While you were away: …" shows on arrival; **WHEN** the run ends by
    death instead, **THEN** the storm is applied before the death's losses, the
    death screen lists only the run's losses, and the statement shows at home.
    *(Integration with Run Flow and Session & Authority)*
14. **GIVEN** each storm resolved, **THEN** `stats.stormsWeathered` rises by 1.
    *(Logic)*
15. **GIVEN** `interval_min_s` 3,000, **THEN** `max_run_s` 900 gives F3 = 1 and
    no warning; `max_run_s` 3,000 and 3,200 each give the pacing warning naming
    both values. *(Logic)*
16. **GIVEN** a home ready by `IsHomeReady` with every non-empty stash
    sheltered, **WHEN** a run of 2,700 s is launched and a storm comes due
    during it, **THEN** on return nothing has fallen and no stash was emptied.
    *(Integration with Building, Stash and Run Flow)*
17. **GIVEN** the save written at launch and no run-end save, with a storm
    falling due during the run, **WHEN** the game is restarted, **THEN** the
    storm applied matches the preview shown at launch. *(Integration with Save
    & Load)*
18. **GIVEN** a run 7,000 s long with a storm due at its 100th second, **THEN**
    exactly one storm resolves at the run's end and the next is due at least
    600,000 ms after that `playTimeMs`. *(Logic)*
19. **GIVEN** a test catalog with every storm weight 0, or without
    `storm.normal`, or with a `strength` of 0, **THEN** validation fails.
    *(Logic)*
20. **GIVEN** `warning_lead_s` equal to `interval_min_s` (3,000) in a test
    catalog, **THEN** validation fails the constraint. *(Logic)*
21. **GIVEN** a storm at home, **THEN** retained screenshots at about 0, 30 and
    60 s of the show, signed off by the art-director, are in
    `production/qa/evidence/`. *(Visual)*
22. **GIVEN** the forecast On the way at home, **THEN** a retained screenshot
    shows magenta (the art bible's magenta range) only inside the forecast
    icon's bounds, with the triangle and pips. *(UI)*
23. **GIVEN** `home_2000` in a Release build on the reference machine (ADR-0007),
    **WHEN** 100 recomputes are triggered by single placements,
    **THEN** the 95th-percentile main-thread time of `Preview()` (Profiler
    marker `Storms.Preview`) is under 5.0 ms. *(Performance)*
24. **GIVEN** the full storm effect at home on the reference machine (ADR-0007) at its default
    quality preset over the 60 s show, **THEN** the 1% low frame time is at
    most 16.6 ms (the 60 fps frame budget, ADR-0007); a separate run with reduced weather (Accessibility &
    Options) meets the same bar. *(Performance, playtest)*
25. **GIVEN** a storm due at 3,600,000 ms with r = 1,073,741,824, **WHEN** it is
    resolved by `AdvanceTo(4,500,000)`, **THEN** `nextStormAtMs` is 6,900,000
    (counted from due); **WHEN** resolved by `AdvanceTo(6,500,000)`, **THEN**
    7,100,000 (the `max` rule). *(Logic)*
26. **GIVEN** a stick roof at condition 1 over a chest, **WHEN** a storm fells
    the roof, **THEN** the chest is not emptied by that storm, the preview
    beforehand said so, and the next preview lists the chest. *(Integration
    with Building and Stash)*
27. **GIVEN** `clock.generator` S, **WHEN** `Preview()` runs 50 times, **THEN**
    `clock.generator`, `playTimeMs`, `stats` and the home model are
    byte-identical to before. *(Logic)*
28. **GIVEN** a wall at condition 1 supporting a sound roof, **THEN** preview
    and report both list the roof as fallen (cascade). *(Integration with
    Building)*
29. **GIVEN** a save captured before a home storm resolved, **WHEN** loaded and
    ticked once, **THEN** the `StormReport` equals the original and
    `stormsWeathered` rises by exactly 1. *(Integration with Save & Load and
    Session & Authority)*
30. **WHEN** a strong storm resolves, **THEN** player health, the carried
    inventory, the valley ground and gather spots are unchanged (R10).
    *(Logic)*
31. **GIVEN** a run during which the forecast crosses into On the way, **THEN**
    the run HUD shows "Storm at home in 10:00, Strong" once and no preview;
    with `warning_lead_s` 300, "5:00". **WHEN** the storm comes due, **THEN** it
    shows Passed with no countdown until the run ends. *(Integration with Run
    HUD)*
32. **GIVEN** each of place, remove, repair, stash move, deposit, withdrawal
    and craft, **THEN** the preview line is recomputed before the next frame.
    *(Logic, parameterised)*
33. **GIVEN** a save loaded 300 s before the next storm, or an arrival home
    300 s before it, **THEN** the forecast is On the way and the cue plays
    once, after any "While you were away" statement. *(Integration with Home
    HUD & Panels)*
34. **GIVEN** a storm at home, **WHEN** the player repairs, places and uses a
    stash during the show, **THEN** each succeeds, all reported damage was
    visible within 10 s, and the statement marks the repaired piece
    "(repaired)". *(Integration with Building and Home HUD & Panels)*
35. **GIVEN** MVP values, **THEN** F5 gives `storm_rate` 0.333 ± 0.001.
    *(Logic)*
36. **GIVEN** a storm falling due in the same frame a launch request is
    accepted, **THEN** Session & Authority's same-frame criterion holds and the
    storm resolves at the run's end with the launch preview's result.
    *(Integration with Session & Authority)*
37. **GIVEN** a plot with a glowcap crop that would fall (Alpha), **THEN** the
    preview line includes "1 plot will fall (glowcap)". *(Integration with
    Farming, Alpha)*

## Open Questions

| # | Question | Owner | Target |
|---|---|---|---|
| 1 | Run Flow must keep the longest possible run below `interval_min_s` (F3) and show the forecast and preview on the launch prompt (R4, R5). **Answered 2026-11-29: Run Flow R2 shows forecast, preview and readiness; since F1's `max` rule a run meets one storm whatever its length, so `max_run_s` is only a pacing check (F3).** | Run Flow (22) | Done |
| 2 | The generator algorithm and how it is seeded at a new game (any source is fine; only its saved state matters) belong in the first Storms story or an ADR-0003 note. **Partly answered 2026-11-29: the seed source is `profileSeed` (Save & Load R2); the algorithm stays with the first Storms story.** Its contract (integer draws, two per storm in a fixed order, sorted ids) is R2 since the design review. **Decided 2026-11-30 by ADR-0005 (D6): `pcg32/1`, state as two int64 words, seeded from `profileSeed` (R2).** | lead-programmer | Done |
| 3 | Should strong storms be rarer in the first hours (a weight that grows with storms weathered)? Out of the MVP; check at the first playtest. | Designer | First playable |
| 4 | Does the storm horizon (Home Valley) vary per storm or stay fixed? Presentation only. | art-director, Home Valley | `/asset-spec` |
| 5 | `pacing_cycle_s` (1,200 s) is an estimate; Economy's `storm_rate` should be re-measured at the first Milestone B playtest. | economy-designer | First Milestone B playtest |
| 6 | An option to reduce weather effects for comfort or performance, which never hides the forecast. **Answered 2026-11-29 by Accessibility & Options R1 (Seeing: reduced weather) and Visual Feedback & Lighting; it never hides the forecast (A&O R10).** | Accessibility & Options | Done |
| 7 | Co-op: whether a host can pause (ADR-0003, Decision 4: for the co-op ADR). | network-programmer | Before Tier 2a |
| 8 | Strength only matters once the home has amber (stick resist 0, damage capped at 1): does the second pip mean anything to a player with an all-stick home? If not, the fix belongs to Building (for example strong storms reaching more exposure), a scope change. (Design review, game-designer.) | Designer | First playable |
| 9 | A player who repairs before every storm loses nothing (intended: R9, "Where loss is meant to come from"). If repair feels like an hourly chore, make it faster, not costlier. (Design review, game-designer and creative-director.) | Designer | First playable |
| 10 | Should the run HUD keep the launch-time preview line, frozen ("stash outside (610)"), so "one more seam" weighs what is actually at stake? Run HUD owns the look. (Design review, game-designer.) **Decided 2026-12-01 by the designer: no frozen preview line in the MVP** (`design/ux/hud.md` HD9); revisit with Milestone B playtest evidence. | Run HUD (24), ux-designer | Done for the MVP |
| 11 | Cross-doc: the warning icon's shape differs across Storms R4 ("magenta with the warning triangle"), Home HUD & Panels (R3 "triangle with the glyph", its Visual/Audio "glyph becomes the triangle") and Run HUD ("magenta triangle"). One shape must be chosen for the colourblind backup. **Answered (seen at re-review 2026-11-29): Home HUD & Panels R3 and Run HUD now both say the glyph turns magenta with the warning triangle added, matching R4.** | Home HUD & Panels (15), Run HUD (24), art-director | Done |
| 12 | Cross-doc: Home HUD & Panels hides the forecast during its unpacking sequence (at most 4 s), against R4 and Accessibility & Options R10 ("never hidden"). Storms keeps "never hidden"; the HUD or A&O must change. **Answered (seen at re-review 2026-11-29): Home HUD & Panels now dims the forecast during unpacking and never hides it (its layout table and R11).** | Home HUD & Panels (15), Accessibility & Options (29) | Done |
| 13 | Accessibility: captions for falling pieces and thunder during the show (A&O lists only "storm on the way"); what reduced weather reduces (sky dimming, rain motion); no lightning flashes, or the flash guideline. **Mostly answered (updated 2026-12-01):** A&O R4 captions thunder and each falling piece ("[Thunder]", "[Wall falls, left]") under All danger cues; A&O R1 and Visual Feedback & Lighting R8 say reduced weather reduces rain density and wind sway only (never the sky wall, the sun dimming or the forecast); A&O R10 and F6 hold any lightning to `flash_max_hz` (2 Hz). **Still open:** whether the show has lightning flashes at all (`design/accessibility-requirements.md` A8). | Storms, Accessibility & Options (29) | Storms' next review |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

Taken under the designer's standing approval, each the recommended option, each
logged. The designer reviews them at the first playable.

1. Player Fantasy: "I saw it coming", with "One more seam, or home to the roof"
   as its pull on runs.
2. **Two strengths, normal (1) and strong (2), a quarter strong; Building's
   damage capped at one per piece per storm,** so strength decides which tiers
   are hit and a ready home always survives one storm. *Major: answers the
   concept's open "how strong storms are"; revises Building's F1.*
3. **An exact preview of what the next storm will do,** from the same pure
   function. *Major: shapes the forecast UI.*
4. The first storm of a new game is always normal.
5. "On the way" ten minutes out.
6. A 60-second storm show after an instant resolution; the player can act
   throughout.
7. The next storm counts from when the last was due.
8. Storms never hurt the player.
9. **Design review (2026-11-29), each the recommended option:** the generator
   contract (integer draws, two per storm, interval first, the first storm's
   strength draw discarded, sorted ids: R2); the next storm at least a full
   warning lead after the resolution (F1's `max`), so a run of any length meets
   one storm and F3 becomes a pacing check; a stash keeps its contents in the
   storm that fells its roof (`shelteredAtStart`, matching Building and
   Stash); the preview calls Building's `SimulateStorm` and never touches the
   generator; the preview line's order and "· n pieces chipped"; a Passed
   state on runs; the On the way cue on load and arrival; the forecast and
   presentation machines split; damage shown within 10 s of the show; storm
   `strength` at least 1 and `storm.normal` the lowest. *None changes the save
   format: `previousStormAtMs` keeps its meaning (when the last storm was
   due).*

### Decisions by the designer (2026-11-30, cross-GDD review)

10. Decided 2026-11-30 by the designer: **the hammer rack is counted like a
    stash** in the preview, the HUD form and the launch warning (R5; Stash
    R12; cross-GDD review C3, option a). "Nothing will be lost" shows only
    when no container piece that holds anything would be emptied or lost.
11. Decided 2026-11-30 by the designer: **storms that do nothing to an
    all-amber home are the reward for upgrading**, not a gap to close
    (cross-GDD review D3). No new strength or effect is added.
12. Decided 2026-11-30 by the designer: `interval_min_s` and
    `interval_max_s` apply `next_run` (the storm already scheduled keeps its
    time and strength) and `pacing_cycle_s` applies `restart` (report only),
    under Game Data & Tuning R1 (cross-GDD review C1).
13. Decided 2026-11-30 (designer's standing approval, cross-GDD review D4):
    **Player Fantasy 2 no longer sells the storm as a reason to leave a run.**
    The stake on a run is the one chosen at launch (R5's preview, R9); the
    storm is a deadline for preparing the home, not for leaving it
    (`game-concept.md`, anti-pillars). Wording only; no rule changes.
