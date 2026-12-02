# Input

> **Status**: In Review (revision 4, 2026-11-29, after the fourth `/design-review`, verdict NEEDS REVISION; awaiting re-review)
> **Creative Director Review (CD-GDD-ALIGN)**: APPROVED 2026-11-27 (run in-session by `/design-system` as a checklist, no agent spawned; autonomous mode). Senior review in `/design-review` 2026-11-28: NEEDS REVISION; second `/design-review` 2026-11-28: NEEDS REVISION, rulings applied in revision 2; third `/design-review` 2026-11-29: NEEDS REVISION, rulings applied in revision 3; fourth `/design-review` 2026-11-29: NEEDS REVISION, rulings a to m applied in revision 4; see `design/gdd/reviews/input-review-log.md`
> **Author**: designer + Claude (design-system, autonomous mode)
> **Last Updated**: 2026-12-01 (UX conflict fixes, decided by the designer: R1 Click live in the Death screen as a latched snapshot read; the latch rule names the death-screen dismiss presses; R2 adds the Big Step slider modifier (Left Shift) in Menu; R4 Panel context includes the launch prompt, focus on Launch); 2026-12-01 (ADR-0009 sync, designer confirmed choice B: R4 gains a Death screen context (Confirm, Interact and Click dismiss; Pause / Back opens the pause menu); R1 names the pointer path (Point and Click through the UI module; Navigate and Confirm through Input's snapshot)); 2026-11-30 (cross-GDD review r3 W2: Home HUD & Panels and Run HUD downstream row Hard, matching their upstream rows); 2026-11-30 (gate-concern fixes, cross-GDD review r2: C4: Discard includes surplus canisters); 2026-11-29 (revision 4: stale cross-doc values fixed (AC38, AC42, F4 units, MVP Options list); UI actions, cursor capture, co-op focus loss, swap, shift-click modifier, arm gap and Disarm, default-set requirement; acceptance criteria 47 to 52)
> **Last Verified**: 2026-11-29
> **Implements Pillar**: Pillar 2 (Risk is a choice); accessibility floor (remappable input)

## Summary

Input turns keys, mouse and (later) gamepad into named actions such as Move,
Look, Use Tool, Interact and Place, decides which actions are live from the
context the player is in (on foot, building, a panel open, a menu), applies the
player's control settings, and lets every action be rebound. It never changes
game state: actions become requests or movement for the systems that own them.
Players feel it as controls that disappear, kept from the prototype that passed
its tension retest, and (from Vertical Slice, when the settings screens arrive)
as a game they can play with keys and settings of their own choice.

> **Quick reference** — Layer: `Foundation` · Priority: `MVP` · Key deps: `Game Data & Tuning`; `Session & Authority` (soft) · Category: `Core`

## Overview

Input turns what the player's hands do (keys, mouse buttons, mouse movement,
the scroll wheel, and later a gamepad) into named *actions*: Move, Look,
Sprint, Use Tool, Interact, Place, Rotate, Pause and the rest. Every other
system listens for actions, never for keys, so any action can be rebound and a
gamepad can be added without touching a rule. Input also decides which actions
are live at any moment, from the *context* the player is in (walking around,
building, a stash panel open, the pause menu), so the same key can mean
"interact" on foot and something else in a menu without the two ever firing
together. It applies the player's own control settings (sensitivity, invert,
hold or toggle sprint) and releases every held action when the game loses
focus, so nothing sticks. In the MVP the pause menu's Options page offers
mouse sensitivity, invert vertical look and the Sprint and Use Tool
hold-or-toggle modes (Menus & Settings R4); keyboard look speed and the
bindings arrive with Menus & Settings at Vertical Slice, and until then only
development builds can set them (Open Questions 6). Input sits in the Presentation layer (ADR-0001): it
never changes game state. A pressed action becomes a request to Session &
Authority, or movement handed to Player Controller, and the rules decide what
happens. Without this system every feature would read keys directly, rebinding
would be impossible, and the accessibility floor the project holds to
(remappable input, nothing that needs a fast double press) would have no home.

## Player Fantasy

**Indirect: the player feels the controls disappear.**

**The controls disappear.** The moment this system serves comes about ten
minutes into a run: the pack is nearly full, a burrower rears up, and the
player's hands sprint, turn and drill without a thought about which key does
what. The prototype's tension retest passed with these same basic controls
(WASD, mouse, hold to drill, Shift to sprint), so the Unity build keeps them.
Pillar 2 says *"Danger is always readable"*; a player who is fighting the
controls cannot read anything. Input succeeds when nobody notices it.

**Your hands, your keys** (supporting). Every action can be rebound, sprint
can be a toggle instead of a hold, nothing needs a quick double press, and a
keyboard-only player can look around with the arrow keys. A player who cannot
use the defaults still gets the same game. Rebinding and the control settings
reach players with Menus & Settings at Vertical Slice; the MVP ships the
defaults, mouse sensitivity, invert vertical look and the Sprint and Use Tool
toggles on the pause menu's Options page (Menus & Settings R4), no double
presses and keyboard-only play, and records the missing rebinding screen and
keyboard look speed as a gap (Open Questions 6).

What this asks of the rest of the design: every feature names actions, not
keys; no rule depends on how fast the player can press something unless the
design doc says that speed is the point; and every destructive action (removing
a built piece) asks for a deliberate hold, not a tap.

## Detailed Design

### Core Rules

Specialist lenses applied before drafting (Camera/input/controls row):
`game-designer` (primary), `ux-designer` and `gameplay-programmer`
(supporting), matching the systems index's agents for this row. The
game-designer asked that the prototype's proven controls carry over; the
ux-designer set the accessibility floor (remappable, toggle options, no colour
or speed requirements, keyboard-only look); the gameplay-programmer asked that
nothing reads a device directly and that held inputs are released on every
context change. The lenses disagreed on gamepad support in the MVP and on what
Space does; the choices taken for the designer are listed in Open Questions.

**R1. Actions, not keys.** Every input the game responds to is a named action.
Game and UI code read actions only; no code outside this system reads a key,
button or device directly. **Listeners read Input's own per-frame snapshot**
(for each action: pressed this frame, held, released this frame, its axis
value, hold progress, and the press's frame time), never the engine's action
objects or their callbacks. The snapshot is where the latch, toggles,
ClearToggle, Frozen and cursor capture (R5, R8, R11) take effect, so a listener
that reads the engine directly would bypass them. **The one exception is the
pointer actions** (Point, Click, and Alternate Click's mouse button): they go
to the engine's UI module, which reads the engine's actions. Navigate and
Confirm (and Quick Move and Alternate Click's G) reach panels through Input's
snapshot like every other action (ADR-0009 Decision 4, 2026-12-01), so the
latch applies to them directly: a Navigate control already held on entering
a panel (an arrow held for Turn) is a held Button for the latch (R5) and does
not step the selection until it is released and pressed again. Input gates
the pointer actions by context: they are enabled only in Panel, Run Pack and
Menu, and **Click also in the Death screen** (designer, 2026-12-01), where it
does not go to the UI module: it is read from the snapshot as a dismiss press
and latched like any Button (R5). A panel that needs a modifier (Quick Move's shift-click, R2) reads it
from the snapshot, never from the keyboard. The death screen reads its
dismiss presses (Confirm, Interact, Click) from the snapshot (R4). An action
has a *type*:

- **Button** (pressed or not, with press and release moments): Use Tool,
  Interact, Sprint, Place, Pause / Back…
- **Axis 2D** (a direction): Move, Look.
- **Axis 1D** (a signed amount): Cycle (scroll wheel), Turn (keyboard look).

**R2. The MVP action list.** Each action belongs to one or more contexts (R4)
and is owned by the system that decides what it does. Input owns the list's
format, the defaults and the contexts; adding an action is a change to this
document, requested by its owner.

| Action | Type | Contexts | Default (keyboard and mouse) | Owner of what it does |
|---|---|---|---|---|
| Move | Axis 2D (four directions, each bound separately) | On Foot, Build, Run Pack (Locomotion group, R4) | W A S D (by key position, R6) | Player Controller |
| Look | Axis 2D | On Foot, Build | Mouse movement | Player Controller |
| Turn | Axis 1D | On Foot, Build | Left / Right arrow | Player Controller (keyboard-only look) |
| Look Up/Down | Axis 1D | On Foot, Build | Up / Down arrow | Player Controller |
| Sprint | Button (hold, or toggle by setting) | On Foot, Build, Run Pack (Locomotion group, R4) | Left Shift | Player Controller, Oxygen |
| Use Tool | Button (hold, or toggle by setting) | On Foot | Left mouse button; F | The equipped tool: Mining (drill), Building (hammer, repair: one press repairs at once when the player can pay for everything, and opens the Repair panel only for a partial repair, Building R10); from Tier 3 Melee Combat & Bosses (strike, a charge action, R9) |
| Interact | Button | On Foot, Build; Panel (close only, R4); Death screen (dismiss, R4) | E | Gathering, Stash, Crafting, Pack (pick up), Run Flow (exits). In Build it only leaves build mode; a second press acts on the target (no panel opens from Build) |
| Drop Item | Button | On Foot, Run Pack | G | Pack. On Foot (panel closed): drops the whole stack in Pack's drop target, the cheapest slot (Pack R5). In Run Pack: drops the selected slot. At home Pack refuses; Pack's home **Discard** (rock, sticks and surplus canisters, Pack R5a, decided 2026-11-29; canisters added per cross-GDD review C4, 2026-11-30) is a button in the pack panel, reached with Click or Navigate and Confirm, with no key binding of its own |
| Select Tool 1 / 2 / 3 | Button | On Foot | 1 / 2 / 3 | Tools & Gear (a key on an empty slot unequips: hands empty, Tools & Gear R5) |
| Cycle Tool | Axis 1D | On Foot | Scroll wheel | Tools & Gear |
| Use Canister | Button | On Foot, Run Pack (run only) | Q | Oxygen |
| Open Pack | Button | On Foot; Run Pack, Panel (close only, R4) | Tab | Pack |
| Build Mode | Button | On Foot (home only), Build | B | Building |
| Place | Button | Build | Left mouse button; F | Building |
| Rotate Piece | Button | Build | R | Building |
| Cycle Piece | Axis 1D | Build | Scroll wheel (only) | Building |
| Next Piece / Previous Piece | Button | Build | `]` / `[` | Building (+1 or −1 per press, outside F5) |
| Remove Piece | Button (hold) | Build | X (hold) | Building |
| Pause / Back | Button | Every context | Escape (always, R7); P | By context, table below |
| Point | Axis 2D | Panel, Run Pack, Menu | Mouse cursor | UI |
| Navigate | Axis 2D | Panel, Run Pack, Menu | Arrow keys | UI (moves the selected slot or button) |
| Click | Button | Panel, Run Pack, Menu; Death screen (dismiss, R4) | Left mouse button | UI (on the slot or button under the cursor) |
| Confirm | Button | Panel, Run Pack, Menu; Death screen (dismiss, R4) | Enter (always, R7) | UI (on the selected slot or button) |
| Alternate Click | Button | Panel, Run Pack | Right mouse button; G in Panel (in Run Pack, G is Drop Item) | The owning panel (for example Pack: drop the clicked slot on a run, Pack R5) |
| Big Step | Button (modifier, held) | Menu | Left Shift (rebindable) | Menus & Settings: while it is held, a slider step moves by `slider_big_step` (its R9). Read from the snapshot like Quick Move's modifier; a key already held when the menu opened is latched (R5) (designer, 2026-12-01) |
| Quick Move | Button | Panel | F; also a mouse shortcut: a Click made while Quick Move's modifier (Left Shift by default, rebindable) is held. Input's snapshot reports the modifier held alongside the Click; Click is still delivered (nothing suppressed) and the panel decides to treat it as Quick Move. A modifier already held when the panel opened is latched like any Button (R5) | The owning panel (moves the selected or hovered stack to the other container) |

**Space is unbound** in the MVP. Player Controller has decided there is no
jump; from Tier 3 Space is Dodge (Later-tier additions), so a later Jump would
need its own key. The keyboard "do it" key is F in every context: Use
Tool on foot, Place in build mode, Quick Move in a panel. **Quick Move is not
in Run Pack**: a run has no second container (Pack R9), so Left Shift there is
only Sprint, and a shift-click is Sprint plus Click.

**No key auto-repeats** in the MVP: holding an arrow key moves Navigate one
step, and holding `[` or `]` steps the piece once; another step needs another
press. The engine's UI navigation repeat is turned off as well. Input itself
never repeats a press; an owner may repeat on a held state Input reports. The
one such case is Accessibility & Options R7 (Alpha): with "Repeat gather while
held" on, Gathering reads Interact's held state and gathers again on a gather
spot; Interact is still delivered as one press.

**What Pause / Back does**, by context. It is one action, so one key never
carries two actions in a context (R7):

| Context | Pause / Back does |
|---|---|
| On Foot | Opens the pause menu (Session & Authority pauses, solo) |
| Build | Leaves build mode (back to On Foot); a second press opens the pause menu |
| Death screen | Opens the pause menu; it is not a dismiss press (Run Flow R7) |
| Panel, Run Pack | Closes the panel (back to the context it was opened from) |
| Frozen | Where Session & Authority allows Paused (its R9): opens the pause menu, pausing in solo only, as On Foot. In Starting, Loading, Resolving and Stopping: opens nothing and raises the busy cue (R5) |
| Menu | Goes back one screen; on the pause menu's top screen, unpauses |

A panel also closes on the action that opened it, with its current binding
(Interact for a stash or workbench, Open Pack for the pack). For that, Open
Pack is listed as *close only* in Run Pack and Panel, and Interact as close
only in Panel (R4); both count in the conflict check (R7). A player who rebinds
Interact to H opens and closes the stash with H.

"Run only" and "home only" are decided by the owning system, which refuses the
request where it does not apply (Session & Authority's "Can't do that here";
how a refusal is shown belongs to the HUDs). Input does not disable those
actions, so the key always answers, even though the hint strip leaves out an
action that does not apply in the current place (UI Requirements 1). Build Mode is a request to Building
like any other: on a run it is refused that way and the context stays On Foot.
Jump and Crouch are not in the MVP list.

**R3. From action to effect.** Input never changes game state (ADR-0001):

- Move, Look, Turn, Look Up/Down and Sprint go to Player Controller, which owns
  movement on the player's own client.
- Every other gameplay action is turned by the owning system's Presentation
  code into a request to Session & Authority, which accepts or refuses it.
- UI actions go to the UI that has focus.

A pressed action is delivered at most once, in the frame it happened; holds
report their state every frame while held. Input is processed in the frame
update (never the fixed update), and every listener reads actions in its frame
update, so a press reaches its listener in the same frame (Game Feel).

**R4. Contexts.** Exactly one context is active at a time, chosen by the first
match in this order:

| Order | Context | Active when | Cursor |
|---|---|---|---|
| 1 | **Menu** | Main menu, pause menu, refused screen, any confirmation dialog | Free |
| 2 | **Frozen** | Session & Authority's published frozen flag is set (its R3, "The frozen flag"; Input adds no conditions of its own) and no menu is open | Hidden; only Pause / Back is live (fresh presses raise the busy cue, R5) |
| 3 | **Death screen** | Run Flow's death screen is showing (Run Flow R7, its Dead state) and no menu is open | Free. Confirm, Interact and Click are live as dismiss presses (Run Flow R7); Pause / Back opens the pause menu; every other action is dead (designer, 2026-12-01, ADR-0009 choice B) |
| 4 | **Run Pack** | The pack panel is open during a run | Free |
| 5 | **Panel** | A stash, workbench, Repair or pack panel is open at home, or the ship's **launch prompt** (Run Flow R2 owns its content; focus opens on **Launch**, so Confirm launches and Back is Stay, as R2 maps them; designer, 2026-12-01) | Free |
| 6 | **Build** | Build mode is on (home only) | Locked to the view |
| 7 | **On Foot** | Otherwise, at home or on a run | Locked to the view |

Only the actions listed for the active context are live; all others are
ignored. An action listed as **close only** in a context does one thing there:
it closes the open panel (R2). **Move and Sprint (and from Tier 2b Sneak) form
the Locomotion group**, live in On Foot, Build and Run Pack: a change among
those three contexts does not interrupt them, so a held or toggled sprint (or
sneak) carries on. Within the group, Sprint and Sneak are mutually exclusive
modes (Later-tier additions); Move combines with either. **Run Pack is not
modal**: while the pack is open on a run the player can still move, sprint and
use a canister, because a full pack is exactly when creatures are hunting
(Pillar 1, Pillar 2); only Look, Turn, Look Up/Down and the tools stop (the
arrow keys serve Navigate there, a recorded tension, Edge Cases).
Home panels (Panel) are modal: the home has no threat that needs the player
moving. Entering Frozen closes any open panel, so the player returns to On
Foot when the wait ends. Session & Authority's pause turns on the Menu context
through the pause menu. Contexts are local to each player's client; they are
Presentation state and never saved.

**R5. Changing context releases held buttons.** When the context changes,
and when the game window loses focus, every held **Button** action with an
effect is released at once (Use Tool stops, a Remove Piece hold is cancelled,
a toggled Use Tool turns off), so an effect never carries into a context the
player did not see it start in. The Locomotion group (R4) is the exception
between On Foot, Build and Run Pack.

**Focus loss with no menu** (co-op, or a state where Session & Authority
cannot pause): besides releasing held buttons, a toggled Sprint or Sneak is
cleared as if by ClearToggle (so "Restore toggles" does not bring it back),
and every axis reads 0 while the window is unfocused, so nothing keeps
running while the player is alt-tabbed.

**The latch.** Input owns a latch: on a context change, when the window
regains focus, and when the cursor is captured (R11), it records every control
held at that moment, and those controls fire no Button action until they are
released. A key still physically held therefore counts again only after it is
released and pressed again, whatever the engine reports when devices are read
again after focus returns. Buttons never act on a key that was already down
when they became live. On the **death screen** this covers all three dismiss
presses, Click included: a key or mouse button already held when the screen
appeared dismisses nothing until released and pressed again (Run Flow R7).
Sprint (and Sneak) in hold mode is not latched: it
follows the key as it is, like an axis, including after Frozen or a menu: a
Left Shift held through a wait sprints again the frame the wait ends, with no
re-press. The one exception is leaving a home Panel: a Sprint or Sneak key
held at that change is latched, because it was most likely held for a
shift-click (Quick Move), so closing a stash with Shift down does not launch a
sprint. When both modes could resume with no fresh press (Shift held through a
wait with Sneak toggled, or both keys held when a menu closes), the mode in
force when the context was left resumes; a toggle is cleared only by a fresh
press of the other mode (Later-tier additions).

**Axes are not latched** (except the press that captures the cursor, R11):
Move and Look resume from the keys and mouse as they are, so a player holding W
when a wait ends or a panel closes keeps walking. A toggled Sprint (or Sneak)
resets to off only on a change to Panel or Menu; between On Foot, Build, Run
Pack and Frozen it stays on, so a save or a launch freeze does not reset it
(asked by Player Controller, its Open Question 22). From Alpha, Accessibility & Options' "Restore toggles
after a menu" (its R1) turns a reset Sprint or Sneak toggle back on on
returning to On Foot, unless ClearToggle ended it; **a toggled Use Tool is
never restored**: drilling always needs a fresh press, so R5's rule that an
effect never starts unseen holds (a request to Accessibility & Options, Open
Questions 14). There is no buffering of presses across a context change: a
press during Frozen is dropped, not replayed. Buffering presses inside one
context (for example a dodge pressed just before a strike's recovery ends) is
the owner's rule, not Input's.

**The unpacking sequence** (Stash R5, Home HUD & Panels) follows the same
latch: a press during the sequence is consumed by it (it speeds the sequence
up, Home HUD & Panels) and acts on nothing else, and a control already held
when the sequence starts counts only after it is released and pressed again.

**The busy cue.** Input owns its trigger: a fresh button press while the
context is Frozen (a control that was not held when Frozen began; axes do not
count) raises one busy event, at most once per `busy_cue_interval_s`. Pause /
Back where it cannot open the pause menu (R2's table) counts as such a press.
Input emits the event; the HUD owns how it looks, to this accessibility floor:
an icon plus short text, shown for at least 1.5 s, never colour alone, readable
at 200% UI scale.

**R6. Keys by position.** Keyboard defaults are bound by key *position*, not by
the letter printed on the key, so W A S D is Z Q S D on an AZERTY keyboard
without anyone rebinding. Everything that shows a key to the player (control
hints, the rebinding screen) shows the name the player's own keyboard layout
gives that key.

**R7. Rebinding.** Every action can be rebound, keyboard and mouse alike,
including each direction of Move, Turn and Look Up/Down on its own (so
one-handed layouts are possible) and the mouse buttons:

- a binding is set by pressing the new key or button while the rebinding
  screen listens for it;
- within one context, one key or button may be bound to one action only,
  counting each part of a split binding (each Move key) separately, and every
  key in a composite binding (none in the MVP since revision 3); Quick Move's
  modifier (R2) counts as a Panel binding; close-only actions (R4) count like
  any other. The conflict check is Input's own rule, not something the engine
  does. A binding belongs to an action; a rebind is checked in every context
  that has the action (rebinding Move checks On Foot, Build and Run Pack).
  Actions in different contexts may share a key, as the left mouse button does
  in On Foot, Build and Panel;
- **swap or cancel**: when the new key conflicts with exactly one action in
  each context checked (the same action everywhere), the screen offers swap or
  cancel; a swap moves that action to the old key and is allowed only if the
  displaced action, re-checked in all its contexts, has no conflict there.
  When the new key conflicts with two or more different actions (forward Move
  to the Up arrow meets Look Up/Down in On Foot and Build and Navigate in Run
  Pack), or a swap would leave a conflict, only cancel is offered and the
  conflicts are named;
- **Escape is reserved**: it always works as Pause / Back as well as any
  binding Pause / Back has, and no other action can be bound to it. P is an
  ordinary binding of Pause / Back and can be removed. **Enter is reserved**
  the same way for Confirm (the main Enter key only; numpad Enter stays free to
  bind). So a player can always reach the menu and get out of it;
- rebinding is a player setting, saved with the other settings (Menus &
  Settings; settings may use the engine's preferences store, ADR-0002), never in
  the game save;
- "Reset to defaults" restores every binding at once, or one action at a time,
  to the chosen default set: the standard set, or from Alpha one of
  Accessibility & Options' one-handed sets (its R8). **Every shipped default
  set must have zero conflicts in every context and leave every action that
  is live in a context reachable** from that set (for a set that offers
  no-mouse look, a keyboard binding for Use Tool, Place, Remove Piece,
  Navigate and Confirm, the last as a second binding since Enter stays
  reserved); a set that fails is not shipped (AC 49). The keys are
  Accessibility & Options' to choose;
- in the Menu context, Escape reaches the menu through Pause / Back only; the
  UI's own cancel action is not bound, so one press never goes back twice.

The rebinding screen itself belongs to Menus & Settings (Vertical Slice); this
system provides the rules and the data from the MVP, so bindings can be set in
a development build and the rules can be tested before the screen exists. The
MVP therefore ships without a player-facing rebinding screen; this is a
recorded gap in the accessibility floor (Open Questions 6).

**R8. Player control settings Input applies.** These are player settings
(stored by Menus & Settings), applied here before an action is delivered. In
the MVP, Mouse sensitivity, Invert vertical look, Sprint mode and Use Tool
mode are on the pause menu's Options page (Menus & Settings R4); Keyboard look
speed keeps its default for players and can be set only in development builds
until Menus & Settings' Controls screen arrives at Vertical Slice (Open
Questions 6); Sneak mode arrives with Sneak (Tier 2b):

| Setting | Values | Default | Effect |
|---|---|---|---|
| Mouse sensitivity | multiplier 0.1 to 5 | 1.0 | Multiplies Look (F4). Player Controller's tuning turns the result into an angle. From Alpha it can be split into horizontal and vertical multipliers, linked by default (Accessibility & Options R1; F4's `m_x`, `m_y`) |
| Keyboard look speed | multiplier 0.25 to 4 | 1.0 | Multiplies Turn and Look Up/Down before Player Controller's `key_turn` |
| Invert vertical look | on / off | off | Flips Look's vertical part (F4) and Look Up/Down |
| Sprint mode | hold / toggle | hold | Toggle: one press starts sprinting, the next stops; R5 resets it on a change to Panel or Menu (not Frozen) |
| Use Tool mode | hold / toggle | hold | Toggle: one press starts drilling, the next stops; R5 turns it off on context change. Does not apply to charge actions (R9): with a weapon equipped, Use Tool is always held |
| Sneak mode (Tier 2b) | hold / toggle | hold | Toggle: one press starts sneaking, the next stops; resets like Sprint (R5) |

Hold-type actions that a design doc makes deliberate (Remove Piece) do **not**
get a toggle: the hold is the safety (Accessibility & Options' arm then
confirm, R9, is their alternative).

**ClearToggle(action).** Input offers its listeners one call, ClearToggle,
taking Sprint, Sneak or Use Tool: it clears that action's latched toggle at once, and
does nothing if the toggle is already off (or the action is in hold mode).
Player Controller calls it to end a toggled sprint when the player stops,
turns aside or is placed (its R4); those triggers are for Sprint only, since
stopping is how a sneak is used (a request to Player Controller, Open
Questions 14). Tools & Gear calls ClearToggle(Use Tool) on a tool change (its
re-press flag, Tools & Gear R6 and R8).

**Disarm(action).** Input offers its listeners a second call, Disarm, taking
an action with a deliberate hold: it clears that action's armed state (R9) at
once and does nothing if it is not armed. The owner calls it when its target
changes (Building, when the aim leaves the armed piece).

**R9. Deliberate holds, and no tap-or-hold keys.** Actions that need a
deliberate hold (Remove Piece) report hold progress from 0 to 1 over a
duration their owner sets (F2; the owner's value is at most 1.0 s in the MVP,
and from Alpha the player's hold multiplier scales it, Accessibility &
Options F1), so the HUD can show it filling; releasing early cancels with no
effect, except a release shorter than `hold_release_grace_s` followed by a
re-press, which continues the hold (F2). Input times the hold itself, in real
time; it is a plain Button, not an engine hold interaction.

**Arm then confirm** (Alpha, Accessibility & Options R6): with Holds set to
arm then confirm, a deliberate hold becomes two presses. Input owns the armed
state and its timer: the first press arms (hold progress reports 1 with an
*armed* flag, so the HUD can show it differently from "done"); a second press
of the same action within `arm_window_s` (owned by Accessibility & Options)
confirms and fires, but only if the arming press has been released and the
second press starts at least `arm_min_gap_s` after the arming press, so a
tremor's double press never confirms (a press inside the gap is ignored and
does not disarm). The window running out, another Button action's press, a
context change, focus loss (R5) or the owner's Disarm call (R8) disarms with
no effect. Axes (Move, Look, Turn, Look Up/Down) and the Locomotion buttons
(Sprint, Sneak) never disarm on their own, so a player can walk to a piece and
confirm; the owner disarms through Disarm when its target changes, and still
refuses a confirm on a different piece.

**No key carries both a tap meaning and a hold meaning**, unless the tap fires
on press (so it is never delayed until release). **Charge actions** are the one
allowed shape of this: the press acts at once (a strike's wind-up starts on
press), and holding longer only changes the result, by a threshold the owner
sets (Melee Combat & Bosses' heavy strike, if still held at `heavy_hold_s`).
Input supplies the press's frame time and the held state; the owner decides
the result. A toggle never applies to a charge action (R8). No action requires
a double press by default (arm then confirm is the player's opt-in). Input
therefore has no general tap-or-hold timer.

**R10. Devices in the MVP.** The MVP supports keyboard and mouse only. Gamepad
support is designed in (no rule names a device, F3 already defines stick
handling) and gets its default layout with Accessibility & Options (Alpha). A
gamepad connected to an MVP build is ignored without error: the game's own
actions and the UI's navigation use only the keyboard-and-mouse scheme (the
engine's default UI actions, which include gamepad navigation, are replaced).
Steam Input and other remapping layers are not designed here.

**R11. Capturing the cursor.** On Foot and Build lock the cursor to the view.
Before it is first captured, a "click or press any key to look" hint shows;
any key or click captures it, and the press that captures the cursor never
fires an action, whatever the device (a click does not drill, a key does not
interact or turn); the latch (R5) holds that control until it is released.
**Pause / Back's bindings never capture**: Escape (and any other Pause / Back
key) always acts as Pause / Back, captured or not (R7). The
keyboard look actions work whether or not the cursor is captured. Returning
to On Foot or Build from Panel, Menu or Frozen re-captures the cursor at once
while the window is focused, with no capturing press (and the first delta
discarded, below); only after a focus loss does the hint return and a press
capture it again. During Frozen the cursor stays locked and hidden. Losing the
cursor is detected through focus (the window's focus events and whether the
application is focused) and handled as a focus loss (R5). Whether the cursor
lock state reports a real loss on Windows without a focus change is unknown;
Input does not rely on it unless a spike shows it does (Open Questions 5). The
first mouse movement after the cursor is captured again is discarded, so the
view never jumps.


### Later-tier additions (2026-11-29)

Applied at the designer's request from the later-tier design docs. None of
this changes an MVP rule above; each item applies from the tier named.

- **Three new actions (Tier 2b and 3).**

  | Action | Type | Contexts | Default (keyboard and mouse) | Owner |
  |---|---|---|---|---|
  | Sneak | Button (hold, or toggle by setting, R8) | On Foot, Build, Run Pack (Locomotion group, R4) | Left Ctrl | Player Controller |
  | Block | Button (hold) | On Foot | V; right mouse button | Melee Combat & Bosses (refuses without a weapon equipped; Input does not disable it, R2) |
  | Dodge | Button | On Foot | Space | Melee Combat & Bosses |

  Gamepad defaults for these three belong to Accessibility & Options' gamepad
  layout (its R9, Input R10), not to this table.

- **Sprint and Sneak are mutually exclusive modes** of the Locomotion group:
  the most recent press sets the mode. Releasing the active key while the
  other is still held hands over to the other; with neither held nor toggled,
  movement is normal. A Sprint press clears a toggled Sneak, and a Sneak press
  clears a toggled Sprint. Both survive On Foot, Build and Run Pack, so opening
  the pack near a warden never ends a sneak; both reset on Panel or Menu,
  not on Frozen (R5), and ClearToggle covers both (R8).
- **Space** is unbound in the MVP and becomes Dodge from Tier 3 (no jump is
  planned, Player Controller's jump decision); a later Jump would need its own
  key. At home, where there is no fight, Melee refuses Dodge like any
  wrong-place action (R2), and the hint strip leaves it out.
- **Use Tool with a weapon** is a charge action (R9): the strike starts on
  press; Melee decides whether it lands heavy.
- The one-handed layouts (Accessibility & Options R8) already list these
  three; every shipped set must pass R7's requirement (zero conflicts in every
  context, every live action reachable, AC 49).
- **Tensions recorded for Tier 3:** Block's keyboard default is V, beside its
  right mouse button (applied in Melee R4, 2026-11-29, Open Questions 17);
  Dodge and Block are
  not live in Run Pack, so a player with the pack open on a run can flee but
  not dodge (making Dodge live there would change Melee's scope; reported, not
  applied).

### States and Transitions

The context (R4) is Input's only state. It is not a free-standing state
machine: it is recomputed every frame from Session & Authority's published
frozen flag and the Presentation flags (menu open, panel open, build mode on, run or
home), by R4's order. Any change between two frames triggers R5.

| From | To | Trigger | Notes |
|---|---|---|---|
| On Foot | Build | Build Mode pressed at home and accepted by Building | Refused on a run or by Building: no change. A held or toggled sprint carries on (Locomotion group) |
| Build | On Foot | Build Mode, Pause / Back or Interact pressed | Interact only leaves build mode; a second Interact acts on its target. No panel opens from Build |
| On Foot | Panel | A panel opens at home (Interact on a stash or workbench, Open Pack) | Cursor freed; modal; a toggled sprint or sneak resets |
| On Foot | Run Pack | Open Pack on a run | Cursor freed; Move, Sprint (held or toggled) and Use Canister stay live |
| Panel, Run Pack | On Foot | Pause / Back, or the action that opened it (close only, R4) | |
| Any but Menu | Frozen | Session & Authority's frozen flag is set (its R3) | Held buttons released and latched; open panels closed; a toggled sprint or sneak is kept |
| Frozen | On Foot (or Build if build mode is still on) | The flag clears | Fresh presses needed for buttons (latch, R5); Move resumes |
| Any | Menu | Pause / Back with nothing else to close (from Frozen, only where Session & Authority allows Paused, its R9); the window loses focus with auto-pause on in a pausable state, solo; a dialog opens | In Starting, Loading, Resolving and Stopping, focus loss does nothing |
| Menu | Previous context | Unpause, dialog closed | Held buttons released again and latched |

### Interactions with Other Systems

| System | Direction | What flows | Interface owner |
|---|---|---|---|
| Player Controller | In / Out | Out: Move, Look (after F4), Turn, Look Up/Down, Sprint (and from Tier 2b Sneak), every frame in On Foot and Build; Move, Sprint and Sneak also in Run Pack. In: ClearToggle(Sprint) calls to end a toggled sprint (R8; its stop and turn triggers spare Sneak) | Input owns the action values and the toggle; Player Controller owns speeds, sensitivity tuning (`look_sens`, `key_turn`) and feel |
| Session & Authority | In / Out | In: the published frozen flag (its R3, to pick Frozen), the session state (to know where Paused is allowed, its R9) and pause. Out: Pause / Back; gameplay actions become requests through each owner's Presentation code | Session & Authority owns the flag, requests and pause; Input owns contexts |
| Building, Tools & Gear, Mining, Gathering, Stash, Crafting, Pack, Oxygen, Run Flow | In / Out | Out: their actions (R2), hold progress and the armed flag for deliberate holds (F2, R9). In: ClearToggle(Use Tool) from Tools & Gear on a tool change, whether the equipped item is a charge action (Tools & Gear, from Tier 3 Melee), and Disarm calls from Building (R8) | Each owner decides what its action does and when it is refused |
| Home HUD & Panels, Run HUD | In / Out | In: panel open or closed, build mode. Out: the active context, the display name of each action's current binding, for control hints, and busy events (R5) | HUD owns layout and how refusals and the busy cue are shown (to R5's floor); Input owns binding names and the busy trigger |
| Menus & Settings | In / Out | Stores bindings and the R8 settings; hosts the rebinding screen (Vertical Slice; no player-facing screen in the MVP, Open Questions 6) | Menus & Settings owns storage and screens; Input owns the rules (R7) |
| Accessibility & Options | Out | Gamepad layout, further assistive options (Alpha) | Accessibility & Options |
| Game Data & Tuning | In | `tuning.input` (F2 grace, F3, F5 values, the busy cue interval), read every frame on the player's machine; new values the frame a live tuning revision arrives (Game Data & Tuning R10) | Game Data & Tuning |

## Formulas

Values marked `data file` live in `tuning.input` (Game Data & Tuning); values
marked `setting` are player settings (R8). Boundaries worked at minimum,
maximum and 0.

### F1. Tap or hold (removed in revision 1)

No action distinguishes a tap from a hold (R9), so Input has no tap-or-hold
timer and no `hold_threshold_s`. The number is kept free so later documents do
not reuse "F1" for something else.

### F2. Hold progress for deliberate holds

The `hold_progress` formula is defined as:

`hold_progress = clamp((now_s − pressed_at_s) / hold_eff_s, 0, 1)`

where `hold_eff_s = clamp(hold_duration_s × hold_mult, hold_min_s, hold_max_s)`
(Accessibility & Options F1, the owner of that formula; in the MVP
`hold_mult` is 1, so `hold_eff_s = hold_duration_s`).

The action fires once when `hold_progress` reaches 1, while the control is
held; releasing (or R5) before then cancels it with no effect. **Release
grace:** a release shorter than `hold_release_grace_s`, followed by a re-press
of the same action, continues the hold (`pressed_at_s` is kept, so the ring does
not restart); a release that lasts the whole grace cancels. R5 cancels at once,
grace or not.

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| hold_duration_s | float | 0.2–1.0 | data file (owner's tuning set, e.g. Building's remove hold) | The designed hold; an owner's value is capped at 1.0 s |
| hold_mult | float | 0.5–3 | player setting (Accessibility & Options, Alpha; 1 before) | The player's hold-time multiplier |
| hold_min_s, hold_max_s | float | 0.2; 3.0 | data file (`tuning.access`) | Bounds on the effective hold |
| hold_eff_s | float | 0.2–3.0 | calculated (Accessibility & Options F1) | The hold Input actually times |
| hold_release_grace_s | float | 0–0.2 | data file (`tuning.input`) | Longest release that a re-press can bridge without cancelling |
| now_s, pressed_at_s | double | — | calculated | Real time now and when the button went down (real time, so a pause cannot stretch a hold; a pause also changes context, which cancels it, R5) |

**Output Range:** 0 to 1, rising linearly; fires exactly once per hold.
**Boundaries:** `hold_eff_s` cannot be below 0.2 (the clamp), so the
division is defined; with `hold_mult` 3 a 1.0 s hold is 3.0 s, the longest. Holding past 1 does not fire again; a new press is needed.
A grace of 0 means any release cancels. If progress reaches 1 during a bridged
release, the action fires on the re-press.
**Example:** Remove Piece with a 0.6 s hold and a 0.1 s grace: at 0.3 s
progress is 0.5 (the HUD ring is half full); released at 0.4 s and not pressed
again, nothing is removed; released at 0.3 s for 0.05 s and pressed again, the
hold continues and fires at 0.6 s. With `hold_mult` 2 (Alpha) the same hold
is 1.2 s: progress 0.5 at 0.6 s.

### F3. Movement direction

The `move_vector` formula is defined as:

- keyboard: `raw = (right − left, forward − back)`; `move = raw / max(1, |raw|)`
- stick (from Alpha): `move = 0 if |s| < dz, else (s / |s|) × min(1, (|s| − dz) / (1 − dz))`

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| right, left, forward, back | int | 0 or 1 | calculated | Whether each Move key is held |
| s | vector2 | each part −1 to 1 | calculated | Raw stick position |
| dz | float | 0.05–0.4 | data file (`stick_deadzone`) | Radial dead zone |
| move | vector2 | length 0 to 1 | calculated | Direction and amount handed to Player Controller |

**Output Range:** a vector no longer than 1. Diagonal keyboard movement is
not faster than straight (length 1, not 1.41).
**Boundaries:** opposite keys together (W and S) cancel to 0 on that axis. No
keys: (0, 0). A stick inside the dead zone gives 0; at the dead zone's edge the
output starts from 0, not from `dz`, so there is no jump. `dz` is below 1, so
`1 − dz` is never 0.
**Example:** W and D held: raw (1, 1), length 1.414 → move (0.707, 0.707).

### F4. Look after player settings

The `look_input` formula is defined as:

`look_input = (dx × m_x, dy × m_y × (invert ? −1 : 1))`

where `dx`, `dy` are the mouse movement this frame in the device's raw counts
(the engine's mouse delta, expected not to depend on screen resolution or
desktop scaling; unverified until the Open Questions 5 spike). `m_x = m_y = m`
(Mouse sensitivity) unless the player splits them (Alpha, Accessibility &
Options R1). Look is a per-frame movement and is never multiplied by the frame
time. Mouse Look is not applied while the cursor is not captured (R11).
**Sign:** +dx is the mouse moved right (look right); +dy is the mouse moved
away from the player (look up), the engine's convention, to be confirmed by
the Open Questions 5 spike; Invert flips it. Player Controller then multiplies
by its `look_sens` tuning (degrees per raw count, 0.126 by default, converted
from the prototype; player-controller.md owns the value and its range). The
first delta after the cursor is captured again is discarded (R11).

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| dx, dy | float | any | calculated | Raw mouse movement since the last frame, in device counts |
| m_x, m_y | float | 0.1–5 | setting (Mouse sensitivity; split from Alpha) | Player's horizontal and vertical multipliers, default 1, linked to one value `m` unless split |
| invert | bool | — | setting (Invert vertical look) | Default off |

**Output Range:** proportional to mouse movement, never smoothed or
accelerated by this system, so the same hand movement always turns the same
amount.
**Boundaries:** no movement gives (0, 0). The setting's range has no 0, so look
can never be turned off by accident. At `m = 5` and the default `look_sens`
of 0.126° per count, 100 counts turn 100 × 5 × 0.126 = 63°, a fast but usable
extreme; at `m = 0.1`, the same 100 counts turn 1.26°.
**Example:** dx 40, dy −10 (mouse pulled slightly towards the player), m 1.5,
invert off → (60, −15) counts; times 0.126 → 7.56° right, 1.89° down.

### F5. Scroll steps

The `cycle_steps` formula is defined as, for one frame:

```
acc_notches = acc_notches + scroll_delta / notch_size
cycle_steps = clamp(trunc(acc_notches), −max_steps_per_frame, max_steps_per_frame)
acc_notches = (cycle_steps was clamped) ? 0 : acc_notches − cycle_steps
```

When the cap applies the remainder is dropped, so a flick leaves nothing
behind to step again on the next tiny movement, and a reverse notch right
after a flick is never swallowed. Otherwise the remainder is the fractional
part, always between −1 and 1 exclusive.

applied by the owner as `index' = ((index + cycle_steps) mod count + count) mod count`,
which stays in 0 … count − 1 for negative steps too (a plain `%` in C# returns
−1 for −1 % 3). `acc_notches` is Input's own remainder: the engine reports
scroll as a per-frame amount and keeps no remainder. It is cleared to 0 on
every context change.

**Sign convention:** turning the wheel towards the player (down) is +1, the
next tool or piece; away (up) is −1, the previous. The engine's scroll +y
means the wheel moved away, so `scroll_delta = −scroll.y`. F5 is wheel-only:
the `]` and `[` keys are the Button actions Next Piece and Previous Piece,
+1 or −1 per press, outside F5 (R2).

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| scroll_delta | float | any | calculated | `−scroll.y` this frame, in the engine's units (towards the player is positive) |
| notch_size | float | > 0 | constant | Scroll amount of one wheel notch. The InputSettings asset sets the scroll delta behaviour explicitly, so `notch_size` is chosen, not measured; the choice is confirmed and recorded in the engine reference **before the first input story** (Open Question 5) |
| acc_notches | float | above −1 and below 1 between frames | calculated | Unspent part of a notch carried to the next frame, so slow touchpad scrolling still steps |
| max_steps_per_frame | int | 1–5 | data file | Most steps one frame can take |
| count | int | ≥ 1 | calculated | Number of tools or pieces to cycle through |

**Output Range:** −`max_steps_per_frame` to +`max_steps_per_frame` steps per
frame; wraps around at both ends.
**Boundaries:** a touchpad sending a fifth of a notch per frame steps once
every five frames. A flick of 6 notches in one frame with
`max_steps_per_frame` 1 gives one step and keeps nothing (the cap drops the
remainder), so a flick never skips across the whole list. With `count = 1`,
any step leaves the index 0.
**Example:** one notch down with 3 tools at index 2 → ((2 + 1) mod 3 + 3) mod 3
= 0; one notch up at index 0 → ((0 − 1) mod 3 + 3) mod 3 = 2.

## Edge Cases

**Focus and context**

- **If the window loses focus while a key is held** (alt-tab mid-drill): every
  held button is released (R5); with auto-pause on (Session & Authority R9),
  in a pausable state and solo, the pause menu opens. Returning needs fresh
  presses (the latch, R5): the drill does not restart because the key was still
  down. In co-op, where the session cannot pause, focus loss still releases
  held buttons; the game keeps running. In Starting, Loading, Resolving and
  Stopping, focus loss opens nothing.
- **If the context changes while Use Tool is held or toggled on** (a panel
  opens, a run ends): Use Tool stops; to drill again, press again.
- **If the player changes tool while Use Tool is held or toggled on**: not a
  context change, so R5 does not apply; Tools & Gear's re-press flag stops the
  use and calls ClearToggle(Use Tool), and the new tool needs a fresh press
  (Tools & Gear R6, R8).
- **If the window loses focus in co-op** (or where the session cannot pause):
  held buttons are released, a toggled Sprint or Sneak is cleared, axes read 0
  until focus returns, and no menu opens (R5).
- **If the player closes a home panel while still holding Shift** (after a
  shift-click): the held Sprint key is latched, so they walk out of the panel;
  a fresh Shift press sprints (R5).
- **If a Remove Piece hold is in progress when the context changes**: it is
  cancelled at its current progress; nothing is removed.
- **If W is held when a wait ends or a panel closes**: Move resumes at once
  from the key as it is (R5); the player does not stand still.
- **If a key is pressed during Frozen** (the Ending Run wait; at home a
  waited write does not freeze, Session & Authority decision 26): it is dropped,
  not replayed when the wait ends; a fresh press raises the busy cue, at most
  once per `busy_cue_interval_s` (R5). Keys already held when Frozen began
  raise nothing. Pause / Back opens the pause menu where Session & Authority
  allows Paused (its R9); elsewhere it raises the busy cue.
- **If a panel is open when a wait begins** (the run ends with the pack open):
  Frozen closes it; after the wait the player is On Foot.
- **If Sprint is in toggle mode and the player opens a home panel**: sprint
  ends (R5); the toggle starts off again afterwards. In Run Pack, Sprint stays
  live, so an open pack does not end a toggled sprint; entering or leaving
  Build does not end it either (Locomotion group, R4).
- **If the pack is opened on a run while a creature attacks**: the player can
  still move, sprint and use a canister (R4, Run Pack); they cannot look around
  or use a tool until the pack closes.
- **If a keyboard-only player opens the pack on a run**: Turn and Look Up/Down
  are not live in Run Pack, because the arrow keys serve Navigate there. The
  player can still flee (Move, Sprint) and closes the pack with one key (Open
  Pack or Pause / Back) to turn. Accepted as a pillar tension with Pillar 2
  (danger is readable) and checked by a playtest (AC 39).
- **If Interact is pressed in Build while facing a stash**: build mode ends; no
  panel opens until Interact is pressed again (R2).
- **If the player opens the pack on a run while sneaking** (Tier 2b): Sneak
  stays on, held or toggled (Locomotion group); no footstep noise starts
  because of the panel.
- **If Sneak is held and Sprint is pressed, then Sprint is released**: the
  player sprints, then returns to sneaking while Ctrl is still held (Later-tier
  additions).
- **If a removal is armed (arm then confirm, Alpha) and the player presses
  another action, a context changes or the window loses focus**: it disarms
  with no effect (R9).
- **If Escape is pressed in a menu**: it goes back one screen once, through
  Pause / Back only (R7).

**Bindings**

- **If the player binds a key already used by another action in the same
  context**: the rebinding screen asks whether to swap the two bindings or
  cancel; the conflict is never saved. Each Move key counts on its own, every
  key of a composite binding counts, and close-only actions count (R7).
- **If the player tries to bind an action to Escape or the main Enter key**:
  refused; they are reserved for Pause / Back and Confirm (R7). Numpad Enter can
  be bound.
- **If the player removes P from Pause / Back**: allowed; Escape still works.
- **If a saved binding names a path the engine cannot resolve** (a device
  layout that no longer exists): that action falls back to its default
  binding, and the player is told once which actions were reset. (A missing
  mouse side button cannot be detected, because the generic mouse always has
  one; the binding simply never fires, and the player can rebind it.)
- **If the saved bindings are unreadable** (the saved text fails to parse):
  all bindings fall back to defaults, with one message; the game save is not
  affected (bindings are settings).
- **If the keyboard layout changes while playing** (AZERTY to QWERTY):
  positional bindings (R6) keep working; control hints update to the new key
  names on their next refresh.

**Simultaneous input**

- **If opposite movement keys are held together**: that axis is 0 (F3).
- **If Use Tool's two bindings (left mouse and F) are both held and one is
  released**: Use Tool stays held until both are released.
- **If two actions in the same context share no key but fire in the same
  frame** (Interact and Use Tool): both are delivered; each owner's request is
  handled in arrival order by Session & Authority.
- **If the scroll wheel spins hard**: at most `max_steps_per_frame` steps per
  frame, and nothing carried over when the cap applies (F5), so one flick does not skip
  across the whole piece list.
- **If `[` or `]` is held**: one step, not one per frame; Next Piece and
  Previous Piece are Buttons and do not auto-repeat (R2).
- **If a touchpad scrolls in small amounts**: the remainder carries over
  (F5), so slow scrolling still steps.

**Devices**

- **If a gamepad is connected to an MVP build**: ignored, no error, no prompt,
  and it does not move through menus (R10).
- **If the mouse is unplugged**: keyboard look (Turn, Look Up/Down) still
  works; Use Tool and Place still have F; Next Piece and Previous Piece are on
  `]` and `[`; panels and menus work with Navigate, Confirm, Quick Move (F) and
  G (Drop Item in Run Pack, Alternate Click in Panel). The whole game can be
  played from the keyboard.
- **If the cursor lock is lost without a focus change** (another program steals
  the cursor): not detected unless the Open Question 5 spike shows the lock
  state reports it on Windows; Input relies on focus events (R11).
- **If the press that captures the cursor lands while a tool is equipped**: it
  only captures the cursor; it fires no action, for a click or a key, and stays
  latched until released (R11).

**Degenerate strategies**

- **Macros or auto-clickers**: nothing in the MVP rewards press speed (R9), so
  a macro gains nothing a hold or toggle does not already give.

## Dependencies

### Upstream (this system depends on)

| System or decision | Hard / soft | Interface |
|---|---|---|
| Game Data & Tuning (#1) | Hard | `tuning.input` holds `stick_deadzone`, `max_steps_per_frame`, `busy_cue_interval_s`, `hold_release_grace_s` and `arm_min_gap_s`; live changes arrive with each published catalog revision (its R10) |
| Session & Authority (#2) | Soft | The published frozen flag (its R3), read to choose the Frozen context, and the session state, read to know where Paused is allowed (its R9); Input still works in menus with no session |
| ADR-0001 | Hard | Input is Presentation: it raises requests and hands movement to Player Controller; it never changes game state |
| Engine | Hard | The Input System package (the legacy Input Manager is deprecated, `docs/engine-reference/unity/modules/input.md`): actions, control schemes, positional keys, interactive rebinding, saved binding overrides. The module's samples include direct device reads, which this design forbids for game code (R1). The installed package version is not yet verified |

The systems index's row 3 lists Game Data & Tuning (Open Questions 3, answered).

### Downstream (systems that depend on this one)

| System | Hard / soft | What it needs | Design doc |
|---|---|---|---|
| Player Controller (6) | Hard | Move, Look, Turn, Look Up/Down, Sprint, Sneak (R3, F3, F4); the ClearToggle(action) call (R8); `look_sens` must be retuned for raw mouse counts (F4) | [player-controller.md](player-controller.md) |
| Pack (8) | Hard | Open Pack, Drop Item, Interact, Alternate Click; the Run Pack and Panel contexts (R2, R4) | [pack.md](pack.md) |
| Menus & Settings (27) | Hard | Rebinding rules and data (R7), the R8 settings (Mouse sensitivity on the MVP Options page, its R4), Menu context | [menus-and-settings.md](menus-and-settings.md) |
| Accessibility & Options (29) | Hard | Rebinding, toggle modes, hold multiplier and arm then confirm (F2, R9), split sensitivity (F4), restore toggles (R5), one-handed sets (R7), gamepad layout (R10) | [accessibility-and-options.md](accessibility-and-options.md) |
| Building | Hard | Build Mode, Place, Rotate, Cycle / Next / Previous Piece, Remove Piece and its hold progress (R2, F2, R9) | [building.md](building.md) |
| Tools & Gear, Mining | Hard | Use Tool, Select Tool, Cycle Tool (R2, F5) | [tools-and-gear.md](tools-and-gear.md), [mining.md](mining.md) |
| Gathering, Stash, Crafting | Hard | Interact and its held state (R2), panel actions | [gathering.md](gathering.md), [stash.md](stash.md), [crafting.md](crafting.md) |
| Oxygen, Run Flow | Hard | Use Canister; Interact at exits (R2) | [oxygen.md](oxygen.md), [run-flow.md](run-flow.md) |
| Home HUD & Panels, Run HUD | Hard | Active context; binding display names for control hints; busy events and R5's presentation floor; hold progress and the armed flag | [home-hud-and-panels.md](home-hud-and-panels.md), [run-hud.md](run-hud.md) |
| First-Run Guidance (28) | Soft | Binding names in hints | [first-run-guidance.md](first-run-guidance.md) |
| Stealth & Guard AI (Tier 2b) | Hard | Sneak (Later-tier additions) | [stealth-and-guard-ai.md](stealth-and-guard-ai.md) |
| Melee Combat & Bosses (Tier 3) | Hard | Block, Dodge, Use Tool as a charge action (Later-tier additions, R9) | [melee-combat-and-bosses.md](melee-combat-and-bosses.md) |

**Bidirectional check (2026-11-29).** Every downstream system above is now
written. Player Controller, Pack, Tools & Gear, Accessibility & Options,
Stealth & Guard AI and Melee Combat & Bosses list Input in their own
Dependencies or Interactions; the other rows' back-references are for the
next `/consistency-check`. The index's row 8 (Pack) lists Input, matching
(Open Questions 3, answered).

## Tuning Knobs

`tuning.input`, in Game Data & Tuning's record shape; all `provisional: true`
until playtested in Unity.

| Key | Type | Value | Min | Max | Step | Unit | Apply | Too low | Too high | Rationale |
|---|---|---|---|---|---|---|---|---|---|---|
| `stick_deadzone` | float | 0.15 | 0.05 | 0.4 | 0.01 | `share` | `live` | Worn sticks drift the view | Small stick movements ignored | Unused until gamepad support (Alpha); a typical radial dead zone. The designer's default: a player setting may override it later (Game Data & Tuning R1) |
| `max_steps_per_frame` | int | 1 | 1 | 5 | 1 | `count` | `live` | A fast flick is slow to move through a long list | One flick skips past the wanted piece | MVP lists are short (3 tools, a handful of pieces); one step a frame is precise |
| `busy_cue_interval_s` | float | 1.0 | 0.25 | 5 | 0.25 | `s` | `live` | A player mashing keys during a wait gets a flickering, noisy cue | A second press during a long wait gets no answer and feels ignored | Once a second answers every deliberate press without repeating while keys are mashed (R5) |
| `hold_release_grace_s` | float | 0.1 | 0 | 0.2 | 0.01 | `s` | `live` | A tremor or a slipping finger cancels a deliberate hold | A real release and re-press counts as one hold, so a hold is harder to abort | About 100 ms bridges an unsteady hand while a deliberate release still cancels (F2, R9) |
| `arm_min_gap_s` | float | 0.25 | 0.1 | 1.0 | 0.05 | `s` | `live` | A tremor's double press confirms an armed removal | A deliberate second press is ignored and the player presses again | Used only with arm then confirm (Alpha, R9). Must be at least `hold_release_grace_s` (validation rule): a slip short enough to bridge a hold must never count as a confirm. A quarter second is longer than a tremor's bounce and shorter than a deliberate second press |

Owner: Input. `hold_threshold_s` was removed in revision 1 with F1 (R9).

Owned elsewhere and pointed to, not duplicated: look sensitivity and keyboard
turn speed (`look_sens`, `key_turn`, Player Controller); deliberate-hold
durations such as Remove Piece (Building; at most 1.0 s in the MVP, F2); the R8
settings (player settings, Menus & Settings).

## Visual/Audio Requirements

Optional for a `Core` system. Input has no visuals or sounds of its own. It
supplies three things the HUD shows: the current binding's display name for
each action (control hints such as "E  Gather"), deliberate-hold progress (F2)
for a filling ring, and busy events (R5, shown to R5's accessibility floor). How they look follows the art bible's UI rules; no asset
spec is needed.

## Game Feel

Optional for a `Core` system; input latency is a feel target only this system
can own:

- **Same-frame delivery.** An action pressed during a frame is delivered to its
  listener in that frame's update; Input adds no frame of delay of its own.
- **No smoothing or acceleration on Look** (F4). Smoothing belongs, if anywhere,
  to Player Controller's feel decisions, never hidden in input.
- **Deliberate holds fill visibly.** A deliberate hold (Remove Piece) shows
  its progress from the first frame (F2), and no key ever waits for a release
  to decide what a press meant (R9).

## UI Requirements

1. **Control hints** (Home HUD, Run HUD, First-Run Guidance): a hint strip for
   each context lists its live actions (including B, Q, Tab, R and holding X)
   with the player's current binding, by its name on the player's keyboard
   layout (R6), and updates immediately after a rebind. It leaves out actions
   that do not apply in the current place (B on a run); their keys stay live
   and still refuse (R2).
2. **Hold progress ring** for deliberate holds (F2).
3. **Rebinding screen** (Menus & Settings, Vertical Slice): every action in R2
   by context, its binding, "press a key" listening state, the swap-or-cancel
   conflict prompt (R7), reset one or all, and the R8 settings. Not in the MVP
   (Open Questions 6); the MVP has Mouse sensitivity, Invert vertical look and
   the Sprint and Use Tool modes on the pause menu's Options page (Menus &
   Settings R4).
4. **Bindings-reset notice** when saved bindings could not be used (Edge Cases).
5. **"Click or press any key to look" hint** before the cursor is first
   captured (R11).
6. **Feedback** for refused "run only" or "home only" actions and the busy cue
   for presses during Frozen (R5). How both look belongs to the HUDs; the busy
   cue meets R5's floor (icon plus short text, at least 1.5 s, never colour
   alone, readable at 200% UI scale).

> **📌 UX Flag — Input**: items 1, 3, 4, 5 and 6 are player-facing. Include them when
> `/ux-design` runs for Home HUD & Panels, Run HUD and Menus & Settings, and in
> the project-wide accessibility requirements
> (`design/accessibility-requirements.md`, not yet written).

## Cross-References

| This document references | Where | What it relies on |
|---|---|---|
| `docs/architecture/adr-0001-network-model.md` | Decision 3 (Presentation) | Input raises requests and never writes state; movement is owned by the player's client |
| `docs/architecture/adr-0002-persistence.md` | Out of scope list | Settings and key bindings are not game progress and may use the preferences store |
| `design/gdd/game-data-and-tuning.md` | Tuning sets, record shape | `tuning.input`; knobs pointed to, not duplicated |
| `design/gdd/session-and-authority.md` | R3 ("The frozen flag"), R5, R9 | The published frozen flag is Frozen; refusals for wrong place; where Paused is allowed; pause and auto-pause |
| `design/gdd/pack.md` | R5, R9 | Drop Item and Alternate Click drops; the pack panel's actions; no second container on a run |
| `design/gdd/player-controller.md` | R4, Open Questions 9 | ClearToggle(action) for the sprint toggle; no jump in the MVP |
| `design/gdd/menus-and-settings.md` | R4, tensions a and b | MVP Options page with Mouse sensitivity; rebinding at Vertical Slice |
| `design/gdd/accessibility-and-options.md` | R1, R6, R7, R8, R9, F1 | Hold multiplier, arm then confirm, gather repeat, split sensitivity, restore toggles, one-handed sets, gamepad layout |
| `design/gdd/melee-combat-and-bosses.md` | R3, R4, R5 | Block, Dodge, the heavy strike as a charge action |
| `design/gdd/stealth-and-guard-ai.md` | Sneak | Sneak as a held action |
| `design/gdd/game-concept.md` | Pillar 2 | Readable danger needs controls that disappear |
| `prototypes/star-haul/index.html` | Controls text and handlers | The proven defaults: WASD, mouse or arrows to look, hold left click or Space to drill, Shift to sprint, E to interact, P or Escape to pause, release on blur |
| `docs/engine-reference/unity/modules/input.md` | Overview, Rebinding | Input System package; rebinding and saved overrides |

## Acceptance Criteria

**Type**: *Logic* criteria need an automated EditMode test with simulated
input devices (the Input System's test fixture) and an injected clock, no scene
where possible; *Integration* criteria need a PlayMode test or a documented
check; *UI* criteria need a retained screenshot in `production/qa/evidence/`.
Criteria marked **(provisional on X)** cannot be finished until X exists (a
UX spec or a spike result); criteria marked with a tier (Tier 2b, Tier 3,
Alpha) are tested when that tier is built; their Logic part is written now against fakes. The traceability table
at the end maps every rule, formula, state and edge case to its criteria.

**Actions and contexts**

1. **GIVEN** each context in turn (On Foot, Build, Run Pack, Panel, Menu,
   Frozen), **WHEN** each default key and button in R2's table is pressed,
   **THEN** exactly the action the table lists for that context fires (for
   Pause / Back, with the meaning in its context table), and no action from
   another context fires. *(Logic; R2, R4)*
2. **GIVEN** an automated search of the game code outside the Input system,
   **WHEN** it runs in CI, **THEN** it finds none of `Keyboard.current`,
   `Mouse.current`, `Gamepad.current`, `Joystick.current`, `Pointer.current`,
   `Touchscreen.current`, `InputSystem.devices` or `InputSystem.GetDevice`,
   `InputSystem.onEvent` or `InputSystem.onAnyButtonPress`, the legacy
   `UnityEngine.Input.*`, or `Event.current`, and no reference to the engine's
   `InputAction` type or its `started`, `performed` or `canceled` callbacks
   (listeners read Input's snapshot, R1). The search covers runtime
   assemblies only (Editor assemblies may use `Event.current`), skips Input's
   own assembly and the test folders, reports how many files it scanned (more
   than 0), and flags a seeded `Keyboard.current` fixture when the skip is
   removed. A panel's Quick Move code reads the modifier from the snapshot
   and passes this search.
   *(Integration, CI lint; R1)*
3. **GIVEN** On Foot at home, **WHEN** a stash panel opens, **THEN** the
   context is Panel, the cursor is free, and Move and Use Tool no longer fire;
   closing it with Pause / Back or with the action that opened it returns to On
   Foot with the cursor locked. *(Logic; R2, R4, States)*
4. **GIVEN** a run, **WHEN** the pack is opened, **THEN** the context is Run
   Pack, Move, Sprint and Use Canister still fire, Look and Use Tool do not, and
   a toggled sprint stays on. *(Logic; R4)*
5. **GIVEN** Session & Authority enters Ending Run (frozen flag set) with the
   pack open and W and E held, **WHEN** E is released and pressed again and the
   left mouse button is pressed during the wait, **THEN** neither Interact nor
   Use Tool fires and the pack panel is closed; **WHEN** the flag clears, **THEN**
   neither press is replayed, the context is On Foot, and Move resumes the same
   frame from the held W. **GIVEN** instead Pause / Back pressed during Ending
   Run, **THEN** the context is Menu (Ending Run allows Paused, its R9).
   *(Logic; R4, R5)*
6. **GIVEN** each priority pair of R4 (a menu open during Frozen; a panel open
   when Frozen starts), **THEN** the active
   context is the higher one in R4's order. *(Logic; R4)*
7. **GIVEN** Use Tool held and drilling, **WHEN** the window loses focus and
   comes back with the button still down, **THEN** Use Tool was released at the
   focus loss and does not fire again until released and pressed again; with
   auto-pause on, the Menu context opened at the focus loss. Driven through
   the injected focus provider (AC 26), with the real-window version as a
   documented manual check. *(Integration; R5)*
8. **GIVEN** a fake Oxygen request handler that refuses at home, **WHEN** Use
   Canister is pressed at home, **THEN** the request is raised (not hidden) and
   Input does not disable the action; **GIVEN** B pressed on a run with a fake
   Building that refuses, **THEN** Input raised the request once and the
   context stays On Foot. *(Logic; R2)*
9. **GIVEN** Build, **WHEN** Pause / Back is pressed, **THEN** the
   context is On Foot with no menu; a second press opens the pause menu.
   *(Logic; R2, States)*
10. **GIVEN** a press in a frame, **WHEN** its listener runs, **THEN** the
    listener records the same frame number as the press, and the press is
    delivered once only. *(Integration; R3, Game Feel)*

**Keys, rebinding and settings**

11. **GIVEN** an AZERTY layout, **WHEN** the player presses the keys in the
    QWERTY W A S D positions (Z Q S D), **THEN** Move responds and the binding
    display name for forward is "Z". *(Logic; R6)*
12. **GIVEN** Interact bound to E, **WHEN** Interact is rebound to H through
    the rebinding rules, **THEN** H triggers Interact, E does nothing in On
    Foot, the binding display name is "H", the stash panel closes on H, and the
    saved overrides reload with H after a simulated restart. *(Logic; R2, R7)*
13. **GIVEN** the player binds Sprint to E in On Foot (used by Interact),
    **WHEN** confirming, **THEN** the rule returns a conflict naming Interact
    and offers swap or cancel, and the stored bindings never hold two actions
    on one key in one context; binding the W part of Move to E conflicts the
    same way. **GIVEN** Interact rebound to H and Quick Move rebound to E (so E
    is used in Panel only), **THEN** binding Sprint to E in On Foot raises no
    conflict. **GIVEN** the defaults, **WHEN** the forward part of Move is bound
    to the Up arrow, **THEN** the conflict names Look Up/Down (On Foot, Build)
    and Navigate (Run Pack), only cancel is offered, and nothing is saved.
    **GIVEN** a swap whose displaced action would conflict in another of its
    contexts, **THEN** only cancel is offered. **GIVEN** a Panel, **WHEN** the
    left mouse button is clicked with Left Shift held, **THEN** the snapshot
    reports Click and Quick Move's modifier held in the same frame (Click is
    not suppressed); **GIVEN** Run Pack, **WHEN** the same is done, **THEN**
    Sprint and Click fire and no Quick Move modifier is reported. *(Logic; R1,
    R2, R7)*
14. **GIVEN** an attempt to bind any action to Escape or the main Enter key,
    **THEN** it is refused, and numpad Enter can be bound; **GIVEN** Pause / Back rebound to F1 and P removed, **THEN** F1 and
    Escape both work as Pause / Back and P does nothing. *(Logic; R7)*
15. **GIVEN** saved overrides naming a path the engine cannot resolve, **WHEN**
    the game starts, **THEN** that action uses its default and one notice
    event names it; **GIVEN** unreadable overrides text, **THEN** all defaults
    and one notice, and the game save is untouched. *(Logic; Edge Cases)*
16. **GIVEN** Sprint mode toggle, **WHEN** Shift is pressed, **THEN** sprint
    starts; pressed again, it stops; a home panel opening while sprinting ends
    it. **GIVEN** Use Tool mode toggle, **THEN** one press starts drilling, the
    next stops, and a context change or focus loss turns it off. *(Logic; R5,
    R8)*
17. **(a, MVP)** **GIVEN** the settings schema, **THEN** it offers a toggle for
    exactly Sprint and Use Tool, and Remove Piece has none. **(b, Tier 2b)**
    **THEN** it also offers Sneak. **(c, Tier 3)** **THEN** Block has none;
    **GIVEN** Use Tool mode toggle and a fake Tools & Gear reporting the
    equipped item as a charge action, **THEN** Use Tool behaves as held.
    *(Logic; R8, R9)*
18. **GIVEN** mouse sensitivity set to 0.05 or 6, **THEN** it is clamped to 0.1
    and 5; **GIVEN** keyboard look speed 2 and invert on, **THEN** Turn values
    double and Up arrow looks down; **GIVEN** (Alpha) split sensitivity with
    `m_x` 2 and `m_y` 0.5, **THEN** dx 10, dy 10 gives (20, 5). *(Logic; R8, F4)*

**Formulas and holds**

19. **GIVEN** Remove Piece with a 0.6 s hold and an injected clock, **WHEN**
    held 0.3 s, **THEN** progress is 0.5; released at 0.4 s, **THEN** nothing
    fires; held 0.6 s, **THEN** it fires once and not again while still held;
    **GIVEN** a context change at 0.4 s, **THEN** it is cancelled. **GIVEN** a
    0.1 s grace, **WHEN** released at 0.3 s for 0.05 s and pressed again,
    **THEN** it fires once at 0.6 s; released for 0.15 s, or for exactly 0.1 s,
    **THEN** it is cancelled; a context change during the grace cancels at
    once. (Rejecting a `hold_duration_s` above 1.0 is Game Data & Tuning's
    validation test, not this one.) The injected clock counts whole
    milliseconds, so the 0.1 s grace boundary is exact. **GIVEN** progress
    reaching 1 during a bridged release, **THEN** it fires on the re-press.
    **GIVEN** (Alpha) `hold_mult` 0.5 and a 0.2 s hold, **THEN** `hold_eff_s` is
    0.2 (the floor). **GIVEN** (Alpha) `hold_mult` 2, **THEN** progress is 0.5 at 0.6 s
    and it fires at 1.2 s; `hold_mult` 3 with a 1.0 s hold fires at 3.0 s.
    *(Logic; F2, R9, R5)*
20. **GIVEN** the R2 action list, **THEN** no key is bound to an action with a
    tap meaning and another with a hold meaning in the same context, and no
    action in the actions asset has a Tap, SlowTap, MultiTap or Hold
    interaction. *(Logic; R9)*
21. **GIVEN** W and D held, **THEN** move is (0.707, 0.707) ±0.001; W and S
    held, **THEN** the forward part is 0; no keys, **THEN** (0, 0). **GIVEN** a
    stick at 0.1 with dead zone 0.15, **THEN** 0; at 0.15, **THEN** 0; at 0.575,
    **THEN** length 0.5 ±0.001; at 1.0, **THEN** length 1. *(Logic; F3)*
22. **GIVEN** dx 40, dy −10, sensitivity 1.5, invert off, **THEN** look_input
    is (60, −15); with invert on, **THEN** (60, 15); the same input twice in a
    row gives the same output (no smoothing), at any frame time (no frame-time
    factor); the first delta after the cursor is captured again is 0; mouse
    movement before the cursor is captured gives (0, 0). *(Logic; F4, R11)*
23. **GIVEN** 3 tools at index 2 and one notch down, **THEN** index 0;
    **GIVEN** index 0 and one notch up, **THEN** index 2; **GIVEN** `count` 1,
    **THEN** index 0 always; **GIVEN** 0.25 notch per frame (exact in binary),
    **THEN** one step on frame 4; **GIVEN** a flick of 6 notches in one frame
    with `max_steps_per_frame` 1, **THEN** one step that frame, `acc_notches`
    0 after the flick, 0 steps the next frame with no new scroll, and one notch
    up on the frame after gives −1 step;
    **GIVEN** an engine scroll.y of +1 notch (wheel away), **THEN** −1 step;
    **GIVEN** a context change, **THEN** the remainder is 0.
    *(Logic; F5; provisional on Open Question 5 for `notch_size`)*

**Devices, cursor and cross-system**

24. **GIVEN** an MVP build and a simulated gamepad, **WHEN** N frames of
    simulated events covering every gamepad control are replayed in a PlayMode
    test, **THEN** 0 actions are performed, the UI's selected object is
    unchanged, and the log has 0 warnings or errors. *(Integration; R10)*
25. **GIVEN** the mouse device removed in a PlayMode test, **WHEN** the player
    uses the arrow keys, F, G, `[`, `]`, Navigate, Confirm and Quick Move,
    **THEN** the view's yaw and pitch change, Use Tool is performed, Build Mode
    and Place are requested, Next and Previous Piece are performed, a Quick
    Move is raised in a stash panel, and in Run Pack a Drop for the selected
    slot is raised. *(Integration; R2, Edge Cases)*
26. **GIVEN** the cursor not yet captured, **WHEN** a key is pressed, **THEN**
    the cursor is captured and that key fires no action until released;
    **WHEN** instead the left mouse button captures it with a drill equipped,
    **THEN** Use Tool does not fire. **GIVEN** an injected focus and lock-state
    provider reporting a focus loss (or a lock loss, if the Open Question 5
    spike keeps lock-loss detection) while Use Tool is held, **THEN** within one
    frame Use Tool is released and, with auto-pause on in a pausable state,
    solo, the Menu context is requested. *(Logic; R5, R11)*
27. **GIVEN** both Use Tool bindings held, **WHEN** one is released, **THEN**
    Use Tool stays held until both are released. *(Logic; Edge Cases)*
28. **GIVEN** a test catalog setting `max_steps_per_frame` to 3 and
    `stick_deadzone` to 0.2, **WHEN** Input is built, **THEN** F5 and F3 use
    them (tuning reached Input through its own set), and a live revision
    changing `max_steps_per_frame` to 2 takes effect the frame it is
    published. *(Logic; Game Data & Tuning R10)*
29. **GIVEN** the On Foot, Build, Run Pack and Panel contexts, **THEN**
    screenshots show each context's hint strip with its live actions and
    current bindings, the "click or press any key to look" hint, and, after an
    AZERTY layout switch, "Z" for forward. *(UI; UI Requirements 1 and 5, R6;
    provisional on the Home HUD & Panels and Run HUD UX specs)*
30. **GIVEN** the rebinding screen, **THEN** screenshots show the listening
    state, the swap-or-cancel prompt and the bindings-reset notice. *(UI; UI
    Requirements 3 and 4; Vertical Slice, when Menus & Settings' rebinding
    screen arrives)*

**Added in revision 2**

31. **GIVEN** the Frozen context and an injected clock with
    `busy_cue_interval_s` 1.0, **WHEN** E is freshly pressed, **THEN** one busy
    event is raised; pressed again 0.5 s later, **THEN** none; again at 1.1 s,
    **THEN** one more. **GIVEN** W and E held when Frozen began, **THEN** they
    raise no busy event while held; Move input during Frozen raises none.
    *(Logic; R5)*
32. **GIVEN** Use Tool's left mouse button held, **WHEN** the context changes,
    the window regains focus, or the cursor is captured, **THEN** that button
    fires no Button action, even if the device reports it as newly pressed
    after refocus, until it is released; the next press fires normally.
    *(Logic; R5, R11)*
33. **GIVEN** Sprint mode toggle with sprint toggled on, **WHEN**
    ClearToggle(Sprint) is called, **THEN** sprint is off; called again,
    **THEN** nothing changes; **GIVEN** Use Tool toggled on, **THEN**
    ClearToggle(Use Tool) turns it off. *(Logic; R8)*
34. **GIVEN** Sprint mode toggle with sprint on in On Foot, **WHEN** build
    mode is entered and left, **THEN** sprint stays on; **GIVEN** hold mode
    with Left Shift held, **WHEN** the pack is opened on a run, **THEN** the
    player keeps sprinting; **WHEN** Frozen begins and ends, **THEN** a toggled
    sprint is still on; **WHEN** a home panel or a menu begins, **THEN** a
    toggled sprint is off. *(Logic; R4, R5)*
35. **GIVEN** a fake Session & Authority publishing its frozen flag, **THEN**
    the context is Frozen exactly while the flag is set and no menu is open.
    **GIVEN** Frozen in Starting, Loading, Resolving or Stopping, **WHEN**
    Pause / Back is pressed, **THEN** no menu opens and one busy event is
    raised; **WHEN** the window loses focus with auto-pause on, **THEN** no
    menu opens. **GIVEN** Frozen in Launching Run, solo, **THEN** Pause / Back
    opens the pause menu. *(Logic; R2, R4, States)*
36. **GIVEN** Build, **WHEN** `]` is pressed once, **THEN** Next Piece is
    performed once; **WHEN** `[` is held for 60 frames, **THEN** Previous Piece
    is performed exactly once; **WHEN** an arrow key is held 60 frames in a
    panel, **THEN** Navigate moves one step (the UI's own repeat is off);
    **WHEN** E is held 60 frames On Foot, **THEN** Interact is pressed once and
    reported held for all 60 frames (the held state Gathering's repeat reads,
    Accessibility & Options R7). *(Logic; R2)*
37. **GIVEN** Run Pack, **WHEN** Tab is pressed, **THEN** the pack closes;
    **GIVEN** a stash panel open, **WHEN** E or Tab is pressed, **THEN** it
    closes; **GIVEN** Quick Move rebound to E in Panel, **THEN** the rule
    returns a conflict naming Interact. *(Logic; R2, R4, R7)*
38. **GIVEN** a fake Pack on a run, **WHEN** G is pressed On Foot, **THEN**
    Drop Item is performed once with no slot passed (Pack picks the slot by its
    own rule, pack.md R5); **WHEN** G is pressed in Run Pack with slot 3 selected,
    **THEN** Drop Item is performed once with slot 3 passed; **GIVEN** a home
    Panel, **THEN** G fires Alternate Click; **GIVEN** On Foot at home, **THEN**
    the Drop Item request is still raised (Pack refuses). *(Logic; R2)*
39. **GIVEN** a keyboard-only player on a run with the pack open and a
    debug-spawned creature attacking, **WHEN** a playtester tries to escape,
    **THEN** they move at least 5 m with Move and Sprint while the pack is open
    and close it with one key press (Tab or Escape); notes and a screenshot go
    in `production/qa/evidence/`. *(Integration, documented playtest; R4, Edge
    Cases)*

**Added in revision 3**

40. **GIVEN** Sprint bound to Left Shift and Interact to E in On Foot, **WHEN**
    Sprint is rebound to E and the player chooses swap, **THEN** Sprint is on E
    and Interact on Left Shift; **WHEN** "Reset all" is used, **THEN** every
    action has its default and the saved overrides are empty. **GIVEN**
    Interact rebound to H and Rotate Piece to T, **WHEN** "Reset" is used for
    Interact alone, **THEN** Interact is on E and Rotate Piece stays on T.
    *(Logic; R7)*
41. **GIVEN** hold mode with Left Shift held when Frozen begins, **WHEN** the
    flag clears, **THEN** Sprint is held that frame with no re-press; the same
    after a menu closes. **GIVEN** Use Tool held through the same wait, **THEN**
    it does not fire until released and pressed again. *(Logic; R5)*
42. **(Tier 2b)** **GIVEN** On Foot on a run with Left Ctrl held, **THEN**
    Sneak is held; **WHEN** Left Shift is pressed, **THEN** Sprint is active and
    Sneak is not; **WHEN** Left Shift is released with Ctrl still held, **THEN**
    Sneak is active again; **WHEN** both are released, **THEN** neither. **GIVEN**
    Sneak toggled on, **WHEN** Sprint is pressed, **THEN** the Sneak toggle is
    off; **GIVEN** Sprint toggled on, **WHEN** Sneak is pressed, **THEN** the
    Sprint toggle is off. **GIVEN** Sneak held or toggled, **WHEN** the pack is
    opened (Run Pack) or build mode entered, **THEN** Sneak stays active;
    **WHEN** Frozen begins and ends, **THEN** a toggled Sneak is still on;
    **WHEN** a home Panel or a Menu opens, **THEN** it is off;
    ClearToggle(Sneak) clears it. *(Logic; R4, R5, R8, Later-tier additions)*
43. **(Tier 3)** **GIVEN** On Foot, **WHEN** the right mouse button is held
    without a weapon equipped, **THEN** Block is reported held every frame and
    the request reaches Melee's fake (which refuses); **WHEN** Space is
    pressed, **THEN** Dodge fires once; **GIVEN** Run Pack or Build, **THEN**
    Space and the right mouse button fire neither Dodge nor Block. *(Logic;
    Later-tier additions)*
44. **(Tier 3)** **GIVEN** a weapon equipped and an injected clock, **WHEN**
    the left mouse button goes down, **THEN** Use Tool's press is delivered
    that frame with its frame time t0 (not on release); held 0.7 s, **THEN**
    the snapshot reports held every frame with the press frame time still t0,
    and released-this-frame at t0 + 0.7 s, so the owner can measure 0.7 s; no
    hold progress is reported and no Tap, Hold or SlowTap interaction is
    involved. *(Logic; R9)*
45. **(Alpha)** **GIVEN** Holds set to arm then confirm, `arm_window_s` 3 and
    an injected clock, **WHEN** X is pressed, **THEN** Remove Piece reports
    progress 1 with the armed flag and does not fire; pressed again at 2 s,
    **THEN** it fires once; **GIVEN** armed, **WHEN** 3.1 s pass, or Rotate
    Piece is pressed, or the context changes, or focus is lost, or Building's
    fake calls Disarm(Remove Piece), **THEN** it disarms and a later X arms
    again without firing. **GIVEN** `arm_min_gap_s` 0.25, **WHEN** X is
    released 0.05 s after arming and pressed again at 0.1 s, **THEN** nothing
    fires and it stays armed; pressed again at 0.3 s, **THEN** it fires once.
    **GIVEN** armed, **WHEN** the player walks with Move, turns with Look and
    sprints, **THEN** it stays armed. *(Logic; R9, R5, R8)*
46. **GIVEN** the Menu context on a sub-screen of the pause menu, **WHEN**
    Escape is pressed once, **THEN** the menu goes back exactly one screen; on
    the top screen, Escape unpauses, the context is the one before Menu, and a
    button held through the menu stays latched. *(Logic; R7, States)*

**Added in revision 4**

47. **GIVEN** a co-op session (pause unavailable) with Sprint toggled on and W
    held, **WHEN** the injected focus provider reports a focus loss, **THEN**
    no menu opens, held buttons are released, the Sprint toggle is off (and is
    not restored with "Restore toggles" on, Alpha), and Move reads (0, 0)
    until focus returns. *(Logic; R5)*
48. **GIVEN** the cursor not yet captured, **WHEN** Escape is pressed, **THEN**
    the cursor is not captured and Pause / Back fires (the pause menu opens).
    **GIVEN** On Foot with the cursor captured, **WHEN** a stash panel opens
    and closes, a menu opens and closes, or Frozen begins and ends, with the
    window focused throughout, **THEN** the cursor is captured again the frame
    On Foot returns with no press, the first mouse delta is 0, and during
    Frozen the cursor was locked and hidden. *(Logic; R11)*
49. **(Alpha)** **GIVEN** each shipped default set (standard, one-handed left,
    one-handed right), **WHEN** R7's conflict check runs over every context,
    **THEN** it reports 0 conflicts, and every action live in a context has a
    binding in that set (for the no-mouse look rows, a keyboard binding for Use
    Tool, Place, Remove Piece, Navigate and Confirm). The standard set is
    checked now. *(Logic; R7)*
50. **GIVEN** On Foot with the Right arrow held (turning), **WHEN** the pack is
    opened on a run, **THEN** Navigate does not move the selection until the
    arrow is released and pressed again; **GIVEN** On Foot or Build, **THEN**
    the UI actions are disabled and a click reaches no UI. *(Logic; R1, R5)*
51. **GIVEN** a home stash panel open with Left Shift held, **WHEN** the panel
    closes with E, **THEN** the player is not sprinting until Shift is released
    and pressed again. **(Tier 2b)** **GIVEN** Sneak toggled on when Frozen
    begins, and Left Shift pressed and held during the wait, **WHEN** the wait
    ends, **THEN** Sneak is active, Sprint is not, and the Sneak toggle is
    still on (the mode in force when the context was left resumes). *(Logic;
    R5, Later-tier additions)*
52. **GIVEN** build mode on and F held when the frozen flag sets, **WHEN** it
    clears, **THEN** the context is Build and Place does not fire until F is
    released and pressed again. **GIVEN** Build facing a stash, **WHEN**
    Interact is pressed, **THEN** the context is On Foot and no panel request is
    raised; a second Interact raises the stash request. *(Logic; States, R2,
    Edge Cases)*

**Traceability**

| Rule, formula, state or edge case | Criteria |
|---|---|
| R1 Actions, not keys, the snapshot, UI actions gated | 2, 13, 50 |
| R2 Action list, Pause / Back table, closing panels, no auto-repeat, Quick Move shift-click, held Interact | 1, 3, 8, 9, 12, 13, 25, 35, 36, 37, 38 |
| R3 Delivery | 10 |
| R4 Contexts, Run Pack, Locomotion group, close only, priority | 1, 3, 4, 5, 6, 34, 35, 37, 39, 42 |
| R5 Releasing buttons, latch, axes and hold-mode Sprint resume, busy cue, focus loss with no menu, Panel exit latch, mode resume | 5, 7, 16, 19, 26, 31, 32, 34, 41, 45, 47, 50, 51 |
| R6 Keys by position | 11, 29 (29 includes the hint refresh after a live layout switch) |
| R7 Rebinding, conflicts in every context, reserved keys, swap and reset, default sets pass, Escape in menus | 12, 13, 14, 37, 40, 46, 49 |
| R8 Settings, ClearToggle, Disarm | 16, 17, 18, 33, 42, 45 |
| R9 Deliberate holds, hold multiplier, arm then confirm, charge actions, no tap-or-hold keys | 17, 19, 20, 44, 45 |
| R10 Devices | 24 |
| R11 Cursor capture, Escape never captures, re-capture on return, focus | 22, 26, 32, 48 |
| F2, F3, F4, F5 | 19; 21; 18, 22; 23 |
| States and transitions | 3, 4, 5, 9, 34, 35, 41, 46 (Menu → previous context), 52 (Frozen → Build, Build → On Foot by Interact) |
| Edge cases: focus (co-op too), Frozen, panels (Shift held on closing), bindings, devices, simultaneous input, Turn in Run Pack, Sneak, arming, Escape in menus, Interact in Build | 5, 7, 15, 25, 26, 27, 31, 36, 39, 42, 45, 46, 47, 51, 52 (tool change: Tools & Gear's criteria) |
| Later-tier additions (Sneak, Block, Dodge, weapon Use Tool) | 42, 43, 44 |
| UI Requirements 1, 2, 4, 5 | 29, 19 (ring model), 30, 29 |
| UI Requirement 3 | Partly: 30 shows the listening state, conflict prompt and reset notice (Vertical Slice); the full screen is Menus & Settings' |
| UI Requirement 6 | 8 and 31 (the events reach the HUD); how they look is the HUD specs' |

## Open Questions

| # | Question | Owner | Resolve by |
|---|---|---|---|
| 1 | **Closed (revision 2; updated revision 3).** Jump and Crouch: Player Controller decided no jump; Space is unbound in the MVP and is Dodge from Tier 3 (R2, Later-tier additions) | Player Controller design doc | Closed |
| 2 | Gamepad default layout and stick feel; Steam Input support **Answered 2026-11-29 by Accessibility & Options R9 (gamepad layout); Steam Input support stays a platform decision.** | Accessibility & Options, with Player Controller | Done |
| 3 | **Answered (2026-11-29):** the systems index row 3 now lists Game Data & Tuning. The systems index lists no upstream system for row 3; this document reads `tuning.input` (Game Data & Tuning) and the session state (Session & Authority, soft). Add Game Data & Tuning to row 3's "Depends On" | producer, at the next `/consistency-check` or `/map-systems` update | Before stories |
| 4 | **Answered by Pack R9 (revision 2)** for the pack panel: Pack owns its panel actions; Alternate Click (and G) drops on a run; the pack panel makes no slot moves. The stash and workbench panels' moves stay with Stash and Crafting | Stash, Crafting design docs | When designed |
| 5 | **Input spike, before the first input story** (gameplay-programmer): (a) confirm the scroll delta behaviour set in the InputSettings asset and record the chosen `notch_size` in the engine reference (F5); (b) F4's delta units: whether "raw counts" holds outside Windows players; (c) whether the cursor lock state reports a real loss on Windows without a focus change. If it does not, Input keeps relying on focus only (R11); (d) the mouse delta's +y direction (F4's sign); (e) whether runtime UI Toolkit routes through the Input System UI module, so a gamepad cannot reach it (R10); (f) whether a standalone build re-applies the cursor lock by itself when focus returns (R11). Record the answers in `docs/engine-reference/unity/modules/input.md` | gameplay-programmer | **Before** the first input story |
| 6 | **Answered by Menus & Settings R4 (its tensions a and b; updated revision 4).** The MVP pause menu has an Options page with Mouse sensitivity, Invert vertical look, Sprint mode and Use Tool mode (and field of view, Reduce motion, master volume, auto-pause); the rebinding screen and Keyboard look speed arrive at Vertical Slice. Until then players get Keyboard look speed 1.0 and the default bindings (R2); development builds can set both. Remaining gap, accepted and recorded: no rebinding and no keyboard look speed for MVP players. The revision 3 advisory request (invert and toggles in the MVP) was taken up by Menus & Settings R4 | Menus & Settings, accessibility | Rebinding and the rest at Vertical Slice |
| 7 | **Ping** (co-op): reserve an action and a default key when co-op is designed | Co-op Sessions | Before Tier 2a |
| 8 | Hammer repair (Use Tool on foot) versus build mode: how the two relate | Building design doc | When Building is designed |
| 9 | Further assistive options: a player multiplier for deliberate-hold durations or an arm-then-confirm alternative, split horizontal and vertical mouse sensitivity, restoring a toggle after a context change, a one-handed preset **Answered 2026-11-29 by Accessibility & Options R1, R6 to R8 (hold multiplier, arm then confirm, split sensitivity, restored toggles, one-handed layouts).** | Accessibility & Options | Done |
| 10 | **Rebinding mechanics** (deferred to the rebinding story): Escape cancels listening; Enter, mouse position, delta and scroll cannot be bound; listening starts after the opening click is released; after loading saved overrides, each binding's resolved controls are checked to find unresolvable paths (Edge Cases) | ui-programmer, gameplay-programmer | Rebinding story |
| 11 | **Implementation details of R6 and R10** (deferred to the story): the binding mask and the two default action sources (the UI input module's actions asset and the project-wide actions); positional binding paths and display strings | gameplay-programmer | First input story |
| 12 | A "press again" cue for a held button the latch ignores (R5) | ux-designer, HUD design docs | HUD UX specs |
| 13 | **Resolved (2026-11-29): Pack's panel now closes with Open Pack or Back, and G drops the cheapest slot.** **Sibling drift, reported to owners**: Pack's "Close Panel" name (its R9, line "Closing: Open Pack again, Escape, or Close Panel (Input)") and its R5 drop wording need a note matching R2 (G in Run Pack drops the selected slot); Player Controller's pixel units (`rad_per_px`) versus F4's raw counts; Session & Authority's Dependencies row for Player Controller still says "Not written". Still open on 2026-11-29 for Pack and Player Controller | Pack, Player Controller, Session & Authority owners | Their next revisions |
| 14 | **Applied in the owners' docs (2026-11-29); kept for the record.** **Requests from the third review**: **Melee Combat & Bosses**: restate R3 so the strike's wind-up starts on press and is heavy if still held at `heavy_hold_s` (a charge action, R9); confirm a toggled Use Tool does not apply to weapons; own any press buffering during recovery. **Accessibility & Options**: its R9 gamepad layout collides with the later-tier actions (Dodge vs B as Back in On Foot; Sneak vs left stick click as Sprint); narrow "Restore toggles" (R1) to Sprint and Sneak, never Use Tool (R5); add Sneak, Block and Dodge to the one-handed sets (R8) and give Block a keyboard alternate there; correct F1's tremor example (the release grace, not a longer hold, protects against slips) and consider exposing `hold_release_grace_s` as a player setting. **Player Controller**: Sneak's speed and noise states persist across Build and Run Pack (Later-tier additions); `look_sens` unit. **Pack**: line 227's "Close Panel" | Melee, Accessibility & Options, Player Controller, Pack owners | Their next revisions |
| 15 | **Implementation notes for the input ADR or first input story** (from the third review's engine check; behaviour is fixed above, mechanism is not): action maps grouped so the Locomotion group stays enabled across On Foot, Build and Run Pack and hold-mode Sprint and Sneak read the key as it is after a map change (R5); the UI input module given this project's UI map with Navigate repeat off and no cancel action (R2, R7, R10); restricting the actions asset to keyboard and mouse (R10); background behaviour, Editor play-mode input behaviour, dynamic update and Input running before its listeners (R3, R5); scroll read once per frame (F5); stable binding IDs for saved overrides and Escape/Enter excluded from rebinding (R7); the package version installed with 6.3 | gameplay-programmer, technical-director | Input ADR / first input story |
| 16 | **Interact arbiter.** One owner must decide what a single Interact (E) press means when a gather spot, a stash, a workbench and a loose unit are all in reach (today Gathering, Stash, Crafting and Pack each claim E for their own target). Input delivers one press; which system receives it is not decided. Owner to be named by the technical director (raised by the Gathering review, 2026-11-29). | technical-director | Before epics |
| 17 | **Requests from the fourth review (2026-11-29), for the owners' next revisions.** **Accessibility & Options**: the one-handed sets fail R7's requirement as written (left: Block on Q meets Use Canister on Q in On Foot, Look up/down on R/F meets Rotate Piece R and Place F in Build, so the no-mouse rows have no keyboard Use Tool or Place; right: Open Pack on P meets Pause / Back's P); add keyboard paths for Remove Piece, Next/Previous Piece, Navigate and a second Confirm binding; reword R6 so the owner disarms through Input's Disarm(action) when its target changes, and add the release-and-gap rule (`arm_min_gap_s`) to R6; consider scaling `arm_window_s` with the hold multiplier; a toggle or arm option for Block. **Player Controller**: its ClearToggle stop and turn triggers apply to Sprint only, never to Sneak (stopping is how a sneak is used). **Melee Combat & Bosses**: a keyboard default for Block (V suggested) so Tier 3 stays keyboard-playable; whether Dodge should be live in Run Pack (a scope change for Melee; recorded as a tension in Later-tier additions); `heavy_hold_s` timed on Input's real-time clock and press frame time. **Home HUD & Panels, Run HUD**: show each toggle's on/off state; a new busy event restarts the cue's 1.5 s timer rather than stacking; the Frozen state shown on its own so held input gets feedback; the hint strip's readability floor and overflow order, and the arrow keys' meaning per context. **Stash, Crafting**: whether long panel lists need a UI scroll action (R2 has none in Panel) | Accessibility & Options, Player Controller, Melee, HUD, Stash and Crafting owners | Their next revisions |
| 18 | **A gamepad look curve** (Player Controller's fourth review): F4 covers mouse look; the right stick's response curve after `stick_deadzone` (and whether it is a player setting) is not designed. Gamepad is Alpha (R10, Accessibility & Options R9). | Input, Player Controller | Alpha (with the gamepad layout) |

### Decisions taken on the designer's behalf (2026-11-27, autonomous mode)

Logged in `production/session-logs/decision-log.md`; each can be reversed:

1. Player Fantasy is indirect: "The controls disappear", supported by "Your
   hands, your keys".
2. Keyboard and mouse only in the MVP; gamepad designed in and laid out in
   Alpha (R10).
3. The prototype's controls carry over: WASD, mouse or arrow keys to look, hold
   left click **or Space** to use the tool, Shift to sprint, E to interact,
   Escape or P to pause (R2). (Space superseded by decision 13: F instead)
4. Build mode on B, rotate on R, cycle pieces with the scroll wheel, remove a
   piece by **holding** X; oxygen canister on Q; pack on Tab; tools on 1 to 3
   (R2).
5. Sprint and Use Tool are holds by default, each with a toggle setting; Remove
   Piece has no toggle (R8).
6. No presses are buffered across a context change, and every held action is
   released on focus loss or context change (R5).
7. Keys are bound by position, so AZERTY works without rebinding (R6).
8. Pause / Back can never be unbound, and Escape always works (R7).

Added in revision 1 (2026-11-28), from the creative-director's rulings in the
first `/design-review`; also logged in the decision log:

9. **Pause / Back is one action** whose meaning depends on the context; Close
   Panel and Cancel are folded into it, and a panel also closes on the action
   that opened it. Escape and Enter are reserved (R2, R7).
10. **The pack on a run is not modal** (Run Pack): Move, Sprint and Use
    Canister stay live; home panels stay modal (R4).
11. **Drop Item** on G (and Alternate Click in the pack panel) (R2).
12. **Fresh presses only for buttons**; Move and Look resume from the keys as
    they are; a toggled Sprint resets (R5).
13. **Space is unbound**, kept for a future Jump; the keyboard "do it" key is
    F (Use Tool, Place, Quick Move) (R2). (Revision 3: Space is Dodge from
    Tier 3; no jump is planned.)
14. **The tap-or-hold timer is cut** (F1, `hold_threshold_s`); no key carries
    both a tap and a hold meaning unless the tap fires on press (R9).
15. **The whole MVP is playable from the keyboard**: Place on F, Cycle Piece on
    `[` `]`, Navigate, Confirm and Quick Move in panels, any key captures the
    cursor (R2, R11). (`[` `]` became Next Piece and Previous Piece in
    decision 28.)
16. **Scroll keeps its own remainder** and wraps correctly for negative steps
    (F5); `notch_size` is measured before stories. (Revision 2: chosen in the
    InputSettings asset and confirmed by the Open Questions 5 spike.)
17. **The UI uses a keyboard-and-mouse-only scheme** in the MVP, so a gamepad
    cannot move menus (R10).
18. A keyboard look speed setting is added, and invert covers the arrow keys
    (R8). The missing rebinding screen in the MVP is a recorded gap (Open
    Questions 6).

Added in revision 2 (2026-11-28), from the creative-director's rulings in the
second `/design-review`; also logged in the decision log:

19. **(a) Quick Move leaves Run Pack**, with its Shift chord; in Panel the chord
    suppresses Click; every key of a composite binding counts in the conflict
    check (R2, R7). (Revision 3: the chord became a shift-click the panel
    reads, decision 41.)
20. **(b) Close-only actions**: Open Pack in Run Pack and Panel, Interact in
    Panel; both count in conflict checks (R2, R4, R7).
21. **(c) No panels from Build**: Interact in Build leaves build mode; a second
    Interact acts on the target (R2, States).
22. **(d) Drop Item (G)** is live in Run Pack on the selected slot, is
    Alternate Click's keyboard default in Panel, and On Foot drops the cheapest
    filled slot, matching Pack R5 (R2).
23. **(e) Locomotion group**: Move and Sprint stay live through On Foot, Build
    and Run Pack; a toggled sprint resets only on a change to Panel, Menu or
    Frozen (R4, R5).
24. **(f) Frozen is Session & Authority's published frozen flag** (its R3);
    Pause / Back and auto-pause open the pause menu only where its R9 allows
    Paused; elsewhere Pause / Back raises the busy cue and focus loss does
    nothing (R2, R4, States).
25. **(g) Input owns the busy cue's trigger**, throttled by
    `busy_cue_interval_s`; the HUD presents it to R5's accessibility floor (R5).
26. **(h) No control settings screen in the MVP**: Open Question 6 widened to
    all five R8 settings and rebinding; the Overview and Player Fantasy no
    longer claim player access in the MVP.
27. **(i) The latch**: controls held at a context change, refocus or cursor
    capture fire no Button action until released; the capturing press never
    fires an action (R5, R11).
28. **(j) Next Piece and Previous Piece** are Button actions on `]` and `[`,
    outside F5; Cycle Piece keeps the wheel only (R2, F5).
29. **(k) Lock-loss detection is dropped** until a spike shows it works on
    Windows; focus covers cursor loss (R11, Open Questions 5).
30. **(l) ClearToggle(action)** is defined for Sprint and Use Tool (R8).
31. **(m) Remove Piece holds are capped at 1.0 s** in the MVP, with a release
    grace `hold_release_grace_s` (F2, R9).
32. **(n) Turn is unavailable in Run Pack**: accepted as a pillar tension,
    checked by a playtest (R4, Edge Cases, AC 39).

Ruling (h)'s recommended Controls page in the MVP pause menu was answered by
Menus & Settings R4 (an Options page with Mouse sensitivity; Open Questions 6).

Added in revision 3 (2026-11-29), from the creative-director's rulings in the
third `/design-review`; taken under the designer's standing approval:

33. **(a) Sneak is a full Locomotion member** (On Foot, Build, Run Pack), so
    opening the pack never ends a sneak (Later-tier additions, R4).
34. **(b) Sprint and Sneak are mutually exclusive modes**: the latest press
    sets the mode, releasing the active key hands over to the other if held,
    each press clears the other's toggle; Sneak gets a toggle setting, R5's
    reset and ClearToggle (R8).
35. **(c) Charge actions** are R9's one allowed tap-and-hold shape: the press
    acts at once and the hold only changes the result; a toggled Use Tool does
    not apply; Melee owns the threshold (request in Open Questions 14).
36. **(d) Gamepad defaults** leave the later-tier table; Accessibility &
    Options R9 owns them.
37. **(e) Block's context is On Foot**; "weapon equipped" is Melee's refusal.
38. **(f) Space** is unbound in the MVP and Dodge from Tier 3.
39. **(g) Accessibility & Options sync**: F2 times `hold_eff_s`; Input owns
    the armed state and its timer; Input never repeats a press but reports
    Interact held for gather repeat; F4 takes `m_x`, `m_y`; restore toggles
    cover Sprint and Sneak only (request in Open Questions 14).
40. **(h) Menus & Settings R4** answers Open Questions 6: Mouse sensitivity is
    player-facing in the MVP; the rest at Vertical Slice.
41. **(i) Behaviour guarantees**: listeners read Input's snapshot only (R1);
    hold-mode Sprint and Sneak resume after Frozen or a menu without a
    re-press (R5); Quick Move's mouse shortcut is a shift-click the panel reads
    (R2). Action-map structure and package settings go to the input ADR or
    first story (Open Questions 15).
42. **(j) Acceptance criteria**: AC5 rewritten; 40 to 46 added (swap and
    reset, held Sprint after a wait, Sneak, Block and Dodge, charge actions,
    arm then confirm, Escape in menus); provisional marks removed where the
    design doc now exists; traceability extended.
43. **(k) Housekeeping**: Downstream table and bidirectional check refreshed;
    Last Verified 2026-11-29.

Added in revision 4 (2026-11-29), from the creative-director's rulings in the
fourth `/design-review`; taken under the designer's standing approval:

44. **(a, b) Stale criteria fixed**: AC42 keeps a toggled Sneak through Frozen
    (R5); AC38 leaves the drop slot to Pack's rule (pack.md R5).
45. **(c) F4 in degrees**: `look_sens` is Player Controller's degrees per raw
    count (0.126); +dy is the mouse moved away (look up), to be confirmed by
    the spike.
46. **(d) MVP Options list** matches Menus & Settings R4: mouse sensitivity,
    invert vertical look, Sprint mode and Use Tool mode.
47. **(e) UI actions** are R1's one exception, gated by context; a held
    Navigate control is latched on entry.
48. **(f) Cursor capture**: Pause / Back never captures and always acts;
    returning from Panel, Menu or Frozen re-captures with no press; Frozen
    keeps the cursor locked and hidden.
49. **(g) Focus loss with no menu** clears the Sprint and Sneak toggles and
    zeroes axes until focus returns.
50. **(h) Swap** only with exactly one conflicting action, and only if the
    displaced action stays conflict-free; otherwise cancel only.
51. **(i) Quick Move's modifier** comes from the snapshot; Click is still
    delivered.
52. **(j) `arm_min_gap_s`**: a confirm needs the arming press released and a
    gap of at least the knob (0.25 s, at least `hold_release_grace_s`).
53. **(k) Disarm(action)** for owners; axes and Sprint or Sneak never disarm.
54. **(l) Every shipped default set** must pass R7 in every context with every
    live action reachable (AC 49); the one-handed sets' clashes are reported
    to Accessibility & Options (Open Questions 17).
55. **(m) Criteria**: AC17 split by tier, AC44 without a held-duration field,
    AC19 leaves the 1.0 s cap to Game Data & Tuning; AC13 rewritten; 47 to 52
    added.
56. **Recommended items applied**: a held Sprint key is latched on leaving a
    home Panel; with no fresh press, the mode in force when the context was
    left resumes; F5 drops the remainder when the cap applies; the tool-change
    edge case points to Tools & Gear's re-press flag; Block's missing keyboard
    default and Dodge in Run Pack recorded as Tier 3 tensions; stale lines
    (the "Saving…" wait, "2 tools", the upstream note) corrected.
