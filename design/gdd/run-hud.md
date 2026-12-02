# Run HUD

> **Status**: Approved (design review 2026-11-30, narrow lean re-review)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (UX conflict fixes, decided by the designer: R1 places the hint strip bottom centre above the hotbar; R2 hides the ring only while Frozen; R3 at risk all run also when equal to worth; R4 Unstuck wording from Player Controller; heartbeat owned by Audio; crack line assigned to ADR-0012; OQ5 and OQ6 closed for the MVP); 2026-12-01 (ADR-0009 U3 spike sync, designer's standing approval: Game Feel Budget and AC 14 state the run UI's allocation rule as Home HUD & Panels R15.2 now words it: 0 B on any frame where no displayed text changes, text written only when its displayed value changes); 2026-12-01 (ADR-0012 sync, designer confirmed: the hit chevron keeps the positions at the hit and uses the current view yaw each frame, so it turns with the view (R6, F2)); 2026-11-30 (ADR-0007 accepted: Game Feel Budget and AC 14 now name the reference machine (ADR-0007)); 2026-11-30 (gate-concern fixes, cross-GDD review r2: F1 notes the drain left out during a canister use (Info); column headed Apply; dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (narrow lean re-review: Approved; designer decision 14 confirmed the 0.45 and 0.40 lines); 2026-11-29 (lean design review: NEEDS REVISION, in-doc fixes applied, awaiting re-review; earlier the same day, later-tier additions requested by Farming, Stealth & Guard AI, Melee Combat & Bosses)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 2 (Risk is a choice), Pillar 1 (The haul is the heartbeat), Pillar 3 (Bright world, real stakes)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 2 is served by rules: oxygen and health always visible in one widget (R1, R2), every hit pointing to its source and low health deepening at the edges (R6, F2, F3), danger notices pre-empting everything else (R4, F4), the forecast always shown. Pillar 1 by worth as the largest text, popping per piece, and the pack-full cue (R3). Pillar 3 by the drain to grey and the plain loss list (R8). The art bible's four-element run screen holds at rest (R1). Looked hardest for a hidden number: none; and no counter replaces a world cue.

## Summary

Run HUD is what the player sees on screen during a run: the art bible's four
small elements (the oxygen ring with health as its inner arc and the canister
count, the pack box with worth as the largest number, the interaction prompt,
and the small storm forecast), with the hotbar and pack box fading when idle,
danger cues at the screen edges, one notice line where danger outranks
chatter, and the grey death screen. It owns layout, look and priority, shares
Home HUD & Panels' components, and computes no game value.

> **Quick reference** — Layer: `Presentation` · Priority: `MVP` · Key deps: `Home HUD & Panels, Oxygen, Health & Damage, Pack, Mining, Run Flow, Storms`

## Overview

Run HUD is everything drawn on screen during a run. It follows the art bible's
run screen: **four small elements**, with as much as possible left to the
world (Section 7): the **oxygen ring** at the bottom left (always visible,
with health as its inner arc and the canister count beside it), the **pack
box** at the bottom right (worth as the largest number on screen, at risk,
fill), the **interaction prompt** at the centre (seams, loose ore, the exit),
and the small **storm forecast** at the top centre ("news from home"). The
tool hotbar sits at the bottom centre and fades like the pack box. Around
them: the hit-direction chevron and low-health edges, one feedback line, a
notice line for rises, zones and storm warnings, and the death screen.

The system owns layout, look, timing and priority of what is shown on a run.
It owns no rules: every number comes from its owner (Oxygen, Health & Damage,
Pack, Economy, Mining, Tools & Gear, Storms, Hunter Escalation, Run Flow,
Asteroid World, Perception), as Home HUD & Panels does at home. It shares Home
HUD & Panels' components (forecast block, hotbar, pack box, feedback line,
notice cards, F1 text size and F2 message time) and adds the run's own: the
oxygen ring, the danger cues and the death screen.

It is the run's second voice after the world: the player must be able to read
the two clocks (oxygen and health), the stake (worth and at risk) and the news
from home at a glance, without looking away from the rock (Pillar 2).

## Player Fantasy

**Everything you need in one glance, and nothing else.** Bottom left: the
ring, three-quarters magenta, health two bites from the end, one canister.
Bottom right: 590, the largest number on screen. Top centre, small: "38:40 ·
Strong". The rest of the screen is the Deep and the dark shape at its edge. A
chevron flicks at the left edge and the player is already moving.

*Pillar 2*: "Danger is always readable." Oxygen and health are always on
screen; every hit points to its source; every rise is announced.
*Pillar 1*: "The haul is the heartbeat." Worth is the largest text on screen
and pops with every piece.
*Pillar 3*: on death the HUD drains to grey with the world and a plain list
says what was lost.

Specialist lens (creative direction, in-session; framing **Direct**). Three
framings were weighed:

1. **"One glance, nothing else"** (chosen): minimal, always-current. Asks:
   four fixed elements, fades for the rest, danger cues at the screen edge.
2. **"Cockpit"**: gauges, counters, a map. Rejected: the art bible's "as much
   as possible is in the world"; a map would remove the walk back's tension.
3. **"Diegetic only"**: everything on the suit and helmet. Rejected for the
   MVP: readability and accessibility first (16 px floor, UI scale); diegetic
   touches (helmet cracks, breath) stay as cues.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
UI, *UI systems* row: game-designer primary; ux-designer, ui-programmer,
art-director and technical-artist supporting. The systems index assigns
ux-designer and ui-programmer.

- **game-designer.** The run's decisions read from the HUD: turn back
  (oxygen, health), take one more (worth, fill), run now (a rise, a chevron).
  Warns: a stir meter or a hunter counter would add numbers the world already
  shows (Perception and Hunter Escalation chose world cues).
- **ux-designer.** Danger messages must pre-empt chatter: a hit, low oxygen
  and a rise outrank a refusal or a zone name. Health inside the ring keeps the
  two clocks together. Nothing by colour alone.
- **ui-programmer.** Reuse Home HUD & Panels' components; one notice queue
  with priorities; everything redrawn on change lists and events, not polled.
- **art-director.** Four elements, cream on slate, amber only for worth,
  magenta only for threat and low oxygen; on death the HUD drains to grey
  (Section 7).
- **technical-artist.** The low-health edge desaturation is a post-process
  weight, not a full-screen grade per frame; the chevron is one sprite.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) the hotbar always shown (Tools & Gear) or fading: **fades like
the pack box**, so the run screen keeps the art bible's four elements at rest
(chosen; Tools & Gear's UI line is amended in effect, Open Questions 1); (b)
health as the ring's inner arc (Health & Damage's proposal) or a fifth
element: **the inner arc** (chosen; answers Health & Damage OQ1); (c) one
notice line with priorities, or a stack: **one line with priorities**
(chosen; answers Home HUD & Panels OQ6); (d) the pack box at home fading but
on a run always shown: **fades on a run too**, per the designer's 2026-11-26
decision, and reappears on any change and whenever oxygen is Low (chosen;
the at-risk number matters most when turning back).

**R1. Layout on a run.** Screen-space, safe-area anchored, Home HUD & Panels'
F1 text size:

| Place | Element | Shown |
|---|---|---|
| Bottom left | **Oxygen ring** (Oxygen): share of tank, Haze Sky → magenta and segmented when Low, warning triangle; **health** as its inner arc (Health & Damage); canister icon × count and the key beside it, with a faint preview mark on the ring (F1) and a tick at the low line (`oxygen_low`, Oxygen R3) | Always |
| Bottom right | **Pack box** (Pack, R8): worth (largest text), at risk (smaller), fill "13 / 16" in 16 segments, amber brightness, the next-drop item with its key | Fades when idle (Home HUD & Panels' F3); returns on any change, when the pack panel opens, and while oxygen is Low |
| Centre | Crosshair; **interaction prompt** (the shared pattern; one at a time: the Interact arbiter's winner first, the seam prompt only when there is none, Mining R2): seam prompt and drilling arc (Mining), "E  Pick up [item] × [n]" (Pack), "E  Leave with [worth]" (Run Flow); feedback line under it | When something is targeted |
| Top centre | **Forecast** (Storms): glyph, countdown, pips; the glyph turns magenta with the warning triangle added when On the way (Storms' icon, its R4); **Passed** (the storm came due during the run): no countdown, "Storm hit home, Strong: see on return" with the pips until the run ends; no preview line on a run (Storms, R4) | Always |
| Top centre, under the forecast | **Notice line** (R4) | When a notice is up |
| Bottom centre | Hotbar (Tools & Gear) | Fades like the pack box; returns on a tool change or a use, and on a Use Tool press in bare hands, when the equipped slot's outline pulses once (Tools & Gear R5) |
| Bottom centre, directly above the hotbar | **Hint strip** (Input, UI Requirements 1; Home HUD & Panels, UI Requirements 10): context hints with bound keys. At home it is bottom left, which the ring holds on a run (`design/ux/hud.md` HD1, Z6b) | Fades (Home HUD & Panels' F3); returns on context news |
| Screen edges | Hit chevron (F2), low-health edges (F3), low-oxygen edge darkening at Empty | On the event |

No minimap, compass, stir meter, hunter counter, run clock or enemy markers.

**R2. Reading the two clocks.** The ring carries oxygen (outer) and health
(inner arc, drawn in segments one burrower bite wide as a reading aid). Low
oxygen changes the ring (Oxygen, R3); low health greys the screen edges and
adds a helmet crack line (Health & Damage, R7). Both are always visible on a
run while the player can act (Out, Pack open); nothing hides them there (not the
pack panel, not a notice). They are hidden only while **Frozen** (Launching or
Ending writes: nothing to play; "Saving…" takes the ring's slot, `design/ux/hud.md`
HD4); on death they drain with the rest of the HUD (R8).

**R3. The stake.** Worth pops with every piece that enters the pack (Pack's
Visual/Audio) in fixed-width digits; at risk sits under it, on the box all
run (Ore & Item Economy Open Question 16, decided 2026-11-29), also while it
equals worth (decided 2026-12-01 by the designer: this rule wins over Pack R8's
withdrawn hide-when-equal presentation). In the Run Pack
panel, a carried tool made only from rock and stick gets a per-tool line under
the at-risk total with its re-make hint ("Re-make at home: 2 rock, 4 stick";
Tools & Gear R11, Pack R8), never a 0. When the pack
fills (16 / 16), the box outline pulses once, "Pack full" shows on the
feedback line and a short cue plays (CD note: "Run HUD: a cue when the pack is
full"); a piece that then drops at a seam repeats "Pack full" (Mining, R4).

**R4. One notice line, with priority.** Notices on a run share one line under
the forecast (Home HUD & Panels' notice cards, R7), with a priority rank (F4):

| Rank | Notices |
|---|---|
| 1 (danger) | "Something bigger is coming" (Hunter Escalation); "Storm at home in m:ss, Strong" (Storms, on entering On the way during a run; the time built from `warning_lead_s`, "10:00" with MVP values) |
| 2 (state) | "Unstuck: moved to a safe spot" (Player Controller, R9; shown for Home HUD & Panels' F2 time, 3 s at defaults, as Player Controller states); "Not now: something is close" (Run Flow's recovery refusal) |
| 3 (place) | Zone name on first entry this run (Asteroid World) |

A higher-rank notice replaces a lower one at once (the lower one is dropped,
not queued); equal and lower ranks wait in **one** queue of at most
`notice_queue_max` (3) notices in all, as at home (Home HUD & Panels, R7),
ordered by rank, then by arrival (notices raised in the same tick keep the
order their events were published in). When the line frees, the front of the
queue shows. A waiting rank-2 or rank-3 notice older than `notice_stale_s` is
dropped; a waiting rank-1 notice never goes stale. When the queue is full,
the oldest waiting notice of the lowest priority (largest rank number) is
dropped to make room, never the one showing; if the arriving notice is of
lower priority than every waiting one, it is the one dropped. A notice stays
for Home HUD & Panels' F2 time (at least `notice_min_s`). The HUD's timers
(fades, chevrons, notices, the death drain) run on Home HUD & Panels' HUD
clock (its R15) and stop with it in Menu.

**R5. The feedback line.** As at home (Home HUD & Panels, R6): one line under
the crosshair, newest message wins, repeats within a second merge: "Needs a
better drill", "Pack full", "No room", "Too far", "Tank full", "No canister",
"Already in use".

**R6. Danger at the edges.** A hit with a source shows a magenta chevron at the
screen edge pointing to it (F2) for Health & Damage's `hit_cue_s`; it turns
with the view while it shows, so it keeps pointing to where the hit came from
as the player turns (designer, 2026-12-01, ADR-0012); several hits show
several chevrons. Low health greys the edges by F3. At Empty oxygen the
edges darken (Oxygen's Visual/Audio). Reduce motion removes the camera kick,
never the chevron.

**R7. The pack panel on a run.** Open Pack (Tab) opens the Run Pack panel
(Pack, R9; Input's Run Pack context: not modal): it uses Home HUD & Panels'
frame, sits in the lower half so the ring and the forecast stay visible, and
shows the 16 slots, worth, at risk and the next-drop slot; right click or G
drops (Pack, R5).

**R8. Death.** On Died the whole HUD drains to grey with the world over
Visual Feedback & Lighting's `death_drain_s` (1.0 s; its R5 and F5, art bible
Section 7: "about a second"), with the world's saturation curve
(`max(0, 1 − t / death_drain_s)`), starting in the frame Died arrives; the death screen (Run Flow, R7) shows the cause
and the "Lost:" list in grey over it, then the run ends.

**R9. Busy and saving.** "Saving…" during the run-start and run-end waited
writes (Session & Authority, F5), and Input's busy cue (icon plus text, at
least 1.5 s), as at home: a new busy event restarts the cue's timer rather
than stacking a second cue (Home HUD & Panels, R13).

**R10. Views, not rules.** As Home HUD & Panels' R2: the HUD reads published
state and events; it computes no game value (the canister preview reads
Oxygen's refill and tank; F1 is a display rule only).


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Health above 100 (Alpha; Farming F3).** On a fed run the health arc shows
  the part above `max_health` as a gold overfill segment.
- **Security level (Tier 2b; Stealth & Guard AI R9).** "Security N" with four
  pips, and "Shift change in 0:30" before each shift. A Sneak icon by the
  crosshair while Sneak is held.
- **Boss bar (Tier 3; Melee Combat & Bosses UI).** At the top while a boss
  arena is active: name, health, notches at 66% and 33%. A 4 s notch flashes on
  the oxygen ring at each dodge. The hit-direction cue also fires at the start
  of an off-screen wind-up or bolt.

### States and Transitions

The HUD's mode follows Input's context and the run state:

| Mode | When | Shown |
|---|---|---|
| **Out** | In Run, context On Foot | R1's layout; pack box and hotbar fading per rule |
| **Pack open** | Context Run Pack | R1 plus the Run Pack panel in the lower half (pack box shown) |
| **Frozen** | Context Frozen (Launching or Ending writes) | Forecast, "Saving…", busy cue |
| **Menu** | Pause menu (solo pause) | HUD dimmed under the menu |
| **Dead** | Run Flow's Dead | Everything drained to grey; the death screen |

| From | To | Trigger |
|---|---|---|
| (Launching) | Out | Run scene loaded, first tick |
| Out | Pack open | Open Pack |
| Pack open | Out | Open Pack, Back |
| Out or Pack open | Dead | Died (the panel closes) |
| Out | Menu | Pause |
| Menu | Out | Unpause |
| Out, Pack open or Dead | Frozen | Ending Run's write (the panel closes) |
| Frozen | (Home HUD & Panels) | Home scene loaded (Run Flow, Ending → Home) |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Home HUD & Panels (15) | Shared | Components: forecast block, hotbar, pack box, feedback line, notice cards, panel frame; F1, F2 | Home HUD & Panels defines them; this system places them on runs |
| Oxygen (19) | In | Share, states, canister count, refill and tank (preview) | Oxygen |
| Health & Damage (17) | In | Health share, Low, Damaged with direction, Died | Health & Damage |
| Pack (8), Ore & Item Economy (4) | In | Pack box data, panel contents, worth, at risk, hints | Pack |
| Mining (21) | In | Seam prompt, drilling progress, refusals, "Pack full" | Mining |
| Tools & Gear (9) | In | Hotbar data | Tools & Gear |
| Storms (14) | In | Countdown, strength, On the way, the run notice | Storms |
| Hunter Escalation (23) | In | Rise notices | Hunter Escalation |
| Run Flow (22) | In | Exit prompt, death screen content, recovery refusal | Run Flow |
| Asteroid World (16) | In | Zone name on entry | Asteroid World |
| Player Controller (6) | In | View yaw (chevron direction), "Unstuck: moved to a safe spot" | Player Controller |
| Perception (18) | None in the MVP | (a stir indicator only if Perception's OQ1 brings it back) | — |
| Input (3), Session & Authority (2) | In | Context, binding names, busy events; "Saving…", refusals | Their owners |
| Accessibility & Options (29), Menus & Settings (27) | Out | UI scale, Reduce motion applied here | Those systems |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable run at its minimum, maximum and 0. Text size,
message time and the idle fade are Home HUD & Panels' F1 to F3, reused with
`tuning.run_hud` values where they differ; the run adds these display rules.
No feedback loop.

### F1. Canister preview mark

The canister_preview formula is defined as:

`mark = min(1, share + canister_refill)`, drawn on the ring when the player carries a canister and the share is below 1

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| share | float, `share` | 0 to 1 | calculated (Oxygen: `o / oxygen_tank_s`) | Oxygen now |
| canister_refill | float, `share` | 0.1 to 1 | data file (Oxygen: 0.45) | One canister's refill |
| mark | float, `share` | 0.1 to 1 | calculated | Where the ring would be after one canister |

**Output Range:** at 0.30 the mark sits at 0.75; above 0.55 the mark sits on
the full point, which is how the player reads that part of a canister would be
wasted (nothing is drawn past full: the ring has no room beyond it). No
canister, a full tank (share = 1) or Refilling (Oxygen's UI Requirements: the
fill itself shows it): no mark.
**Example:** share 0.62: mark 1.0; a canister now would waste 0.07 of a tank.
**Left out on purpose:** the base drain during the 0.8 s use (Oxygen's
`canister_use_s`), about 0.002 of a tank, too small to draw (cross-GDD
review Info, 2026-11-30).

### F2. Hit chevron direction

The hit_chevron formula is defined as:

`θ = wrap(atan2(source.x − player.x, source.z − player.z) − yaw)`, placed on an ellipse at `chevron_inset` of the screen's half-width and half-height from the centre

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| source, player | vector, `m` | — | calculated (Health & Damage's Damaged event; Player Controller) | Positions at the hit |
| yaw | float, `rad` (converted from data degrees) | any | calculated (Player Controller) | The current view yaw, read each frame while the chevron shows (designer, 2026-12-01, ADR-0012 D7); the positions stay those at the hit |
| θ | float | −π to π | calculated | Direction to the source relative to the view (0 = straight ahead) |
| chevron_inset | float, `share` | 0.6 to 0.95 | data file (0.85) | How near the edge the chevron sits |

Screen position from the centre (right and up positive): `x = sin θ ×
chevron_inset × half_width`, `y = cos θ × chevron_inset × half_height`, the
chevron pointing outward along θ. `yaw` must be measured the same way as
`atan2(dx, dz)`: 0 = facing world +z, increasing clockwise seen from above
(Unity's convention); if Player Controller's published yaw differs, it is
converted before F2. `wrap` maps to −π to π.
**Output Range:** a source straight ahead puts the chevron at the top edge,
behind at the bottom, left at the left. A hit with no source position
(suffocation) shows no chevron. A source exactly at the player's position
(distance 0) uses the creature's facing reversed.
**Example:** a burrower behind-left (θ = −135°): chevron at the lower left.

### F3. Low-health edge strength

The low_health_edge formula is defined as:

`edge = 0` while not Low; while Low (Health & Damage's flag, `hp ≤ low_hp`): `edge = max(edge_floor, clamp((low_hp − hp) / low_hp, 0, 1) × edge_max)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| hp | int, `hp` | 0 to `max_health` | calculated (Health & Damage F4) | Health now |
| low_hp | int, `hp` | 38 to 180 | calculated (Health & Damage F4: `round(low_health_share × max_health)`, 0.45 × 100 = 45) | Low line in hp, the same integer Health & Damage compares against, so the cue starts on exactly the hit that raises Low |
| edge_floor | float, `share` | 0 to 0.5 | data file (0.25) | Strength when Low begins, so the cue is visible at once |
| edge_max | float, `share` | 0.3 to 1 | data file (0.7) | Strongest desaturation and blur at the edges |
| edge | float, `share` | 0 to `edge_max` | calculated | Post-process weight |

**Constraint:** `edge_floor ≤ edge_max` (otherwise the floor would exceed the
strongest weight; Game Data & Tuning refuses a load that breaks it).
**Output Range:** 0 above the low line; 0.25 to 0.7 inside it, deepening as
health falls; at 0 (dead) the death drain takes over. `low_hp` is never 0
(Health & Damage's ranges: `low_health_share` ≥ 0.45, `max_health` ≥ 85).
**Example:** health 12 of 100: (45 − 12) / 45 × 0.7 = 0.513 → 0.51. Health 45
(Low begins): the formula gives 0, the floor gives 0.25. Health 30: 0.233, so
the floor 0.25 still holds; the formula passes the floor below 29 hp.

### F4. Notice priority

The notice_priority formula is defined as:

a new notice of rank `r_new` with one showing of rank `r_show`: if `r_new < r_show`, it replaces it at once and the old is dropped; otherwise it joins the one queue (at most `notice_queue_max` waiting in all, ordered by rank then arrival; when full, the oldest waiting notice with the largest rank number is dropped, or the new one if its rank number is larger than every waiting one); a waiting notice with rank 2 or 3 is dropped once it has waited longer than `notice_stale_s`; rank 1 never goes stale

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| r_new, r_show | int | 1 to 3 | R4's table | Ranks (1 = danger) |
| notice_queue_max | int, `count` | 1 to 6 | data file (Home HUD & Panels: 3) | Notices waiting in all (one queue, not per rank) |
| notice_stale_s | float, `s` | 2 to 20 | data file (6) | A low-rank notice older than this is dropped |

**Output Range:** a rise during a zone name: the zone name is dropped and the
rise shows at once. Two rises in a row: the second waits its turn. A zone name
that waits 6 s behind danger notices is dropped (stale news). With
`notice_queue_max` 1, a rank-1 notice arriving behind a waiting zone name
takes its place.
**Example:** "The Ridge" showing, then "Something bigger is coming": the rise
replaces it.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If oxygen is Low**: the pack box stays shown (R1), so at risk is visible
  while deciding to turn back.
- **If the pack panel is open when a hit lands**: the chevron and the arc still
  show; the panel sits in the lower half and never covers the ring or the
  forecast (R7).
- **If several hits land in one second**: one chevron per source, each for
  `hit_cue_s`; the same source refreshes its chevron.
- **If a hunter rises and the storm turns On the way in the same second**: both
  are rank 1; they queue in order.
- **If the player dies with the pack panel open**: it closes; the drain to grey
  and the death screen follow.
- **If the zone changes twice quickly**: each zone's name shows once per run on
  first entry; returning to a zone shows nothing.
- **If the player has no canister**: the canister icon stays, greyed, with
  "× 0" and the key (so the slot is never mistaken for hidden); no preview
  mark.
- **If oxygen and health are both low**: both cues show (magenta segmented ring,
  grey edges); the ring's triangle and the helmet crack are different shapes.
- **If UI scale is 2.0 on 1280 × 720**: the four elements keep their corners;
  the hotbar may overlap nothing and shrinks its spacing first; the notice line
  wraps to two lines.
- **If Reduce motion is on**: no camera kick, no slides; the chevron, the edges
  and the pops (as a size change without bounce) stay.
- **If a storm resolves at home during the run**: nothing on the run HUD beyond
  the forecast showing the next storm after the run ends (storms resolve at the
  run's end, Storms R8).
- **If the player targets loose ore and a seam at once**: the nearest hit wins
  (the shared prompt pattern).

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Home HUD & Panels (15) | Hard | Shared components and F1 to F3 | Designed |
| Pack (8) | Hard | Pack box, panel, hints | Designed |
| Oxygen (19) | Hard | Ring data, canister data | Designed |
| Mining (21) | Hard | Seam prompt, progress, refusals | Designed |
| Health & Damage (17) | Hard | Health share, hits, Low, Died | Designed |
| Run Flow (22) | Hard | Exit prompt, death screen, recovery refusal | Designed |
| Storms (14) | Hard | Forecast and run notice | Designed |
| Tools & Gear (9) | Hard | Hotbar | Designed |
| Hunter Escalation (23) | Soft | Rise notices | Designed |
| Asteroid World (16) | Soft | Zone names | Designed |
| Player Controller (6), Input (3), Session & Authority (2) | Hard | Yaw, context, binding names, busy, "Saving…" | Various |
| Ore & Item Economy (4) | Soft | Worth and at-risk values (through Pack) | Designed |
| Visual Feedback & Lighting (25) | Soft | `death_drain_s` and the drain curve (R8); it also reads F3 (Downstream) | Designed |
| Game Data & Tuning (1) | Soft | Display view by id (names and icons); `tuning.run_hud` | Approved |
| Perception (18) | Soft (only if a meter returns) | Highest stir in earshot | Approved |

The systems index (Depends On re-derived 2026-11-30) lists this doc's Hard
upstream rows, matching; Soft rows are kept here only.

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs from this system |
|---|---|---|
| First-Run Guidance (28) | Soft | Places to anchor tips |
| Accessibility & Options (29) | Soft | UI scale, Reduce motion hooks |
| Visual Feedback & Lighting (25) | Soft | The low-health edge weight (F3) as a post-process input |

## Tuning Knobs

### This system's tuning set: `tuning.run_hud`

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `chevron_inset` | float | 0.85 | 0.6 | 0.95 | 0.05 | share | live | The chevron crowds the crosshair | It hides in the corners | F2 |
| `edge_floor` | float | 0.25 | 0 | 0.5 | 0.05 | share | live | Low health unnoticed at first | Sudden heavy blur | F3; must be ≤ `edge_max` |
| `edge_max` | float | 0.7 | 0.3 | 1 | 0.05 | share | live | The cue stays subtle at 1 hp | The screen unreadable near death | F3 |
| `notice_stale_s` | float | 6 | 2 | 20 | 1 | s | live | Zone names lost | Old news shown | F4 |
| `run_pack_idle_s` | float | 6 | 2 | 30 | 1 | s | live | The box blinks | Always on | Home HUD & Panels F3 with the run's value (a separate key: Game Data & Tuning refuses one key in two sets) |
| `hotbar_idle_s` | float | 4 | 2 | 30 | 1 | s | live | The hotbar flickers | The art bible's four elements lost | Fade like the pack box |
### Knobs owned elsewhere (pointed to)

- Text sizes, message times, `notice_min_s`, `notice_queue_max`, `fade_s`
  (Home HUD & Panels).
- `hit_cue_s`, `low_health_share` (Health & Damage); `oxygen_low`,
  `canister_refill` (Oxygen); `result_text_s`-style hints (Pack).
- `death_drain_s` (Visual Feedback & Lighting, F5): the HUD drains on the same
  curve and length as the world (R8).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Sections 3, 4 and 7).

**Art bible principles that apply:** "The screen carries only what the world
cannot show in first person" (Section 7); cream text on the slate panel;
amber only for haul and pack value; magenta only for warnings; flat, no gloss;
three type sizes and fixed-width digits; triangles and chevrons on warnings
only (Section 3); "Calm and short" motion; "On death the HUD drains to grey
with the world" (Section 7); low-oxygen pulse no faster than about twice a
second.

| Element or event | Visual | Audio |
|---|---|---|
| Oxygen ring | Haze Sky outer ring, cream inner health arc, canister icon | (Oxygen's) |
| Pack box | Slate box, amber worth, cream at-risk and fill segments; pops per piece | (Pack's pop) |
| Pack full | Outline pulses once | A short full-pack thud |
| Use Tool in bare hands | The hotbar's equipped (empty) slot outline pulses once (Tools & Gear R5) | None |
| Forecast | Small cream glyph, countdown, pips; glyph magenta with the warning triangle added when On the way; Passed line, no countdown | (Storms' cue) |
| Notice line | Slides down, stays, slides up (no slide with Reduce motion) | Rank-1 notices carry their owners' sounds |
| Hit chevron | Magenta chevron at the edge | (Health & Damage's hit sound) |
| Low-health edges | Grey, slightly blurred edges; helmet crack line (drawn by ADR-0012's screen-FX feature, its one-line note) | Low-health heartbeat (Audio owns the sound, its R4; Health & Damage and this doc own the trigger) |
| Death | Everything drains to grey in about a second | Silence |

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:run-hud` to produce per-asset
> visual descriptions, dimensions, and generation prompts from this section.

## Game Feel

- **The clocks are glanceable.** Oxygen and health sit in one widget in the
  same corner; a glance down-left answers both.
- **Danger first.** A rank-1 notice pre-empts anything less; a hit's chevron
  shows in the frame the event arrives.
- **The number is the reward.** The worth pops in the same frame a piece enters
  the pack.
- **Quiet when calm.** At rest the screen shows the ring, the forecast and the
  crosshair; the pack box and hotbar return when they have news.
- **Budget.** All run UI under 0.5 ms of main-thread time per frame on
  the reference machine (ADR-0007) with the pack panel open (shared with Home HUD & Panels'
  budget method). Allocation, as Home HUD & Panels R15.2 (revised 2026-12-01
  after ADR-0009's U3 spike): 0 bytes on any frame where no displayed text
  changes; a text change allocates only through UI Toolkit's text
  regeneration; every number and text is written only when its displayed
  value changes (no label changes every frame; the oxygen readout and any
  timer at their displayed resolution).

## UI Requirements

This whole document is UI. Screens and elements needing a UX spec before epics:

1. **Run HUD** (`design/ux/hud.md`, shared with the Home HUD): R1's layout, the
   ring with health and canisters, the pack box, the prompt variants, the
   forecast, the notice line with priority, the edges and chevron.
2. **Run Pack panel** (shared frame; Pack's panel).
3. **Death screen** (with Run Flow).
4. **Toggles, crosshair and hint strip** (as Home HUD & Panels, UI
   Requirements 10): a marker for each toggle that is on (a latched Sprint,
   Use Tool, from Tier 2b Sneak), shape and word, not colour alone; the
   crosshair hidden in the Run Pack view and scaled with resolution; any
   control hints shown on a run (Input, UI Requirements 1) at the
   accessibility floor below, on the slate backing.

**Accessibility floor:** 16 px at 1080p and UI scale; never colour alone
(ring segments and triangle, health arc length, chevron shape, crack line);
no flashing faster than twice a second; Reduce motion keeps every state;
prompts show the bound key.

> **📌 UX Flag — Run HUD**: run `/ux-design` for `design/ux/hud.md` (with the
> Home HUD) and the death screen **before** writing epics.

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Shared components, F1 to F3, notice cards, Open Question 6 | [home-hud-and-panels.md](home-hud-and-panels.md) | R1 to R7, F1 to F3 | R1, R4, R5 |
| Ring, Low, canisters, refill | [oxygen.md](oxygen.md) | R3, R5, UI Requirements | R1, F1 |
| Health arc, hits, Low, Open Question 1 | [health-and-damage.md](health-and-damage.md) | R7, F4 | R2, R6, F2, F3 |
| Pack box, panel, hints | [pack.md](pack.md) | R8, R9, UI Requirements | R1, R3, R7 |
| Seam prompt, drilling arc | [mining.md](mining.md) | R2, UI Requirements | R1 |
| Exit prompt, death screen | [run-flow.md](run-flow.md) | R6, R7 | R1, R8 |
| Forecast on a run, run notice | [storms.md](storms.md) | R4 | R1, R4 |
| Rise notice | [hunter-escalation.md](hunter-escalation.md) | R5 | R4 |
| Zone names | [asteroid-world.md](asteroid-world.md) | UI Requirements | R4 |
| Hotbar | [tools-and-gear.md](tools-and-gear.md) | UI Requirements | R1 |
| No stir meter (OQ1) | [perception.md](perception.md) | Open Questions | R1 |
| Run screen direction, the designer's fade decisions | [art bible](../art/art-bible.md) | Section 7 | Overview, R1 |
| CD notes: pack full cue, readable forecast | [systems-index.md](systems-index.md) | Creative Director Notes | R3 |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`).

1. **GIVEN** a run at rest, **WHEN** captured, **THEN** the ring (with health
   arc and canister count) is bottom left, the forecast top centre, and no
   minimap, compass, stir meter, hunter counter or run clock is shown; with
   oxygen not Low, the pack box starts fading at 6 s idle (`run_pack_idle_s`)
   and is fully gone at 6.5 s (+ `fade_s` 0.5), and the hotbar starts at 4 s
   (`hotbar_idle_s`) and is gone at 4.5 s. *(UI)*
2. **GIVEN** a piece entering the pack, **THEN** the pack box shows in that
   frame and the worth pops; at 16 / 16 the outline pulses once, "Pack full"
   shows and the cue plays. *(Logic + UI)*
3. **GIVEN** oxygen Low, **THEN** the pack box stays shown until oxygen is no
   longer Low. *(Logic)*
4. **GIVEN** share 0.30 and a canister carried, **THEN** the preview mark is at
   0.75; at 0.62, at 1.0; with no canister, no mark. *(Logic)*
5. **GIVEN** a burrower hit from behind-left, **THEN** a chevron shows at the
   lower left for `hit_cue_s`; suffocation damage shows none. *(Logic + UI)*
6. **GIVEN** `max_health` 100 and `low_health_share` 0.45 (`low_hp` 45),
   **THEN** at health 12 the edge weight is 0.513 (±0.001); at 45 it is 0.25
   (the floor); at 46 it is 0; with a fixture of `edge_floor` 0.4 and
   `edge_max` 0.35 (each inside its own range) the tuning load is refused. *(Logic)*
7. **GIVEN** a zone name showing, **WHEN** a hunter rises, **THEN** the rise
   replaces it at once; two rises queue; a zone name waiting more than 6 s is
   dropped. *(Logic)*
8. **GIVEN** the storm turning On the way during a run, **THEN** the forecast's
   glyph turns magenta with the warning triangle and the rank-1 notice "Storm
   at home in 10:00, Strong" shows (10:00 from `warning_lead_s` 600; with a
   fixture of 300, "5:00"); **WHEN** the storm comes due before the run ends,
   **THEN** the countdown is replaced by "Storm hit home, Strong: see on
   return" with the pips. *(Integration with Storms)*
9. **GIVEN** the pack panel open, **THEN** the ring and the forecast remain
   visible above it, and Move and Sprint stay live. *(UI + Integration with
   Input)*
10. **GIVEN** the player in the exit volume with 590 worth, **THEN** the prompt
    reads "E  Leave with 590" with the bound key. *(UI)*
11. **GIVEN** Died with `death_drain_s` 1.0, **THEN** HUD saturation is 1 in
    the frame Died arrives, 0.5 (±0.05) at 0.5 s and 0 from 1.0 s, matching
    the world's drain, and the death screen shows Run Flow's cause and "Lost:"
    list; a retained screenshot at 1.0 s shows it. *(Logic + Visual)*
12. **GIVEN** UI scale 2.0 at 1280 × 720, **THEN** no element overlaps the
    crosshair or another element. *(UI)*
13. **GIVEN** Reduce motion, **WHEN** a hit lands and a notice shows, **THEN**
    no kick or slide plays, and both still show. *(UI)*
14. **GIVEN** a profiler capture on the reference machine (ADR-0007) with the pack panel open in
    the Deep, **THEN**
    run UI takes at most 0.5 ms per frame; and a ProfilerRecorder in a
    development player reads 0 bytes of GC allocation on every frame in which
    no displayed text changed, with each label written only when its displayed
    value changes (Home HUD & Panels AC 28 method, revised 2026-12-01).
    *(Performance)*
15. **GIVEN** `notice_queue_max` 3 with a rank-1 notice showing and three
    notices waiting (ranks 1, 2, 3), **WHEN** a rank-2 notice arrives, **THEN**
    the rank-3 notice is dropped and the queue shows them in the order rank 1,
    rank 2 (older), rank 2 (newer); **WHEN** instead a rank-3 notice arrives,
    **THEN** the new one is dropped. With `notice_stale_s` 6, a rank-3 notice
    waiting 6.1 s is dropped and a rank-1 notice waiting 6.1 s is not.
    *(Logic)*
16. **GIVEN** a burrower and a hunter hitting within 0.3 s from different
    sides, **THEN** two chevrons show, each for `hit_cue_s` from its own hit;
    **WHEN** the burrower hits again 0.4 s later, **THEN** its chevron's timer
    restarts and no third chevron appears. A hit whose source is at the
    player's exact position places its chevron from the creature's facing
    reversed. *(Logic)*
17. **GIVEN** "Too far" on the feedback line, **WHEN** "Too far" is raised
    again 0.5 s later, **THEN** it is not shown again and its timer restarts
    (Home HUD & Panels R6.3, `repeat_merge_s` 1 s);
    **WHEN** "No room" is raised, **THEN** it replaces "Too far" at once.
    *(Logic)*
18. **GIVEN** a busy cue showing, **WHEN** a second busy event arrives 1 s
    later, **THEN** one cue shows and it stays at least 1.5 s from the second
    event; during Ending Run's write the HUD is in Frozen and shows the
    forecast and "Saving…". *(Logic + UI)*
19. **GIVEN** no canister carried, **THEN** the canister icon shows greyed with
    "× 0" and the key, and no preview mark; **GIVEN** a canister in use
    (Refilling), **THEN** no preview mark. *(UI)*

**Playtest questions:** can a player say how much oxygen, health and worth
they have after one glance? Do they notice every hunter rise?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | The hotbar fades on runs (R1), where Tools & Gear's UI line implies it is always shown; Tools & Gear should note it. **Resolved: Tools & Gear UI Requirements notes the fade (consistency fix 2026-11-28).** | Tools & Gear | Done |
| 2 | Health as the ring's inner arc answers Health & Damage OQ1; the art bible's Section 7 run-screen list should add it to the oxygen ring. | art-director | Art bible revision |
| 3 | Perception OQ1: if the stirs prove unreadable, the fallback indicator is an edge chevron per creature at stir step 2, by shape and pulse like the other edge markers (Perception OQ1), not a single meter. | game-designer | First Milestone B playtest |
| 4 | An extraction summary (Run Flow OQ2) would be a screen here or at home. | ux-designer | `/ux-design` for the run end |
| 5 | Health & Damage OQ7: mark a "one hunter bite" line on the health arc while a hunter is out (a level-3 bite, 32 hp, is about 1.5 segments). (Design review 2026-11-29.) **Decided 2026-12-01 by the designer: not in the MVP** (`design/ux/hud.md` HD9); revisit with playtest evidence. | ux-designer, game-designer | Before the Vertical Slice playtest |
| 6 | Storms OQ10: keep the launch-time preview line frozen on the run HUD so "one more seam" weighs what is at stake at home; R1 shows none today. Oxygen OQ9: a walk-home mark on the ring. Both add to the four-element screen. (Design review 2026-11-29.) **Decided 2026-12-01 by the designer: neither in the MVP** (`design/ux/hud.md` HD9); revisit with Milestone B playtest evidence. | ux-designer, art-director | Done for the MVP |
| 7 | Later tiers not yet placed in R1: First-Run Guidance's "Next:" line and tip card on runs (Vertical Slice), Accessibility & Options' caption line anchor and solid backing (Alpha), and in co-op (Tier 2a) the Menu mode, where the game does not pause, so hits, chevrons and Died can arrive under the menu. (Design review 2026-11-29.) | ux-designer | Each feature's tier |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

1. Overview framed both ways; no ADR cited.
2. Player Fantasy "One glance, nothing else" (of three).
3. **The hotbar fades on runs like the pack box.** *Major: amends Tools &
   Gear's always-shown hotbar in effect.*
4. **Health is the oxygen ring's inner arc** (answers Health & Damage OQ1).
5. One notice line with three priority ranks (answers Home HUD & Panels OQ6).
6. The pack box fades on runs too, but stays while oxygen is Low.
7. No stir meter, hunter counter, run clock or map.

### Decisions by the designer (2026-11-30, Milestone B reviews)

8. **Confirmed (no value change):** the low-health line stays at 0.45 of full
   health (Health & Damage, `low_health_share`) and the low oxygen line at
   0.40 (Oxygen, `oxygen_low`).

### Decisions taken 2026-12-01 (designer's standing approval)

9. Run UI's allocation rule follows ADR-0009 Decision 6 as revised after the
   U3 spike (Home HUD & Panels R15.2): 0 B on any frame where no displayed
   text changes; text written only when its displayed value changes (Game
   Feel Budget, AC 14).
