# Home HUD & Panels

> **Status**: Approved (narrow lean re-review 2026-11-29: APPROVED; first review 2026-11-29 NEEDS REVISION, revisions applied)
> **Author**: designer + Claude (autonomous mode, designer's standing approval)
> **Last Updated**: 2026-12-01 (UX conflict fixes, decided by the designer: R8, F6 and AC 8 statements dismissed by Interact or Back (Confirm is not live On Foot or in Build, Input R4); R13 and AC 31 failed-save dialog buttons match Session & Authority (Retry, Keep playing, Quit)); 2026-12-01 (ADR-0009 U3 spike sync, designer's standing approval: the zero-allocation rule in R15.2, Game Feel and AC 28 now reads "0 B on any frame where no displayed text changes; text changes allocate only through UI Toolkit's text regeneration; text is written only when its displayed value changes"); 2026-12-01 (ADR-0009 sync, designer confirmed choices A, C and D: the MVP ships in English only; numbers are grouped by the game's language, not the Windows region; the preview line is cut by fit); 2026-11-30 (ADR-0006 sync: Interact arbiter presence offer, loose units behind walls, surface margin); 2026-11-30 (ADR-0007 accepted: Game Feel Performance budget and AC 28 now say advisory until first measured on the reference machine (ADR-0007); Open Questions 8 closed, answered by ADR-0007, measurement still pending); 2026-11-30 (designer's architecture decisions: UI Requirements 8 lists the "Empty it first" refusal; Open Questions 8, the reference machine named in ADR-0007 (Proposed)); 2026-11-30 (gate-concern fixes, cross-GDD review r2: R8 words a cleared hammer rack (decision 9); dependency rows checked both ways against the systems index; stale statuses Approved); 2026-11-30 (cross-GDD review C1: "build" apply values now `restart`, column headed Apply; C3: the Next storm detail and the launch line name the hammer rack); 2026-11-29 (revisions from the 2026-11-29 design review: statement lifecycle, HUD clock R15, F5 due state, focus rules, no worth on the HUD preview, ACs; earlier the same day, later-tier additions requested by Ship & Destination Map, Farming, Market & Trading)
> **Last Verified**: 2026-11-28
> **Implements Pillar**: Pillar 5 (Home is the scoreboard), Pillar 2 (Risk is a choice), Pillar 1 (The haul is the heartbeat)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-28 — run in-session as a checklist (no agent spawned). Pillar 5 is served by rules: no home-wide wealth total, no minimap, worth shown only on the stash in use, panels opened only by using a piece (R1, R10, R14). Pillar 2 by a forecast with its exact preview line visible in every mode (R3) and the next storm's detail in two panels (R11). The one exception is the unpacking sequence, at most 4 s (1 s held) inside a modal panel where nothing at home can change; accepted as the art bible's own rule. Pillar 3 by grey statements with no softening, never auto-hidden before 10 s and kept for re-reading (R8, F6). Pillar 1 by the count-up being the only screen that clears everything (R11). Anti-pillars hold: the countdown sets a deadline for preparing, and no HUD element prompts a run. Looked hardest for a counter replacing the home: none.

## Summary

Home HUD & Panels is what the player sees on screen at home: a small HUD (the
storm forecast with a one-line preview of what the next storm will do, the
interaction prompt and one feedback line, the hotbar or build bar, the pack
box, control hints) and four panels on one shared frame (stash, workbench,
home pack with the next storm's detail, and Repair). It owns layout, look,
timing and keyboard navigation and no rules: every number comes from the
system that owns it. It exists so the home can be operated and its danger
read at a glance, while the built home itself, not a counter, stays the
scoreboard (Pillar 5).

> **Quick reference** — Layer: `Presentation` · Priority: `MVP` · Key deps: `Session & Authority, Input, Building, Storms, Stash, Crafting, Gathering, Pack, Tools & Gear`

## Overview

Home HUD & Panels is everything drawn on the screen while the player is at
home in the valley. It has two parts. The **HUD** is what stays up while the
player walks and builds: the storm forecast with its preview line at the top
centre, the crosshair with the shared interaction prompt and one feedback line
under it, the tool hotbar (or the build bar while building) at the bottom
centre, the pack box at the bottom right, and a control-hint strip and save
status at the bottom left. The **panels** open only when the player steps up
to something and uses it: the stash panel, the workbench panel, the home pack
panel and the Repair panel, all built on one shared frame. Grey **statements**
report what a storm or an abandoned run cost.

This system owns layout, look, timing and keyboard navigation. It owns no
rules: every number it shows and every refusal it words comes from the system
that owns it (Building, Storms, Stash, Crafting, Gathering, Pack, Tools &
Gear, Input, Session & Authority), read from published state as ADR-0001's
Presentation layer, and every button it offers sends a request that the owner
accepts or refuses. Without it the home could not be operated or read: the
player could not see the next storm, choose a piece, move ore into a stash or
craft a drill. With it overgrown, the home becomes a spreadsheet, which
Pillar 5 forbids ("Wealth is something you see and walk through, not a
number"); so the HUD stays small and the home itself carries the score.

In Milestone A there are no runs. This document works with no run in progress
and states, in Interactions and Dependencies, what changes when Run Flow
exists: the arrival statements, the launch prompt (Run Flow's screen, built
from this system's forecast block) and the "while you were away" report.

## Player Fantasy

**The home tells you what you need to know; the screen just labels it.** The
player looks up at the top of the screen, sees "41:12 · Normal · Nothing will
be lost", and goes back to building without opening anything. When the icon
turns magenta and reads "2 walls will fall", they know what is at risk and
roughly how long they have; the Repair panel and the home pack panel's Next
storm detail say which pieces. When they step up to a stash after a run, the
screen clears and one number counts up: the haul landing at home. That is the
moment the panels exist for.

*Pillar 2*: "Danger is always readable and can be scouted before it is lethal
… Storms at home follow the same rule: they are always forecast, with their
strength shown and time to prepare." The forecast and its preview are never
hidden in any mode; during the few seconds of the unpacking sequence (R11, at
most 4 s, 1 s held) they stay visible, dimmed.
*Pillar 5*: "Wealth is something you see and walk through, not a number." The
HUD shows no home-wide wealth total; worth appears only on the stash the player
is standing at, and the stash's contents are on the piece in the world.
*Pillar 1*: the unpacking count-up is the only screen in the home that clears
everything else away.

Specialist lens (creative direction, in-session; framing **Direct**, the
recommended option for a UI system). Three framings were weighed:

1. **"Glance and go"** (chosen): one look at the top of the screen answers
   "am I safe?"; panels are short visits. Asks of the design: a preview line
   that is always current and never needs a click; panels that open and close
   in one press.
2. **"The workshop ledger"**: the player enjoys reading panels and planning.
   Rejected as the lead because it pulls attention from the built home to
   lists, against Pillar 5; its good part (exact numbers when asked) survives
   as the detail views.
3. **"Calm until it matters"**: everything fades until something changes.
   Rejected as the lead because the art bible's designer decision keeps the
   forecast always visible (Section 7); its good part survives as the fading
   pack box and hint strip.

The player should never feel the HUD is between them and the home, never be
surprised by a storm the screen could have warned about, and never wait on a
panel they did not ask for.

## Detailed Design

### Core Rules

**Specialist lenses applied** (`lens-specialists.md`, in-session). Category
UI, *UI systems* row: game-designer primary; ux-designer, ui-programmer,
art-director and technical-artist supporting. The systems index assigns
ux-designer and ui-programmer.

- **game-designer.** The HUD serves two decisions: "what do I fix before the
  storm?" and "what do I build or craft next?". Both must be answerable without
  opening a panel (forecast preview, build bar costs with have counts). Warns:
  a home-wide wealth counter would replace walking the home (Pillar 5).
- **ux-designer.** Every press gets feedback in the same place; the most
  important item (the forecast) is the most stable; keyboard reaches
  everything; nothing by colour alone; 16 px floor at 1080p, readable at 200%
  UI scale. Wants the control hints always visible.
- **ui-programmer.** Every element is a view of published state and change
  lists (Session & Authority), redrawn on change, never polled per frame for
  layout. One panel frame for four panels. Text fields leave 30% room for
  longer languages; plural forms through the localisation table. Unity 6.3's
  UI Toolkit for all screen-space UI (engine reference, `modules/ui.md`).
- **art-director.** "Home is the display, the screen is the label" (art
  bible, Section 7). Slate panel, cream text, three type sizes, flat outline
  icons; magenta only on the forecast warning; amber only for worth. Wants the
  hint strip gone when nothing is happening.
- **technical-artist.** Screen-space UI only in the MVP (no world-space
  panels); the world dim behind panels is one full-screen slate element in the
  UI, not a second camera (revised 2026-11-29: a post-process step could not
  dim the HUD under a menu); the count-up's fly-in is a few dozen sprites, inside the UI budget.

**Tensions put to the decision** (autonomous: recommended option taken,
logged): (a) control hints always shown (ux) or hidden when idle (art): shown
always in Build and panels, fading after `hint_fade_s` on foot and returning
on any context change (chosen); (b) the unpacking count-up skipped by any key
(Stash, R5) or run fast while a key is held (art bible, Section 7, designer's
decision 2026-11-26): **held to run fast**, the designer's decision, with
Stash revised to match (chosen); (c) the forecast detail behind a new key or
inside panels the player already opens: inside the home pack panel and the
Repair panel, no new action (chosen); (d) a "Home ready" badge on the HUD or
the preview line alone: the preview line alone, since "Nothing will be lost"
already says it (chosen).

**R1. Layout at home.** Screen-space, anchored to the safe area, scaled by the
UI scale setting (F1):

| Place | Element | Shown in |
|---|---|---|
| Top centre | Forecast block: storm icon, countdown, pips and strength word; preview line under it (R3) | Every mode; dimmed, never hidden, during the unpacking sequence (R11; Accessibility & Options R10) |
| Top centre, below the preview line | Notice cards (R7) | When a notice is up |
| Centre | Crosshair; interaction prompt (R4); feedback line under it (R6) | On foot and Build |
| Centre, lower third | Statement (R8) | When a statement is up |
| Bottom centre | Hotbar (Tools & Gear) on foot; build bar (R9) in Build; a Use Tool press in bare hands pulses the equipped slot's outline once (Tools & Gear R5) | On foot / Build |
| Bottom right | Pack box (Pack, R8): worth, fill "13 / 16" | On foot and Build; fades when idle (F3) |
| Bottom left | Control-hint strip (Input, UI Requirements 1); save status above it ("Saving…", "Unsaved changes") | Every mode; the strip fades on foot (F4) |

Nothing else is on screen at home. There is no minimap, no home-wide wealth
total, no clock other than the storm countdown, and no readiness badge.

**R2. Views, not rules.** Every element reads published state and change lists
from Session & Authority (with revision), and the definitions' display view by
id from Game Data & Tuning (names, icons, tier marks). It never computes a
game value itself: worth is Economy's F5, the preview is Storms' `Preview()`,
"have" counts are the owner's (Building's and Crafting's cost sources), the
countdown is Storms' clock. A button sends a request through the owning
system's Presentation code; the HUD changes nothing until the change list
comes back, and shows the owner's refusal reason if it is refused (R6).

**R3. The forecast block** (Storms, R4 and R5). Always visible at home, in
every mode; during the unpacking sequence it stays, dimmed (R11):

- **Icon**: Storms' icon (its R4): the storm glyph, cream while *Clear*; while
  *On the way* the glyph turns magenta with the warning triangle added. Shape
  changes as well as colour.
- **Countdown**: F5's mm:ss of play time to the storm.
- **Strength**: filled cream pips (1 or 2) and the word "Normal" or "Strong".
- **Preview line**: Storms' one-line preview text ("2 walls will fall · 1
  stash will be emptied" or "Nothing will be lost"), updated with every change
  list that changes it. **The HUD line carries no worth figure** (Pillar 5:
  worth appears only on the stash in use); the worth of a stash that would be
  emptied is shown in the Next storm detail (R11), which the player opens. The
  line's position never moves: notice cards appear below it.
- **On entering *On the way***: a "Storm on the way" notice card (R7) slides
  down below the preview line for `notice_min_s`, pulsing no faster than twice
  a second for its first 3 s; Storms' sound cue plays once (Audio).
- **During the storm show** (Storms, R7): the block already shows the next
  storm (Storms: the forecast never shows "none").

**R4. The interaction prompt** (shared pattern for Gathering, Stash, Crafting
and, on runs, Pack's pick-up; Gathering, Open Questions 5). On foot, the
target is the nearest hit of Player Controller's view ray among the owners'
targetable things (Gathering, R2), and only the owner decides whether it is in
range. Which target wins is the client-side Interact arbiter's ranking
(Gathering R2): an in-range offer beats every out-of-range one; then the
nearest hit, except that a surface offer (a stash, a workbench, a loose unit)
beats a gather spot's volume entered less than `spot_target_radius_m` before
it; then the lower spot id. Run Flow's exit is a presence offer: the prompt shows
the exit's verb only when nothing in reach is looked at (ADR-0006 choice 5;
designer, 2026-11-30). When a target is valid and in range, a cream rim
on the target (for a gather spot, on the pile: Home Valley, Visual/Audio) and
one line show the bound key by the player's own keyboard layout (Input, R6)
and the verb: "E  Gather", "E  Open stash", "E  Use workbench". One prompt at a
time; it appears and disappears in the frame the target changes. Out of range,
no rim and no prompt; a press then gets "Too far" on the feedback line, for a
gather spot shown locally with no request sent and no owner reply (Gathering
R3). In range with the pack full for that spot, the prompt is a dimmed **"Pack
full"** with no key label, the rim still showing, and a press shows the No
room line locally (Gathering R3). No prompt is shown in Build (Interact there
only leaves Build; Input).

**R5. The hammer hint.** With the hammer equipped on foot, the hint strip
shows "[Use Tool]  Repair" and the number of damaged pieces from Building, or
"Nothing needs repair". Use Tool then repairs at once when the sources cover
every damaged piece (feedback line "Repaired N"), or opens the Repair panel
for a partial repair (Building, R10; R11 here).

**R6. The feedback line.** One line under the crosshair carries every short,
action-bound message at home: gather results ("+3 Rocks", "+1 Stick (pack
full)": Gathering, R5), refusals the owner marks as
shown (Session & Authority's UI Requirements 1: the owner's reason, "Saving…"
as the reason a press was refused, "Can't do that here") and Pack's hints. The
save *state* ("Saving…", "Unsaved changes") is never on this line; it is the
save status (R13). Rules:

1. The newest message replaces the one showing: feedback always describes the
   last press.
2. A message stays for F2's time, except an accepted gather result without
   "(pack full)", which stays Gathering's `result_text_s` (1.0 s); a "(pack
   full)" result and every gather refusal stay F2's `t_msg` (Gathering R5).
   Building's instant repair writes **"Repaired N"** here, and "Nothing needs
   repair" is a feedback line, not a panel (Building R10).
3. The same text again within `repeat_merge_s` (1 s, real time) is not shown
   again; its timer restarts (Session & Authority: repeats within a second show
   once).
4. In Build the line shows the ghost's reason while the ghost is refused
   (Building, R4's words), with no timer, and clears when the ghost fits. A
   timed message (a refused Place, a gather result) replaces it while it
   shows; when that message's time ends and the ghost is still refused, the
   ghost's reason returns.
5. Plain words; a material name carries the meaning, never a colour.

**R7. Notice cards.** Messages not tied to the last press: "Storm on the way"
(R3), "Unstuck" (Player Controller, R9), the bindings-reset notice (Input),
"The stash was lost in the storm" when a storm closes an open panel (R12). A
card slides down below the preview line, stays for F2's time (at least
`notice_min_s`), and slides away. At most `notice_queue_max` (3) wait in
order; a fourth drops the oldest waiting card, never the one showing.
"Storm on the way" goes to the front of the waiting cards. While the
unpacking sequence plays, no card shows: a showing card's timer holds and new
cards wait, and they continue when the sequence ends.

**R8. Statements.** Grey plain text on the slate panel, centre lower third,
with no softening and no consolation (Pillar 3; art bible, Section 7):

- Storms' aftermath statement after the storm show ("The home held", or the
  list of what was damaged, destroyed or lost, and why: "not under a roof",
  "fell after two storms"). A cleared hammer rack is worded to match the
  preview's "the hammer will be lost" (Storms R5): "The hammer rack was
  emptied: the hammer is lost" (decided 2026-11-30, cross-GDD review Info);
- on arriving home after a run (Run Flow, Milestone B): "While you were away:
  …" (Storms, R8);
- the abandoned-run notice (Save & Load owns its text; Session & Authority's
  UI Requirements 4).

A statement is **not modal**: the player can keep moving and acting. It
stays at least `statement_min_read_s`; after that, a fresh press of Interact
or Back dismisses it (and still does its own action), or it leaves on its own
after F6's time. Confirm does not: statements show On Foot and in Build, where
Confirm is not live (Input R2, R4; decided 2026-12-01 by the designer). Movement, Look, and every other action (Use Tool,
hotbar keys, Place, Jump) never dismiss a statement.

- **Length on the HUD**: at most `statement_hud_lines` (4) lines show; a
  longer statement ends with "+n more · in your pack" and the full text is in
  the home pack panel.
- **Order**: when more than one is due (an abandoned run whose end resolved a
  storm), they show one after another by kind (abandoned-run notice, then
  "While you were away", then the storm's aftermath), and within a kind in
  the order raised.
- **Waiting**: a statement due while a panel is open, during Frozen, or during
  the unpacking sequence waits and shows when that ends; its F6 timer starts
  when it shows and holds while a panel later hides it.
- **Kept for re-reading**: the last statement of each kind (storm aftermath,
  "While you were away", abandoned run) is kept in the home pack panel (R11).

**R9. The build bar** (Building, R4 and R11). Replaces the hotbar while in
Build:

- One row of the piece types the player can place, grouped by kind
  (foundation, floor, wall, doorway, roof, stairs, then furnishings), stick
  before amber; each slot shows the piece's outline icon and its cost as icon
  and count pairs.
- The chosen piece is marked by a thicker cream outline and a slight raise,
  never by colour alone; Cycle Piece and Next/Previous Piece move the choice,
  wrapping at the ends. If the row is wider than the safe area, it scrolls to
  keep the chosen slot in view, with an arrow at each cut-off end.
- A piece the player cannot afford now shows a small cross after the cost
  count of every material it lacks (the cost, not the shortfall); it can
  still be chosen. Its ghost is in the **can't afford** state (Building): the
  cream ghost with its cost line greyed, and the feedback line shows "Not
  enough [item]". When a cost would draw on a stash, its line says "N from
  stash" (Building, Stash).
- At the bar's right end: the player's counts of the materials the chosen
  piece costs, from the pack plus stashes within Building's
  `cost_stash_range_m` (Building's cost sources), updated with every change
  list. Walking toward or away from a stash can change these counts and the
  crosses; that is the rule, not a fault.
- The ghost's look, the build ground outline (Home Valley) and the Remove hold
  ring (Input, F2) are drawn in the world and centre; the ghost's reason is on
  the feedback line (R6.4).
- With an amber foundation or floor chosen and the ghost on a standing stick
  foundation or floor, the ghost shows **Upgrade** with the amber cost line,
  not Occupied (Building R6a, decided 2026-11-29).

**R10. Panels share one frame.** Stash, workbench, home pack and Repair
panels:

1. **Open**: in the frame the owner accepts (Input moves to Panel: modal, the
   cursor is freed). The world behind dims (one full-screen slate element at
   opacity `world_dim`, drawn over the world and under the panel and the
   forecast block; in Menu the same element is raised over the whole HUD); the forecast
   block stays; the
   hotbar, pack box and crosshair hide (the panel shows the pack and tools
   itself). One panel at a time.
2. **Frame**: title at the top (the piece's name or "Pack"), the owner's
   status line under it (Stash: "Sheltered" / "Not sheltered"; Repair:
   damaged count), the panel's columns, a message line at the bottom (the
   same rules as R6) and the panel's hint strip.
3. **Focus**: exactly one focused element, marked by a cream rim and a shape
   change. Navigate moves it within a column and across columns at the edges;
   Point moves it with the mouse; Click and Confirm act on the focused
   element; Quick Move (F) and Alternate Click (G, right mouse) do what the
   owner defines (Stash, R4; Crafting, R4). Focus opens where the owner says
   (Stash: on Unpack when the pack holds ore or materials) or on the first
   enabled element. The mouse is never required. Further focus rules:
   - A disabled button (Repair with nothing damaged) is skipped by Navigate
     and never takes focus.
   - When the focused slot empties (its stack moved or was crafted away),
     focus stays on that slot position; when a row list shrinks below it,
     focus moves to the last row.
   - Point moves focus only when the pointer moves or clicks; a resting
     pointer never takes focus back from the keyboard.
   - **Stacked layout** (columns do not fit side by side: UI scale 2.0 on a
     1280 × 720 window): the columns become tabs in the same order with their
     titles at the top; Navigate past the left or right edge of the shown tab
     switches tab, exactly as it crosses columns side by side. Quick Move
     still moves to the other column, and the message line names where the
     item went.
   - The column-and-row focus graph for each panel is drawn in its UX spec;
     only one handler answers Navigate (Input's action, not a second
     built-in navigation).
4. **Close**: Back, or Input's close-only actions in Panel (Interact, Open
   Pack: Input, R4), or the session freezing. Use Tool is not live in Panel, so
   the Repair panel closes the same way. Closing never sends a request.
5. **Live**: a change list that touches what the panel shows redraws it while
   open (a storm resolving, another change); a panel never shows a stale
   number.

**R11. The four panels.** What each shows is its owner's (UI Requirements
lists them in full):

- **Stash panel** (Stash, R3 to R5): shelter line, stash worth in fixed-width
  digits, 24 slot rows (icon, tier mark, count, worth) then overflow rows; the
  pack's 16 slots and the 3 tool slots beside; Unpack. **Unpacking sequence**
  (Stash, R5; art bible, Section 7): when Unpack is accepted, everything but
  the stash total, the flying ore and the forecast block hides for Stash's F2
  time, and the forecast stays dimmed (never hidden: Accessibility & Options
  R10); each ore pops in and the total counts up from old to new in
  the same fixed-width digits, with "+N" beside it (the worth this Unpack
  added, counting up with the total: Stash R5, decided 2026-11-29). Holding any Panel button action other than
  Back and the close-only actions runs it `unpack_fast_mult` times faster;
  releasing returns to normal speed. A control already held when Unpack was
  accepted (the Confirm or Click that started it) counts only after it is
  released and pressed again: the HUD records the controls held at the start,
  since the sequence is an overlay, not an Input context change. Presses
  during the sequence are consumed by it and never act on the hidden panel.
  It is never skipped outright (designer's decision). The model already
  changed; Back or a close-only action closes the panel and ends the show at
  once.
- **Workbench panel** (Crafting, R3 to R5): known recipes on the left, the
  makeable ones first, "New" once on a newly known recipe; on the right the
  chosen recipe's inputs with icon, tier mark and "have / need" plus a tick
  when met, the output, and where it will go; Craft (Click / Confirm) and
  Craft several (Quick Move).
- **Home pack panel** (Pack, R9, at home): the 16 slots and worth, the tool
  slots, no drop; a **Discard** button on the focused slot when it holds rock,
  sticks or surplus canisters (beyond `canister_carry`), never on ore, other items or tools (Pack R5a, decided 2026-11-29); and a **Next storm** column: countdown, strength and the
  preview detail (which pieces would be damaged or fall, which stashes would
  be emptied and their worth, and "the hammer will be lost" when the hammer
  rack holding the hammer would be emptied or fall: Storms R5, cross-GDD
  review C3, 2026-11-30), plus the last statement of each kind (R8)
  under "Last storm", "While you were away" and "Abandoned run".
- **Repair panel** (Building, R10): opens **only for a partial repair**, when
  the sources cannot pay for every damaged piece (a full repair is instant,
  R5). It shows the damaged count and "K fallen, place again"; each material's
  cost with have / need and a tick when met, the have counts labelled "Pack +
  stashes within reach"; the second line **"This repair: [cost], fixes N of
  M"**, or "Fixes 0 of M" with the button disabled; one Repair button
  (Confirm); and the same Next storm detail as the pack panel, so the player
  sees what the repair prevents.

**R12. When a storm resolves while a panel is open.** The panel redraws from
the change list (R10.5). If its stash was removed (its piece fell) or its
workbench fell, the panel closes and a notice card says "The stash was lost in
the storm" or "The workbench was destroyed in the storm" (Stash's and
Crafting's messages). An emptied stash's panel stays open, shows the empty
rows and its "Not sheltered" line. A panel that stays open stays open through
Storms' storm show (the player can act during it, Storms R7); the show plays
behind the dim, and the aftermath statement waits until the panel closes (R8).

**R13. Busy and save status.** During Frozen (Input, R4) at home, the
crosshair and prompts hide, the forecast stays, and Input's busy event shows
an hourglass icon and "One moment…" in the centre for at least
`busy_show_s` (1.5 s; the floor in Input's busy-cue paragraph). A new busy event while the cue
is showing restarts its `busy_show_s` timer; cues never stack. "Saving…" appears in the save status
by Session & Authority's F5; "Unsaved changes" stays there until a save
succeeds. The blocking failed-save notice (Retry, Keep playing, Quit; Session & Authority's UI Requirements 3) is a dialog in the Menu
context, drawn by this system at home with Session & Authority's wording.

**R14. What the HUD never does.** It never shows a number its owner did not
publish, never hides the forecast (it only dims during the unpacking
sequence), never uses magenta except on the storm warning or red at all, never
flashes faster than twice a second, never opens a panel the player did not ask
for, never shows a worth figure except on the stash in use and in the panels
the player opens, and never blocks play with a statement.

**R15. The HUD clock and what redraws when** (added at the 2026-11-29 review).

1. **One HUD clock.** Every HUD timer (F2's messages and cards, F3, F4, F6,
   `statement_min_read_s`, `busy_show_s`, the unpacking show, open and close
   animations) runs on unscaled real time, and the clock is **suspended**
   while the context is Menu or Session & Authority's frozen reason is
   *Paused*: nothing expires under the pause menu. R6.3's `repeat_merge_s`
   uses the same clock. The countdown alone runs on play time (F5).
2. **Per-frame elements**: the interaction prompt (it follows the view ray
   every frame), the F3 and F4 fades, card slides, the panel open and close
   animations, and the unpacking show. Everything else redraws only when a
   change list or a catalog change touches it. The countdown redraws only when
   F5's `s` changes, from a string table built once, so a second's tick
   allocates nothing in HUD code. **Allocation rule** (ADR-0009 Decision 6,
   revised 2026-12-01 after the U3 spike): 0 bytes on any frame where no
   displayed text changes; a frame that changes text may allocate only
   through UI Toolkit's own text regeneration; every number and text is
   written only when its displayed value changes (no label changes every
   frame; a timer updates at its displayed resolution, the countdown once per
   shown second).
3. **Revisions** (Session & Authority's two streams). A view that sees a gap
   in model revisions asks for the full state and buffers change lists
   meanwhile, as Session & Authority specifies; a catalog revision change
   redraws names, icons and tier marks, and re-applies `tuning.home_hud`
   (every knob is live), re-running F1.
4. **Panels are built once** and hidden, then refilled on open, so a panel's
   first frame stays inside Game Feel's budget.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. Each item
applies from the tier named and leaves the MVP rules above unchanged, with
one stated exception: from Alpha the ship panel and the destination map are
panels beyond R10's four, built on the same frame and focus rules.

- **Ship panels (Alpha; Ship & Destination Map UI 1 to 4).** The launch
  prompt's destination row, drill line and Ship button; the destination map
  sub-panel; the ship panel with have / need and the fit confirmation.
- **Farm (Alpha; Farming UI).** The fed line on the launch prompt only, where
  the decision to launch is made; **no fed icon on the home HUD** (revised at
  the 2026-11-29 review: R1's "nothing else is on screen" guards the
  anti-pillar "nothing comes due", and a permanent hunger icon drifts toward
  upkeep). The storm preview names plots that would fall and their crops.
- **Market panel (Full Vision; Market & Trading UI).** Sell, Buy and Decor
  tabs in the slate frame, chits at the top, the next unit's price and the
  stack total ("Sell 6 for 63").

### States and Transitions

The HUD's **mode** follows Input's context (R4 there) plus two overlays; it is
Presentation state and never saved.

| Mode | When | Shown |
|---|---|---|
| **Walking** | Input context On Foot, at home | Forecast block, crosshair, prompt, feedback line, hotbar, pack box (fading), hint strip (fading), save status, notices, statements |
| **Building** | Context Build | Forecast block, crosshair, feedback line (ghost reason), build bar with material counts, pack box, hint strip (always), save status, notices, statements |
| **Panel** | Context Panel (stash, workbench, home pack, Repair) | Forecast block, the panel frame, world dimmed, save status, notices (statements wait) |
| **Unpacking** (overlay on Panel) | Stash's unpacking sequence is playing | The stash total, the flying ore and the forecast block, dimmed (notices hold, statements wait) |
| **Frozen** | Context Frozen at home | Forecast block, save status, busy cue on fresh presses (statements wait) |
| **Menu** | Context Menu (pause menu, a dialog) | The HUD stays drawn under the menu's slate panel, dimmed |

| From | To | Trigger |
|---|---|---|
| Walking | Building | Building accepts Build Mode |
| Building | Walking | Build Mode, Interact or Back (Input) |
| Walking | Panel | An owner accepts Interact (stash, workbench), Open Pack, or Use Tool with the hammer |
| Panel | Unpacking | Stash accepts Unpack and the move changed something |
| Unpacking | Panel | The sequence ends, or the panel closes (then Walking) |
| Panel | Walking | Back, a close-only action (Interact, Open Pack; R10.4), or a storm removed the panel's piece (R12) |
| Any but Menu | Frozen | Session & Authority's frozen flag (open panels close, Input) |
| Frozen | Walking or Building | The flag clears |
| Any | Menu | Pause menu or a dialog opens |
| Menu | Previous mode | It closes |

Notices and statements have their own small life, independent of mode:

| Item | States |
|---|---|
| Notice card | Waiting → Showing (F2's time) → Leaving; a fourth waiting card drops the oldest waiting |
| Statement | Waiting (panel, Frozen or unpacking) → Showing (locked for `statement_min_read_s`) → Dismissable → Gone (Interact or Back, or F6's time); kept in the home pack panel by kind |

### Interactions with Other Systems

| System | Direction | What flows | Owner of the interface |
|---|---|---|---|
| Session & Authority (2) | In | Published state and change lists with revision; refusal reasons; "Saving…" (its F5); failed-save notices; frozen flag; pause | Session & Authority owns what is published |
| Input (3) | In / Out | In: active context, binding display names, busy events, hold progress. Out: panel open or closed, build mode (Input's R4 inputs) | Input owns contexts and the busy trigger; this system owns how they look |
| Game Data & Tuning (1) | In | Display view by id (names, icons, tier marks); `tuning.home_hud` | GDT owns the format |
| Ore & Item Economy (4) | In | Container contents, worth (F5), refusal reasons (`no_room`, `not_enough`, `cant_go_there`, `not_empty`) | Economy |
| Home Valley (5) | In | Building ground outline from the layout record (shown in Build) | Home Valley |
| Player Controller (6) | In | View ray (for the prompt's target, through each owner); "Unstuck" notice | Player Controller |
| Save & Load (7) | In | The abandoned-run notice text and when it is due | Save & Load |
| Pack (8) | In | Pack box data (worth, fill); pack panel contents; hints | Pack defines, this system places |
| Tools & Gear (9) | In | Slot contents, equipped index, Equipping state (hotbar) | Tools & Gear |
| Gathering (10) | In | Target valid and in range; result and refusal lines; `result_text_s` | Gathering |
| Building (11) | In / Out | In: piece catalog and costs, ghost fit and reason, damaged count, repair cost, have counts from cost sources. Out: chosen piece type and rotation (Presentation), TryPlace, TryRemove, TryRepairAll through Building's Presentation code | Building owns the rules |
| Stash (12) | In / Out | In: panel data, shelter line, unpacking sequence timing (F2). Out: Move, Unpack requests through Stash's Presentation code | Stash |
| Crafting (13) | In / Out | In: known recipes, have / need, output destination. Out: Craft requests | Crafting |
| Storms (14) | In | Forecast state, countdown, strength, preview line and detail, notices, aftermath statement | Storms owns content; this system owns look |
| Run Flow (22) | Out (Milestone B) | The forecast block, reused large on Run Flow's launch prompt; arrival statements ordering | Run Flow owns the launch prompt screen |
| Run HUD (24) | Shared | The forecast block, hotbar, pack box and feedback-line rules are one component set used by both HUDs | This system defines them first; Run HUD places them on runs |
| Accessibility & Options (29), Menus & Settings (27) | Out | UI scale and reduced-motion settings applied here | Those systems own the settings screens |
| Audio (26), Visual Feedback & Lighting (25) | Out | UI events (panel open and close, focus move, count-up pops, forecast cue) | Presentation |

## Formulas

Specialist lens applied (systems-designer, `lens-systems-designer.md`,
in-session): every variable was run at its minimum, its maximum and 0. The
HUD has no economy, so no feedback loop exists; the formulas are timing and
size rules a tester can measure. Values are in `tuning.home_hud` (Game Data &
Tuning) unless a row says another system owns them.

### F1. Text size

The text_size formula is defined as:

`text_px = round(design_px × ui_scale × screen_h / 1080)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| design_px | int, `px` | 16 to 48 | data file (`tuning.home_hud`: labels 16, values 22, worth 32) | The size at 1080p and scale 1; the art bible's three sizes |
| ui_scale | float, `multiplier` | 1.0 to 2.0 | player setting (Accessibility & Options; MVP default 1.0) | The player's UI scale |
| screen_h | int, `px` | 720 to 2160 | engine (window height) | Window height in pixels |
| text_px | int, `px` | 11 to 192 | calculated | Rendered text height |

**Output Range:** labels 16 px, values 22 px, worth 32 px at 1080p and scale 1;
twice that at scale 2.0. At 720p everything is two-thirds the pixels and the
same size on screen. **Floor:** a CI check refuses any `design_px` below
`text_floor_px` (16): the art bible's "never smaller than 16 px at 1080p",
which F1 then holds at every resolution. `ui_scale` has no value below 1.0, so
the player cannot break the floor. At 0, no input is possible (`screen_h` is
never 0; the window has a minimum size).
**Example:** a label at 1440p and scale 1.5: round(16 × 1.5 × 1440 / 1080) =
32 px.

### F2. How long a message stays

The message_time formula is defined as:

`t_msg = clamp(msg_base_s + words × msg_per_word_s, msg_min_s, msg_max_s)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| words | int, `count` | 0 and up (held by the clamp; 17 or more words all give `msg_max_s` at defaults) | calculated (words in the shown text, after localisation; for a language written without spaces, the localisation table supplies the string's reading-length count) | Length of the message |
| msg_base_s | float, `s` | 0.5 to 1.5 | data file | Time to notice the line (0.8) |
| msg_per_word_s | float, `s` | 0.15 to 0.4 | data file | Reading time per word (0.25, about 240 words a minute) |
| msg_min_s | float, `s` | 1.5 to 3 | data file | Shortest time on screen (1.5; the floor in Input's busy-cue paragraph; Pack's "about 1.5 s") |
| msg_max_s | float, `s` | 3 to 8 | data file | Longest time on screen (5) |
| t_msg | float, `s` | `msg_min_s` to `msg_max_s` | calculated | Time a feedback-line message stays |
| t_card | float, `s` | `max(msg_min_s, notice_min_s)` to `max(msg_max_s, notice_min_s)` | calculated | Time a notice card stays |

Notice cards use `t_card = max(t_msg, notice_min_s)` with `notice_min_s` 3,
since they come without a press the player is watching for.

**Output Range:** feedback line 1.5 s to 5 s; cards 3 s to 5 s at defaults (1.5
s to 8 s at the knob extremes, `notice_min_s` up to 6 and `msg_max_s` up to 8). 0 words gives `msg_min_s`; 30 words would give
8.3 s and is held at 5 (such text belongs in a statement, not a line).
**Example:** "Not enough sticks" (3 words): 0.8 + 0.75 = 1.55 s. "Stash full:
some left in the pack" (7 words): 2.55 s. "Storm on the way" as a card:
max(1.8, 3) = 3 s.

### F3. Pack box idle fade

The idle_fade formula is defined as:

`alpha = 1` if `t_idle ≤ pack_idle_s`; else `max(0, 1 − (t_idle − pack_idle_s) / fade_s)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| t_idle | float, `s` | 0 to unbounded | calculated (time since the pack's contents last changed, the pack panel last closed, or Build was entered) | Idle time; held at 0 while in Build |
| pack_idle_s | float, `s` | 2 to 30 | data file | Time fully shown after a change (6) |
| fade_s | float, `s` | 0.1 to 2 | data file | Fade-out length, shared with F4 (0.5) |
| alpha | float, `share` | 0 to 1 | calculated | Opacity of the pack box |

**Output Range:** 1 for the first 6 s, falling to 0 over the next 0.5 s; any
change sets `t_idle` to 0 and the box is shown at once (no fade-in: the gain
must be seen at the moment it happens, art bible, Section 7). `fade_s` has no
0 (division): its minimum is 0.1. The art bible's designer decision (pack box
fades when idle) applies at home as on runs; the Run HUD owns the run's values.
**Example:** a gather at t = 0; at t = 6.25 s the box is at alpha 0.5; at 6.5 s
it is gone.

### F4. Control-hint strip fade (on foot only)

The hint_fade formula is defined as:

`alpha = 1` if `t_ctx ≤ hint_fade_s` or the mode is not Walking; else `max(0, 1 − (t_ctx − hint_fade_s) / fade_s)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| t_ctx | float, `s` | 0 to unbounded | calculated (time since the context, the equipped tool, the prompt or a binding last changed) | Time since the hints last had news |
| hint_fade_s | float, `s` | 3 to 60 | data file | Time the strip stays on foot (6) |
| fade_s | float, `s` | 0.1 to 2 | data file (shared with F3) | Fade-out length (0.5) |
| alpha | float, `share` | 0 to 1 | calculated | Opacity of the hint strip |

**Output Range:** always 1 in Build, panels, Frozen and Menu; on foot, 1 for
6 s after any news, then gone in 0.5 s. A prompt appearing counts as news, so
the key for a newly targeted stash is always shown.
**Example:** the player leaves a panel at t = 0 and walks: the strip is gone
at 6.5 s; aiming at a gather spot at 10 s brings it back.

### F5. Countdown shown

The countdown formula is defined as:

`s = ceil((nextStormAtMs − playTimeMs) / 1000)`; when `s ≥ 1`, shown as `floor(s / 60)` ":" `two digits of (s mod 60)`; when `s ≤ 0`, shown as the word "Due"

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| nextStormAtMs | int, `ms` | play time | calculated (Storms, R2) | When the next storm is due |
| playTimeMs | int, `ms` | play time | calculated (Storms, R1) | The storm clock |
| s | int, `s` | ≤ 0 to `interval_max_s` (4,200 at default; the knob's maximum is 10,800) | calculated | Whole seconds left, rounded up |

**Output Range:** "70:00" at the default `interval_max_s` (4,200 s; up to
"180:00" at the knob's maximum, so the field fits three-digit minutes) down to
"0:01". Rounding up means the countdown never shows "0:00" while the storm is
still pending; the tick that reaches 0 resolves it (Storms, R6) and the next
storm is shown at once. **Due:** when the storm's time has come but it has not
resolved yet (Storms holds a storm due during a run launch until the run
ends; after a crash restore, before Storms' first tick), `s ≤ 0` and the
readout is "Due", never "0:00" or a negative time. **Passed** (run only,
Storms R4): once the storm comes due during a run, the run HUD drops the
countdown and shows "Storm hit home, Strong: see on return" (the strength
word as drawn) with the pips until the run ends. Minutes are not padded
("9:05"); hours are never shown, so the readout keeps one shape. The clock is play time, so the countdown stops in menus and
while paused (Storms, R1).
**Example:** 612,400 ms left: s = ceil(612.4) = 613 → "10:13", Clear. 600,000
ms left: s = 600 → "10:00", On the way (Storms, F4: within `warning_lead_s`).

### F6. How long a statement stays

The statement_time formula is defined as:

`t_stmt = clamp(statement_base_s + lines × statement_per_line_s, statement_min_s, statement_max_s)`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| lines | int, `count` | 1 and up (held by the clamp) | calculated (lines in the whole statement after wrapping, including lines past the HUD's `statement_hud_lines` cap, so a long report stays long enough to open the pack panel for) | Length of the statement |
| statement_base_s | float, `s` | 2 to 8 | data file | Time to notice it (4) |
| statement_per_line_s | float, `s` | 1 to 4 | data file | Reading time per line (2) |
| statement_min_s | float, `s` | 6 to 20 | data file | Shortest time on screen (10; Storms' "or 10 s") |
| statement_max_s | float, `s` | 20 to 60 | data file | Longest (30) |
| t_stmt | float, `s` | `statement_min_s` to `statement_max_s` | calculated | Time before it leaves on its own |

Interact or Back dismisses it only after `statement_min_read_s` (2
s), and movement never does, so a player who is mid-stride does not lose it
unread; the last storm's statement
is kept in the home pack panel either way (R8).

**Output Range:** 10 s to 30 s. "The home held" (1 line): max(6, 10) = 10 s. A
storm that felled 12 pieces in 8 lines: 4 + 16 = 20 s. 20 lines: 44 s, held at
30 (the panel copy carries the rest).
**Example:** "While you were away: 2 walls damaged, 1 roof fell (fell after two
storms), 1 stash emptied (not under a roof)": 3 lines → 10 s.

## Edge Cases

Specialist lens applied (systems-designer, Section E checks, in-session).

- **If a storm resolves while a stash or workbench panel is open**: the panel
  redraws from the change list; if its piece fell, it closes with Stash's or
  Crafting's storm notice card (R12). An emptied stash stays open, empty, with
  "Not sheltered".
- **If a storm resolves during the unpacking sequence**: the sequence ends at
  once and the panel redraws to the stash's real contents (R10.5); the model
  is the truth, the show is not.
- **If the aftermath statement is due while a panel is open**: it waits and
  shows when the panel closes (statements sit in the lower third, behind
  panels). Its F6 timer starts when it shows.
- **If two statements are due at once** (an abandoned run whose end resolved a
  storm): the abandoned-run notice first, then the storm statement (R8). More
  than two queue by kind first, then in the order they were raised.
- **If a statement is due during Frozen** (Ending Run or Resolving, Session &
  Authority): it waits and shows when Frozen ends; its F6 timer starts then.
- **If the player walks, looks or uses a tool while a statement shows**: it
  stays; only Interact or Back (after `statement_min_read_s`) or F6's
  time removes it (R8).
- **If a statement is longer than `statement_hud_lines`**: the HUD shows the
  first lines and "+n more · in your pack"; the home pack panel holds it all.
- **If the pause menu opens while a statement, card or message shows**: the
  HUD clock is suspended (R15.1); each resumes with the time it had left.
- **If the storm is due but has not resolved** (held during a run launch, or
  just after a crash restore): the countdown reads "Due" (F5).
- **If "Storm on the way" begins during the unpacking sequence**: the card
  waits at the front of the queue and shows, with its cue, when the sequence
  ends (R7); the forecast block shows the warning as soon as it reappears.
- **If more than `notice_queue_max` notice cards are waiting**: the oldest
  waiting card is dropped, never the one showing (R7). The forecast warning
  is never lost this way: the forecast block itself carries "On the way".
- **If the preview line is longer than the space under the forecast**: it is
  cut by fit, not by a fixed item count (designer, 2026-12-01, ADR-0009
  choice D): items are added in severity order while the line fits, then it
  is cut at the last whole item with "· +n more" ("2 walls will fall · +2
  more"); the full detail is in the home pack panel and the Repair panel. The
  HUD cuts in the order Storms gives in its HUD form, sorted by severity
  (Storms R5), so the cut never hides the worst.
- **If a material count or worth exceeds the field**: the capped fields (pack
  worth, stash worth, slot counts, each side of have / need, build bar counts)
  are sized for the widest locale form of "999,999+" in fixed-width digits;
  beyond 999,999 they show "999,999+" in the game language's grouping. No MVP value
  comes near it (a full stash is about 16 hauls, Stash F1). The HUD preview
  line carries no worth (R3).
- **If the UI scale is 2.0 on a 1280 × 720 window**: the build bar scrolls
  (R9); a panel's columns stack vertically and scroll inside the frame; the
  forecast and the preview line keep their place and cut by the rule above.
  Nothing overlaps the crosshair.
- **If the window is resized or moved to another display**: layout and F1 are
  recomputed in the next frame; no element is lost off the safe area.
- **If an action has no binding** (Pause / Back's P removed; a key unbound in
  a development build): the hint strip and prompt show "Unbound" in place of
  the key, never an empty space; Escape and Enter are always bound (Input, R7).
- **If the player rebinds a key while a prompt shows** (development build in
  the MVP): the prompt and hints redraw in the same frame (Input, UI
  Requirements 1).
- **If a refusal is repeated within `repeat_merge_s`** (holding a key that
  auto-sends, or spamming Place on a refused ghost): one line, its timer
  restarted (R6.3).
- **If the player holds a key through the unpacking sequence and it is Back
  or a close-only action**: those close the panel (ending the show); every
  other Panel button action runs it fast. A control that was already down when
  Unpack was accepted (Enter itself) counts only after release, by the HUD's
  own record of held controls (R11; Input's latch covers context changes
  only).
- **If the pack holds only canisters when a stash opens**: focus does not
  start on Unpack (Stash, R5: nothing would move); it starts on the first
  stash slot.
- **If a gather result and a refusal arrive in the same frame**: the later one
  in the change order is shown (R6.1); both are logged in development builds.
- **If the player has no tools**: the hotbar shows the numbers 1 to 3 only;
  the hammer hint (R5) does not appear.
- **If Building's damaged count changes while the Repair panel is open** (a
  storm): the panel redraws; if the cost is now unaffordable the Repair button
  stays enabled and a press gets "Not enough [item]" on the message line (the
  owner decides, R2). When nothing is damaged any more, the button disables
  and focus moves off it (R10.3).
- **If focus is on a slot whose stack moves away**: focus stays on that slot
  position (R10.3).
- **If the session freezes with a panel open**: Input closes the panel; the
  HUD enters Frozen (R13). An unpacking show ends at once.
- **If a statement is showing when Build is entered or a panel opens**: a
  statement stays over Build; a panel hides it until it closes, and its timer
  pauses meanwhile.
- **If localised text is longer than its field** (30% room exceeded): panel
  text wraps to two lines; HUD lines (prompt, feedback line, preview line) cut
  with "…" and the full text is in the panel or detail view. A CI check lists
  every string over its field at 1080p and scale 1 for each shipped language;
  it needs each field's width from the UX specs and the chosen typeface
  (Open Questions, 5), and runs once both exist.
- **If storms are reduced in Accessibility & Options' reduced weather option**:
  the forecast block, its preview and the statement are never hidden or made
  smaller (Storms, UI Requirements).

## Dependencies

### Upstream (this system depends on)

| System | Hard / Soft | What this system needs | Status |
|---|---|---|---|
| Session & Authority (2) | Hard | Published state, change lists, refusal reasons, "Saving…", failed-save notices, frozen flag | Approved |
| Input (3) | Hard | Contexts, binding display names, busy events, hold progress; Panel context covering the Repair panel (Open Questions, 1) | Approved |
| Game Data & Tuning (1) | Hard | Display view by id; `tuning.home_hud` | Approved |
| Ore & Item Economy (4) | Hard | Contents, worth, refusal reasons | Approved |
| Building (11) | Hard | Catalog and costs, ghost fit and reason, damaged count and repair cost, have counts | Designed |
| Storms (14) | Hard | Forecast, preview line and detail, notices, statements | Designed |
| Stash (12) | Hard | Panel data, shelter line, unpacking timing (with R5's revision to "held to run fast") | Designed |
| Crafting (13) | Hard | Recipes, have / need, destination | Designed |
| Gathering (10) | Hard | Target and range, result lines, `result_text_s` | Designed |
| Pack (8) | Hard | Pack box and pack panel data, hints | Designed |
| Tools & Gear (9) | Hard | Hotbar data | Designed |
| Player Controller (6) | Soft | View ray (through owners), "Unstuck" notice | Approved |
| Home Valley (5) | Soft | Building ground outline | Designed |
| Save & Load (7) | Soft | Abandoned-run notice text and timing | Designed |
| Run Flow (22) | Soft (Milestone B) | Arrival after a run; uses the forecast block on its launch prompt | Approved |

The systems index (Depends On re-derived 2026-11-30) lists this doc's Hard
upstream rows, matching; Soft rows are kept here only.

### Downstream (systems that depend on this one)

| System | Hard / Soft | What it needs from this system |
|---|---|---|
| Run HUD (24) | Hard | The shared components: forecast block, hotbar, pack box, feedback line rules, F1 to F2 |
| Run Flow (22) | Soft | The forecast block at large size for the launch prompt |
| First-Run Guidance (28) | Soft | Places to anchor tips (prompt, hint strip, forecast) |
| Accessibility & Options (29) | Soft | UI scale (F1) and reduced-motion hooks applied here |
| Menus & Settings (27) | Soft | The slate panel frame and focus rules (R10), shared |

Every hard upstream doc names this system in its own Dependencies table
(checked 2026-11-28: Building, Storms, Stash, Crafting, Gathering, Pack,
Tools & Gear, Input, Session & Authority, Economy, Game Data & Tuning).

## Tuning Knobs

### This system's tuning set: `tuning.home_hud`

| Knob | Type | Default | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `design_px.label` | int | 16 | 16 | 24 | 1 | px | live | (16 is the floor; CI refuses less) | Labels crowd panels | Art bible floor |
| `design_px.value` | int | 22 | 16 | 32 | 1 | px | live | Values blur into labels | Rows grow, fewer fit | One step above labels |
| `design_px.worth` | int | 32 | 22 | 48 | 1 | px | live | Worth stops being the largest text (Pillar 1) | The number crowds the box | Art bible: worth is the largest text |
| `msg_base_s` | float | 0.8 | 0.5 | 1.5 | 0.1 | s | live | Lines missed | Lines linger after the next press | F2 |
| `msg_per_word_s` | float | 0.25 | 0.15 | 0.4 | 0.05 | s | live | Slow readers miss longer lines | Lines pile up | About 240 words a minute |
| `msg_min_s` | float | 1.5 | 1.5 | 3 | 0.1 | s | live | (1.5 is Input's floor) | Short lines hang around | Input's busy-cue floor; Pack's hints |
| `msg_max_s` | float | 5 | 3 | 8 | 0.5 | s | live | Long lines cut before read | The line blocks the next | Longer text is a statement |
| `notice_min_s` | float | 3 | 2 | 6 | 0.5 | s | live | "Storm on the way" missed | Cards back up | Unprompted messages need longer |
| `notice_queue_max` | int | 3 | 1 | 6 | 1 | count | live | Notices lost in a burst | Stale notices play long after | A storm plus two others |
| `pack_idle_s` | float | 6 | 2 | 30 | 1 | s | live | The box blinks out mid-glance | The box never leaves (art view lost) | F3 |
| `fade_s` | float | 0.5 | 0.1 | 2 | 0.1 | s | live | Pops out | Ghosting | F3, F4 |
| `hint_fade_s` | float | 6 | 3 | 60 | 1 | s | live | New players lose the keys | Strip always on (art view lost) | F4; First-Run Guidance may raise it |
| `statement_base_s` | float | 4 | 2 | 8 | 0.5 | s | live | — | — | F6 (the min usually wins) |
| `statement_per_line_s` | float | 2 | 1 | 4 | 0.5 | s | live | Long reports leave unread | Short ones linger | F6 |
| `statement_min_s` | float | 10 | 6 | 20 | 1 | s | live | Losses missed (Pillar 3 needs them read) | — | Storms' "or 10 s" |
| `statement_max_s` | float | 30 | 20 | 60 | 5 | s | live | Long reports cut | A report sits for a minute | The panel copy holds the rest |
| `statement_min_read_s` | float | 2 | 1 | 5 | 0.5 | s | live | A quick Interact or Back dismisses it unread | Players feel stuck with it | F6 |
| `statement_hud_lines` | int | 4 | 2 | 8 | 1 | lines | live | Reports are mostly "+n more" | A report covers the crosshair at scale 2.0 on 720p | Four lines fit the lower third at scale 2.0 on 720p (R8) |
| `busy_show_s` | float | 1.5 | 1.5 | 3 | 0.1 | s | live | (1.5 is Input's floor) | The cue outlasts the wait | Input's busy-cue paragraph |
| `unpack_fast_mult` | float | 4 | 2 | 8 | 0.5 | multiplier | live | Holding hardly helps (a wait) | It is a skip in all but name | Art bible: held runs fast, never skipped |
| `world_dim` | float | 0.3 | 0 | 0.6 | 0.05 | share | live | Panel text competes with the bright valley | The home disappears behind a panel | Slate panel already gives contrast |
| `text_floor_px` | int | 16 | 16 | 16 | — | px | restart | — | — | Fixed by the art bible; a CI constant, not a knob |

**Interacting knobs:** `msg_min_s` and `notice_min_s` both bound F2 (the
larger wins for cards); at defaults `statement_min_s` decides F6 for
statements of 3 lines or fewer, making `statement_base_s` inert there;
`fade_s` is shared by F3 and F4.

**Constraints** (Game Data & Tuning refuses a load that breaks one):
`msg_min_s ≤ msg_max_s`; `statement_min_s ≤ statement_max_s` (the ranges now
guarantee it: 20 ≤ 20); `statement_min_read_s < statement_min_s`;
`design_px.label ≤ design_px.value < design_px.worth` (worth stays the largest
text).

### Knobs owned elsewhere (pointed to, not duplicated)

- `result_text_s` (Gathering): how long a gather result stays.
- `warning_lead_s`, `storm_show_s` (Storms): when "On the way" starts; how long
  the storm show lasts before the statement.
- `unpack_step_s`, `unpack_max_s` (Stash, F2): the count-up's length.
- `busy_cue_interval_s` (Input): how often the busy cue can fire.
- UI scale and reduced motion (Accessibility & Options): player settings.
- Repeats within a second show once (Session & Authority, UI Requirements 1):
  `repeat_merge_s` is that rule's 1 s, not a knob here.
- `cost_stash_range_m` (Building): the range of stashes counted in the build
  bar's have counts.
- `interval_max_s` (Storms): sets the widest countdown (F5).

## Visual/Audio Requirements

Specialist lens applied (art-director, `lens-specialists.md`; art bible
Sections 1 to 4 and 7 read by heading).

**Art bible principles that apply** (cited by name): "Home is the display, the
screen is the label" (Section 7, home screens); the UI palette (Section 4:
cream text on the slate panel `#1E2029`, amber only for haul and pack value,
magenta only for warnings, teal never as UI chrome, flat with no gloss
"because gloss belongs to ore"); triangles and chevrons only on warnings
(Section 3); one rounded humanist sans-serif, fixed-width digits, three sizes
(Section 7, typography); "Calm and short" motion (Section 7).

| Event | Visual | Audio | Owner of the content |
|---|---|---|---|
| Forecast Clear | Cream glyph, countdown, cream pips, word | None | Storms |
| Forecast enters On the way | Glyph turns magenta with the warning triangle added (Storms R4); "Storm on the way" card slides in, slow pulse (≤ 2 per s, first 3 s only) | Storms' cue, once (Audio) | Storms |
| Preview line changes | The line cross-fades over 0.15 s; no bounce | None | Storms |
| Prompt appears | Cream rim at the crosshair; key and verb | None (the target's own highlight belongs to its owner) | This doc |
| Feedback line | Cream text on a slim slate strip; fades out over `fade_s` | Owner's sound only (pick, refusal tick) | Owners |
| Notice card | Slides down 0.2 s, stays (F2), slides up | A soft tick (Audio) | Owners |
| Statement | Grey text on slate, no icon, no colour; the grey holds at least 4.5:1 contrast against `#1E2029` | None (the storm or death already sounded) | Storms, Save & Load |
| Build bar choice moves | Outline and raise move in one frame | A soft click per step | This doc |
| Ghost refused | Grey dashed ghost with a cross (Building) and the reason on the line | Building's | Building |
| Panel opens / closes | Frame scales from 96% to 100% and fades in over 0.12 s; the slate dim element fades to opacity `world_dim` over the same 0.12 s | Soft open / close sounds (Audio) | This doc |
| Focus moves | Cream rim and a shape change (a corner notch) move at once | A quiet tick | This doc |
| Unpacking | Everything else hides except the forecast, which dims; each ore flies from the pack column to the total with a small pop; the total counts up in fixed-width digits | One pop per ore, pitch rising slightly with the count (Audio) | Stash (timing), this doc (look) |
| Craft accepted | The output icon pops once in the right column; the item also appears on the bench in the world (Crafting) | Crafting's | Crafting |
| Repair accepted | The panel closes; pieces snap straight in the world (Building) | Building's | Building |
| Busy | Hourglass outline icon and "One moment…" on slate | None | Input (trigger) |
| Saving… | Small cream text, bottom left, with a slow three-dot cycle | None | Session & Authority |

**Constraints:** no gloss, gradients or facets on any UI element; amber
appears only in the pack box's worth and the stash worth; magenta only on the
forecast warning; red never; no animation longer than 0.25 s except the
unpacking sequence and the storm card's pulse; reduced motion
(Accessibility & Options) removes the slide, scale and pulse and keeps every
change of state; in the unpacking sequence it removes the ore fly-in and the
total ticks up in place, keeping its length and pops.

> 📌 **Asset Spec** — Visual/Audio requirements are defined. After the art
> bible is approved, run `/asset-spec system:home-hud-and-panels` to produce
> per-asset visual descriptions, dimensions, and generation prompts from this
> section.

## Game Feel

- **Same-frame feedback.** A press that the HUD can answer locally (focus
  move, build bar choice, panel close) shows its result in the frame of the
  press. A request answered by the host (Place, Move, Craft, Unpack, Repair)
  shows its result in the frame the change list or refusal arrives; in solo
  this is the same frame or the next (Session & Authority, in-process host).
  No input is ever ignored without a visible answer.
- **Panels open in one beat.** A panel is readable within 0.12 s of the owner
  accepting it (its open animation), and closes in 0.08 s. Opening and closing
  never block input: Back during the open animation closes it.
- **Nothing makes the player wait** except the unpacking sequence, which is
  the reward and runs fast while held (at most `unpack_max_s` / 
  `unpack_fast_mult` = 1 s held).
- **Stable anchors.** The forecast never moves, never changes size, and the
  countdown's digits do not jitter (fixed width). Elements appear and leave
  in place; nothing slides across the crosshair.
- **Weight of the count-up.** One pop per ore, the total ticking in step:
  the same feel as the run's pack box (art bible: "the same small pop per
  ore"), so home and run share one reward language.
- **Performance budget.** No GC allocation from home UI on any frame where no
  displayed text changes; a text change (a countdown tick included) allocates
  only through UI Toolkit's text regeneration, and text is written only when
  its displayed value changes (R15.2, revised 2026-12-01): this is binding and
  tested. Main-thread time, at
  most 0.5 ms per frame with a panel open and at most 2 ms in a panel's first
  frame (panels are built once, R15.4), is an advisory target until first measured on
  the reference machine (ADR-0007). Measured with the profiler in
  a development build.
- **Feel targets to playtest** (not automated): a player can tell whether the
  home is safe from one glance at the forecast; a player can craft a basic
  drill from opening the bench in under 5 s; the unpacking moment feels like a
  payoff on the tenth run of an evening.

## UI Requirements

This whole document is UI. The screens and HUD elements it contributes, each
to get a UX spec before epics:

1. **Home HUD** (`design/ux/hud.md`, shared with the Run HUD): the layout of
   R1; forecast block and preview line; prompt and feedback line; hotbar; pack
   box; hint strip and save status; notice cards; statements; busy cue.
2. **Build bar and ghost feedback** (`design/ux/build-mode.md`): R9, Building's
   reason words, the Remove hold ring, the build ground outline.
3. **Panel frame and focus rules** (`design/ux/interaction-patterns.md`):
   R10, shared by every panel and by Menus & Settings; the interaction prompt
   pattern (R4) shared with Pack's pick-up on runs.
4. **Stash panel and the unpacking sequence** (`design/ux/stash-panel.md`).
5. **Workbench panel** (`design/ux/workbench-panel.md`).
6. **Home pack panel with Next storm** and **Repair panel**
   (`design/ux/home-pack-and-repair.md`).
7. **Failed-save dialog at home** (Session & Authority's wording), in the
   Menu context.
8. **Building's strings and states** (from Building's 2026-11-29 review), for
   specs 2 and 6: the ghost states fits, can't afford (cream, cost line
   greyed) and refused; the refusal detail lines under "Nothing holds it up"
   ("Needs a wall below", "Needs a floor", "Needs a wall"); "Fixes N of M" on
   the Repair panel when the sources cannot pay for every damaged piece;
   "Home ready" / "Home not ready" in those words where Run Flow's launch
   prompt shows readiness (no HUD badge, decision 6); a hover outline (a
   pattern, not colour alone) on the piece Remove Piece targets; the ghost's
   **Upgrade** state (Building R6a) with "Stick piece not refunded"; the
   refusal **"Blocks the doorway"**; the Remove Piece refusal **"Empty it
   first"** on a stash that holds items (Building R6, Stash R9; decided
   2026-11-30 by the designer: never moved into the pack); the ghost's **"Not sheltered"** warning
   (not a refusal); and the arrival-point refusal "Keep the landing spot
   clear" (Home Valley R3).
9. **Strings decided 2026-11-29**, for specs 4 and 6 and Run Flow's launch
   prompt (which uses this frame): the home pack panel's **Discard** button
   (Pack R5a), with its message-line strings "Discarded [item] × [n]" and
   "Only rock, sticks and spare canisters can be discarded" (Pack R5a: the panel's message
   line, R10.2); "+N" beside the stash worth in the count-up (Stash R5); the
   launch prompt's warning-style line "N stashes are exposed and hold items",
   with the rack "N stashes and the hammer rack are exposed and hold items",
   the rack alone "The hammer rack is exposed and holds the hammer" (Stash
   R12, Run Flow R2; the rack added 2026-11-30, cross-GDD review C3),
   information only.
10. **Toggles, crosshair and hint strip** (from Input's and Player
    Controller's reviews, 2026-11-29), for spec 1: each toggled action shows
    whether it is on (a small marker by the hotbar for a latched Sprint, Use
    Tool and, from Tier 2b, Sneak, in a shape and word, not colour alone); the
    crosshair hides while the pack panel is open and scales with resolution
    (F1's `screen_h / 1080`); the hint strip is never below the accessibility
    floor below (F1's `text_floor_px`, 16 px at 1080p, with UI scale) and sits
    on the slate backing, which Accessibility & Options' Solid HUD backing
    makes opaque, so it stays readable over any sky or ground.

**Accessibility floor** (feeds `design/accessibility-requirements.md`, not yet
written): 16 px at 1080p and the UI scale setting (F1); never colour alone
(shapes, words, pips, ticks, crosses); keyboard reaches every element, the
mouse is never required; no flashing faster than twice a second; reduced
motion keeps every state change; prompts show the bound key by the player's
layout; statements are dismissable but kept for re-reading.

**Localisation:** every string through the localisation table with plural
forms ("+1 Stick", "+3 Sticks"; "1 wall will fall", "2 walls will fall"); 30%
room in every field; numbers grouped by the game's language (its string
table entries), not the Windows region, so a German Windows with the game in
English shows "1,250" (designer, 2026-12-01, ADR-0009 choice C); the
countdown is digits only. **The MVP ships in English only**; the tables are
ready for more languages and CI runs a pseudo-locale for the 30% room
(designer, 2026-12-01, ADR-0009 choice A).

> **📌 UX Flag — Home HUD & Panels**: This system has UI requirements. In
> Phase 4 (Pre-Production), run `/ux-design` to create a UX spec for each
> screen or HUD element listed above **before** writing epics. Stories that
> reference UI should cite `design/ux/[screen].md`, not the GDD directly.

## Cross-References

| This document references | Doc | What | Section here |
|---|---|---|---|
| Forecast, preview, notices, aftermath; `warning_lead_s`, `storm_show_s`, `interval_max_s` | [storms.md](storms.md) | R4 to R8, F4 | R3, R8, F5, F6 |
| Build bar, ghost reasons, Remove hold, Repair panel, damaged count, cost sources | [building.md](building.md) | R4, R6, R10, R11, UI Requirements | R5, R9, R11 |
| Stash panel, Unpack, unpacking sequence, storm messages | [stash.md](stash.md) | R3 to R5, R7, F2 | R10, R11, R12 |
| Workbench panel, recipes, destinations | [crafting.md](crafting.md) | R3 to R5 | R11 |
| Prompt, result line, `result_text_s` | [gathering.md](gathering.md) | R2, R3, R5 | R4, R6 |
| Pack box, pack panel, hints | [pack.md](pack.md) | R8, R9 | R1, R11 |
| Hotbar | [tools-and-gear.md](tools-and-gear.md) | R5, UI Requirements | R1 |
| Contexts, close-only, latch, busy cue floor, hint strip, key names | [input.md](input.md) | R2, R4 to R7, UI Requirements | R4, R10, R13, F4 |
| Published state, refusals, "Saving…", failed-save notices | [session-and-authority.md](session-and-authority.md) | UI Requirements 1 to 4, F5 | R2, R6, R13 |
| Display view by id | [game-data-and-tuning.md](game-data-and-tuning.md) | Display view | R2 |
| Worth, refusal reasons | [ore-and-item-economy.md](ore-and-item-economy.md) | F5, R6 | R2, R11 |
| Build ground outline | [home-valley.md](home-valley.md) | UI Requirements | R9 |
| "Unstuck" notice, view ray | [player-controller.md](player-controller.md) | R9 | R4, R7 |
| Abandoned-run notice | [save-and-load.md](save-and-load.md) | UI Requirements | R8 |
| UI palette, typography, home screens, the count-up decision | [art bible](../art/art-bible.md) | Sections 3, 4, 7 | R1, R11, Visual/Audio |
| Pillars 1, 2, 5; anti-pillars | [game-concept.md](game-concept.md) | Game Pillars | Player Fantasy, R1, R14 |

## Acceptance Criteria

Specialist lens applied (qa-lead, `lens-qa-lead.md`): every formula has a
criterion, and every rule except those listed after AC38; story type in italics (*Logic*: automated test; *UI*:
retained screenshot in `production/qa/evidence/`; *Integration*: test or
documented playtest).

1. **GIVEN** the player at home on foot, **WHEN** the HUD is captured, **THEN**
   it shows exactly the R1 elements in their places (forecast top centre, hotbar
   bottom centre, pack box bottom right, hint strip bottom left) and nothing
   else: no minimap, no home wealth total, no readiness badge. *(UI)*
2. **GIVEN** a test double for published state, **WHEN** the stash worth is
   published as 610, **THEN** the panel shows 610 and the HUD computes no worth
   itself (a stub Economy returning 999 changes the shown value to 999). *(Logic)*
3. **GIVEN** a storm 612.4 s away, normal, with the preview "Nothing will be
   lost", **WHEN** the HUD draws, **THEN** the forecast shows a cream glyph,
   "10:13", one filled pip, "Normal" and the preview line; **WHEN** it is
   600.0 s away, **THEN** the glyph is the magenta warning triangle and a
   "Storm on the way" card appears once, below the preview line, with the cue;
   the preview line has not moved. *(Logic: state and timing in PlayMode; UI:
   screenshot of both states)*
4. **GIVEN** a gather spot in range and the view ray on it, **WHEN** the frame
   draws, **THEN** "E  Gather" shows with the cream rim; **WHEN** the ray leaves
   it, **THEN** the prompt is gone in that frame; **GIVEN** Interact rebound to
   H in a development build, **THEN** the prompt reads "H  Gather". *(Logic + UI)*
5. **GIVEN** the hammer equipped with 3 damaged pieces, **WHEN** on foot,
   **THEN** the hint strip shows "Repair" with 3; with none damaged, "Nothing
   needs repair". *(UI)*
6. **GIVEN** a refused Place ("Not enough sticks"), **WHEN** the same refusal
   arrives 4 times within 1 s, **THEN** the feedback line shows it once and its
   timer restarts; **WHEN** a gather result arrives next, **THEN** it replaces
   the refusal at once. *(Logic)*
7. **GIVEN** five notice cards raised in one frame, **WHEN** they play,
   **THEN** the first shows, three wait, the second (oldest waiting) is
   dropped when the fifth arrives, and the third, fourth and fifth follow in
   order; none shows less than `notice_min_s`. *(Logic)*
8. **GIVEN** an aftermath statement of 3 lines, **WHEN** it shows, **THEN** a
   Interact at 1 s does not dismiss it, an Interact at exactly 2.0 s or later
   dismisses it and still performs its action, holding Move forward and
   turning with Look for its whole life never dismiss it, and untouched it
   leaves at 10 s; the home pack panel then shows it under "Last storm".
   *(Logic)*
9. **GIVEN** an abandoned run whose end resolved a storm, **WHEN** the player
   arrives home, **THEN** the abandoned-run notice shows first and the storm
   statement after it. *(Integration)*
10. **GIVEN** Build mode with the MVP piece catalog fixture and the player
    unable to afford `piece.wall.amber`, **WHEN** the bar is captured, **THEN**
    the chosen slot has the thick outline and raise, the amber wall shows a
    cross after each cost count it lacks, and the material counts at the right
    equal pack plus stashes within Building's `cost_stash_range_m`. *(Logic:
    counts and crosses; UI: screenshot)*
11. **GIVEN** Cycle Piece on the last slot, **WHEN** scrolled forward, **THEN**
    the choice wraps to the first slot, and Previous Piece on the first slot
    wraps to the last; at UI scale 2.0 on 1280 × 720 the bar
    scrolls to keep the chosen slot visible with cut-off arrows. *(UI)*
12. **GIVEN** a stash panel open, **WHEN** Navigate, Confirm, Quick Move and
    Back are used with no mouse, **THEN** every slot and button is reachable,
    focus is marked by rim and notch, and Back closes with no request sent.
    *(Logic + UI)*
13. **GIVEN** a stash panel open, **WHEN** a test double raises a change list
    that changes the stash's contents, **THEN** the rows redraw within the
    same frame. *(Logic)*
14. **GIVEN** a pack with 16 ore and the stash panel open, **WHEN** Unpack is
    accepted with Enter, **THEN** everything but the total, the flying ore and
    the forecast hides, the forecast stays visible but dimmed, and the total counts from old to new over
    Stash's F2 time (1.92 s, one pop every 0.12 s) while Enter stays held;
    **WHEN** Enter is released and Confirm pressed and held again, **THEN** the
    rest runs 4 times faster (a full held run is 0.48 s, as 8 pops 0.06 s
    apart under Stash's pop floor), it is never cut to the end at once, no
    press acts on the hidden panel, Back ends the show at once, and the
    forecast is visible again afterwards. *(Logic: PlayMode timing; UI:
    screenshot mid-sequence)*
15. **GIVEN** the workbench panel, **WHEN** opened with enough for the hammer
    but not the better drill, **THEN** the hammer is listed before the better
    drill, its inputs show "have / need" with ticks, and its destination reads
    "To your tool slots". *(UI)*
16. **GIVEN** the home pack panel, **WHEN** opened, **THEN** it shows the 16
    slots, worth, the tool slots, no drop control, and the Next storm column
    with the same detail as Storms' `Preview()` report, including the worth
    of each stash that would be emptied. *(Logic: contents; UI: screenshot)*
17. **GIVEN** the Repair panel with 2 rock / 8 stick needed and 1 rock and 8
    sticks held, **WHEN** drawn, **THEN** rock shows "1 / 2" without a tick and
    stick "8 / 8" with a tick and the line "This repair: [cost], fixes N of
    M"; with nothing damaged no panel opens and "Nothing needs repair" shows
    on the feedback line; with every piece payable the press repairs at once
    and "Repaired N" shows on the feedback line. *(UI)*
18. **GIVEN** a stash panel open on a stash whose piece falls in a storm,
    **WHEN** the change list arrives, **THEN** the panel closes and "The stash
    was lost in the storm" shows as a notice card; for an emptied, standing
    stash the panel stays open with empty rows. *(Integration with Storms)*
19. **GIVEN** a panel open, **WHEN** the session freezes for 0.3 s and the
    player presses E during it, **THEN** the panel closed in the frame the
    freeze began, the hourglass and "One moment…" show for 1.5 s (± 1 frame),
    the crosshair and prompts are hidden and the forecast stays. *(Logic +
    UI screenshot)*
20. **GIVEN** the UI palette asset, **WHEN** a test lists every colour token
    and its users, **THEN** no token has a red hue and the magenta token is
    used only by the forecast warning; a visual capture of every panel shows
    no gloss or gradient. *(Logic + UI)*
21. **F1. GIVEN** a label (16) at 1440p and scale 1.5, **THEN** it renders at
    32 px; at 1080p scale 1, 16 px; at 2160p scale 2.0, 64 px; a `design_px`
    of 15 fails the CI check. *(Logic)*
22. **F2. GIVEN** "Not enough sticks", **THEN** it stays 1.55 s; an empty
    string 1.5 s; a 30-word string 5 s; "Storm on the way" as a card 3 s.
    *(Logic)*
23. **F3. GIVEN** a gather at t = 0 on foot, **THEN** the pack box alpha is 1 at
    6.0 s, 0.5 at 6.25 s, 0 at 6.5 s, and 1 again in the frame of the next
    change; in Build it stays 1. *(Logic)*
24. **F4. GIVEN** the player leaves a panel at t = 0, **THEN** the hint strip is
    gone at 6.5 s on foot, returns in the frame a prompt appears, and never
    fades in Build or panels. *(Logic)*
25. **F5. GIVEN** 612,400 ms left, **THEN** "10:13"; 600,000 ms, "10:00";
    545,000 ms, "9:05"; 4,200,000 ms, "70:00"; 10,800,000 ms, "180:00"; 400
    ms, "0:01"; 0 ms and −5,000 ms (storm held, not yet resolved), "Due"; it
    never shows "0:00" or a negative time. *(Logic)*
26. **F6. GIVEN** 1, 8 and 20 lines, **THEN** a statement stays 10 s, 20 s and
    30 s. *(Logic)*
27. **GIVEN** the preview items "3 walls will fall", "1 stash will be
    emptied", "2 roofs damaged" and a fake text measurer giving each item 200
    px and the separator and "· +n more" 60 px, **WHEN** the cut function runs
    with 500 px available, **THEN** it returns "3 walls will fall · +2 more";
    with 1,000 px, all three items uncut. *(Logic, EditMode)*
28. **GIVEN** a panel open and no change lists for 300 frames, including
    countdown ticks, **WHEN** a ProfilerRecorder reads GC allocation in a
    development player, **THEN** every frame in which no displayed text
    changed allocates 0 bytes, HUD code allocates 0 bytes on every frame, and
    each label is written with a new string only when its displayed value
    changes (the countdown once per shown second); a frame that changed text
    may show allocation only from UI Toolkit's text regeneration (revised
    2026-12-01 after ADR-0009's U3 spike). *(Logic, PlayMode)* The 0.5 ms
    main-thread target is checked by profiler capture and is advisory until first measured on the reference machine (ADR-0007).
29. **GIVEN** pseudo-localisation at +30% length in every field, **WHEN** the CI
    string check runs at 1080p scale 1, **THEN** no field overflows; at +40%,
    panel text wraps to two lines and HUD lines end in "…". *(Logic; runs once
    field widths and the typeface exist, Open Questions 5)*
30. **GIVEN** reduced motion on, **WHEN** a panel opens and a storm card
    appears, **THEN** no slide, scale or pulse plays and both still show.
    *(UI)*
31. **R13. GIVEN** a save in progress, **THEN** the save status reads
    "Saving…" and the feedback line does not; **WHEN** a save fails, **THEN**
    "Unsaved changes" stays until a later save succeeds and the failed-save
    dialog shows Retry, Keep playing and Quit in the Menu context. *(Logic + UI)*
32. **R8. GIVEN** a storm statement due while the stash panel is open,
    **WHEN** the panel closes 20 s later, **THEN** the statement shows then
    with its full F6 time; **GIVEN** a statement showing for 4 s, **WHEN** a
    panel opens for 10 s and closes, **THEN** it returns with its remaining
    time. *(Logic)*
33. **R8. GIVEN** an aftermath statement of 8 lines with `statement_hud_lines`
    4, **WHEN** it shows, **THEN** the HUD shows 4 lines and "+4 more · in your
    pack", it stays 20 s, and the home pack panel shows all 8; **GIVEN** an
    abandoned-run notice and a storm aftermath, **THEN** the pack panel keeps
    both, each under its own heading. *(Logic + UI)*
34. **R11. GIVEN** the unpacking sequence playing, **WHEN** the storm resolves
    and empties that stash, **THEN** the show ends at once and the panel
    redraws to the stash's real contents; **WHEN** "Storm on the way" begins
    during a sequence, **THEN** its card shows only after the sequence ends,
    for its full time. *(Integration with Storms)*
35. **R6. GIVEN** a gather result and a refusal in the same frame, **THEN**
    the later one in change order is on the line; **GIVEN** Build with a
    refused ghost, **WHEN** a refused Place's message ends, **THEN** the
    ghost's reason returns with no timer, and clears in the frame the ghost
    fits. *(Logic)*
36. **R15. GIVEN** a notice card with 2 s left and a statement with 6 s left,
    **WHEN** the pause menu is open for 30 s, **THEN** both resume with 2 s and
    6 s left; the countdown has not moved. *(Logic)*
37. **R10. GIVEN** UI scale 2.0 on 1280 × 720, **WHEN** the stash panel opens,
    **THEN** its columns are tabs and Navigate past the edge switches tab;
    **WHEN** the mouse rests over a slot while Navigate moves focus, **THEN**
    the keyboard's focus is kept. *(Logic + UI)*
38. **Formulas. GIVEN** a `tuning.home_hud` file with `statement_min_read_s`
    12 and `statement_min_s` 10, or `design_px.value` 32 and
    `design_px.worth` 30, **WHEN** Game Data & Tuning loads it, **THEN** the
    load is refused naming the broken constraint. *(Logic)*

Rules with no criterion yet, to add when their UX specs are written
(recommended at the 2026-11-29 review, not blocking): R12's workbench
message, window resize, "Unbound" key text, reduced weather, R14's flash and
unrequested-panel rules, "999,999+", R6.2's gather-result timing, the
canisters-only focus start, closing a panel with Interact or Open Pack.

**Playtest questions** (not pass / fail): can a new player say whether the home
is safe after one glance at the forecast? Does the tenth unpacking still feel
like a reward?

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | **Closed (2026-11-29):** Input's context table now lists the Repair panel in Panel. Input's Panel context named "a stash, workbench or pack panel"; the Repair panel must be added so it is modal with the same close-only actions. | Input owner (ux-designer) | Next Input revision |
| 2 | **Closed (2026-11-29):** Stash R5 now says the sequence is held to run fast, never skipped. Stash R5 said "any key or click skips" the count-up; revised here (2026-11-28) to "held to run fast, never skipped" per the art bible's designer decision. Stash's own text is updated in the same commit; its review should confirm. | Stash, art-director | `/design-review stash.md` |
| 3 | ~~The systems index lists six dependencies; Session & Authority, Input, Game Data & Tuning, Economy, Pack and Tools & Gear also feed this system and name it. Add them to row 15's Depends On.~~ **Closed 2026-11-30:** row 15 lists every Hard upstream row. | producer (`/map-systems`) | Next systems-index update |
| 4 | Stash's Open Question 7 (a home-wide wealth total on the HUD) is answered **no** here (R1, Pillar 5); Stash should mark it answered. | Stash | `/design-review stash.md` |
| 5 | The typeface is not chosen (art bible, Section 7); F1's sizes assume a typical x-height and may move by one step. | art-director | Before the HUD UX spec |
| 6 | Whether the Run HUD shares exactly this feedback line and notice card system (likely), or needs a run-specific priority (oxygen warnings over refusals). | Run HUD (24) | Run HUD design doc |
| 7 | The launch prompt (Run Flow) uses the forecast block large; its layout and "home ready" wording belong to Run Flow. | Run Flow (22) | Run Flow design doc |
| 8 | **Closed (2026-11-30): answered by ADR-0007 (Accepted 2026-11-30), which names the reference machine; the 0.5 ms target stays advisory until first measured there in the first HUD story.** 0.5 ms of UI time per frame is a design target with no measurement yet and no named reference machine; it is advisory until technical-director names one (in `project.yaml`). UI Toolkit's cost with a 24-row panel must be measured in the first HUD story. **Machine decided 2026-11-30 by the designer: the designer's PC, the single reference machine named in ADR-0007 (Accepted 2026-11-30). The 0.5 ms target stays advisory until the budget is first measured on it in the first HUD story.** | technical-director, ui-programmer | First HUD story (measurement) |
| 9 | **Closed (2026-11-29):** Storms R5 now returns a HUD form with no worth, naming the stash, sorted by severity. Storms' `Preview()` text: the HUD line needs a form with **no worth figure** (R3), naming the stash instead ("1 stash will be emptied (by the workshop)"), and items **sorted by severity** (fall, emptied, damaged) so the "+n more" cut never hides the worst. Raised by the 2026-11-29 review; Storms' text is not edited from here. | Storms | Storms revision |
| 10 | **Closed (2026-11-29):** Input R5 now states the unpacking hold rule. Input: confirm the unpacking hold rule (any Panel button action except Back and close-only ones; controls held at the start count after release; presses consumed during the show), since Input's latch covers context changes only (R11). | Input owner (ux-designer) | Next Input revision |
| 11 | World markers on pieces that `Preview()` says would fall or be emptied (shown in Build and with the hammer) would deliver "the home tells you" fully; this is a new feature for Visual Feedback & Lighting / Storms, not this doc. | creative-director, Visual Feedback & Lighting | Designer decision |
| 12 | A notice log (dropped cards readable later), and an Accessibility & Options timing multiplier for F2 and F6 with a "hints always on" option. | ux-designer, Accessibility & Options | `design/accessibility-requirements.md` |
| 13 | UI Toolkit specifics this doc relies on (explicit focus graph and navigation events, text overflow, safe area, PanelSettings scale mode for F1, allocation-free text updates) are not in `docs/engine-reference/unity/modules/ui.md`; unity-ui-specialist should verify them for 6.3 before HUD stories. | unity-ui-specialist | Before HUD stories |
| 14 | **Closed (2026-11-29):** Farming's UI now shows fed on the launch prompt only. Farming's UI section asks for a fed icon on the home HUD; this doc now shows fed status on the launch prompt only (Later-tier additions). Farming should match. | Farming | Farming revision |

### Decisions taken on the designer's behalf (2026-11-28, autonomous mode)

1. Overview framed both ways (data views and player effect); no ADR cited.
2. Player Fantasy "Glance and go" (of three).
3. Control hints fade on foot only, always shown in Build and panels.
4. **The unpacking count-up runs fast while held and is never skipped**, per the
   art bible's designer decision; Stash revised to match. *Major.*
5. The forecast detail lives in the home pack panel and the Repair panel; no
   new key.
6. No "Home ready" badge; the preview line carries it.
7. No home-wide wealth total (answers Stash OQ7). *Major: shapes the HUD.*
8. Statements are not modal, dismissable after 2 s, kept for re-reading.
9. One feedback line, newest message wins.
10. The pack box fades at home as on runs (art bible's decision applied to
    home).

### Decisions taken at the design review (2026-11-29, autonomous mode, recommended options)

1. Statements are dismissed only by Confirm, Interact or Back (after 2 s)
   *(2026-12-01, designer: Interact or Back; Confirm is not live On Foot or in
   Build, Input R4)*;
   movement, look and other actions never dismiss. HUD shows at most 4 lines;
   the last statement of each kind is kept in the home pack panel.
2. No worth figure on the HUD preview line; worth stays in the Next storm
   detail (Pillar 5). Storms' text change is Open Questions, 9.
3. One HUD clock on unscaled real time, suspended in Menu and Paused (R15).
4. The countdown reads "Due" when the storm's time has passed but it has not
   resolved; its field fits three-digit minutes.
5. Fed status on the launch prompt only, no HUD icon.
6. Stacked panel columns become tabs; disabled buttons never take focus.
7. The world dim is a UI slate element, not a post-process step.
8. Zero per-frame allocation is binding; the 0.5 ms budget is advisory until first measured on the reference machine (ADR-0007).

### Designer decisions placed here (2026-11-29)

Owned by other docs; this doc only places them: the home pack panel's Discard
button (Pack R5a), the ghost's Upgrade state (Building R6a), "+N" in the
count-up (Stash R5) and the exposed-stash line on the launch prompt (Stash
R12).

### Decisions taken 2026-11-30 (designer's standing approval)

9. The storm aftermath statement words a cleared hammer rack as "The hammer
   rack was emptied: the hammer is lost" (R8), so the statement after a storm
   matches Storms R5's preview ("the hammer will be lost"); cross-GDD review,
   Info.

### Decisions taken 2026-12-01 (designer's standing approval)

10. Decision 8 (zero per-frame allocation) is reworded after ADR-0009's U3
    spike, which measured idle frames and same-string writes at 0 B but a
    realistic HUD at 384 B on 1 of 299 frames (IL2CPP) inside UI Toolkit's
    text regeneration: 0 B on any frame where no displayed text changes; text
    changes allocate only through the engine's text regeneration; text is
    written only when its displayed value changes (R15.2, Game Feel, AC 28).
    Still binding and tested.
