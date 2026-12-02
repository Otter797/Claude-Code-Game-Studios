# First-Run Guidance

> **Status**: In Design
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (UX conflict fix, decided by the designer: on a run the tip card sits above the oxygen ring (HUD spec Z8), at home above the hint strip); 2026-11-30 (cross-GDD review C1: "build" apply values now `restart`, column headed Apply); 2026-11-29 (later-tier additions requested by Ship & Destination Map, Melee Combat & Bosses)
> **Last Verified**: 2026-11-29
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-29 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: the stake is told before the first launch, never hidden (T4, T5). Pillar 3 by the death tip, which says plainly what was lost and what was kept (T11). The concept's onboarding curve is the goal chain (R2). No anti-pillar touched: nothing pauses, blocks, rewards or forces a step (R8).

## Summary

First-Run Guidance teaches a new player Star Haul by playing it: one **Next**
line under the forecast that names the next step of the concept's onboarding
curve (gather, workbench, tools, shelter, stash, launch, get back), and short
one-time **tips** at the moment each idea first matters (the storm clock, the
roof rule, the stake, oxygen, health, a full pack, storm damage, death). It
reads game state and never changes it: no scripted tutorial, no pause, no
locked controls. The steps are worked out from the save; only which tips were
seen is stored, in the settings file.

> **Quick reference** — Layer: `Presentation` · Priority: `Vertical Slice` · Key deps: `Home HUD & Panels, Run HUD, Building, Crafting, Run Flow, Storms, Oxygen`

## Overview

First-Run Guidance is how a new player learns Star Haul without a tutorial
level. It has two parts. The **goal chain** (R2) puts one **Next** line under
the home forecast naming the next step of the concept's onboarding curve
(game concept, *Onboarding curve*): gather rocks and sticks, build a
workbench, craft a hammer and a basic drill, build a shelter, build a stash
under the roof, launch from the ship, and get back to it with ore. The
**tips** (R4) are short one-time cards that explain an idea at the moment it
first matters: the storm clock, the roof rule, the stake before the first
launch, the oxygen and health rings, a full pack, storm damage, death.

The system owns the steps and their order, how each is detected, the tips'
triggers and words, their pacing, and where "tips seen" is stored. It owns
no rules and changes no state: every step is worked out from what the save
already holds (the home's pieces, the tools carried and stashed, the run
statistics), so the chain cannot fall out of step with the game, and a New
game restarts it by itself. Only which tips were seen is stored, in the
player's settings file (Menus & Settings R7), never in the game save
(ADR-0002), so this system adds no save schema change.

The Next line and the tip card are drawn by Home HUD & Panels and Run HUD at
places they keep for it ("Places to anchor tips", their Dependencies). Key
names come from Input's hint strip (its UI Requirements 1), so a rebound key
shows in every step and tip.

## Player Fantasy

**Nobody told me how; I just knew what to do next.** The player arrives in
the valley with a storm clock counting down and one line under it: "Next:
gather rocks and sticks". They pick up a few, the line ticks over to "Build a
workbench (B)", and from there the game teaches itself. The first time they
open the launch prompt a card says what the stake is. The first time the
inner ring dips, a card says it will not come back on this run. They never
sit through a lesson, and they can ignore every word.

*Pillar 2*: "Danger is always readable and can be scouted before it is
lethal." The rules that can cost the player (the storm, the stake, oxygen,
health) are each told plainly before or at the first moment they bite.
*Pillar 3*: death "stings, never ends the save". The first death's tip says
what was lost and what was kept, and points at the way back.
*Game concept, Onboarding curve*: the goal chain is that curve, step by step.

Specialist lens (creative direction, in-session; framing **Direct**). Three
framings were weighed:

1. **"I just knew what to do next"** (chosen). Asks: one next step at a
   time, read from the game itself; tips at the moment, never ahead of it;
   nothing that stops play.
2. **"A guided first day"**: a scripted tutorial with locked steps and a
   narrator. Rejected: it fights the sandbox home (the player may build in
   any order) and the anti-pillar of hand-holding; a scripted sequence also
   breaks the first time a player does step 4 before step 2.
3. **"Learn by dying"**: no guidance at all. Rejected: the stake and the
   storm cost real progress, and Pillar 2 asks that they be readable before
   they bite.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
Meta; the system is tutorial plumbing with a player-facing surface, so the
union of two rows: *Foundation/Infrastructure* (systems-designer primary;
gameplay-programmer, engine-programmer) and *UI systems* (game-designer
primary; ux-designer, ui-programmer, art-director, technical-artist).

- **game-designer.** Teach the loop the concept already describes, in its
  order, and let the player leave it any time. Warns: a guidance step that
  rewards (free materials, a skipped cost) teaches the wrong game.
- **systems-designer.** Steps worked out from state, not stored progress:
  a stored "step 3 done" can disagree with a home that lost its workbench to
  a storm. Check that a guided first day fits before the first storm with the
  first run included (F4, F5).
- **ux-designer.** One instruction at a time; plain verbs; the key in
  brackets by its current binding; never two tips at once; nothing during
  danger; a way to read past tips again and to turn guidance off.
- **ui-programmer.** Reuse the HUDs' anchors and Input's key names; the
  chain is a pure function of published state, so it is cheap to evaluate on
  change, not per frame.
- **gameplay-programmer / engine-programmer.** No new save part; seen tips in
  the settings file; evaluation in the Presentation layer from read-only
  state (ADR-0001).
- **art-director.** Same slate card and typeface as notice cards, no
  arrows, waypoints or glowing paths (the art bible's HUD keeps the world
  clear); a step done strikes through, then the next slides in.
- **technical-artist.** No world markers to render; the one world cue is
  the existing in-reach highlight (Player Controller, OQ16 pattern).

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) a scripted tutorial or a goal line with contextual tips: **a
goal line and one-time tips**, nothing locked (chosen; *major*); (b) where
"tips seen" lives: in the game save (a schema change) or in the settings
file: **the settings file**, with steps worked out from the save (chosen; no
schema change); (c) world markers to the next target (arrows, a path) or
none: **none**; the nudge (R3) pulses the Next line and lets the hint strip
show the key (chosen).

**R1. Who is guided.** Guidance is on for a profile until its **first
extraction** (`stats.extractions ≥ 1`, Save & Load R2). From then on the Next
line never shows again for that profile; tips not yet seen still show when
their moment comes (R4), until every tip is seen. The player can turn
guidance off at any time (Comfort: "Show guidance", R7), which hides both
the Next line and new tips. A New game starts a profile with no extractions,
so the chain shows again; tips already seen on this installation stay seen
unless the player chooses "Show tips again" (R7).

**R2. The goal chain.** The Next line shows the **first step not done**
(F1), in this order. "Owned" means in the pack, carried as a tool, or in any
stash (Pack, Tools & Gear, Stash). Each step's "done" is read from published
state every time that state changes; nothing is stored.

| # | Next line (key from Input) | Done when |
|---|---|---|
| G1 | "Gather rocks and sticks [Interact]" | The home has any piece, or the player owns at least a workbench's cost (4 rock, 6 stick, Building) |
| G2 | "Build a workbench [Build Mode]" | The home has a `piece.workbench.stick` (Building) |
| G3 | "Craft a hammer and a basic drill at the workbench" | The player owns `tool.hammer` and any drill (Crafting R1, Tools & Gear) |
| G4 | "Build a shelter: a floor, walls and a roof [Build Mode]" | At least one cell is sheltered (Building's `IsSheltered`) |
| G5 | "Build a stash under your roof" | A `piece.stash.stick` stands in a sheltered cell |
| G6 | "Launch from the ship" | `stats.runs_started ≥ 1` |
| G7 | On a run: "Fill your pack, then get back to the ship". At home: "Launch again: bring ore back to the ship" | `stats.extractions ≥ 1` (R1: guidance complete) |

A step already done never shows, so a player who builds the shelter first
skips G4 when they get there. A step can come back: a drill lost on a
death shows G3 again ("Craft a basic drill" when only the drill is
missing), and a storm that fells the only roof shows G4 again. Steps never
block: every action works whatever the Next line says.

**R3. The nudge.** If the current step shows for `nudge_s` (120 s of play at
home, Walking or Build) with no progress towards it (F2), the Next line
pulses once and the hint strip comes back (Home HUD & Panels F4 news) so the
step's key is on screen. A nudge happens at most once per step showing. It
never adds markers to the world.

**R4. Tips.** Each tip is a short card shown once per installation when its
trigger first fires and pacing allows (F3). Words are the defaults; keys are
the player's current bindings.

| Id | Trigger | Words |
|---|---|---|
| T1 `tip.forecast` | At home, `first_tip_delay_s` (10 s) after a new profile's first arrival | "This is the storm clock. When it reaches zero a storm hits your home. Anything not under a roof gets damaged." |
| T2 `tip.build` | G2 or G4 shows and the player owns that step's cost | "Press [Build Mode] to build. [Place] puts a piece down; hold [Remove Piece] to take one back." |
| T3 `tip.roof` | The first wall or roof is placed | "A cell with a roof overhead is sheltered. Storms damage only what is exposed." |
| T4 `tip.stake` | The launch prompt opens for the first time | "Everything you carry is at risk on a run. Only what you bring back to the ship counts." |
| T5 `tip.unbanked` | The first run starts (Session & Authority, UI Requirements 8) | "An unfinished run is an unbanked run: quitting or a crash during a run loses what you carry." |
| T6 `tip.oxygen` | `first_tip_delay_s` into the first run | "The outer ring is oxygen. It runs down out here. Get back to the ship before it is empty." |
| T7 `tip.health` | The first Damaged event on a run (Health & Damage) | "The inner ring is health. It does not come back during a run." |
| T8 `tip.pack_full` | The pack is full on a run for the first time (Run HUD 16 / 16) | "Your pack is full. Head back to the ship to bank it." |
| T9 `tip.den` | The first stir step heard (Perception) while nothing is chasing | "That sound was a den stirring. Noise wakes it: drilling is loud. Back off or keep it short." |
| T10 `tip.repair` | The first storm at home that damages a piece | With a hammer owned: "Equip the hammer and use it to repair everything at once." Without: "Craft a hammer at the workbench to repair the damage." |
| T11 `tip.death` | Home shown again after the first death | "You lost what you carried. Your stash and your home are safe. Craft a drill and go again." |
| T12 `tip.sprint` | Sprint held for the first time without moving forward (Player Controller, OQ16) | "Sprint works forward only." |
| T13 `tip.canister` | A canister is owned for the first time | "Oxygen canisters refill your tank on a run. You can carry two." |

**R5. Where they show.** The **Next line** sits under the forecast block at
home (Home HUD & Panels R3's anchor) and under the forecast on the first run
(Run HUD R1), in the same text size as the preview line, prefixed "Next:".
The **tip card** is a slate card at the lower left: at home above the hint
strip; on a run above the oxygen ring, which holds the lower left there
(`design/ux/hud.md` Z8; the run hint strip is bottom centre, Run HUD R1), shown for `tip_s` (F3); it is separate from the notice line, so a storm
notice never waits behind a tip. While a panel is open the card waits; in
Build it shows.

**R6. Danger first.** On a run no tip shows while a rank-1 notice is showing
(Run HUD R4: a hunter rising, a storm on the way), while any creature is
Noticing or Chasing the player (Creature AI), or while oxygen is Low (Oxygen)
unless the tip is T6 itself. A waiting tip is dropped, not queued, if its
moment has passed (F3: its trigger no longer holds, or `tip_wait_max_s`
elapsed).

**R7. Settings it adds.** On Menus & Settings' Comfort page (Vertical Slice):
**Show guidance** (on by default) and **Show tips again** (clears the seen
list, with a confirmation). The pause menu gets a **Tips** page listing every
tip already seen, in the order seen, so a player can reread one. Stored in
the settings file as `guidance.enabled` and `guidance.seen` (tip ids), per
installation (Menus & Settings R7: unknown ids from a newer version are kept
and ignored).

**R8. What guidance never does.** It never pauses, never locks or disables
an action, never moves the player or the camera, never gives or takes an
item, never changes a cost or a timer, never marks the world with arrows or
paths, and never shows during the death drain or a waited write. A player
who never reads a word plays the same game.

**R9. Words.** All step and tip text is display text (Game Data & Tuning's
text keys, localisable), short (at most `tip_words_max`, 30 words), in plain
verbs, with keys in brackets by their current binding (Input R6). Colour is
never the only carrier of meaning.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Two later tips.**

  | Tip | Trigger | Text |
  |---|---|---|
  | T14 `tip.new_ring` (Alpha) | The ship's first upgrade is fitted | "New destinations are in range. Choose one from the launch prompt." |
  | T15 `tip.weapon` (Tier 3) | A weapon is equipped for the first time | "Hold Use Tool for a heavy hit. Right mouse blocks; Space dodges, but it costs air." |

  Both follow R6's gate and are listed on the Tips page.

### States and Transitions

| State | Means | Shows |
|---|---|---|
| **Guiding** | Guidance on, no extraction yet | Next line (first step not done) and tips |
| **Tips only** | Guidance on, at least one extraction, some tips unseen | Tips when triggered |
| **Done** | Guidance on, extraction made, every tip seen | Nothing |
| **Off** | Show guidance off | Nothing (seen list kept) |

| From | To | Trigger |
|---|---|---|
| Guiding | Tips only | First extraction |
| Tips only | Done | Last unseen tip shown |
| Any | Off | Show guidance turned off |
| Off | Guiding / Tips only / Done | Show guidance turned on (the state is worked out again) |
| Tips only, Done | Guiding | New game (a profile with no extraction) |
| Done | Tips only | Show tips again |

Per tip: **Unseen → Waiting** (trigger fired, pacing holds it) **→ Showing**
(`tip_s`) **→ Seen**; or **Waiting → Unseen** if its moment passes (R6). A
tip becomes Seen only once it has actually been shown.

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Home HUD & Panels (15) | Out | Next line and tip card at its anchors; nudge asks the hint strip to come back | Home HUD & Panels draws; this system supplies text |
| Run HUD (24) | Both | In: notice ranks, pack full. Out: Next line and tip card on runs | Run HUD |
| Building (11) | In | Pieces in the home, `IsSheltered`, piece placed events, storm damage | Building |
| Crafting (10), Tools & Gear (9), Pack (8), Stash (12) | In | Tools and items owned | Their owners |
| Gathering (4) | In | Accepted gathers (nudge progress) | Gathering |
| Storms (14) | In | Forecast anchor; storm resolved with damage | Storms |
| Run Flow (22), Save & Load (7) | In | Launch prompt opened, run started, first death and extraction; `stats` | Run Flow (stats), Save & Load (part) |
| Oxygen (19), Health & Damage (17), Perception (18), Creature AI (20), Hunter Escalation (23) | In | Low oxygen, Damaged, stir steps, Noticing or Chasing, rises | Their owners |
| Player Controller (6) | In | Sprint without forward input | Player Controller |
| Input (3) | In | Key names by binding and layout | Input |
| Menus & Settings (27) | Both | Settings file keys; Comfort page items; pause-menu Tips page | Menus & Settings stores and draws |
| Session & Authority (2) | In | Contexts (Menu, Frozen), waited writes; the unbanked-run tip it asked for | Session & Authority |
| Game Data & Tuning (1) | In | `tuning.guidance`, display text | Game Data & Tuning |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable run at its minimum, maximum and 0. F1 to F4 are
presentation rules with no feedback into play; F5 and F6 are design checks
that tie the guided first day to Storms' and Run Flow's clocks, run by CI on
catalog load.

### F1. The current step

The guidance_step formula is defined as:

`step = the first g in (G1, …, G7) with done(g) = false`; no step when `extractions ≥ 1` or guidance is off

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| done(g) | bool | true / false | calculated from published state (R2's table) | Whether step g is met now |
| extractions | int, `count` | 0 and up | Save & Load `stats` (Run Flow) | Extractions on this profile |
| step | id or none | G1 to G7, none | calculated | The step the Next line names |

**Output Range:** one of seven steps, or none. Re-evaluated only when an
input changes (a piece placed or removed, a tool or item owned, a storm
resolved, a run started or ended), never per frame.
**Example:** a player who gathered 10 rock and 12 stick and built a shelter
first: G1 done (owns a workbench's cost), G2 not done → "Build a workbench".

### F2. The nudge

The guidance_nudge formula is defined as:

`nudge = (t_np ≥ nudge_s) ∧ ¬nudged(step)`; `t_np` resets to 0 on any progress event for the step or when the step changes

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| t_np | float, `s` | 0 to unbounded | calculated (play time at home in Walking or Build) | Time since progress towards the current step |
| nudge_s | float, `s` | 30 to 600 | data file | Time before a nudge (120) |
| nudged(step) | bool | true / false | calculated | A nudge already happened while this step showed |
| nudge | bool | true / false | calculated | Pulse the Next line and bring the hint strip back |

Progress events: G1 an accepted gather; G2, G4 and G5 entering Build or a
piece placed; G3 the workbench panel opened or a craft; G6 the launch prompt
opened. Time in panels, Menu or Frozen does not count.
**Output Range:** at most one nudge per step showing; with `nudge_s` at its
minimum, a nudge after 30 s; at its maximum, effectively none.
**Example:** "Build a workbench" shows at 4:00; the player wanders without
entering Build; at 6:00 the line pulses and the hint strip shows [B].

### F3. How long a tip stays

The tip_time formula is defined as:

`tip_s = clamp(tip_base_s + w × tip_per_word_s, tip_min_s, tip_max_s)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| w | int, `count` | 1 to `tip_words_max` (30) | calculated (the tip's words in the current language) | Words in the tip |
| tip_base_s | float, `s` | 0 to 5 | data file | Time to notice the card (2) |
| tip_per_word_s | float, `s` | 0.15 to 0.6 | data file | Reading time per word (0.3, about 200 words a minute) |
| tip_min_s, tip_max_s | float, `s` | 3 to 8; 8 to 20 | data file | Bounds (5, 12) |
| tip_s | float, `s` | `tip_min_s` to `tip_max_s` | calculated | Time the card shows |

**Output Range:** 5 to 11 s with `tip_words_max` 30 (12 s is reached only
if that limit is raised). T12 (4 words): 2 + 1.2 = 3.2 → 5 s. T1 (21 words):
2 + 6.3 = 8.3 s. 30 words: 11 s.
**Example:** T4 (18 words): 2 + 5.4 = 7.4 s.

### F4. When a tip may show

The tip_gate formula is defined as:

`show(t) = trig(t) ∧ ¬seen(t) ∧ enabled ∧ ¬danger ∧ ctx ∉ {Menu, Frozen, Panel} ∧ (now − last_tip_end ≥ tip_gap_s)`, except that T4 may show in the launch prompt's Panel; a waiting tip is dropped when `¬trig(t)` or it has waited `tip_wait_max_s`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| trig(t) | bool | true / false | calculated (R4's trigger still holds) | The tip's moment |
| seen(t) | bool | true / false | settings file `guidance.seen` | Already shown on this installation |
| danger | bool | true / false | calculated (R6: rank-1 notice, Noticing or Chasing, oxygen Low except for T6) | Danger on screen |
| ctx | enum | Input's contexts | Input, Session & Authority | Current context |
| tip_gap_s | float, `s` | 5 to 120 | data file | Quiet time between tips (20) |
| tip_wait_max_s | float, `s` | 5 to 120 | data file | Longest a tip may wait (30) |
| tip_queue_max | int, `count` | 1 to 4 | data file | Tips waiting at once (2); a third drops the oldest waiting |

**Output Range:** at most one card at a time, at least 20 s apart. A trigger
that keeps firing (pack full) still shows its tip once.
**Example:** the player places their first wall (T3 fires) 8 s after T2
ended: T3 waits 12 s and shows 20 s after T2 ended. Had they opened the
workbench panel and stayed in it past 30 s, T3 would be dropped and would
show at the next wall or roof placed (any placement of those counts as T3's
trigger until T3 is seen).

### F5. Room before the first storm (design check)

The first_storm_room formula is defined as:

`room = interval_min_s − (t_launch_target_s + max_run_s)`; CI requires `room ≥ 0`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| interval_min_s | float, `s` | Storms' range | Storms (3000) | Shortest time to the next storm, the first included |
| t_launch_target_s | float, `s` | 300 to 2400 | data file (this system) | Play time by which a new player following the chain should first launch (1200) |
| max_run_s | float, `s` | Run Flow's range | Run Flow (900, provisional) | Longest run |
| room | float, `s` | any | calculated | Play time left after the first run before the first storm can come |

**Output Range:** 3000 − (1200 + 900) = **900 s**. A player who launches by
20 minutes is home again before the first storm can come, with at least 15
minutes of forecast to see it coming. A negative room means the chain's pace
puts the first storm inside the first run, and the catalog is refused.
**Example:** raising `max_run_s` to 1500 leaves 300 s: still passes.

### F6. The guided first day (design check)

The first_day_time formula is defined as:

`T_day = k_new × (T_gather(need) + n_place × t_place + n_craft × t_craft + t_ship)`; CI requires `T_day ≤ t_launch_target_s`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| need | int per material | rock 28, stick 55 | calculated (workbench 4, 6; hammer 2, 4; basic drill 4, 4; reference shelter 14, 33; stash 4, 8: Building, Crafting) | Materials for G1 to G5 |
| T_gather(need) | float, `s` | 0 to 7000 | Home Valley's `rebuild_gather_time` with this need | Time to gather it |
| n_place | int, `count` | 8 | calculated (6 shelter pieces, workbench, stash) | Pieces placed |
| t_place | float, `s` | 2 to 30 | data file (provisional 8) | Time to place one piece, a practised player |
| n_craft | int, `count` | 2 | calculated | Crafts (hammer, drill) |
| t_craft | float, `s` | 1 to 20 | data file (provisional 3) | Time per craft at the panel |
| t_ship | float, `s` | 5 to 120 | measured from the layout (provisional 20) | Walk to the ship and open the prompt |
| k_new | float, `multiplier` | 1 to 8 | data file (provisional 4; set by playtest) | How much slower a first-time player is than a practised one |
| T_day | float, `s` | 0 and up | calculated | Expected first launch time for a new player |

**Output Range:** with Home Valley's example values (yield 3, `t_pick` 1.0,
`d_hop` 8 m, `d_home` 30 m, walk 3.8 m/s): pickups ⌈28/3⌉ + ⌈55/3⌉ = 10 + 19
= 29 × 3.1 s = 89.9 s, plus 15.8 s walking home = 105.7 s. Practised total
105.7 + 64 + 6 + 20 = 195.7 s; × 4 = **782.8 s** (about 13 minutes), under
1200. The check fails above `k_new` 6.1; the first playtest measures the real
`k_new` and the time each step takes.
**Example:** see Output Range.

## Edge Cases

- **If the player does steps out of order** (shelter first, a drill from a
  later save): every step already met is skipped (F1); the Next line only
  ever names what is still missing.
- **If a storm destroys the workbench or the only roof before the first
  extraction**: G2 or G4 shows again; T10 explains repair. Nothing is lost
  from guidance, because nothing was stored.
- **If the first run ends in death**: T11 shows at home; the chain shows G3
  if the drill was lost ("Craft a basic drill"), else G7's home words.
- **If the player quits during the first run**: the abandoned-run statement
  (Session & Authority) shows first; T5 has already been seen; T11 does not
  fire (an abandoned run is not counted as a death for T11; it is a different
  statement).
- **If T4 fires while the launch prompt is open**: T4 is the one tip allowed
  over a Panel, because the prompt is where the stake is decided; it shows
  beside the prompt, never over its buttons, and the prompt is never delayed.
  If pacing (F4) holds it until the prompt closes, it is dropped and waits for
  the next prompt.
- **If danger lasts longer than `tip_wait_max_s`**: the waiting tip is
  dropped and stays unseen; it shows the next time its trigger fires (T7 at
  the next hit, T8 at the next full pack).
- **If a dropped tip's trigger was a "first"** (first wall, first prompt,
  first hit): the trigger counts every time the event happens until the tip
  is seen, so the tip shows at the next one.
- **If a trigger never fires again** (T1's first arrival; T5's first run):
  T1 waits for quiet and is never dropped by danger at home (there is none);
  T5 shows in the run's first quiet moment within `tip_wait_max_s`, else at
  the next run start.
- **If the settings file is missing or reset**: every tip is unseen again;
  the Next line is unaffected (it reads the save).
- **If an old save with extractions is loaded on a new installation**: no
  Next line (R1); tips show as their moments come.
- **If guidance is turned off mid-tip**: the card fades at once; it counts as
  seen only if it was already showing.
- **If a binding is unbound or changed while a step shows**: the bracketed
  key updates at once (Input's hint strip); an unbound action shows "[not
  bound]".
- **If the language changes** (Accessibility & Options, Alpha): words and
  F3's word count follow the new language at the next show.
- **Co-op** (later milestone): guidance is per client and local; each
  player's tips and Next line read that player's own carried items and the
  shared home.

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Home HUD & Panels (15) | Hard | Anchors for the Next line and the tip card; hint strip news | Designed |
| Run HUD (24) | Hard | Anchors on runs; notice ranks; pack full | Designed |
| Building (11) | Hard | Pieces, `IsSheltered`, placement and storm damage events | Designed |
| Crafting (10), Tools & Gear (9), Pack (8), Stash (12) | Hard | Owned tools and items | Designed |
| Run Flow (22) | Hard | Launch prompt, run start, death, extraction, `stats` | Designed |
| Storms (14) | Hard | Forecast; storm damage; `interval_min_s` (F5) | Designed |
| Oxygen (19) | Soft | Low state; canisters | Designed |
| Gathering (4) | Soft | Accepted gathers | Designed |
| Mining (21) | Soft | Nothing new; mining is learned from the seam prompt (its R1) | Designed |
| Health & Damage (17), Perception (18), Creature AI (20), Hunter Escalation (23) | Soft | Damaged, stir steps, Noticing or Chasing, rises | Designed |
| Input (3) | Hard | Key names | In Review |
| Menus & Settings (27) | Hard | Settings file keys, Comfort page, Tips page | Designed |
| Session & Authority (2) | Soft | Contexts, waited writes | In Review |
| Home Valley (5) | Soft | `rebuild_gather_time` for F6 | Designed |
| Player Controller (6) | Soft | Sprint without forward input (T12) | Needs Revision |

The systems index lists Gathering, Building, Storms, Run Flow, Mining, Run HUD
and Oxygen; the rest are named here (Open Questions, 3).

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs |
|---|---|---|
| Accessibility & Options (29) | Soft | Captions and language reach the tips' words |
| Session & Authority (2) | Soft | Its UI Requirements 8 (the unbanked-run tip) is T5 |
| Player Controller (6) | Soft | Its OQ16 one-time sprint hint is T12 |

## Tuning Knobs

### This system's tuning set: `tuning.guidance`

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `nudge_s` | float | 120 | 30 | 600 | 10 | s | live | Nags players who are exploring | Lost players stay lost | F2 |
| `first_tip_delay_s` | float | 10 | 0 | 60 | 1 | s | live | T1 lands before the player has looked around | The forecast goes unexplained | R4 T1, T6 |
| `tip_base_s` | float | 2 | 0 | 5 | 0.5 | s | live | Short tips vanish | Cards linger | F3 |
| `tip_per_word_s` | float | 0.3 | 0.15 | 0.6 | 0.05 | s | live | Slow readers miss tips | Cards linger | F3 |
| `tip_min_s` / `tip_max_s` | float | 5 / 12 | 3 / 8 | 8 / 20 | 1 | s | live | — | — | F3 bounds |
| `tip_gap_s` | float | 20 | 5 | 120 | 5 | s | live | Tips pile up | Tips miss their moment | F4 |
| `tip_wait_max_s` | float | 30 | 5 | 120 | 5 | s | live | Tips dropped too often | Tips show after the moment | F4 |
| `tip_queue_max` | int | 2 | 1 | 4 | 1 | count | live | Tips lost | Stale tips | F4 |
| `tip_words_max` | int | 30 | 15 | 50 | 1 | count | restart | Tips too terse | Tips become paragraphs | R9 (validation) |
| `t_launch_target_s` | float | 1200 | 300 | 2400 | 60 | s | restart | F6 fails | F5 fails | F5, F6 |
| `t_place` / `t_craft` / `t_ship` | float | 8 / 3 / 20 | 2 / 1 / 5 | 30 / 20 / 120 | 1 | s | restart | — | — | F6 (design check only) |
| `k_new` | float | 4 | 1 | 8 | 0.5 | multiplier | restart | Over-optimistic check | Check always fails | F6; set by the first playtest |

Knobs owned elsewhere: `interval_min_s` (Storms), `max_run_s` (Run Flow),
`hint_fade_s` (Home HUD & Panels; this system only asks the strip back),
the gather inputs of F6 (Home Valley, Gathering, Player Controller).

## Visual/Audio Requirements

| Event | Visual | Audio |
|---|---|---|
| Next line appears | "Next:" in cream, the step in the preview line's grey, under the forecast | None |
| Step done | The line strikes through for 0.6 s, fades, the next step slides in from the left | A soft tick (UI bus) |
| Chain complete (first extraction) | The Next line fades with no replacement | None (the extraction is its own moment) |
| Nudge | One pulse of the Next line's brightness (no colour change), hint strip back | None |
| Tip card | Slate card, lower left (home: above the hint strip; run: above the oxygen ring), slides up 0.25 s; key names in the hint strip's key style | A soft two-note chime, quieter than any warning (UI bus, ducked by Warnings: Audio R1) |
| Tip leaves | Slides down 0.25 s | None |

Art bible: the slate panel and typeface of Section 7, no arrows, waypoints or
glow paths. With Reduce motion on, slides become fades.

## Game Feel

- **It should feel like the game is talking quietly, not teaching.** One
  line, plain verbs, no exclamation marks, no praise ("Well done!").
- **The step ticking over is the only reward**, and it is small: the real
  rewards are the shelter standing and the pack glowing.
- **Never in the way.** The card sits low left, away from the crosshair and
  the forecast; a player head-down at a seam keeps their eyes on the seam.
- **Playtest questions:** do new players launch within 20 minutes? Which
  step do they stall on (F2's nudges per step)? Do they read T4 before the
  first launch, and can they say afterwards what a death costs?

## UI Requirements

1. **Next line** under the forecast block at home and on the first run (Home
   HUD & Panels R3, Run HUD R1): one line, "Next:" plus the step with its key.
2. **Tip card** at the lower left (home: above the hint strip; run: above
   the oxygen ring, `design/ux/hud.md` Z8): slate frame, up to
   30 words, keys in brackets in the hint strip's key style, no buttons (it
   leaves on its own).
3. **Comfort page items** (Menus & Settings R3): Show guidance (toggle) and
   Show tips again (button with a confirmation: "Every tip will show again
   when its moment comes.").
4. **Tips page** in the pause menu: the seen tips in order, each with its
   words; read-only.
5. Every element is UI-scaled (Home HUD & Panels F1) and readable at the
   minimum text size.

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Onboarding curve | [game-concept.md](game-concept.md) | Flow State Design | Overview, R2 |
| Anchors, hint strip news, notice cards | [home-hud-and-panels.md](home-hud-and-panels.md) | R3, R7, F1, F4 | R3, R5 |
| Notice ranks, pack box | [run-hud.md](run-hud.md) | R1, R4 | R5, R6 |
| Pieces, costs, `IsSheltered`, reference shelter | [building.md](building.md) | Piece table, R12, F6 | R2, F6 |
| Hammer and drill recipes | [crafting.md](crafting.md) | R1 | R2, F6 |
| Launch prompt, `stats`, death, extraction | [run-flow.md](run-flow.md) | R2, R7, R9 | R1, R2, R4 |
| `stats` part | [save-and-load.md](save-and-load.md) | R2 | R1 |
| `interval_min_s`, first storm normal | [storms.md](storms.md) | R2, R3, F1 | F5 |
| `max_run_s` | [run-flow.md](run-flow.md) | R13 | F5 |
| `rebuild_gather_time` | [home-valley.md](home-valley.md) | F3 | F6 |
| Unbanked-run tip | [session-and-authority.md](session-and-authority.md) | Player Fantasy, UI Requirements 8 | T5 |
| Sprint hint | [player-controller.md](player-controller.md) | Open Questions 16 | T12 |
| Key names | [input.md](input.md) | R6, UI Requirements 1 | R9 |
| Settings file, Comfort page | [menus-and-settings.md](menus-and-settings.md) | R3, R7 | R7 |
| Danger states | [oxygen.md](oxygen.md), [creature-ai.md](creature-ai.md), [perception.md](perception.md) | Low; Noticing, Chasing; stir steps | R6, T9 |
| Look | [art bible](../art/art-bible.md) | Section 7 | Visual/Audio |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`).

1. **GIVEN** a new profile at home, **THEN** the Next line reads "Gather
   rocks and sticks [E]" (default binding). *(UI)*
2. **GIVEN** the player owns 4 rock and 6 stick and no piece, **THEN** the
   Next line reads "Build a workbench [B]". *(Logic)*
3. **GIVEN** a home with a sheltered cell but no workbench, **THEN** the step
   is G2; after placing a workbench and owning a hammer and a drill, **THEN**
   it is G5 (G4 already met). *(Logic)*
4. **GIVEN** the steps G1 to G5 done and `runs_started` 0, **THEN** G6; with
   `runs_started` 1 and `extractions` 0, **THEN** G7 (home words at home, run
   words on a run). *(Logic)*
5. **GIVEN** `extractions` 1, **THEN** no Next line shows in any state.
   *(Logic)*
6. **GIVEN** G3 done, **WHEN** the drill is lost on a death, **THEN** the
   step is G3 again with "Craft a basic drill". *(Logic)*
7. **GIVEN** a step showing for 119 s at home with no progress event,
   **THEN** no nudge; at 120 s, one nudge; at 240 s, still only one. Time in a
   panel does not count. *(Logic)*
8. **GIVEN** a tip of 4, 18 and 30 words, **THEN** `tip_s` is 5, 7.4 and 11
   s; a tip of 31 words is refused by catalog validation. *(Logic)*
9. **GIVEN** a tip ended 10 s ago and a new trigger, **THEN** the new tip
   waits until 20 s; **GIVEN** it waits 30 s, **THEN** it is dropped and stays
   unseen. *(Logic)*
10. **GIVEN** a creature Chasing the player, **WHEN** the first hit lands,
    **THEN** T7 does not show while the chase lasts; it shows within 30 s of
    the chase ending, else at the next hit. *(Integration)*
11. **GIVEN** a seen tip, **WHEN** its trigger fires again, **THEN** nothing
    shows; **GIVEN** Show tips again confirmed, **THEN** it shows at the next
    trigger. *(Logic)*
12. **GIVEN** a New game on an installation with all tips seen, **THEN** the
    Next line shows G1 and no tip shows. *(Integration)*
13. **GIVEN** Show guidance off, **THEN** neither the Next line nor any tip
    shows, and the seen list is unchanged. *(Logic)*
14. **GIVEN** the save, **THEN** no part or field was added by this system;
    seen tips are in the settings file as `guidance.seen`. *(Logic)*
15. **GIVEN** guidance on, **THEN** no action is refused, delayed or changed
    by it (a scripted run through G1 to G7 in any order completes the same as
    with guidance off). *(Integration)*
16. **GIVEN** the MVP catalog, **THEN** F5's room is 900 s and F6's T_day is
    782.8 s; CI fails if room < 0 or T_day > `t_launch_target_s`. *(Logic)*
17. **GIVEN** the action Build Mode rebound to N, **THEN** the Next line and
    T2 show [N] at once. *(UI)*
18. **GIVEN** a new player's first session, **THEN** a retained screenshot in
    `production/qa/evidence/` shows the Next line and a tip card at home and
    the Next line on the first run. *(UI)*
19. **Playtest:** at least 4 of 5 first-time players launch within 20 minutes
    and can say what a death costs. *(Playtest)*

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | The concept says the first run is "a short asteroid mining trip with one tool and one hazard". Guidance does not change the world; should Asteroid World or Run Flow make the first run's landing area gentler (no den near the ship, a short `max_run_s`)? | Asteroid World, Run Flow | Their next revision; first playtest |
| 2 | `k_new` (4) and the step times in F6 are guesses; the first playtest measures them. | game-designer | First Vertical Slice playtest |
| 3 | The systems index row 28 should add Home HUD & Panels, Building's peers (Crafting, Tools & Gear, Stash), Input and Menus & Settings. **Resolved 2026-11-29: the systems index row lists them.** | producer | Done |
| 4 | Menus & Settings' Comfort page table should list Show guidance and Show tips again, and its pause menu the Tips page. **Resolved 2026-11-29: Menus & Settings lists Show guidance, Show tips again and the Tips page.** | Menus & Settings | Done |
| 5 | **Closed (2026-11-29):** in the MVP the unbanked-run disclosure is one line on the first launch prompt ("Quitting or crashing during a run loses everything you carry."), owned by Session & Authority (Run Flow R2). | Session & Authority | Done |
| 6 | Tip words need writer review and localisation keys (Game Data & Tuning OQ7). | writer, localization | Vertical Slice |

### Decisions taken on the designer's behalf (2026-11-29, autonomous mode)

1. Overview framed both ways; ADR-0001 (Presentation layer) and ADR-0002 (no
   save change) cited.
2. Player Fantasy "I just knew what to do next" (of three).
3. **A goal line and one-time tips, no scripted tutorial.** *Major.*
4. **Steps worked out from the save; seen tips in the settings file** (no
   save schema change).
5. No world markers; a single nudge per step.
6. Chain order: gather, workbench, hammer and drill, shelter, stash under the
   roof, launch, get back (the concept's curve, with the workbench first
   because crafting needs it).
7. Guidance ends at the first extraction.
8. Tips never show during danger; T4 is the one tip allowed over a panel.
9. Hosts Session & Authority's unbanked-run tip (T5) and Player Controller's
   sprint hint (T12).
