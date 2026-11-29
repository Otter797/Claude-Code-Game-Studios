# Storms

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-11-29 (seed and previousStormAtMs per Save & Load; later-tier additions requested by Farming, Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes), Pillar 5 (Home is the scoreboard)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: every storm is forecast with time, strength and an exact preview of its effect from the same pure function (R4, R5), with a ten-minute warning (F4) and a saved schedule that cannot be rerolled (R2). Pillar 3 by real losses (falling pieces, emptied stashes: R6) left standing until repaired. Pillar 1 by the forecast on runs pulling against "one more seam" (R4). Pillar 5 by amber walls earning their cost against strong storms (R3). Anti-pillars hold: storms are the one home threat, set a deadline for preparing and not for leaving, never come due while paused or closed (R1, R10), and a ready home survives any normal run (R9, F3). Looked hardest for a surprise loss: none; the preview equals the result.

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
stashes emptied. That preview is the same pure function that resolves the
storm, so the storm does exactly what was forecast.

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
2. **"One more seam, or home to the roof."** *Moment:* deep on the asteroid,
   the run HUD says "Storm at home in 9:40, strong"; the player weighs the
   tidestone seam against a stash left outside. *Pillar 1: "getting it home
   more tense."* Asks of the design: the forecast visible on runs; the storm
   resolving at the run's end with the same result.
3. **"The rubble tells the story."** *Moment:* the player returns to a leaning
   lean-to and a rubble mound where last week's shed stood. *Pillar 3: "this
   pillar picks the sting".* Asks of the design: no softening, damage left
   standing until repaired.

**Chosen: 1, "I saw it coming", with 2 as its pull on runs** (logged). The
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
- **systems-designer.** One pure function, `AdvanceTo`, with a fixed order;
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
(ADR-0003, Decision 4). It accumulates tick time without rounding each tick.
Save & Load keeps it in the `clock` part; the play-time note limits what a
crash can lose (ADR-0003, Decision 8).

**R2. The schedule.** The save holds `previousStormAtMs`, `nextStormAtMs` (both
64-bit integer milliseconds), `nextStormStrength` (a `storm.*` id) and
`generatorState` (ADR-0003, Decision 5; Save & Load R2). The generator is a
deterministic random generator whose whole state is saved; it is seeded once
when a new game starts, from the save's `profileSeed` (Save & Load R2). When a storm resolves, the next one is drawn at once:
its interval by F1 and its strength by F2. Loading the same save always gives
the same storms. A new game's first storm is drawn the same way, except that
it is always normal (R3).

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
shelter meets the gentlest storm.

**R4. The forecast.** Always available at home, on runs and on the launch
prompt (art bible, Section 7):

- **Countdown:** `nextStormAtMs − playTimeMs` as minutes and seconds of play.
- **Strength:** pips (1 or 2) and the word "Normal" or "Strong".
- **State:** *Clear* while more than `warning_lead_s` (600 s) away, *On the
  way* within it (F4): the icon turns magenta with the warning triangle (the
  only magenta in the home), the storm sound cue plays once, and the sky
  begins its "storm on the way" lighting (Visual/Audio).
- **Preview** (at home and on the launch prompt): R5.

On a run, the run HUD shows countdown and strength; when the storm crosses
into *On the way* during the run, a one-line notice says "Storm at home in
10:00, Strong". No preview is shown on a run (nothing at home can change
until the player returns).

**R5. The preview.** `Preview()` runs the same resolution as R6 for the next
storm on a copy of the home model, at its strength, and returns the same
report shape without changing anything: pieces that would be damaged, pieces
that would fall (including the cascade), stashes that would be emptied (with
their worth) or lost. It is recomputed after every home change (place, remove,
repair, stash move, craft) and shown as one line, for example "2 walls will
fall · 1 stash will be emptied (worth 610)", or **"Nothing will be lost"**,
with the detail on request. Because it is the same pure function on the same
inputs, the storm does exactly what the last preview said, if the home does not
change in between (ADR-0003 verification 6: "the storms applied are the same
ones the forecast showed").

**R6. Resolving storms: `AdvanceTo(playTimeMs)`.** Owned here and called only
by the Authority layer (ADR-0003, Decision 6): on every home tick, once at the
end of a run (before the haul is placed), and once after loading an abandoned
run. For each storm whose `nextStormAtMs ≤ playTimeMs`, in time order:

1. Building `ApplyStorm(strength)`: exposed pieces take damage, pieces at
   `storm_hp` fall, unsupported pieces cascade (Building, R7); returns damaged
   and fallen ids, fallen already out of the model.
2. For each fallen piece that held a container: `ClearStash(pieceId,
   remove: true)` (Stash, R7).
3. The shelter check on every standing container piece (Building's
   `IsSheltered`); each unsheltered one: `ClearStash(pieceId, remove: false)`.
4. `stats.stormsWeathered` += 1 (Save & Load, R2).
5. Draw the next storm (R2).
6. Add a `StormReport` (storm id, strength, damaged, fallen, containers
   emptied or removed with what they held) to the list returned.

It changes nothing else and reads only the model, the clock and tuning data;
it is a pure function (ADR-0003). At home a resolution is a save point. During
a run it is never called; the clock still advances.

**R7. The storm at home, in the world.** The model resolves at one instant.
Presentation then plays the storm over the valley for `storm_show_s` (60 s):
the grey wall arrives over the rim (Home Valley's storm horizon), rain and
wind, and the reported damage appears during the show (pieces lean, fall to
rubble, an emptied stash's display empties). When it ends, a plain grey
statement lists what was damaged, destroyed or lost, or "The home held". The
player can move, build, repair and use stashes throughout: the storm is
already resolved, and nothing at home hurts the player.

**R8. A storm during a run.** Not resolved until the run ends (ADR-0003). At
the end of the run (extraction or death) the Authority layer calls
`AdvanceTo` first; the home the player returns to shows the result, and the
statement appears on arrival ("While you were away: …"), with no replay of the
weather. The haul is never touched (it is placed after).

**R9. A run of normal length cannot flatten a ready home.** With at most one
damage per piece per storm (R3), every MVP piece needs at least two storms to
fall from sound (Building, F2), and with a minimum interval of 50 minutes a
run shorter than that sees at most one storm (F3). A home with every piece
sound (Building's `IsHomeReady`) and every non-empty stash sheltered therefore
loses nothing to a storm during an ordinary run. The launch prompt shows the
preview so the player can see this before they go.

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
- **Longest run (Tier 2b and 3).** R9 and F3 read the largest per-trade
  `max_run_s` (planet 2,700 < 3,000), so a run of any trade sees at most one
  storm.

### States and Transitions

**The forecast state** (derived from the clock, not saved):

| State | Condition | Shown |
|---|---|---|
| **Clear** | Time to the storm > `warning_lead_s` | Cream icon, countdown, pips |
| **On the way** | Time to the storm ≤ `warning_lead_s` | Magenta icon with triangle, countdown, pips; sky darkening; cue played on entry |
| **Storm** (home only, presentation) | Within `storm_show_s` after a resolution at home | The weather plays; forecast already shows the next storm |
| **Aftermath** (presentation) | After the show, or on return home after a storm on a run | The grey statement until dismissed |

| From | To | Trigger |
|---|---|---|
| Clear | On the way | Clock crosses `nextStormAtMs − warning_lead_s` |
| On the way | Storm | `AdvanceTo` resolves the storm at home |
| On the way | Clear (next storm) | The storm resolves at a run's end; the player arrives home into Aftermath |
| Storm | Aftermath | `storm_show_s` passes |
| Aftermath | Clear | Dismissed by a press after 2 s, or leaves on its own after 10 to 30 s by length (Home HUD & Panels owns the timing: R8, F6) |

A storm resolving schedules the next at once, so the forecast never shows
"none".

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Building (11) | Out (calls) | `ApplyStorm(strength)`, `IsSheltered`, `IsHomeReady`; the copy of the home model for `Preview` | Building; Storms calls, never the reverse |
| Stash (12) | Out (calls) | `ClearStash(pieceId, remove)` | Stash |
| Session & Authority (2) | In | The tick advancing the clock; calls to `AdvanceTo` (home ticks, run end, abandoned run); pause | Session & Authority owns when; Storms owns what |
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

The `storm_interval` formula is defined as:

`interval_ms = round(1000 × (interval_min_s + u × (interval_max_s − interval_min_s)))`; `nextStormAtMs = previousStormAtMs + interval_ms`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| u | float | 0 to just under 1 | calculated (the saved generator) | A uniform draw |
| interval_min_s | float, `s` | 600 to 7,200 | data file (`tuning.storms`) | Shortest interval (3,000 s, 50 min) |
| interval_max_s | float, `s` | `interval_min_s` to 10,800 | data file (`tuning.storms`) | Longest interval (4,200 s, 70 min) |
| previousStormAtMs | int, `ms` | 0 and up | calculated (saved) | When the last storm was due (a new game uses 0) |
| interval_ms | int, `ms` | 600,000 to 10,800,000 | calculated | Time to the next storm |

**Output Range:** 50 to 70 minutes of play, mean 60, with MVP values. The next
storm counts from when the last was *due*, not when it resolved, so a storm
resolved late at a run's end does not push the schedule back.
**Boundaries:** `interval_min_s = interval_max_s` gives a fixed interval.
The 600 s floor keeps an interval longer than the warning lead.
**Example:** u = 0.25 → 3,000 + 0.25 × 1,200 = 3,300 s; a storm due at
3,600,000 ms schedules the next at 6,900,000 ms.

### F2. Storm strength

The `storm_strength_draw` formula is defined as:

`P(storm s) = weight(s) / Σ weight` over the `storm.*` definitions; the first storm of a new game is `storm.normal`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| weight(s) | int, `count` | 0 to 100 | data file (`storm` definition) | Relative chance (normal 3, strong 1) |
| P(storm s) | float, share | 0 to 1 | calculated | Chance a drawn storm is s |

**Output Range:** normal 0.75, strong 0.25. In a 4-hour session (about four
storms) the chance of at least one strong storm is 1 − 0.75³ ≈ 0.58 (the
first is always normal).
**Boundaries:** a weight of 0 removes a strength from the draw; all weights 0
fails Game Data & Tuning's validation (a Storms check: at least one positive
weight).
**Example:** u = 0.80 against cumulative 0.75 → strong.

### F3. Storms in a window (the run guarantee)

The `storms_in_window` formula is defined as:

`n_max(L) = floor(L / interval_min_s) + 1`; the guarantee holds when `max_run_s < interval_min_s`, so `n_max(max_run_s) = 1`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| L | float, `s` | 0 and up | calculated | Length of a window of play (a run) |
| interval_min_s | float, `s` | 600 to 7,200 | data file | Shortest interval |
| max_run_s | float, `s` | 60 and up | data file (Run Flow's longest possible run; provisional 900) | The longest a run can last |
| n_max | int, `count` | 1 and up | calculated | Most storms that can fall in the window |

**Output Range:** with a 15-minute run and a 50-minute minimum interval, 1. A
catalog-load validation warning names both values if `max_run_s ≥
interval_min_s` (two storms could fall in one run, and a ready stick home could
fall while the player is away).
**Boundaries:** Run Flow owns `max_run_s`; oxygen bounds it in practice (420 s
of oxygen plus canisters: Oxygen).
**Example:** `max_run_s` 900: floor(900 / 3,000) + 1 = 1.

### F4. On the way

The `storm_on_the_way` formula is defined as:

`on_the_way = (nextStormAtMs − playTimeMs) ≤ warning_lead_s × 1000`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| nextStormAtMs, playTimeMs | int, `ms` | 0 and up | calculated (saved) | The schedule and the clock |
| warning_lead_s | float, `s` | 60 to 1,800 | data file (`tuning.storms`) | Warning time (600 s) |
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
| interval_min_s, interval_max_s | float, `s` | as F1 | data file | Interval range |
| storm_rate | float | 0.08 to 6 | calculated | Storms per attempted run; Ore & Item Economy's F4 `storm_rate` |

**Output Range:** 1,200 / 3,600 = **0.33** storms per run with MVP values.
With a quarter of storms strong, the expected amber repair per run is small
(Building's F3 for an amber hall after a strong storm is about 3 ochre and 1
gild, 65 worth, 0.15 runs; × 0.25 × 0.33 ≈ 0.01 runs), well inside
Economy's `per_storm` band.
**Boundaries:** report only; no rule reads it.
**Example:** see Output Range.

## Edge Cases

**Systems-designer lens applied** to Sections C and D as written; every case
found is included.

**Timing**

- **If a storm falls due on the tick the player launches a run**: Session &
  Authority's rule applies (its Edge Cases): the launch request holds the
  clock; the storm resolves at the run's end with the forecast result.
- **If two storms fall due before an `AdvanceTo` call** (a run longer than
  `interval_min_s`, against F3's warning): both resolve in time order in one
  call, each drawing the next; the report lists both.
- **If the game is paused**: the clock stops; nothing comes due (R1).
- **If the game is closed**: the clock stops; on load the saved clock (or the
  later play-time note) continues it (ADR-0003, Decision 8).
- **If the game crashes at home after a storm resolved but before the save
  finished**: on restart the restored clock replays the same storm with the
  same result on the first tick (ADR-0003, Decision 6: a pure function of the
  saved state).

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
| Building (11) | Hard | `ApplyStorm`, `IsSheltered`, `IsHomeReady`, a model copy for `Preview` | Designed (revised with this doc: damage cap) |
| Stash (12) | Hard | `ClearStash` | Designed |
| Session & Authority (2) | Hard | Tick, pause, calls to `AdvanceTo` | Designed (Needs Revision) |
| Save & Load (7) | Hard | `clock` part, `stats` | Designed |
| Game Data & Tuning (1) | Hard | `storm` definitions, `tuning.storms` | Designed (Needs Revision) |
| Home Valley (5) | Soft | Storm horizon bearing | Designed |

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Status |
|---|---|---|---|
| Run Flow (22) | Hard | Forecast and preview at launch; storms resolved first at run end | Not written: provisional |
| Home HUD & Panels (15), Run HUD (24) | Hard | Forecast, preview, notices, statements | Not written: provisional |
| Visual Feedback & Lighting (25), Audio (26) | Hard | Forecast state and storm show | Not written: provisional |
| Ore & Item Economy (4) | Soft | `storm_rate` (F5) | Designed: its F4 names Storms as owner, matching |

Bidirectional check: Building names Storms as the caller of `ApplyStorm`,
`IsSheltered` and `IsHomeReady`, and asked (its Open Questions 4) for the
strength rule: answered by R3, with Building's F1 revised to cap damage at one
per storm. Stash names Storms as the only caller of `ClearStash`, matching.
Save & Load names Storms as owner of `clock` and of storms weathered, matching.
Session & Authority calls `AdvanceTo` at home ticks, at run end and when
resolving, matching R6. The systems index lists Building, Stash, Home Valley,
Save & Load and Run Flow; Session & Authority is missing (implicit for every
Simulation system).

## Tuning Knobs

### This system's tuning set: `tuning.storms`

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `interval_min_s` | float | 3,000 | 600 | 7,200 | 60 | s | next storm | Storms become upkeep; F3 warns | Storms rare; the home rarely tested | Concept: 50 to 70 minutes |
| `interval_max_s` | float | 4,200 | 600 | 10,800 | 60 | s | next storm | The schedule feels mechanical | Long quiet spells | Concept |
| `warning_lead_s` | float | 600 | 60 | 1,800 | 30 | s | live | No time to repair or move a stash | The warning loses urgency | Ten minutes: a repair, a stash move and a run decision |
| `storm_show_s` | float | 60 | 15 | 180 | 5 | s | live | The storm is a blink | It drags on | One minute of weather |
| ~~`aftermath_s`~~ | — | — | — | — | — | — | — | — | — | Moved (consistency fix 2026-11-28): the statement's timing is Home HUD & Panels' (`statement_min_s` 10, F6); not a Storms knob |
| `pacing_cycle_s` | float | 1,200 | 300 | 3,600 | 60 | s | live (report only) | F5 understates storms | F5 overstates | Estimate: a 15-minute run plus 5 at home |

**Constraints:** `interval_min_s ≤ interval_max_s`; `warning_lead_s <
interval_min_s`. **Interacts:** `interval_min_s` with Run Flow's `max_run_s`
(F3); storm strengths with Building's `storm_resist`, `storm_hp` and
`max_damage_per_storm` (Building, F1 and F2).

### Knobs on definitions (`storm.*`)

| Field | Values | Range | Rationale |
|---|---|---|---|
| `strength` | normal 1, strong 2 | 0 to 5 | Strong reaches amber (resist 1) |
| `weight` | normal 3, strong 1 | 0 to 100 | A quarter of storms strong |
| `pips` | 1, 2 | 1 to 5 | Shown on the forecast |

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
| On a run: on the way | Run HUD line "Storm at home in 10:00, Strong" | The same cue, quieter |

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
- **Run HUD:** countdown and pips; the on-the-way notice.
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
criteria 8 to 13, 16 and 17 cross into dependencies.

1. **GIVEN** a new game, **THEN** the next storm is `storm.normal`, due 50 to
   70 minutes of play from 0. *(Logic)*
2. **GIVEN** a saved schedule and generator, **WHEN** the save is loaded twice
   and played to the next three storms, **THEN** both runs give identical
   times and strengths. *(Logic)*
3. **GIVEN** u = 0.25 and a storm due at 3,600,000 ms, **THEN** the next is due
   at 6,900,000 ms; with `interval_min_s` = `interval_max_s` = 3,000, every
   interval is 3,000,000 ms. *(Logic)*
4. **GIVEN** 10,000 draws after the first, **THEN** the share of strong storms
   is 0.25 ± 0.01 and every interval lies in [3,000, 4,200] s. *(Logic)*
5. **GIVEN** the game paused for 10 real minutes, **THEN** `playTimeMs` has not
   changed and no storm resolved. *(Integration with Session & Authority)*
6. **GIVEN** the next storm 601 s away, **THEN** the forecast is Clear; at
   600 s, On the way, and the cue plays once. *(Logic)*
7. **GIVEN** a home where a storm would fell 2 walls and empty one stash,
   **THEN** the preview reads "2 walls will fall · 1 stash will be emptied
   (worth …)"; after repairing and roofing the stash, "Nothing will be lost".
   *(Integration with Building and Stash)*
8. **GIVEN** a preview, **WHEN** the storm resolves with no home change in
   between, **THEN** the report lists exactly the pieces and stashes the
   preview listed. *(Integration with Building and Stash)*
9. **GIVEN** the reference shelter sound and a strong storm, **WHEN**
   `AdvanceTo` resolves it, **THEN** each shell piece is at condition 1 and none
   fell (damage cap). *(Integration with Building)*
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
    and "While you were away: …" shows on arrival. *(Integration with Run Flow
    and Session & Authority)*
14. **GIVEN** each storm resolved, **THEN** `stats.stormsWeathered` rises by 1.
    *(Logic)*
15. **GIVEN** `max_run_s` 900 and `interval_min_s` 3,000, **THEN** F3 reports 1
    and no warning; with `max_run_s` 3,200, a warning. *(Logic)*
16. **GIVEN** a home ready (every piece sound, every non-empty stash
    sheltered), **WHEN** a run is launched and a storm passes during it,
    **THEN** on return nothing has fallen and no stash was emptied.
    *(Integration with Building, Stash and Run Flow)*
17. **GIVEN** the game killed during a run in which a storm fell due, **WHEN**
    restarted, **THEN** the storm applied matches the one forecast at launch.
    *(Integration with Save & Load)*
18. **GIVEN** two storms due before one `AdvanceTo`, **THEN** both resolve in
    time order and the report lists two entries. *(Logic)*
19. **GIVEN** a test catalog with every storm weight 0, **THEN** validation
    fails. *(Logic)*
20. **GIVEN** `warning_lead_s` ≥ `interval_min_s` in a test catalog, **THEN**
    validation fails the constraint. *(Logic)*
21. **GIVEN** a storm at home, **THEN** the weather plays for 60 s, the player
    can move and repair throughout, and the statement shows after. *(Visual)*
22. **GIVEN** the forecast On the way, **THEN** the icon is magenta with the
    triangle and pips, and no other home element uses magenta. *(UI)*
23. **GIVEN** a 2,000-piece home, **WHEN** the preview is recomputed after a
    home change, **THEN** it takes under 5 ms on the main thread in a built
    player. *(Logic, performance)*
24. **GIVEN** the storm weather at home on the target PC, **THEN** the frame
    rate stays at 60 fps or the reduced effect is used. *(Performance, playtest)*

## Open Questions

| # | Question | Owner | Target |
|---|---|---|---|
| 1 | Run Flow must keep the longest possible run below `interval_min_s` (F3) and show the forecast and preview on the launch prompt (R4, R5). | Run Flow (22) | Run Flow design doc |
| 2 | The generator algorithm and how it is seeded at a new game (any source is fine; only its saved state matters) belong in the first Storms story or an ADR-0003 note. **Partly answered 2026-11-29: the seed source is `profileSeed` (Save & Load R2); the algorithm stays with the first Storms story.** | lead-programmer | Done |
| 3 | Should strong storms be rarer in the first hours (a weight that grows with storms weathered)? Out of the MVP; check at the first playtest. | Designer | First playable |
| 4 | Does the storm horizon (Home Valley) vary per storm or stay fixed? Presentation only. | art-director, Home Valley | `/asset-spec` |
| 5 | `pacing_cycle_s` (1,200 s) is an estimate; Economy's `storm_rate` should be re-measured at the first Milestone B playtest. | economy-designer | First Milestone B playtest |
| 6 | An option to reduce weather effects for comfort or performance, which never hides the forecast. **Answered 2026-11-29 by Accessibility & Options R1 (Seeing: reduced weather) and Visual Feedback & Lighting; it never hides the forecast (A&O R10).** | Accessibility & Options | Done |
| 7 | Co-op: whether a host can pause (ADR-0003, Decision 4: for the co-op ADR). | network-programmer | Before Tier 2a |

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
